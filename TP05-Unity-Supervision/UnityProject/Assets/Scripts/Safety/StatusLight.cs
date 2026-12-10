using UnityEngine;

// ============================================================
// StatusLight.cs
// Rôle : le VOYANT d'état du robot (sphère lumineuse).
//   Idle = bleu | Running = vert | Stopped = orange
//   Locked = rouge fixe | Emergency = rouge clignotant
// ============================================================
public class StatusLight : MonoBehaviour
{
    public RobotController robot;
    public Renderer lampRenderer;
    public Light lampLight;

    private Material lampMaterial;

    private void Awake()
    {
        if (lampRenderer != null)
        {
            lampMaterial = lampRenderer.material;   // copie propre à cet objet
            lampMaterial.EnableKeyword("_EMISSION");
        }
    }

    private void Update()
    {
        if (robot == null) return;

        Color color = Color.blue;
        bool isOn = true;

        switch (robot.CurrentState)
        {
            case SystemState.Idle: color = new Color(0.2f, 0.4f, 1f); break;
            case SystemState.Running: color = Color.green; break;
            case SystemState.Stopped: color = new Color(1f, 0.55f, 0f); break;
            case SystemState.Locked: color = Color.red; break;
            case SystemState.Emergency:
                color = Color.red;
                isOn = Mathf.Repeat(Time.time, 0.5f) < 0.25f;   // clignote 2 fois par seconde
                break;
        }

        Color shown = isOn ? color : new Color(0.1f, 0.1f, 0.1f);
        if (lampMaterial != null)
        {
            lampMaterial.color = shown;
            lampMaterial.SetColor("_EmissionColor", isOn ? color * 2f : Color.black);
        }
        if (lampLight != null)
        {
            lampLight.color = color;
            lampLight.enabled = isOn;
        }
    }
}
