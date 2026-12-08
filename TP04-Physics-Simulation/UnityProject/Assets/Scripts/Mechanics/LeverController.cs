// =====================================================================================
//  LeverController.cs   (TP4 - Part 3B: control lever with a ConfigurableJoint)
//  Responsibility:
//    - holds the recommended ConfigurableJoint configuration,
//    - converts the lever's physical angle into a normalised command Value in [-1, 1],
//      which the ConveyorBelt reads (-1 = reverse, 0 = stop, +1 = forward).
//
//  Joint idea: all 3 linear axes LOCKED (it cannot translate away from the stand),
//  Angular Y and Z LOCKED, Angular X LIMITED to +/- maxAngle. Axis = local Z of the Lever
//  root, so the lever tilts left/right (along world X, the conveyor direction).
//  The Lever root sits on the pivot, hence anchor = (0,0,0).
// =====================================================================================
using UnityEngine;

namespace TP4
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ConfigurableJoint))]
    public class LeverController : MonoBehaviour
    {
        [Header("Mechanical range")]
        [SerializeField] private float maxAngle = 35f;
        [Tooltip("Resistance felt when moving the lever (angular damper of the joint drive).")]
        [SerializeField] private float damper = 4f;
        [Tooltip("0 = lever stays where you leave it. >0 = it springs back to the centre.")]
        [SerializeField] private float returnSpring = 0f;

        [Header("Command output")]
        [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.15f;
        [Tooltip("Tick if pushing the lever to the right should reverse the belt.")]
        [SerializeField] private bool invert = false;

        private Quaternion initialLocalRotation;

        /// <summary>Lever angle about its axis, degrees (positive = rotation about +Z).</summary>
        public float AngleDegrees { get; private set; }
        /// <summary>Raw normalised position in [-1, 1] (no dead zone).</summary>
        public float RawValue { get; private set; }
        /// <summary>Command in [-1, 1] after the dead zone: this is what machines should use.</summary>
        public float Value { get; private set; }

        public string StateLabel => Value > 0f ? "FORWARD" : Value < 0f ? "REVERSE" : "STOP";

        private void Awake()
        {
            initialLocalRotation = transform.localRotation;
        }

        [ContextMenu("Apply Recommended Joint Configuration")]
        public void ApplyJointConfiguration() => ApplyJointConfiguration(null);

        public void ApplyJointConfiguration(Rigidbody connectedBody)
        {
            ConfigurableJoint j = GetComponent<ConfigurableJoint>();
            j.connectedBody = connectedBody;           // the (kinematic) control stand
            j.autoConfigureConnectedAnchor = true;
            j.anchor = Vector3.zero;                   // pivot at the Lever root origin
            j.axis = Vector3.forward;                  // primary axis (Angular X twist) = local Z
            j.secondaryAxis = Vector3.up;              // must be perpendicular to the axis

            // Linear motion: locked -> the lever cannot slide or lift off its pivot.
            j.xMotion = ConfigurableJointMotion.Locked;
            j.yMotion = ConfigurableJointMotion.Locked;
            j.zMotion = ConfigurableJointMotion.Locked;

            // Angular motion: only Angular X (rotation about the axis) is free, within limits.
            j.angularXMotion = ConfigurableJointMotion.Limited;
            j.angularYMotion = ConfigurableJointMotion.Locked;
            j.angularZMotion = ConfigurableJointMotion.Locked;
            j.lowAngularXLimit = new SoftJointLimit { limit = -maxAngle, bounciness = 0f };
            j.highAngularXLimit = new SoftJointLimit { limit = maxAngle, bounciness = 0f };

            // Rotation drive used as friction (damper) and optional return spring.
            j.rotationDriveMode = RotationDriveMode.XYAndZ;
            j.targetRotation = Quaternion.identity;
            j.angularXDrive = new JointDrive { positionSpring = returnSpring, positionDamper = damper, maximumForce = 100f };

            j.enableCollision = false;
            j.configuredInWorldSpace = false;
        }

        // The angle is read in FixedUpdate: it is a physics result, it only changes per physics step.
        private void FixedUpdate()
        {
            Quaternion delta = Quaternion.Inverse(initialLocalRotation) * transform.localRotation;
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            float signed = Mathf.Abs(angle) < 0.001f ? 0f : angle * Mathf.Sign(axis.z == 0f ? 1f : axis.z);

            AngleDegrees = signed;
            // Rotation about +Z tilts the top toward -X, so flip the sign: tilt to +X = positive.
            float v = Mathf.Clamp(-signed / maxAngle, -1f, 1f) * (invert ? -1f : 1f);
            RawValue = v;
            Value = Mathf.Abs(v) < deadZone ? 0f : Mathf.Sign(v) * Mathf.InverseLerp(deadZone, 1f, Mathf.Abs(v));
        }
    }
}
