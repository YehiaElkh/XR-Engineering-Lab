using System;
using UnityEngine;

// ============================================================
// CollisionDetector.cs
// Rôle : pare-chocs (bumper) du robot. Détecte un choc avec un
// obstacle ou un mur, et prévient les autres scripts par un événement.
// À attacher sur le même objet que le Rigidbody et le Collider
// (l'objet racine "Robot").
// Les contacts avec le sol sont ignorés (normale du contact verticale).
// ============================================================
public class CollisionDetector : MonoBehaviour
{
    public RobotController robot;

    /// <summary>Événement : le robot (en marche) vient de heurter quelque chose.</summary>
    public event Action<string> OnCollisionWithObstacle;

    private void OnCollisionEnter(Collision collision)
    {
        HandleCollision(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        HandleCollision(collision);
    }

    private void HandleCollision(Collision collision)
    {
        if (robot == null || robot.CurrentState != SystemState.Running) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            // Normale presque verticale = contact avec le sol : on ignore
            if (Mathf.Abs(contact.normal.y) < 0.7f)
            {
                if (OnCollisionWithObstacle != null)
                {
                    OnCollisionWithObstacle(collision.gameObject.name);
                }
                return;
            }
        }
    }
}
