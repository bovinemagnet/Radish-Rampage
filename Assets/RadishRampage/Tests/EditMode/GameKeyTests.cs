using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RadishRampage.Rules;

namespace RadishRampage.Tests
{
    public class GameKeyTests
    {
        [Test]
        public void EveryPhoneOnANetworkHasItsOwnKeyAndTheKeyLeadsBack()
        {
            var seen = new HashSet<ulong>();
            for (int third = 0; third < 256; third++)
                for (int fourth = 0; fourth < 256; fourth++)
                {
                    ulong key = GameKey.ForHost((byte)third, (byte)fourth);
                    Assert.IsTrue(FamilySeed.Is(key), "it can be said in four words");
                    Assert.IsTrue(seen.Add(key));
                    Assert.IsTrue(GameKey.TryReadHost(key, out byte a, out byte b));
                    Assert.AreEqual((third, fourth), ((int)a, (int)b));
                }
        }

        [Test]
        public void AKeyThatNoPhoneHasIsNoticed()
        {
            int wrong = Enumerable.Range(0, 160000).Count(key => !GameKey.TryReadHost((ulong)key, out _, out _));
            Assert.AreEqual(160000 - 65536, wrong);
            Assert.IsFalse(GameKey.TryReadHost(160000, out _, out _));
        }

        [Test]
        public void PhonesNextToEachOtherHaveKeysThatLookNothingAlike()
        {
            string[] one = FamilySeed.Say(GameKey.ForHost(1, 20)).Split(' '), two = FamilySeed.Say(GameKey.ForHost(1, 21)).Split(' ');
            Assert.Less(one.Zip(two, (a, b) => a == b ? 1 : 0).Sum(), 2);
        }
    }
}
