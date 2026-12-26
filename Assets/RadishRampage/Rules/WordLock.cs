using System;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace RadishRampage.Rules
{
    /// <summary>What two phones with the same words both know, and nobody else: two keys for each direction.</summary>
    public sealed class WordLockKeys
    {
        public byte[] HostCipher, HostSeal, GuestCipher, GuestSeal;
    }

    /// <summary>
    /// One phone's side of one call, in which a few words are turned into keys that nobody can guess. The words are far
    /// too few to be a password by themselves: whoever listens in could try all of them. Here every guess takes a new
    /// call. It is the exchange that is known as SPEKE or CPace. See docs/design/playing-together.md.
    /// </summary>
    public sealed class WordLock
    {
        public const int SecretBytes = 32;
        public const int PublicBytes = 256;

        /// <summary>Group 14 of RFC 3526. Half of one less than it is a prime too.</summary>
        public static readonly BigInteger Prime = BigInteger.Parse("0" +
            "FFFFFFFFFFFFFFFFC90FDAA22168C234C4C6628B80DC1CD129024E088A67CC74020BBEA63B139B22514A08798E3404DDEF9519B3CD3A431B302B0A6DF25F1437" +
            "4FE1356D6D51C245E485B576625E7EC6F44C42E9A637ED6B0BFF5CB6F406B7EDEE386BFB5A899FA5AE9F24117C4B1FE649286651ECE45B3DC2007CB8A163BF05" +
            "98DA48361C55D39A69163FA8FD24CF5F83655D23DCA3AD961C62F356208552BB9ED529077096966D670C354E4ABC9804F1746C08CA18217C32905E462E36CE3B" +
            "E39E772C180E86039B2783A2EC07A28FB5C55DF06F4C52C9DE2BCBF6955817183995497CEA956AE515D2261898FA051015728E5A8AACAA68FFFFFFFFFFFFFFFF",
            System.Globalization.NumberStyles.HexNumber);

        private static readonly byte[] ForTheBase = Encoding.ASCII.GetBytes("Radish Rampage words"), ForTheKeys = Encoding.ASCII.GetBytes("Radish Rampage keys");

        private readonly byte[] _words;
        private readonly BigInteger _power;

        /// <param name="words">See <see cref="GameKey"/>.</param>
        /// <param name="secret">By chance, for this one call.</param>
        public WordLock(ulong words, byte[] secret)
        {
            _words = Enumerable.Range(0, sizeof(ulong)).Select(i => (byte)(words >> 8 * i)).ToArray();
            // It is even, so that whatever the other side sends, only its square counts. That leaves no small groups to be led into.
            _power = 2 * (Number(secret) + 1);
            Public = Bytes(BigInteger.ModPow(Base(), _power, Prime));
        }

        public static WordLock WithNewSecret(ulong words)
        {
            var secret = new byte[SecretBytes];
            RandomNumberGenerator.Fill(secret);
            return new WordLock(words, secret);
        }

        /// <summary>For the other side, and for anybody who listens.</summary>
        public byte[] Public { get; }

        /// <param name="theirs">The other side's <see cref="Public"/>.</param>
        /// <returns>The same on both sides if both know the same words, or null for a number that nobody honest sends.</returns>
        public WordLockKeys Meet(byte[] theirs, bool asHost)
        {
            if (theirs.Length != PublicBytes || theirs.SequenceEqual(Public)) return null;
            BigInteger number = Number(theirs);
            if (number < 2 || number > Prime - 2) return null;
            byte[] shared = Bytes(BigInteger.ModPow(number, _power, Prime));
            byte[] root = Digest(ForTheKeys, shared.Concat(asHost ? Public : theirs).Concat(asHost ? theirs : Public).Concat(_words).ToArray());
            return new WordLockKeys { HostCipher = Digest(root, 0), HostSeal = Digest(root, 1), GuestCipher = Digest(root, 2), GuestSeal = Digest(root, 3) };
        }

        /// <summary>A number that is made from the words, and that nobody knows any more about.</summary>
        private BigInteger Base()
        {
            using SHA512 digest = SHA512.Create();
            return Number(Enumerable.Range(0, 5).SelectMany(i => digest.ComputeHash(ForTheBase.Append((byte)i).Concat(_words).ToArray())).ToArray()) % Prime;
        }

        private static byte[] Digest(byte[] key, params byte[] message)
        {
            using var digest = new HMACSHA256(key);
            return digest.ComputeHash(message);
        }

        private static BigInteger Number(byte[] bytes) => new BigInteger(bytes, true, true);

        private static byte[] Bytes(BigInteger number)
        {
            byte[] bytes = number.ToByteArray(true, true), whole = new byte[PublicBytes];
            bytes.CopyTo(whole, whole.Length - bytes.Length);
            return whole;
        }
    }
}
