using UnityEngine;
using UnityEngine.InputSystem;

namespace TP3VR
{
    /// <summary>Backspace (or ResetAll()) puts every ResettableObject and the robot back in the initial state.</summary>
    public class ResetManager : MonoBehaviour
    {
        [SerializeField] private RobotArmController arm;

        public void Configure(RobotArmController robot) => arm = robot;

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.backspaceKey.wasPressedThisFrame) ResetAll();
        }

        public void ResetAll()
        {
            foreach (var r in FindObjectsByType<ResettableObject>(FindObjectsSortMode.None)) r.ResetNow();
            if (arm != null) arm.ResetPose();
        }
    }
}
