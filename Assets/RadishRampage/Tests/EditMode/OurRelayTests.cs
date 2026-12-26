using System.IO;
using NUnit.Framework;
using RadishRampage.EditorTools;
using UnityEditor.Build;

namespace RadishRampage.Tests
{
    public class OurRelayTests
    {
        private string _file;

        [SetUp]
        public void SetUp()
        {
            _file = Path.GetTempFileName();
            Assert.IsFalse(File.Exists(OurRelayFile.Copy), "no build is going on");
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(_file);
            OurRelayFile.TakeOut();
        }

        [Test]
        public void TheAddressIsInABuildOnlyWhileItIsMade()
        {
            File.WriteAllText(_file, "relay.example.org:9\n");
            OurRelayFile.BringIn(_file);
            Relay found = OurRelay.InBuild();
            Assert.AreEqual(("relay.example.org", 9), (found.Host, found.Port));
            OurRelayFile.TakeOut();
            Assert.IsNull(OurRelay.InBuild());
            Assert.IsFalse(File.Exists(OurRelayFile.Copy) || File.Exists(OurRelayFile.Copy + ".meta"));
        }

        [Test]
        public void ABuildWithoutAnAddressKnowsNone()
        {
            File.WriteAllText(_file, "relay.example.org");
            OurRelayFile.BringIn(_file);
            OurRelayFile.BringIn(_file + ".nowhere");
            Assert.IsNull(OurRelay.InBuild(), "nor one from the last time");
        }

        [Test]
        public void ANonsenseAddressStopsTheBuild()
        {
            File.WriteAllText(_file, "https://relay.example.org/");
            Assert.Throws<BuildFailedException>(() => OurRelayFile.BringIn(_file));
            Assert.IsNull(OurRelay.InBuild());
        }
    }
}
