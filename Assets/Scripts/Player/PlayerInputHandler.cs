using System.Collections.Generic;
using System.Text;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace KernelKnight.Player
{
    [DefaultExecutionOrder(-100)]
    public class PlayerInputHandler : MonoBehaviour
    {
        [Header("Gamepad Settings")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float analogDeadzone = 0.15f;
        [SerializeField] private bool movementOnlyControls;

        // Input Values
        public Vector2 MoveInput { get; private set; }
        public float RawHorizontal { get; private set; }
        public float RawVertical { get; private set; }

        public bool JumpPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool DashPressed { get; private set; }
        public bool ParryPressed { get; private set; }
        public bool HealHeld { get; private set; }
        public bool ChargeJumpHeld { get; private set; }
        public bool RespawnPressed { get; private set; }
        public bool MenuPressed { get; private set; }

        public bool IsLookingUp => RawVertical > 0.5f;
        public bool IsHoldingDown => RawVertical < -0.5f;

        // Optional runtime gates used by tutorials/cutscenes (all enabled by default)
        public bool AllowJump { get; set; } = true;
        public bool AllowSuperJump { get; set; } = true;
        public bool AllowDash { get; set; } = true;
        public bool AllowAttack { get; set; } = true;
        public bool AllowParry { get; set; } = true;
        public bool AllowHeal { get; set; } = true;

        public enum ActiveDeviceType { KeyboardAndMouse, Gamepad }
        public ActiveDeviceType CurrentDevice { get; private set; } = ActiveDeviceType.KeyboardAndMouse;
        public string DetectedControllerInfo { get; private set; } = "None (Plug XInput/USB)";

#if ENABLE_INPUT_SYSTEM
        private static readonly Dictionary<InputDevice, List<ButtonControl>> deviceButtonCache = new Dictionary<InputDevice, List<ButtonControl>>();
        private static readonly List<ButtonControl> emptyButtons = new List<ButtonControl>(0);
        private static bool deviceChangeHooked;

        private readonly StringBuilder controllerInfoBuilder = new StringBuilder(128);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            deviceButtonCache.Clear();
            deviceChangeHooked = false;
        }

        private static void EnsureDeviceCacheHook()
        {
            if (deviceChangeHooked) return;
            deviceChangeHooked = true;
            InputSystem.onDeviceChange += OnStaticDeviceChange;
        }

        private static void OnStaticDeviceChange(InputDevice device, InputDeviceChange change)
        {
            deviceButtonCache.Clear();
        }

        public static List<ButtonControl> GetDeviceButtons(InputDevice device)
        {
            if (device == null) return emptyButtons;
            EnsureDeviceCacheHook();

            if (deviceButtonCache.TryGetValue(device, out List<ButtonControl> cached))
                return cached;

            var list = new List<ButtonControl>(16);
            var controls = device.allControls;
            for (int i = 0; i < controls.Count; i++)
            {
                if (controls[i] is ButtonControl btn)
                {
                    if (IsChildOfStickOrDpad(btn, device))
                        continue;

                    list.Add(btn);
                }
            }

            deviceButtonCache[device] = list;
            return list;
        }

        private static bool IsChildOfStickOrDpad(InputControl control, InputDevice root)
        {
            InputControl parent = control.parent;
            while (parent != null && parent != root)
            {
                if (parent is DpadControl || parent is StickControl)
                    return true;
                parent = parent.parent;
            }
            return false;
        }

        public static bool IsBtnDown(List<ButtonControl> btns, int index)
        {
            return btns != null && index >= 0 && index < btns.Count && btns[index] != null && btns[index].wasPressedThisFrame;
        }

        public static bool IsBtnHeld(List<ButtonControl> btns, int index)
        {
            return btns != null && index >= 0 && index < btns.Count && btns[index] != null && btns[index].isPressed;
        }

        public static bool IsFallbackHidController(InputDevice dev)
        {
            return dev != null &&
                   dev.added &&
                   !(dev is Gamepad) &&
                   !(dev is Joystick) &&
                   !(dev is Keyboard) &&
                   !(dev is Mouse) &&
                   !(dev is Pointer) &&
                   !(dev is Touchscreen) &&
                   !(dev is Pen) &&
                   !(dev is Sensor);
        }

        public static Vector2 ReadJoystickDirection(Joystick joy, float deadzone)
        {
            if (joy == null) return Vector2.zero;

            Vector2 stick = joy.stick != null ? joy.stick.ReadValue() : Vector2.zero;
            if (stick.magnitude < deadzone)
                stick = Vector2.zero;

            Vector2Control hat = joy.hatswitch ?? joy.TryGetChildControl<Vector2Control>("hat");
            Vector2 hatVal = hat != null ? hat.ReadValue() : Vector2.zero;

            float x = Mathf.Abs(stick.x) > 0.01f ? stick.x : hatVal.x;
            float y = Mathf.Abs(stick.y) > 0.01f ? stick.y : hatVal.y;
            return new Vector2(x, y);
        }

        public static bool TryReadFallbackHidDirection(InputDevice dev, float deadzone, out Vector2 dir)
        {
            dir = Vector2.zero;
            if (dev == null) return false;

            StickControl stickCtrl = null;
            DpadControl dpadCtrl = null;
            var controls = dev.allControls;
            for (int i = 0; i < controls.Count; i++)
            {
                if (stickCtrl == null && controls[i] is StickControl s)
                    stickCtrl = s;
                else if (dpadCtrl == null && controls[i] is DpadControl d)
                    dpadCtrl = d;

                if (stickCtrl != null && dpadCtrl != null)
                    break;
            }

            AxisControl xAxis = stickCtrl == null ? dev.TryGetChildControl<AxisControl>("x") : null;
            AxisControl yAxis = stickCtrl == null ? dev.TryGetChildControl<AxisControl>("y") : null;

            bool hasDirectional = stickCtrl != null || dpadCtrl != null || xAxis != null || yAxis != null;
            if (!hasDirectional)
                return GetDeviceButtons(dev).Count > 0;

            Vector2 stickVal = Vector2.zero;
            if (stickCtrl != null)
            {
                stickVal = stickCtrl.ReadValue();
            }
            else if (xAxis != null || yAxis != null)
            {
                stickVal = new Vector2(
                    xAxis != null ? xAxis.ReadValue() : 0f,
                    yAxis != null ? yAxis.ReadValue() : 0f);
            }

            if (stickVal.magnitude < deadzone)
                stickVal = Vector2.zero;

            Vector2 dpadVal = dpadCtrl != null ? dpadCtrl.ReadValue() : Vector2.zero;

            float x = Mathf.Abs(stickVal.x) > 0.01f ? stickVal.x : dpadVal.x;
            float y = Mathf.Abs(stickVal.y) > 0.01f ? stickVal.y : dpadVal.y;
            dir = new Vector2(x, y);
            return true;
        }

        private void OnEnable()
        {
            EnsureDeviceCacheHook();
            InputSystem.onDeviceChange += OnInputDeviceChanged;
            RefreshDetectedControllerInfo();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnInputDeviceChanged;
        }

        private void OnInputDeviceChanged(InputDevice device, InputDeviceChange change)
        {
            deviceButtonCache.Clear();
            RefreshDetectedControllerInfo();
        }

        private void RefreshDetectedControllerInfo()
        {
            int gamepadCount = 0;
            string firstGamepadName = null;
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                var pad = Gamepad.all[i];
                if (pad == null || !pad.added) continue;
                gamepadCount++;
                if (firstGamepadName == null)
                    firstGamepadName = GetShortDeviceName(pad);
            }

            int joystickCount = 0;
            string firstJoystickName = null;
            for (int i = 0; i < Joystick.all.Count; i++)
            {
                var joy = Joystick.all[i];
                if (joy == null || !joy.added || joy is Gamepad) continue;
                joystickCount++;
                if (firstJoystickName == null)
                    firstJoystickName = GetShortDeviceName(joy);
            }

            controllerInfoBuilder.Clear();
            if (gamepadCount > 0 || joystickCount > 0)
            {
                controllerInfoBuilder.Append("Gamepad: ").Append(gamepadCount);
                if (firstGamepadName != null)
                    controllerInfoBuilder.Append(" (").Append(firstGamepadName).Append(')');

                controllerInfoBuilder.Append(" | Joystick: ").Append(joystickCount);
                if (firstJoystickName != null)
                    controllerInfoBuilder.Append(" (").Append(firstJoystickName).Append(')');

                DetectedControllerInfo = controllerInfoBuilder.ToString();
                return;
            }

            int hidCount = 0;
            string firstHidName = null;
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                var dev = devices[i];
                if (!IsFallbackHidController(dev)) continue;
                if (!TryReadFallbackHidDirection(dev, analogDeadzone, out _)) continue;
                hidCount++;
                if (firstHidName == null)
                    firstHidName = GetShortDeviceName(dev);
            }

            if (hidCount > 0)
            {
                controllerInfoBuilder.Append("HID: ").Append(hidCount);
                if (firstHidName != null)
                    controllerInfoBuilder.Append(" (").Append(firstHidName).Append(')');
                DetectedControllerInfo = controllerInfoBuilder.ToString();
            }
            else
            {
                DetectedControllerInfo = "None (Plug XInput/USB)";
            }
        }

        private static string GetShortDeviceName(InputDevice device)
        {
            if (device == null) return "Unknown";
            return !string.IsNullOrWhiteSpace(device.displayName) ? device.displayName : device.name;
        }
