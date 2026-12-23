using System;
using System.IO;

namespace RadishRampage.Rules
{
    /// <summary>
    /// A file that a crash cannot spoil. Each write goes to a second file that takes the place of the first
    /// in one move, and a checksum at the end shows up anything damaged.
    /// </summary>
    public static class SaveFile
    {
        private const int HashBytes = sizeof(ulong);

        public static void Write(string path, byte[] data)
        {
            string fresh = path + ".new";
            using (var stream = new FileStream(fresh, FileMode.Create))
            {
                stream.Write(data, 0, data.Length);
                stream.Write(BitConverter.GetBytes(Hash(data, data.Length)), 0, HashBytes);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(fresh, path, null);
            else File.Move(fresh, path);
        }

        /// <summary>Returns false when there is no file, or it is damaged.</summary>
        public static bool TryRead(string path, out byte[] data)
        {
            data = null;
            if (!File.Exists(path)) return false;
            byte[] all = File.ReadAllBytes(path);
            int length = all.Length - HashBytes;
            if (length < 0 || BitConverter.ToUInt64(all, length) != Hash(all, length)) return false;
            data = new byte[length];
            Array.Copy(all, data, length);
            return true;
        }

        public static void Delete(string path)
        {
            File.Delete(path);
            File.Delete(path + ".new");
        }

        private static ulong Hash(byte[] data, int length)
        {
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < length; i++) hash = unchecked((hash ^ data[i]) * 1099511628211UL);
            return hash;
        }
    }
}
