using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;

namespace RadishRampage.Tests
{
    /// <summary>Real sockets, on this machine only.</summary>
    public class LocalNetworkTests
    {
        private static readonly IPAddress[] Here = { IPAddress.Loopback };

        private static (ILink near, ILink far) Connect(LocalDoor door)
        {
            using var call = LocalNetwork.Call(Here, 5f, door.Port);
            ILink near = null, far = null;
            Assert.IsTrue(Soon(() => (near ??= door.Open()) != null && (far != null || call.TryTake(out far))));
            return (near, far);
        }

        private static bool Soon(Func<bool> happens, float seconds = 5f) => RealPlay.Soon(happens, seconds);

        [Test]
        public void OnlyHomeAddressesCount()
        {
            foreach (string home in new[] { "192.168.99.1", "10.1.2.3", "172.16.0.9", "172.31.255.1" }) Assert.IsTrue(LocalNetwork.IsAtHome(IPAddress.Parse(home)), home);
            foreach (string away in new[] { "8.8.8.8", "172.32.0.1", "192.169.0.1", "11.0.0.1", "127.0.0.1", "::1" }) Assert.IsFalse(LocalNetwork.IsAtHome(IPAddress.Parse(away)), away);
            Assert.IsTrue(LocalNetwork.Homes().All(home => LocalNetwork.IsAtHome(home.Address) && home.Prefix > 0 && home.Prefix <= 32));
        }

        [Test]
        public void AKeyLeadsFromOnePhoneToAnother()
        {
            byte ending = GameKey.HostOf(GameKey.ForHost(23, 400));
            Assert.AreEqual("192.168.77.23", Where("192.168.77.40", 24));
            Assert.AreEqual("172.20.10.23", Where("172.20.10.2", 28));
            // Some homes are so big that the number before the last one differs too.
            Assert.AreEqual("192.168.77.23 192.168.76.23 192.168.78.23 192.168.79.23", Where("192.168.77.40", 22));
            // And in a school there are far too many to try.
            Assert.AreEqual("10.1.77.23", Where("10.1.77.40", 16));
            CollectionAssert.AreEqual(new[] { "192.168.77.23", "192.168.88.23" },
                LocalNetwork.WhereIs(ending, new[] { Home("192.168.77.40", 24), Home("192.168.88.3", 24), Home("192.168.77.41", 24) }).Select(address => address.ToString()));

            string Where(string mine, int prefix) => string.Join(" ", LocalNetwork.WhereIs(ending, new[] { Home(mine, prefix) }));
            static LocalHome Home(string address, int prefix) => new LocalHome(IPAddress.Parse(address), prefix);
        }

        [Test]
        public void EverywhereIsTriedAtOnce()
        {
            using var door = new LocalDoor(0);
            // Nobody lives at the first three, and on a Mac they do not say so. None of them is outside this machine.
            IPAddress[] hosts = Enumerable.Range(2, 3).Select(i => IPAddress.Parse($"127.0.0.{i}")).Append(IPAddress.Loopback).ToArray();
            using var call = LocalNetwork.Call(hosts, 5f, door.Port);
            ILink link = null;
            Assert.IsTrue(Soon(() => call.TryTake(out link), 1.5f));
            link.Dispose();
        }

        /// <summary>Somebody at home on two networks calls an address on each, and nobody lives at one of them.</summary>
        [Test]
        public void AHostWhoOpensALittleLaterIsNotKeptWaiting()
        {
            int port;
            using (var early = new LocalDoor(0)) port = early.Port;
            using var call = LocalNetwork.Call(new[] { IPAddress.Parse("127.0.0.2"), IPAddress.Loopback }, 5f, port);
            Thread.Sleep(300);
            using var door = new LocalDoor(port);
            ILink link = null;
            Assert.IsTrue(Soon(() => call.TryTake(out link), 1f));
            link.Dispose();
        }

        /// <summary>The first packet is easily lost on Wi-Fi, and then a phone takes a whole second to send it again.</summary>
        [Test]
        public void ASilentHostIsCalledOnceMoreBesideTheFirstCall()
        {
            if (UnityEngine.Application.platform != UnityEngine.RuntimePlatform.OSXEditor) Assert.Ignore("Only a Mac keeps silent about that address");
            const int port = 47399;
            using var call = LocalNetwork.Call(new[] { IPAddress.Parse("127.0.0.2") }, 0.5f, port);
            Thread.Sleep(200);
            Assert.AreEqual(1, Calls());
            Thread.Sleep(1100);
            Assert.AreEqual(2, Calls(), "and no more than that, or a host who wakes up has a crowd at the door");
            Assert.IsTrue(Soon(() => call.HasFailed));
            Assert.AreEqual(0, Calls());

            int Calls()
            {
                using var netstat = Process.Start(new ProcessStartInfo("/usr/sbin/netstat", "-anp tcp") { RedirectStandardOutput = true, UseShellExecute = false });
                return netstat.StandardOutput.ReadToEnd().Split('\n').Count(line => line.Contains($"127.0.0.2.{port} ") && line.Contains("SYN_SENT"));
            }
        }

