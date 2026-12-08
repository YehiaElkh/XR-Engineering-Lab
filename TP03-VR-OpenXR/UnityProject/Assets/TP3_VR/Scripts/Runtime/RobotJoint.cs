using UnityEngine;

namespace TP3VR
{
    /// <summary>
    /// One revolute joint of the simplified arm. The GameObject is the pivot:
    /// it rotates around a local axis, clamped between min and max angle.
    /// </summary>
    public class RobotJoint : MonoBehaviour
    {
        [SerializeField] private string displayName = "Joint";
        [SerializeField] private Vector3 localAxis = Vector3.right;
        [SerializeField] private float minAngle = -170f;
        [SerializeField] private float maxAngle = 170f;
        [SerializeField] private float initialAngle;
        [SerializeField] private Quaternion baseLocalRotation = Quaternion.identity;
        [SerializeField] private Renderer[] highlightRenderers = new Renderer[0];

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP
        private static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in
        private MaterialPropertyBlock _block;
        private bool _hovered, _selected;

        public string DisplayName => displayName;
        public float Angle { get; private set; }
        public float MinAngle => minAngle;
        public float MaxAngle => maxAngle;

        /// <summary>Called by the Editor scene builder.</summary>
        public void Configure(string name, Vector3 axis, float min, float max, float initial, Renderer[] renderers)
        {
            displayName = name; localAxis = axis.normalized;
            minAngle = min; maxAngle = max; initialAngle = initial;
            highlightRenderers = renderers;
            baseLocalRotation = transform.localRotation;
            SetAngle(initial);
        }

        private void Awake() => SetAngle(initialAngle);

        public void SetAngle(float angle)
        {
            Angle = Mathf.Clamp(angle, minAngle, maxAngle);
            transform.localRotation = baseLocalRotation * Quaternion.AngleAxis(Angle, localAxis);
        }

        public void Nudge(float deltaDegrees) => SetAngle(Angle + deltaDegrees);
        public void ResetToInitial() => SetAngle(initialAngle);

        public void SetHovered(bool value) { _hovered = value; ApplyHighlight(); }
        public void SetSelected(bool value) { _selected = value; ApplyHighlight(); }

        private void ApplyHighlight()
        {
            foreach (var r in highlightRenderers)
            {
                if (r == null) continue;
                if (!_hovered && !_selected) { r.SetPropertyBlock(null); continue; }
                _block ??= new MaterialPropertyBlock();
                r.GetPropertyBlock(_block);
                Color c = _selected ? new Color(1f, 0.9f, 0.1f) : new Color(0.4f, 0.9f, 1f);
                _block.SetColor(BaseColorId, c);
                _block.SetColor(ColorId, c);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
