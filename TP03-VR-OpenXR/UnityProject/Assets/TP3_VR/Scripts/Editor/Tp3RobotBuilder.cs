using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TP3VR.EditorTools
{
    public sealed class RobotBuildResult
    {
        public RobotArmController Arm;
        public Transform Tcp;
    }

    /// <summary>
    /// Builds the simplified 4-joint arm from primitives.
    /// Hierarchy: Base > J1 (Y) > J2 Shoulder (X) > J3 Elbow (X) > J4 Wrist (X) > EndEffector > TCP.
    /// No inverse kinematics: joints are rotated directly.
    /// </summary>
    public static class Tp3RobotBuilder
    {
        public static RobotBuildResult Build(Transform parent, Vector3 worldPosition, float yawDegrees)
        {
            var orange = Tp3Assets.Mat("Robot_Orange", new Color(1f, 0.45f, 0.05f), 0.2f, 0.5f);
            var dark = Tp3Assets.Mat("Robot_DarkGrey", new Color(0.18f, 0.18f, 0.2f), 0.5f, 0.5f);
            var light = Tp3Assets.Mat("Robot_Silver", new Color(0.75f, 0.77f, 0.8f), 0.7f, 0.6f);

            var rootGo = new GameObject("RobotArm_Simplified");
            rootGo.transform.SetParent(parent, false);
            rootGo.transform.SetPositionAndRotation(worldPosition, Quaternion.Euler(0, yawDegrees, 0));
            var rb = rootGo.AddComponent<Rigidbody>();   // kinematic root => moving child colliders are a compound collider
            rb.isKinematic = true; rb.useGravity = false;
            var arm = rootGo.AddComponent<RobotArmController>();
            var root = rootGo.transform;

            // Fixed base
            Tp3Assets.Cyl("Base", root, new Vector3(0, 0.05f, 0), 0.34f, 0.10f, dark);

            // J1 - base rotation (axis Y)
            var j1 = Tp3Assets.Group("J1_BaseRotation", root); j1.localPosition = new Vector3(0, 0.10f, 0);
            var turret = Tp3Assets.Cyl("Turret", j1, new Vector3(0, 0.08f, 0), 0.24f, 0.16f, orange);

            // J2 - shoulder (axis X)
            var j2 = Tp3Assets.Group("J2_Shoulder", j1); j2.localPosition = new Vector3(0, 0.20f, 0);
            var shoulder = Tp3Assets.Cyl("ShoulderHousing", j2, Vector3.zero, 0.16f, 0.22f, dark);
            shoulder.transform.localRotation = Quaternion.Euler(0, 0, 90);
            var upper = Tp3Assets.Prim(PrimitiveType.Cube, "UpperArm", j2, new Vector3(0, 0.225f, 0), new Vector3(0.10f, 0.45f, 0.10f), orange);

            // J3 - elbow (axis X)
            var j3 = Tp3Assets.Group("J3_Elbow", j2); j3.localPosition = new Vector3(0, 0.45f, 0);
            var elbow = Tp3Assets.Cyl("ElbowHousing", j3, Vector3.zero, 0.13f, 0.18f, dark);
            elbow.transform.localRotation = Quaternion.Euler(0, 0, 90);
            var fore = Tp3Assets.Prim(PrimitiveType.Cube, "Forearm", j3, new Vector3(0, 0.20f, 0), new Vector3(0.08f, 0.40f, 0.08f), orange);

            // J4 - wrist (axis X)
            var j4 = Tp3Assets.Group("J4_Wrist", j3); j4.localPosition = new Vector3(0, 0.40f, 0);
            var wrist = Tp3Assets.Cyl("WristHousing", j4, Vector3.zero, 0.09f, 0.12f, dark);
            wrist.transform.localRotation = Quaternion.Euler(0, 0, 90);

            // End effector (flange + two gripper fingers) and TCP
            var ee = Tp3Assets.Group("EndEffector", j4); ee.localPosition = new Vector3(0, 0.04f, 0);
            var flange = Tp3Assets.Cyl("Flange", ee, Vector3.zero, 0.10f, 0.04f, light);
            Tp3Assets.Prim(PrimitiveType.Cube, "FingerL", ee, new Vector3(-0.03f, 0.05f, 0), new Vector3(0.015f, 0.08f, 0.03f), light);
            Tp3Assets.Prim(PrimitiveType.Cube, "FingerR", ee, new Vector3(0.03f, 0.05f, 0), new Vector3(0.015f, 0.08f, 0.03f), light);

            var tcp = Tp3Assets.Group("TCP", ee); tcp.localPosition = new Vector3(0, 0.10f, 0);
            tcp.gameObject.AddComponent<TcpMarker>();
            Tp3Assets.AxisArms(tcp, 0.08f, 0.008f);
            Tp3Assets.Prim(PrimitiveType.Sphere, "TCP_Point", tcp, Vector3.zero, Vector3.one * 0.02f,
                           Tp3Assets.Mat("TCP_Point", Color.white), false);

            // Joint components
            var jj1 = Setup(j1, "J1 Base", Vector3.up, -170, 170, 0, turret);
            var jj2 = Setup(j2, "J2 Epaule", Vector3.right, -100, 100, 30, shoulder, upper);
            var jj3 = Setup(j3, "J3 Coude", Vector3.right, -140, 140, 70, elbow, fore);
            var jj4 = Setup(j4, "J4 Poignet", Vector3.right, -120, 120, 80, wrist, flange);
            arm.Configure(new[] { jj1, jj2, jj3, jj4 });

            // Ray-selectable links
            MakeSelectable(turret, arm, jj1);
            MakeSelectable(shoulder, arm, jj2); MakeSelectable(upper, arm, jj2);
            MakeSelectable(elbow, arm, jj3); MakeSelectable(fore, arm, jj3);
            MakeSelectable(wrist, arm, jj4); MakeSelectable(flange, arm, jj4);

            return new RobotBuildResult { Arm = arm, Tcp = tcp };
        }

        private static RobotJoint Setup(Transform pivot, string name, Vector3 axis, float min, float max, float initial,
                                        params GameObject[] visuals)
        {
            var joint = pivot.gameObject.AddComponent<RobotJoint>();
            var renderers = new Renderer[visuals.Length];
            for (int i = 0; i < visuals.Length; i++) renderers[i] = visuals[i].GetComponent<Renderer>();
            joint.Configure(name, axis, min, max, initial, renderers);
            return joint;
        }

        private static void MakeSelectable(GameObject link, RobotArmController arm, RobotJoint joint)
        {
            var sel = link.AddComponent<RobotJointSelectable>();   // RequireComponent adds XRSimpleInteractable
            sel.Configure(arm, joint);
        }
    }
}
