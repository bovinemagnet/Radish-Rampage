using System;
using System.Collections.Generic;
using System.IO;
using RadishRampage.Rules;

namespace RadishRampage
{
    /// <summary>All that one player's phone tells the others about them. There is no name, on purpose.</summary>
    public struct Friend
    {
        public const int NoHat = -1;

        /// <summary>Which of the content's bunnies.</summary>
        public int Bunny;
        /// <summary>Which of the content's hats, or <see cref="NoHat"/>.</summary>
        public int Hat;
        public Assists Assists;
    }

    /// <summary>Why a party is over for this phone.</summary>
    public enum PartyEnd : byte
    {
        None,
        /// <summary>The link broke, or nothing has been heard for a very long time.</summary>
        LostTouch,
        HostLeft,
        /// <summary>The others stopped waiting.</summary>
        LeftBehind,
        Full,
        AlreadyPlaying,
        /// <summary>The two phones have different versions of the game.</summary>
        OtherVersion,
        /// <summary>The words are not the ones on the host's screen.</summary>
        WrongWords,
        /// <summary>Too many wrong words have been tried.</summary>
        Locked
    }

    /// <summary>
    /// Some phones that play together: first in the lobby, then in a run, and then in the lobby again. One of them is
    /// the host, whose run is the real one. See docs/design/playing-together.md.
    /// </summary>
    public abstract class Party : IDisposable
    {
        /// <summary>The longest step that anybody's phone may take.</summary>
        public const float LongestStep = 0.05f;

        // After this long without a word, everybody waits.
        private protected const float Quiet = 2f;
        /// <summary>After this long, nobody waits any more.</summary>
        public const float Lost = 60f;
        private protected const float HereEvery = 0.5f;

        private protected readonly List<Friend> Everybody = new List<Friend>();

        // Used again for every message, because a host sends 60 long ones a second.
        private readonly MemoryStream _message = new MemoryStream();
        private readonly BinaryWriter _to;

        private protected enum Say : byte
        {
            // From a friend to the host.
            Hello,
            AboutMe,
            Here,
            Wants,
            Card,
            // From the host to a friend.
            Sorry,
            Lobby,
            Start,
            Garden,
            // From either of them.
            GoodBye,
            /// <summary>From a friend, for every <see cref="Garden"/>.</summary>
            Heard
        }

        private protected Party(RunContent content, string version)
        {
            Content = content;
            Version = version;
            Map = content.Map;
            _to = new BinaryWriter(_message);
        }

        private protected RunContent Content { get; }
        private protected string Version { get; }
        private protected bool IsPaused { get; private set; }

        /// <summary>Everybody, the host first. In a run they are in the same order as its players.</summary>
        public IReadOnlyList<Friend> Friends => Everybody;

        /// <summary>Which of them is on this phone.</summary>
        public int Me { get; private protected set; }

        /// <summary>Where they are going to play.</summary>
        public MapData Map { get; private protected set; }

        /// <summary>The run they are in, or null in the lobby. Whoever hears of it in <see cref="Started"/> has to dispose of it.</summary>
        public Run Run { get; private protected set; }

        public event Action<Run> Started;

        public PartyEnd End { get; private protected set; }

        /// <summary>One bit for each player that everybody is waiting for.</summary>
        private protected int Held { get; set; }

        /// <summary>Whether the run stands still because of this player, who has paused or has not been heard for a while.</summary>
        public bool IsHeldBy(int player) => (Held >> player & 1) != 0;

        public bool IsHeld => Held != 0;

        /// <summary>True while the run is moving.</summary>
        public bool IsMoving => Run != null && End == PartyEnd.None && Held == 0 && !IsPaused && Run.Phase == RunPhase.Playing;

        /// <summary>Listens and talks. Call it all the time, but never half way through a step.</summary>
        /// <param name="seconds">Since the last time, by the clock on the wall.</param>
        public abstract void Update(float seconds);

        /// <summary>Starts a step, with what the player of this phone wants.</summary>
        public abstract void Begin(in RunInput input, float dt);

        public abstract void Finish();

        /// <summary>Takes a level-up card for the player of this phone.</summary>
        public abstract void Choose(int card);

        /// <summary>Changes bunny, hat or help. In a run only the help changes.</summary>
        public abstract void Introduce(Friend me);

        public virtual void Pause(bool paused) => IsPaused = paused;

        /// <summary>Says goodbye.</summary>
        public abstract void Dispose();

        private protected void Begun(Run run)
        {
            Run = run;
            for (int i = 0; i < Everybody.Count; i++) run.Players[i].Ability = Content.Bunnies[Everybody[i].Bunny].Ability;
            Started?.Invoke(run);
        }

        private protected byte[] Message(Say what, Action<BinaryWriter> more = null)
        {
            _message.SetLength(0);
            _to.Write((byte)what);
            more?.Invoke(_to);
            _to.Flush();
            return _message.ToArray();
        }

        /// <summary>False if it makes no sense.</summary>
        private protected bool TryRead(byte[] message, Action<Say, BinaryReader> read)
        {
            try
            {
                using var from = new BinaryReader(new MemoryStream(message));
                read((Say)from.ReadByte(), from);
                return true;
            }
            catch (Exception nonsense) when (Wire.IsNonsense(nonsense))
            {
                return false;
            }
        }

        private protected static void Write(BinaryWriter to, Friend friend)
        {
            to.Write((byte)friend.Bunny);
            to.Write((sbyte)friend.Hat);
            to.Write((byte)friend.Assists);
        }

        private protected Friend ReadFriend(BinaryReader from)
        {
            var friend = new Friend { Bunny = from.ReadByte(), Hat = from.ReadSByte(), Assists = (Assists)from.ReadByte() };
            if (friend.Bunny >= Content.Bunnies.Length || friend.Hat < Friend.NoHat || friend.Hat >= Content.Hats.Length) throw new InvalidDataException();
            return friend;
        }
    }
}
