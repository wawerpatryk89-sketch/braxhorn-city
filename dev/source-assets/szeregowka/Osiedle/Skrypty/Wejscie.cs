using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Osiedle
{
    /// <summary>Klawiatura i mysz. Działa ze starym Input Managerem i z nowym Input System.</summary>
    public static class Wejscie
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static Keyboard K { get { return Keyboard.current; } }
        static Mouse M { get { return Mouse.current; } }
        static float Os(bool plus, bool minus) { return (plus ? 1f : 0f) - (minus ? 1f : 0f); }

        public static Vector2 Ruch { get { return K == null ? Vector2.zero : new Vector2(Os(K.dKey.isPressed || K.rightArrowKey.isPressed, K.aKey.isPressed || K.leftArrowKey.isPressed), Os(K.wKey.isPressed || K.upArrowKey.isPressed, K.sKey.isPressed || K.downArrowKey.isPressed)); } }
        public static Vector2 Mysz { get { return M == null ? Vector2.zero : M.delta.ReadValue() * 0.05f; } }
        public static bool Uzyj { get { return K != null && K.eKey.wasPressedThisFrame; } }
        public static bool Skok { get { return K != null && K.spaceKey.wasPressedThisFrame; } }
        public static bool Bieg { get { return K != null && K.leftShiftKey.isPressed; } }
        public static bool Kucnij { get { return K != null && K.leftCtrlKey.isPressed; } }
        public static bool Rzut { get { return M != null && M.leftButton.wasPressedThisFrame; } }
        public static bool Latarka { get { return K != null && K.fKey.wasPressedThisFrame; } }
        public static bool NocDzien { get { return K != null && K.nKey.wasPressedThisFrame; } }
        public static bool Kursor { get { return K != null && K.escapeKey.wasPressedThisFrame; } }
#else
        public static Vector2 Ruch { get { return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); } }
        public static Vector2 Mysz { get { return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")); } }
        public static bool Uzyj { get { return Input.GetKeyDown(KeyCode.E); } }
        public static bool Skok { get { return Input.GetKeyDown(KeyCode.Space); } }
        public static bool Bieg { get { return Input.GetKey(KeyCode.LeftShift); } }
        public static bool Kucnij { get { return Input.GetKey(KeyCode.LeftControl); } }
        public static bool Rzut { get { return Input.GetMouseButtonDown(0); } }
        public static bool Latarka { get { return Input.GetKeyDown(KeyCode.F); } }
        public static bool NocDzien { get { return Input.GetKeyDown(KeyCode.N); } }
        public static bool Kursor { get { return Input.GetKeyDown(KeyCode.Escape); } }
#endif
    }
}
