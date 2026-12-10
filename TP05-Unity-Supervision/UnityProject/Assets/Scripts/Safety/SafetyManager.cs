using UnityEngine;

// ============================================================
// SafetyManager.cs
// Rôle : la logique de SÉCURITÉ.
//   - Alerte : obstacle plus proche que "safetyDistance" -> verrouillage
//   - Collision (via CollisionDetector) -> verrouillage
//   - Le verrouillage dure jusqu'à la commande Réinitialiser
//   - Fournit IsAlertActive (gyrophare + alarme sonore)
// safetyDistance = 0 désactive le capteur : utile pour tester la collision.
// ============================================================
public class SafetyManager : MonoBehaviour
{
    [Header("Références")]
    public RobotController robot;
    public DistanceSensor sensor;
    public CollisionDetector collisionDetector;

    [Header("Réglage")]
    [Range(0f, 3f)] public float safetyDistance = 1.5f;   // mètres

    /// <summary>Un obstacle est dans la zone d'alerte du capteur.</summary>
    public bool IsObstacleTooClose
    {
        get { return safetyDistance > 0f && sensor != null && sensor.CurrentDistance < safetyDistance; }
    }

    /// <summary>Alerte active : gyrophare + alarme.</summary>
    public bool IsAlertActive
    {
        get
        {
            if (robot == null) return false;
            return robot.CurrentState == SystemState.Locked
                || robot.CurrentState == SystemState.Emergency
                || IsObstacleTooClose;
        }
    }

    private void OnEnable()
    {
        if (collisionDetector != null) collisionDetector.OnCollisionWithObstacle += HandleCollision;
    }

    private void OnDisable()
    {
        if (collisionDetector != null) collisionDetector.OnCollisionWithObstacle -= HandleCollision;
    }

    private void Update()
    {
        if (robot.CurrentState == SystemState.Running && IsObstacleTooClose)
        {
            robot.TriggerSafetyLock("alerte capteur : obstacle à " + sensor.CurrentDistance.ToString("F2") + " m");
        }
    }

    private void HandleCollision(string otherName)
    {
        robot.TriggerSafetyLock("collision avec " + otherName);
    }
}
