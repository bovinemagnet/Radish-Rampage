using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using RadishRampage.Rules;

namespace RadishRampage.Tests
{
    /// <summary>A stranger with a program of her own, who does everything right but the last step.</summary>
    internal static class Crooked
    {
        private const int IvBytes = 16;

        /// <summary>Knocks, and then sends something with the right seal on it and so many bytes of nonsense inside.</summary>
        /// <param name="wait">Gives the host time to answer.</param>
        public static void Knock(ILink link, ulong words, string version, int bytes, Action wait)
        {
            WordLock mine = WordLock.WithNewSecret(words);
            using var knock = new MemoryStream();
            using var to = new BinaryWriter(knock);
            to.Write((byte)1);
            to.Write((byte)1);
            to.Write(version);
            to.Write(mine.Public);
            to.Flush();
            link.Send(knock.ToArray());
            wait();
            Assert.IsTrue(link.TryReceive(out byte[] answer), "the host's number");
            WordLockKeys keys = mine.Meet(answer.Skip(1).ToArray(), false);

            var message = new byte[1 + IvBytes + bytes];
            message[0] = 4;
            using var mark = new HMACSHA256(keys.GuestSeal);
            link.Send(message.Concat(mark.ComputeHash(BitConverter.GetBytes(0UL).Concat(message).ToArray())).ToArray());
        }
    }
}
