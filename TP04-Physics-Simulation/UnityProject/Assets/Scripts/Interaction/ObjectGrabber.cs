// =====================================================================================
//  ObjectGrabber.cs   (TP4 - Part 2: grab / drag / drop with Physics.Raycast)
//  Attach to the Main Camera.
//
//  Flow:
//    Update()       -> read the mouse, cast a ray from the camera through the cursor,
//                      find the ObjectInteraction under it (hover), start / stop grabbing.
//    FixedUpdate()  -> move the held Rigidbody (physics work must happen in FixedUpdate).
//
//  Two drag strategies:
//    FreeBody    : the body's velocity is set so the grab point chases a target on a
//                  horizontal plane. Gravity is off while held, rotation is cancelled,
//                  Continuous Dynamic CCD is enabled -> it collides with floor/table/other
//                  pieces and cannot tunnel through them. Mouse wheel changes the height.
//    Articulated : a mass-scaled spring-damper force is applied at the grab point on a
//                  camera-facing plane. The Joint (Hinge / Configurable) constrains the
//                  result, so you really "push the door" or "pull the lever".
// =====================================================================================
using System;
using UnityEngine;

namespace TP4
{
    [DisallowMultipleComponent]
    public class ObjectGrabber : MonoBehaviour
    {
        [Header("Raycast")]
        [SerializeField] private Camera cam;
        [SerializeField] private float maxPickDistance = 15f;
        [SerializeField] private LayerMask pickMask = ~0;

        [Header("FreeBody carrying")]
        [Tooltip("How aggressively the grab point chases the cursor (1/s).")]
        [SerializeField] private float followGain = 18f;
        [SerializeField] private float maxHoldSpeed = 10f;
        [Tooltip("Speed limit applied to the piece when released (prevents violent throws).")]
        [SerializeField] private float maxThrowSpeed = 3f;
        [SerializeField] private float liftAboveGrabPoint = 0.04f;
        [SerializeField] private float heightScrollStep = 0.04f;
        [SerializeField] private float floorHeight = 0f;

        [Header("Articulated dragging (door / lever)")]
        [Tooltip("Spring stiffness in 1/s^2 (force is multiplied by the body's mass).")]
        [SerializeField] private float articulatedSpring = 60f;
        [SerializeField] private float articulatedDamper = 20f;
        [Tooltip("Upper bound of the applied acceleration (m/s^2).")]
        [SerializeField] private float articulatedMaxAcceleration = 80f;

        public ObjectInteraction Hovered { get; private set; }
        public ObjectInteraction Selected { get; private set; }
        public bool IsHolding => held != null;
        public event Action<ObjectInteraction> SelectionChanged;

        // --- runtime state -------------------------------------------------------------
        private ObjectInteraction held;
        private Rigidbody heldBody;
        private Vector3 grabLocalPoint;       // grab point expressed in the body's local space
        private Vector3 targetPoint;          // where the grab point should be (world)
        private Plane dragPlane;
        private float planeHeight;            // FreeBody: current height of the drag plane
        private float minGrabPointY;          // FreeBody: lowest allowed Y for the grab point

        // saved Rigidbody settings, restored on release
        private bool savedUseGravity;
        private CollisionDetectionMode savedDetection;
        private float savedAngularDamping;

        private Collider lastHitCollider;     // cache to avoid GetComponentInParent each frame
        private ObjectInteraction lastHitInteraction;
        private RaycastHit hoverHit;

        private void Awake()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            if (cam == null) Debug.LogError("[ObjectGrabber] No camera found. Assign one in the Inspector.", this);
        }

        private void Update()
        {
            if (cam == null) return;

            Vector2 pointer = InputCompat.PointerPosition;
            bool overHud = InteractionUI.IsPointerOverHud(pointer);

            if (held == null)
            {
                UpdateHover(pointer, overHud);

                if (InputCompat.PrimaryDown && !overHud)
                {
                    if (Hovered != null) BeginGrab(Hovered, hoverHit);
                    else SetSelected(null); // click on empty space clears the selection
                }
            }
            else
            {
                if (!InputCompat.PrimaryHeld) { EndGrab(); return; }
                UpdateTarget(pointer);
            }
        }

        private void FixedUpdate()
        {
            if (held == null || heldBody == null) return;

            Vector3 grabPointWorld = heldBody.transform.TransformPoint(grabLocalPoint);

            if (held.Mode == ObjectInteraction.DragMode.FreeBody)
            {
                // Velocity-based carrying: respects collisions, ignores mass, no jitter.
                Vector3 v = (targetPoint - grabPointWorld) * followGain;
                heldBody.linearVelocity = Vector3.ClampMagnitude(v, maxHoldSpeed);
                heldBody.angularVelocity = Vector3.zero; // no unwanted rotation while carried
            }
            else
            {
                // Mass-scaled spring-damper at the grab point: F = m (k x - c v)
                Vector3 pointVelocity = heldBody.GetPointVelocity(grabPointWorld);
                Vector3 acceleration = articulatedSpring * (targetPoint - grabPointWorld) - articulatedDamper * pointVelocity;
                acceleration = Vector3.ClampMagnitude(acceleration, articulatedMaxAcceleration);
                heldBody.AddForceAtPosition(acceleration * heldBody.mass, grabPointWorld, ForceMode.Force);
            }
        }

