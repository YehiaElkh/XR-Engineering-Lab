using System;
using UnityEngine;

// ============================================================
// RobotController.cs
// Rôle : le robot simulé. Il contient
//   - la machine à états (Idle, Running, Stopped, Emergency, Locked)
//   - le déplacement entre les waypoints (Rigidbody)
//   - les règles d'acceptation / refus des commandes
//
// Le robot n'est PAS commandé directement : il reçoit les commandes
// via CommandDispatcher (qui simule la latence).
// ============================================================
[RequireComponent(typeof(Rigidbody))]
public class RobotController : MonoBehaviour
{
    [Header("Trajet")]
    public Transform[] waypoints;
    public float speed = 2f;                    // m/s (réglable dans le HUD)
    public float turnSpeedDegPerSec = 120f;
    public float arrivalDistance = 0.3f;

    [Header("Références")]
    public SafetyManager safety;

    public SystemState CurrentState { get; private set; } = SystemState.Idle;
    public float CurrentSpeed { get; private set; }
    public bool IsMoving { get { return CurrentSpeed > 0.05f; } }
    public string LastStateReason { get; private set; } = "Initialisation";

    /// <summary>Événement : (ancien état, nouvel état, raison).</summary>
    public event Action<SystemState, SystemState, string> OnStateChanged;

    private Rigidbody body;
    private int targetIndex = 1;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void FixedUpdate()
    {
        if (CurrentState != SystemState.Running || waypoints == null || waypoints.Length < 2)
        {
            StopMotion();
            return;
        }

        Vector3 toTarget = waypoints[targetIndex].position - body.position;
        toTarget.y = 0f;

        if (toTarget.magnitude < arrivalDistance)
        {
            targetIndex = (targetIndex + 1) % waypoints.Length;
            StopMotion();
            return;
        }

        // 1) Tourner vers la cible
        Quaternion wanted = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
        body.MoveRotation(Quaternion.RotateTowards(body.rotation, wanted, turnSpeedDegPerSec * Time.fixedDeltaTime));

        // 2) Avancer seulement quand le robot est bien orienté
        float angle = Quaternion.Angle(body.rotation, wanted);
        float forwardSpeed = angle < 10f ? speed : 0f;
        Vector3 velocity = (body.rotation * Vector3.forward) * forwardSpeed;
        body.linearVelocity = new Vector3(velocity.x, body.linearVelocity.y, velocity.z);
        body.angularVelocity = Vector3.zero;
        CurrentSpeed = forwardSpeed;
    }

    private void StopMotion()
    {
        body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
        body.angularVelocity = Vector3.zero;
        CurrentSpeed = 0f;
    }

    /// <summary>
    /// Exécute une commande. Retourne true si elle est acceptée.
    /// En cas de refus, "reason" explique pourquoi.
    /// </summary>
    public bool ApplyCommand(CommandType command, out string reason)
    {
        reason = "";
        switch (command)
        {
            case CommandType.Start:
                if (CurrentState == SystemState.Locked) { reason = "système verrouillé (Reset requis)"; return false; }
                if (CurrentState == SystemState.Emergency) { reason = "urgence active (Reset requis)"; return false; }
                if (safety != null && safety.IsObstacleTooClose) { reason = "obstacle trop proche"; return false; }
                SetState(SystemState.Running, "commande Démarrer");
                return true;

            case CommandType.Stop:
                if (CurrentState == SystemState.Locked || CurrentState == SystemState.Emergency)
                {
                    reason = "verrouillage actif (Reset requis)";
                    return false;
                }
                SetState(SystemState.Stopped, "commande Arrêter");
                return true;

            case CommandType.Emergency:
                SetState(SystemState.Emergency, "arrêt d'urgence");
                return true;

            case CommandType.Reset:
                if (CurrentState != SystemState.Locked && CurrentState != SystemState.Emergency)
                {
                    reason = "rien à réinitialiser";
                    return false;
                }
                if (safety != null && safety.IsObstacleTooClose)
                {
                    reason = "obstacle encore détecté";
                    return false;
                }
                SetState(SystemState.Idle, "réinitialisation");
                return true;
        }
        return false;
    }

    /// <summary>Appelée par SafetyManager : verrouille le robot s'il roule.</summary>
    public void TriggerSafetyLock(string reason)
    {
        if (CurrentState == SystemState.Running)
        {
            SetState(SystemState.Locked, reason);
        }
    }

    private void SetState(SystemState newState, string reason)
    {
        if (newState == CurrentState) return;
        SystemState oldState = CurrentState;
        CurrentState = newState;
        LastStateReason = reason;
        if (OnStateChanged != null) OnStateChanged(oldState, newState, reason);
    }
}