        /// <summary>A phone may call more than once before anybody answers, and keeps only one of the lines.</summary>
        [Test]
        public void CallersWhoHangUpAtOnceKeepNobodyOut()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            var door = new LocalDoor(0);
            using var host = new HostParty(content, "1", new Friend { Hat = Friend.NoHat }, door, 1);
            for (int i = 0; i < 6; i++)
            {
                using var caller = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                caller.Connect(IPAddress.Loopback, door.Port);
            }
            using var call = LocalNetwork.Call(Here, 5f, door.Port);
            ILink link = null;
            Assert.IsTrue(Soon(() => call.TryTake(out link)));
            using var guest = new GuestParty(content, "1", new Friend { Bunny = 1, Hat = Friend.NoHat }, link, 1, () => LocalNetwork.Call(Here, 5f, door.Port));
            Assert.IsTrue(RealPlay.Listen(host, guest, () => guest.IsIn, 1f));
            Assert.IsFalse(host.IsLocked);
            Assert.AreEqual(2, host.Friends.Count);
        }

        [Test]
        public void MessagesArriveWholeAndInOrder()
        {
            using var door = new LocalDoor(0);
            (ILink near, ILink far) = Connect(door);
            using (near)
            using (far)
            {
                var random = new Unity.Mathematics.Random(1);
                byte[][] sent = Enumerable.Range(0, 200).Select(i => Enumerable.Range(0, i % 50 == 0 ? 60000 : random.NextInt(0, 3000)).Select(b => (byte)(b * 7 + i)).ToArray()).ToArray();
                foreach (byte[] message in sent) near.Send(message);
                foreach (byte[] message in sent)
                {
                    byte[] got = null;
                    Assert.IsTrue(Soon(() => far.TryReceive(out got)));
                    Assert.IsTrue(message.SequenceEqual(got));
                }
                far.Send(new byte[] { 42 });
                Assert.IsTrue(Soon(() => near.TryReceive(out byte[] answer) && answer[0] == 42));
            }
        }

        [Test]
        public void TheLastWordsArriveBeforeTheLinkCloses()
        {
            using var door = new LocalDoor(0);
            (ILink near, ILink far) = Connect(door);
            near.Send(new byte[] { 1 });
            near.Send(new byte[] { 2 });
            near.Dispose();
            Assert.IsTrue(Soon(() => !far.IsOpen));
            Assert.IsTrue(far.TryReceive(out byte[] first) && first[0] == 1);
            Assert.IsTrue(far.TryReceive(out byte[] second) && second[0] == 2);
            Assert.IsFalse(far.TryReceive(out _));
            Assert.DoesNotThrow(() => far.Send(new byte[] { 3 }));
            far.Dispose();
            far.Dispose();
        }

