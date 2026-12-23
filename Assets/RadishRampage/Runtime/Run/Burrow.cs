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

        public ShelfItem(int id, WeaponData weapon) =>
            (Kind, Id, Key, Title, Blurb, Icon, Price) = (ItemKind.Weapon, id, weapon.name, weapon.Title, weapon.Blurb, weapon.Icon, weapon.Price);

        public ShelfItem(int id, CharmData charm) =>
            (Kind, Id, Key, Title, Blurb, Icon, Price) = (ItemKind.Charm, id, charm.name, charm.Title, charm.Blurb, charm.Icon, charm.Price);
    }

    /// <summary>What has been earned on this device: Clover, and the things it has bought.</summary>
    public sealed class Burrow
    {
        // A newer game must still read this one. Nobody should ever lose what they have earned.
        private const byte Version = 1;

        private readonly HashSet<string> _bought = new HashSet<string>();

        public int Clover { get; private set; }

        private static string FilePath => Path.Combine(SavedRun.Folder ?? Application.persistentDataPath, "burrow.save");

        public static List<ShelfItem> Shelf(RunContent content) =>
            content.Weapons.Select((w, id) => new ShelfItem(id, w)).Concat(content.Charms.Select((c, id) => new ShelfItem(id, c))).ToList();

        public static Burrow Load()
        {
            var burrow = new Burrow();
            if (!SaveFile.TryRead(FilePath, out byte[] data)) return burrow;
            using var from = new BinaryReader(new MemoryStream(data));
            if (from.ReadByte() != Version) return burrow;
            burrow.Clover = from.ReadInt32();
            for (int count = from.ReadInt32(); count > 0; count--) burrow._bought.Add(from.ReadString());
            return burrow;
        }

        public bool Has(in ShelfItem item) => item.Price == 0 || _bought.Contains(item.Key);

        /// <summary>What a run may offer.</summary>
        public ItemSet Open(RunContent content)
        {
            var set = new ItemSet();
            foreach (ShelfItem item in Shelf(content))
                if (Has(item)) set = set.With(item.Kind, item.Id);
            return set;
        }

        /// <summary>What a run from a family seed may offer: the same on every phone, whatever has been bought there.</summary>
        public static ItemSet FamilyItems(RunContent content) => ItemSet.FirstOf(content.Weapons.Length, content.Charms.Length);

        /// <summary>The cheapest thing still to be had. False when the shelf is bare.</summary>
        public bool TryFindNext(RunContent content, out ShelfItem next)
        {
            next = Shelf(content).Where(item => !Has(item)).OrderBy(item => item.Price).FirstOrDefault();
            return next.Key != null;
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
            SavedRun.TryWrite(FilePath, stream.ToArray());
        }
    }
}
