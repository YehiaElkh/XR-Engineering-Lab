using UnityEngine;

// ============================================================
// RobotAudioManager.cs
// Rôle : piloter les 4 AudioSource 3D du robot selon l'état du système.
//   - motorSource     : moteur, tourne quand le robot est en marche
//   - movementSource  : bruit de déplacement, seulement quand il avance
//   - warningSource   : alarme, tant que l'alerte est active
//   - collisionSource : bruit de choc, joué une fois à chaque collision
//
// Les AudioSource sont configurés en 3D (Spatial Blend = 1) : le volume
// et la balance gauche/droite dépendent de la position de l'AudioListener
// (la caméra de l'opérateur) par rapport au robot.
// ============================================================
public class RobotAudioManager : MonoBehaviour
{
    [Header("Références")]
    public RobotController robot;
    public SafetyManager safety;
    public CollisionDetector collisionDetector;

    [Header("AudioSource 3D (enfants du robot)")]
    public AudioSource motorSource;
    public AudioSource movementSource;
    public AudioSource warningSource;
    public AudioSource collisionSource;

    private void OnEnable()
    {
        if (collisionDetector != null) collisionDetector.OnCollisionWithObstacle += PlayCollisionSound;
    }

    private void OnDisable()
    {
        if (collisionDetector != null) collisionDetector.OnCollisionWithObstacle -= PlayCollisionSound;
    }

    private void Update()
    {
        if (robot == null) return;

        bool running = robot.CurrentState == SystemState.Running;

        SetLoop(motorSource, running);
        SetLoop(movementSource, running && robot.IsMoving);
        SetLoop(warningSource, safety != null && safety.IsAlertActive);

        // Le moteur est plus aigu quand le robot va plus vite
        if (motorSource != null) motorSource.pitch = 0.8f + robot.CurrentSpeed * 0.15f;
    }

    private void SetLoop(AudioSource source, bool shouldPlay)
    {
        if (source == null) return;
        if (shouldPlay && !source.isPlaying) source.Play();
        else if (!shouldPlay && source.isPlaying) source.Stop();
    }

    private void PlayCollisionSound(string otherName)
    {
        if (collisionSource != null) collisionSource.Play();
    }
}
