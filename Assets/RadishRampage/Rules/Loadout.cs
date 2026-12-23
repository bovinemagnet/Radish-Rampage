using System;
using System.Collections.Generic;

namespace RadishRampage.Rules
{
    public enum ItemKind
    {
        Weapon,
        Charm
    }

    public struct HeldItem
    {
        public int Id;
        public int Level;
    }

    /// <summary>The weapons and charms Radish is carrying. Up to four of each.</summary>
    public sealed class Loadout
    {
        public const int SlotsPerKind = 4;
        public const int MaxLevel = 5;

        private readonly List<HeldItem> _weapons = new List<HeldItem>(SlotsPerKind);
        private readonly List<HeldItem> _charms = new List<HeldItem>(SlotsPerKind);

        public IReadOnlyList<HeldItem> Weapons => _weapons;
        public IReadOnlyList<HeldItem> Charms => _charms;

        /// <summary>The item's level, or 0 when Radish does not have it.</summary>
        public int LevelOf(ItemKind kind, int id)
        {
            foreach (HeldItem item in Held(kind))
                if (item.Id == id) return item.Level;
            return 0;
        }

        public bool CanTake(ItemKind kind, int id)
        {
            int level = LevelOf(kind, id);
            return level == 0 ? Held(kind).Count < SlotsPerKind : level < MaxLevel;
        }

        /// <summary>A weapon at its best joins up with the charm that goes with it, whichever came last.</summary>
        public bool Combines(int weapon, int charm) => LevelOf(ItemKind.Weapon, weapon) == MaxLevel && LevelOf(ItemKind.Charm, charm) > 0;

        /// <summary>Adds a new item, or raises one Radish already has.</summary>
        public void Take(ItemKind kind, int id)
        {
            if (!CanTake(kind, id)) throw new InvalidOperationException($"No room for {kind} {id}");

            List<HeldItem> held = Held(kind);
            int slot = held.FindIndex(item => item.Id == id);
            if (slot < 0) held.Add(new HeldItem { Id = id, Level = 1 });
            else held[slot] = new HeldItem { Id = id, Level = held[slot].Level + 1 };
        }

        private List<HeldItem> Held(ItemKind kind) => kind == ItemKind.Weapon ? _weapons : _charms;
    }
}
