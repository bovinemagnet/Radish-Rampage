using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;

namespace RadishRampage.Tests
{
    /// <summary>The game and the real relay, on this machine only.</summary>
    public class RelayTests
    {
        private const int Room = 123;

        private static RelayDoor OpenDoor(Relay relay, params int[] rooms)
        {
            int next = 0;
            var door = new RelayDoor(relay, () => rooms[Math.Min(next++, rooms.Length - 1)]);
            Assert.IsTrue(RealPlay.Soon(() => door.HasRoom || door.HasFailed));
            return door;
        }

        private static ILink Take(ICall call)
        {
            ILink link = null;
            Assert.IsTrue(RealPlay.Soon(() => call.TryTake(out link)));
            return link;
        }

        [Test]
        public void AnAddressMayHaveAPort()
        {
            Assert.AreEqual(("relay.example.org", 47626), Read("relay.example.org"));
            Assert.AreEqual(("relay.example.org", 9), Read("  relay.example.org:9\n"));
            Assert.AreEqual(("192.0.2.7", 47626), Read("192.0.2.7"));
            Assert.AreEqual(("2001:db8::1", 47626), Read("2001:db8::1"));
            Assert.AreEqual(("2001:db8::1", 9), Read("[2001:db8::1]:9"));
            foreach (string nothing in new[] { null, "", "  \n", "relay.example.org:", "relay.example.org:x", "relay.example.org:70000", "two words", "https://relay.example.org" }) Assert.IsNull(Relay.Read(nothing), nothing);

            static (string, int) Read(string text)
            {
                Relay relay = Relay.Read(text);
                return (relay.Host, relay.Port);
            }
        }

        [Test]
        public void ARunTogetherThroughTheRelay()
        {
            using var relay = new RealRelay();
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            RelayDoor door = OpenDoor(relay.Address, Room);
            ulong key = GameKey.ForRoom(door.Room, 77);
            using var host = new HostParty(content, "1", new Friend { Hat = Friend.NoHat }, door, key);
            Func<ICall> call = () => relay.Address.Call(GameKey.RoomOf(key), 60f);
            using ICall first = call();
            using var guest = new GuestParty(content, "1", new Friend { Bunny = 1, Hat = Friend.NoHat }, Take(first), key, call);
            Assert.IsTrue(RealPlay.Listen(host, guest, () => guest.IsIn));
            host.Start(9, Run.FullLength, content.Map, Burrow.FreeItems(content));
            Assert.IsTrue(RealPlay.Listen(host, guest, () => guest.Run != null && host.IsMoving));
            using Run real = host.Run, copy = guest.Run;
            using var hostBot = new RunBot(real);
            using var guestBot = new RunBot(copy);
            RealPlay.Play(host, guest, hostBot, guestBot, 25f);
            Assert.AreEqual(PartyEnd.None, guest.End);
            Assert.Greater(real.Clock, 12f);
            Assert.AreEqual(real.Clock, copy.Clock, 1f);

            // Every line there is breaks, and the relay knows nothing any more.
            float clock = real.Clock;
            relay.Restart();
            Assert.IsTrue(RealPlay.Listen(host, guest, () => !host.IsMoving, 5f), "everybody waits");
            Assert.IsTrue(RealPlay.Listen(host, guest, () => host.IsHeldBy(1) == false && !guest.IsHeld, 15f), "they have found each other again");
            Assert.AreEqual(PartyEnd.None, guest.End);
            Assert.AreSame(copy, guest.Run);
            RealPlay.Play(host, guest, hostBot, guestBot, 15f);
            Assert.Greater(real.Clock, clock + 5f);
            Assert.AreEqual(real.Clock, copy.Clock, 1f);
            Assert.Less(math.distance(real.Players[1].Radish.Position, copy.Me.Radish.Position), 3f);
        }

