using NUnit.Framework;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class HopTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void ARunIsAboutThreeHopsASecondEachWithALanding()
        {
            var hop = new Hop();
            int landings = 0;
            float highest = 0f;
            for (int i = 0; i < 600; i++)
            {
                if (hop.Step(true, 7f, Dt)) landings++;
                highest = Mathf.Max(highest, hop.Lift);
                Assert.GreaterOrEqual(hop.Lift, 0f);
            }
            Assert.That(landings, Is.InRange(25, 40));
            Assert.That(highest, Is.InRange(0.25f, 0.6f));
        }

        [Test]
        public void SheLeavesTheGroundNoseUpAndComesDownNoseFirst()
        {
            var hop = new Hop();
            for (int i = 0; i < 60; i++) hop.Step(true, 7f, Dt);
            for (int i = 0; i < 60; i++)
            {
                hop.Step(true, 7f, Dt);
                if (hop.Lift < 0.05f || Mathf.Abs(hop.Climb) < 1f) continue;
                Assert.AreEqual(-Mathf.Sign(hop.Climb), Mathf.Sign(hop.Pitch));
            }
        }

        [Test]
        public void NothingJumpsFromOneFrameToTheNext()
        {
            var hop = new Hop();
            float lift = 0f, pitch = 0f, stretch = 0f;
            for (int i = 0; i < 400; i++)
            {
                // Runs, stops in the middle of a hop, and sets off again.
                hop.Step(i % 97 < 70, i % 97 < 70 ? 7f : 0f, Dt);
                Assert.Less(Mathf.Abs(hop.Lift - lift), 0.12f);
                Assert.Less(Mathf.Abs(hop.Pitch - pitch), 7f);
                Assert.Less(Mathf.Abs(hop.Stretch - stretch), 0.08f);
                (lift, pitch, stretch) = (hop.Lift, hop.Pitch, hop.Stretch);
            }
        }

        [Test]
        public void SheStandsStillSoonAfterSheStops()
        {
            var hop = new Hop();
            for (int i = 0; i < 100; i++) hop.Step(true, 7f, Dt);
            for (int i = 0; i < 20; i++) hop.Step(false, 0f, Dt);
            Assert.AreEqual(0f, hop.Lift);
            Assert.AreEqual(0f, hop.Pitch);
            Assert.AreEqual(0f, hop.Stretch);
        }
    }
}
