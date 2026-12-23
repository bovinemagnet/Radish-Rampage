#if RADISH_BENCHMARK
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;

namespace RadishRampage
{
    /// <summary>
    /// Benchmark builds only. Radish runs in circles with the camera facing the crowd, then stands still
    /// and is surrounded, 20 seconds each. Frame times are logged every ten seconds. Launch intent
    /// extras: <c>--ei enemies 300</c> and <c>--ef render_scale 1.25</c>.
    /// </summary>
    internal sealed class SwarmBenchmark : MonoBehaviour
    {
        private const float LoopRadius = 22f;
        private static readonly float2 LoopCentre = new float2(0f, 6f);

        private readonly BenchmarkLog _log = new BenchmarkLog();
        private readonly Plane[] _view = new Plane[6];
        private RabbitController _rabbit;
        private SwarmSystem _swarm;
        private FollowCamera _camera;
        private Gamepad _pad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (FindAnyObjectByType<SwarmSystem>() != null) new GameObject("Benchmark").AddComponent<SwarmBenchmark>();
        }

        private void Start()
        {
            _rabbit = FindAnyObjectByType<RabbitController>();
            _swarm = FindAnyObjectByType<SwarmSystem>();
            _camera = FindAnyObjectByType<FollowCamera>();
            _pad = InputSystem.AddDevice<Gamepad>("Autopilot");
            (int enemies, float scale) = ReadIntent();
            _swarm.Restart(enemies);
            if (scale > 0f) UniversalRenderPipeline.asset.renderScale = scale;
            Debug.Log($"RADISH_BENCH start enemies={enemies} device={SystemInfo.deviceModel} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} screen={Screen.width}x{Screen.height} render_scale={UniversalRenderPipeline.asset.renderScale} target={Application.targetFrameRate}");
        }

        private static (int enemies, float scale) ReadIntent()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            return (intent.Call<int>("getIntExtra", "enemies", 300), intent.Call<float>("getFloatExtra", "render_scale", 0f));
#else
            return (300, 0f);
#endif
        }

        private void Update()
        {
            Steer();
            _log.Tick(() => $"mode={(StandingStill ? "still" : "run")} enemies={_swarm.Swarm.Count} in_view={EnemiesInView()}");
        }

        private bool StandingStill => _log.Windows / 2 % 2 == 1;

        private void Steer()
        {
            if (StandingStill)
            {
                InputSystem.QueueStateEvent(_pad, new GamepadState());
                return;
            }

            float2 fromCentre = _rabbit.State.Position.xz - LoopCentre;
            float2 outward = math.normalizesafe(fromCentre, new float2(0f, -1f));
            var around = new float2(-outward.y, outward.x);
            float2 heading = math.normalize(around + outward * math.clamp((LoopRadius - math.length(fromCentre)) * 0.2f, -1f, 1f));

            // Run towards the camera, so the crowd chasing Radish fills the view.
            CameraOrbit orbit = _camera.Orbit;
            float turn = math.dot(-heading, orbit.Right) + (math.dot(heading, orbit.Forward) > 0f ? 1f : 0f);
            var stick = new float2(math.dot(heading, orbit.Right), math.dot(heading, orbit.Forward)) * 0.65f;

            var state = new GamepadState { leftStick = stick, rightStick = new Vector2(math.clamp(turn * 1.5f, -1f, 1f), 0f) };
            if (Time.unscaledTime % 5f < 0.1f) state = state.WithButton(GamepadButton.South);
            InputSystem.QueueStateEvent(_pad, state);
        }

        private int EnemiesInView()
        {
            GeometryUtility.CalculateFrustumPlanes(Camera.main, _view);
            int seen = 0;
            foreach (Matrix4x4 enemy in _swarm.Swarm.Poses)
                if (GeometryUtility.TestPlanesAABB(_view, new Bounds(enemy.GetPosition() + Vector3.up * 0.5f, Vector3.one))) seen++;
            return seen;
        }
    }
}
#endif
