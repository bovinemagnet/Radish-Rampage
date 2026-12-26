using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;

namespace RadishRampage
{
    /// <summary>
    /// Where a host lets friends in from the internet. It keeps one line to the relay open, hears on it when somebody
    /// knocks, and calls the relay once more for each of them. When that line breaks it gets its room again by itself.
    /// </summary>
    public sealed class RelayDoor : IDoor
    {
        private const int BetweenCalls = 1000;
        // Nobody finds so many rooms taken by chance.
        private const int MostTaken = 20;
        // More than a host lets in at once anyway.
        private const int MostKnocks = 8;
        private const int LookEvery = 200;
        private const int HalfALine = 2000;
        // Routers forget a line on which nothing has been said for a while, and the relay gives up on it after a minute.
        private const float SaySomethingEvery = 15f;
        private const float Silence = 30f;

        private readonly Relay _relay;
        private readonly string _token;
        private readonly ConcurrentQueue<ILink> _friends = new ConcurrentQueue<ILink>();
        private readonly ManualResetEvent _closed = new ManualResetEvent(false);
        private volatile bool _hasRoom, _hasFailed;
        private int _knocks;

        /// <param name="anyRoom">Picks one of the relay's rooms by chance.</param>
        public RelayDoor(Relay relay, Func<int> anyRoom)
        {
            _relay = relay;
            var token = new byte[16];
            RandomNumberGenerator.Fill(token);
            _token = string.Concat(token.Select(part => part.ToString("x2")));
            new Thread(() => Wait(anyRoom)) { IsBackground = true, Name = "Waiting for friends" }.Start();
        }

        /// <summary>True as soon as friends can come in. It stays so.</summary>
        public bool HasRoom => _hasRoom;

        /// <summary>Which one it is, once it has one.</summary>
        public int Room { get; private set; }

        /// <summary>True if it could not get a room to begin with.</summary>
        public bool HasFailed => _hasFailed;

        public ILink Open() => _friends.TryDequeue(out ILink friend) ? friend : null;

        public void Dispose()
        {
            _closed.Set();
            while (_friends.TryDequeue(out ILink friend)) friend.Dispose();
        }

        private bool IsClosed => _closed.WaitOne(0);

        private void Wait(Func<int> anyRoom)
        {
            Room = anyRoom();
            for (int taken = 0; !IsClosed;)
            {
                Socket line = _relay.Dial($"OPEN {Room} {_token}", out string answer);
                if (answer == "OK")
                {
                    _hasRoom = true;
                    Listen(line);
                }
                line?.Close();
                if (!_hasRoom)
                {
                    if (answer != "TAKEN" || ++taken == MostTaken)
                    {
                        _hasFailed = true;
                        return;
                    }
                    Room = anyRoom();
                }
                else if (_closed.WaitOne(BetweenCalls)) return;
            }
        }

        /// <summary>Until the line breaks, or the door is closed.</summary>
        private void Listen(Socket line)
        {
            Stopwatch heard = Stopwatch.StartNew(), said = Stopwatch.StartNew();
            // What the relay says comes in one piece, unless the line goes quiet in the middle of it.
            line.ReceiveTimeout = HalfALine;
            try
            {
                while (!IsClosed && heard.Elapsed.TotalSeconds < Silence)
                {
                    if (line.Poll(LookEvery * 1000, SelectMode.SelectRead))
                    {
                        string words = Relay.Hear(line);
                        if (words == null) return;
                        heard.Restart();
                        if (words.StartsWith("KNOCK ", StringComparison.Ordinal)) Answer(words.Substring(6));
                    }
                    if (said.Elapsed.TotalSeconds < SaySomethingEvery) continue;
                    said.Restart();
                    line.Send(new[] { (byte)'\n' });
                }
            }
            catch (Exception broken) when (broken is SocketException || broken is ObjectDisposedException)
            {
                // It gets the room again on a new line.
            }
        }

        private void Answer(string knock)
        {
            // Whoever is at the door already counts as well. Each of them has threads and memory of this phone.
            if (Interlocked.Increment(ref _knocks) + _friends.Count > MostKnocks)
            {
                Interlocked.Decrement(ref _knocks);
                return;
            }
            new Thread(() =>
            {
                Socket line = _relay.Dial($"ANSWER {knock}", out string answer);
                if (answer == "OK") _friends.Enqueue(new TcpLink(line));
                else line?.Close();
                // She may have come too late.
                if (IsClosed) Dispose();
                Interlocked.Decrement(ref _knocks);
            }) { IsBackground = true, Name = "Going to the door" }.Start();
        }
    }
}
