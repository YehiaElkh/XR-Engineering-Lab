using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TP3VR
{
    /// <summary>
    /// Keyboard control of the arm's joints (direct joint rotation, NO inverse kinematics).
    /// 1..4 = select joint, Up/Down = rotate, Home = back to initial pose.
    /// A joint can also be selected with an XR ray (see RobotJointSelectable).
    /// </summary>
    public class RobotArmController : MonoBehaviour
    {
        [SerializeField] private RobotJoint[] joints = new RobotJoint[0];
        [SerializeField] private float degreesPerSecond = 45f;

        private int _index;

        public RobotJoint[] Joints => joints;
        public RobotJoint Selected => joints.Length > 0 ? joints[_index] : null;

        public void Configure(RobotJoint[] jointList) => joints = jointList;

        private void Start() => SelectJoint(0);

        public void SelectJoint(int index)
        {
            if (joints.Length == 0) return;
            _index = Mathf.Clamp(index, 0, joints.Length - 1);
            for (int i = 0; i < joints.Length; i++) joints[i].SetSelected(i == _index);
        }

        public void SelectJoint(RobotJoint joint)
        {
            int i = Array.IndexOf(joints, joint);
            if (i >= 0) SelectJoint(i);
        }

        public void ResetPose()
        {
            foreach (var j in joints) j.ResetToInitial();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || joints.Length == 0) return;

            for (int i = 0; i < joints.Length && i < 9; i++)
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) SelectJoint(i);

            float dir = (kb.pageUpKey.isPressed ? 1f : 0f) - (kb.pageDownKey.isPressed ? 1f : 0f);
            if (dir != 0f) Selected.Nudge(dir * degreesPerSecond * Time.deltaTime);

            if (kb.homeKey.wasPressedThisFrame) ResetPose();
        }
    }
}
