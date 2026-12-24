using System;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>What a bunny is better at than the others. All zeros is an ordinary bunny.</summary>
    [Serializable]
    public struct BunnyAbility
    {
        [Tooltip("Shown after the bunny's name on the title screen.")] public string Title;
        [Tooltip("What it does, in a few words.")] public string Blurb;

        [Header("Thump")]
        [Tooltip("Metres further that a Thump reaches.")] public float FurtherThump;
        [Tooltip("How many fewer defeats charge a Thump.")] public int FewerDefeats;

        [Header("Loaf")]
        [Tooltip("Seconds sooner that a Loaf starts to heal.")] public float SoonerLoaf;
        [Tooltip("Seconds less of Loaf for each heart.")] public float QuickerHearts;

        [Header("Gaze")]
        [Tooltip("How much of their speed enemies lose near this bunny. 0.2 is a fifth.")] [Range(0f, 0.8f)] public float GazeSlows;
        [Tooltip("How near they must be, in metres.")] public float GazeWithin;

        [Header("Binky and twist")]
        [Tooltip("A share of the take-off speed. 0.1 jumps about a fifth higher.")] public float HigherBinky;
        [Tooltip("Metres further that a twist reaches.")] public float WiderTwist;
        [Tooltip("A share of the push. 0.4 flings enemies 40% faster.")] public float HarderFling;

        /// <summary>Everybody's numbers, changed to this bunny's.</summary>
        public RunTuning On(RunTuning tuning)
        {
            tuning.ThumpRadius += FurtherThump;
            tuning.ThumpDefeats = Mathf.Max(1, tuning.ThumpDefeats - FewerDefeats);
            tuning.LoafDelay = Mathf.Max(0f, tuning.LoafDelay - SoonerLoaf);
            tuning.LoafSecondsPerHeart = Mathf.Max(0.1f, tuning.LoafSecondsPerHeart - QuickerHearts);
            tuning.TwistRadius += WiderTwist;
            tuning.TwistPush *= 1f + HarderFling;
            return tuning;
        }
    }
}