#endif

        private void Update()
        {
            GatherInput();
        }

        private void GatherInput()
        {
            // Reset frame triggers
            JumpPressed = false;
            JumpHeld = false;
            AttackPressed = false;
            DashPressed = false;
            ParryPressed = false;
            HealHeld = false;
            ChargeJumpHeld = false;
            RespawnPressed = false;
            MenuPressed = false;
            RawHorizontal = 0f;
            RawVertical = 0f;

            // Block gameplay inputs while the Pause/Settings overlay is open (and on the release frame of unpausing)
            if (KernelKnight.UI.PauseMenuController.IsPaused || KernelKnight.UI.PauseMenuController.WasUnpausedThisFrame)
            {
                MoveInput = Vector2.zero;
                return;
            }

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            bool kbmActive = false;
            bool padActive = false;

            // --- 1. KEYBOARD & MOUSE INPUT ---
            if (kb != null)
            {
                // Horizontal (A / D / Arrow Keys)
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) { RawHorizontal -= 1f; kbmActive = true; }
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) { RawHorizontal += 1f; kbmActive = true; }

                // Vertical (W / S / Arrow Keys)
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) { RawVertical += 1f; kbmActive = true; }
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) { RawVertical -= 1f; kbmActive = true; }

                // Jump: Space
                if (kb.spaceKey.wasPressedThisFrame) { JumpPressed = true; kbmActive = true; }
                if (kb.spaceKey.isPressed) { JumpHeld = true; kbmActive = true; }

                // Dash: Shift (Left or Right Shift)
                if (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame)
                {
                    DashPressed = true;
                    kbmActive = true;
                }

                // Parry: F
                if (kb.fKey.wasPressedThisFrame)
                {
                    ParryPressed = true;
                    kbmActive = true;
                }

                // Attack: Left Mouse Button OR Keyboard (J, X, Z, Enter)
                if (kb.jKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    AttackPressed = true;
                    kbmActive = true;
                }

                // Heal / Patching: Hold E or Q
                if (kb.eKey.isPressed || kb.qKey.isPressed)
                {
                    HealHeld = true;
                    kbmActive = true;
                }

                // Super Charge Jump: Hold C (or S + Space)
                if (kb.cKey.isPressed)
                {
                    ChargeJumpHeld = true;
                    kbmActive = true;
                }

                // Respawn: R
                if (kb.rKey.wasPressedThisFrame)
                {
                    RespawnPressed = true;
                    kbmActive = true;
                }

                // Menu: Escape
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    MenuPressed = true;
                    kbmActive = true;
                }
            }

            if (mouse != null)
            {
                // Attack: Left Mouse Button (ignore clicks on UI overlays such as Pause button or Dialogue panels)
                bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null &&
                                     UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
                if (!pointerOverUi && mouse.leftButton.wasPressedThisFrame)
                {
                    AttackPressed = true;
                    kbmActive = true;
                }
            }

            // --- 2. GAMEPAD INPUT (ALL XINPUT / PS / SWITCH GAMEPADS) ---
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                var pad = Gamepad.all[i];
                if (pad == null || !pad.added) continue;

                // Left Stick Analog Input with Deadzone
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.magnitude < analogDeadzone)
                {
                    stick = Vector2.zero;
                }
                else
                {
                    padActive = true;
                }

                // D-Pad Alternative Input
                Vector2 dpad = pad.dpad.ReadValue();
                if (dpad.sqrMagnitude > 0.01f)
                {
                    padActive = true;
                }

                // Combine Gamepad directional movement
                float padH = Mathf.Abs(stick.x) > 0.01f ? stick.x : dpad.x;
                float padV = Mathf.Abs(stick.y) > 0.01f ? stick.y : dpad.y;

                if (Mathf.Abs(padH) > 0.01f || Mathf.Abs(padV) > 0.01f)
                {
                    RawHorizontal = padH;
                    RawVertical = padV;
                    padActive = true;
                }

                // Jump: A / Cross (buttonSouth)
                if (pad.buttonSouth.wasPressedThisFrame) { JumpPressed = true; padActive = true; }
                if (pad.buttonSouth.isPressed) { JumpHeld = true; padActive = true; }

                // Attack: X / Square (buttonWest)
                if (pad.buttonWest.wasPressedThisFrame) { AttackPressed = true; padActive = true; }

                // Dash: B / Circle (buttonEast)
                if (pad.buttonEast.wasPressedThisFrame) { DashPressed = true; padActive = true; }

                // Parry: LB / L1 (leftShoulder)
                if (pad.leftShoulder.wasPressedThisFrame) { ParryPressed = true; padActive = true; }

                // Heal / Patching: Hold RB / R1 (rightShoulder)
                if (pad.rightShoulder.isPressed) { HealHeld = true; padActive = true; }

                // Super Charge Jump: Hold LT / L2 (leftTrigger)
                if (pad.leftTrigger.ReadValue() > 0.35f) { ChargeJumpHeld = true; padActive = true; }

                // Respawn: A / Cross or Start
                if (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)
                {
                    RespawnPressed = true;
                    padActive = true;
                }

                // Menu: Select / View / Share / Back
                if (pad.selectButton.wasPressedThisFrame)
                {
                    MenuPressed = true;
                    padActive = true;
                }
            }

            // --- 3. GENERIC USB / DIRECTINPUT JOYSTICK INPUT ---
            for (int i = 0; i < Joystick.all.Count; i++)
            {
                var joy = Joystick.all[i];
                if (joy == null || !joy.added || joy is Gamepad) continue;

                Vector2 joyDir = ReadJoystickDirection(joy, analogDeadzone);
                if (Mathf.Abs(joyDir.x) > 0.01f || Mathf.Abs(joyDir.y) > 0.01f)
                {
                    RawHorizontal = joyDir.x;
                    RawVertical = joyDir.y;
                    padActive = true;
                }

                List<ButtonControl> btns = GetDeviceButtons(joy);
                bool triggerDown = btns.Count < 4 && joy.trigger != null && joy.trigger.wasPressedThisFrame;
                bool triggerHeld = btns.Count < 4 && joy.trigger != null && joy.trigger.isPressed;

                // Jump: btn[2] (Cross / D-Input btn 3) or trigger if < 4 buttons
                if (IsBtnDown(btns, 2) || triggerDown) { JumpPressed = true; padActive = true; }
                if (IsBtnHeld(btns, 2) || triggerHeld) { JumpHeld = true; padActive = true; }

                // Attack: btn[3] (Square / btn 4) or btn[0] (Triangle / btn 1)
                if (IsBtnDown(btns, 3) || IsBtnDown(btns, 0)) { AttackPressed = true; padActive = true; }

                // Dash: btn[1] (Circle / btn 2)
                if (IsBtnDown(btns, 1)) { DashPressed = true; padActive = true; }

                // Parry: btn[4] (L1 / btn 5)
                if (IsBtnDown(btns, 4)) { ParryPressed = true; padActive = true; }

                // Heal: btn[5] (R1 / btn 6)
                if (IsBtnHeld(btns, 5)) { HealHeld = true; padActive = true; }

                // Super Charge Jump: btn[6] (L2 / btn 7)
                if (IsBtnHeld(btns, 6)) { ChargeJumpHeld = true; padActive = true; }

                // Respawn: btn[2] (Cross) or btn[9] (Start / btn 10)
                if (IsBtnDown(btns, 2) || IsBtnDown(btns, 9)) { RespawnPressed = true; padActive = true; }

                // Menu: btn[8] (Select / btn 9)
                if (IsBtnDown(btns, 8)) { MenuPressed = true; padActive = true; }
            }

            // --- 4. FALLBACK GENERIC HID CONTROLLER INPUT ---
            if (Gamepad.all.Count == 0 && Joystick.all.Count == 0)
            {
                var devices = InputSystem.devices;
                for (int i = 0; i < devices.Count; i++)
                {
                    var dev = devices[i];
                    if (!IsFallbackHidController(dev)) continue;
                    if (!TryReadFallbackHidDirection(dev, analogDeadzone, out Vector2 hidDir)) continue;

                    if (Mathf.Abs(hidDir.x) > 0.01f || Mathf.Abs(hidDir.y) > 0.01f)
                    {
                        RawHorizontal = hidDir.x;
                        RawVertical = hidDir.y;
                        padActive = true;
                    }

                    List<ButtonControl> btns = GetDeviceButtons(dev);
                    if (IsBtnDown(btns, 2)) { JumpPressed = true; padActive = true; }
                    if (IsBtnHeld(btns, 2)) { JumpHeld = true; padActive = true; }
                    if (IsBtnDown(btns, 3) || IsBtnDown(btns, 0)) { AttackPressed = true; padActive = true; }
                    if (IsBtnDown(btns, 1)) { DashPressed = true; padActive = true; }
                    if (IsBtnDown(btns, 4)) { ParryPressed = true; padActive = true; }
                    if (IsBtnHeld(btns, 5)) { HealHeld = true; padActive = true; }
                    if (IsBtnHeld(btns, 6)) { ChargeJumpHeld = true; padActive = true; }
                    if (IsBtnDown(btns, 2) || IsBtnDown(btns, 9)) { RespawnPressed = true; padActive = true; }
                    if (IsBtnDown(btns, 8)) { MenuPressed = true; padActive = true; }
                }
            }

            // Device switching tracking
            if (padActive) CurrentDevice = ActiveDeviceType.Gamepad;
            else if (kbmActive) CurrentDevice = ActiveDeviceType.KeyboardAndMouse;

