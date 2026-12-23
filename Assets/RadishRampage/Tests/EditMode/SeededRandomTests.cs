using System;
using NUnit.Framework;
using RadishRampage.Rules;

namespace RadishRampage.Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void MatchesPublishedPcg32Vectors()
        {
            // First six outputs of the reference pcg32 demo, seeded with 42 on stream 54.
            uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
            var random = new SeededRandom(42, 54);

            foreach (uint value in expected) Assert.AreEqual(value, random.NextUInt());
        }

        [Test]
        public void StreamsOfOneSeedDiffer()
        {
            var map = new SeededRandom(7, 1);
            var upgrades = new SeededRandom(7, 2);

            Assert.AreNotEqual(map.NextUInt(), upgrades.NextUInt());
        }

        [Test]
        public void NextIntStaysInRangeAndReachesEveryValue()
        {
            var random = new SeededRandom(1, 1);
            var seen = new int[6];

            for (int i = 0; i < 6000; i++) seen[random.NextInt(6)]++;

            foreach (int count in seen) Assert.That(count, Is.InRange(850, 1150));
        }

        [Test]
        public void NextIntRejectsAnEmptyRange()
        {
            var random = new SeededRandom(1, 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(0));
        }
    }
}
