namespace RadishRampage.Rules
{
    /// <summary>
    /// The words that bring phones together. Four of them say which phone on the same network is the host, by the last
    /// number of its address, so that nothing has to be looked up. Six of them say which room of the relay on the internet
    /// it waits in. The rest is a lock: only the host knows which one it is, so nobody comes in who has not seen its screen.
    /// Never change how this works, or two versions of the game would mean different things by the same words.
    /// </summary>
    public static class GameKey
    {
        /// <summary>How many locks there are for each phone.</summary>
        public const int Locks = (int)(Keys / Endings);

        /// <summary>How many gardens can be open on the internet: two words.</summary>
        public const int Rooms = 400;

        /// <summary>How many locks there are for each of the <see cref="Rooms"/>: four words.</summary>
        public const int FarLocks = (int)Keys;

        /// <summary>How many words lead over the internet.</summary>
        public const int FarLength = FamilySeed.Length + 2;

        private const ulong Keys = 160000;
        private const ulong Endings = 256;
        // One undoes the other: together they make 1 more than a multiple of Keys.
        private const ulong Shuffle = 98317;
        private const ulong Unshuffle = 147653;
        // One past the last that six words can say. It tells the two kinds apart.
        private const ulong Far = Keys * Rooms;

        /// <param name="ending">The last number of the host's address.</param>
        /// <param name="its">Which of the <see cref="Locks"/>, by chance.</param>
        /// <returns>To be said with <see cref="Say"/>.</returns>
        public static ulong ForHost(byte ending, int its) => ((ulong)its * Endings + ending) * Shuffle % Keys;

        /// <summary>The last number of the host's address.</summary>
        public static byte HostOf(ulong key) => (byte)(key * Unshuffle % Keys % Endings);

        /// <param name="its">Which of the <see cref="FarLocks"/>, by chance.</param>
        public static ulong ForRoom(int room, int its) => Far + (ulong)room * Keys + (ulong)its;

        public static bool IsFar(ulong key) => key >= Far;

        public static int RoomOf(ulong key) => (int)((key - Far) / Keys);

        /// <summary>
        /// How many wrong words a host puts up with. At home that is more than a family's fingers slip. Over the internet
        /// there is so much more to guess from that it can be more, and a stranger takes longer to lock a garden.
        /// </summary>
        public static int Tries(ulong key) => IsFar(key) ? 100 : 10;

        /// <summary>The words that a friend has to pick.</summary>
        public static string Say(ulong key) => IsFar(key) ? FamilySeed.Say(key - Far, FarLength) : FamilySeed.Say(key);

        /// <param name="words">Four or six places in <see cref="FamilySeed.Words"/>.</param>
        public static ulong From(params int[] words) => FamilySeed.From(words) + (words.Length == FarLength ? Far : 0);
    }
}
