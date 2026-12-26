using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RadishRampage.Rules;

namespace RadishRampage.Tests
{
    public class GameKeyTests
    {
        [Test]
        public void EveryPhoneHasManyKeysOfItsOwnAndEachLeadsBack()
        {
            var seen = new HashSet<ulong>();
            for (int ending = 0; ending < 256; ending++)
                for (int its = 0; its < GameKey.Locks; its++)
                {
                    ulong key = GameKey.ForHost((byte)ending, its);
                    Assert.IsTrue(FamilySeed.Is(key), "it can be said in four words");
                    Assert.IsTrue(seen.Add(key));
                    Assert.AreEqual(ending, (int)GameKey.HostOf(key));
                }
            Assert.AreEqual(160000, seen.Count, "none is wasted");
        }

        [Test]
        public void KeysThatAreNearlyTheSameLookNothingAlike()
        {
            string[] one = Words(20, 7);
            foreach (string[] other in new[] { Words(21, 7), Words(20, 8) })
                Assert.Less(one.Zip(other, (a, b) => a == b ? 1 : 0).Sum(), 2);

            static string[] Words(byte ending, int its) => FamilySeed.Say(GameKey.ForHost(ending, its)).Split(' ');
        }
    }
}
