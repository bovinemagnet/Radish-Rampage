using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    public class RecipeTests
    {
        private RunContent _content;

        [SetUp]
        public void SetUp() => _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);

        [Test]
        public void G11_EveryWeaponIsInARecipeAndEveryFreeOneIsInOneThatIsFree()
        {
            Assert.GreaterOrEqual(_content.Recipes.Length, 4);
            CollectionAssert.AreEquivalent(_content.Weapons, _content.Recipes.Select(r => r.From), "a weapon without one takes up a slot and can never come to anything");
            CollectionAssert.AreEquivalent(_content.Weapons.Where(w => !w.FullGame), _content.Recipes.Where(r => !r.NeedsFullGame).Select(r => r.From));
        }

        [Test]
        public void G11_AMaxedWeaponAndItsCharmCombineWhicheverComesLast([ValueSource(nameof(Titles))] string title, [Values] bool charmLast)
        {
            RecipeData recipe = _content.Recipes.Single(r => r.Title == title);
            using var run = new Run(_content, 1, Run.FullLength);
            int slot = Hold(run, recipe, charmLast ? Loadout.MaxLevel : Loadout.MaxLevel - 1, charmLast ? 0 : 1);
            Assert.AreSame(recipe.From, run.Weapon(slot));

            var last = charmLast ? new Offer { Kind = ItemKind.Charm, Id = Charm(recipe), NextLevel = 1 } : new Offer { Kind = ItemKind.Weapon, Id = Weapon(recipe), NextLevel = Loadout.MaxLevel };
            Assert.AreSame(recipe, run.RecipeFrom(last), "the card says what it will make");
            run.Loadout.Take(last.Kind, last.Id);
            Assert.AreSame(recipe, run.Weapon(slot));
            Assert.AreEqual(1, run.Loadout.Charms.Count, "she keeps the charm");
            Assert.IsNull(run.RecipeFrom(new Offer { Kind = ItemKind.Charm, Id = Charm(recipe), NextLevel = 2 }), "it is only made once");
        }

        [Test]
        public void MakingOneIsAnnouncedOnce()
        {
            RecipeData recipe = _content.Recipes.Single(r => r.From == _content.Weapons[0]);
            ItemSet open = new ItemSet().With(ItemKind.Weapon, 0).With(ItemKind.Charm, Charm(recipe));
            using var run = new Run(_content, 1, Run.FullLength, Assists.None, open);
            Hold(run, recipe, Loadout.MaxLevel - 1, Loadout.MaxLevel);
            using var bot = new RunBot(run);
            bot.PlayUntil(() => run.Phase == RunPhase.Choosing, 60f);

            run.Choose(System.Array.FindIndex(run.Offers, offer => offer.Treat == Treat.None));
            int announced = 0;
            for (int i = 0; i < 10; i++)
            {
                run.Step(default, RunBot.Dt);
                if ((run.Events & RunEvents.Combined) != 0) announced++;
            }
            Assert.AreEqual(1, announced);
            Assert.AreSame(recipe, run.LastRecipe);
        }

        [Test]
        public void ARecipeBeatsTheWeaponItIsMadeFrom([ValueSource(nameof(Titles))] string title)
        {
            RecipeData recipe = _content.Recipes.Single(r => r.Title == title);
            RunContent quiet = Object.Instantiate(_content);
            quiet.Enemies = System.Array.ConvertAll(_content.Enemies, Object.Instantiate);
            foreach (EnemyData enemy in quiet.Enemies) enemy.Stats.Speed = 0.01f;

            float before = Damage(0), after = Damage(1);
            TestContext.WriteLine($"{recipe.From.Title} {before:0}, {title} {after:0}, {after / before:0.00} times");
            Assert.Greater(after, before * 1.25f, "or why bother?");
            Assert.Less(after, before * 4f);

            float Damage(int charm)
            {
                using var run = new Run(quiet, 1, Run.FullLength);
                int slot = Hold(run, recipe, Loadout.MaxLevel, charm);
                var random = new SeededRandom(5, 0);
                // A crowd on every side, near and far, that never thins out.
                for (int i = 0; i < 60; i++)
                {
                    math.sincos(i * 2.4f, out float s, out float c);
                    run.Swarm.Add(0, run.Radish.Position.xz + new float2(s, c) * (2f + 9f * random.NextInt(100) / 100f), 1e6f);
                }
                for (float t = 0f; t < 12f; t += RunBot.Dt)
                {
                    float2 along = new float2(math.sin(t), math.cos(t));
                    if (run.Phase == RunPhase.Playing) run.Step(new RunInput { Move = along * 0.5f }, RunBot.Dt);
                }
                return run.DamageBy(slot);
            }
        }

        [Test]
        public void ItIsStillCombinedWhenARunIsCarriedOn()
        {
            RecipeData recipe = _content.Recipes[0];
            using var run = new Run(_content, 1, Run.FullLength);
            int slot = Hold(run, recipe, Loadout.MaxLevel, 1);
            using Run back = Run.Load(_content, run.Save());
            Assert.AreSame(recipe, back.Weapon(slot));
        }

        [Test]
        public void ANewRecipeNeedsOnlyAFileAndAMistakeIsCaught()
        {
            RunContent bigger = Object.Instantiate(_content);
            RecipeData copy = Object.Instantiate(_content.Recipes[0]);
            copy.name = copy.Title = "Second Helping";
            bigger.Recipes = _content.Recipes.Append(copy).ToArray();
            StringAssert.Contains("already in", string.Join("\n", ContentCheck.Problems(bigger)));

            bigger.Recipes = _content.Recipes.Where(r => r.From.Title != "Garden Gnome").Append(copy).ToArray();
            copy.From = _content.Weapons.Single(w => w.Title == "Garden Gnome");
            // All that is left to do is to make a noise.
            Assert.AreEqual(1, ContentCheck.Problems(bigger).Count, string.Join("\n", ContentCheck.Problems(bigger)));

            copy.With = null;
            StringAssert.Contains("needs a charm", string.Join("\n", ContentCheck.Problems(bigger)));
        }

        private static string[] Titles() => AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath).Recipes.Select(r => r.Title).ToArray();

        private int Weapon(RecipeData recipe) => System.Array.IndexOf(_content.Weapons, recipe.From);

        private int Charm(RecipeData recipe) => System.Array.IndexOf(_content.Charms, recipe.With);

        /// <summary>Gives Radish both halves, and returns the weapon's slot.</summary>
        private int Hold(Run run, RecipeData recipe, int weaponLevel, int charmLevel)
        {
            while (run.Loadout.LevelOf(ItemKind.Weapon, Weapon(recipe)) < weaponLevel) run.Loadout.Take(ItemKind.Weapon, Weapon(recipe));
            for (int i = 0; i < charmLevel; i++) run.Loadout.Take(ItemKind.Charm, Charm(recipe));
            return run.Loadout.Weapons.Count - 1;
        }
    }
}
