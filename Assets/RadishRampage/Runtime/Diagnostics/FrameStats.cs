using System;
using System.Collections.Generic;

namespace RadishRampage
{
    /// <summary>Collects frame times and answers whether a frame-rate target was met.</summary>
    public sealed class FrameStats
    {
        private readonly List<float> _milliseconds = new List<float>(4096);

        public int Count => _milliseconds.Count;

        public float AverageFps
        {
            get
            {
                double total = 0;
                foreach (float ms in _milliseconds) total += ms;
                return (float)(1000.0 * Count / total);
            }
        }

        /// <summary>Frame rate over the slowest one frame in a hundred.</summary>
        public float OnePercentLowFps
        {
            get
            {
                float[] sorted = _milliseconds.ToArray();
                Array.Sort(sorted);
                int worst = Math.Max(1, Count / 100);
                double total = 0;
                for (int i = Count - worst; i < Count; i++) total += sorted[i];
                return (float)(1000.0 * worst / total);
            }
        }

        public void Add(float milliseconds) => _milliseconds.Add(milliseconds);

        public void Clear() => _milliseconds.Clear();

        public float ShareSlowerThan(float milliseconds)
        {
            int slow = 0;
            foreach (float ms in _milliseconds)
                if (ms > milliseconds) slow++;
            return (float)slow / Count;
        }
    }
}
