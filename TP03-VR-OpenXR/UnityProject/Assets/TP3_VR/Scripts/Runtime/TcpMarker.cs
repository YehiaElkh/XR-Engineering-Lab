using UnityEngine;

namespace TP3VR
{
    /// <summary>Tool Center Point / control reference. Draws RGB axes (X red, Y green, Z blue) in the Scene view.</summary>
    public class TcpMarker : MonoBehaviour
    {
        [SerializeField] private float gizmoLength = 0.12f;

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.red;   Gizmos.DrawLine(Vector3.zero, Vector3.right * gizmoLength);
            Gizmos.color = Color.green; Gizmos.DrawLine(Vector3.zero, Vector3.up * gizmoLength);
            Gizmos.color = Color.blue;  Gizmos.DrawLine(Vector3.zero, Vector3.forward * gizmoLength);
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(transform.position, 0.02f);
        }
    }
}
