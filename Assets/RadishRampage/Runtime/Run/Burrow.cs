using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadishRampage.Rules;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>A weapon or charm as it sits on the Burrow's shelf.</summary>
    public readonly struct ShelfItem
    {
        public readonly ItemKind Kind;
        public readonly int Id;
        /// <summary>The name of its data file. Kept in the save, so it must not change.</summary>
        public readonly string Key;
        public readonly string Title;
        public readonly string Blurb;
        public readonly Texture2D Icon;
        /// <summary>In Clover. 0 means Radish has it from the start.</summary>
        public readonly int Price;
        public readonly bool FullGame;

        public ShelfItem(int id, WeaponData weapon) =>
            (Kind, Id, Key, Title, Blurb, Icon, Price, FullGame) = (ItemKind.Weapon, id, weapon.name, weapon.Title, weapon.Blurb, weapon.Icon, weapon.Price, weapon.FullGame);

        public ShelfItem(int id, CharmData charm) =>
            (Kind, Id, Key, Title, Blurb, Icon, Price, FullGame) = (ItemKind.Charm, id, charm.name, charm.Title, charm.Blurb, charm.Icon, charm.Price, charm.FullGame);
    }

    /// <summary>One of the best runs on a map.</summary>
    public readonly struct BestRun
    {
        public readonly int Splats;
        public readonly int Seconds;
        /// <summary>Who played it, by number, the same way the player's choice is kept.</summary>
        public readonly int Bunny;

        public BestRun(int splats, int seconds, int bunny) => (Splats, Seconds, Bunny) = (splats, seconds, bunny);
    }

    /// <summary>What has been earned on this device: Clover, the things it has bought, hats, and the best runs.</summary>
    public sealed class Burrow
    {
        // Only ever add to the end, so that every version reads every other. Nobody should lose what they have earned.
        private const byte Version = 5;
        public const int MostBestRuns = 10;

        private readonly HashSet<string> _bought = new HashSet<string>();
        private readonly HashSet<string> _hats = new HashSet<string>();
        // By the name of the map's data file, which must not change.
        private readonly Dictionary<string, List<BestRun>> _bestRuns = new Dictionary<string, List<BestRun>>();
        private string _wearing = "";
        private bool _hasFullGame;

        public int Clover { get; private set; }

        /// <summary>The most splats in one run.</summary>
        public int Best { get; private set; }

        /// <summary>Whether the full game has been bought. It opens the shelf to more things, which still cost Clover.</summary>
        public bool HasFullGame
        {
            get => _hasFullGame;
            set
            {
                _hasFullGame = value;
                Save();
            }
        }

        private static string FilePath => Path.Combine(SavedRun.Folder ?? Application.persistentDataPath, "burrow.save");

        /// <summary>Everything that can be seen on the shelf. Things from the full game stay out of sight until it is bought.</summary>
        public IEnumerable<ShelfItem> Shelf(RunContent content) => All(content).Where(item => _hasFullGame || !item.FullGame);

        /// <summary>
        /// The whole free game. It is what a family seed offers, so that two phones always match, whatever
        /// has been bought on them.
        /// </summary>
        public static ItemSet FreeItems(RunContent content) => Set(All(content).Where(item => !item.FullGame));

        /// <summary>Everything there is, for a player who has bought it all.</summary>
        public static ItemSet EveryItem(RunContent content) => Set(All(content)).WithFullGame();

        private static IEnumerable<ShelfItem> All(RunContent content) =>
            content.Weapons.Select((w, id) => new ShelfItem(id, w)).Concat(content.Charms.Select((c, id) => new ShelfItem(id, c)));

        private static ItemSet Set(IEnumerable<ShelfItem> items) => items.Aggregate(new ItemSet(), (set, item) => set.With(item.Kind, item.Id));

        public static Burrow Load()
        {
            var burrow = new Burrow();
            if (!SaveFile.TryRead(FilePath, out byte[] data)) return burrow;
            using var from = new BinaryReader(new MemoryStream(data));
            byte version = from.ReadByte();
            burrow.Clover = from.ReadInt32();
            for (int count = from.ReadInt32(); count > 0; count--) burrow._bought.Add(from.ReadString());
            if (version >= 2) burrow._hasFullGame = from.ReadBoolean();
            if (version < 3) return burrow;
            for (int count = from.ReadInt32(); count > 0; count--) burrow._hats.Add(from.ReadString());
            burrow._wearing = from.ReadString();
            if (version >= 4) burrow.Best = from.ReadInt32();
            if (version < 5) return burrow;
            for (int maps = from.ReadInt32(); maps > 0; maps--)
            {
                var runs = new List<BestRun>();
                burrow._bestRuns.Add(from.ReadString(), runs);
                for (int count = from.ReadInt32(); count > 0; count--) runs.Add(new BestRun(from.ReadInt32(), from.ReadInt32(), from.ReadInt32()));
            }
            return burrow;
        }

        public bool Has(in ShelfItem item) => (_hasFullGame || !item.FullGame) && (item.Price == 0 || _bought.Contains(item.Key));

        /// <summary>What a run may offer.</summary>
        public ItemSet Open(RunContent content)
        {
            ItemSet open = Set(Shelf(content).Where(item => Has(item)));
            return _hasFullGame ? open.WithFullGame() : open;
        }

        /// <summary>The cheapest thing still to be had. False when the shelf is bare.</summary>
        public bool TryFindNext(RunContent content, out ShelfItem next)
        {
            next = Shelf(content).Where(item => !Has(item)).OrderBy(item => item.Price).FirstOrDefault();
            return next.Key != null;
        }

        /// <summary>
        /// What this goes with in a recipe, or null. A recipe that needs the full game stays a secret until that
        /// is bought, even when half of it is free.
        /// </summary>
        public string Rumour(RunContent content, ShelfItem item)
        {
            RecipeData recipe = content.Recipes.FirstOrDefault(r => (_hasFullGame || !r.NeedsFullGame) && (item.Kind == ItemKind.Weapon ? r.From.name : r.With.name) == item.Key);
            if (recipe == null) return null;
            return item.Kind == ItemKind.Weapon ? $"Psst! At level 5 it goes with {recipe.With.Title}" : $"Psst! It goes with a level 5 {recipe.From.Title}";
        }

        public bool Has(HatData hat) => _hats.Contains(hat.name);

        /// <summary>Keeps the hats that this run has earned, and returns the ones that are new.</summary>
        public HatData[] Award(RunContent content, Run run)
        {
            HatData[] earned = content.Hats.Where(hat => !Has(hat) && hat.EarnedIn(run)).ToArray();
            if (earned.Length == 0) return earned;
            foreach (HatData hat in earned) _hats.Add(hat.name);
            Save();
            return earned;
        }

        /// <summary>The hat that is on, or null for bare ears.</summary>
        public HatData Wearing(RunContent content) => content.Hats.FirstOrDefault(hat => hat.name == _wearing);

        /// <summary>Puts a hat on, or takes it off with null.</summary>
        public void Wear(HatData hat)
        {
            _wearing = hat == null ? "" : hat.name;
            Save();
        }

        /// <summary>Remembers the most splats in one run. True when this is more than ever before.</summary>
        public bool KeepBest(int splats)
        {
            if (splats <= Best) return false;
            Best = splats;
            Save();
            return true;
        }

        /// <summary>The best runs on a map, with the most splats first.</summary>
        public IReadOnlyList<BestRun> BestRuns(MapData map) => _bestRuns.TryGetValue(map.name, out List<BestRun> runs) ? runs : (IReadOnlyList<BestRun>)Array.Empty<BestRun>();

        /// <summary>Puts a run among the best on its map. Returns its place, from 1, or 0 when it is not one of them.</summary>
        public int KeepRun(MapData map, BestRun run)
        {
            if (run.Splats <= 0) return 0;
            if (!_bestRuns.TryGetValue(map.name, out List<BestRun> runs)) _bestRuns.Add(map.name, runs = new List<BestRun>());
            // One that is only as good goes below whoever was there first.
            int above = runs.Count(other => other.Splats >= run.Splats);
            if (above >= MostBestRuns) return 0;
            runs.Insert(above, run);
            if (runs.Count > MostBestRuns) runs.RemoveAt(MostBestRuns);
            Save();
            return above + 1;
        }

        public void Bank(int clover)
        {
            Clover += clover;
            Save();
        }

        /// <summary>Returns false when there is not enough Clover, or it has been bought already.</summary>
        public bool TryBuy(in ShelfItem item)
        {
            if (Has(item) || Clover < item.Price) return false;
            Clover -= item.Price;
            _bought.Add(item.Key);
            Save();
            return true;
        }

        private void Save()
        {
            using var stream = new MemoryStream();
            using var to = new BinaryWriter(stream);
            to.Write(Version);
            to.Write(Clover);
            to.Write(_bought.Count);
            foreach (string key in _bought) to.Write(key);
            to.Write(_hasFullGame);
            to.Write(_hats.Count);
            foreach (string key in _hats) to.Write(key);
            to.Write(_wearing);
            to.Write(Best);
            to.Write(_bestRuns.Count);
            foreach (KeyValuePair<string, List<BestRun>> map in _bestRuns)
            {
                to.Write(map.Key);
                to.Write(map.Value.Count);
                foreach (BestRun run in map.Value)
                {
                    to.Write(run.Splats);
                    to.Write(run.Seconds);
                    to.Write(run.Bunny);
                }
            }
            SavedRun.TryWrite(FilePath, stream.ToArray());
        }
    }
}
