using System.Collections.Generic;

namespace RadishRampage.Rules
{
    /// <summary>Small one-off rewards that fill a card when there is nothing left to upgrade.</summary>
    public enum Treat
    {
        None,
        Nibble,
        BigSneeze,
        FreshPaws
    }

    /// <summary>One card on the level-up screen.</summary>
    public struct Offer
    {
        public Treat Treat;
        public ItemKind Kind;
        public int Id;
        public int NextLevel;
    }

    public static class LevelUps
    {
        public const int Choices = 3;
        /// <summary>Shrine cards count as levels from here up, so they never share a level's rolls.</summary>
        public const int FirstShrine = 500;

        // Every level-up has a stream of its own, so nothing else in a run can disturb the choices.
        private const ulong FirstStream = 1000;
        private const int NewWeight = 3;
        private const int UpgradeWeight = 4;

        /// <summary>
        /// Picks three different cards. The answer depends only on the seed, the level and the loadout,
        /// so two phones playing one seed are offered the same things.
        /// </summary>
        public static Offer[] Roll(ulong seed, int level, Loadout loadout, int weaponCount, int charmCount)
        {
            var random = new SeededRandom(seed, FirstStream + (ulong)level);
            var pool = new List<Offer>();
            Collect(pool, loadout, ItemKind.Weapon, weaponCount);
            Collect(pool, loadout, ItemKind.Charm, charmCount);

            var offers = new Offer[Choices];
            for (int card = 0; card < Choices; card++)
                offers[card] = pool.Count > 0 ? Draw(pool, ref random) : new Offer { Treat = (Treat)(card + 1) };
            return offers;
        }

        /// <summary>Picks one new thing or upgrade, or a treat when everything is at its best.</summary>
        public static Offer RollOne(ref SeededRandom random, Loadout loadout, int weaponCount, int charmCount)
        {
            var pool = new List<Offer>();
            Collect(pool, loadout, ItemKind.Weapon, weaponCount);
            Collect(pool, loadout, ItemKind.Charm, charmCount);
            return pool.Count > 0 ? Draw(pool, ref random) : new Offer { Treat = Treat.Nibble };
        }

        private static void Collect(List<Offer> pool, Loadout loadout, ItemKind kind, int count)
        {
            for (int id = 0; id < count; id++)
                if (loadout.CanTake(kind, id))
                    pool.Add(new Offer { Kind = kind, Id = id, NextLevel = loadout.LevelOf(kind, id) + 1 });
        }

        private static Offer Draw(List<Offer> pool, ref SeededRandom random)
        {
            int total = 0;
            foreach (Offer offer in pool) total += Weight(offer);

            int roll = random.NextInt(total);
            int index = 0;
            while (roll >= Weight(pool[index])) roll -= Weight(pool[index++]);

            Offer drawn = pool[index];
            pool.RemoveAt(index);
            return drawn;
        }

        private static int Weight(Offer offer) => offer.NextLevel == 1 ? NewWeight : UpgradeWeight;
    }
}
