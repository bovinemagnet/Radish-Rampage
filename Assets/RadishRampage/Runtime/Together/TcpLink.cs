using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Threading;

namespace RadishRampage
{
    /// <summary>
    /// A link over a network. Each message goes out with its length in front. Two threads do the waiting, so the game
    /// never does.
    /// </summary>
    public sealed class TcpLink : ILink
    {
        private const int MostBytes = 64 * 1024;
        private const int LengthBytes = 4;
        // Far more than a phone that is only a little behind ever has.
        private const int MostUnread = 2000;
        private const int MostUnreadBytes = 2 * 1024 * 1024;
        // Little, so that messages pile up where Waiting can count them.
        private const int SendBuffer = 32 * 1024;
        private const int SendTimeout = 5000;
        // How long the other side may take to hang up as well.
        private const int LastWords = 2000;

        private readonly Socket _socket;
        private readonly Thread _listener;
        private readonly ConcurrentQueue<byte[]> _coming = new ConcurrentQueue<byte[]>();
        private readonly BlockingCollection<(byte[] message, Func<byte[], byte[]> onTheWay)> _going = new BlockingCollection<(byte[], Func<byte[], byte[]>)>();
        private volatile bool _isOpen = true;
        private int _unreadBytes;

        /// <param name="socket">Connected already. It belongs to the link from now on.</param>
        public TcpLink(Socket socket)
        {
            _socket = socket;
            try
            {
                _socket.NoDelay = true;
                _socket.SendBufferSize = SendBuffer;
                _socket.SendTimeout = SendTimeout;
            }
            catch (Exception broken) when (IsBroken(broken))
            {
                // The threads will find that out.
            }
            _listener = new Thread(Listen) { IsBackground = true, Name = "Friend listens" };
            _listener.Start();
            new Thread(Talk) { IsBackground = true, Name = "Friend talks" }.Start();
        }

        /// <summary>
        /// Whether this is what using a line can lead to when it has broken. A Mac and an iPhone will not change any
        /// setting of it any more, and then Unity blames the setting.
        /// </summary>
        internal static bool IsBroken(Exception exception) => exception is SocketException || exception is ObjectDisposedException || exception is ArgumentException;

        public bool IsOpen => _isOpen;
        public int Waiting => _going.Count;

        public void Send(byte[] message, Func<byte[], byte[]> onTheWay = null)
        {
            // The thread that listens may find the link broken at this very moment.
            lock (_going)
                if (_isOpen) _going.Add((message, onTheWay));
        }

        public bool TryReceive(out byte[] message)
        {
            if (!_coming.TryDequeue(out message)) return false;
            Interlocked.Add(ref _unreadBytes, -message.Length);
            return true;
        }

        /// <summary>What has been sent still goes out, if the other side takes it soon.</summary>
        public void Dispose()
        {
            lock (_going)
            {
                _isOpen = false;
                _going.CompleteAdding();
            }
        }

        private void Talk()
        {
            try
            {
                foreach ((byte[] plain, Func<byte[], byte[]> onTheWay) in _going.GetConsumingEnumerable())
                {
                    byte[] message = onTheWay == null ? plain : onTheWay(plain);
                    var whole = new byte[LengthBytes + message.Length];
                    for (int i = 0; i < LengthBytes; i++) whole[i] = (byte)(message.Length >> 8 * i);
                    message.CopyTo(whole, LengthBytes);
                    for (int sent = 0; sent < whole.Length;) sent += _socket.Send(whole, sent, whole.Length - sent, SocketFlags.None);
                }
                _socket.Shutdown(SocketShutdown.Send);
                // Closing it while she still talks would take away from her whatever she has not read yet.
                _listener.Join(LastWords);
            }
            catch (Exception broken) when (IsBroken(broken))
            {
                // The other side has gone.
            }
            _isOpen = false;
            // This also wakes the thread that listens.
            _socket.Close();
        }

        private void Listen()
        {
            try
            {
                while (true)
                {
                    byte[] length = Read(LengthBytes);
                    if (length == null) break;
                    int bytes = length[0] | length[1] << 8 | length[2] << 16 | length[3] << 24;
                    // Nobody who plays this game sends so much.
                    if (bytes < 0 || bytes > MostBytes || _coming.Count > MostUnread) break;
                    byte[] message = Read(bytes);
                    if (message != null && !_isOpen) continue;
                    if (message == null || Interlocked.Add(ref _unreadBytes, message.Length) > MostUnreadBytes) break;
                    _coming.Enqueue(message);
                }
            }
            catch (Exception broken) when (IsBroken(broken))
            {
                // The other side has gone, or this one is closing.
            }
            Dispose();
        }

        /// <summary>Null when the other side has closed the link.</summary>
        private byte[] Read(int count)
        {
            var bytes = new byte[count];
            for (int got = 0; got < count;)
            {
                int more = _socket.Receive(bytes, got, count - got, SocketFlags.None);
                if (more == 0) return null;
                got += more;
            }
            return bytes;
        }
    }
}
