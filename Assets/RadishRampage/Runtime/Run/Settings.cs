using System.Collections.Generic;
using System.IO;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>What a player has chosen for this device, kept between runs.</summary>
    public sealed class Settings
    {
        private const byte Version = 1;
        private const byte NoLimit = 255;

        public Assists Assists;
        /// <summary>Which of the content's bunnies to play as.</summary>
        public int Bunny;
        /// <summary>Which of the content's maps to play on. Only the full game has more than one.</summary>
        public int Map;
        /// <summary>Buttons on the left, stick on the right.</summary>
        public bool LeftHanded;
        public int ButtonPercent = 100;
        /// <summary>For the noises. The music has its own.</summary>
        public int VolumePercent = 100;
        public int MusicPercent = 100;
        /// <summary>How far away the player likes the camera, in metres.</summary>
        public float CameraDistance = CameraOrbit.Usual;
        /// <summary>How fast a computer's mouse looks round. 100 is the usual speed.</summary>
        public int MousePercent = 100;
        /// <summary>Whether a grown-up lets friends in over the internet.</summary>
        public bool FarFriends;
        /// <summary>Null until the player changes something, so that a change to the game's data still reaches them.</summary>
        public TunnelRules? Tunnels;

        private static string FilePath => Path.Combine(SavedRun.Folder ?? Application.persistentDataPath, "settings.save");

        /// <summary>Returns the usual settings when none have been kept.</summary>
        public static Settings Load()
        {
            var settings = new Settings();
            if (!SaveFile.TryRead(FilePath, out byte[] data) || data[0] != Version) return settings;
            settings.Assists = (Assists)data[1];
            // The first settings files stop here.
            if (data.Length > 2) settings.Bunny = data[2];
            if (data.Length > 5)
            {
                settings.LeftHanded = data[3] != 0;
                settings.ButtonPercent = data[4];
                settings.VolumePercent = data[5];
            }
            // A length of 0 means that the player has not changed the tunnels.
            if (data.Length > 8 && data[8] > 0)
                settings.Tunnels = new TunnelRules { After = (TunnelEnd)data[6], MostInARun = data[7] == NoLimit ? TunnelRules.NoLimit : data[7], LengthPercent = data[8] };
            if (data.Length > 9) settings.Map = data[9];
            if (data.Length > 10) settings.CameraDistance = CameraOrbit.Allowed(data[10] / 10f);
            if (data.Length > 11) settings.MusicPercent = data[11];
            if (data.Length > 12) settings.FarFriends = data[12] != 0;
            if (data.Length > 13) settings.MousePercent = data[13];
            return settings;
        }

        public void Save()
        {
            var data = new List<byte> { Version, (byte)Assists, (byte)Bunny, (byte)(LeftHanded ? 1 : 0), (byte)ButtonPercent, (byte)VolumePercent };
            TunnelRules rules = Tunnels ?? default;
            data.AddRange(new[] { (byte)rules.After, rules.MostInARun < 0 ? NoLimit : (byte)rules.MostInARun, (byte)rules.LengthPercent, (byte)Map, (byte)math.round(CameraDistance * 10f), (byte)MusicPercent, (byte)(FarFriends ? 1 : 0), (byte)MousePercent });
            SavedRun.TryWrite(FilePath, data.ToArray());
        }
    }
}
