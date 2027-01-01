using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace RadishRampage
{
    /// <summary>Merges touch, controller and keyboard into one set of intentions each frame.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerInput : MonoBehaviour
    {
        // Sizes are shares of the screen height, so thumbs travel the same distance on every phone.
        private const float StickShare = 0.13f;
        private const float ButtonShare = 0.14f;
        private const float ThumpShare = 0.1f;
        // On a computer it only shows how full it is.
        private const float GaugeShare = 0.05f;
        private const float DragRadiansPerHeight = 3.2f;
        private const float StickRadiansPerSecond = 2.8f;
        private const float MouseRadiansPerPixel = 0.004f;
        // Slower than a drag, because every small move of the hand counts.
        private const float FreeMouseRadiansPerPixel = 0.0018f;
        private const float ZoomPerNotch = 1.1f;
        private const float DeadZone = 0.1f;

        private InputAction _move;
        private InputAction _look;
        private InputAction _jump;
        private InputAction _thump;
        private InputAction _pause;
        private bool _listening = true;
        private bool _pointerJumps;

        [SerializeField] private bool _hasThump;

        public TouchZones Zones { get; } = new TouchZones();
        /// <summary>Stick direction relative to the camera, at most 1 long.</summary>
        public float2 Move { get; private set; }
        /// <summary>Camera turn for this frame, in radians.</summary>
        public float2 Look { get; private set; }
        /// <summary>How many times closer the camera should come in this frame. 1 stays where it is.</summary>
        public float Zoom { get; private set; } = 1f;
        public bool ButtonHeld { get; private set; }
        public bool PawHeld { get; private set; }
        /// <summary>Puts the buttons on the left and the stick on the right.</summary>
        public bool LeftHanded { get; set; }
        /// <summary>1 is the usual size.</summary>
        public float ButtonScale { get; set; } = 1f;
        /// <summary>1 is the usual speed of a computer's mouse.</summary>
        public float MouseScale { get; set; } = 1f;
        /// <summary>Android's back gesture, Escape, or Start on a controller.</summary>
        public bool PausePressed => _pause.WasPressedThisFrame();
        /// <summary>The only way to pause on an iPhone, which has no back button.</summary>
        public bool ClockTapped { get; private set; }
        /// <summary>On a computer the mouse looks round all the time, so its pointer is put away while there is nothing to click.</summary>
        public bool HoldsPointer { get; private set; }

        /// <summary>
        /// Off while a menu or card is open, so fingers on it do not steer. Turning it back on picks up
        /// a thumb that never left the stick side.
        /// </summary>
        public bool Listening
        {
            get => _listening;
            set
            {
                if (_listening == value) return;
                _listening = value;
                Zones.ReleaseAll();
                if (Desk.Is) HoldPointer(value);
                if (!value) return;
                foreach (Touch touch in Touch.activeTouches)
                    if (touch.isInProgress && Zones.IsStickSide(touch.screenPosition)) Zones.Began(touch.touchId, touch.screenPosition, true);
            }
        }

        private void Awake()
        {
            _move = InputSystem.actions.FindAction("Player/Move", true);
            _look = InputSystem.actions.FindAction("Player/Look", true);
            _jump = InputSystem.actions.FindAction("Player/Jump", true);
            _thump = InputSystem.actions.FindAction("Player/Thump", true);
            _pause = InputSystem.actions.FindAction("Player/Pause", true);
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            InputSystem.actions.Enable();
        }

        private void OnDisable()
        {
            Zones.ReleaseAll();
            EnhancedTouchSupport.Disable();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            Zones.ReleaseAll();
            if (Desk.Is) Listening = false;
        }

        private void HoldPointer(bool hold)
        {
            HoldsPointer = hold;
            Cursor.lockState = hold ? CursorLockMode.Locked : CursorLockMode.None;
            _pointerJumps = hold;
        }

        private void Update()
        {
            LayOut();
            if (!_listening)
            {
                Move = Look = float2.zero;
                Zoom = 1f;
                ButtonHeld = PawHeld = ClockTapped = false;
                return;
            }
            ReadTouches();

            float2 stick = (float2)_move.ReadValue<Vector2>() + Zones.Stick;
            float length = math.length(stick);
            Move = length < DeadZone ? float2.zero : stick / math.max(length, 1f);

            Look = Zones.TakeLook() / Screen.height * DragRadiansPerHeight + ReadOtherLook();
            // One notch of a wheel is 1 on some computers and 120 on others.
            float wheel = math.clamp(Mouse.current?.scroll.y.value ?? 0f, -1f, 1f);
            Zoom = Zones.TakePinch() * math.pow(ZoomPerNotch, wheel);
            ButtonHeld = Zones.TakeButton() | _jump.IsPressed();
            PawHeld = Zones.TakePaw() | _thump.IsPressed();
            ClockTapped = Zones.TakeClockTap();
        }

        private void LayOut()
        {
            Rect safe = Screen.safeArea;
            float height = Screen.height;
            Zones.ScreenSize = new float2(Screen.width, height);
            Zones.StickRadius = height * StickShare;
            Zones.StickOnRight = LeftHanded;
            // Bigger buttons move away from the corner too, so they never touch each other or the edge.
            float unit = height * ButtonScale;
            Zones.ButtonRadius = unit * ButtonShare;
            Zones.ButtonCentre = FromCorner(0.22f, 0.24f);
            Zones.ThumpRadius = _hasThump ? unit * (Desk.Is ? GaugeShare : ThumpShare) : 0f;
            Zones.ThumpCentre = Desk.Is ? FromCorner(0.09f, 0.09f) : FromCorner(0.17f, 0.54f);

            float2 FromCorner(float across, float up) =>
                new float2(LeftHanded ? safe.xMin + unit * across : safe.xMax - unit * across, safe.yMin + unit * up);
        }

        private void ReadTouches()
        {
            foreach (Touch touch in Touch.activeTouches)
            {
                switch (touch.phase)
                {
                    case UnityEngine.InputSystem.TouchPhase.Began:
                        Zones.Began(touch.touchId, touch.screenPosition);
                        break;
                    case UnityEngine.InputSystem.TouchPhase.Moved:
                        Zones.Moved(touch.touchId, touch.screenPosition);
                        break;
                    case UnityEngine.InputSystem.TouchPhase.Ended:
                    case UnityEngine.InputSystem.TouchPhase.Canceled:
                        Zones.Ended(touch.touchId);
                        break;
                }
            }
        }

        private float2 ReadOtherLook()
        {
            // The Look action also listens to touch, which TouchZones already handles.
            InputDevice device = _look.activeControl?.device;
            float2 value = _look.ReadValue<Vector2>();
            if (device is Gamepad) return value * StickRadiansPerSecond * Time.unscaledDeltaTime;
            if (device is not Mouse mouse) return float2.zero;
            if (!Desk.Is) return mouse.rightButton.isPressed ? value * MouseRadiansPerPixel : float2.zero;
            if (!_pointerJumps) return value * FreeMouseRadiansPerPixel * MouseScale;
            // macOS adds the pointer's jump to the middle of the window to the first move after it.
            _pointerJumps = false;
            return float2.zero;
        }
    }
}
