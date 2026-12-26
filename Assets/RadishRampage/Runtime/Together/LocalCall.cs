using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace RadishRampage
{
    /// <summary>
    /// Tries to reach a host on the same network. It keeps trying for a while, because an iPhone refuses the first
    /// time and only then asks its owner whether the game may look for other phones.
    /// </summary>
    public sealed class LocalCall : IDisposable
    {
        private const int OneTry = 2000;
        private const int BetweenTries = 400;
        private const int BetweenLooks = 10;

        private readonly object _lock = new object();
        private readonly ManualResetEvent _hungUp = new ManualResetEvent(false);
        private ILink _link;
        private bool _failed;
        private bool _over;

        /// <param name="hosts">Everywhere that the host could be.</param>
        /// <param name="seconds">How long to keep trying.</param>
        public LocalCall(IReadOnlyList<IPAddress> hosts, float seconds, int port = LocalNetwork.Port) =>
            new Thread(() => Try(hosts, seconds, port)) { IsBackground = true, Name = "Calling a friend" }.Start();

        /// <summary>True once it has given up.</summary>
        public bool HasFailed
        {
            get
            {
                lock (_lock) return _failed;
            }
        }

        /// <summary>Hands over the link once somebody has answered. It belongs to whoever takes it.</summary>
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

        private void Try(IReadOnlyList<IPAddress> hosts, float seconds, int port)
        {
            var clock = Stopwatch.StartNew();
            do
            {
                Socket socket = Reach(hosts, port);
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

        /// <summary>Tries them all at once, because an address where nobody lives usually does not say so.</summary>
        private static Socket Reach(IReadOnlyList<IPAddress> hosts, int port)
        {
            var tries = new List<(Socket socket, IAsyncResult result)>();
            foreach (IPAddress host in hosts)
            {
                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    tries.Add((socket, socket.BeginConnect(host, port, null, null)));
                }
                catch (SocketException)
                {
                    // Not allowed yet.
                    socket.Close();
                }
            }

            Socket reached = null;
            for (var clock = Stopwatch.StartNew(); reached == null && tries.Count > 0 && clock.ElapsedMilliseconds < OneTry; Thread.Sleep(BetweenLooks))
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
            foreach ((Socket socket, IAsyncResult _) in tries) socket.Close();
            return reached;
        }
    }
}
