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
        private const float DragRadiansPerHeight = 3.2f;
        private const float StickRadiansPerSecond = 2.8f;
        private const float MouseRadiansPerPixel = 0.004f;
        private const float DeadZone = 0.1f;

        private InputAction _move;
        private InputAction _look;
        private InputAction _jump;
        private InputAction _thump;
        private InputAction _pause;
        private bool _listening = true;

        [SerializeField] private bool _hasThump;

        public TouchZones Zones { get; } = new TouchZones();
        /// <summary>Stick direction relative to the camera, at most 1 long.</summary>
        public float2 Move { get; private set; }
        /// <summary>Camera turn for this frame, in radians.</summary>
        public float2 Look { get; private set; }
        public bool ButtonHeld { get; private set; }
        public bool ThumpPressed { get; private set; }
        /// <summary>Android's back gesture, Escape, or Start on a controller.</summary>
        public bool PausePressed => _pause.WasPressedThisFrame();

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
                if (!value) return;
                foreach (Touch touch in Touch.activeTouches)
                    if (touch.isInProgress && touch.screenPosition.x < Screen.width * 0.5f) Zones.Began(touch.touchId, touch.screenPosition);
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
            if (!focused) Zones.ReleaseAll();
        }

        private void Update()
        {
            LayOut();
            if (!_listening)
            {
                Move = Look = float2.zero;
                ButtonHeld = ThumpPressed = false;
                return;
            }
            ReadTouches();

            float2 stick = (float2)_move.ReadValue<Vector2>() + Zones.Stick;
            float length = math.length(stick);
            Move = length < DeadZone ? float2.zero : stick / math.max(length, 1f);

            Look = Zones.TakeLook() / Screen.height * DragRadiansPerHeight + ReadOtherLook();
            ButtonHeld = Zones.TakeButton() | _jump.IsPressed();
            ThumpPressed = Zones.TakeThump() | _thump.WasPressedThisFrame();
        }

        private void LayOut()
        {
            Rect safe = Screen.safeArea;
            float height = Screen.height;
            Zones.ScreenSize = new float2(Screen.width, height);
            Zones.StickRadius = height * StickShare;
            Zones.ButtonRadius = height * ButtonShare;
            Zones.ButtonCentre = new float2(safe.xMax - height * 0.22f, safe.yMin + height * 0.24f);
            Zones.ThumpRadius = _hasThump ? height * ThumpShare : 0f;
            Zones.ThumpCentre = new float2(safe.xMax - height * 0.17f, safe.yMin + height * 0.54f);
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
            if (device is Mouse mouse && mouse.rightButton.isPressed) return value * MouseRadiansPerPixel;
            return float2.zero;
        }
    }
}