        /// <summary>Too thin a line has to make the words fewer. If it made them wait, each would be later than the last.</summary>
        [Test]
        public void AThinLineMakesNoWordMuchLater()
        {
            using var relay = new RealRelay(2500);
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            RelayDoor door = OpenDoor(relay.Address, Room);
            ulong key = GameKey.ForRoom(door.Room, 77);
            using var host = new HostParty(content, "1", new Friend { Hat = Friend.NoHat }, door, key);
            using ICall call = relay.Address.Call(Room, 60f);
            using var guest = new GuestParty(content, "1", new Friend { Bunny = 1, Hat = Friend.NoHat }, Take(call), key, () => relay.Address.Call(Room, 60f));
            Assert.IsTrue(RealPlay.Listen(host, guest, () => guest.IsIn));
            host.Start(9, Run.FullLength, content.Map, Burrow.FreeItems(content));
            Assert.IsTrue(RealPlay.Listen(host, guest, () => guest.Run != null && host.IsMoving));
            using Run real = host.Run, copy = guest.Run;
            using var hostBot = new RunBot(real);
            using var guestBot = new RunBot(copy);
            RealPlay.Play(host, guest, hostBot, guestBot, 14f, false);
            Assert.Greater(real.Clock, 9f, "and nobody has to wait for her all the time");
            host.Pause(true);
            var late = Stopwatch.StartNew();
            // A copy plays on by itself, and only stops at the same moment once it has heard the last word.
            Assert.IsTrue(RealPlay.Listen(host, guest, () => guest.IsHeldBy(0) && copy.Clock == real.Clock, 40f));
            Assert.Less(late.Elapsed.TotalSeconds, 2.5);
        }

        [Test]
        public void ThreeFriendsHaveALineEach()
        {
            using var relay = new RealRelay();
            using RelayDoor door = OpenDoor(relay.Address, Room);
            ICall[] calls = Enumerable.Range(0, 3).Select(_ => (ICall)relay.Address.Call(Room, 5f)).ToArray();
            for (int i = 0; i < 3; i++)
            {
                ILink near = null;
                Assert.IsTrue(RealPlay.Soon(() => (near = door.Open()) != null));
                near.Send(new[] { (byte)i });
            }
            byte[] heard = calls.Select(call =>
            {
                ILink link = Take(call);
                byte[] message = null;
                Assert.IsTrue(RealPlay.Soon(() => link.TryReceive(out message)));
                link.Dispose();
                call.Dispose();
                return message[0];
            }).ToArray();
            CollectionAssert.AreEquivalent(new byte[] { 0, 1, 2 }, heard);
        }

        [Test]
        public void ARoomThatIsTakenIsLeftAlone()
        {
            using var relay = new RealRelay();
            using RelayDoor one = OpenDoor(relay.Address, 5), two = OpenDoor(relay.Address, 5, 5, 6);
            Assert.AreEqual((5, 6), (one.Room, two.Room));
            using ICall call = relay.Address.Call(6, 5f);
            ILink near = null;
            Assert.IsTrue(RealPlay.Soon(() => (near = two.Open()) != null));
            Assert.IsNull(one.Open());
            near.Dispose();
        }

        [Test]
        public void NobodyIsThere()
        {
            using var relay = new RealRelay();
            using PatientCall call = relay.Address.Call(9, 0.5f);
            Assert.IsTrue(RealPlay.Soon(() => call.HasFailed, 3f));
            Assert.IsFalse(call.TryTake(out _));

            // Once the host has gone home, nobody comes to the door any more.
            RelayDoor door = OpenDoor(relay.Address, 9);
            door.Dispose();
            Thread.Sleep(300);
            using PatientCall late = relay.Address.Call(9, 0.5f);
            Assert.IsTrue(RealPlay.Soon(() => late.HasFailed, 3f));
        }

        [Test]
        public void ARelayThatIsNotThere()
        {
            var nowhere = new TcpListener(IPAddress.Loopback, 0);
            nowhere.Start();
            int port = ((IPEndPoint)nowhere.LocalEndpoint).Port;
            nowhere.Stop();
            // Nobody ever answers from the last one, as when the relay's computer is switched off.
            foreach (Relay relay in new[] { new Relay("127.0.0.1", port), new Relay("nowhere.invalid", port), new Relay("192.0.2.1", port) })
            {
                using RelayDoor door = OpenDoor(relay, Room);
                Assert.IsTrue(door.HasFailed);
                using PatientCall call = relay.Call(Room, 0.5f);
                Assert.IsTrue(RealPlay.Soon(() => call.HasFailed, 5f));
            }
        }

