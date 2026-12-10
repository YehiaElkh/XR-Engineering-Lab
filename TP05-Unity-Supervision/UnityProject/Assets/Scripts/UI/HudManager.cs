using System.Text;
using UnityEngine;
using UnityEngine.UI;

// ============================================================
// HudManager.cs
// Rôle : le HUD de supervision.
//   - HUD 2D (Canvas écran) : boutons + panneau d'états + journal
//   - HUD 3D (Canvas "World Space" au-dessus du robot) : état du robot
// Les boutons n'agissent pas directement sur le robot : ils envoient
// des commandes au CommandDispatcher (même chemin que la voix).
// ============================================================
public class HudManager : MonoBehaviour
{
    [Header("Systèmes")]
    public RobotController robot;
    public CommandDispatcher dispatcher;
    public SafetyManager safety;
    public DistanceSensor sensor;
    public VoiceCommandRecognizer voice;
    public MicrophoneInput microphone;
    public SettingsPanel settingsPanel;

    [Header("Boutons")]
    public Button startButton;
    public Button stopButton;
    public Button emergencyButton;
    public Button resetButton;
    public Button settingsButton;

    [Header("Textes")]
    public Text statusText;       // panneau d'états (HUD 2D)
    public Text logText;          // journal des événements (HUD 2D)
    public Text worldStateText;   // étiquette 3D au-dessus du robot

    private float refreshTimer;

    private void Start()
    {
        startButton.onClick.AddListener(OnStartClicked);
        stopButton.onClick.AddListener(OnStopClicked);
        emergencyButton.onClick.AddListener(OnEmergencyClicked);
        resetButton.onClick.AddListener(OnResetClicked);
        settingsButton.onClick.AddListener(OnSettingsClicked);
    }

    private void OnStartClicked() { dispatcher.SendCommand(CommandType.Start, "HUD"); }
    private void OnStopClicked() { dispatcher.SendCommand(CommandType.Stop, "HUD"); }
    private void OnEmergencyClicked() { dispatcher.SendCommand(CommandType.Emergency, "HUD"); }
    private void OnResetClicked() { dispatcher.SendCommand(CommandType.Reset, "HUD"); }
    private void OnSettingsClicked() { settingsPanel.TogglePanel(); }

    private void Update()
    {
        // Rafraîchissement 10 fois par seconde (suffisant, et économe)
        refreshTimer += Time.deltaTime;
        if (refreshTimer < 0.1f) return;
        refreshTimer = 0f;

        UpdateStatusPanel();
        UpdateLog();
        UpdateWorldLabel();
    }

    private void UpdateStatusPanel()
    {
        StringBuilder text = new StringBuilder();
        text.AppendLine("<b>SUPERVISION ROBOT AMR</b>");
        text.AppendLine("");
        text.AppendLine("État réel du robot : " + ColoredState(robot.CurrentState));
        text.AppendLine("État confirmé (retour) : " + ColoredState(dispatcher.ConfirmedState));
        text.AppendLine("État attendu : " + StateLabel(dispatcher.ExpectedState));
        text.AppendLine("Latence A/R : " + dispatcher.LastRoundTripMs.ToString("F0")
            + " ms (réglée : " + dispatcher.latencyMs.ToString("F0") + " ms)");
        text.AppendLine("Cohérence : " + CoherenceLabel(dispatcher.Coherence));
        text.AppendLine("Capteur distance : " + sensor.CurrentDistance.ToString("F2") + " m");
        text.AppendLine("Alerte : " + (safety.IsAlertActive ? "<color=#FF5555>OUI</color> - " + robot.LastStateReason : "non"));
        if (voice != null)
        {
            text.AppendLine("Voix : " + voice.StatusMessage);
            text.AppendLine("Dernier mot : " + voice.LastHeardText + "  | Commande : " + voice.LastCommandText);
        }
        if (microphone != null)
        {
            text.AppendLine("Micro : " + microphone.StatusMessage + "  niveau " + Mathf.RoundToInt(microphone.Level * 100f) + " %");
        }
        statusText.text = text.ToString();
    }

    private void UpdateLog()
    {
        logText.text = "<b>JOURNAL DES ÉVÉNEMENTS</b>\n\n" + dispatcher.LogText;
    }

    private void UpdateWorldLabel()
    {
        if (worldStateText == null) return;
        worldStateText.text = StateLabel(robot.CurrentState) + "\n" + sensor.CurrentDistance.ToString("F1") + " m";
        worldStateText.color = StateColor(robot.CurrentState);
    }

    // ---------- Aides d'affichage ----------
    public static string StateLabel(SystemState state)
    {
        switch (state)
        {
            case SystemState.Idle: return "EN ATTENTE";
            case SystemState.Running: return "EN MARCHE";
            case SystemState.Stopped: return "ARRÊTÉ";
            case SystemState.Emergency: return "URGENCE";
            default: return "VERROUILLÉ";
        }
    }

    public static Color StateColor(SystemState state)
    {
        switch (state)
        {
            case SystemState.Idle: return new Color(0.5f, 0.7f, 1f);
            case SystemState.Running: return new Color(0.3f, 1f, 0.4f);
            case SystemState.Stopped: return new Color(1f, 0.7f, 0.2f);
            default: return new Color(1f, 0.35f, 0.35f);
        }
    }

    private static string ColoredState(SystemState state)
    {
        Color32 c = StateColor(state);
        string hex = c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2");
        return "<b><color=#" + hex + ">" + StateLabel(state) + "</color></b>";
    }

    private static string CoherenceLabel(CoherenceStatus status)
    {
        switch (status)
        {
            case CoherenceStatus.Coherent: return "<color=#55FF77>OK</color>";
            case CoherenceStatus.Pending: return "<color=#FFD055>EN ATTENTE (latence)</color>";
            default: return "<color=#FF5555>ÉCART / REFUSÉE</color>";
        }
    }
}
