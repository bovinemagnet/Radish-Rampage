using System;
using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>What a weapon's projectile does once it leaves Radish.</summary>
    public enum WeaponBehaviour
    {
        /// <summary>Flies at the nearest enemy. It can widen, shove, stop on a hit or come back.</summary>
        Throw,
        /// <summary>Stays where Radish stepped and hurts whatever stands in it.</summary>
        Trail,
        /// <summary>Circles Radish for ever, at its range from her.</summary>
        Orbit,
        /// <summary>Stands where Radish put it, and throws at the nearest enemy by itself.</summary>
        Plant,
        /// <summary>Rolls along the ground, gathering speed downhill. The faster it goes the harder it hits.</summary>
        Roll,
        /// <summary>Lands on an enemy picked at random.</summary>
        Strike
    }

    [Serializable]
    public struct WeaponStats
    {
        public float Damage;
        [Tooltip("Seconds between shots. Orbit: seconds before it can hurt the same enemy again.")] public float Cooldown;
        [Tooltip("How many fly out at once.")] public int Count;
        [Tooltip("Angle between them, in degrees.")] public float Spread;
        public float Radius;
        [Tooltip("How much wider it gets each second.")] public float Widening;
        public float Speed;
        [Tooltip("How far it flies before it stops or turns back. Orbit: how far from Radish it circles.")] public float Range;
        public float Push;
        [Tooltip("Enemies it can hit before it is used up. 0 means no limit.")] public int MaxHits;
        [Tooltip("When it is used up it pops, and hurts everything this close. 0 means no pop.")] public float Blast;
        [Tooltip("Comes back to Radish, hitting again on the way.")] public bool Returns;
        [Tooltip("Seconds it lasts. Not for Throw or Orbit.")] public float Lifetime;
        [Tooltip("Trail and Roll: seconds between hurts. Plant: seconds between its throws.")] public float Tick;
    }

    /// <summary>A weapon, as numbers. Adding one that reuses a behaviour needs no code.</summary>
    [CreateAssetMenu(menuName = "Radish Rampage/Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string Title;
        [TextArea] public string Blurb;
        [Tooltip("What the level 3 and level 5 upgrades say.")] public string BonusBlurb;
        public Texture2D Icon;
        [Tooltip("Clover it costs in the Burrow. 0 means Radish has it from the start.")] public int Price;
        [Tooltip("Comes with the full game. Until then the Burrow never shows it, and family seeds always leave it out.")] public bool FullGame;
        [Tooltip("Modelled one metre in radius. It is scaled to the weapon's radius.")] public Mesh Mesh;
        [Tooltip("Plant only: what stands in the garden, at its real size. The other mesh is what it throws.")] public Mesh Planted;
        [Tooltip("Height above the ground.")] public float DrawHeight = 0.6f;
        [Tooltip("Spin in degrees a second.")] public float Spin;
        public WeaponBehaviour Behaviour;
        public WeaponStats LevelOne;
        [Tooltip("Extra projectiles at level 3 and again at level 5.")] public int BonusCount;
        [Tooltip("Extra radius at level 3 and again at level 5, as a share.")] public float BonusRadius;

        /// <summary>The numbers at a level from 1 to 5. Every level hits harder and faster.</summary>
        public virtual WeaponStats AtLevel(int level)
        {
            int bonuses = level >= 5 ? 2 : level >= 3 ? 1 : 0;
            WeaponStats stats = LevelOne;
            stats.Damage *= 1f + 0.35f * (level - 1);
            stats.Cooldown *= math.pow(0.93f, level - 1);
            stats.Count += BonusCount * bonuses;
            stats.Radius *= 1f + BonusRadius * bonuses;
            return stats;
        }

        public string DescribeLevel(int level) =>
            level == 1 ? Blurb : level == 3 || level == 5 ? BonusBlurb : "Hits harder and faster";
    }
}
