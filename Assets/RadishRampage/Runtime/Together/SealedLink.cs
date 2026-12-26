using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using RadishRampage.Rules;

namespace RadishRampage
{
    /// <summary>
    /// A link that only opens for somebody who knows the same words, and that nobody in between can read or change. The
    /// friend has to prove first that she knows them. Until then the host tells her nothing but no. See
    /// docs/design/playing-together.md.
    /// </summary>
    public sealed class SealedLink : ILink
    {
        // How the first few messages look. A phone with another number is told so, and hears nothing else.
        private const byte Protocol = 1;

        private enum Kind : byte
        {
            /// <summary>From the friend: the protocol, the version of the game, and her number.</summary>
            Knock = 1,
            /// <summary>From the host: its number.</summary>
            Answer,
            /// <summary>From the host, in the open, with a <see cref="PartyEnd"/>. Every version has to understand it.</summary>
            No,
            Sealed
        }

        private readonly ILink _link;
        private readonly ulong _words;
        private readonly string _version;
        private readonly bool _asHost;
        // What the friend has said before there were any keys.
        private readonly Queue<byte[]> _early = new Queue<byte[]>();
        private WordLock _lock;
        private Seal _going, _coming;
        private bool _hasMet;
        private bool _isWorking;
        // Nothing that comes after a message that did not open is to be believed.
        private bool _isSpoilt;
        private volatile Action _then;

        private SealedLink(ILink link, ulong words, string version, bool asHost) => (_link, _words, _version, _asHost) = (link, words, version, asHost);

        /// <summary>Does the sums, which take a phone longer than a picture may.</summary>
        public static Action<Action> Elsewhere = OnAnotherThread;

        public static void OnAnotherThread(Action work) => ThreadPool.QueueUserWorkItem(_ => work());

        /// <param name="link">It belongs to the new one from now on.</param>
        public static SealedLink AsHost(ILink link, ulong words, string version) => new SealedLink(link, words, version, true);

        /// <param name="link">It belongs to the new one from now on.</param>
        public static SealedLink AsGuest(ILink link, ulong words, string version)
        {
            var guest = new SealedLink(link, words, version, false);
            guest.Work(() => WordLock.WithNewSecret(words), guest.Knock);
            return guest;
        }

        public bool IsOpen => _link.IsOpen;
        public int Waiting => _link.Waiting;

        /// <summary>True once something has come from the other side that only somebody with the same words can send.</summary>
        public bool IsProven { get; private set; }

        /// <summary>On the friend's side: she has proven that she knows the words, and nothing yet proves that the other side does.</summary>
        public bool IsOwedProof => !_asHost && _going != null && !IsProven;

        /// <summary>On the host's side: whoever this is does not know the words.</summary>
        public bool IsWrong { get; private set; }

        /// <summary>On the friend's side: why the host does not let her in.</summary>
        public PartyEnd Refusal { get; private set; }

        /// <summary>Turns away somebody who is not in yet. She hears it whether she knows the words or not.</summary>
        public void Refuse(PartyEnd why)
        {
            _link.Send(new[] { (byte)Kind.No, (byte)why });
            Dispose();
        }

        /// <summary>A host sends nothing to somebody who has not proven herself.</summary>
        public void Send(byte[] message, Func<byte[], byte[]> onTheWay = null)
        {
            if (onTheWay != null) message = onTheWay(message);
            if (_going == null && !_asHost) _early.Enqueue(message);
            else if (!_asHost || IsProven) SendSealed(message);
        }

        private void SendSealed(byte[] message)
        {
            Seal going = _going;
            _link.Send(message, plain => going.Close((byte)Kind.Sealed, plain));
        }

        public bool TryReceive(out byte[] message)
        {
            message = null;
            while (message == null)
            {
                if (_isWorking)
                {
                    Action then = _then;
                    if (then == null) return false;
                    _then = null;
                    _isWorking = false;
                    then();
                    continue;
                }
                if (IsWrong || _isSpoilt || !_link.TryReceive(out byte[] whole)) return false;
                message = Take(whole);
            }
            return true;
        }

        public void Dispose() => _link.Dispose();

        private void Spoil()
        {
            _isSpoilt = true;
            Dispose();
        }

        /// <param name="then">For the thread of the game.</param>
        private void Work<T>(Func<T> sum, Action<T> then)
        {
            _isWorking = true;
            Elsewhere(() =>
            {
                T result = sum();
                _then = () => then(result);
            });
        }

        private void Knock(WordLock mine)
        {
            _lock = mine;
            using var message = new MemoryStream();
            using var to = new BinaryWriter(message);
            to.Write((byte)Kind.Knock);
            to.Write(Protocol);
            to.Write(_version);
            to.Write(mine.Public);
            to.Flush();
            _link.Send(message.ToArray());
        }

        /// <summary>What the message says, or null when there is nothing in it for the game.</summary>
        private byte[] Take(byte[] whole)
        {
            Kind kind = whole.Length == 0 ? 0 : (Kind)whole[0];
            if (kind == Kind.Sealed && _coming != null)
            {
                if (_coming.TryOpen(whole, out byte[] message))
                {
                    IsProven = true;
                    return message;
                }
                if (_asHost && !IsProven) IsWrong = true;
                else Spoil();
            }
            else if (kind == Kind.Knock && _asHost && !_hasMet) Hear(whole);
            else if (kind == Kind.Answer && !_asHost && !_hasMet)
            {
                _hasMet = true;
                byte[] theirs = whole.AsSpan(1).ToArray();
                Work(() => _lock.Meet(theirs, false), Unlock);
            }
            else
            {
                if (kind == Kind.No && !_asHost && !IsProven && whole.Length == 2 && whole[1] != 0 && Enum.IsDefined(typeof(PartyEnd), whole[1])) Refusal = (PartyEnd)whole[1];
                Spoil();
            }
            return null;
        }

        private void Hear(byte[] knock)
        {
            _hasMet = true;
            byte[] theirs;
            try
            {
                using var from = new BinaryReader(new MemoryStream(knock, 1, knock.Length - 1));
                if (from.ReadByte() != Protocol || from.ReadString() != _version)
                {
                    _isSpoilt = true;
                    Refuse(PartyEnd.OtherVersion);
                    return;
                }
                theirs = from.ReadBytes(WordLock.PublicBytes + 1);
            }
            catch (Exception nonsense) when (Wire.IsNonsense(nonsense))
            {
                Spoil();
                return;
            }
            Work(() =>
            {
                WordLock mine = WordLock.WithNewSecret(_words);
                return (mine, mine.Meet(theirs, true));
            }, met => Answer(met.mine, met.Item2));
        }

        private void Answer(WordLock mine, WordLockKeys keys)
        {
            var message = new byte[1 + mine.Public.Length];
            message[0] = (byte)Kind.Answer;
            mine.Public.CopyTo(message, 1);
            _link.Send(message);
            Unlock(keys);
        }

        private void Unlock(WordLockKeys keys)
        {
            if (keys == null)
            {
                // Nobody who plays this game sends such a number.
                if (_asHost) IsWrong = true;
                else Spoil();
                return;
            }
            Seal host = new Seal(keys.HostCipher, keys.HostSeal), guest = new Seal(keys.GuestCipher, keys.GuestSeal);
            (_going, _coming) = _asHost ? (host, guest) : (guest, host);
            while (_early.Count > 0) SendSealed(_early.Dequeue());
        }
    }
}
