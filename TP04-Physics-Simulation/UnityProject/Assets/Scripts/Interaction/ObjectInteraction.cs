// =====================================================================================
//  ObjectInteraction.cs
//  Responsibility: marks a Rigidbody as "pickable with the mouse" and provides
//    - its display name and drag mode (FreeBody for pieces, Articulated for door/lever),
//    - visual feedback (hover / selected tint, done with a MaterialPropertyBlock so the
//      shared material asset is never modified),
//    - a safety net that puts the piece back if it falls out of the world,
//    - collision statistics (last impact speed, global collision counter).
//  It does NOT move anything: the ObjectGrabber does that.
// =====================================================================================
using System.Collections.Generic;
using UnityEngine;

namespace TP4
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class ObjectInteraction : MonoBehaviour
    {
        public enum DragMode
        {
            /// <summary>Loose piece: velocity-driven carrying (stable, no rotation, no tunnelling).</summary>
            FreeBody,
            /// <summary>Part of a mechanism (door, lever): a spring force is applied at the grab point
            /// and the Joint decides which motion is possible.</summary>
            Articulated
        }

        public enum VisualState { None, Hover, Selected }

        [Header("Identity")]
        [SerializeField] private string displayName = "Object";
        [SerializeField] private DragMode dragMode = DragMode.FreeBody;

        [Header("Feedback")]
        [SerializeField] private Color hoverTint = new Color(1f, 0.92f, 0.3f, 1f);
        [SerializeField] private Color selectedTint = new Color(0.2f, 0.9f, 1f, 1f);
        [SerializeField, Range(0f, 1f)] private float tintStrength = 0.55f;

        [Header("Safety")]
        [Tooltip("If the body falls below this world height it is moved back to its start pose.")]
        [SerializeField] private float fallResetHeight = -3f;

        /// <summary>All interactive objects (used by the "reset pieces" command).</summary>
        public static readonly List<ObjectInteraction> All = new List<ObjectInteraction>(32);

        public string DisplayName => displayName;
        public DragMode Mode => dragMode;
        public Rigidbody Body { get; private set; }
        public float LastImpactSpeed { get; private set; }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP / HDRP
        private static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

        private Renderer[] renderers;
        private Color[] baseColors;
        private MaterialPropertyBlock block;
        private Vector3 startPosition;
        private Quaternion startRotation;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();

            // Remember each renderer's original colour so the tint is a blend, not a replacement.
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                Material m = renderers[i].sharedMaterial;
                if (m == null) baseColors[i] = Color.white;
                else if (m.HasProperty(BaseColorId)) baseColors[i] = m.GetColor(BaseColorId);
                else if (m.HasProperty(ColorId)) baseColors[i] = m.GetColor(ColorId);
                else baseColors[i] = Color.white;
            }

            startPosition = Body.position;
            startRotation = Body.rotation;
        }

        private void OnEnable()
        {
            All.Add(this);
            PerformanceMonitor.Register(Body != null ? Body : GetComponent<Rigidbody>());
        }

        private void OnDisable()
        {
            All.Remove(this);
            PerformanceMonitor.Unregister(Body);
        }

        // Physics-related checks belong in FixedUpdate (runs in step with the physics engine).
        private void FixedUpdate()
        {
            if (dragMode == DragMode.FreeBody && Body.position.y < fallResetHeight)
                ResetToStart();
        }

        private void OnCollisionEnter(Collision collision)
        {
            LastImpactSpeed = collision.relativeVelocity.magnitude;
            PerformanceMonitor.NotifyCollision();
        }

        /// <summary>Applies the hover / selected tint (None removes it).</summary>
        public void SetVisualState(VisualState state)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (state == VisualState.None) { r.SetPropertyBlock(null); continue; }

                Color tint = state == VisualState.Selected ? selectedTint : hoverTint;
                Color c = Color.Lerp(baseColors[i], tint, tintStrength);
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                block.SetColor(ColorId, c);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>Teleports a loose piece back to where it was when the scene started.</summary>
        public void ResetToStart()
        {
            if (dragMode != DragMode.FreeBody) return; // never teleport a jointed mechanism
            Body.linearVelocity = Vector3.zero;   // Unity 6 name (was Rigidbody.velocity)
            Body.angularVelocity = Vector3.zero;
            Body.position = startPosition;
            Body.rotation = startRotation;
            Body.WakeUp();
        }

        public static void ResetAll()
        {
            for (int i = 0; i < All.Count; i++) All[i].ResetToStart();
        }
    }
}
