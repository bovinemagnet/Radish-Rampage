using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class SplitTests
    {
        private RunContent _quiet;
        private int _spud, _half;

        [SetUp]
        public void SetUp()
        {
            _quiet = Object.Instantiate(AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath));
            _quiet.Enemies = System.Array.ConvertAll(_quiet.Enemies, Object.Instantiate);
            foreach (EnemyData enemy in _quiet.Enemies) enemy.Stats.Speed = 0.01f;
            _spud = System.Array.FindIndex(_quiet.Enemies, enemy => enemy.Title == "Spud");
            _half = System.Array.FindIndex(_quiet.Enemies, enemy => enemy.Title == "Half a Spud");
        }

        private static int HowMany(Run run, int kind) => run.Swarm.Kinds.Take(run.Swarm.Count).Count(k => k == kind);

        [Test]
        public void ASpudSplitsInTwoAndTheHalvesDoNot()
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            float2 radish = run.Radish.Position.xz;
            run.Swarm.Add(_spud, radish + new float2(0f, 3f), 0.01f);
            for (int i = 0; i < 300 && HowMany(run, _spud) > 0; i++) run.Step(default, RunBot.Dt);
            Assert.AreEqual(2, HowMany(run, _half));
            Assert.AreEqual(1, run.Defeats);

            // They spring apart, and give her a moment before they can hurt.
            int hearts = run.Hearts;
            for (int i = 0; i < 9; i++) run.Step(default, RunBot.Dt);
            float2[] halves = Enumerable.Range(0, run.Swarm.Count).Where(i => run.Swarm.Kinds[i] == _half).Select(i => run.Swarm.Positions[i]).ToArray();
            if (halves.Length == 2) Assert.Greater(math.distance(halves[0], halves[1]), 1f);
            Assert.AreEqual(hearts, run.Hearts);

            for (int i = 0; i < 1500 && HowMany(run, _half) > 0; i++)
            {
                if (run.Phase == RunPhase.Choosing) run.Choose(0);
                run.Step(default, RunBot.Dt);
            }
            Assert.AreEqual(0, HowMany(run, _half));
            Assert.AreEqual(0, HowMany(run, _spud));
        }

        [Test]
        public void ThereIsNeverMoreThanAFullCrowdHoweverManySplit()
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            float2 radish = run.Radish.Position.xz;
            for (int i = 0; i < Difficulty.MostEnemies; i++)
            {
                math.sincos(i * 2.4f, out float s, out float c);
                run.Swarm.Add(_spud, radish + new float2(c, s) * (2f + i * 0.02f), 0.01f);
            }
            int most = 0;
            for (int i = 0; i < 600; i++)
            {
                if (run.Phase == RunPhase.Choosing) run.Choose(0);
                run.Step(default, RunBot.Dt);
                most = math.max(most, run.Swarm.Count);
            }
            Assert.Greater(run.Defeats, 20);
            Assert.Greater(HowMany(run, _half), 0);
            Assert.LessOrEqual(most, Difficulty.MostEnemies);
        }
    }
}
