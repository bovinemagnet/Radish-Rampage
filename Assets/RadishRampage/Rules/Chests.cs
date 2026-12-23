namespace RadishRampage.Rules
{
    public enum FindKind
    {
        Item,
        Crumbs,
        Hearts
    }

    /// <summary>What was in a chest.</summary>
    public struct Find
    {
        public FindKind Kind;
        /// <summary>The item, when there is one.</summary>
        public Offer Offer;
    }

    public static class Chests
    {
        private const ulong FirstStream = 3000;
        private const int ItemShare = 45;
        private const int CrumbShare = 35;

        /// <param name="luck">Percentage points added to the chance of an item.</param>
        /// <param name="recipes">Which weapon goes with which charm.</param>
        public static Find Open(ulong seed, int chest, int luck, Loadout loadout, ItemSet open, (int weapon, int charm)[] recipes)
        {
            var random = new SeededRandom(seed, FirstStream + (ulong)chest);
            int roll = random.NextInt(100) - luck;
            if (roll < ItemShare)
            {
                Offer offer = LevelUps.RollOne(ref random, loadout, open, recipes);
                return offer.Treat == Treat.None ? new Find { Kind = FindKind.Item, Offer = offer } : new Find { Kind = FindKind.Hearts };
            }
            return new Find { Kind = roll < ItemShare + CrumbShare ? FindKind.Crumbs : FindKind.Hearts };
        }
    }
}
