using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>Puts a run away and takes it out again.</summary>
    public sealed partial class Run
    {
        // Raise this whenever the order or meaning of anything below changes.
        private const int SaveVersion = 4;

        /// <summary>
        /// Everything needed to carry on. Things in mid-air, such as thrown carrots, are left out: they are
        /// gone within a second anyway.
        /// </summary>
        public byte[] Save()
        {
            using var stream = new MemoryStream(16 * 1024);
            using var to = new BinaryWriter(stream);
            to.Write(SaveVersion);
            to.Write(_seed);
            to.Write(Length);
            to.Write(Map.Fingerprint);

            WriteOpen(to, ItemKind.Weapon, _content.Weapons);
            WriteOpen(to, ItemKind.Charm, _content.Charms);
            WriteItems(to, Loadout.Weapons, _content.Weapons);
            WriteItems(to, Loadout.Charms, _content.Charms);
            for (int slot = 0; slot < Loadout.SlotsPerKind; slot++) to.Write(DamageBy(slot));
            to.Write(DroppingDamage);

            to.Write(Clock);
            to.Write((byte)Phase);
            to.Write(Hearts);
            to.Write(Defeats);
            to.Write(_thumpCharge);
            to.Write(_snoozed);
            to.Write(_experience.Level);
            to.Write(_experience.Crumbs);
            Write(to, _radish.Position.xz);

            to.Write(_cardsToOpen.Count);
            foreach (int cards in _cardsToOpen) to.Write(cards);
            foreach (bool open in _chestsOpened) to.Write(open);
            foreach (float charge in _shrineCharge) to.Write(charge);

            to.Write(GateOpen);
            if (GateOpen)
            {
                to.Write(Boss.MaxHealth);
                to.Write(Boss.Health);
                Write(to, Boss.Position);
            }

            to.Write(_crumbs.Crumbs.Count);
            foreach (Crumb crumb in _crumbs.Crumbs)
            {
                Write(to, crumb.Position);
                to.Write(crumb.Worth);
            }

            to.Write(DroppingsMade);
            to.Write(_droppings.Count);
            foreach (float2 dropping in _droppings) Write(to, dropping);

            to.Write(_content.Enemies.Length);
            foreach (EnemyData enemy in _content.Enemies) to.Write(enemy.name);
            to.Write(_swarm.Count);
            for (int i = 0; i < _swarm.Count; i++)
            {
                to.Write(_swarm.Kinds[i]);
                Write(to, _swarm.Positions[i]);
                to.Write(_swarm.Health[i]);
            }
            to.Write(TunnelsDug);
            to.Write(BossKind.name);
            to.Write(Open.FullGame);
            return stream.ToArray();
        }

        /// <summary>
        /// Returns null for a run this version of the game cannot carry on, because the save is of another
        /// kind, the garden has been redrawn, or something Radish was carrying is gone.
        /// </summary>
        public static Run Load(RunContent content, byte[] data)
        {
            using var from = new BinaryReader(new MemoryStream(data));
            if (from.ReadInt32() != SaveVersion) return null;

            ulong seed = from.ReadUInt64();
            float length = from.ReadSingle();
            // The garden itself says which map it is, because no two maps lay a seed out alike.
            ulong garden = from.ReadUInt64();
            MapData map = content.Maps.FirstOrDefault(kind => kind.Lay(seed).Fingerprint() == garden);
            if (map == null) return null;

            var run = new Run(content, seed, length, map: map);
            if (run.TryRestore(from)) return run;
            run.Dispose();
            return null;
        }

        private bool TryRestore(BinaryReader from)
        {
            Open = ReadOpen(from, ReadOpen(from, new ItemSet(), ItemKind.Weapon, _content.Weapons), ItemKind.Charm, _content.Charms);
            var loadout = new Loadout();
            if (!TryReadItems(from, loadout, ItemKind.Weapon, _content.Weapons) || !TryReadItems(from, loadout, ItemKind.Charm, _content.Charms)) return false;
            Loadout = loadout;
            NativeArray<float> damage = _swarm.DamageBySource;
            for (int slot = 0; slot < Loadout.SlotsPerKind; slot++) damage[slot] = from.ReadSingle();
            damage[DroppingSource] = from.ReadSingle();

            Clock = from.ReadSingle();
            Phase = (RunPhase)from.ReadByte();
            Hearts = from.ReadInt32();
            Defeats = from.ReadInt32();
            _thumpCharge = from.ReadSingle();
            _snoozed = from.ReadBoolean();
            _experience = new Experience(from.ReadInt32(), from.ReadInt32());
            _radish = RabbitMotor.Spawn(_ground, ReadFloat2(from));
            // A moment to find her feet.
            _safe = _content.Tuning.SafeSeconds;

            for (int count = from.ReadInt32(); count > 0; count--) _cardsToOpen.Enqueue(from.ReadInt32());
            for (int i = 0; i < _chestsOpened.Length; i++) _chestsOpened[i] = from.ReadBoolean();
            for (int i = 0; i < _shrineCharge.Length; i++) _shrineCharge[i] = from.ReadSingle();

            bool gateOpen = from.ReadBoolean();
            float mostHealth = 0f, health = 0f;
            float2 bossPlace = default;
            if (gateOpen)
            {
                mostHealth = from.ReadSingle();
                health = from.ReadSingle();
                bossPlace = ReadFloat2(from);
            }

            for (int count = from.ReadInt32(); count > 0; count--) _crumbs.Drop(_ground, ReadFloat2(from), from.ReadInt32());

            DroppingsMade = from.ReadInt32();
            for (int count = from.ReadInt32(); count > 0; count--) _droppings.Add(ReadFloat2(from));

            var kinds = new byte[from.ReadInt32()];
            for (int i = 0; i < kinds.Length; i++)
            {
                int kind = IndexOf(_content.Enemies, from.ReadString());
                if (kind < 0) return false;
                kinds[i] = (byte)kind;
            }
            _swarm.Aim(Map.NearestReachable(_radish.Position.xz));
            for (int count = from.ReadInt32(); count > 0; count--)
            {
                int kind = kinds[from.ReadByte()];
                _swarm.Add(kind, ReadFloat2(from), from.ReadSingle() / _content.Enemies[kind].Stats.Health);
            }

            // Runs put away before tunnels were counted stop here.
            if (from.BaseStream.Position < from.BaseStream.Length) TunnelsDug = from.ReadInt32();
            // And runs from when there was only one boss stop here.
            BossKind = MapKind.Bosses[0];
            if (from.BaseStream.Position < from.BaseStream.Length)
            {
                int kind = IndexOf(MapKind.Bosses, from.ReadString());
                if (kind < 0) return false;
                BossKind = MapKind.Bosses[kind];
                if (from.ReadBoolean()) Open = Open.WithFullGame();
            }
            if (gateOpen)
            {
                Boss = new Boss(BossKind.Stats, bossPlace, mostHealth, health);
                BossBeaten = Boss.Mood == BossMood.Defeated;
            }

            if (Phase == RunPhase.Choosing) OpenCards();
            return true;
        }

        private void WriteOpen(BinaryWriter to, ItemKind kind, UnityEngine.Object[] items)
        {
            var names = new List<string>();
            for (int id = 0; id < items.Length; id++)
                if (Open.Has(kind, id)) names.Add(items[id].name);
            to.Write(names.Count);
            foreach (string name in names) to.Write(name);
        }

        private static ItemSet ReadOpen(BinaryReader from, ItemSet open, ItemKind kind, UnityEngine.Object[] items)
        {
            for (int count = from.ReadInt32(); count > 0; count--)
            {
                int id = IndexOf(items, from.ReadString());
                if (id >= 0) open = open.With(kind, id);
            }
            return open;
        }

        private static void WriteItems(BinaryWriter to, IReadOnlyList<HeldItem> held, UnityEngine.Object[] items)
        {
            // By name, because an update may add items and change the order.
            to.Write(held.Count);
            foreach (HeldItem item in held)
            {
                to.Write(items[item.Id].name);
                to.Write(item.Level);
            }
        }

        private static bool TryReadItems(BinaryReader from, Loadout loadout, ItemKind kind, UnityEngine.Object[] items)
        {
            for (int count = from.ReadInt32(); count > 0; count--)
            {
                int id = IndexOf(items, from.ReadString());
                if (id < 0) return false;
                for (int level = from.ReadInt32(); level > 0; level--) loadout.Take(kind, id);
            }
            return true;
        }

        private static int IndexOf(UnityEngine.Object[] items, string name) => System.Array.FindIndex(items, item => item.name == name);

        private static void Write(BinaryWriter to, float2 value)
        {
            to.Write(value.x);
            to.Write(value.y);
        }

        private static float2 ReadFloat2(BinaryReader from) => new float2(from.ReadSingle(), from.ReadSingle());
    }
}
