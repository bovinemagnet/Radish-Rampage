using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using NUnit.Framework;
using RadishRampage.Rules;

namespace RadishRampage.Tests
{
    public class WordLockTests
    {
        private static byte[] From(int first) => Enumerable.Range(first, WordLock.SecretBytes).Select(i => (byte)i).ToArray();

        private static string Hex(byte[] bytes) => string.Concat(bytes.Select(b => b.ToString("x2")));

        private static string Digest(byte[] bytes)
        {
            using var digest = SHA256.Create();
            return Hex(digest.ComputeHash(bytes));
        }

        /// <summary>The numbers come from another version of the same sums, written in Python from the RFC's own formula.</summary>
        [Test]
        public void TheSumsAreRight()
        {
            var host = new WordLock(4711, From(0));
            var guest = new WordLock(4711, From(100));
            Assert.AreEqual("f8ba0ac76240a2fece467268f2d954f3fb57c46c25bb8539dec26d8f8f07a03e", Digest(host.Public));
            Assert.AreEqual("7c95e7774b06a2947f44442f16dad707a8b178f59f669de149a7e3f2b0c1f22e", Digest(guest.Public));
            string[] keys =
            {
                "91537660e3db6389bfabff30cd61ff541c0e17f05e58c1d1ed29f820fdf239c2",
                "e0643e9ca3e056bb2c8d94e1067935c9266631bcfeb49ab47616e0565c0e5c3d",
                "a275f3f7398328c3c20cdde9741ebc7958575ad0f25f79d5fb2529cc53283171",
                "4c07df67a4bb9e55f190546777988f96321ca5a656aa07e3936f61cb9efb82e1"
            };
            foreach (WordLockKeys made in new[] { host.Meet(guest.Public, true), guest.Meet(host.Public, false) })
                CollectionAssert.AreEqual(keys, new[] { made.HostCipher, made.HostSeal, made.GuestCipher, made.GuestSeal }.Select(Hex));
        }

        [Test]
        public void OnlyTheSameWordsMakeTheSameKeys()
        {
            WordLock host = WordLock.WithNewSecret(4711), right = WordLock.WithNewSecret(4711), wrong = WordLock.WithNewSecret(4712);
            Assert.AreEqual(Hex(host.Meet(right.Public, true).GuestSeal), Hex(right.Meet(host.Public, false).GuestSeal));
            Assert.AreNotEqual(Hex(host.Meet(wrong.Public, true).GuestSeal), Hex(wrong.Meet(host.Public, false).GuestSeal));
        }

        [Test]
        public void SendingBackWhatWasSentGetsNowhere()
        {
            WordLock host = WordLock.WithNewSecret(4711);
            Assert.IsNull(host.Meet(host.Public, true));
        }

        [Test]
        public void EveryCallHasItsOwnKeys()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < 8; i++)
            {
                WordLock host = WordLock.WithNewSecret(7), guest = WordLock.WithNewSecret(7);
                WordLockKeys keys = host.Meet(guest.Public, true);
                foreach (byte[] key in new[] { keys.HostCipher, keys.HostSeal, keys.GuestCipher, keys.GuestSeal, host.Public, guest.Public }) Assert.IsTrue(seen.Add(Hex(key)));
            }
        }

        /// <summary>With any of these a stranger would know what comes out of the sum, without the words.</summary>
        [Test]
        public void NumbersThatWouldGiveTheSecretAwayAreRefused()
        {
            BigInteger prime = WordLock.Prime;
            foreach (BigInteger bad in new[] { BigInteger.Zero, BigInteger.One, prime - 1, prime, prime + 1, (BigInteger.One << 2048) - 1 })
            {
                byte[] bytes = bad.ToByteArray(true, true), sent = new byte[WordLock.PublicBytes];
                bytes.CopyTo(sent, sent.Length - bytes.Length);
                Assert.IsNull(WordLock.WithNewSecret(4711).Meet(sent, true), $"{bad}");
            }
            foreach (int length in new[] { 0, 1, WordLock.PublicBytes - 1, WordLock.PublicBytes + 1 }) Assert.IsNull(WordLock.WithNewSecret(4711).Meet(Enumerable.Repeat((byte)9, length).ToArray(), true));
        }

        [Test]
        public void ItDoesNotTakeLong()
        {
            WordLock.WithNewSecret(1).Meet(WordLock.WithNewSecret(1).Public, true);
            byte[] other = WordLock.WithNewSecret(4711).Public;
            var clock = Stopwatch.StartNew();
            const int times = 20;
            for (int i = 0; i < times; i++) WordLock.WithNewSecret(4711).Meet(other, true);
            double each = clock.Elapsed.TotalMilliseconds / times;
            TestContext.WriteLine($"{each:0.0} ms for one side of one call");
            Assert.Less(each, 250.0);
        }
    }
}
