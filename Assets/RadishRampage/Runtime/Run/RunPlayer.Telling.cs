using System;
using System.Collections.Generic;
using System.IO;
using RadishRampage.Rules;
using Unity.Mathematics;

namespace RadishRampage
{
    // Her part in what one phone tells another: see Run.Telling.
    public sealed partial class RunPlayer
    {
        // What a copy shows as soon as the button is pressed. The host's word on these would be a second time.
        private const RunEvents SeenAlready = RunEvents.Thump | RunEvents.Twist | RunEvents.Binky | RunEvents.Dug | RunEvents.PoppedUp | RunEvents.CavedIn;
        private const float FriendGravity = 26f;

        [Flags]
        private enum Is : byte
        {
            Down = 1,
            Gone = 2,
            Under = 4,
            Falling = 8,
            DugAlready = 16,
            Snoozed = 32,
            Moving = 64
        }

        private const float Furthest = 1000f;

        // Only on a copy: what was asked for that the host had not heard yet when it last told how she is.
        private readonly Queue<(RunInput input, float dt)> _untold = new Queue<(RunInput, float)>();
        private RabbitEvents _moves;
        private int _picked;
        private bool _isBack;

        /// <summary>How many times her player has asked for something that has been done.</summary>
        internal int LastAsked { get; private set; }

        /// <summary>
        /// The link between her phone and the host broke, and there is a new one. Whatever was on its way is lost, so both
        /// sides forget about it, and the next word from the host counts for everything.
        /// </summary>
        internal void ComeBack()
        {
            _asked.Clear();
            _untold.Clear();
            _isBack = true;
        }

        internal void GatherInto(RunNews.OfOne news)
        {
            news.Events |= Events;
            news.Moves |= _moves;
            news.Fired |= _rack.Fired;
            news.Pops.AddRange(Pops);
            news.Bursts.AddRange(_bursts);
        }

        internal void Tell(BinaryWriter to, RunNews.OfOne news, float halfSize)
        {
            to.Write((uint)news.Events);
            to.Write((byte)news.Moves);
            to.Write((byte)news.Fired);
            to.WritePlaces(news.Pops, halfSize);
            to.WritePlaces(news.Bursts, halfSize);

            to.Write((byte)((IsDown ? Is.Down : 0) | (HasLeft ? Is.Gone : 0) | (IsUnder ? Is.Under : 0) | (_thumpFalling ? Is.Falling : 0)
                            | (_dugAlready ? Is.DugAlready : 0) | (_snoozed ? Is.Snoozed : 0) | (_wantsToMove ? Is.Moving : 0)));
            to.Write(LastAsked);
            to.WriteExact(_radish);
            to.WriteExact(_facing);
            to.Write(_thumpCharge);
            to.Write(_digging);
            to.Write(_caveInLeft);
            to.Write(_slowed);
            to.WriteHalf(_safe);
            to.WriteHalf(_stillFor);
            to.WriteHalf(_inOneSpot);
            to.WriteShare(_helped, 1f);
            to.WritePlace(Hole, halfSize);
            to.WritePlaces(_tunnel, halfSize);
            to.Write((ushort)TunnelsDug);
            to.Write(DroppingsMade);
            to.WritePlaces(_droppings, halfSize);
            to.Write(Defeats);
            to.Write((byte)LastFind.Kind);
            Write(to, LastFind.Offer);
            to.Write((sbyte)Array.IndexOf(_content.Recipes, LastRecipe));

            to.Write(_picked);
            to.Write((byte)_assists);
            to.Write((byte)Hearts);
            Write(to, Loadout.Weapons);
            Write(to, Loadout.Charms);
            to.Write((byte)_cardsToOpen.Count);
            foreach (int cards in _cardsToOpen) to.Write((ushort)cards);
            _rack.Tell(to, halfSize);
        }

