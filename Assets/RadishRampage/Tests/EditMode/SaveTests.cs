using System.IO;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    public class SaveTests
    {
        private RunContent _content;
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        }

        [TearDown]
        public void TearDown() => SaveFile.Delete(_path);

        [Test]
        public void AFileComesBackAsItWasWritten()
        {
            Assert.IsFalse(SaveFile.TryRead(_path, out _));
            SaveFile.Write(_path, new byte[] { 1, 2, 3 });
            SaveFile.Write(_path, new byte[] { 4, 5 });
            Assert.IsTrue(SaveFile.TryRead(_path, out byte[] data));
            CollectionAssert.AreEqual(new byte[] { 4, 5 }, data);
        }

        [Test]
        public void ADamagedFileIsNeverRead([Values(0, 5, 11)] int length)
        {
            SaveFile.Write(_path, new byte[] { 1, 2, 3, 4 });
            File.WriteAllBytes(_path, File.ReadAllBytes(_path).Take(length).ToArray());
            Assert.IsFalse(SaveFile.TryRead(_path, out _));
        }

        [Test]
        public void ACrashHalfWayThroughAWriteKeepsTheLastSave()
        {
            SaveFile.Write(_path, new byte[] { 1, 2, 3 });
            File.WriteAllBytes(_path + ".new", new byte[] { 9 });
            Assert.IsTrue(SaveFile.TryRead(_path, out byte[] data));
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, data);

            SaveFile.Write(_path, new byte[] { 7 });
            Assert.IsTrue(SaveFile.TryRead(_path, out data));
            CollectionAssert.AreEqual(new byte[] { 7 }, data);
        }

        [Test]
        public void G8_ARunCarriesOnWhereItStopped([Values(20f, 200f, 420f)] float seconds)
        {
            RunContent sturdy = Object.Instantiate(_content);
            sturdy.Tuning.Hearts = 60;
            using var run = new Run(sturdy, 6, Run.FullLength);
            using (var bot = new RunBot(run) { SeekGateAt = 330f, Grazes = true })
                bot.PlayUntil(() =>
                {
                    run.StayForStampede();
                    return run.Clock >= seconds && run.Phase == RunPhase.Playing;
                }, 600f);

            using Run back = Run.Load(sturdy, run.Save());
            Assert.AreEqual(run.Seed, back.Seed);
            Assert.AreEqual(run.Length, back.Length);
            Assert.AreEqual(run.Clock, back.Clock);
            Assert.AreEqual(run.Phase, back.Phase);
            Assert.AreEqual(run.Hearts, back.Hearts);
            Assert.AreEqual(run.MaxHearts, back.MaxHearts);
            Assert.AreEqual(run.Defeats, back.Defeats);
            Assert.AreEqual(run.ThumpCharge, back.ThumpCharge);
            Assert.AreEqual(run.Experience.Level, back.Experience.Level);
            Assert.AreEqual(run.Experience.Crumbs, back.Experience.Crumbs);
            Assert.Less(math.distance(run.Radish.Position.xz, back.Radish.Position.xz), 0.01f);
            CollectionAssert.AreEqual(run.Loadout.Weapons, back.Loadout.Weapons);
            CollectionAssert.AreEqual(run.Loadout.Charms, back.Loadout.Charms);
            for (int slot = 0; slot < run.Loadout.Weapons.Count; slot++) Assert.AreEqual(run.DamageBy(slot), back.DamageBy(slot), 1f);
            for (int i = 0; i < run.Map.Chests.Length; i++) Assert.AreEqual(run.IsChestOpen(i), back.IsChestOpen(i));
            for (int i = 0; i < run.Map.Shrines.Length; i++) Assert.AreEqual(run.ShrineCharge(i), back.ShrineCharge(i));
            Assert.AreEqual(run.Swarm.Count, back.Swarm.Count);
            for (int i = 0; i < run.Swarm.Count; i++)
            {
                Assert.AreEqual(run.Swarm.Kinds[i], back.Swarm.Kinds[i]);
                Assert.AreEqual(run.Swarm.Positions[i], back.Swarm.Positions[i]);
                Assert.AreEqual(run.Swarm.Health[i], back.Swarm.Health[i], 0.1f);
            }
            Assert.AreEqual(run.Crumbs.Sum(c => c.Worth), back.Crumbs.Sum(c => c.Worth));
            CollectionAssert.AreEqual(run.Droppings, back.Droppings);
            Assert.AreEqual(run.DroppingDamage, back.DroppingDamage);
            Assert.AreEqual(run.GateOpen, back.GateOpen);
            Assert.AreEqual(run.BossBeaten, back.BossBeaten);
            if (run.GateOpen) Assert.AreEqual(run.Boss.Health, back.Boss.Health);

            using var next = new RunBot(back);
            next.PlayUntil(() => back.Clock > seconds + 10f || back.Phase == RunPhase.Over, 20f);
            Assert.Greater(back.Clock, seconds + 2f);
        }

        [Test]
        public void OpenCardsAreDealtAgainJustTheSame()
        {
            using var run = new Run(_content, 9, Run.FullLength);
            using (var bot = new RunBot(run))
                while (run.Phase != RunPhase.Choosing) run.Step(bot.Think(), RunBot.Dt);

            using Run back = Run.Load(_content, run.Save());
            Assert.AreEqual(RunPhase.Choosing, back.Phase);
            CollectionAssert.AreEqual(run.Offers, back.Offers);
            back.Choose(0);
        }

        [Test]
        public void ARunFromADifferentGardenOrWithAMissingItemIsLeftBehind()
        {
            using var run = new Run(_content, 4, Run.FullLength);
            byte[] saved = run.Save();

            RunContent redrawn = Object.Instantiate(_content);
            redrawn.Map = Object.Instantiate(_content.Map);
            redrawn.Map.Pieces = _content.Map.Pieces.Take(4).ToArray();
            Assert.IsNull(Run.Load(redrawn, saved));

            RunContent renamed = Object.Instantiate(_content);
            renamed.Weapons = System.Array.ConvertAll(_content.Weapons, Object.Instantiate);
            renamed.Weapons[0].name = "Something else";
            Assert.IsNull(Run.Load(renamed, saved));

            saved[0]++;
            Assert.IsNull(Run.Load(_content, saved), "a save from another version of the game");
        }
    }
}
