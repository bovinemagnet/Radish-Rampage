using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>An address of this phone on a network at home.</summary>
    public readonly struct LocalHome
    {
        public readonly IPAddress Address;
        /// <summary>How many of its 32 bits all phones on that network share.</summary>
        public readonly int Prefix;

        public LocalHome(IPAddress address, int prefix) => (Address, Prefix) = (address, prefix);
    }

    /// <summary>What this phone knows about the network it is on. It never looks any further than that.</summary>
    public static class LocalNetwork
    {
        /// <summary>Where a host listens.</summary>
        public const int Port = 47365;

        private const int UsualPrefix = 24;
        // With 20 bits there are 16 places where a host could be. Any more would be a search and not a call.
        private const int LargestPrefix = 20;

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
        public static List<LocalHome> Homes()
        {
            var found = new List<LocalHome>();
            try
            {
                foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (network.OperationalStatus == OperationalStatus.Down || Elsewhere.Any(start => network.Name.StartsWith(start, StringComparison.Ordinal))) continue;
                    found.AddRange(network.GetIPProperties().UnicastAddresses.Where(one => IsAtHome(one.Address)).Select(one => new LocalHome(one.Address, PrefixOf(one))));
                }
            }
            catch (Exception refused) when (refused is NetworkInformationException || refused is SocketException || refused is NotImplementedException || refused is UnauthorizedAccessException)
            {
                // Some phones will not say. Then the way out, below, has to do.
            }
            IPAddress wayOut = WayOut();
            if (wayOut == null || !IsAtHome(wayOut)) return found;
            int first = found.FindIndex(home => home.Address.Equals(wayOut));
            // A phone that shares its mobile data is at home on that network, and not where its own way out is.
            if (first < 0) return found.Count > 0 ? found : new List<LocalHome> { new LocalHome(wayOut, UsualPrefix) };
            (found[0], found[first]) = (found[first], found[0]);
            return found;
        }

        private static int PrefixOf(UnicastIPAddressInformation one)
        {
            try
            {
                int bits = one.IPv4Mask.GetAddressBytes().Sum(part => math.countbits((uint)part));
                return bits > 0 ? bits : UsualPrefix;
            }
            catch (Exception unknown) when (unknown is NotImplementedException || unknown is PlatformNotSupportedException || unknown is NullReferenceException)
            {
                return UsualPrefix;
            }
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

        /// <param name="hosts">Everywhere that the host could be.</param>
        /// <param name="seconds">How long to keep trying.</param>
        public static PatientCall Call(IReadOnlyList<IPAddress> hosts, float seconds, int port = Port) => new PatientCall(() => PatientCall.ReachAny(hosts, port), seconds);

        /// <summary>Everywhere that a host whose address ends like this could be, seen from this phone.</summary>
        public static List<IPAddress> WhereIs(byte ending, IEnumerable<LocalHome> mine) => mine.SelectMany(home =>
        {
            byte[] a = home.Address.GetAddressBytes();
            // In most homes only the last number differs. In a big one, the last bits of the number before it do too.
            int others = home.Prefix >= LargestPrefix && home.Prefix < UsualPrefix ? 1 << UsualPrefix - home.Prefix : 1;
            int first = a[2] & -others;
            return Enumerable.Range(first, others).OrderByDescending(third => third == a[2]).Select(third => new IPAddress(new[] { a[0], a[1], (byte)third, ending }));
        }).Distinct().ToList();
    }
}
