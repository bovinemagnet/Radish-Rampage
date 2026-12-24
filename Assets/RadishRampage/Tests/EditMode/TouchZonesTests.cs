using NUnit.Framework;
using Unity.Mathematics;

namespace RadishRampage.Tests
{
    public class TouchZonesTests
    {
        private static readonly float2 Screen = new float2(1480f, 720f);

        private static TouchZones Zones() => new TouchZones
        {
            ScreenSize = Screen,
            StickRadius = 100f,
            ButtonCentre = new float2(1300f, 150f),
            ButtonRadius = 90f
        };

        [Test]
        public void StickAppearsWhereTheLeftThumbLands()
        {
            TouchZones zones = Zones();
            zones.Began(1, new float2(300f, 200f));
            Assert.AreEqual(float2.zero, zones.Stick);
            Assert.IsTrue(zones.StickActive);

            zones.Moved(1, new float2(350f, 200f));
            Assert.AreEqual(0.5f, zones.Stick.x, 1e-3f);

            zones.Ended(1);
            Assert.AreEqual(float2.zero, zones.Stick);
            Assert.IsFalse(zones.StickActive);
        }

        [Test]
        public void LeftHandersSteerWithTheRightThumb()
        {
            TouchZones zones = Zones();
            zones.StickOnRight = true;
            zones.ButtonCentre.x = 180f;
            zones.Began(1, new float2(1200f, 200f));
            Assert.IsTrue(zones.StickActive);
            zones.Began(2, new float2(180f, 150f));
            Assert.IsTrue(zones.ButtonHeld);
            zones.Began(3, new float2(400f, 500f));
            zones.Moved(3, new float2(420f, 500f));
            Assert.AreEqual(20f, zones.TakeLook().x, 1e-3f);
        }

        [Test]
        public void TwoFingersOnTheCameraSidePinchAndDoNotTurn()
        {
            TouchZones zones = Zones();
            zones.Began(1, new float2(300f, 200f));
            zones.Began(2, new float2(900f, 500f));
            zones.Began(3, new float2(1000f, 500f));
            Assert.AreEqual(1f, zones.TakePinch(), 1e-3f, "nothing has moved yet");

            zones.Moved(2, new float2(850f, 500f));
            zones.Moved(3, new float2(1050f, 500f));
            Assert.AreEqual(2f, zones.TakePinch(), 1e-3f, "twice as far apart");
            Assert.AreEqual(1f, zones.TakePinch(), 1e-3f, "and only told once");
            Assert.AreEqual(float2.zero, zones.TakeLook(), "a pinch does not turn the camera");
            Assert.AreEqual(float2.zero, zones.Stick, "or steer");
        }

        [Test]
        public void TheFingerLeftAfterAPinchTurnsTheCameraWithoutAJump([Values(2, 3)] int lifted)
        {
            TouchZones zones = Zones();
            zones.Began(2, new float2(900f, 500f));
            zones.Began(3, new float2(1000f, 500f));
            zones.Moved(2, new float2(850f, 500f));
            zones.Moved(3, new float2(1050f, 500f));
            zones.Ended(lifted);
            zones.TakePinch();

            int left = lifted == 2 ? 3 : 2;
            zones.Moved(left, new float2((left == 2 ? 850f : 1050f) + 10f, 500f));
            Assert.AreEqual(10f, zones.TakeLook().x, 1e-3f);
            Assert.AreEqual(1f, zones.TakePinch(), 1e-3f);
        }

        [Test]
        public void TheSteeringThumbIsNeverHalfOfAPinch()
        {
            TouchZones zones = Zones();
            zones.Began(1, new float2(300f, 200f));
            zones.Began(2, new float2(900f, 500f));
            zones.Moved(1, new float2(200f, 200f));
            zones.Moved(2, new float2(1000f, 500f));
            Assert.AreEqual(1f, zones.TakePinch(), 1e-3f);
            Assert.AreEqual(100f, zones.TakeLook().x, 1e-3f);
        }

        [Test]
        public void StickNeverExceedsOneAndFollowsAFarThumb()
        {
            TouchZones zones = Zones();
            zones.Began(1, new float2(300f, 200f));
            zones.Moved(1, new float2(600f, 200f));
            Assert.AreEqual(1f, math.length(zones.Stick), 1e-3f);

            // The base trailed behind the thumb, so a small move back is felt at once.
            zones.Moved(1, new float2(500f, 200f));
            Assert.AreEqual(0f, zones.Stick.x, 1e-3f);
        }

