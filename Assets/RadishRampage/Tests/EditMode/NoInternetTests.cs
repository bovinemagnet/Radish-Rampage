using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;

namespace RadishRampage.Tests
{
    public class NoInternetTests
    {
        [Test]
        public void TheAppNeverAsksForTheInternetAndKeepsEverythingElse()
        {
            XNamespace android = "http://schemas.android.com/apk/res/android", tools = "http://schemas.android.com/tools";
            XDocument manifest = XDocument.Parse(@"<manifest xmlns:android=""http://schemas.android.com/apk/res/android"">
                <uses-permission android:name=""android.permission.INTERNET"" />
                <uses-permission android:name=""android.permission.VIBRATE"" />
                <application />
            </manifest>");

            NoInternet.Refuse(manifest);

            var asked = manifest.Root.Elements("uses-permission").ToDictionary(e => (string)e.Attribute(android + "name"), e => (string)e.Attribute(tools + "node"));
            Assert.AreEqual("remove", asked["android.permission.INTERNET"], "a package may ask for it too, and is refused as well");
            Assert.IsNull(asked["android.permission.VIBRATE"]);
            Assert.AreEqual(1, manifest.Root.Elements("application").Count());
        }

        [Test]
        public void OnlyABuildForFriendsMayAskForIt()
        {
            Assert.IsFalse(NoInternet.FriendsMayPlay, "every other build refuses it");
            XNamespace android = "http://schemas.android.com/apk/res/android", tools = "http://schemas.android.com/tools";
            XDocument manifest = XDocument.Parse(@"<manifest xmlns:android=""http://schemas.android.com/apk/res/android""><application /></manifest>");
            NoInternet.Refuse(manifest);
            NoInternet.Allow(manifest);
            XElement asked = manifest.Root.Elements("uses-permission").Single();
            Assert.AreEqual("android.permission.INTERNET", (string)asked.Attribute(android + "name"));
            Assert.IsNull(asked.Attribute(tools + "node"));
        }
    }
}
