using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Follows Radish at the <see cref="CameraOrbit"/> angle, and stays above the ground.</summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(50)]
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private HillWorld _world;
        [SerializeField] private RabbitSource _rabbit;
        [SerializeField] private PlayerInput _input;
        [SerializeField] private float _lookHeight = 1.4f;
        [SerializeField] private float _groundClearance = 0.8f;
        [SerializeField] private float _heightSmoothing = 0.12f;
        [SerializeField] private float _fieldOfView = 58f;
        [SerializeField] private float _speedFieldOfView = 12f;
        [Tooltip("Highest the camera climbs to see over a rock.")] [SerializeField] private float _mostLift = 9f;
        [SerializeField] private float _liftSmoothing = 0.22f;
        [SerializeField] private float _zoomSmoothing = 0.08f;
        [SerializeField] private float _holeSpeed = 9f;

        private CameraOrbit _orbit = CameraOrbit.Default;
        private Camera _camera;
        private float _height;
        private float _heightSpeed;
        private float _shake;
        private float _lift;
        private float _liftSpeed;
        private float _distance = CameraOrbit.Usual;
        private float _zoomSpeed;
        private float _hole;
        // Both kinds of ground are drawn on the title, so that neither is new to the phone in the middle of a run.
        private int _framesToPractise = 3;

        /// <summary>How far from her middle a wall in front of Radish fades, in metres.</summary>
        public const float HoleRadius = 1.4f;

        public const string SeeThroughKeyword = "_SEE_THROUGH";

        private static readonly int RadishId = Shader.PropertyToID("_Radish");

        public CameraOrbit Orbit => _orbit;

        private void Awake() => _camera = GetComponent<Camera>();

        // Only the height: the run may already have chosen an angle.
        private void Start() => _height = _rabbit.State.Position.y;

        /// <summary>Tells the ground's shader where to fade. A radius of 0 fades nothing.</summary>
        public static void SeeThroughTo(Vector3 feet, float radius)
        {
            Shader.SetGlobalVector(RadishId, new Vector4(feet.x, feet.y, feet.z, radius));
            if (radius > 0f) Shader.EnableKeyword(SeeThroughKeyword);
            else Shader.DisableKeyword(SeeThroughKeyword);
        }

        /// <summary>Goes back to the starting angle, for a new run, this far away.</summary>
        public void Restart(float distance = CameraOrbit.Usual)
        {
            _orbit = CameraOrbit.Default;
            _orbit.Distance = _distance = distance;
            _height = _rabbit.State.Position.y;
            _heightSpeed = _shake = _lift = _liftSpeed = _zoomSpeed = 0f;
        }

        /// <summary>Looks Radish in the face, for the title.</summary>
        public void FaceRabbit()
        {
            Restart();
            _orbit.Yaw = math.radians(205f);
            _orbit.Pitch = 0.2f;
        }

        /// <summary>Rattles the camera. 1 is a big thump.</summary>
        public void Shake(float amount) => _shake = math.max(_shake, amount);

        private void LateUpdate()
        {
            RabbitState state = _rabbit.State;
            float walk = _rabbit.WalkSpeed;
            _orbit.Turn(_input.Look);
            _orbit.Zoom(_input.Zoom);
            _distance = Mathf.SmoothDamp(_distance, _orbit.Distance, ref _zoomSpeed, _zoomSmoothing);
            _orbit.Drift(state.Velocity.xz, walk, _rabbit.DeltaTime);

            _height = Mathf.SmoothDamp(_height, state.Position.y, ref _heightSpeed, _heightSmoothing);
            var focus = new float3(state.Position.x, _height + _lookHeight, state.Position.z);
            math.sincos(_orbit.Pitch, out float up, out float along);
            float2 back = -_orbit.Forward * along;
            float3 eye = focus + new float3(back.x, up, back.y) * _distance;
            float lift = math.min(CameraOrbit.Climb(_world.Ground, focus, eye, state.Velocity.xz), _mostLift);
            _lift = Mathf.SmoothDamp(_lift, lift, ref _liftSpeed, _liftSmoothing);
            eye.y = math.max(eye.y + _lift, _world.Ground.Height(eye.xz) + _groundClearance);
            _hole = Mathf.MoveTowards(_hole, CameraOrbit.Hides(_world.Ground, state.Position, eye) ? HoleRadius : 0f, _holeSpeed * Time.deltaTime);
            SeeThroughTo(state.Position, _framesToPractise-- > 0 ? 0.01f : _hole);
            _shake = math.max(0f, _shake - Time.deltaTime * 2.5f);
            float rattle = _shake * _shake * 0.5f;
            var jolt = new float3(math.sin(Time.time * 71f), math.sin(Time.time * 83f), 0f) * rattle;
            Quaternion view = Quaternion.LookRotation(focus - eye);
            transform.SetPositionAndRotation(eye + (float3)(view * jolt), view);

            float fast = math.saturate((math.length(state.Velocity.xz) - walk) / walk);
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _fieldOfView + fast * _speedFieldOfView, 1f - math.exp(-5f * Time.deltaTime));
        }
    }
}
