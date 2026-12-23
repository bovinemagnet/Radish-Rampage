using System;
using UnityEngine;

namespace RadishRampage
{
    [Serializable]
    public struct RunTuning
    {
        public int Hearts;
        [Tooltip("Hearts healed by every level-up.")] public int HeartsPerLevel;
        [Tooltip("Seconds of safety after being hit.")] public float SafeSeconds;
        public float PickUpRadius;
        [Tooltip("Defeats needed to charge a Thump.")] public int ThumpDefeats;
        public float ThumpRadius;
        public float ThumpDamage;
        public float ThumpStun;
        public float TwistRadius;
        public float TwistDamage;
        public float TwistPush;
        [Tooltip("Seconds of stillness before a Loaf starts to heal.")] public float LoafDelay;
        [Tooltip("Seconds of Loaf for each heart.")] public float LoafSecondsPerHeart;

        public static RunTuning Default => new RunTuning
        {
            Hearts = 5,
            HeartsPerLevel = 1,
            SafeSeconds = 1.5f,
            PickUpRadius = 4f,
            ThumpDefeats = 25,
            ThumpRadius = 8f,
            ThumpDamage = 25f,
            ThumpStun = 2.5f,
            TwistRadius = 3.5f,
            TwistDamage = 5f,
            TwistPush = 16f,
            LoafDelay = 2f,
            LoafSecondsPerHeart = 3f
        };
    }

    /// <summary>Everything a run is made of. Order matters: the first weapon is the starter.</summary>
    [CreateAssetMenu(menuName = "Radish Rampage/Run content")]
    public sealed class RunContent : ScriptableObject
    {
        public WeaponData[] Weapons;
        public CharmData[] Charms;
        public EnemyData[] Enemies;
        public BossData Boss;
        public RabbitTuning Rabbit = RabbitTuning.Default;
        public RunTuning Tuning = RunTuning.Default;
    }
}
