using System.Linq;

namespace RadishRampage.Rules
{
    /// <summary>A seed small enough to say out loud: four words from a list of twenty.</summary>
    public static class FamilySeed
    {
        public const int Length = 4;

        // Each starts with a different letter, for players who are only just reading.
        // Never change a word or its place: every seed a family has written down would lead somewhere else.
        public static readonly string[] Words =
        {
            "Acorn", "Biscuit", "Cloud", "Duck", "Egg", "Frog", "Giant", "Hedge", "Igloo", "Jelly",
            "Kettle", "Lemon", "Moon", "Noodle", "Otter", "Puddle", "Rocket", "Sock", "Teapot", "Umbrella"
        };

        // One past the last.
        private static readonly ulong Count = From(1, 0, 0, 0, 0);

        /// <summary>Ordinary runs take their seed from the clock, which is far past all of these.</summary>
        public static bool Is(ulong seed) => seed < Count;

        /// <param name="words">Places in <see cref="Words"/>.</param>
        public static ulong From(params int[] words) => words.Aggregate(0UL, (seed, word) => seed * (ulong)Words.Length + (ulong)word);

        /// <summary>The words that lead to this seed, first to last.</summary>
        public static string Say(ulong seed, int length = Length)
        {
            var words = new string[length];
            for (int i = length - 1; i >= 0; i--)
            {
                words[i] = Words[seed % (ulong)Words.Length];
                seed /= (ulong)Words.Length;
            }
            return string.Join(" ", words);
        }
    }
}