#elif ENABLE_LEGACY_INPUT_MANAGER
            RawHorizontal = Input.GetAxisRaw("Horizontal");
            RawVertical = Input.GetAxisRaw("Vertical");

            JumpPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetButtonDown("Jump");
            JumpHeld = Input.GetKey(KeyCode.Space) || Input.GetButton("Jump");

            AttackPressed = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J);
            DashPressed = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
            ParryPressed = Input.GetKeyDown(KeyCode.F);
            HealHeld = Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Q);
            ChargeJumpHeld = Input.GetKey(KeyCode.C);
            RespawnPressed = Input.GetKeyDown(KeyCode.R);
            MenuPressed = Input.GetKeyDown(KeyCode.Escape);
#endif

            if (IsHoldingDown && JumpHeld)
            {
                ChargeJumpHeld = true;
            }

            if (movementOnlyControls)
            {
                AttackPressed = false;
                ParryPressed = false;
                HealHeld = false;
                ChargeJumpHeld = false;
            }

            if (!AllowJump)
            {
                JumpPressed = false;
                JumpHeld = false;
            }
            if (!AllowSuperJump) ChargeJumpHeld = false;
            if (!AllowDash) DashPressed = false;
            if (!AllowAttack) AttackPressed = false;
            if (!AllowParry) ParryPressed = false;
            if (!AllowHeal) HealHeld = false;

            MoveInput = new Vector2(RawHorizontal, RawVertical);
        }
    }
}
