using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using RadishRampage.Rules;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>The party of a phone that has joined another one. Its run is a copy, which the host keeps right.</summary>
    public sealed class GuestParty : Party
    {
        private const float WantsEvery = 0.03f;
        // How far the run may be ahead of this phone's own clock, which misses a little whenever the game is put away.
        private const float Ahead = 60f;
        // After this long without a word the link may be broken, even if this phone has not noticed.
        private const float Doubt = 5f;
        private const float BetweenCalls = 1f;
        // Whoever answers in the host's place can try one set of words for each proof that she gives. The host itself owes
        // her one only when a link breaks in the instant after it has answered.
        private const int MostOwed = 10;

        private readonly ulong _key;
        private readonly ulong _ticket;
        private readonly Func<ICall> _callAgain;
        private SealedLink _link;
        private ICall _call;
        private readonly List<(RunInput input, float dt)> _wants = new List<(RunInput, float)>();
        private Friend _me;
        private int _owed;
        private float _silence;
        private float _sinceCall = BetweenCalls;
        private float _sinceHere;
        private float _sinceWants;
        private float _sinceStart;

        /// <param name="link">To the host.</param>
        /// <param name="key">What the player was told.</param>
        /// <param name="callAgain">Tries to reach the same host once more, when the link has broken.</param>
        public GuestParty(RunContent content, string version, Friend me, ILink link, ulong key, Func<ICall> callAgain) : base(content, version)
        {
            _me = me;
            _link = SealedLink.AsGuest(link, key, version);
            _key = key;
            _callAgain = callAgain;
            var ticket = new byte[sizeof(ulong)];
            RandomNumberGenerator.Fill(ticket);
            _ticket = BitConverter.ToUInt64(ticket, 0);
            SayHello();
        }

        private void SayHello() => _link.Send(Message(Say.Hello, to =>
        {
            to.Write(_ticket);
            to.Write(Run?.Seed ?? 0UL);
            Write(to, _me);
        }));

        /// <summary>True once the host has let this phone in.</summary>
        public bool IsIn => Everybody.Count > 0;

        public override void Update(float seconds)
        {
            if (End != PartyEnd.None) return;
            _silence += seconds;
            _sinceStart += seconds;
            while (_link.TryReceive(out byte[] message))
            {
                _silence = 0f;
                if (!TryRead(message, Hear)) End = PartyEnd.LostTouch;
                if (End == PartyEnd.None) continue;
                Dispose();
                return;
            }
            if (_link.Refusal != PartyEnd.None || _silence >= Lost || !_link.IsOpen && !IsIn)
            {
                End = _link.Refusal != PartyEnd.None ? _link.Refusal : PartyEnd.LostTouch;
                Dispose();
                return;
            }
            KeepInTouch(seconds);
            if (Run != null && (_silence >= Quiet || !_link.IsOpen)) Held |= 1;

            _sinceHere += seconds;
            if (_sinceHere >= HereEvery) SayHere();
            _sinceWants += seconds;
            if (_sinceWants >= WantsEvery) SendWants();
        }

        /// <summary>
        /// Calls the host again when the link has broken. Phones close every link of a game that has been put away for a
        /// few seconds, on either side.
        /// </summary>
        private void KeepInTouch(float seconds)
        {
            _sinceCall += seconds;
            if (_link.IsOpen && _silence < Doubt)
            {
                HangUp();
                return;
            }
            if (_call == null)
            {
                if (_sinceCall < (_link.IsOpen ? Doubt : BetweenCalls)) return;
                _call = _callAgain();
            }
            if (!_call.TryTake(out ILink link)) return;
            HangUp();
            _link.Dispose();
            if (_link.IsOwedProof && ++_owed >= MostOwed)
            {
                link.Dispose();
                End = PartyEnd.LostTouch;
                return;
            }
            _link = SealedLink.AsGuest(link, _key, Version);
            _sinceCall = 0f;
            _wants.Clear();
            Run?.Me.ComeBack();
            SayHello();
            SayHere();
        }

        private void HangUp()
        {
            _call?.Dispose();
            _call = null;
        }

        private void Hear(Say what, BinaryReader from)
        {
            switch (what)
            {
                case Say.Sorry:
                    End = (PartyEnd)from.ReadByte();
                    break;
                case Say.GoodBye:
                    End = PartyEnd.HostLeft;
                    break;
                case Say.Lobby:
                    ReadLobby(from);
                    Run = null;
                    Held = 0;
                    break;
                case Say.Start:
                    ReadLobby(from);
                    Start(from);
                    break;
                case Say.Garden:
                    Held = from.ReadByte();
                    if (Run == null || !Run.Hear(from, _sinceStart + Ahead)) throw new InvalidDataException();
                    _link.Send(Message(Say.Heard));
                    break;
                default:
                    throw new InvalidDataException();
            }
        }

        private void ReadLobby(BinaryReader from)
        {
            int me = from.ReadByte();
            Map = Content.Maps.ElementAt(from.ReadByte());
            int count = from.ReadByte();
            if (count > Run.MostPlayers || me == 0 || me >= count) throw new InvalidDataException();
            Everybody.Clear();
            for (int i = 0; i < count; i++) Everybody.Add(ReadFriend(from));
            Me = me;
        }

        private void Start(BinaryReader from)
        {
            ulong seed = from.ReadUInt64();
            float length = from.ReadSingle();
            if (length != Run.FullLength && length != Run.QuickHopLength) throw new InvalidDataException();
            ItemSet open = ItemSet.Hear(from.ReadUInt64(), from.ReadUInt64(), from.ReadBoolean());
            ulong fingerprint = from.ReadUInt64();
            var run = new Run(Content, seed, length, _me.Assists, open, Map, Everybody.Count, Me);
            if (run.Map.Fingerprint != fingerprint)
            {
                run.Dispose();
                End = PartyEnd.OtherVersion;
                return;
            }
            run.FollowHost();
            _wants.Clear();
            _sinceStart = 0f;
            // The host is still laying out its own garden. Its first word about it says who is ready.
            Held = 1;
            Begun(run);
        }

        public override void Begin(in RunInput input, float dt)
        {
            Run.Begin(input, dt);
            // Showing the last news of a run that stands still is not a step that the host has to know about.
            if (Run.Phase == RunPhase.Playing) _wants.Add((input, dt));
        }

        public override void Finish() => Run?.Finish();

        private void SendWants()
        {
            _sinceWants = 0f;
            if (_wants.Count == 0) return;
            for (int first = 0; first < _wants.Count; first += byte.MaxValue)
            {
                int count = math.min(_wants.Count - first, byte.MaxValue);
                _link.Send(Message(Say.Wants, to =>
                {
                    to.Write((byte)count);
                    for (int i = first; i < first + count; i++)
                    {
                        (RunInput input, float dt) = _wants[i];
                        to.WriteExact(input.Move);
                        to.Write(dt);
                        to.Write((byte)((input.ButtonHeld ? 1 : 0) | (input.Thump ? 2 : 0) | (input.Dig ? 4 : 0)));
                    }
                }));
            }
            _wants.Clear();
        }

        public override void Choose(int card)
        {
            Run.Choose(card);
            _link.Send(Message(Say.Card, to => to.Write((byte)card)));
        }

        public override void Introduce(Friend me)
        {
            _me = me;
            if (Run != null) Run.Assists = me.Assists;
            _link.Send(Message(Say.AboutMe, to => Write(to, me)));
        }

        public override void Pause(bool paused)
        {
            base.Pause(paused);
            SayHere();
        }

        private void SayHere()
        {
            _sinceHere = 0f;
            _link.Send(Message(Say.Here, to => to.Write(IsPaused)));
        }

        public override void Dispose()
        {
            HangUp();
            // Or the host would think that the link has broken, and wait.
            _link.Send(Message(Say.GoodBye));
            _link.Dispose();
        }
    }
}
