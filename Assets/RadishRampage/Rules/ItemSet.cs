namespace RadishRampage.Rules
{
    /// <summary>Which weapons and charms a run may offer. Two phones match only when they share this as well as the seed.</summary>
    public readonly struct ItemSet
    {
        public const int MostOfAKind = 64;

        private readonly ulong _weapons;
        private readonly ulong _charms;

        private ItemSet(ulong weapons, ulong charms)
        {
            _weapons = weapons;
            _charms = charms;
        }

        /// <summary>The first few of each kind.</summary>
        public static ItemSet FirstOf(int weapons, int charms)
        {
            var set = new ItemSet();
            for (int id = 0; id < weapons; id++) set = set.With(ItemKind.Weapon, id);
            for (int id = 0; id < charms; id++) set = set.With(ItemKind.Charm, id);
            return set;
        }

        public bool Has(ItemKind kind, int id) => ((kind == ItemKind.Weapon ? _weapons : _charms) >> id & 1) != 0;

        public ItemSet With(ItemKind kind, int id) =>
            kind == ItemKind.Weapon ? new ItemSet(_weapons | 1UL << id, _charms) : new ItemSet(_weapons, _charms | 1UL << id);
    }
}
