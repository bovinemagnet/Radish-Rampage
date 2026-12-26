using System.Collections.Generic;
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
        [SerializeField] private float _heightSmoothing = 0.12f;
        [SerializeField] private float _fieldOfView = 58f;
        [SerializeField] private float _speedFieldOfView = 12f;
        [SerializeField] private float _zoomSmoothing = 0.08f;
        [SerializeField] private float _holeSpeed = 9f;

        private CameraOrbit _orbit = CameraOrbit.Default;
        private Camera _camera;
        private float _height;
        private float _heightSpeed;
        private float _shake;
        private CameraLift _lift;
        private float _distance = CameraOrbit.Usual;
        private float _zoomSpeed;
        private float _hole;
        // How much lower than usual the camera looks.
        private float _low;
        private readonly List<(Bounds Shape, Matrix4x4 Place)> _things = new List<(Bounds, Matrix4x4)>();
        // Both kinds of ground are drawn on the title, so that neither is new to the phone in the middle of a run.
        private int _framesToPractise = 3;

        /// <summary>How far away the title looks at her from, in metres.</summary>
        public const float TitleDistance = 5.6f;

        /// <summary>How far from her middle a wall in front of Radish fades, in metres.</summary>
        public const float HoleRadius = 1.4f;

        public const string SeeThroughKeyword = "_SEE_THROUGH";

        private static readonly int RadishId = Shader.PropertyToID("_Radish");
        private static readonly int GoneId = Shader.PropertyToID("_Cutoff");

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

        /// <summary>Takes a part of a boss away in fine dots, from 0 for none of him to 1 for all.</summary>
        public static void Fade(Material paint, float gone)
        {
            paint.SetFloat(GoneId, gone);
            if (gone > 0f) paint.EnableKeyword(SeeThroughKeyword);
            else paint.DisableKeyword(SeeThroughKeyword);
        }

        /// <summary>A thing big enough to hide Radish, and where it is in this frame.</summary>
        public void LookPast(Mesh thing, in Matrix4x4 place) => _things.Add((thing.bounds, place));

        /// <summary>Goes back to the starting angle, for a new run, this far away.</summary>
        public void Restart(float distance = CameraOrbit.Usual)
        {
            _orbit = CameraOrbit.Default;
            _orbit.Distance = _distance = distance;
            _height = _rabbit.State.Position.y;
            _heightSpeed = _shake = _zoomSpeed = _low = 0f;
            _lift = default;
        }

        /// <summary>Looks Radish in the face for the title, from close by, with the sun a little to one side of the camera if it can be.</summary>
        public void FaceRabbit()
        {
            Restart(TitleDistance);
            _orbit.Yaw = math.radians(RenderSettings.sun.transform.eulerAngles.y + 35f);
            _orbit.Pitch = 0.2f;
            _low = 0.4f;
            float3 feet = _rabbit.State.Position;
            _orbit.Yaw = CameraLift.ClearYaw(_world.Ground, feet, feet + new float3(0f, _lookHeight - _low, 0f), _orbit, TitleDistance);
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
            var focus = new float3(state.Position.x, _height + _lookHeight - _low, state.Position.z);
            float3 eye = _orbit.Eye(focus, _distance);
            eye.y = _lift.Height(_world.Ground, focus, eye, state.Velocity.xz, Time.deltaTime);
            bool hidden = CameraOrbit.Hides(_world.Ground, state.Position, eye);
            foreach ((Bounds shape, Matrix4x4 place) in _things) hidden |= CameraOrbit.Hides(shape, place, state.Position, eye);
            _things.Clear();
            _hole = Mathf.MoveTowards(_hole, hidden ? HoleRadius : 0f, _holeSpeed * Time.deltaTime);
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
