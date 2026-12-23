using System;

namespace RadishRampage.Rules
{
    /// <summary>
    /// How hard the run is at a moment. It scales with the length of the run, so a four-minute
    /// Quick Hop climbs the same hill twice as fast.
    /// </summary>
    public static class Difficulty
    {
        public const int MostEnemies = 300;

        private const int FirstCrowd = 14;
        private const int CrowdAtStampede = 230;
        private const float HealthAtStampede = 9f;
        private const float SpeedAtStampede = 1.15f;

        public static bool IsStampede(float seconds, float runLength) => seconds >= runLength;

        public static int CrowdWanted(float seconds, float runLength)
        {
            if (IsStampede(seconds, runLength)) return MostEnemies;
            float progress = seconds / runLength;
            // A gentle first minute or two, then it builds.
            return (int)(FirstCrowd + (CrowdAtStampede - FirstCrowd) * Math.Pow(progress, 1.4));
        }

        public static float HealthScale(float seconds, float runLength)
        {
            float progress = Math.Min(seconds / runLength, 1f);
            float minutes = StampedeMinutes(seconds, runLength);
            return 1f + (HealthAtStampede - 1f) * progress * progress + minutes * minutes * 12f;
        }

        public static float SpeedScale(float seconds, float runLength)
        {
            float progress = Math.Min(seconds / runLength, 1f);
            return 1f + (SpeedAtStampede - 1f) * progress + StampedeMinutes(seconds, runLength) * 0.4f;
        }

        /// <summary>Hearts lost to one hit. Rises in the Stampede, so no build can stand in it for ever.</summary>
        public static int HeartsPerHit(float seconds, float runLength) => 1 + (int)(StampedeMinutes(seconds, runLength) / 2f);

        /// <summary>
        /// How far a weapon still shoves the crowd, from 1 down to 0. The vegetables dig their heels in over the
        /// first four minutes of the Stampede. Otherwise enough weapons at once keep all of them stunned for good.
        /// </summary>
        public static float PushLeft(float seconds, float runLength) => 1f - Math.Min(1f, StampedeMinutes(seconds, runLength) / 4f);

        private static float StampedeMinutes(float seconds, float runLength) => Math.Max(0f, seconds - runLength) / 60f;
    }
}
