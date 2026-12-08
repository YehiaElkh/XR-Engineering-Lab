// =====================================================================================
//  ConveyorBelt.cs
//  Responsibility: carry any dynamic Rigidbody resting on the belt surface along
//  `direction`, at a speed commanded by the LeverController (Value * maxSpeed).
//  Method: while a body touches the belt (OnCollisionStay) we accelerate it toward the
//  belt speed. Friction from the belt PhysicsMaterial does the rest -> a physically
//  plausible transport that reacts to mass, friction and collisions.
// =====================================================================================
using UnityEngine;

namespace TP4
{
    [DisallowMultipleComponent]
    public class ConveyorBelt : MonoBehaviour
    {
        [SerializeField] private LeverController lever;
        [SerializeField] private Vector3 direction = Vector3.right;   // world direction of +1 lever
        [SerializeField] private float maxSpeed = 0.6f;               // m/s at full lever
        [SerializeField] private float grip = 12f;                    // 1/s, how fast bodies reach belt speed
        [Tooltip("Optional light that turns green when the belt runs, red when stopped.")]
        [SerializeField] private Renderer indicator;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private MaterialPropertyBlock block;
        private Vector3 worldDirection;
        private float beltSpeed;
        private int lastState = int.MinValue;

        public float BeltSpeed => beltSpeed;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            worldDirection = direction.normalized;
            if (lever == null) lever = FindFirstObjectByType<LeverController>(); // Unity 6 API
            if (lever == null) Debug.LogWarning("[ConveyorBelt] No LeverController found: the belt will stay stopped.", this);
        }

        private void FixedUpdate()
        {
            beltSpeed = lever != null ? lever.Value * maxSpeed : 0f;
            int state = beltSpeed > 0f ? 1 : beltSpeed < 0f ? -1 : 0;
            if (state != lastState) { lastState = state; UpdateIndicator(state); }
        }

        private void OnCollisionStay(Collision collision)
        {
            Rigidbody body = collision.rigidbody;
            if (body == null || body.isKinematic || beltSpeed == 0f) return;

            float current = Vector3.Dot(body.linearVelocity, worldDirection);
            float error = beltSpeed - current;
            body.AddForce(worldDirection * (error * grip), ForceMode.Acceleration);
        }

        private void UpdateIndicator(int state)
        {
            if (indicator == null) return;
            Color c = state == 0 ? new Color(0.9f, 0.1f, 0.1f) : state > 0 ? new Color(0.1f, 0.9f, 0.2f) : new Color(1f, 0.6f, 0.1f);
            indicator.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            block.SetColor(ColorId, c);
            indicator.SetPropertyBlock(block);
        }
    }
}
