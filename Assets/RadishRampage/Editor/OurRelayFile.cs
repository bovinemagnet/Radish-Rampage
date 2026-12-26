using System.IO;
using UnityEditor;
using UnityEditor.Build;

namespace RadishRampage.EditorTools
{
    /// <summary>Lends the address of the family's relay to a build. This repository is public, so it never stays.</summary>
    public static class OurRelayFile
    {
        public const string Copy = "Assets/RadishRampage/Resources/relay.txt";

        public static void BringIn(string from = OurRelay.FileName)
        {
            TakeOut();
            if (!File.Exists(from)) return;
            string text = File.ReadAllText(from);
            if (Relay.Read(text) == null) throw new BuildFailedException($"{from} should hold one line: the name or address of the relay, and a port behind a colon if it is not {Relay.UsualPort}.");
            File.WriteAllText(Copy, text);
            AssetDatabase.ImportAsset(Copy);
        }

        public static void TakeOut()
        {
            if (File.Exists(Copy)) AssetDatabase.DeleteAsset(Copy);
        }
    }
}
