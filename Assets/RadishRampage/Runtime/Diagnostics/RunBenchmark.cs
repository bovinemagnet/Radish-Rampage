#if RADISH_BENCHMARK
using UnityEngine;

namespace RadishRampage
{
    /// <summary>
    /// Benchmark builds only: the bot plays the Stampede with the fullest build, which is as busy as the
    /// game gets. It starts again whenever Radish flops.
    /// </summary>
    internal sealed class RunBenchmark : MonoBehaviour
    {
        private const float StampedeFromTheStart = 1f;

        private readonly BenchmarkLog _log = new BenchmarkLog();
        private RunDriver _driver;
        private Autopilot _pilot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (FindAnyObjectByType<RunDriver>() != null) new GameObject("Benchmark").AddComponent<RunBenchmark>();
        }

        private void Start()
        {
            _driver = FindAnyObjectByType<RunDriver>();
            _pilot = Autopilot.Begin(StampedeFromTheStart, true);
            Debug.Log($"RADISH_BENCH start run device={SystemInfo.deviceModel} screen={Screen.width}x{Screen.height}");
        }

        private void Update()
        {
            if (_driver.Paused) _driver.CarryOn();
            if (_driver.Run.Phase == RunPhase.Over) _pilot.Play(StampedeFromTheStart, true);
            _log.Tick(() => $"mode=stampede enemies={_driver.Run.Swarm.Count} thrown={_driver.Run.Projectiles.Count} crumbs={_driver.Run.Crumbs.Count} splats={_driver.Run.Defeats} level={_driver.Run.Experience.Level}");
        }
    }
}
#endif
