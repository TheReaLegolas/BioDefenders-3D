using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PathogenCommander.EngineTest
{
    /// <summary>
    /// Reads keyboard and mouse through whichever input system the project uses
    /// (Unity 6 templates may use the new Input System, older settings use the old Input Manager).
    /// Mouse movement is scaled so both systems feel the same.
    /// </summary>
    public static class InputShim
    {
#if ENABLE_INPUT_SYSTEM
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;

        public static Vector2 Move()
        {
            if (K == null) return Vector2.zero;
            float x = (K.dKey.isPressed ? 1f : 0f) - (K.aKey.isPressed ? 1f : 0f);
            float y = (K.wKey.isPressed ? 1f : 0f) - (K.sKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        public static Vector2 LookDelta() => M == null ? Vector2.zero : M.delta.ReadValue() * 0.1f;
        public static bool Sprint => K != null && K.leftShiftKey.isPressed;
        public static bool JumpDown => K != null && K.spaceKey.wasPressedThisFrame;
        public static bool FireDown => M != null && M.leftButton.wasPressedThisFrame;
        public static bool RecallHeld => M != null && M.rightButton.isPressed;
        public static bool HoldToggleDown => K != null && K.gKey.wasPressedThisFrame;
        public static bool SpawnDown => K != null && K.nKey.wasPressedThisFrame;
        public static bool ClearDown => K != null && K.cKey.wasPressedThisFrame;
        public static bool BenchmarkDown => K != null && K.bKey.wasPressedThisFrame;
        public static bool HudToggleDown => K != null && K.hKey.wasPressedThisFrame;
        public static bool EscapeDown => K != null && K.escapeKey.wasPressedThisFrame;
#else
        public static Vector2 Move()
        {
            float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        public static Vector2 LookDelta() => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        public static bool Sprint => Input.GetKey(KeyCode.LeftShift);
        public static bool JumpDown => Input.GetKeyDown(KeyCode.Space);
        public static bool FireDown => Input.GetMouseButtonDown(0);
        public static bool RecallHeld => Input.GetMouseButton(1);
        public static bool HoldToggleDown => Input.GetKeyDown(KeyCode.G);
        public static bool SpawnDown => Input.GetKeyDown(KeyCode.N);
        public static bool ClearDown => Input.GetKeyDown(KeyCode.C);
        public static bool BenchmarkDown => Input.GetKeyDown(KeyCode.B);
        public static bool HudToggleDown => Input.GetKeyDown(KeyCode.H);
        public static bool EscapeDown => Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
