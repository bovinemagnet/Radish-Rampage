using System;
using System.Security.Cryptography;

namespace RadishRampage
{
    /// <summary>
    /// Scrambles and seals the messages that go one way, or opens them at the other end. Both ends count, so a message
    /// that is changed, left out, sent twice or out of its turn does not open.
    /// </summary>
    internal sealed class Seal
    {
        // Also what the scrambled part of a message always comes in.
        private const int IvBytes = 16;
        private const int MarkBytes = 32;

        private readonly byte[] _cipherKey;
        private readonly byte[] _sealKey;
        private ulong _count;

        public Seal(byte[] cipherKey, byte[] sealKey) => (_cipherKey, _sealKey) = (cipherKey, sealKey);

        /// <param name="first">A byte to put in front, for whoever has to know what this is.</param>
        public byte[] Close(byte first, byte[] message)
        {
            using Aes cipher = Aes.Create();
            cipher.Key = _cipherKey;
            cipher.GenerateIV();
            using ICryptoTransform scramble = cipher.CreateEncryptor();
            byte[] body = scramble.TransformFinalBlock(message, 0, message.Length);
            var whole = new byte[1 + IvBytes + body.Length + MarkBytes];
            whole[0] = first;
            cipher.IV.CopyTo(whole, 1);
            body.CopyTo(whole, 1 + IvBytes);
            Mark(whole).CopyTo(whole, whole.Length - MarkBytes);
            return whole;
        }

        /// <summary>
        /// False if it does not come from the other end, or not now, or if it is crooked. It never throws: somebody who can
        /// tell a no from a mishap can tell the right words from wrong ones.
        /// </summary>
        public bool TryOpen(byte[] whole, out byte[] message)
        {
            message = null;
            int bytes = whole.Length - 1 - IvBytes - MarkBytes;
            if (bytes <= 0 || bytes % IvBytes != 0 || !CryptographicOperations.FixedTimeEquals(Mark(whole), whole.AsSpan(whole.Length - MarkBytes))) return false;
            using Aes cipher = Aes.Create();
            cipher.Key = _cipherKey;
            cipher.IV = whole.AsSpan(1, IvBytes).ToArray();
            using ICryptoTransform unscramble = cipher.CreateDecryptor();
            try
            {
                message = unscramble.TransformFinalBlock(whole, 1 + IvBytes, bytes);
                return true;
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

        /// <summary>Over the count and everything but the mark itself.</summary>
        private byte[] Mark(byte[] whole)
        {
            using var mark = new HMACSHA256(_sealKey);
            byte[] count = BitConverter.GetBytes(_count++);
            mark.TransformBlock(count, 0, count.Length, null, 0);
            mark.TransformFinalBlock(whole, 0, whole.Length - MarkBytes);
            return mark.Hash;
        }
    }
}
