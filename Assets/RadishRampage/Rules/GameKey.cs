namespace RadishRampage.Rules
{
    /// <summary>
    /// The four words that bring phones together. They say which phone on the network is the host, by the last number
    /// of its address, so that nothing has to be looked up. The rest is a lock: only the host knows which one it is, so
    /// nobody comes in who has not seen its screen. Never change how this works, or two versions of the game would mean
    /// different things by the same words.
    /// </summary>
    public static class GameKey
    {
        /// <summary>How many locks there are for each phone.</summary>
        public const int Locks = (int)(Keys / Endings);

        private const ulong Keys = 160000;
        private const ulong Endings = 256;
        // One undoes the other: together they make 1 more than a multiple of Keys.
        private const ulong Shuffle = 98317;
        private const ulong Unshuffle = 147653;

        /// <param name="ending">The last number of the host's address.</param>
        /// <param name="its">Which of the <see cref="Locks"/>, by chance.</param>
        /// <returns>To be said with <see cref="FamilySeed.Say"/>.</returns>
        public static ulong ForHost(byte ending, int its) => ((ulong)its * Endings + ending) * Shuffle % Keys;

        /// <summary>The last number of the host's address.</summary>
        public static byte HostOf(ulong key) => (byte)(key * Unshuffle % Keys % Endings);
    }
}
