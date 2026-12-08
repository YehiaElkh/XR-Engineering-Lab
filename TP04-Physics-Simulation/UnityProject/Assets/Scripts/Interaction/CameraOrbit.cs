// =====================================================================================
//  CameraOrbit.cs
//  Responsibility: view the workstation. Right mouse drag = orbit, mouse wheel = zoom
//  (wheel is ignored while a piece is being carried, because it then changes its height).
//  Keys 1 / 2 smoothly refocus on the workstation / the experiment test cell.
// =====================================================================================
using UnityEngine;

namespace TP4
{
    [DisallowMultipleComponent]
    public class CameraOrbit : MonoBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private Transform workstationFocus;
        [SerializeField] private Transform testCellFocus;
        [SerializeField] private ObjectGrabber grabber;

        [Header("Orbit")]
        [SerializeField] private float yaw = 0f;
        [SerializeField] private float pitch = 25f;
        [SerializeField] private float distance = 4.6f;
        [SerializeField] private Vector2 pitchRange = new Vector2(5f, 85f);
        [SerializeField] private Vector2 distanceRange = new Vector2(1.2f, 14f);
        [SerializeField] private float rotateSpeed = 0.25f;
        [SerializeField] private float zoomStep = 0.35f;
        [SerializeField] private float focusSmoothing = 6f;

        private Transform focusTarget;
        private Vector3 pivotPosition;
        private Vector2 lastPointer;

        private void Start()
        {
            if (grabber == null) grabber = GetComponent<ObjectGrabber>();
            focusTarget = pivot != null ? pivot : workstationFocus;
            pivotPosition = focusTarget != null ? focusTarget.position : Vector3.zero;
            lastPointer = InputCompat.PointerPosition;
        }

        public void FocusWorkstation() { if (workstationFocus != null) focusTarget = workstationFocus; }
        public void FocusTestCell() { if (testCellFocus != null) focusTarget = testCellFocus; }

        private void Update()
        {
            Vector2 pointer = InputCompat.PointerPosition;
            bool overHud = InteractionUI.IsPointerOverHud(pointer);

            if (InputCompat.KeyDown(HotKey.FocusWorkstation)) FocusWorkstation();
            if (InputCompat.KeyDown(HotKey.FocusTestCell)) FocusTestCell();

            if (InputCompat.SecondaryHeld && !overHud)
            {
                Vector2 delta = pointer - lastPointer;
                yaw += delta.x * rotateSpeed;
                pitch = Mathf.Clamp(pitch - delta.y * rotateSpeed, pitchRange.x, pitchRange.y);
            }
            lastPointer = pointer;

            bool holding = grabber != null && grabber.IsHolding;
            if (!holding && !overHud)
                distance = Mathf.Clamp(distance - InputCompat.ScrollSign * zoomStep, distanceRange.x, distanceRange.y);
        }

        // Camera work is done in LateUpdate so it follows the final positions of the frame.
        private void LateUpdate()
        {
            if (focusTarget != null)
                pivotPosition = Vector3.Lerp(pivotPosition, focusTarget.position, 1f - Mathf.Exp(-focusSmoothing * Time.unscaledDeltaTime));

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.rotation = rotation;
            transform.position = pivotPosition - rotation * Vector3.forward * distance;
        }
    }
}
