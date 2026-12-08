using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TP3VR
{
    /// <summary>Trigger volume: lights up while at least one grabbable object is inside (physics test).</summary>
    public class TargetZone : MonoBehaviour
    {
        [SerializeField] private Renderer indicator;
        private readonly HashSet<XRGrabInteractable> _inside = new HashSet<XRGrabInteractable>();
        private MaterialPropertyBlock _block;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public int Count => _inside.Count;
        public void Configure(Renderer plate) => indicator = plate;

        private void OnTriggerEnter(Collider other)
        {
            var g = other.GetComponentInParent<XRGrabInteractable>();
            if (g != null && _inside.Add(g)) Refresh();
        }

        private void OnTriggerExit(Collider other)
        {
            var g = other.GetComponentInParent<XRGrabInteractable>();
            if (g != null && _inside.Remove(g)) Refresh();
        }

        private void Refresh()
        {
            if (indicator == null) return;
            if (_inside.Count == 0) { indicator.SetPropertyBlock(null); return; }
            _block ??= new MaterialPropertyBlock();
            indicator.GetPropertyBlock(_block);
            var c = new Color(0.2f, 1f, 0.3f);
            _block.SetColor(BaseColorId, c);
            _block.SetColor(ColorId, c);
            indicator.SetPropertyBlock(_block);
        }
    }
}
