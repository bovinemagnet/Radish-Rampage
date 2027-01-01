using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;

namespace RadishRampage.Tests
{
    public class SwarmTests
    {
        private const float Dt = 1f / 30f;

        private static readonly EnemyStats Pea = EnemyStats.Plain;

        private static readonly EnemyStats Leek = new EnemyStats
        {
            Trick = EnemyTrick.Charge, Speed = 3f, Health = 30f, Size = 1f, Crumbs = 3,
            ChargeRange = 10f, WindUpSeconds = 0.8f, ChargeSpeed = 14f, ChargeSeconds = 0.7f, RestSeconds = 1f
        };

        private static Swarm OneAt(in HeightField ground, float2 position, EnemyStats kind)
        {
            var swarm = new Swarm(ground, SwarmTuning.Default, new[] { kind }, 8);
            swarm.Aim(float2.zero);
            swarm.Add(0, position, 1f);
            return swarm;
        }

        private static void Step(Swarm swarm, in HeightField ground, float dt = Dt) =>
            swarm.Schedule(ground, new float3(0f, 0f, 0f), 0f, 1f, dt).Complete();

        [Test]
        public void ThreeHundredEnemiesCloseInWithoutPilingUpOrLeavingTheGround()
        {
            using HeightField ground = GreyHill.Build(Allocator.Persistent);
            using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { Pea }, 300);
            float2 target = GreyHill.Start;
            swarm.Scatter(ground, target, 300, 1);

            for (float t = 0f; t < 45f; t += Dt) swarm.Schedule(ground, new float3(target.x, 0f, target.y), 0f, 1f, Dt).Complete();

            int near = 0, overlapping = 0;
            for (int i = 0; i < 300; i++)
            {
                float2 p = swarm.Positions[i];
                Assert.IsTrue(math.all(math.isfinite(p)));
                Assert.LessOrEqual(math.cmax(math.abs(p)), ground.HalfSize);
                Assert.GreaterOrEqual(swarm.Poses[i].m13, ground.Height(p) - 1e-3f);
                if (math.distance(p, target) < 16f) near++;
                for (int j = 0; j < i; j++)
                    if (math.distance(p, swarm.Positions[j]) < SwarmTuning.Default.Spacing * 0.4f) overlapping++;
            }

            Assert.GreaterOrEqual(near, 285);
            Assert.LessOrEqual(overlapping, 15);
        }

        /// <summary>One that is shoved, or whose bunny jumps over it, would otherwise show its face and then its back.</summary>
        [Test]
        public void AVegetableTurnsRoundQuicklyButNotAllAtOnce()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using Swarm swarm = OneAt(ground, new float2(5f, 0f), new EnemyStats { Speed = 0f, Health = 100f, Size = 1f });
            Step(swarm, ground);
            float3 before = Ahead();
            Assert.Less(before.x, -0.99f, "it looks at her from the start");
            for (float t = 0f; t < 0.2f; t += Dt)
            {
                swarm.Schedule(ground, new float3(10f, 0f, 0f), 0f, 1f, Dt).Complete();
                Assert.Greater(math.dot(before, Ahead()), math.cos(25f * Dt), $"after {t:0.00} s");
                before = Ahead();
            }
            Assert.Greater(before.x, 0.99f, "it has turned round");

