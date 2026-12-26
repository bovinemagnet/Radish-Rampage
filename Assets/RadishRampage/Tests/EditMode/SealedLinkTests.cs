using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace RadishRampage.Tests
{
    /// <summary>Two phones, the words between them, and somebody on the line who sees everything.</summary>
    public class SealedLinkTests
    {
        private const ulong Words = 4711;
        private const string Version = "1.2.3";
        private int _sums;

        [SetUp]
        public void SumsAreDoneAtOnce() => SealedLink.Elsewhere = work =>
        {
            _sums++;
            work();
        };

        [TearDown]
        public void PutBack() => SealedLink.Elsewhere = SealedLink.OnAnotherThread;

        /// <summary>A link that somebody listens in on, and can meddle with.</summary>
        private sealed class Tapped : ILink
        {
            private readonly MemoryLink _link;

            public readonly List<byte[]> Seen = new List<byte[]>();
            /// <summary>What to send in its place. Nothing for null.</summary>
            public Func<byte[], byte[][]> Meddle = message => new[] { message };

            public Tapped(MemoryLink link) => _link = link;

            public bool IsOpen => _link.IsOpen;
            public int Waiting => _link.Waiting;

            public void Send(byte[] message, Func<byte[], byte[]> onTheWay = null)
            {
                byte[] whole = onTheWay == null ? message : onTheWay(message);
                Seen.Add(whole);
                foreach (byte[] instead in Meddle(whole)) _link.Send(instead);
            }

            public bool TryReceive(out byte[] message) => _link.TryReceive(out message);

            public void Dispose() => _link.Dispose();
        }

        private static (SealedLink host, SealedLink guest, Tapped hostSide, Tapped guestSide) Pair(ulong hostWords = Words, ulong guestWords = Words, string guestVersion = Version)
        {
            (MemoryLink one, MemoryLink two) = MemoryLink.Pair();
            Tapped hostSide = new Tapped(one), guestSide = new Tapped(two);
            return (SealedLink.AsHost(hostSide, hostWords, Version), SealedLink.AsGuest(guestSide, guestWords, guestVersion), hostSide, guestSide);
        }

        /// <summary>Lets both of them listen, and gives back what they heard.</summary>
        private static (List<string> host, List<string> guest) Listen(ILink host, ILink guest)
        {
            var heard = (host: new List<string>(), guest: new List<string>());
            for (int i = 0; i < 4; i++)
            {
                while (host.TryReceive(out byte[] message)) heard.host.Add(Encoding.UTF8.GetString(message));
                while (guest.TryReceive(out byte[] message)) heard.guest.Add(Encoding.UTF8.GetString(message));
            }
            return heard;
        }

        private static byte[] Say(string words) => Encoding.UTF8.GetBytes(words);

        [Test]
        public void WhoKnowsTheWordsIsHeardAndNobodyElseIs()
        {
            (SealedLink host, SealedLink guest, Tapped hostSide, Tapped guestSide) = Pair();
            Assert.IsFalse(host.IsProven);
            foreach (string word in new[] { "a carrot", "", "another carrot" }) guest.Send(Say(word));
            CollectionAssert.AreEqual(new[] { "a carrot", "", "another carrot" }, Listen(host, guest).host);
            Assert.IsTrue(host.IsProven);
            host.Send(Say("thank you"));
            host.Send(Say("thank you"));
            CollectionAssert.AreEqual(new[] { "thank you", "thank you" }, Listen(host, guest).guest);
            Assert.IsTrue(guest.IsProven);

            string all = string.Concat(hostSide.Seen.Concat(guestSide.Seen).Select(Encoding.UTF8.GetString));
            StringAssert.DoesNotContain("carrot", all);
            StringAssert.DoesNotContain("thank", all);
            Assert.IsFalse(hostSide.Seen[^1].SequenceEqual(hostSide.Seen[^2]), "nor can anybody see that something was said twice");
        }

        [Test]
        public void WrongWordsOpenNothing()
        {
            (SealedLink host, SealedLink guest, Tapped hostSide, _) = Pair(guestWords: Words + 1);
            guest.Send(Say("let me in"));
            Assert.IsEmpty(Listen(host, guest).host);
            Assert.IsTrue(host.IsWrong);
            Assert.IsFalse(host.IsProven);
            host.Send(Say("a secret"));
            Assert.AreEqual(1, hostSide.Seen.Count, "she hears the host's number, and nothing that tells her how close she was");
            Assert.AreEqual(PartyEnd.None, guest.Refusal);

            host.Refuse(PartyEnd.WrongWords);
            Listen(host, guest);
            Assert.AreEqual(PartyEnd.WrongWords, guest.Refusal);
            Assert.IsFalse(guest.IsOpen);
        }

        [Test]
        public void NothingIsSaidToSomebodyWhoHasNotProvenHerself()
        {
            (SealedLink host, SealedLink guest, Tapped hostSide, _) = Pair();
            Listen(host, guest);
            host.Send(Say("too early"));
            Assert.AreEqual(1, hostSide.Seen.Count);
        }

        [Test]
        public void AnotherVersionIsToldSoBeforeAnySums()
        {
            (SealedLink host, SealedLink guest, _, _) = Pair(guestVersion: "1.2.4");
            guest.Send(Say("hello"));
            _sums = 0;
            Listen(host, guest);
            Assert.AreEqual(PartyEnd.OtherVersion, guest.Refusal);
            Assert.IsFalse(host.IsOpen);
            Assert.AreEqual(0, _sums);

            // One that does even the first line in another way.
            (MemoryLink one, MemoryLink two) = MemoryLink.Pair();
            SealedLink next = SealedLink.AsHost(one, Words, Version);
            two.Send(new byte[] { 1, 99, 1, 2, 3 });
            Assert.IsFalse(next.TryReceive(out _));
            Assert.IsTrue(two.TryReceive(out byte[] no));
            CollectionAssert.AreEqual(new byte[] { 3, (byte)PartyEnd.OtherVersion }, no, "this must never change");
        }

        [TestCase("changed")]
        [TestCase("twice")]
        [TestCase("left out")]
        [TestCase("in another order")]
        [TestCase("cut short")]
        [TestCase("sent back")]
        public void MeddlingEndsTheCall(string how)
        {
            for (int i = 0; i < 40; i++)
            {
                (SealedLink host, SealedLink guest, Tapped hostSide, Tapped guestSide) = Pair();
                guest.Send(Say("hello"));
                Listen(host, guest);
                host.Send(Say("hello to you"));
                Assert.AreEqual(1, Listen(host, guest).guest.Count);

                byte[] kept = null;
                guestSide.Meddle = message =>
                {
                    switch (how)
                    {
                        case "changed":
                            // Only the first one. The second is as good as ever, but it is too late for it.
                            if (kept != null) return new[] { message };
                            kept = message;
                            message[1 + i % (message.Length - 1)] ^= (byte)(1 << i % 8);
                            return new[] { message };
                        case "twice": return new[] { message, message };
                        case "left out": return kept == null ? NothingFor(message) : new[] { message };
                        case "in another order": return kept == null ? NothingFor(message) : new[] { message, kept };
                        case "cut short": return new[] { message.Take(i * message.Length / 40).ToArray() };
                        default: return NothingFor(message);
                    }
                };
                guest.Send(Say("one"));
                guest.Send(Say("two"));
                if (how == "sent back") guestSide.Meddle = null;
                if (how == "sent back") hostSide.Meddle = _ => new[] { kept };
                if (how == "sent back") host.Send(Say("three"));
                (List<string> heardByHost, List<string> heardByGuest) = Listen(host, guest);
                Assert.IsFalse(host.IsOpen, $"{i}");
                CollectionAssert.IsSubsetOf(heardByHost, how == "twice" ? new[] { "one" } : Array.Empty<string>());
                Assert.IsEmpty(heardByGuest);
                Assert.IsFalse(host.IsWrong, "that is not a guess");

                byte[][] NothingFor(byte[] message)
                {
                    kept = message;
                    return Array.Empty<byte[]>();
                }
            }
        }

        [Test]
        public void ANoFromSomebodyElseIsNotBelievedOnceTheHostHasBeenHeard()
        {
            (SealedLink host, SealedLink guest, Tapped hostSide, _) = Pair();
            guest.Send(Say("hello"));
            Listen(host, guest);
            host.Send(Say("come in"));
            Listen(host, guest);
            hostSide.Send(new byte[] { 3, (byte)PartyEnd.Full });
            Listen(host, guest);
            Assert.AreEqual(PartyEnd.None, guest.Refusal);
            Assert.IsFalse(guest.IsOpen);
        }

        [Test]
        public void ANoThatMakesNoSenseIsALostLink()
        {
            foreach (byte[] no in new[] { new byte[] { 3 }, new byte[] { 3, 0 }, new byte[] { 3, 200 } })
            {
                (_, SealedLink guest, Tapped hostSide, _) = Pair();
                hostSide.Send(no);
                guest.TryReceive(out _);
                Assert.AreEqual(PartyEnd.None, guest.Refusal);
                Assert.IsFalse(guest.IsOpen);
            }
        }

        [Test]
        public void WhateverAnybodySendsNothingThrows()
        {
            var random = new Unity.Mathematics.Random(5);
            for (int i = 0; i < 300; i++)
            {
                (SealedLink host, SealedLink guest, Tapped hostSide, Tapped guestSide) = Pair();
                if (i % 3 == 0) guest.Send(Say("hello"));
                if (i % 2 == 0) Listen(host, guest);
                var rubbish = new byte[random.NextInt(0, 300)];
                for (int b = 0; b < rubbish.Length; b++) rubbish[b] = (byte)random.NextInt(b == 0 ? 6 : b == 1 ? 3 : 256);
                guestSide.Send(rubbish);
                hostSide.Send(rubbish);
                Assert.DoesNotThrow(() => Listen(host, guest));
                Assert.IsFalse(host.IsProven && i % 3 != 0);
                Assert.IsFalse(guest.IsProven);
            }
        }

        [Test]
        public void TheGameDoesNotWaitForTheSums()
        {
            var later = new Queue<Action>();
            SealedLink.Elsewhere = later.Enqueue;
            (SealedLink host, SealedLink guest, _, _) = Pair();
            guest.Send(Say("hello"));
            for (int sums = 0; sums < 3; sums++)
            {
                Assert.IsEmpty(Listen(host, guest).host);
                later.Dequeue()();
            }
            CollectionAssert.AreEqual(new[] { "hello" }, Listen(host, guest).host);
            Assert.IsEmpty(later, "one sum for the friend's number, one for the host's, and one for what they share");
        }
    }
}