        // ---------------------------------------------------------------------------------
        //  Hover (one raycast per frame)
        // ---------------------------------------------------------------------------------
        private void UpdateHover(Vector2 pointer, bool overHud)
        {
            ObjectInteraction found = null;

            if (!overHud)
            {
                Ray ray = cam.ScreenPointToRay(pointer);
                if (Physics.Raycast(ray, out RaycastHit hit, maxPickDistance, pickMask, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider != lastHitCollider)
                    {
                        lastHitCollider = hit.collider;
                        lastHitInteraction = hit.collider.GetComponentInParent<ObjectInteraction>();
                    }
                    found = lastHitInteraction;
                    hoverHit = hit;
                }
                else lastHitCollider = null;
            }

            if (found == Hovered) return;
            if (Hovered != null && Hovered != Selected) Hovered.SetVisualState(ObjectInteraction.VisualState.None);
            Hovered = found;
            if (Hovered != null && Hovered != Selected) Hovered.SetVisualState(ObjectInteraction.VisualState.Hover);
        }

        // ---------------------------------------------------------------------------------
        //  Grab / release
        // ---------------------------------------------------------------------------------
        private void BeginGrab(ObjectInteraction target, RaycastHit hit)
        {
            held = target;
            heldBody = target.Body;
            grabLocalPoint = heldBody.transform.InverseTransformPoint(hit.point);
            heldBody.WakeUp();
            SetSelected(target);

            if (target.Mode == ObjectInteraction.DragMode.FreeBody)
            {
                savedUseGravity = heldBody.useGravity;
                savedDetection = heldBody.collisionDetectionMode;
                savedAngularDamping = heldBody.angularDamping; // Unity 6 name (was angularDrag)

                heldBody.useGravity = false;
                heldBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                planeHeight = hit.point.y + liftAboveGrabPoint;
                dragPlane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));

                // Lowest allowed grab-point height = distance from the grab point to the bottom of the piece.
                float bottomOffset = hit.point.y - ComputeBounds(heldBody).min.y;
                minGrabPointY = floorHeight + bottomOffset + 0.005f;
            }
            else
            {
                // Camera-facing plane through the clicked point: natural for pushing a door / lever.
                dragPlane = new Plane(-cam.transform.forward, hit.point);
            }

            targetPoint = hit.point;
        }

        private void EndGrab()
        {
            if (held != null && held.Mode == ObjectInteraction.DragMode.FreeBody)
            {
                heldBody.useGravity = savedUseGravity;
                heldBody.collisionDetectionMode = savedDetection;
                heldBody.angularDamping = savedAngularDamping;
                heldBody.linearVelocity = Vector3.ClampMagnitude(heldBody.linearVelocity, maxThrowSpeed);
                heldBody.WakeUp();
            }
            held = null;
            heldBody = null;
            lastHitCollider = null; // force a fresh hover evaluation
        }

        private void UpdateTarget(Vector2 pointer)
        {
            if (held.Mode == ObjectInteraction.DragMode.FreeBody)
            {
                float scroll = InputCompat.ScrollSign;
                if (scroll != 0f)
                {
                    planeHeight = Mathf.Max(minGrabPointY, planeHeight + scroll * heightScrollStep);
                    dragPlane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));
                }
            }

            Ray ray = cam.ScreenPointToRay(pointer);
            if (dragPlane.Raycast(ray, out float distance))
            {
                targetPoint = ray.GetPoint(distance);
                if (held.Mode == ObjectInteraction.DragMode.FreeBody)
                    targetPoint.y = Mathf.Max(targetPoint.y, minGrabPointY); // never push into the floor
            }
        }

        private void SetSelected(ObjectInteraction value)
        {
            if (Selected == value) return;
            if (Selected != null) Selected.SetVisualState(ObjectInteraction.VisualState.None);
            Selected = value;
            if (Selected != null) Selected.SetVisualState(ObjectInteraction.VisualState.Selected);
            SelectionChanged?.Invoke(Selected);
        }

        /// <summary>Combined bounds of every collider of a body (called once per grab, so the array is fine).</summary>
        private static Bounds ComputeBounds(Rigidbody body)
        {
            Collider[] colliders = body.GetComponentsInChildren<Collider>();
            Bounds b = colliders.Length > 0 ? colliders[0].bounds : new Bounds(body.position, Vector3.one * 0.1f);
            for (int i = 1; i < colliders.Length; i++) b.Encapsulate(colliders[i].bounds);
            return b;
        }
    }
}
