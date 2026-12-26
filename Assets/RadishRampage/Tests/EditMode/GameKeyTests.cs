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
        public void KeysOverTheInternetAreSixWordsAndLeadBack()
        {
            var seen = new HashSet<string>();
            var random = new SeededRandom(3, 0);
            for (int i = 0; i < 2000; i++)
            {
                int room = random.NextInt(GameKey.Rooms), its = random.NextInt(GameKey.FarLocks);
                ulong key = GameKey.ForRoom(room, its);
                string[] words = GameKey.Say(key).Split(' ');
                Assert.AreEqual(6, words.Length);
                Assert.AreEqual(key, GameKey.From(words.Select(word => System.Array.IndexOf(FamilySeed.Words, word)).ToArray()));
                Assert.IsTrue(GameKey.IsFar(key));
                Assert.AreEqual(room, GameKey.RoomOf(key));
                seen.Add(GameKey.Say(key));
            }
            Assert.Greater(seen.Count, 1990);
            Assert.AreEqual(400, GameKey.Rooms);
            Assert.AreEqual(160000, GameKey.FarLocks);
            Assert.AreEqual("Acorn Acorn Acorn Acorn Acorn Acorn", GameKey.Say(GameKey.ForRoom(0, 0)));
            Assert.AreEqual("Umbrella Umbrella Umbrella Umbrella Umbrella Umbrella", GameKey.Say(GameKey.ForRoom(399, 159999)));
            Assert.AreEqual(GameKey.RoomOf(GameKey.ForRoom(21, 5)), GameKey.RoomOf(GameKey.ForRoom(21, 159999)), "the first two words are the room");
            Assert.AreEqual("Biscuit Biscuit", string.Join(" ", GameKey.Say(GameKey.ForRoom(21, 77)).Split(' ').Take(2)));
        }

        [Test]
        public void FourWordsStayOnTheNetworkAtHome()
        {
            ulong key = GameKey.ForHost(23, 400);
            Assert.IsFalse(GameKey.IsFar(key));
            Assert.AreEqual(FamilySeed.Say(key), GameKey.Say(key));
            Assert.AreEqual(key, GameKey.From(GameKey.Say(key).Split(' ').Select(word => System.Array.IndexOf(FamilySeed.Words, word)).ToArray()));
            Assert.AreEqual(10, GameKey.Tries(key));
            Assert.AreEqual(100, GameKey.Tries(GameKey.ForRoom(0, 0)));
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
