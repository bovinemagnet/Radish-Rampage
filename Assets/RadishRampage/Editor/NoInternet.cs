using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

namespace RadishRampage.EditorTools
{
    /// <summary>
    /// Unity asks Android for the internet in every app. This takes it out again, so that the phone itself stops the
    /// game from sending anything to anybody. The store needs no such permission: its own app does the talking.
    /// Android wants it for two phones on one Wi-Fi network too, so only a build in which friends can play asks for it.
    /// </summary>
    public sealed class NoInternet : IPostGenerateGradleAndroidProject
    {
        private const string Permission = "android.permission.INTERNET";
        private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";
        private static readonly XNamespace Tools = "http://schemas.android.com/tools";

        /// <summary>Set for one build at a time.</summary>
        public static bool FriendsMayPlay { get; internal set; }

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            XDocument manifest = XDocument.Load(file);
            if (FriendsMayPlay) Allow(manifest);
            else Refuse(manifest);
            manifest.Save(file);
        }

        /// <summary>Drops the request, and any that a package makes later in the build.</summary>
        public static void Refuse(XDocument manifest)
        {
            Allow(manifest);
            manifest.Root.Element("uses-permission").Add(new XAttribute(Tools + "node", "remove"));
        }

        /// <summary>Asks for it once, whatever Unity thinks.</summary>
        public static void Allow(XDocument manifest)
        {
            manifest.Root.Elements("uses-permission").Where(asked => (string)asked.Attribute(Android + "name") == Permission).Remove();
            manifest.Root.AddFirst(new XElement("uses-permission", new XAttribute(Android + "name", Permission)));
        }
    }
}
