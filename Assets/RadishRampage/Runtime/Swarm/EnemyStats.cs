using System;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>The one thing an enemy does. A new enemy that reuses one of these needs no code.</summary>
    public enum EnemyTrick : byte
    {
        /// <summary>Runs straight at Radish.</summary>
        Chase,
        /// <summary>Stops, winds up, then charges in a straight line.</summary>
        Charge,
        /// <summary>Rolls: fast downhill, slow uphill, and too heavy to turn quickly.</summary>
        Roll
    }

    public enum EnemyMood : byte
    {
        Chase,
        WindUp,
        Charge,
        Rest
    }

    [Serializable]
    public struct EnemyStats
    {
        public EnemyTrick Trick;
        public float Speed;
        public float Health;
        public float Size;
        public int Crumbs;
        [Tooltip("Share of a weapon's damage stopped from the side it is facing. What Radish does herself gets past, and nobody holds a shield up while dizzy. 0 for no shield.")] [Range(0f, 0.9f)] public float Shield;

        // Used by the Charge trick only.
        public float ChargeRange;
        public float WindUpSeconds;
        public float ChargeSpeed;
        public float ChargeSeconds;
        public float RestSeconds;

        // Used by the Roll trick only.
        [Tooltip("How much a slope changes its speed. 2 doubles it on ground that falls half a metre each metre.")] public float RollGain;

        /// <summary>The plain chaser from milestone 2.</summary>
        public static EnemyStats Plain => new EnemyStats { Speed = 4.6f, Health = 10f, Size = 1f, Crumbs = 1 };
    }
}
