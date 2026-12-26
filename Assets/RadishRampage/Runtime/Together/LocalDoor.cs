using System;
using System.Net;
using System.Net.Sockets;

namespace RadishRampage
{
    /// <summary>Where a host lets friends in from the same network.</summary>
    public sealed class LocalDoor : IDoor
    {
        private readonly TcpListener _listener;

        /// <exception cref="SocketException">When the phone does not allow it, or something else listens there.</exception>
        public LocalDoor(int port = LocalNetwork.Port)
        {
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
        }

        /// <summary>Where it really listens, which matters when it was asked for port 0.</summary>
        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        /// <summary>Nobody from outside the network gets a link.</summary>
        public ILink Open()
        {
            try
            {
                while (_listener.Pending())
                {
                    Socket caller = _listener.AcceptSocket();
                    IPAddress from = ((IPEndPoint)caller.RemoteEndPoint).Address;
                    if (IPAddress.IsLoopback(from) || LocalNetwork.IsAtHome(from)) return new TcpLink(caller);
                    caller.Close();
                }
            }
            catch (Exception gone) when (gone is SocketException || gone is ObjectDisposedException)
            {
                // Whoever called has hung up already.
            }
            return null;
        }

        public void Dispose() => _listener.Stop();
    }
}
