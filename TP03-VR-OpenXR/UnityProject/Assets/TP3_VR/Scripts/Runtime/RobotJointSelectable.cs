using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace TP3VR
{
    /// <summary>
    /// Put on a robot link: pointing a ray at it highlights its joint,
    /// pressing select on it makes it the joint controlled by the keyboard.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class RobotJointSelectable : MonoBehaviour
    {
        [SerializeField] private RobotArmController arm;
        [SerializeField] private RobotJoint joint;
        private XRSimpleInteractable _interactable;

        public void Configure(RobotArmController armController, RobotJoint targetJoint)
        {
            arm = armController; joint = targetJoint;
        }

        private void OnEnable()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            _interactable.selectEntered.AddListener(OnSelectEntered);
            _interactable.hoverEntered.AddListener(OnHoverEntered);
            _interactable.hoverExited.AddListener(OnHoverExited);
        }

        private void OnDisable()
        {
            if (_interactable == null) return;
            _interactable.selectEntered.RemoveListener(OnSelectEntered);
            _interactable.hoverEntered.RemoveListener(OnHoverEntered);
            _interactable.hoverExited.RemoveListener(OnHoverExited);
        }

        private void OnSelectEntered(SelectEnterEventArgs args) => arm.SelectJoint(joint);
        private void OnHoverEntered(HoverEnterEventArgs args) => joint.SetHovered(true);
        private void OnHoverExited(HoverExitEventArgs args) => joint.SetHovered(false);
    }
}