        internal void Hear(BinaryReader from, RunNews.OfOne news, float halfSize)
        {
            bool mine = this == _run.Me;
            var events = (RunEvents)from.ReadUInt32();
            var moves = (RabbitEvents)from.ReadByte();
            news.Events |= mine ? events & ~SeenAlready : events;
            if (!mine) news.Moves |= moves;
            news.Fired |= from.ReadByte();
            from.ReadPlaces(news.Pops, halfSize);
            from.ReadPlaces(news.Bursts, halfSize);

            var state = (Is)from.ReadByte();
            IsDown = (state & Is.Down) != 0;
            HasLeft = (state & Is.Gone) != 0;
            IsUnder = (state & Is.Under) != 0;
            _thumpFalling = (state & Is.Falling) != 0;
            _dugAlready = (state & Is.DugAlready) != 0;
            _snoozed = (state & Is.Snoozed) != 0;
            _wantsToMove = (state & Is.Moving) != 0;

            int done = from.ReadInt32();
            if (mine && _isBack)
            {
                LastAsked = done;
                _picked = 0;
            }
            // The host has done these, so they are in what it says now.
            if (mine)
                for (int i = LastAsked - done; _untold.Count > math.max(0, i);) _untold.Dequeue();
            else LastAsked = done;

            RabbitEvents toShow = _radish.Events;
            _radish = from.ReadExact<RabbitState>();
            Wire.MustBeIn(_radish.Position.xz, halfSize);
            // Nobody hops higher or runs faster than this, whatever they have found.
            bool sane = math.abs(_radish.Position.y) < Furthest && math.all(math.abs(_radish.Velocity) < Furthest)
                                                            && math.isfinite(_radish.LandingSpeed + _radish.HeldSeconds + _radish.AirSeconds + _radish.EarlyJumpLeft);
            if (!sane) throw new InvalidDataException();
            _radish.Events = toShow;
            _facing = from.ReadPair();
            _thumpCharge = from.ReadNumber();
            _digging = from.ReadNumber();
            _caveInLeft = from.ReadNumber();
            _slowed = math.saturate(from.ReadNumber());
            _safe = from.ReadHalf();
            _stillFor = from.ReadHalf();
            _inOneSpot = from.ReadHalf();
            _helped = from.ReadShare(1f);
            Hole = from.ReadPlace(halfSize);
            _tunnel.Clear();
            from.ReadPlaces(_tunnel, halfSize);
            TunnelsDug = from.ReadUInt16();
            DroppingsMade = from.ReadInt32();
            _droppings.Clear();
            from.ReadPlaces(_droppings, halfSize);
            Defeats = from.ReadInt32();
            LastFind = new Find { Kind = (FindKind)from.ReadByte(), Offer = ReadOffer(from) };
            int recipe = from.ReadSByte();
            LastRecipe = recipe < 0 ? null : _content.Recipes[recipe];

            // Her last pick may still be on its way to the host. Until it gets there, what she sees here is newer.
            int picked = from.ReadInt32();
            bool newer = !mine || picked >= _picked;
            var assists = (Assists)from.ReadByte();
            int hearts = from.ReadByte();
            Loadout loadout = ReadLoadout(from);
            var cards = new int[from.ReadByte()];
            for (int i = 0; i < cards.Length; i++) cards[i] = from.ReadUInt16();
            if (newer)
            {
                _picked = picked;
                _assists = assists;
                Hearts = hearts;
                Loadout = loadout;
                bool more = cards.Length > 0 && (_cardsToOpen.Count == 0 || _isBack);
                _isBack = false;
                _cardsToOpen.Clear();
                foreach (int card in cards) _cardsToOpen.Enqueue(card);
                if (more) OpenCards();
            }
            _rack.Hear(from, this, halfSize);
        }

        /// <summary>Does again whatever the host has not done yet, so her own bunny never waits for the network.</summary>
        internal void CatchUp()
        {
            RabbitEvents toShow = _radish.Events, moves = _moves;
            RunEvents events = Events;
            foreach ((RunInput input, float dt) in _untold) Act(IsUp ? input : default, dt);
            _radish.Events = toShow;
            _moves = moves;
            Events = events;
        }

        /// <summary>The start of a step on a copy, with what the host has told of since the last one.</summary>
        internal void StartStep(RunNews.OfOne news)
        {
            Events = news.Events;
            _news = RunEvents.None;
            _moves = news.Moves;
            _radish.Events |= news.Moves;
            _bursts.Clear();
            _bursts.AddRange(news.Bursts);
            _rack.StartStep(news.Fired, news.Pops);
        }

        /// <summary>Carries on the way things were going, until the host says how they really went.</summary>
        internal void Drift(float dt)
        {
            _safe -= dt;
            if (this != _run.Me)
            {
                _radish.Position.xz += _radish.Velocity.xz * dt;
                float ground = Ground.Height(_radish.Position.xz);
                if (!_radish.Grounded)
                {
                    _radish.Velocity.y -= FriendGravity * dt;
                    _radish.Position.y += _radish.Velocity.y * dt;
                }
                if (_radish.Grounded || _radish.Position.y < ground) _radish.Position.y = ground;
            }
            _rack.Drift(this, dt);
        }

        private static void Write(BinaryWriter to, in Offer offer)
        {
            to.Write((byte)offer.Treat);
            to.Write((byte)offer.Kind);
            to.Write((byte)offer.Id);
            to.Write((byte)offer.NextLevel);
        }

        private static Offer ReadOffer(BinaryReader from) =>
            new Offer { Treat = (Treat)from.ReadByte(), Kind = (ItemKind)from.ReadByte(), Id = from.ReadByte(), NextLevel = from.ReadByte() };

        private static void Write(BinaryWriter to, IReadOnlyList<HeldItem> held)
        {
            to.Write((byte)held.Count);
            foreach (HeldItem item in held)
            {
                to.Write((byte)item.Id);
                to.Write((byte)item.Level);
            }
        }

        /// <summary>The same loadout again when nothing in it has changed.</summary>
        private Loadout ReadLoadout(BinaryReader from)
        {
            var loadout = new Loadout();
            bool same = true;
            foreach (ItemKind kind in new[] { ItemKind.Weapon, ItemKind.Charm })
            {
                int count = from.ReadByte(), most = kind == ItemKind.Weapon ? _content.Weapons.Length : _content.Charms.Length;
                same &= count == (kind == ItemKind.Weapon ? Loadout.Weapons : Loadout.Charms).Count;
                for (int i = 0; i < count; i++)
                {
                    int id = from.ReadByte(), level = from.ReadByte();
                    if (id >= most) throw new InvalidDataException();
                    same &= Loadout.LevelOf(kind, id) == level;
                    while (level-- > 0) loadout.Take(kind, id);
                }
            }
            return same ? Loadout : loadout;
        }
    }
}
