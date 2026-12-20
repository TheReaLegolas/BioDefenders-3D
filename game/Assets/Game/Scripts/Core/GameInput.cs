using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PathogenCommander
{
    /// <summary>
    /// Keyboard and mouse for the controls in design doc section 5.
    /// Works with the new Input System (what the project uses) and the old Input Manager.
    /// All key choices live here, so changing a key is a one-line edit.
    /// </summary>
    public static class GameInput
    {
        /// <summary>Set false while a menu is open, so clicks don't fire units.</summary>
        public static bool GameplayEnabled = true;

        /// <summary>The player's own mouse sensitivity (x the Commander settings value). Saved on this computer.</summary>
        public static float SensitivityMultiplier
        {
            get
            {
                if (sensitivity < 0f) sensitivity = PlayerPrefs.GetFloat("mouse_sensitivity", 1f);
                return sensitivity;
            }
            set
            {
                sensitivity = Mathf.Clamp(value, 0.2f, 3f);
                PlayerPrefs.SetFloat("mouse_sensitivity", sensitivity);
            }
        }
        static float sensitivity = -1f;

#if ENABLE_INPUT_SYSTEM
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static bool Held(System.Func<Keyboard, UnityEngine.InputSystem.Controls.KeyControl> key) => K != null && key(K).isPressed;
        static bool Down(System.Func<Keyboard, UnityEngine.InputSystem.Controls.KeyControl> key) => K != null && key(K).wasPressedThisFrame;

        public static Vector2 Move()
        {
            if (!GameplayEnabled || K == null) return Vector2.zero;
            float x = (K.dKey.isPressed ? 1f : 0f) - (K.aKey.isPressed ? 1f : 0f);
            float y = (K.wKey.isPressed ? 1f : 0f) - (K.sKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        public static Vector2 LookDelta() => !GameplayEnabled || M == null ? Vector2.zero : M.delta.ReadValue() * 0.1f;
        public static bool Sprint => GameplayEnabled && Held(k => k.leftShiftKey);
        /// <summary>Editor-only debug keys F8-F11 (DebugKeys). n = 8..11.</summary>
        public static bool DebugKeyDown(int n) => n switch
        {
            8 => Down(k => k.f8Key), 9 => Down(k => k.f9Key), 10 => Down(k => k.f10Key), 11 => Down(k => k.f11Key), _ => false,
        };
        public static bool ShiftHeld => Held(k => k.leftShiftKey) || Held(k => k.rightShiftKey);
        /// <summary>F3: the performance overlay (works in the build too).</summary>
        public static bool PerfToggleDown => Down(k => k.f3Key);
        public static bool JumpDown => GameplayEnabled && Down(k => k.spaceKey);
        public static bool FireDown => GameplayEnabled && M != null && M.leftButton.wasPressedThisFrame;
        public static bool RecallHeld => GameplayEnabled && M != null && M.rightButton.isPressed;
        public static bool MeleeDown => GameplayEnabled && Down(k => k.qKey);
        /// <summary>E: the HA hook (an item, works with every gun).</summary>
        public static bool HookDown => GameplayEnabled && Down(k => k.eKey);
        /// <summary>R: call every unit nearby back.</summary>
        public static bool RecallDown => GameplayEnabled && Down(k => k.rKey);
        /// <summary>F: switch to the next strain (flu, mutant, drifted).</summary>
        public static bool StrainCycleDown => GameplayEnabled && Down(k => k.fKey);
        /// <summary>Right click: the current gun's special.</summary>
        public static bool SpecialDown => GameplayEnabled && M != null && M.rightButton.wasPressedThisFrame;
        /// <summary>Left mouse held (automatic fire for guns that allow it).</summary>
        public static bool FireHeld => GameplayEnabled && M != null && M.leftButton.isPressed;
        public static bool HoldToggleDown => GameplayEnabled && Down(k => k.gKey);
        public static bool TabDown => Down(k => k.tabKey);
        public static bool EscapeDown => Down(k => k.escapeKey);
        public static bool AnyClickDown => M != null && M.leftButton.wasPressedThisFrame;

        /// <summary>0-3 for keys 1-4 pressed this frame, otherwise -1.</summary>
        public static int GunKeyDown()
        {
            if (!GameplayEnabled || K == null) return -1;
            if (K.digit1Key.wasPressedThisFrame) return 0;
            if (K.digit2Key.wasPressedThisFrame) return 1;
            if (K.digit3Key.wasPressedThisFrame) return 2;
            if (K.digit4Key.wasPressedThisFrame) return 3;
            return -1;
        }
#else
        public static Vector2 Move()
        {
            if (!GameplayEnabled) return Vector2.zero;
            float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        public static Vector2 LookDelta() => !GameplayEnabled ? Vector2.zero : new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        public static bool Sprint => GameplayEnabled && Input.GetKey(KeyCode.LeftShift);
        public static bool DebugKeyDown(int n) => n >= 8 && n <= 11 && Input.GetKeyDown(KeyCode.F8 + (n - 8));
        public static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        public static bool PerfToggleDown => Input.GetKeyDown(KeyCode.F3);
        public static bool JumpDown => GameplayEnabled && Input.GetKeyDown(KeyCode.Space);
        public static bool FireDown => GameplayEnabled && Input.GetMouseButtonDown(0);
        public static bool RecallHeld => GameplayEnabled && Input.GetMouseButton(1);
        public static bool MeleeDown => GameplayEnabled && Input.GetKeyDown(KeyCode.Q);
        public static bool HookDown => GameplayEnabled && Input.GetKeyDown(KeyCode.E);
        public static bool RecallDown => GameplayEnabled && Input.GetKeyDown(KeyCode.R);
        public static bool StrainCycleDown => GameplayEnabled && Input.GetKeyDown(KeyCode.F);
        public static bool SpecialDown => GameplayEnabled && Input.GetMouseButtonDown(1);
        public static bool FireHeld => GameplayEnabled && Input.GetMouseButton(0);
        public static bool HoldToggleDown => GameplayEnabled && Input.GetKeyDown(KeyCode.G);
        public static bool TabDown => Input.GetKeyDown(KeyCode.Tab);
        public static bool EscapeDown => Input.GetKeyDown(KeyCode.Escape);
        public static bool AnyClickDown => Input.GetMouseButtonDown(0);

        public static int GunKeyDown()
        {
            if (!GameplayEnabled) return -1;
            if (Input.GetKeyDown(KeyCode.Alpha1)) return 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return 1;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return 2;
            if (Input.GetKeyDown(KeyCode.Alpha4)) return 3;
            return -1;
        }
#endif
    }
}
