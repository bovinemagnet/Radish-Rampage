#if RADISH_BENCHMARK
using System.Linq;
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

        // The benchmark shares a phone, and an app, with somebody's real run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void KeepSavesApart() => SavedRun.Folder = Application.temporaryCachePath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (FindAnyObjectByType<RunDriver>() != null) new GameObject("Benchmark").AddComponent<RunBenchmark>();
        }

        private void Start()
        {
            _driver = FindAnyObjectByType<RunDriver>();
            // The last bunny has a full model, when there is one.
            while (_driver.Bunny < _driver.Content.Bunnies.Length - 1) _driver.SwapBunny(1);
            // And the newest map has had the least measuring.
            _driver.Burrow.HasFullGame = true;
            while (_driver.NextMap != _driver.Content.Maps.Last()) _driver.SwapMap();
            // Zoomed right out there is more to draw.
            _driver.Settings.CameraDistance = CameraOrbit.Furthest;
            _pilot = Autopilot.Begin(StampedeFromTheStart, true);
            Debug.Log($"RADISH_BENCH start run device={SystemInfo.deviceModel} screen={Screen.width}x{Screen.height}");
        }

        private void Update()
        {
            if (_driver.Paused) _driver.CarryOn();
            if (_driver.Run.Phase == RunPhase.Over) _pilot.Play(StampedeFromTheStart, true);
            _log.Tick(() => $"mode=stampede away={Vector3.Distance(Camera.main.transform.position, _driver.State.Position):0.0} map={_driver.Run.MapKind.Title} patches={_driver.Run.Patches.Count} enemies={_driver.Run.Swarm.Count} thrown={_driver.Run.Projectiles.Count} crumbs={_driver.Run.Crumbs.Count} splats={_driver.Run.Defeats} level={_driver.Run.Experience.Level}");
        }
    }
}
#endif
