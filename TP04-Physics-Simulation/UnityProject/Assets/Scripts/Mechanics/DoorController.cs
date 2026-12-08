// =====================================================================================
//  DoorController.cs   (TP4 - Part 3A: mechanical door with a HingeJoint)
//  Responsibility:
//    - holds the recommended HingeJoint configuration (ApplyJointConfiguration),
//    - lets the user open / close the door with a motor (key O or UI button),
//    - exposes the live hinge angle for the HUD.
//  The door can ALSO be pushed with the mouse (ObjectInteraction, Articulated mode).
//
//  Geometry convention (see README): the Door root object sits exactly on the hinge axis,
//  has scale (1,1,1), and the visible panel is a child offset by half its width.
//  Therefore the anchor is simply (0,0,0) and the axis is a vertical line through it.
// =====================================================================================
using UnityEngine;

namespace TP4
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HingeJoint))]
    public class DoorController : MonoBehaviour
    {
        [Header("Hinge limits (degrees)")]
        [SerializeField] private float minAngle = 0f;      // closed
        [SerializeField] private float maxAngle = 110f;    // fully open

        [Header("Motor (open / close command)")]
        [SerializeField] private float motorSpeed = 50f;   // deg/s
        [SerializeField] private float motorForce = 80f;   // max torque-like force
        [Tooltip("Flip if the motor drives the door the wrong way in your Unity version.")]
        [SerializeField] private bool invertMotor = false;
        [SerializeField] private float stopTolerance = 2f;

        [Header("Hinge axis (local space of the Door root)")]
        [Tooltip("(0,-1,0) + limits 0..110 makes the door open toward +Z (away from the workstation).")]
        [SerializeField] private Vector3 hingeAxis = new Vector3(0f, -1f, 0f);

        private HingeJoint hinge;
        private bool targetOpen;

        /// <summary>Current hinge angle in degrees (0 = closed).</summary>
        public float Angle => hinge != null ? hinge.angle : 0f;
        public float NormalizedOpening => Mathf.InverseLerp(minAngle, maxAngle, Angle);
        public bool MotorRunning => hinge != null && hinge.useMotor;
        public string StateLabel => MotorRunning ? (targetOpen ? "opening" : "closing")
                                  : NormalizedOpening < 0.03f ? "closed"
                                  : NormalizedOpening > 0.97f ? "open" : "ajar";

        private void Awake()
        {
            hinge = GetComponent<HingeJoint>();
        }

        /// <summary>Writes the recommended joint settings. Called by the Editor scene builder;
        /// also available from the component's context menu.</summary>
        [ContextMenu("Apply Recommended Joint Configuration")]
        public void ApplyJointConfiguration() => ApplyJointConfiguration(null);

        public void ApplyJointConfiguration(Rigidbody connectedBody)
        {
            HingeJoint h = GetComponent<HingeJoint>();
            h.connectedBody = connectedBody;           // null = hinge fixed to the world (the wall)
            h.autoConfigureConnectedAnchor = true;
            h.anchor = Vector3.zero;                   // pivot = the Door root origin (the hinge line)
            h.axis = hingeAxis.normalized;             // rotation axis (local space)
            h.useLimits = true;
            h.limits = new JointLimits { min = minAngle, max = maxAngle, bounciness = 0f };
            h.useSpring = false;
            h.useMotor = false;
            h.enableCollision = false;
        }

        /// <summary>Open if closed, close if open/ajar-closing.</summary>
        public void ToggleDoor()
        {
            if (hinge == null) return;
            targetOpen = !(MotorRunning ? targetOpen : NormalizedOpening > 0.5f);
            float speed = (targetOpen ? motorSpeed : -motorSpeed) * (invertMotor ? -1f : 1f);
            hinge.motor = new JointMotor { targetVelocity = speed, force = motorForce, freeSpin = false };
            hinge.useMotor = true;
        }

        private void FixedUpdate()
        {
            if (hinge == null || !hinge.useMotor) return;
            // Stop the motor when the limit is reached so it does not keep pushing against it.
            if (targetOpen && Angle >= maxAngle - stopTolerance) hinge.useMotor = false;
            else if (!targetOpen && Angle <= minAngle + stopTolerance) hinge.useMotor = false;
        }

        private void Update()
        {
            if (InputCompat.KeyDown(HotKey.ToggleDoor)) ToggleDoor();
        }
    }
}
