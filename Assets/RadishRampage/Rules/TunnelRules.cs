using System;

namespace RadishRampage.Rules
{
    public enum TunnelEnd
    {
        /// <summary>The earth settles behind her, and that is all.</summary>
        FillsIn,
        /// <summary>The roof falls in once she is out, and whoever stands on it goes with it.</summary>
        CavesIn
    }

    /// <summary>How tunnels behave. The game's data says what is usual, and a player can change it.</summary>
    [Serializable]
    public struct TunnelRules
    {
        public const int NoLimit = -1;

        public TunnelEnd After;
        /// <summary>How many she may dig in one run, or <see cref="NoLimit"/>.</summary>
        public int MostInARun;
        /// <summary>100 is the usual length.</summary>
        public int LengthPercent;
    }
}
