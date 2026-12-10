using UnityEngine;

// ============================================================
// DistanceSensor.cs
// Rôle : capteur de distance simulé (comme un capteur ultrason / lidar).
// Il lance un rayon (Raycast) vers l'avant du robot, 10 fois par seconde,
// et mémorise la distance au premier obstacle rencontré.
// À attacher sur l'objet "DistanceSensorOrigin" (enfant du robot,
// placé juste devant le robot, orienté vers l'avant).
// ============================================================
public class DistanceSensor : MonoBehaviour
{
    public float maxRange = 5f;       // portée maximale en mètres
    public float samplesPerSecond = 10f;

    /// <summary>Dernière distance mesurée (maxRange = rien détecté).</summary>
    public float CurrentDistance { get; private set; } = 5f;

    private float timer;

    private void Start()
    {
        CurrentDistance = maxRange;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer < 1f / samplesPerSecond) return;
        timer = 0f;
        Sample();
    }

    private void Sample()
    {
        RaycastHit hit;
        if (Physics.Raycast(transform.position, transform.forward, out hit, maxRange, ~0, QueryTriggerInteraction.Ignore))
        {
            CurrentDistance = hit.distance;
        }
        else
        {
            CurrentDistance = maxRange;
        }
        // Visible dans la vue Scene (pas dans la vue Game)
        Debug.DrawRay(transform.position, transform.forward * CurrentDistance, Color.cyan);
    }
}