        /// <summary>Each of them would cost the host's phone two threads, and whatever she sends.</summary>
        [Test]
        public void StrangersDoNotPileUpAtTheDoor()
        {
            using var relay = new RealRelay();
            using RelayDoor door = OpenDoor(relay.Address, Room);
            PatientCall[] calls = Enumerable.Range(0, 16).Select(_ =>
            {
                Thread.Sleep(150);
                return relay.Address.Call(Room, 0.5f);
            }).ToArray();
            Thread.Sleep(500);
            Assert.AreEqual(8, calls.Count(call => call.TryTake(out ILink _)));
            int waiting = 0;
            while (door.Open() is ILink link)
            {
                waiting++;
                link.Dispose();
            }
            Assert.AreEqual(8, waiting);
            foreach (PatientCall call in calls) call.Dispose();

            // There is room again.
            using ICall late = relay.Address.Call(Room, 5f);
            ILink near = null;
            Assert.IsTrue(RealPlay.Soon(() => (near = door.Open()) != null, 12f));
            near.Dispose();
        }

        /// <summary>Something else may listen there, or a relay that somebody has meddled with.</summary>
        [Test]
        public void WhateverARelaySaysNothingThrows()
        {
            foreach (string answer in new[] { "", "\n", "HTTP/1.1 400 Bad Request\r\n\r\n", "OK", new string('x', 5000), "TAKEN\n", "OK\nKNOCK\nKNOCK x y\nKNOCK " + new string('9', 5000) + "\n" })
            {
                using var somebody = new Somebody(answer);
                using var door = new RelayDoor(new Relay("127.0.0.1", somebody.Port), () => 3);
                using PatientCall call = new Relay("127.0.0.1", somebody.Port).Call(3, 0.3f);
                Assert.IsTrue(RealPlay.Soon(() => door.HasFailed || door.HasRoom, 8f), answer);
                Assert.AreEqual(answer.StartsWith("OK\n"), door.HasRoom, answer);
                Assert.IsTrue(RealPlay.Soon(() => call.HasFailed || call.TryTake(out _), 8f), answer);
                Assert.IsNull(door.Open());
            }
        }

        [Test]
        public void ARelayThatHangsUpOnEverybodyThrowsNothing()
        {
            var relay = new TcpListener(IPAddress.Loopback, 0);
            relay.Start();
            int port = ((IPEndPoint)relay.LocalEndpoint).Port;
            for (int i = 0; i < 60; i++)
            {
                using var door = new RelayDoor(new Relay("127.0.0.1", port), () => 3);
                LocalNetworkTests.HangUpHard(relay.AcceptSocket());
                Assert.IsTrue(RealPlay.Soon(() => door.HasFailed));
            }
            relay.Stop();
        }

        /// <summary>A line can go quiet in the middle of a word, and nobody hangs up.</summary>
        [Test]
        public void HalfAKnockDoesNotKeepTheDoorShut()
        {
            var relay = new TcpListener(IPAddress.Loopback, 0);
            relay.Start();
            using var door = new RelayDoor(new Relay("127.0.0.1", ((IPEndPoint)relay.LocalEndpoint).Port), () => 3);
            using Socket line = relay.AcceptSocket();
            line.Send(Encoding.ASCII.GetBytes("OK\nKNO"));
            Assert.IsTrue(RealPlay.Soon(relay.Pending, 10f), "it calls again");
            Assert.IsTrue(door.HasRoom);
            relay.Stop();
        }

        /// <summary>Says the same to everybody and hangs up.</summary>
        private sealed class Somebody : IDisposable
        {
            private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);

            public Somebody(string answer)
            {
                _listener.Start();
                Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
                new Thread(() =>
                {
                    try
                    {
                        while (true)
                        {
                            using Socket caller = _listener.AcceptSocket();
                            caller.Receive(new byte[100]);
                            caller.Send(Encoding.ASCII.GetBytes(answer));
                            caller.Shutdown(SocketShutdown.Send);
                            Thread.Sleep(50);
                        }
                    }
                    catch (Exception gone) when (gone is SocketException || gone is ObjectDisposedException || gone is InvalidOperationException)
                    {
                    }
                }) { IsBackground = true }.Start();
            }

            public int Port { get; }

            public void Dispose() => _listener.Stop();
        }
    }
}