            float3 Ahead() => math.normalize(((float4x4)swarm.Poses[0]).c2.xyz);
        }

        /// <summary>They come within sight of her, and used to be there from one frame to the next.</summary>
        [Test]
        public void AVegetableGrowsOutOfTheGround()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using Swarm swarm = OneAt(ground, new float2(20f, 0f), new EnemyStats { Speed = 0f, Health = 100f, Size = 1f });
            Step(swarm, ground);
            float before = Tall();
            Assert.Less(before, 0.35f, "only its tip");
            float most = before;
            for (float t = 0f; t < 1f; t += Dt)
            {
                Step(swarm, ground);
                Assert.Less(math.abs(Tall() - before), 0.4f, $"not all at once, after {t:0.00} s");
                before = Tall();
                most = math.max(most, before);
            }
            float grown = before;
            Assert.That(grown, Is.InRange(0.7f, 1.1f));
            Assert.Greater(most, grown * 1.02f, "up with a spring");

            swarm.MoveTo(0, new float2(-20f, 0f));
            Step(swarm, ground);
            Assert.Less(Tall(), 0.35f, "and again where it is brought back to her");

            float Tall() => swarm.Poses[0].lossyScale.y;
        }

        [Test]
        public void OneThatIsThrownOrWasThereAlreadyDoesNotGrowAgain()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            var kind = new EnemyStats { Speed = 0f, Health = 100f, Size = 1f };
            using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { kind }, 8);
            swarm.Aim(float2.zero);
            swarm.Add(0, new float2(20f, 0f), 1f, new float2(3f, 0f), 0.4f);
            swarm.Add(0, new float2(10f, 0f), 1f, grown: true);
            Step(swarm, ground);
            Assert.Greater(swarm.Poses[0].lossyScale.y, 0.7f, "half a spud");
            Assert.Greater(swarm.Poses[1].lossyScale.y, 0.7f, "from a run that was put away");
        }

        [Test]
        public void TwoOverlappingWeaponsEachHitOncePerPass()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using Swarm swarm = OneAt(ground, new float2(20f, 0f), new EnemyStats { Speed = 0f, Health = 100f, Size = 1f });

            for (int frame = 0; frame < 10; frame++)
            {
                swarm.Hits.Clear();
                swarm.Hits.Add(new HitCircle { Centre = new float2(20f, 0f), Radius = 2f, Damage = 10f, Source = 0, Serial = 1 });
                swarm.Hits.Add(new HitCircle { Centre = new float2(20f, 0f), Radius = 2f, Damage = 7f, Source = 1, Serial = 2 });
                Step(swarm, ground);
            }
            Assert.AreEqual(83f, swarm.Health[0], 1e-3f);

            // A new serial is a new pass.
            swarm.Hits.Clear();
            swarm.Hits.Add(new HitCircle { Centre = new float2(20f, 0f), Radius = 2f, Damage = 10f, Source = 0, Serial = 3 });
            Step(swarm, ground);
            Assert.AreEqual(73f, swarm.Health[0], 1e-3f);
            Assert.AreEqual(20f, swarm.DamageBySource[0], 1e-3f);
        }

        [Test]
        public void AHitWithALimitStopsAtThatManyEnemies()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { Pea }, 8);
            swarm.Aim(float2.zero);
            for (int i = 0; i < 5; i++) swarm.Add(0, new float2(20f + i * 0.2f, 0f), 1f);

            swarm.Hits.Add(new HitCircle { Centre = new float2(20f, 0f), Radius = 3f, Damage = 1f, MaxHits = 2, Serial = 1 });
            Step(swarm, ground);

            Assert.AreEqual(2, swarm.HitCounts[0]);
        }

        [Test]
        public void DefeatedEnemiesAreReportedThenRemovedWithTheRestIntact()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { Pea, Leek }, 8);
            swarm.Aim(float2.zero);
            swarm.Add(0, new float2(20f, 0f), 1f);
            swarm.Add(0, new float2(-20f, 0f), 1f);
            swarm.Add(1, new float2(0f, 20f), 1f);

            swarm.Hits.Add(new HitCircle { Centre = new float2(20f, 0f), Radius = 1f, Damage = 999f, Serial = 1 });
            Step(swarm, ground);

            Assert.AreEqual(1, swarm.Defeated.Length);
            Assert.AreEqual(0, swarm.Defeated[0].Kind);
            swarm.RemoveDefeated();
            Assert.AreEqual(2, swarm.Count);
            Assert.AreEqual(1, swarm.Kinds[0]);
            Assert.AreEqual(Leek.Health, swarm.Health[0]);
            Assert.Greater(swarm.Positions[0].y, 19f);

            swarm.Hits.Clear();
            Step(swarm, ground);
            Assert.AreEqual(1, swarm.RangeOf(0).count);
            Assert.AreEqual(1, swarm.RangeOf(1).count);
        }

        [Test]
        public void ATouchIsReportedUnlessRadishIsAboveOrTheEnemyIsStunned()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using Swarm swarm = OneAt(ground, new float2(0.8f, 0f), Pea);

            swarm.Schedule(ground, float3.zero, 0f, 1f, Dt).Complete();
            Assert.IsTrue(swarm.TouchesRadish);

            swarm.Schedule(ground, new float3(0f, 2f, 0f), 2f, 1f, Dt).Complete();
            Assert.IsFalse(swarm.TouchesRadish);

            swarm.Hits.Add(new HitCircle { Centre = float2.zero, Radius = 3f, Stun = 2f, Serial = 1 });
            swarm.Schedule(ground, float3.zero, 0f, 1f, Dt).Complete();
            swarm.Hits.Clear();
            swarm.Schedule(ground, float3.zero, 0f, 1f, Dt).Complete();
            Assert.IsFalse(swarm.TouchesRadish);
        }

        /// <summary>What is left of a Knight with 100 health who stands to the east of Radish, looking at her, after a hit of 10 from one side of him.</summary>
        private static float AfterAHit(bool fromBehind, bool fromWeapon, bool dizzy, out bool clanged)
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using Swarm swarm = OneAt(ground, new float2(20f, 0f), new EnemyStats { Speed = 0f, Health = 100f, Size = 1f, Shield = 0.8f });
            if (dizzy) swarm.Hits.Add(new HitCircle { Centre = new float2(20f, 0f), Radius = 3f, Stun = 1f, Source = 5, Serial = 1 });
            Step(swarm, ground);
            swarm.Hits.Clear();
            swarm.Hits.Add(new HitCircle { Centre = new float2(fromBehind ? 20.8f : 19.2f, 0f), Radius = 0.5f, Damage = 10f, Push = 6f, Source = 0, Serial = 2, FromWeapon = fromWeapon });
            Step(swarm, ground);
            clanged = swarm.Clanged;
            float left = swarm.Health[0];
            swarm.Hits.Clear();
            Step(swarm, ground);
            Assert.IsFalse(swarm.Clanged, "once for each time");
            Assert.Greater(math.abs(swarm.Positions[0].x - 20f), 0.1f, "a shield is no help against a shove");
            return left;
        }

        [Test]
        public void AShieldStopsMostOfAWeaponFromInFrontAndNothingElse()
        {
            Assert.AreEqual(98f, AfterAHit(false, true, false, out bool clanged), 1e-3f);
            Assert.IsTrue(clanged);
            Assert.AreEqual(90f, AfterAHit(true, true, false, out clanged), 1e-3f, "from behind");
            Assert.IsFalse(clanged);
            Assert.AreEqual(90f, AfterAHit(false, false, false, out clanged), 1e-3f, "Radish herself");
            Assert.IsFalse(clanged);
            Assert.AreEqual(90f, AfterAHit(false, true, true, out clanged), 1e-3f, "while he is dizzy");
            Assert.IsFalse(clanged);
        }

        [Test]
        public void AShieldPointsWhereItsOwnerIsGoing()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { new EnemyStats { Speed = 0f, Health = 100f, Size = 1f, Shield = 0.8f } }, 8);
            swarm.Aim(float2.zero);
            // On his way past her, so he shows her his side and the east his shield.
            swarm.Add(0, new float2(20f, 0f), 1f, new float2(3f, 0f));
            swarm.Hits.Add(new HitCircle { Centre = new float2(19.2f, 0f), Radius = 0.5f, Damage = 10f, Serial = 1, FromWeapon = true });
            Step(swarm, ground);
            Assert.AreEqual(90f, swarm.Health[0], 1e-3f);
        }

        [Test]
        public void ALeekStandsStillFirstThenChargesInAStraightLine()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using Swarm swarm = OneAt(ground, new float2(9f, 0f), Leek);

            float2 before = swarm.Positions[0];
            for (float t = 0f; t < 0.6f; t += Dt) Step(swarm, ground);
            Assert.Less(math.distance(before, swarm.Positions[0]), 1.2f);
            Assert.AreEqual(EnemyMood.WindUp, swarm.Moods[0]);

            for (float t = 0f; t < 0.9f; t += Dt) Step(swarm, ground);
            Assert.Less(swarm.Positions[0].x, 0f);
            Assert.AreEqual(0f, swarm.Positions[0].y, 0.05f);
        }

        [Test]
        public void EnemiesStartAwayFromRadishAndTheSameSeedStartsTheSame()
        {
            using HeightField ground = GreyHill.Build(Allocator.Persistent);
            using var first = new Swarm(ground, SwarmTuning.Default, new[] { Pea }, 100);
            using var second = new Swarm(ground, SwarmTuning.Default, new[] { Pea }, 100);
            first.Scatter(ground, GreyHill.Start, 100, 9);
            second.Scatter(ground, GreyHill.Start, 100, 9);

            for (int i = 0; i < 100; i++)
            {
                Assert.GreaterOrEqual(math.distance(first.Positions[i], GreyHill.Start), Swarm.SpawnDistance - FlowField.CellSize);
                Assert.AreEqual(first.Positions[i], second.Positions[i]);
            }
        }

        [Test]
        public void SproutsRollFasterDownhillThanUp()
        {
            // A plain slope that rises to the north, half a metre for every metre.
            using var slope = new HeightField(65, 1f, Allocator.Persistent);
            NativeArray<float> heights = slope.Heights;
            for (int i = 0; i < heights.Length; i++) heights[i] = i / 65 * 0.5f;

            EnemyStats sprout = EnemyStats.Plain;
            sprout.Trick = EnemyTrick.Roll;
            sprout.RollGain = 2f;

            Assert.Greater(Travelled(new float2(0f, 25f), new float2(0f, -25f)), 1.6f * Travelled(new float2(0f, -25f), new float2(0f, 25f)));

            float Travelled(float2 from, float2 radish)
            {
                using var swarm = new Swarm(slope, SwarmTuning.Default, new[] { sprout }, 1);
                swarm.Aim(radish);
                swarm.Add(0, from, 1f);
                for (float t = 0f; t < 3f; t += Dt) swarm.Schedule(slope, new float3(radish.x, 0f, radish.y), 0f, 1f, Dt).Complete();
                return math.distance(from, swarm.Positions[0]);
            }
        }
    }
}
