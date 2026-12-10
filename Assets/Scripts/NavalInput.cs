using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NavalStrike
{
    // A single input adapter; scenes contain no required InputAction assets.
    // Works with the new Input System, and with legacy input if the package is unavailable.
    public static class NavalInput
    {
        public static bool GamepadConnected
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Gamepad.current != null;
#else
                return UnityEngine.Input.GetJoystickNames().Length > 0;
#endif
            }
        }

        public static float Throttle
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                float k = Keyboard.current == null ? 0f :
                    (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed ? 1f : 0f) -
                    (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed ? 1f : 0f);
                float g = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue().y : 0f;
                return Mathf.Abs(g) > .15f ? g : k;
#else
                return Input.GetAxisRaw("Vertical");
#endif
            }
        }
        public static float Steer
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                float k = Keyboard.current == null ? 0f :
                    (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed ? 1f : 0f) -
                    (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed ? 1f : 0f);
                float g = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue().x : 0f;
                return Mathf.Abs(g) > .15f ? g : k;
#else
                return Input.GetAxisRaw("Horizontal");
#endif
            }
        }
        public static Vector2 Look
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Vector2 m = Mouse.current == null ? Vector2.zero : Mouse.current.delta.ReadValue() * .10f;
                Vector2 g = Gamepad.current == null ? Vector2.zero : Gamepad.current.rightStick.ReadValue() * (120f * Time.unscaledDeltaTime);
                return m + g;
#else
                return new Vector2(Input.GetAxis("Mouse X") * 2f, Input.GetAxis("Mouse Y") * 2f);
#endif
            }
        }
        public static bool Fire
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
                       (Gamepad.current != null && Gamepad.current.rightTrigger.ReadValue() > .55f);
#else
                return Input.GetMouseButton(0) || Input.GetKey(KeyCode.JoystickButton7);
#endif
            }
        }
        public static bool ScopeHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return (Mouse.current != null && Mouse.current.rightButton.isPressed) ||
                       (Gamepad.current != null && Gamepad.current.leftTrigger.ReadValue() > .55f);
#else
                return Input.GetMouseButton(1) || Input.GetKey(KeyCode.JoystickButton6);
#endif
            }
        }
        // V5 optics: mouse wheel, Z/X keys, or gamepad D-pad adjust 3x/6x/12x zoom.
        // Returns +1 to magnify or -1 to zoom out (only on discrete changes).
        public static int ZoomStep
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
                bool zoomIn = (Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame) ||
                              (Gamepad.current != null && Gamepad.current.dpad.up.wasPressedThisFrame) || wheel > .01f;
                bool zoomOut = (Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame) ||
                               (Gamepad.current != null && Gamepad.current.dpad.down.wasPressedThisFrame) || wheel < -.01f;
#else
                float wheel = Input.GetAxis("Mouse ScrollWheel");
                bool zoomIn = Input.GetKeyDown(KeyCode.Z) || wheel > .01f;
                bool zoomOut = Input.GetKeyDown(KeyCode.X) || wheel < -.01f;
#endif
                if (zoomIn && !zoomOut) return 1;
                if (zoomOut && !zoomIn) return -1;
                return 0;
            }
        }
        public static bool NextTarget => Press(KeyCode.Tab, GamepadKey.Y);
        public static bool SwitchWeapon => Press(KeyCode.Q, GamepadKey.X) || Press(KeyCode.Alpha1, GamepadKey.None) || Press(KeyCode.Alpha2, GamepadKey.None);
        public static bool SelectMissile => Press(KeyCode.Alpha2, GamepadKey.None);
        public static bool SelectCannon => Press(KeyCode.Alpha1, GamepadKey.None);
        public static bool Thermal => Press(KeyCode.T, GamepadKey.B);
        public static bool Camera => Press(KeyCode.C, GamepadKey.RightStick);
        public static bool Pause => Press(KeyCode.Escape, GamepadKey.Start);
        public static bool Restart => Press(KeyCode.Return, GamepadKey.A);
        public static bool Repair => Press(KeyCode.R, GamepadKey.LeftShoulder);

        public enum GamepadKey { None, A, B, X, Y, Start, LeftShoulder, RightStick }
        private static bool Press(KeyCode key, GamepadKey pad)
        {
#if ENABLE_INPUT_SYSTEM
            bool k = Keyboard.current != null && Keyboard.current[(UnityEngine.InputSystem.Key)ConvertKey(key)].wasPressedThisFrame;
            bool g = false;
            var p = Gamepad.current;
            if (p != null)
            {
                switch (pad)
                {
                    case GamepadKey.A: g = p.buttonSouth.wasPressedThisFrame; break;
                    case GamepadKey.B: g = p.buttonEast.wasPressedThisFrame; break;
                    case GamepadKey.X: g = p.buttonWest.wasPressedThisFrame; break;
                    case GamepadKey.Y: g = p.buttonNorth.wasPressedThisFrame; break;
                    case GamepadKey.Start: g = p.startButton.wasPressedThisFrame; break;
                    case GamepadKey.LeftShoulder: g = p.leftShoulder.wasPressedThisFrame; break;
                    case GamepadKey.RightStick: g = p.rightStickButton.wasPressedThisFrame; break;
                }
            }
            return k || g;
#else
            return Input.GetKeyDown(key) || (pad != GamepadKey.None && Input.GetKeyDown(ToLegacyButton(pad)));
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static int ConvertKey(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Tab: return (int)UnityEngine.InputSystem.Key.Tab;
                case KeyCode.Q: return (int)UnityEngine.InputSystem.Key.Q;
                case KeyCode.Alpha1: return (int)UnityEngine.InputSystem.Key.Digit1;
                case KeyCode.Alpha2: return (int)UnityEngine.InputSystem.Key.Digit2;
                case KeyCode.T: return (int)UnityEngine.InputSystem.Key.T;
                case KeyCode.C: return (int)UnityEngine.InputSystem.Key.C;
                case KeyCode.Escape: return (int)UnityEngine.InputSystem.Key.Escape;
                case KeyCode.Return: return (int)UnityEngine.InputSystem.Key.Enter;
                case KeyCode.R: return (int)UnityEngine.InputSystem.Key.R;
                default: return (int)UnityEngine.InputSystem.Key.None;
            }
        }
#else
        private static KeyCode ToLegacyButton(GamepadKey key)
        {
            switch(key)
            {
                case GamepadKey.A: return KeyCode.JoystickButton0;
                case GamepadKey.B: return KeyCode.JoystickButton1;
                case GamepadKey.X: return KeyCode.JoystickButton2;
                case GamepadKey.Y: return KeyCode.JoystickButton3;
                case GamepadKey.LeftShoulder: return KeyCode.JoystickButton4;
                case GamepadKey.Start: return KeyCode.JoystickButton7;
                case GamepadKey.RightStick: return KeyCode.JoystickButton9;
                default: return KeyCode.None;
            }
        }
#endif
    }
}
