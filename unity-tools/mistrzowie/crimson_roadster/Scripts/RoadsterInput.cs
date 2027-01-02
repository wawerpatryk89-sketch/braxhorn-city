using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Crimson
{
    /// <summary>Keyboard + gamepad. Works with the new Input System and with the old Input Manager.</summary>
    public class RoadsterInput : MonoBehaviour
    {
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Steer { get; private set; }
        public bool Handbrake { get; private set; }
        public bool Horn { get; private set; }
        public bool ShiftUp { get; private set; }
        public bool ShiftDown { get; private set; }
        public bool ToggleEngine { get; private set; }
        public bool ToggleLights { get; private set; }
        public bool ToggleHood { get; private set; }
        public bool ToggleDoorLeft { get; private set; }
        public bool ToggleDoorRight { get; private set; }
        public bool TurnLeft { get; private set; }
        public bool TurnRight { get; private set; }
        public bool Hazard { get; private set; }
        public bool ToggleGearbox { get; private set; }
        public bool ToggleHelp { get; private set; }
        public bool NextCamera { get; private set; }
        public bool ResetCar { get; private set; }
        public Vector2 Look { get; private set; }
        public float Zoom { get; private set; }

        [Tooltip("How quickly the keyboard steering moves (1/s).")] public float keyboardSteerSpeed = 3.2f;
        [Tooltip("How quickly the keyboard steering returns to centre (1/s).")] public float keyboardReturnSpeed = 5f;
        [Tooltip("How quickly keyboard pedals move (1/s).")] public float pedalSpeed = 5f;

        float keySteer, keyThrottle, keyBrake;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float left = 0, right = 0, up = 0, down = 0, padSteer = 0, padGas = 0, padBrake = 0;
            bool hand = false, horn = false;
            Look = Vector2.zero; Zoom = 0;
            ShiftUp = ShiftDown = ToggleEngine = ToggleLights = ToggleHood = ToggleDoorLeft = ToggleDoorRight = false;
            TurnLeft = TurnRight = Hazard = ToggleGearbox = ToggleHelp = NextCamera = ResetCar = false;

#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                left = k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0;
                right = k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0;
                up = k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0;
                down = k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0;
                hand |= k.spaceKey.isPressed; horn |= k.bKey.isPressed;
                ShiftUp |= k.eKey.wasPressedThisFrame; ShiftDown |= k.qKey.wasPressedThisFrame;
                ToggleEngine |= k.iKey.wasPressedThisFrame; ToggleLights |= k.lKey.wasPressedThisFrame;
                ToggleHood |= k.hKey.wasPressedThisFrame; ToggleDoorLeft |= k.digit1Key.wasPressedThisFrame; ToggleDoorRight |= k.digit2Key.wasPressedThisFrame;
                TurnLeft |= k.zKey.wasPressedThisFrame; TurnRight |= k.xKey.wasPressedThisFrame; Hazard |= k.jKey.wasPressedThisFrame;
                ToggleGearbox |= k.gKey.wasPressedThisFrame; ToggleHelp |= k.f1Key.wasPressedThisFrame;
                NextCamera |= k.cKey.wasPressedThisFrame; ResetCar |= k.rKey.wasPressedThisFrame;
            }
            var m = Mouse.current;
            if (m != null)
            {
                if (m.rightButton.isPressed) Look += m.delta.ReadValue() * 0.12f;
                Zoom += Mathf.Clamp(m.scroll.ReadValue().y, -1, 1);
            }
            var p = Gamepad.current;
            if (p != null)
            {
                padSteer = p.leftStick.ReadValue().x; padGas = p.rightTrigger.ReadValue(); padBrake = p.leftTrigger.ReadValue();
                hand |= p.buttonSouth.isPressed; horn |= p.leftStickButton.isPressed;
                ShiftUp |= p.rightShoulder.wasPressedThisFrame; ShiftDown |= p.leftShoulder.wasPressedThisFrame;
                ToggleEngine |= p.startButton.wasPressedThisFrame; ToggleLights |= p.dpad.up.wasPressedThisFrame; ToggleHood |= p.dpad.down.wasPressedThisFrame;
                TurnLeft |= p.dpad.left.wasPressedThisFrame; TurnRight |= p.dpad.right.wasPressedThisFrame;
                NextCamera |= p.buttonNorth.wasPressedThisFrame; ResetCar |= p.selectButton.wasPressedThisFrame;
                Look += p.rightStick.ReadValue() * (140f * dt);
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0;
            right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0;
            up = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0;
            down = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0;
            hand = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.JoystickButton0); horn = Input.GetKey(KeyCode.B);
            ShiftUp = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton5);
            ShiftDown = Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton4);
            ToggleEngine = Input.GetKeyDown(KeyCode.I); ToggleLights = Input.GetKeyDown(KeyCode.L); ToggleHood = Input.GetKeyDown(KeyCode.H);
            ToggleDoorLeft = Input.GetKeyDown(KeyCode.Alpha1); ToggleDoorRight = Input.GetKeyDown(KeyCode.Alpha2);
            TurnLeft = Input.GetKeyDown(KeyCode.Z); TurnRight = Input.GetKeyDown(KeyCode.X); Hazard = Input.GetKeyDown(KeyCode.J);
            ToggleGearbox = Input.GetKeyDown(KeyCode.G); ToggleHelp = Input.GetKeyDown(KeyCode.F1);
            NextCamera = Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.JoystickButton3); ResetCar = Input.GetKeyDown(KeyCode.R);
            if (Input.GetMouseButton(1)) Look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3f;
            Zoom = Mathf.Clamp(Input.mouseScrollDelta.y, -1, 1);
            padSteer = Mathf.Abs(Input.GetAxis("Horizontal")) > 0.01f && left + right == 0 ? Input.GetAxis("Horizontal") : 0;
#endif
            float want = right - left;
            bool returning = Mathf.Approximately(want, 0) || want * keySteer < 0;
            keySteer = Mathf.MoveTowards(keySteer, want, (returning ? keyboardReturnSpeed : keyboardSteerSpeed) * dt);
            keyThrottle = Mathf.MoveTowards(keyThrottle, up, pedalSpeed * dt);
            keyBrake = Mathf.MoveTowards(keyBrake, down, pedalSpeed * dt);
            Steer = Mathf.Abs(padSteer) > 0.08f ? Mathf.Sign(padSteer) * padSteer * padSteer : keySteer;
            Throttle = Mathf.Max(keyThrottle, padGas); Brake = Mathf.Max(keyBrake, padBrake);
            Handbrake = hand; Horn = horn;
        }
    }
}