        [Test]
        public void ThePawIsHeldUntilTheFingerLiftsAndOnlyWhereThereIsAButton()
        {
            TouchZones zones = Zones();
            zones.Began(1, new float2(1360f, 390f));
            Assert.IsFalse(zones.TakePaw());
            zones.Ended(1);

            zones.ThumpCentre = new float2(1360f, 390f);
            zones.ThumpRadius = 72f;
            zones.Began(2, new float2(1370f, 400f));
            Assert.IsTrue(zones.TakePaw());
            Assert.IsTrue(zones.TakePaw());
            Assert.IsFalse(zones.ButtonHeld);
            zones.Ended(2);
            Assert.IsFalse(zones.TakePaw());

            zones.Began(3, new float2(1370f, 400f));
            zones.Ended(3);
            Assert.IsTrue(zones.TakePaw(), "a tap between two frames still counts");
            Assert.IsFalse(zones.TakePaw());
        }

        [Test]
        public void ThreeFingersDoThreeJobsAtOnce()
        {
            TouchZones zones = Zones();
            zones.Began(1, new float2(300f, 200f));
            zones.Began(2, new float2(1000f, 500f));
            zones.Began(3, new float2(1300f, 150f));
            zones.Moved(1, new float2(300f, 300f));
            zones.Moved(2, new float2(1030f, 490f));

            Assert.AreEqual(1f, zones.Stick.y, 1e-3f);
            Assert.IsTrue(zones.ButtonHeld);
            Assert.AreEqual(new float2(30f, -10f), zones.TakeLook());
            Assert.AreEqual(float2.zero, zones.TakeLook());
        }

        [Test]
        public void AStickThumbThatCrossesTheMiddleStaysAStick()
        {
            TouchZones zones = Zones();
            zones.Began(1, new float2(700f, 200f));
            zones.Moved(1, new float2(900f, 200f));

            Assert.IsTrue(zones.StickActive);
            Assert.AreEqual(float2.zero, zones.TakeLook());
        }

        private static readonly float2 Clock = new float2(730f, 660f);

        private static TouchZones ZonesWithAClock()
        {
            TouchZones zones = Zones();
            zones.ClockArea = new UnityEngine.Rect(640f, 600f, 200f, 120f);
            return zones;
        }

        [Test]
        public void ATapOnTheClockIsToldOnceWhenTheFingerLifts()
        {
            TouchZones zones = ZonesWithAClock();
            zones.Began(1, Clock);
            zones.Moved(1, Clock + new float2(6f, 0f));
            Assert.IsFalse(zones.TakeClockTap(), "it could still be a drag");
            Assert.IsFalse(zones.StickActive, "it does nothing else");
            zones.Ended(1);
            Assert.IsTrue(zones.TakeClockTap());
            Assert.IsFalse(zones.TakeClockTap());

            TouchZones without = Zones();
            without.Began(1, Clock);
            without.Ended(1);
            Assert.IsFalse(without.TakeClockTap(), "no clock in this scene");
        }

        [Test]
        public void AFingerThatSlidesOffTheClockSteersOrTurnsInstead()
        {
            TouchZones zones = ZonesWithAClock();
            zones.Began(1, Clock);
            zones.Moved(1, Clock - new float2(60f, 0f));
            Assert.IsTrue(zones.StickActive);
            zones.Ended(1);
            Assert.IsFalse(zones.TakeClockTap());

            zones.Began(2, new float2(750f, 660f));
            zones.Moved(2, new float2(810f, 660f));
            zones.Moved(2, new float2(830f, 660f));
            Assert.AreEqual(20f, zones.TakeLook().x, 1e-3f);
            zones.Ended(2);
            Assert.IsFalse(zones.TakeClockTap());
        }

        [Test]
        public void AFingerAlreadyRestingOnTheClockDoesNotTapIt()
        {
            TouchZones zones = ZonesWithAClock();
            zones.Began(1, Clock, resting: true);
            zones.Ended(1);
            Assert.IsFalse(zones.TakeClockTap());

            zones.Began(2, Clock);
            zones.ReleaseAll();
            zones.Ended(2);
            Assert.IsFalse(zones.TakeClockTap(), "a menu lets go of every finger");
        }

        [Test]
        public void AQuickTapWithinOneFrameIsNotLost()
        {
            TouchZones zones = Zones();
            zones.Began(3, new float2(1300f, 150f));
            zones.Ended(3);

            Assert.IsTrue(zones.TakeButton());
            Assert.IsFalse(zones.TakeButton());
        }
    }
}
