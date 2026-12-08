using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TP3VR
{
    /// <summary>Remembers the start pose of an object so it can be put back (also releases it if held).</summary>
    public class ResettableObject : MonoBehaviour
    {
        private Vector3 _position;
        private Quaternion _rotation;
        private Rigidbody _body;
        private XRGrabInteractable _grab;

        private void Awake()
        {
            _position = transform.position;
            _rotation = transform.rotation;
            _body = GetComponent<Rigidbody>();
            _grab = GetComponent<XRGrabInteractable>();
        }

        public void ResetNow()
        {
            // Disabling/enabling the interactable forces the interaction manager to release it.
            if (_grab != null && _grab.isSelected) { _grab.enabled = false; _grab.enabled = true; }
            if (_body != null && !_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(_position, _rotation);
            if (_body != null) { _body.position = _position; _body.rotation = _rotation; }
        }
    }
}
