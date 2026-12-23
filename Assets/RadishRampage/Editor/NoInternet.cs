using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

namespace RadishRampage.EditorTools
{
    /// <summary>
    /// Unity asks Android for the internet in every app. This takes it out again, so that the phone itself stops the
    /// game from sending anything to anybody. The store needs no such permission: its own app does the talking.
    /// </summary>
    public sealed class NoInternet : IPostGenerateGradleAndroidProject
    {
        private const string Permission = "android.permission.INTERNET";
        private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";
        private static readonly XNamespace Tools = "http://schemas.android.com/tools";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            XDocument manifest = XDocument.Load(file);
            Refuse(manifest);
            manifest.Save(file);
        }

        /// <summary>Drops the request, and any that a package makes later in the build.</summary>
        public static void Refuse(XDocument manifest)
        {
            manifest.Root.Elements("uses-permission").Where(asked => (string)asked.Attribute(Android + "name") == Permission).Remove();
            manifest.Root.AddFirst(new XElement("uses-permission", new XAttribute(Android + "name", Permission), new XAttribute(Tools + "node", "remove")));
        }
    }
}
