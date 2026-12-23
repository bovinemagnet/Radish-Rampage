using System;

namespace RadishRampage.Rules
{
    /// <summary>
    /// Integer-only random generator (PCG32). The same seed gives the same numbers on every phone,
    /// so it is the only generator allowed for maps and upgrade choices.
    /// </summary>
    public struct SeededRandom
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private ulong _state;
        private readonly ulong _increment;

        /// <param name="seed">The run's seed.</param>
        /// <param name="stream">Separates uses of one seed, so map rolls never disturb upgrade rolls.</param>
        public SeededRandom(ulong seed, ulong stream)
        {
            _increment = (stream << 1) | 1UL;
            _state = 0UL;
            NextUInt();
            _state = unchecked(_state + seed);
            NextUInt();
        }

        public uint NextUInt()
        {
            unchecked
            {
                ulong old = _state;
                _state = old * Multiplier + _increment;
                uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
                int rotation = (int)(old >> 59);
                return (xorShifted >> rotation) | (xorShifted << (-rotation & 31));
            }
        }

        /// <summary>Returns an unbiased whole number from 0 up to, but not including, <paramref name="bound"/>.</summary>
        public int NextInt(int bound)
        {
            if (bound <= 0) throw new ArgumentOutOfRangeException(nameof(bound));

            uint range = (uint)bound;
            uint threshold = unchecked(0u - range) % range;
            while (true)
            {
                uint value = NextUInt();
                if (value >= threshold) return (int)(value % range);
            }
        }
    }
}
