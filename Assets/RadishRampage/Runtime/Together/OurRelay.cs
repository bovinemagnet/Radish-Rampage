using UnityEngine;
#if UNITY_EDITOR
using System.IO;
#endif

namespace RadishRampage
{
    /// <summary>
    /// Where the relay of this family is. It is written in a file beside the project that is not in the repository, and
    /// only a build in which friends can play takes it along.
    /// </summary>
    public static class OurRelay
    {
        /// <summary>One line, for <see cref="Relay.Read"/>.</summary>
        public const string FileName = "relay.txt";

        /// <summary>Null when there is none. Then the game never looks past the network at home, and does not mention it.</summary>
        public static Relay Address = Find();

        /// <summary>The one that a build has taken along, or null.</summary>
        public static Relay InBuild() => Resources.Load<TextAsset>("relay") is TextAsset text ? Relay.Read(text.text) : null;

        private static Relay Find()
        {
            if (!TogetherBuild.Is) return null;
#if UNITY_EDITOR
            return File.Exists(FileName) ? Relay.Read(File.ReadAllText(FileName)) : null;
#else
            return InBuild();
#endif
        }
    }
}
