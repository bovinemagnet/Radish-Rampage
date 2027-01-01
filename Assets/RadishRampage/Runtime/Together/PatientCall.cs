using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace RadishRampage
{
    /// <summary>
    /// Tries to reach a host, and keeps trying for a while. An iPhone refuses the first time, and only then asks its
    /// owner whether the game may look for other phones. A host's phone may also be busy with something else.
    /// </summary>
    public sealed class PatientCall : ICall
    {
        private const int OneTry = 2000;
        private const int BetweenTries = 400;
        // One more beside the first, in case its first packet was lost. A host who wakes up gets them all at once.
        private const int TriesAtOnce = 2;
        private const int BetweenLooks = 10;

        private readonly object _lock = new object();
        private readonly ManualResetEvent _hungUp = new ManualResetEvent(false);
        private ILink _link;
        private bool _failed;
        private bool _over;

        /// <param name="reach">One try, on another thread. It gives back a line to the host, or null.</param>
        /// <param name="seconds">How long to keep trying.</param>
        public PatientCall(Func<Socket> reach, float seconds) =>
            new Thread(() => Try(reach, seconds)) { IsBackground = true, Name = "Calling a friend" }.Start();

        /// <summary>True once it has given up.</summary>
        public bool HasFailed
        {
            get
            {
                lock (_lock) return _failed;
            }
        }

        public bool TryTake(out ILink link)
        {
            lock (_lock)
            {
                link = _link;
                _link = null;
                return link != null;
            }
        }

        /// <summary>Stops trying.</summary>
        public void Dispose()
        {
            lock (_lock)
            {
                _over = true;
                _link?.Dispose();
                _link = null;
            }
            _hungUp.Set();
        }

        private void Try(Func<Socket> reach, float seconds)
        {
            var clock = Stopwatch.StartNew();
            do
            {
                Socket socket = reach();
                if (socket == null) continue;
                lock (_lock)
                {
                    if (_over) socket.Close();
                    else _link = new TcpLink(socket);
                }
                return;
            }
            while (!_hungUp.WaitOne(BetweenTries) && clock.Elapsed.TotalSeconds < seconds);
            lock (_lock) _failed = true;
        }

        /// <summary>
        /// Tries them all at once, because an address where nobody lives usually does not say so. Nobody has to wait for that
        /// one: whoever says no may open a moment later, and is tried again meanwhile.
        /// </summary>
        /// <returns>Whoever answers first, or null.</returns>
        public static Socket ReachAny(IReadOnlyList<IPAddress> hosts, int port)
        {
            var tries = new List<(IPAddress host, Socket socket, IAsyncResult result)>();
            Socket reached = null;
            int next = 0;
            var clock = Stopwatch.StartNew();
            do
            {
                if (clock.ElapsedMilliseconds >= next)
                {
                    next += BetweenTries;
                    foreach (IPAddress host in hosts)
                        if (tries.Count(one => one.host == host) < TriesAtOnce) Dial(host);
                }
                Thread.Sleep(BetweenLooks);
                for (int i = tries.Count - 1; i >= 0 && reached == null; i--)
                {
                    if (!tries[i].result.IsCompleted) continue;
                    try
                    {
                        tries[i].socket.EndConnect(tries[i].result);
                        reached = tries[i].socket;
                    }
                    catch (SocketException)
                    {
                        // Nobody there who plays.
                        tries[i].socket.Close();
                    }
                    tries.RemoveAt(i);
                }
            }
            while (reached == null && tries.Count > 0 && clock.ElapsedMilliseconds < OneTry);
            foreach ((IPAddress _, Socket socket, IAsyncResult _) in tries) socket.Close();
            return reached;

            void Dial(IPAddress host)
            {
                Socket socket = null;
                try
                {
                    socket = new Socket(host.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    tries.Add((host, socket, socket.BeginConnect(host, port, null, null)));
                }
                catch (SocketException)
                {
                    // Not allowed yet, or a kind of address that this phone does not know.
                    socket?.Close();
                }
            }
        }
    }
}
