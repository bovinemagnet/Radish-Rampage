using NUnit.Framework;

namespace RadishRampage.Tests
{
    public class FrameStatsTests
    {
        [Test]
        public void ReportsAverageWorstOnePercentAndLateShare()
        {
            var stats = new FrameStats();
            for (int i = 0; i < 198; i++) stats.Add(10f);
            stats.Add(50f);
            stats.Add(30f);

            Assert.AreEqual(200, stats.Count);
            Assert.AreEqual(1000f / ((1980f + 80f) / 200f), stats.AverageFps, 0.01f);
            Assert.AreEqual(1000f / 40f, stats.OnePercentLowFps, 0.01f);
            Assert.AreEqual(0.01f, stats.ShareSlowerThan(20f), 1e-4f);
        }

        [Test]
        public void ClearStartsAgain()
        {
            var stats = new FrameStats();
            stats.Add(10f);
            stats.Clear();
            Assert.AreEqual(0, stats.Count);
        }
    }
}
