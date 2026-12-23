#if RADISH_BENCHMARK
using System;
using System.Globalization;
using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Times frames and writes a line to the phone's log every ten seconds.</summary>
    internal sealed class BenchmarkLog
    {
        private const float WarmUpSeconds = 8f;
        private const float WindowSeconds = 10f;

        private readonly FrameStats _window = new FrameStats();
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private float _elapsed;
        private float _windowElapsed;
        private double _cpu;
        private double _gpu;
        private int _timed;
        private bool _skipFrame;
        private int _allFrames;
        private double _allSeconds;
        private float _allOver60;
        private float _allOver30;

        public int Windows { get; private set; }

        /// <summary>Call once a frame. <paramref name="scene"/> adds what was going on to the line.</summary>
        public void Tick(Func<string> scene)
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            if (_elapsed < WarmUpSeconds) return;
            if (_skipFrame)
            {
                // This frame paid for the last report, so it says nothing about the game.
                _skipFrame = false;
                return;
            }

            _window.Add(dt * 1000f);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _timing) == 1)
            {
                _cpu += _timing[0].cpuMainThreadFrameTime;
                _gpu += _timing[0].gpuFrameTime;
                _timed++;
            }

            _windowElapsed += dt;
            if (_windowElapsed >= WindowSeconds) Report(scene());
        }

        private void Report(string scene)
        {
            float over60 = _window.ShareSlowerThan(16.9f) * _window.Count;
            float over30 = _window.ShareSlowerThan(33.6f) * _window.Count;
            _allFrames += _window.Count;
            _allSeconds += _windowElapsed;
            _allOver60 += over60;
            _allOver30 += over30;

            // gpu_ms follows the display refresh when frames are capped, so read it as a ceiling, not a cost.
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "RADISH_BENCH t={0:0} {1} fps={2:0.0} frames={3} over_16.9ms={4:0} over_33.6ms={5:0} cpu_main_ms={6:0.00} gpu_ms={7:0.00} all_fps={8:0.0} all_over_16.9ms={9:0} all_over_33.6ms={10:0} all_frames={11}",
                _elapsed, scene, _window.AverageFps, _window.Count, over60, over30,
                _cpu / math.max(1, _timed), _gpu / math.max(1, _timed),
                _allFrames / _allSeconds, _allOver60, _allOver30, _allFrames));
            _window.Clear();
            _windowElapsed = 0f;
            _cpu = _gpu = 0;
            _timed = 0;
            Windows++;
            _skipFrame = true;
        }
    }
}
#endif
