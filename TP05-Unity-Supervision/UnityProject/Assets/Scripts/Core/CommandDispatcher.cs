using System.Collections.Generic;
using UnityEngine;

// ============================================================
// CommandDispatcher.cs
// Rôle : simuler la boucle COMMANDE -> ROBOT -> RETOUR D'ÉTAT
//        avec une latence réseau réglable.
//
//  HUD / Voix --SendCommand--> [file d'attente + latence aller]
//        --> RobotController.ApplyCommand --> [latence retour]
//        --> ConfirmedState (affiché dans le HUD)
//
//  - L'URGENCE est prioritaire : latence 0 (comme un arrêt câblé).
//  - Les événements de sécurité (collision...) remontent aussi
//    comme retour d'état, avec la latence.
//  - Un retour d'état plus ancien que le dernier reçu est ignoré
//    (cohérence : on ne revient pas en arrière).
// ============================================================
public class CommandDispatcher : MonoBehaviour
{
    private class PendingCommand
    {
        public int id;
        public CommandType type;
        public string source;
        public float sentTime;
        public float executeTime;
    }

    private class PendingFeedback
    {
        public int id;
        public SystemState state;
        public bool accepted;
        public bool spontaneous;   // true = événement venu du robot (ex. collision)
        public string info;
        public float sentTime;     // moment d'envoi de la commande d'origine
        public float stateTime;    // moment où l'état du robot a été mesuré
        public float deliverTime;  // moment où le HUD reçoit ce retour
    }

    [Header("Références")]
    public RobotController robot;

    [Header("Latence simulée (aller-retour, en millisecondes)")]
    [Range(0f, 1500f)] public float latencyMs = 300f;

    // ---- Informations lues par le HUD ----
    public SystemState ExpectedState { get; private set; } = SystemState.Idle;
    public SystemState ConfirmedState { get; private set; } = SystemState.Idle;
    public int LastCommandId { get; private set; }
    public int LastConfirmedId { get; private set; }
    public float LastRoundTripMs { get; private set; }
    public int PendingCount { get { return pendingCommands.Count + pendingFeedbacks.Count; } }
    public string LogText { get { return string.Join("\n", logLines); } }

    public CoherenceStatus Coherence
    {
        get
        {
            if (PendingCount > 0) return CoherenceStatus.Pending;
            if (lastCommandRefused) return CoherenceStatus.Mismatch;
            if (robot != null && ConfirmedState != robot.CurrentState) return CoherenceStatus.Mismatch;
            return CoherenceStatus.Coherent;
        }
    }

    private const int MaxLogLines = 8;
    private readonly List<PendingCommand> pendingCommands = new List<PendingCommand>();
    private readonly List<PendingFeedback> pendingFeedbacks = new List<PendingFeedback>();
    private readonly List<string> logLines = new List<string>();
    private int nextCommandId = 1;
    private bool executingCommand;
    private bool lastCommandRefused;
    private float lastAppliedStateTime = -1f;

    private void OnEnable()
    {
        if (robot != null) robot.OnStateChanged += HandleRobotStateChanged;
    }

    private void OnDisable()
    {
        if (robot != null) robot.OnStateChanged -= HandleRobotStateChanged;
    }

    /// <summary>Appelée par le HUD et par la reconnaissance vocale.</summary>
    public void SendCommand(CommandType type, string source)
    {
        int id = nextCommandId++;
        LastCommandId = id;
        lastCommandRefused = false;

        PendingCommand command = new PendingCommand();
        command.id = id;
        command.type = type;
        command.source = source;
        command.sentTime = Time.time;
        command.executeTime = Time.time + OneWayDelay(type);
        pendingCommands.Add(command);

        AddLog("#" + id + " " + CommandLabel(type) + " envoyée (" + source + ")");
    }

    private void Update()
    {
        ExecuteDueCommands();
        DeliverDueFeedbacks();
    }

    private void ExecuteDueCommands()
    {
        for (int i = 0; i < pendingCommands.Count; )
        {
            PendingCommand command = pendingCommands[i];
            if (Time.time < command.executeTime) { i++; continue; }
            pendingCommands.RemoveAt(i);

            string reason;
            executingCommand = true;
            bool accepted = robot.ApplyCommand(command.type, out reason);
            executingCommand = false;

            if (accepted) AddLog("#" + command.id + " exécutée par le robot");
            else AddLog("#" + command.id + " REFUSÉE : " + reason);

            PendingFeedback feedback = new PendingFeedback();
            feedback.id = command.id;
            feedback.state = robot.CurrentState;
            feedback.accepted = accepted;
            feedback.spontaneous = false;
            feedback.info = reason;
            feedback.sentTime = command.sentTime;
            feedback.stateTime = Time.time;
            feedback.deliverTime = Time.time + OneWayDelay(command.type);
            pendingFeedbacks.Add(feedback);
        }
    }

    private void DeliverDueFeedbacks()
    {
        for (int i = 0; i < pendingFeedbacks.Count; )
        {
            PendingFeedback feedback = pendingFeedbacks[i];
            if (Time.time < feedback.deliverTime) { i++; continue; }
            pendingFeedbacks.RemoveAt(i);
            ApplyFeedback(feedback);
        }
    }

    private void ApplyFeedback(PendingFeedback feedback)
    {
        // Cohérence : un retour plus ancien que le dernier appliqué est périmé.
        if (feedback.stateTime < lastAppliedStateTime)
        {
            AddLog("Retour périmé ignoré (#" + feedback.id + ")");
            return;
        }
        lastAppliedStateTime = feedback.stateTime;
        ConfirmedState = feedback.state;

        if (feedback.spontaneous)
        {
            ExpectedState = feedback.state;
            AddLog("Retour d'état (événement) : " + feedback.state);
            return;
        }

        LastConfirmedId = feedback.id;
        LastRoundTripMs = (Time.time - feedback.sentTime) * 1000f;
        if (feedback.accepted)
        {
            ExpectedState = feedback.state;
            lastCommandRefused = false;
        }
        else
        {
            lastCommandRefused = true;
        }
        AddLog("Retour #" + feedback.id + " reçu : " + feedback.state + " (" + LastRoundTripMs.ToString("F0") + " ms)");
    }

    // Changement d'état venu du robot SANS commande (collision, alerte capteur).
    private void HandleRobotStateChanged(SystemState oldState, SystemState newState, string reason)
    {
        if (executingCommand) return; // déjà traité par ExecuteDueCommands

        AddLog("Robot (local) : " + newState + " - " + reason);

        PendingFeedback feedback = new PendingFeedback();
        feedback.id = 0;
        feedback.state = newState;
        feedback.accepted = true;
        feedback.spontaneous = true;
        feedback.info = reason;
        feedback.sentTime = Time.time;
        feedback.stateTime = Time.time;
        feedback.deliverTime = Time.time + latencyMs / 2000f;
        pendingFeedbacks.Add(feedback);
    }

    // Délai d'un trajet simple (la moitié de la latence aller-retour).
    private float OneWayDelay(CommandType type)
    {
        if (type == CommandType.Emergency) return 0f;
        return latencyMs / 2000f;
    }

    public static string CommandLabel(CommandType type)
    {
        switch (type)
        {
            case CommandType.Start: return "Démarrer";
            case CommandType.Stop: return "Arrêter";
            case CommandType.Emergency: return "Urgence";
            default: return "Réinitialiser";
        }
    }

    private void AddLog(string message)
    {
        logLines.Add("[" + Time.time.ToString("F1") + "s] " + message);
        while (logLines.Count > MaxLogLines) logLines.RemoveAt(0);
    }
}
