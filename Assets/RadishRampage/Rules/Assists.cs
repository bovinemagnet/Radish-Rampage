using System;

namespace RadishRampage.Rules
{
    /// <summary>Help a player can switch on. It never changes the map or which cards are dealt.</summary>
    [Flags]
    public enum Assists
    {
        None = 0,
        ExtraHearts = 1,
        /// <summary>Time runs slower for the crowd and the boss, charges and rings included.</summary>
        SlowerEnemies = 2,
        /// <summary>Radish hops over the boss's rings by herself.</summary>
        AutoJump = 4
    }
}
