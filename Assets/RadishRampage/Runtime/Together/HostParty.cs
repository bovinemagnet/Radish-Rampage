using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadishRampage.Rules;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>The party of the phone that plays the real run, and tells everybody else what happens in it.</summary>
    public sealed class HostParty : Party
    {
        private const float TellEvery = 0.05f;
        // A full garden is 9 KB, and over the internet somebody may pay for it, or have a thin line.
        private const float TellFarEvery = 0.1f;
        private const float TellEveryAtRest = 0.2f;
        // More than this on the way means that the other phone cannot keep up, and more would only make it later.
        private const int MostWaiting = 2;
        // Words also pile up further on, where this phone cannot see them. So this many seconds of them may be on the way,
        // which is longer than they take to the other side of the world and back.
        private const float MostUnheard = 0.4f;
        private const int MostStrangers = 8;
        // Every knock costs this phone a sum, and strangers may keep knocking.
        private const float KnocksInASecond = 2f;
        // Plenty for the few words that it takes to come in.
        private const float Patience = 10f;
        // What a step counts for at least, or a phone could ask for any number that take no time at all.
        private const float ShortestStep = 0.001f;
        // Two phones never stop and start at quite the same moment. Without a little to spare, that would add up.
        private const float Spare = 1.1f;

        private sealed class Guest
        {
            public SealedLink Link;
            /// <summary>What only her phone knows. With it she gets her place again when her link has broken.</summary>
            public ulong Ticket;
            /// <summary>Her place among the friends, or 0 for somebody who has not said hello yet.</summary>
            public int Player;
            public RunNews News;
            public float Silence;
            public float SinceTold;
            /// <summary>How many words about the garden she has not said yet that she has heard.</summary>
            public int Unheard;
            /// <summary>How many seconds of steps she may still ask for. It fills up while the run moves, so nobody lives faster than the clock.</summary>
            public float Time;
            public bool IsPaused;
        }

        private readonly List<Guest> _guests = new List<Guest>();
        private readonly IDoor _door;
        private readonly ulong _key;
        private readonly float _tellEvery;
        private Action<BinaryWriter> _start;
        private int _wrong;
        private float _knocks = MostStrangers;
        private bool _changed;
        private bool _stepping;

        /// <param name="door">It belongs to the party from now on.</param>
        /// <param name="key">What a friend must know to come in. See <see cref="GameKey"/>.</param>
        public HostParty(RunContent content, string version, Friend me, IDoor door, ulong key) : base(content, version)
        {
            _door = door;
            _key = key;
            _tellEvery = GameKey.IsFar(key) ? TellFarEvery : TellEvery;
            Everybody.Add(me);
        }

        /// <summary>True once so many wrong words have been tried that nobody else is let in.</summary>
        public bool IsLocked => _wrong >= GameKey.Tries(_key);

        /// <summary>Changes where they are going to play.</summary>
        public void GoTo(MapData map)
        {
            Map = map;
            _changed = true;
        }

        /// <summary>Starts a run with everybody who is there.</summary>
        public void Start(ulong seed, float length, MapData map, ItemSet open)
        {
            BackToLobby();
            Map = map;
            var run = new Run(Content, seed, length, Everybody[0].Assists, open, map, Everybody.Count);
            _start = to =>
            {
                to.Write(seed);
                to.Write(length);
                (ulong weapons, ulong charms, bool fullGame) = open.Told;
                to.Write(weapons);
                to.Write(charms);
                to.Write(fullGame);
                to.Write(run.Map.Fingerprint);
            };
            foreach (Guest guest in _guests)
            {
                if (guest.Player == 0) continue;
                run.Players[guest.Player].Assists = Everybody[guest.Player].Assists;
                guest.News = new RunNews(Everybody.Count);
                guest.Time = Quiet;
                TellStart(guest);
            }
            Begun(run);
        }

        private void TellStart(Guest guest)
        {
            // It takes the other phone a while to lay out the garden, so everybody waits until it is heard again.
            guest.Silence = Quiet;
            guest.Link.Send(Message(Say.Start, to =>
            {
                WriteLobby(to, guest);
                _start(to);
            }));
        }

        /// <summary>Leaves the run behind, so that others can come in. Whoever left during the run is forgotten.</summary>
        public void BackToLobby()
        {
            if (Run == null) return;
            // How it ended decides what everybody is paid.
            _changed = true;
            foreach (Guest guest in _guests)
                if (guest.Player > 0) TellGarden(guest, true);
            for (int player = Everybody.Count - 1; player > 0; player--)
                if (Run.Players[player].HasLeft) Forget(player);
            Run = null;
        }

        /// <summary>Stops waiting for somebody.</summary>
        public void GoOnWithout(int player)
        {
            Guest guest = _guests.Find(someone => someone.Player == player);
            if (guest == null) return;
            guest.Link.Send(Message(Say.Sorry, to => to.Write((byte)PartyEnd.LeftBehind)));
            Remove(guest);
        }

        public override void Update(float seconds)
        {
            _knocks = math.min(_knocks + seconds * KnocksInASecond, MostStrangers);
            while (_knocks >= 1f && _guests.Count(guest => guest.Player == 0) < MostStrangers && _door.Open() is ILink link)
            {
                _knocks--;
                _guests.Add(new Guest { Link = SealedLink.AsHost(link, _key, Version) });
            }
            foreach (Guest guest in _guests.ToArray()) Listen(guest, seconds);

            int held = Held;
            Held = IsPaused ? 1 : 0;
            foreach (Guest guest in _guests)
                if (guest.Player > 0 && Run != null && (guest.IsPaused || guest.Silence >= Quiet || !guest.Link.IsOpen)) Held |= 1 << guest.Player;
            // Nobody may walk on for longer than they have to when somebody pauses.
            _changed |= Held != held;

            foreach (Guest guest in _guests)
            {
                if (guest.Player == 0) continue;
                guest.SinceTold += seconds;
                if (Run == null) TellLobby(guest);
                else TellGarden(guest);
            }
            _changed = false;
        }

        private void Listen(Guest guest, float seconds)
        {
            guest.Silence += seconds;
            if (IsMoving) guest.Time = math.min(guest.Time + seconds * Spare, Quiet);
            while (guest.Link.TryReceive(out byte[] message))
            {
                guest.Silence = 0f;
                if (guest.Player == 0)
                {
                    Welcome(guest, message);
                    if (guest.Player == 0) return;
                    continue;
                }
                if (!TryRead(message, (what, from) => Hear(guest, what, from)))
                {
                    Remove(guest);
                    return;
                }
                // She may have been shown out for what she said.
                if (!_guests.Contains(guest)) return;
            }
            if (guest.Link.IsWrong)
            {
                Welcome(guest, null);
                return;
            }
            // Phones close every link of a game that has been put away for a few seconds. In a run her place is kept, because
            // nobody can come in later. In the lobby she comes in again like anybody else.
            bool isKept = guest.Player > 0 && Run != null;
            if (guest.Silence >= (guest.Player > 0 ? Lost : Patience) || !guest.Link.IsOpen && !isKept) Remove(guest);
        }

        private void Hear(Guest guest, Say what, BinaryReader from)
        {
            RunPlayer player = Run?.Players[guest.Player];
            switch (what)
            {
                case Say.AboutMe:
                    Friend friend = ReadFriend(from);
                    if (player != null)
                    {
                        player.Assists = friend.Assists;
                        friend.Bunny = Everybody[guest.Player].Bunny;
                    }
                    Everybody[guest.Player] = friend;
                    _changed = true;
                    break;
                case Say.Here:
                    guest.IsPaused = from.ReadBoolean();
                    break;
                case Say.Heard:
                    guest.Unheard = math.max(guest.Unheard - 1, 0);
                    break;
                case Say.GoodBye:
                    Remove(guest);
                    break;
                case Say.Wants:
                    for (int count = from.ReadByte(); count > 0; count--)
                    {
                        (RunInput input, float dt) = ReadWish(from);
                        // The last few of a run that is over may still come in.
                        if (player == null) continue;
                        float cost = math.max(dt, ShortestStep);
                        if (cost > guest.Time)
                        {
                            player.Ignore();
                            continue;
                        }
                        guest.Time -= cost;
                        player.Ask(input, dt);
                    }
                    break;
                case Say.Card:
                    int card = from.ReadByte();
                    if (player != null && player.IsChoosing && card < player.Offers.Length) Run.Choose(player, card);
                    break;
                default:
                    throw new InvalidDataException();
            }
        }

        /// <param name="hello">The first that she has said, or null when she does not know the words.</param>
        private void Welcome(Guest guest, byte[] hello)
        {
            ulong seed = 0;
            Friend friend = default;
            bool isRight = hello != null && TryRead(hello, (what, from) =>
            {
                if (what != Say.Hello) throw new InvalidDataException();
                guest.Ticket = from.ReadUInt64();
                seed = from.ReadUInt64();
                friend = ReadFriend(from);
            });
            Guest known = isRight ? _guests.Find(someone => someone.Player > 0 && someone.Ticket == guest.Ticket) : null;
            if (known != null) TakeBack(known, guest, seed);
            // Whoever could not come in anyway hears the same for right words, wrong ones and rubbish, and uses up no tries.
            // Otherwise a stranger could guess during a run for as long as she liked.
            else if (Run != null) TurnAway(guest, PartyEnd.AlreadyPlaying);
            else if (Everybody.Count == Run.MostPlayers) TurnAway(guest, PartyEnd.Full);
            else if (IsLocked) TurnAway(guest, PartyEnd.Locked);
            else if (!isRight)
            {
                _wrong++;
                TurnAway(guest, PartyEnd.WrongWords);
            }
            else
            {
                Everybody.Add(friend);
                guest.Player = Everybody.Count - 1;
                _changed = true;
            }
        }

        /// <summary>Gives somebody whose link broke her place again, on the new one.</summary>
        /// <param name="seed">Of the run that she is in, or 0.</param>
        private void TakeBack(Guest guest, Guest caller, ulong seed)
        {
            guest.Link.Dispose();
            guest.Link = caller.Link;
            guest.Silence = 0f;
            guest.Unheard = 0;
            _guests.Remove(caller);
            _changed = true;
            if (Run == null) return;
            Run.Players[guest.Player].ComeBack();
            if (seed != Run.Seed) TellStart(guest);
        }

        internal static (RunInput input, float dt) ReadWish(BinaryReader from)
        {
            float2 move = from.ReadPair();
            float dt = from.ReadNumber();
            int buttons = from.ReadByte();
            return (new RunInput
            {
                Move = math.lengthsq(move) > 1f ? math.normalize(move) : move,
                ButtonHeld = (buttons & 1) != 0,
                Thump = (buttons & 2) != 0,
                Dig = (buttons & 4) != 0
            }, math.clamp(dt, 0f, LongestStep));
        }

        private void TurnAway(Guest guest, PartyEnd why)
        {
            guest.Link.Refuse(why);
            Remove(guest);
        }

        private void Remove(Guest guest)
        {
            guest.Link.Dispose();
            _guests.Remove(guest);
            if (guest.Player == 0) return;
            if (Run != null) Run.Leave(Run.Players[guest.Player]);
            else Forget(guest.Player);
        }

        private void Forget(int player)
        {
            Everybody.RemoveAt(player);
            foreach (Guest other in _guests)
                if (other.Player > player) other.Player--;
            _changed = true;
        }

        private void TellLobby(Guest guest)
        {
            if (!_changed && guest.SinceTold < HereEvery) return;
            guest.SinceTold = 0f;
            guest.Link.Send(Message(Say.Lobby, to => WriteLobby(to, guest)));
        }

        private void WriteLobby(BinaryWriter to, Guest guest)
        {
            to.Write((byte)guest.Player);
            to.Write((byte)Content.Maps.ToList().IndexOf(Map));
            to.Write((byte)Everybody.Count);
            foreach (Friend friend in Everybody) Write(to, friend);
        }

        private void TellGarden(Guest guest, bool cannotWait = false)
        {
            if (!cannotWait && (!_changed && guest.SinceTold < (IsMoving ? _tellEvery : TellEveryAtRest) || guest.Link.Waiting > MostWaiting || guest.Unheard * _tellEvery >= MostUnheard)) return;
            guest.SinceTold = 0f;
            guest.Unheard++;
            guest.Link.Send(Message(Say.Garden, to =>
            {
                to.Write((byte)Held);
                Run.Tell(to, guest.News);
            }));
            guest.News.Clear();
        }

        public override void Begin(in RunInput input, float dt)
        {
            Run.Begin(input, dt);
            _stepping = true;
        }

        public override void Finish()
        {
            if (!_stepping) return;
            _stepping = false;
            Run.Finish();
            foreach (Guest guest in _guests)
                if (guest.Player > 0) guest.News.Gather(Run);
        }

        public override void Choose(int card) => Run.Choose(card);

        public override void Introduce(Friend me)
        {
            if (Run != null)
            {
                Run.Assists = me.Assists;
                me.Bunny = Everybody[0].Bunny;
            }
            Everybody[0] = me;
            _changed = true;
        }

        public override void Pause(bool paused)
        {
            bool isNew = paused && !IsPaused;
            base.Pause(paused);
            if (!isNew || Run == null) return;
            // When this phone is put away there is no next Update to say it in, and the others would play on without the host.
            // It may also happen half way through a step.
            Finish();
            Held |= 1;
            foreach (Guest guest in _guests)
                if (guest.Player > 0) TellGarden(guest, true);
        }

        public override void Dispose()
        {
            foreach (Guest guest in _guests)
            {
                guest.Link.Send(Message(Say.GoodBye));
                guest.Link.Dispose();
            }
            _guests.Clear();
            _door.Dispose();
        }
    }
}
