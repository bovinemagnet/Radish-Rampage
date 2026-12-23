using System;

namespace RadishRampage
{
    public enum ShopAnswer
    {
        /// <summary>The full game belongs to this player.</summary>
        Theirs,
        NotTheirs,
        CannotAsk
    }

    /// <summary>All that the game asks of an app store. Answers may take a while to come.</summary>
    public interface IShop
    {
        /// <summary>In the store's own words. Null while the store cannot be reached, and then nothing is on sale.</summary>
        string Price { get; }

        void Buy(Action<ShopAnswer> answered);

        /// <summary>Asks whether this player bought it before, perhaps on another phone.</summary>
        void Restore(Action<ShopAnswer> answered);
    }

    /// <summary>
    /// Stands in for the real stores until there are accounts to sell from. It gives the full game away in the
    /// family's own builds. In any other build it sells nothing.
    /// </summary>
    public sealed class PretendShop : IShop
    {
        public string Price => FamilyBuild.Is ? "nothing" : null;

        public void Buy(Action<ShopAnswer> answered) => answered(FamilyBuild.Is ? ShopAnswer.Theirs : ShopAnswer.CannotAsk);

        public void Restore(Action<ShopAnswer> answered) => answered(FamilyBuild.Is ? ShopAnswer.NotTheirs : ShopAnswer.CannotAsk);
    }
}
