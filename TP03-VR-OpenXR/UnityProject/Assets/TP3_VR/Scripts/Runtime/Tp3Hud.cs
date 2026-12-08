using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TP3VR
{
    /// <summary>Status panel: XR devices seen by the Input System, selected joint, TCP, grabbed objects.</summary>
    public class Tp3Hud : MonoBehaviour
    {
        [SerializeField] private Text statusText;
        [SerializeField] private RobotArmController arm;
        [SerializeField] private Transform tcp;
        [SerializeField] private Transform target;
        [SerializeField] private TargetZone zone;

        private XRGrabInteractable[] _grabbables = new XRGrabInteractable[0];
        private float _nextUpdate;
        private readonly StringBuilder _sb = new StringBuilder();

        public void Configure(Text text, RobotArmController robot, Transform tcpTransform, Transform targetTransform, TargetZone targetZone)
        {
            statusText = text; arm = robot; tcp = tcpTransform; target = targetTransform; zone = targetZone;
        }

        private void Start() => _grabbables = FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None);

        private void Update()
        {
            if (statusText == null || Time.unscaledTime < _nextUpdate) return;
            _nextUpdate = Time.unscaledTime + 0.1f;

            int simulated = 0, tracked = 0;
            foreach (var d in InputSystem.devices)
            {
                if (d.layout.StartsWith("XRSimulated")) simulated++;
                else if (d is TrackedDevice) tracked++;
            }

            _sb.Clear();
            _sb.AppendLine("<b>ETAT</b>");
            _sb.AppendLine($"Peripheriques XR simules : {simulated}  |  autres peripheriques suivis : {tracked}");
            if (simulated == 0 && tracked == 0)
                _sb.AppendLine("<color=#ffcc00>Aucun peripherique XR : le simulateur n'est pas actif.</color>");

            if (arm != null && arm.Selected != null)
            {
                var j = arm.Selected;
                _sb.AppendLine($"Articulation : <b>{j.DisplayName}</b>  {j.Angle:0.0} deg  [{j.MinAngle:0}..{j.MaxAngle:0}]");
            }
            if (tcp != null)
            {
                var p = tcp.position;
                _sb.AppendLine($"TCP (monde) : ({p.x:0.00}, {p.y:0.00}, {p.z:0.00}) m");
                if (target != null)
                    _sb.AppendLine($"Distance TCP - cible : {Vector3.Distance(p, target.position) * 100f:0.0} cm");
            }
            _sb.Append("Objets saisis : ");
            bool any = false;
            foreach (var g in _grabbables)
            {
                if (g != null && g.isSelected) { _sb.Append(g.name).Append("  "); any = true; }
            }
            if (!any) _sb.Append("aucun");
            _sb.AppendLine();
            if (zone != null) _sb.AppendLine($"Zone cible : {zone.Count} objet(s)");
            statusText.text = _sb.ToString();
        }
    }
}
