using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RadishRampage
{
    /// <summary>
    /// Where phones in different homes meet: a small helper on the internet that the family runs, see relay/relay.py. It
    /// only passes bytes on, and is not trusted with anything else.
    /// </summary>
    public sealed class Relay
    {
        public const int UsualPort = 47626;

        private const int LongestLine = 100;
        private const int SayTimeout = 5000;
        // Longer than the relay waits for a host to come to the door.
        private const int HearTimeout = 15000;

        public readonly string Host;
        public readonly int Port;

        public Relay(string host, int port) => (Host, Port) = (host, port);

        /// <param name="text">A name or an address, and a port behind a colon if it is not the usual one.</param>
        /// <returns>Null if it is not one.</returns>
        public static Relay Read(string text)
        {
            text = text?.Trim() ?? "";
            int port = UsualPort, colon = text.LastIndexOf(':');
            bool isLong = IPAddress.TryParse(text, out IPAddress address) && address.AddressFamily == AddressFamily.InterNetworkV6 && !text.StartsWith("[", StringComparison.Ordinal);
            if (colon >= 0 && !isLong)
            {
                if (!ushort.TryParse(text.Substring(colon + 1), out ushort told)) return null;
                (port, text) = (told, text.Substring(0, colon));
            }
            text = text.Trim('[', ']');
            return Uri.CheckHostName(text) == UriHostNameType.Unknown ? null : new Relay(text, port);
        }

        /// <summary>Tries to reach the host that waits in a room.</summary>
        public PatientCall Call(int room, float seconds) => new PatientCall(() =>
        {
            Socket line = Dial($"JOIN {room}", out string answer);
            if (answer == "OK") return line;
            line?.Close();
            return null;
        }, seconds);

        /// <summary>Calls the relay and says one line. It takes a while, so not on the thread of the game.</summary>
        /// <param name="answer">Its first line, or null when there was none.</param>
        /// <returns>The line, or null when the relay cannot be reached.</returns>
        internal Socket Dial(string words, out string answer)
        {
            answer = null;
            Socket line = null;
            try
            {
                line = PatientCall.ReachAny(Dns.GetHostAddresses(Host), Port);
                if (line == null) return null;
                line.NoDelay = true;
                line.SendTimeout = SayTimeout;
                line.ReceiveTimeout = HearTimeout;
                line.Send(Encoding.ASCII.GetBytes($"RADISH 1 {words}\n"));
                answer = Hear(line);
                line.ReceiveTimeout = 0;
                return line;
            }
            catch (Exception broken) when (broken is SocketException || broken is ObjectDisposedException)
            {
                line?.Close();
                return null;
            }
        }

        /// <summary>The next line that the relay says, or null when it has hung up or makes no sense. It takes nothing of what comes after.</summary>
        internal static string Hear(Socket line)
        {
            var said = new List<byte>();
            var next = new byte[1];
            while (said.Count < LongestLine && line.Receive(next) == 1)
            {
                if (next[0] == '\n') return Encoding.ASCII.GetString(said.ToArray());
                said.Add(next[0]);
            }
            return null;
        }
    }
}
