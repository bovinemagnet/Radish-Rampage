using System;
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
        // How many weapons, and how many charms, the free game has. The weights are right for this many.
        private const int UsualShelf = 5;

        /// <summary>
        /// Picks three different cards. The answer depends only on the seed, the level, the loadout and what is
        /// open, so two phones that share those are offered the same things.
        /// </summary>
        /// <param name="recipes">Which weapon goes with which charm.</param>
        public static Offer[] Roll(ulong seed, int level, Loadout loadout, ItemSet open, (int weapon, int charm)[] recipes)
        {
            var random = new SeededRandom(seed, FirstStream + (ulong)level);
            List<(Offer, int)> pool = Collect(loadout, open, recipes);

            var offers = new Offer[Choices];
            for (int card = 0; card < Choices; card++)
                offers[card] = pool.Count > 0 ? Draw(pool, ref random) : new Offer { Treat = (Treat)(card + 1) };
            return offers;
        }

        /// <summary>Picks one new thing or upgrade, or a treat when everything is at its best.</summary>
        public static Offer RollOne(ref SeededRandom random, Loadout loadout, ItemSet open, (int weapon, int charm)[] recipes)
        {
            List<(Offer, int)> pool = Collect(loadout, open, recipes);
            return pool.Count > 0 ? Draw(pool, ref random) : new Offer { Treat = Treat.Nibble };
        }

        /// <summary>
        /// Everything that could be offered, and how likely each is. On a longer shelf there is more that is new
        /// and goes with nothing, so what Radish has, or what would go with it, counts for more to keep its share.
        /// </summary>
        private static List<(Offer offer, int weight)> Collect(Loadout loadout, ItemSet open, (int weapon, int charm)[] recipes)
        {
            var pool = new List<(Offer offer, int weight)>();
            int strangers = 0, extra = 0;
            foreach (ItemKind kind in new[] { ItemKind.Weapon, ItemKind.Charm })
            {
                int shelf = 0, before = strangers;
                for (int id = 0; id < ItemSet.MostOfAKind; id++)
                {
                    if (!open.Has(kind, id)) continue;
                    shelf++;
                    if (!loadout.CanTake(kind, id)) continue;
                    var offer = new Offer { Kind = kind, Id = id, NextLevel = loadout.LevelOf(kind, id) + 1 };
                    bool stranger = offer.NextLevel == 1 && !GoesWithSomething(kind, id);
                    if (stranger) strangers++;
                    pool.Add((offer, stranger ? 0 : offer.NextLevel == 1 ? NewWeight : UpgradeWeight));
                }
                if (strangers > before) extra += Math.Max(0, shelf - UsualShelf);
            }

            int usual = Math.Max(1, strangers - extra);
            int share = Math.Max(1, (strangers + usual / 2) / usual);
            for (int i = 0; i < pool.Count; i++) pool[i] = (pool[i].offer, pool[i].weight == 0 ? NewWeight : pool[i].weight * share);
            return pool;

            bool GoesWithSomething(ItemKind kind, int id)
            {
                foreach ((int weapon, int charm) in recipes)
                    if (kind == ItemKind.Weapon ? weapon == id && loadout.LevelOf(ItemKind.Charm, charm) > 0 : charm == id && loadout.LevelOf(ItemKind.Weapon, weapon) > 0) return true;
                return false;
            }
        }

        private static Offer Draw(List<(Offer offer, int weight)> pool, ref SeededRandom random)
        {
            int total = 0;
            foreach ((_, int weight) in pool) total += weight;

            int roll = random.NextInt(total);
            int index = 0;
            while (roll >= pool[index].weight) roll -= pool[index++].weight;

            Offer drawn = pool[index].offer;
            pool.RemoveAt(index);
            return drawn;
        }
    }
}