        /// <summary>Closing the line while she still talks would take away from her whatever she has not read yet.</summary>
        [Test]
        public void TheLastWordsReachAFriendWhoIsBehindAndStillTalking()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var near = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            near.Connect(listener.LocalEndpoint);
            using Socket far = listener.AcceptSocket();
            listener.Stop();
            var link = new TcpLink(near);
            for (int i = 0; i < 20; i++) link.Send(new byte[10000]);
            link.Dispose();
            var some = new byte[4096];
            int got = 0;
            for (int more = 1; more > 0; got += more)
            {
                far.Send(new byte[] { 1, 0, 0, 0, 7 });
                Thread.Sleep(2);
                more = far.Receive(some);
            }
            Assert.AreEqual(20 * 10004, got);
        }

        /// <summary>Somebody who neither talks nor hangs up may not keep the line for ever.</summary>
        [Test]
        public void ALinkClosesAlthoughTheOtherSideDoesNot()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var near = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            near.Connect(listener.LocalEndpoint);
            using Socket far = listener.AcceptSocket();
            listener.Stop();
            new TcpLink(near).Dispose();
            Assert.IsTrue(Soon(() => !IsThere(near)));
        }

        private static bool IsThere(Socket line)
        {
            try
            {
                return line.Available >= 0;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
        }

        [Test]
        public void ALinkMayCloseWhileSomethingIsBeingSent()
        {
            using var door = new LocalDoor(0);
            var word = new byte[1];
            for (int i = 0; i < 150; i++)
            {
                (ILink near, ILink far) = Connect(door);
                var leaving = new Thread(near.Dispose);
                leaving.Start();
                Assert.DoesNotThrow(() =>
                {
                    while (near.IsOpen) near.Send(word);
                });
                leaving.Join();
                far.Dispose();
            }
        }

        [Test]
        public void ALinkClosesOnAMessageThatIsFarTooLong()
        {
            using var door = new LocalDoor(0);
            using var stranger = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            stranger.Connect(IPAddress.Loopback, door.Port);
            ILink near = null;
            Assert.IsTrue(Soon(() => (near = door.Open()) != null));
            stranger.Send(new byte[] { 255, 255, 255, 127, 0 });
            Assert.IsTrue(Soon(() => !near.IsOpen));
            Assert.IsFalse(near.TryReceive(out _));
        }

        /// <summary>A Mac and an iPhone refuse to change any setting of such a line, and not in the way that other phones do.</summary>
        [Test]
        public void ALineCanHaveBrokenBeforeItIsUsed()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            for (int i = 0; i < 20; i++)
            {
                var near = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                near.Connect(listener.LocalEndpoint);
                HangUpHard(listener.AcceptSocket());
                Thread.Sleep(5);
                var link = new TcpLink(near);
                Assert.IsTrue(Soon(() => !link.IsOpen));
            }
            listener.Stop();
        }

        /// <summary>So that the other side is told that the line is gone, and not only that nothing more comes.</summary>
        internal static void HangUpHard(Socket line)
        {
            line.LingerState = new LingerOption(true, 0);
            line.Close();
        }

        /// <summary>Somebody who is not in yet could fill the host's memory.</summary>
        [Test]
        public void ALinkClosesWhenFarTooMuchIsUnread()
        {
            using var door = new LocalDoor(0);
            (ILink near, ILink far) = Connect(door);
            for (int i = 0; i < 30; i++) far.Send(new byte[60000]);
            Thread.Sleep(300);
            Assert.IsTrue(near.IsOpen, "a phone that is a few seconds behind can still catch up");
            for (int i = 0; i < 30; i++) Assert.IsTrue(near.TryReceive(out _));
            for (int i = 0; i < 100; i++) far.Send(new byte[60000]);
            Assert.IsTrue(Soon(() => !near.IsOpen));
            int kept = 0;
            while (near.TryReceive(out byte[] message)) kept += message.Length;
            Assert.Less(kept, 2_200_000);
            far.Dispose();
        }

        [Test]
        public void ASlowFriendIsNoticed()
        {
            using var door = new LocalDoor(0);
            using var stranger = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { ReceiveBufferSize = 8192 };
            stranger.Connect(IPAddress.Loopback, door.Port);
            ILink near = null;
            Assert.IsTrue(Soon(() => (near = door.Open()) != null));
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < 100; i++) near.Send(new byte[60000]);
            Assert.Less(clock.ElapsedMilliseconds, 200, "sending never waits");
            Thread.Sleep(100);
            Assert.Greater(near.Waiting, 10);
            near.Dispose();
        }

        [Test]
        public void ACallToNobodyGivesUp()
        {
            int port;
            using (var door = new LocalDoor(0)) port = door.Port;
            using var call = LocalNetwork.Call(Here, 0.5f, port);
            Assert.IsTrue(Soon(() => call.HasFailed));
            Assert.IsFalse(call.TryTake(out _));
        }

        [Test]
        public void ARunTogetherOverRealSockets()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            var door = new LocalDoor(0);
            using var host = new HostParty(content, "1", new Friend { Hat = Friend.NoHat }, door, 1);
            using var call = LocalNetwork.Call(Here, 5f, door.Port);
            ILink link = null;
            Assert.IsTrue(Soon(() => call.TryTake(out link)));
            using var guest = new GuestParty(content, "1", new Friend { Bunny = 1, Hat = Friend.NoHat }, link, 1, () => LocalNetwork.Call(Here, 5f, door.Port));
            Assert.IsTrue(RealPlay.Listen(host, guest, () => guest.IsIn));

            host.Start(9, Run.FullLength, content.Map, Burrow.FreeItems(content));
            Assert.IsTrue(RealPlay.Listen(host, guest, () => guest.Run != null && host.IsMoving));
            using Run real = host.Run, copy = guest.Run;
            using var hostBot = new RunBot(real);
            using var guestBot = new RunBot(copy);
            RealPlay.Play(host, guest, hostBot, guestBot, 40f);
            Assert.AreEqual((PartyEnd.None, PartyEnd.None), (host.End, guest.End));
            Assert.Greater(real.Clock, 20f);
            Assert.AreEqual(real.Clock, copy.Clock, 1f);
            Assert.AreEqual(real.Defeats, copy.Defeats, 15);
            Assert.Less(math.distance(real.Players[1].Radish.Position, copy.Me.Radish.Position), 3f);
        }
    }
}
