// =====================================================================================
//  InputCompat.cs
//  Responsibility: ONE tiny wrapper so the project compiles and runs whether the Unity 6
//  project uses the legacy Input Manager, the new Input System package, or "Both"
//  (Project Settings > Player > Active Input Handling).
//  Every other script reads the mouse/keyboard ONLY through this class.
// =====================================================================================
using UnityEngine;
#if !ENABLE_LEGACY_INPUT_MANAGER && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TP4
{
    /// <summary>Logical keys used by the project (decoupled from the physical key code).</summary>
    public enum HotKey
    {
        ToggleDoor,          // O
        ResetPieces,         // R
        ToggleHud,           // H
        TogglePhysicsTiming, // F3
        FocusWorkstation,    // 1
        FocusTestCell,       // 2
        Cancel               // Esc
    }

    public static class InputCompat
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        public static Vector2 PointerPosition => Input.mousePosition;
        public static bool PrimaryDown => Input.GetMouseButtonDown(0);
        public static bool PrimaryHeld => Input.GetMouseButton(0);
        public static bool SecondaryHeld => Input.GetMouseButton(1);

        /// <summary>Scroll direction normalised to -1, 0 or +1 (one notch = one unit).</summary>
        public static float ScrollSign => Mathf.Sign(Input.mouseScrollDelta.y) * (Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f ? 1f : 0f);

        public static bool KeyDown(HotKey key)
        {
            switch (key)
            {
                case HotKey.ToggleDoor: return Input.GetKeyDown(KeyCode.O);
                case HotKey.ResetPieces: return Input.GetKeyDown(KeyCode.R);
                case HotKey.ToggleHud: return Input.GetKeyDown(KeyCode.H);
                case HotKey.TogglePhysicsTiming: return Input.GetKeyDown(KeyCode.F3);
                case HotKey.FocusWorkstation: return Input.GetKeyDown(KeyCode.Alpha1);
                case HotKey.FocusTestCell: return Input.GetKeyDown(KeyCode.Alpha2);
                case HotKey.Cancel: return Input.GetKeyDown(KeyCode.Escape);
                default: return false;
            }
        }
#elif ENABLE_INPUT_SYSTEM
        public static Vector2 PointerPosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static bool PrimaryDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool PrimaryHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool SecondaryHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;

        public static float ScrollSign
        {
            get
            {
                if (Mouse.current == null) return 0f;
                float y = Mouse.current.scroll.ReadValue().y;
                return Mathf.Abs(y) > 0.01f ? Mathf.Sign(y) : 0f;
            }
        }

        public static bool KeyDown(HotKey key)
        {
            Keyboard k = Keyboard.current;
            if (k == null) return false;
            switch (key)
            {
                case HotKey.ToggleDoor: return k.oKey.wasPressedThisFrame;
                case HotKey.ResetPieces: return k.rKey.wasPressedThisFrame;
                case HotKey.ToggleHud: return k.hKey.wasPressedThisFrame;
                case HotKey.TogglePhysicsTiming: return k.f3Key.wasPressedThisFrame;
                case HotKey.FocusWorkstation: return k.digit1Key.wasPressedThisFrame;
                case HotKey.FocusTestCell: return k.digit2Key.wasPressedThisFrame;
                case HotKey.Cancel: return k.escapeKey.wasPressedThisFrame;
                default: return false;
            }
        }
#else
        public static Vector2 PointerPosition => Vector2.zero;
        public static bool PrimaryDown => false;
        public static bool PrimaryHeld => false;
        public static bool SecondaryHeld => false;
        public static float ScrollSign => 0f;
        public static bool KeyDown(HotKey key) => false;
#endif
    }
}
