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
            using var call = new LocalCall(Here, 5f, door.Port);
            ILink near = null, far = null;
            Assert.IsTrue(Soon(() => (near ??= door.Open()) != null && (far != null || call.TryTake(out far))));
            return (near, far);
        }

        private static bool Soon(Func<bool> happens, float seconds = 5f)
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                if (happens()) return true;
                Thread.Sleep(2);
            }
            return false;
        }

        [Test]
        public void OnlyHomeAddressesCount()
        {
            foreach (string home in new[] { "192.168.0.1", "10.1.2.3", "172.16.0.9", "172.31.255.1" }) Assert.IsTrue(LocalNetwork.IsAtHome(IPAddress.Parse(home)), home);
            foreach (string away in new[] { "8.8.8.8", "172.32.0.1", "192.169.0.1", "11.0.0.1", "127.0.0.1", "::1" }) Assert.IsFalse(LocalNetwork.IsAtHome(IPAddress.Parse(away)), away);
            Assert.IsTrue(LocalNetwork.Addresses().All(LocalNetwork.IsAtHome));
        }

        [Test]
        public void AKeyLeadsFromOnePhoneToAnother()
        {
            byte[] host = { 192, 168, 178, 23 };
            Assert.IsTrue(GameKey.TryReadHost(GameKey.ForHost(host[2], host[3]), out byte third, out byte fourth));
            CollectionAssert.AreEqual(new[] { new IPAddress(host) }, LocalNetwork.WhereIs(third, fourth, new[] { IPAddress.Parse("192.168.178.40"), IPAddress.Parse("192.168.2.3") }));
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
            using var call = new LocalCall(Here, 0.5f, port);
            Assert.IsTrue(Soon(() => call.HasFailed));
            Assert.IsFalse(call.TryTake(out _));
        }

        [Test]
        public void ARunTogetherOverRealSockets()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            var door = new LocalDoor(0);
            using var host = new HostParty(content, "1", new Friend { Hat = Friend.NoHat }, door);
            using var call = new LocalCall(Here, 5f, door.Port);
            ILink link = null;
            Assert.IsTrue(Soon(() => call.TryTake(out link)));
            using var guest = new GuestParty(content, "1", new Friend { Bunny = 1, Hat = Friend.NoHat }, link);
            Assert.IsTrue(Soon(() =>
            {
                host.Update(0.002f);
                guest.Update(0.002f);
                return guest.IsIn;
            }));

            host.Start(9, Run.FullLength, content.Map, Burrow.FreeItems(content));
            Assert.IsTrue(Soon(() =>
            {
                host.Update(0.002f);
                guest.Update(0.002f);
                return guest.Run != null && host.IsMoving;
            }));
            using Run real = host.Run, copy = guest.Run;
            using var hostBot = new RunBot(real);
            using var guestBot = new RunBot(copy);
            for (int i = 0; i < 40f / RunBot.Dt; i++)
            {
                foreach ((Party party, RunBot bot) in new[] { ((Party)host, hostBot), (guest, guestBot) })
                {
                    party.Update(RunBot.Dt);
                    if (party.IsMoving) party.Begin(bot.Think(), RunBot.Dt);
                    else if (party.Run.Me.IsChoosing) party.Choose(bot.PickCard());
                    party.Finish();
                }
                Thread.Sleep(1);
            }
            Assert.AreEqual((PartyEnd.None, PartyEnd.None), (host.End, guest.End));
            Assert.Greater(real.Clock, 20f);
            Assert.AreEqual(real.Clock, copy.Clock, 1f);
            Assert.AreEqual(real.Defeats, copy.Defeats, 15);
            Assert.Less(math.distance(real.Players[1].Radish.Position, copy.Me.Radish.Position), 3f);
        }
    }
}
