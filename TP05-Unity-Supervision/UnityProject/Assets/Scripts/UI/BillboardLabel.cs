using UnityEngine;

// ============================================================
// BillboardLabel.cs
// Rôle : le HUD 3D (étiquette au-dessus du robot) se tourne toujours
// vers la caméra de l'opérateur, pour rester lisible.
// ============================================================
public class BillboardLabel : MonoBehaviour
{
    private void LateUpdate()
    {
        Camera operatorCamera = Camera.main;
        if (operatorCamera == null) return;
        // Un Canvas est lisible quand son "avant" pointe à l'opposé du spectateur
        transform.rotation = Quaternion.LookRotation(transform.position - operatorCamera.transform.position);
    }
}
