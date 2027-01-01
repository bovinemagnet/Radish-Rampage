using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class CameraOrbitTests
    {
        private const float Dt = 1f / 60f;

        private static CameraOrbit Drift(CameraOrbit orbit, float2 velocity, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) orbit.Drift(velocity, 7f, Dt);
            return orbit;
        }

        [Test]
        public void DriftsBehindRadishWithoutBeingTouched()
        {
            CameraOrbit orbit = Drift(CameraOrbit.Default, new float2(7f, 0f), 6f);

            Assert.AreEqual(1f, orbit.Forward.x, 0.05f);
        }

        [Test]
        public void HoldsStillWhenRadishRunsAtTheCamera()
        {
            CameraOrbit orbit = Drift(CameraOrbit.Default, new float2(0f, -7f), 3f);

            Assert.AreEqual(1f, orbit.Forward.y, 0.05f);
        }

        [Test]
        public void DoesNotDriftWhileRadishStands()
        {
            CameraOrbit orbit = Drift(CameraOrbit.Default, float2.zero, 3f);

            Assert.AreEqual(1f, orbit.Forward.y, 1e-4f);
        }

        [Test]
        public void TheCameraClimbsBeforeAWallIsInTheWay()
        {
            // A rock behind her and to one side.
            using HeightField ground = TestGround.From(p => p.x > 2f && p.y > -7f && p.y < -3f ? 6f : 0f);
            float3 focus = new float3(0f, 1.4f, 0f), eye = new float3(0f, 4.6f, -7.3f);

            Assert.AreEqual(0f, CameraOrbit.Climb(ground, focus, eye, float2.zero), 1e-3f, "nothing is in the way yet");
            Assert.AreEqual(0f, CameraOrbit.Climb(ground, focus, eye, new float2(-9f, 0f)), 1e-3f, "and she is running away from it");
            Assert.Greater(CameraOrbit.Climb(ground, focus, eye, new float2(9f, 0f)), 2f);
        }

        [TestCase(1f, 30f, 7f)]
        [TestCase(2f, 30f, 11f)]
        [TestCase(1f, 1f, 7f)]
        public void RunningAtAWallDoesNotMakeTheCameraHop(float away, float thick, float speed)
        {
            using HeightField ground = TestGround.From(p => p.y >= away && p.y < away + thick ? 6f : 0f);
            float3 focus = new float3(0f, 1.4f, 0f), eye = new float3(0f, 4.6f, -7.3f);

            Assert.AreEqual(0f, CameraOrbit.Climb(ground, focus, eye, new float2(0f, speed)), 1e-3f);
        }

        /// <summary>The bot plays a Quick Hop, in the garden and with the seed where the camera used to jump the most.</summary>
        [Test]
        public void TheCameraNeverJumpsOrTurnsOverInARealRun([Values(0, 1, 2)] int kind, [Values(CameraOrbit.Nearest, CameraOrbit.Usual, CameraOrbit.Furthest, CameraOrbit.FurthestOnADesk)] float distance)
        {
            const float dt = 1f / 60f;
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            using var run = new Run(content, 77, Run.QuickHopLength, map: content.Maps.ElementAt(kind));
            using var bot = new RunBot(run) { SeekGateAt = 36f, ReactionSeconds = 0.12f, Twists = true };
            CameraOrbit orbit = CameraOrbit.Default;
            CameraLift lift = default;
            float height = run.Radish.Position.y, heightSpeed = 0f, eyeWas = 0f, riseWas = 0f, tiltWas = 0f;
            float hop = 0f, turn = 0f, steepest = 0f;
            for (int i = 0; run.Clock < 120f && run.Phase != RunPhase.Over && run.Phase != RunPhase.Won;)
            {
                if (run.Me.IsChoosing) { run.Choose(bot.PickCard()); continue; }
                run.Step(bot.Think(), dt);
                float3 at = run.Radish.Position, speed = run.Radish.Velocity;
                orbit.Drift(speed.xz, content.Rabbit.WalkSpeed, dt);
                height = Mathf.SmoothDamp(height, at.y, ref heightSpeed, 0.12f, float.PositiveInfinity, dt);
                var focus = new float3(at.x, height + 1.4f, at.z);
                float3 eye = orbit.Eye(focus, distance);
                eye.y = lift.Height(run.Map.Ground, focus, eye, speed.xz, dt);
                float rise = eye.y - eyeWas, tilt = math.degrees(math.atan2(eye.y - focus.y, math.distance(eye.xz, focus.xz)));
                if (i++ > 1)
                {
                    hop = math.max(hop, math.abs(rise - riseWas));
                    turn = math.max(turn, math.abs(tilt - tiltWas) / dt);
                    steepest = math.max(steepest, tilt);
                }
                (eyeWas, riseWas, tiltWas) = (eye.y, rise, tilt);
            }
            Debug.Log($"camera, garden {kind} from {distance} m: hops {hop:0.00} m, tilts {turn:0} degrees a second, {steepest:0} degrees at the steepest");
            Assert.Less(hop, 0.15f, "metres further in one frame than in the one before");
            Assert.Less(turn, 90f, "degrees a second");
            Assert.Less(steepest, 60f, "degrees, or she is seen from straight above");
        }

        [Test]
        public void TheTitleLooksAtHerFromASideWithNothingInTheWay()
        {
            var orbit = new CameraOrbit { Yaw = 0.3f, Pitch = 0.2f };
            var focus = new float3(0f, 1f, 0f);

            Assert.AreEqual(0.3f, Clear(p => 0f), "open ground");
            Assert.AreEqual(0.3f, Clear(p => p.y > 3f ? 6f : 0f), "a rock behind her");
            Assert.AreNotEqual(0.3f, Clear(p => p.y > -2.2f && p.y < -0.5f ? 0.7f : 0f), "a bank that hides her feet");
            foreach (float angle in new[] { 0.3f, 0.3f + math.PI / 6f, 0.3f - math.PI / 6f })
            {
                // A tall rock on the side that the camera would be, or right beside it.
                math.sincos(angle, out float s, out float c);
                float yaw = Clear(p => math.distance(p, new float2(-s, -c) * 5f) < 3f ? 6f : 0f);
                Assert.Greater(math.abs(yaw - angle), 0.6f, "away from the rock");
                Assert.Less(math.abs(yaw - 0.3f), 1.7f, "but no further than it has to");
            }

            float Clear(System.Func<float2, float> height)
            {
                using HeightField ground = TestGround.From(height);
                return CameraLift.ClearYaw(ground, float3.zero, focus, orbit, 5.6f);
            }
        }

        [Test]
        public void OnlyGroundThatCoversSomeOfHerCounts()
        {
            Assert.IsFalse(Hidden(p => 0f), "open ground");
            Assert.IsTrue(Hidden(p => p.y > -5f && p.y < -2f ? 6f : 0f), "a wall between them");
            Assert.IsFalse(Hidden(p => p.y > 2f ? 6f : 0f), "a wall behind her");
            Assert.IsTrue(Hidden(p => p.x > 0f && p.y > -5f && p.y < -2f ? 14f : 0f), "a wall that covers half of her");
            Assert.IsTrue(Hidden(p => math.distance(p, new float2(0f, -3f)) < 0.1f ? 2.7f : 0f), "the tip of a corner");
            Assert.IsFalse(Hidden(p => p.x), "a hillside that she runs along");
            Assert.IsFalse(Hidden(p => p.y * 0.4f), "running uphill");
            Assert.IsFalse(Hidden(p => p.y * -0.4f), "running downhill");

            static bool Hidden(System.Func<float2, float> height)
            {
                using HeightField ground = TestGround.From(height);
                return CameraOrbit.Hides(ground, float3.zero, new float3(0f, 4.6f, -7.3f));
            }
        }

        [Test]
        public void ABossCoversHerOnlyWhenHeStandsBetweenHerAndTheCamera()
        {
            Assert.IsTrue(Hidden(new Vector3(0f, 0f, -3f), 0f), "in front of her");
            Assert.IsFalse(Hidden(new Vector3(0f, 0f, 4f), 0f), "behind her");
            Assert.IsFalse(Hidden(new Vector3(4f, 0f, -3f), 0f), "to one side");
            Assert.IsFalse(Hidden(new Vector3(0f, 0f, -12f), 0f), "behind the camera");
            Assert.IsFalse(Hidden(new Vector3(2.4f, 0f, -3f), 0f), "just past his side");
            Assert.IsTrue(Hidden(new Vector3(2.4f, 0f, -3f), 90f), "but not past his nose, when he turns");

            // Half as wide as he is long, and twice as big as he was made.
            static bool Hidden(Vector3 place, float turned) => CameraOrbit.Hides(new Bounds(new Vector3(0f, 0.75f, 0f), new Vector3(1f, 1.5f, 3f)),
                Matrix4x4.TRS(place, Quaternion.Euler(0f, turned, 0f), Vector3.one * 2f), float3.zero, new float3(0f, 4.6f, -7.3f));
        }

        [Test]
        public void TheCameraKnowsWhenItIsInsideABoss()
        {
            Assert.AreEqual(1f, Inside(new float3(5f, 1.5f, 0f)), "in his middle");
            Assert.AreEqual(1f, Inside(new float3(5f, 1.5f, 2.8f)), "just under his nose");
            Assert.Less(Inside(new float3(5f, 1.5f, 3.6f)), 1f, "in front of it");
            Assert.Less(Inside(new float3(6.8f, 1.5f, 0f)), 1f, "beside him");
            Assert.Less(Inside(new float3(6f, 2.9f, 2.5f)), 1f, "in a corner of the box round him, which he does not fill");
            Assert.AreEqual(0f, Inside(float3.zero), "far away");

            // Nobody sees him go all at once.
            float last = 0f;
            for (float z = 6f; z > 2f; z -= 0.1f)
            {
                float now = Inside(new float3(5f, 1.5f, z));
                Assert.That(now, Is.InRange(last, last + 0.15f));
                last = now;
            }

            // Half as wide as he is long, and twice as big as he was made.
            static float Inside(float3 eye) => CameraOrbit.Inside(new Bounds(new Vector3(0f, 0.75f, 0f), new Vector3(1.5f, 1.5f, 3f)),
                Matrix4x4.TRS(new Vector3(5f, 0f, 0f), Quaternion.identity, Vector3.one * 2f), eye);
        }

        [Test]
        public void ZoomingBringsHerCloserAndStopsAtBothEnds()
        {
            CameraOrbit orbit = CameraOrbit.Default;
            Assert.AreEqual(CameraOrbit.Usual, orbit.Distance);
            orbit.Zoom(1.25f);
            Assert.AreEqual(CameraOrbit.Usual / 1.25f, orbit.Distance, 1e-3f, "fingers moving apart bring her closer");
            orbit.Zoom(100f);
            Assert.AreEqual(CameraOrbit.Nearest, orbit.Distance);
            orbit.Zoom(0.001f);
            Assert.AreEqual(CameraOrbit.Furthest, orbit.Distance);
        }

        [Test]
        public void AComputerSeesMoreOfTheGardenThanAPhone()
        {
            try
            {
                CameraOrbit orbit = CameraOrbit.Default;
                Desk.Is = true;
                orbit.Zoom(0.01f);
                Assert.AreEqual(CameraOrbit.FurthestOnADesk, orbit.Distance);
                Assert.Greater(orbit.Distance, CameraOrbit.Furthest);
                Desk.Is = false;
                orbit.Zoom(1f);
                Assert.AreEqual(CameraOrbit.Furthest, orbit.Distance, "a phone has less room for what it would see");
            }
            finally
            {
                Desk.Is = false;
            }
        }

        [Test]
        public void ADragPausesTheDriftAndPitchStaysInRange()
        {
            CameraOrbit orbit = CameraOrbit.Default;
            orbit.Turn(new float2(0f, 50f));
            Assert.LessOrEqual(orbit.Pitch, CameraOrbit.MaxPitch);

            CameraOrbit later = Drift(orbit, new float2(7f, 0f), 0.5f);
            Assert.AreEqual(orbit.Yaw, later.Yaw, 1e-4f);
        }
    }
}
