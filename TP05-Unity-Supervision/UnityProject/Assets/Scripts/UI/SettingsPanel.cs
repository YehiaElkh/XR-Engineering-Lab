using UnityEngine;
using UnityEngine.UI;

// ============================================================
// SettingsPanel.cs
// Rôle : le panneau de RÉGLAGES du HUD.
//   - Vitesse du robot              (RobotController.speed)
//   - Latence simulée               (CommandDispatcher.latencyMs)
//   - Distance de sécurité          (SafetyManager.safetyDistance, 0 = capteur désactivé)
//   - Volume général                (AudioListener.volume)
//   - Obstacle sur le trajet        (active / désactive l'objet "Obstacle")
// ============================================================
public class SettingsPanel : MonoBehaviour
{
    [Header("Conteneur du panneau (affiché / masqué)")]
    public GameObject panelRoot;

    [Header("Systèmes réglés")]
    public RobotController robot;
    public CommandDispatcher dispatcher;
    public SafetyManager safety;
    public GameObject obstacle;

    [Header("Contrôles UI")]
    public Slider speedSlider;
    public Slider latencySlider;
    public Slider safetySlider;
    public Slider volumeSlider;
    public Toggle obstacleToggle;

    [Header("Libellés des valeurs")]
    public Text speedLabel;
    public Text latencyLabel;
    public Text safetyLabel;
    public Text volumeLabel;

    private void Start()
    {
        // Les curseurs reflètent les valeurs actuelles des systèmes
        speedSlider.SetValueWithoutNotify(robot.speed);
        latencySlider.SetValueWithoutNotify(dispatcher.latencyMs);
        safetySlider.SetValueWithoutNotify(safety.safetyDistance);
        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        obstacleToggle.SetIsOnWithoutNotify(obstacle.activeSelf);

        speedSlider.onValueChanged.AddListener(OnSpeedChanged);
        latencySlider.onValueChanged.AddListener(OnLatencyChanged);
        safetySlider.onValueChanged.AddListener(OnSafetyChanged);
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        obstacleToggle.onValueChanged.AddListener(OnObstacleChanged);

        RefreshLabels();
        panelRoot.SetActive(false);
    }

    public void TogglePanel()
    {
        panelRoot.SetActive(!panelRoot.activeSelf);
    }

    private void OnSpeedChanged(float value) { robot.speed = value; RefreshLabels(); }
    private void OnLatencyChanged(float value) { dispatcher.latencyMs = value; RefreshLabels(); }
    private void OnSafetyChanged(float value) { safety.safetyDistance = value; RefreshLabels(); }
    private void OnVolumeChanged(float value) { AudioListener.volume = value; RefreshLabels(); }
    private void OnObstacleChanged(bool isOn) { obstacle.SetActive(isOn); }

    private void RefreshLabels()
    {
        speedLabel.text = "Vitesse du robot : " + robot.speed.ToString("F1") + " m/s";
        latencyLabel.text = "Latence simulée : " + dispatcher.latencyMs.ToString("F0") + " ms";
        if (safety.safetyDistance <= 0.01f) safetyLabel.text = "Distance de sécurité : 0 (capteur désactivé)";
        else safetyLabel.text = "Distance de sécurité : " + safety.safetyDistance.ToString("F1") + " m";
        volumeLabel.text = "Volume général : " + Mathf.RoundToInt(AudioListener.volume * 100f) + " %";
    }
}
