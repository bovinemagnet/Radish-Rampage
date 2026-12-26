namespace RadishRampage.Rules
{
    /// <summary>
    /// The four words that bring phones together. On one network they say which phone is the host, so that nothing has
    /// to be looked up: the last two numbers of its address, well shuffled. Never change how, or two versions of the
    /// game would mean different phones by the same words.
    /// </summary>
    public static class GameKey
    {
        private const ulong Keys = 160000;
        // What two numbers up to 255 can say. The other keys mean nothing yet, which shows up most slips of the finger.
        private const ulong Phones = 65536;
        // One undoes the other: together they make 1 more than a multiple of Keys.
        private const ulong Shuffle = 98317;
        private const ulong Unshuffle = 147653;

        /// <param name="third">The third number of the host's address.</param>
        /// <param name="fourth">The last one.</param>
        /// <returns>To be said with <see cref="FamilySeed.Say"/>.</returns>
        public static ulong ForHost(byte third, byte fourth) => (third * 256UL + fourth) * Shuffle % Keys;

        public static bool TryReadHost(ulong key, out byte third, out byte fourth)
        {
            ulong phone = key * Unshuffle % Keys;
            third = (byte)(phone / 256);
            fourth = (byte)(phone % 256);
            return key < Keys && phone < Phones;
        }
    }
}
