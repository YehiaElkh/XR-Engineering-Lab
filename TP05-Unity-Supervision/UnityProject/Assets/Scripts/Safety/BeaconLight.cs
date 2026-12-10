using UnityEngine;

// ============================================================
// BeaconLight.cs
// Rôle : le GYROPHARE d'alerte. Quand SafetyManager.IsAlertActive
// est vrai, la lumière tourne et le dôme rouge pulse.
// Sinon, il est éteint.
// ============================================================
public class BeaconLight : MonoBehaviour
{
    public SafetyManager safety;
    public Transform rotor;            // pièce qui tourne (porte le spot lumineux)
    public Renderer domeRenderer;      // dôme rouge
    public Light beaconLight;          // spot rotatif
    public float rotationSpeed = 360f; // degrés par seconde

    private Material domeMaterial;

    private void Awake()
    {
        if (domeRenderer != null)
        {
            domeMaterial = domeRenderer.material;
            domeMaterial.EnableKeyword("_EMISSION");
        }
    }

    private void Update()
    {
        bool active = safety != null && safety.IsAlertActive;

        if (beaconLight != null) beaconLight.enabled = active;

        if (active)
        {
            if (rotor != null) rotor.Rotate(0f, rotationSpeed * Time.deltaTime, 0f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 12f);
            if (domeMaterial != null)
            {
                domeMaterial.color = Color.Lerp(new Color(0.4f, 0f, 0f), Color.red, pulse);
                domeMaterial.SetColor("_EmissionColor", Color.red * (1f + 2f * pulse));
            }
        }
        else if (domeMaterial != null)
        {
            domeMaterial.color = new Color(0.25f, 0.05f, 0.05f);
            domeMaterial.SetColor("_EmissionColor", Color.black);
        }
    }
}
