using System;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>Something a family can turn up or down while playing, to find out what is fun.</summary>
    public enum Dial
    {
        HowMany,
        VegetableHealth,
        VegetableSpeed,
        BossHealth,
        WeaponDamage,
        Crumbs,
        RadishSpeed,
        BinkyHeight
    }

    /// <summary>
    /// Percentages laid over the numbers in the data files, which are never touched. Nothing is saved: closing the
    /// game puts everything back to 100.
    /// </summary>
    public sealed class Dials
    {
        public const int Least = 30;
        public const int Normal = 100;
        public const int Most = 300;

        public static readonly Dial[] All = (Dial[])Enum.GetValues(typeof(Dial));

        private readonly int[] _percents = new int[All.Length];

        public Dials() => Reset();

        public int this[Dial dial]
        {
            get => _percents[(int)dial];
            set => _percents[(int)dial] = math.clamp(value, Least, Most);
        }

        /// <summary>What to multiply by. 1 is normal.</summary>
        public float Share(Dial dial) => _percents[(int)dial] / 100f;

        public void Reset() => Array.Fill(_percents, Normal);
    }
}
