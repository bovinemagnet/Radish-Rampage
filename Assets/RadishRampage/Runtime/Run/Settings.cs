using System.IO;
using RadishRampage.Rules;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>What a player has chosen for this device, kept between runs.</summary>
    public sealed class Settings
    {
        private const byte Version = 1;

        public Assists Assists;
        /// <summary>Which of the content's bunnies to play as.</summary>
        public int Bunny;

        private static string FilePath => Path.Combine(SavedRun.Folder ?? Application.persistentDataPath, "settings.save");

        /// <summary>Returns the usual settings when none have been kept.</summary>
        public static Settings Load()
        {
            var settings = new Settings();
            if (!SaveFile.TryRead(FilePath, out byte[] data) || data[0] != Version) return settings;
            settings.Assists = (Assists)data[1];
            // The first settings files stop here.
            if (data.Length > 2) settings.Bunny = data[2];
            return settings;
        }

        public void Save() => SavedRun.TryWrite(FilePath, new[] { Version, (byte)Assists, (byte)Bunny });
    }
}
