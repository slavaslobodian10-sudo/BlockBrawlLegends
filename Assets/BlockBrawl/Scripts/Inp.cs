using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BlockBrawl
{
    /// <summary>Input wrapper: works with the new Input System or the old Input Manager. Keyboard+mouse and gamepad.</summary>
    public static class Inp
    {
#if ENABLE_INPUT_SYSTEM
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad G => Gamepad.current;

        public static Vector2 Move()
        {
            Vector2 v = Vector2.zero;
            if (K != null)
            {
                v.x = (K.dKey.isPressed || K.rightArrowKey.isPressed ? 1 : 0) - (K.aKey.isPressed || K.leftArrowKey.isPressed ? 1 : 0);
                v.y = (K.wKey.isPressed || K.upArrowKey.isPressed ? 1 : 0) - (K.sKey.isPressed || K.downArrowKey.isPressed ? 1 : 0);
            }
            if (G != null)
            {
                Vector2 s = G.leftStick.ReadValue();
                if (s.sqrMagnitude > 0.04f) v = s;
            }
            return Vector2.ClampMagnitude(v, 1f);
        }

        public static Vector2 Look()
        {
            Vector2 v = Vector2.zero;
            if (M != null) v += M.delta.ReadValue() * 0.1f;
            if (G != null)
            {
                Vector2 s = G.rightStick.ReadValue();
                if (s.sqrMagnitude > 0.02f) v += s * 220f * Time.unscaledDeltaTime;
            }
            return v;
        }

        public static float Scroll() => M != null ? M.scroll.ReadValue().y / 120f : 0f;
        public static bool Jump() => (K != null && K.spaceKey.wasPressedThisFrame) || (G != null && G.buttonSouth.wasPressedThisFrame);
        public static bool Attack() => (M != null && M.leftButton.wasPressedThisFrame) || (G != null && G.buttonWest.wasPressedThisFrame);
        public static bool AttackHeld() => (M != null && M.leftButton.isPressed) || (G != null && G.buttonWest.isPressed);
        public static bool Heavy() => (M != null && M.rightButton.wasPressedThisFrame) || (G != null && G.buttonNorth.wasPressedThisFrame);
        public static bool Special() => (K != null && K.qKey.wasPressedThisFrame) || (G != null && G.rightShoulder.wasPressedThisFrame);
        public static bool Ultimate() => (K != null && K.rKey.wasPressedThisFrame) || (G != null && G.leftShoulder.wasPressedThisFrame);
        public static bool Dash() => (K != null && (K.leftShiftKey.wasPressedThisFrame || K.eKey.wasPressedThisFrame)) || (G != null && G.buttonEast.wasPressedThisFrame);
        public static bool Block() => (K != null && (K.fKey.isPressed || K.leftCtrlKey.isPressed)) || (G != null && G.leftTrigger.ReadValue() > 0.5f);
        public static bool Pause() => (K != null && (K.escapeKey.wasPressedThisFrame || K.pKey.wasPressedThisFrame)) || (G != null && G.startButton.wasPressedThisFrame);
        public static bool Tab() => K != null && K.tabKey.wasPressedThisFrame;
#else
        public static Vector2 Move() => Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        public static Vector2 Look() => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        public static float Scroll() => Input.mouseScrollDelta.y;
        public static bool Jump() => Input.GetKeyDown(KeyCode.Space);
        public static bool Attack() => Input.GetMouseButtonDown(0);
        public static bool AttackHeld() => Input.GetMouseButton(0);
        public static bool Heavy() => Input.GetMouseButtonDown(1);
        public static bool Special() => Input.GetKeyDown(KeyCode.Q);
        public static bool Ultimate() => Input.GetKeyDown(KeyCode.R);
        public static bool Dash() => Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.E);
        public static bool Block() => Input.GetKey(KeyCode.F) || Input.GetKey(KeyCode.LeftControl);
        public static bool Pause() => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        public static bool Tab() => Input.GetKeyDown(KeyCode.Tab);
#endif
    }
}
