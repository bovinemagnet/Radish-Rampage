using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace RadishRampage
{
    /// <summary>What this phone knows about the network it is on. It never looks any further than that.</summary>
    public static class LocalNetwork
    {
        /// <summary>Where a host listens.</summary>
        public const int Port = 47365;

        // Mobile data and private tunnels. Nobody in the same room is on the other end of those.
        private static readonly string[] Elsewhere = { "rmnet", "ccmni", "pdp_ip", "utun", "tun", "ipsec", "ppp" };

        // Nobody lives here: it is kept for writing about networks. Nothing is sent there either.
        private static readonly IPAddress Anywhere = IPAddress.Parse("192.0.2.1");

        /// <summary>Whether an address is one that homes give out, which nobody outside can have.</summary>
        public static bool IsAtHome(IPAddress address)
        {
            if (address.AddressFamily != AddressFamily.InterNetwork) return false;
            byte[] a = address.GetAddressBytes();
            return a[0] == 10 || a[0] == 192 && a[1] == 168 || a[0] == 172 && a[1] >= 16 && a[1] < 32;
        }

        /// <summary>This phone's addresses at home, the likeliest first. None when it is on no network.</summary>
        public static List<IPAddress> Addresses()
        {
            var found = new List<IPAddress>();
            try
            {
                foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (network.OperationalStatus == OperationalStatus.Down || Elsewhere.Any(start => network.Name.StartsWith(start, StringComparison.Ordinal))) continue;
                    found.AddRange(network.GetIPProperties().UnicastAddresses.Select(one => one.Address).Where(IsAtHome));
                }
            }
            catch (Exception refused) when (refused is NetworkInformationException || refused is SocketException || refused is NotImplementedException || refused is UnauthorizedAccessException)
            {
                // Some phones will not say. Then the way out, below, has to do.
            }
            IPAddress wayOut = WayOut();
            if (wayOut == null || !IsAtHome(wayOut)) return found;
            // A phone that shares its mobile data is at home on that network, and not where its own way out is.
            if (found.Count > 0 && !found.Contains(wayOut)) return found;
            return found.Where(address => !address.Equals(wayOut)).Prepend(wayOut).ToList();
        }

        /// <summary>The address that this phone would talk to the world from. Asking sends nothing.</summary>
        private static IPAddress WayOut()
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Connect(Anywhere, 9);
                return ((IPEndPoint)socket.LocalEndPoint).Address;
            }
            catch (SocketException)
            {
                return null;
            }
        }

        /// <summary>Everywhere that a host with these last two numbers could be, seen from this phone.</summary>
        public static List<IPAddress> WhereIs(byte third, byte fourth, IEnumerable<IPAddress> mine) =>
            mine.Select(address => address.GetAddressBytes()).Select(a => new IPAddress(new[] { a[0], a[1], third, fourth })).Distinct().ToList();
    }
}
