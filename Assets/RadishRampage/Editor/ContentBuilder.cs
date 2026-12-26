using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.EditorTools
{
    /// <summary>
    /// Creates the first data files. A file that already exists keeps its numbers and words, so tuning
    /// is never lost: only its missing mesh and picture are filled in.
    /// </summary>
    public static class ContentBuilder
    {
        public const string Folder = "Assets/RadishRampage/Content";
        public const string ContentPath = Folder + "/Run content.asset";

        /// <summary>
        /// After a change to <see cref="GardenArt"/>. Only the drawings made in code are drawn again: a mesh or
        /// an icon that somebody made and put in the data stays.
        /// </summary>
        [MenuItem("Radish Rampage/Draw the art again")]
        public static void DrawAgain()
        {
            GardenArt.DrawMeshes();
            BunnyArt.DrawCoats();
            Material garden = GardenArt.GardenMaterial();
            RunContent content = Build();
            foreach (WeaponData weapon in content.Weapons) GardenArt.Icon(weapon.name, garden);
            foreach (RecipeData recipe in content.Recipes) GardenArt.Icon(recipe.name, garden);
            foreach (CharmData charm in content.Charms) GardenArt.Icon(charm.name, garden);
            foreach (HatData hat in content.Hats) GardenArt.Icon(hat.name, garden);
            foreach (BunnyData bunny in content.Bunnies) GardenArt.Portrait(bunny.name, bunny.Body);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Radish Rampage/Create missing content")]
        public static RunContent Build()
        {
            Directory.CreateDirectory(Folder + "/Allotment");
            Directory.CreateDirectory(Folder + "/Canyon");
            Directory.CreateDirectory(Folder + "/Greenhouse");
            Directory.CreateDirectory(Folder + "/Bunnies");
            Directory.CreateDirectory(Folder + "/Recipes");
            Directory.CreateDirectory(Folder + "/Hats");
            Directory.CreateDirectory(GardenArt.Folder);
            Material garden = GardenArt.GardenMaterial();

            WeaponData[] weapons =
            {
                Weapon("Carrot Boomerang", garden, GardenArt.Carrot, w =>
                {
                    w.Blurb = "Flies out and back, hitting twice";
                    w.BonusBlurb = "One more carrot!";
                    w.Spin = 900f;
                    w.BonusCount = 1;
                    w.LevelOne = new WeaponStats { Damage = 10f, Cooldown = 1.1f, Count = 1, Spread = 24f, Radius = 0.75f, Speed = 17f, Range = 10f, Push = 3f, Returns = true };
                }),
                Weapon("Watering Can", garden, GardenArt.Splash, w =>
                {
                    w.Blurb = "A short splash that shoves enemies back";
                    w.BonusBlurb = "One more splash!";
                    w.Spin = 200f;
                    w.BonusCount = 1;
                    w.LevelOne = new WeaponStats { Damage = 7f, Cooldown = 1.7f, Count = 1, Spread = 40f, Radius = 0.7f, Widening = 2.6f, Speed = 12f, Range = 6.5f, Push = 11f };
                }),
                Weapon("Muddy Paws", garden, GardenArt.PawPrint, w =>
                {
                    w.Blurb = "Leaves footprints that hurt whoever follows";
                    w.BonusBlurb = "Much bigger paws!";
                    w.DrawHeight = 0.06f;
                    w.Behaviour = WeaponBehaviour.Trail;
                    w.BonusRadius = 0.3f;
                    w.LevelOne = new WeaponStats { Damage = 8f, Cooldown = 0.3f, Count = 1, Radius = 1.1f, Lifetime = 3.2f, Tick = 0.5f };
                }),
                Weapon("Acorn Sling", garden, GardenArt.Acorn, w =>
                {
                    w.Price = 15;
                    w.Blurb = "One hard hit from far away";
                    w.BonusBlurb = "One more acorn!";
                    w.Spin = 700f;
                    w.BonusCount = 1;
                    w.LevelOne = new WeaponStats { Damage = 26f, Cooldown = 1.5f, Count = 1, Spread = 10f, Radius = 0.45f, Speed = 28f, Range = 21f, Push = 6f, MaxHits = 1 };
                }),
                Weapon("Dandelion Puff", garden, GardenArt.DandelionSeed, w =>
                {
                    w.Price = 40;
                    w.Blurb = "Drifting seeds that pop on whoever they touch";
                    w.BonusBlurb = "One more seed!";
                    w.DrawHeight = 0.8f;
                    w.Spin = 120f;
                    w.BonusCount = 1;
                    w.LevelOne = new WeaponStats { Damage = 5f, Cooldown = 1.6f, Count = 3, Spread = 35f, Radius = 0.45f, Speed = 5f, Range = 12f, Push = 2f, MaxHits = 1, Blast = 1.9f };
                }),
                Weapon("Bee Escort", garden, GardenArt.Bee, w =>
                {
                    w.FullGame = true;
                    w.Price = 30;
                    w.Blurb = "Bees circle Radish and sting whoever comes close";
                    w.BonusBlurb = "One more bee!";
                    w.DrawHeight = 0.9f;
                    w.Behaviour = WeaponBehaviour.Orbit;
                    w.BonusCount = 1;
                    w.LevelOne = new WeaponStats { Damage = 7f, Cooldown = 0.6f, Count = 2, Radius = 0.55f, Speed = 9f, Range = 2.7f, Push = 2f };
                }),
                Weapon("Runaway Mower", garden, GardenArt.Mower, w =>
                {
                    w.FullGame = true;
                    w.Price = 45;
                    w.Blurb = "Ploughs a straight line, then comes back";
                    w.BonusBlurb = "A much wider mower!";
                    w.DrawHeight = 0.45f;
                    w.BonusRadius = 0.3f;
                    w.LevelOne = new WeaponStats { Damage = 19f, Cooldown = 3f, Count = 1, Radius = 1.1f, Speed = 12f, Range = 13f, Push = 6f, Returns = true };
                }),
                Weapon("Garden Gnome", garden, GardenArt.Fish, w =>
                {
                    w.FullGame = true;
                    w.Price = 60;
                    w.Blurb = "Stands where Radish put him and throws tiny fish";
                    w.BonusBlurb = "One more fish at a time!";
                    w.Behaviour = WeaponBehaviour.Plant;
                    w.BonusCount = 1;
                    w.LevelOne = new WeaponStats { Damage = 11f, Cooldown = 5f, Count = 1, Spread = 14f, Radius = 0.45f, Speed = 16f, Range = 11f, Push = 3f, MaxHits = 1, Lifetime = 9f, Tick = 0.8f };
                }, GardenArt.Gnome),
                Weapon("Wheelie Bin", garden, GardenArt.WheelieBin, w =>
                {
                    w.FullGame = true;
                    w.Price = 75;
                    w.Blurb = "Rolls away. Hits hardest on a steep slope";
                    w.BonusBlurb = "One more bin!";
                    w.DrawHeight = 0.88f;
                    w.Behaviour = WeaponBehaviour.Roll;
                    w.BonusCount = 1;
                    w.LevelOne = new WeaponStats { Damage = 16f, Cooldown = 2.6f, Count = 1, Spread = 40f, Radius = 0.9f, Speed = 8f, Range = 16f, Push = 7f, Lifetime = 3.5f, Tick = 0.5f };
                }),
                Weapon("Grumpy Cloud", garden, GardenArt.Thundercloud, w =>
                {
                    w.FullGame = true;
                    w.Price = 90;
                    w.Blurb = "Lightning for somebody. Nobody knows who";
                    w.BonusBlurb = "One more cloud!";
                    w.DrawHeight = 0f;
                    w.Behaviour = WeaponBehaviour.Strike;
                    w.BonusCount = 1;
                    w.LevelOne = new WeaponStats { Damage = 20f, Cooldown = 1.3f, Count = 1, Radius = 1.3f, Range = 14f, Push = 2f, Lifetime = 0.55f };
                })
            };

            CharmData[] charms =
            {
                Charm("Alarm Clock", garden, CharmStat.FireRate, 0.14f, "Weapons fire faster"),
                Charm("Spring Boots", garden, CharmStat.Binky, 0.1f, "Higher binkies"),
                Charm("Second Breakfast", garden, CharmStat.Hearts, 1f, "One more heart"),
                Charm("Lucky Foot", garden, CharmStat.ChestLuck, 8f, "Still attached. Better things in crates", 60),
                Charm("Big Ears", garden, CharmStat.PickUp, 0.35f, "Collects crumbs from further away", 25),
                Charm("Slippery Soap", garden, CharmStat.Slide, 0.15f, "Faster slides that knock vegetables over", 30, true),
                Charm("Angry Compost", garden, CharmStat.Crowd, 0.1f, "More vegetables, so more crumbs", 35, true),
                Charm("Giant Seeds", garden, CharmStat.Size, 0.1f, "Everything you throw is bigger", 50, true),
                Charm("Extra Helping", garden, CharmStat.Extra, 0.4f, "Often throws one more", 80, true),
                Charm("Snooze Button", garden, CharmStat.Snooze, 1f, "Get back up, once a run", 100, true)
            };

            WeaponData Weapons(string title) => weapons.First(w => w.Title == title);
            CharmData Charms(string title) => charms.First(c => c.Title == title);
            RecipeData[] recipes =
            {
                Recipe("The Whole Bunch", Weapons("Carrot Boomerang"), Charms("Big Ears"), garden, GardenArt.Carrot, r =>
                {
                    r.Blurb = "Carrots in every direction, out and back";
                    r.Spin = 900f;
                    r.LevelOne = new WeaponStats { Damage = 24f, Cooldown = 0.95f, Count = 8, Spread = 45f, Radius = 0.8f, Speed = 17f, Range = 10f, Returns = true };
                }),
                Recipe("Soup of the Day", Weapons("Watering Can"), Charms("Second Breakfast"), garden, GardenArt.Soup, r =>
                {
                    r.Blurb = "Great big dollops, and nobody asked for seconds";
                    r.Spin = 200f;
                    r.LevelOne = new WeaponStats { Damage = 26f, Cooldown = 1.2f, Count = 4, Spread = 34f, Radius = 0.9f, Widening = 2.6f, Speed = 13f, Range = 9f, Push = 11f };
                }),
                Recipe("Muddy Puddles", Weapons("Muddy Paws"), Charms("Spring Boots"), garden, GardenArt.Puddle, r =>
                {
                    r.Blurb = "Splash! Deep puddles that last";
                    r.DrawHeight = 0.06f;
                    r.Behaviour = WeaponBehaviour.Trail;
                    r.LevelOne = new WeaponStats { Damage = 27f, Cooldown = 0.26f, Count = 1, Radius = 2.3f, Lifetime = 5f, Tick = 0.45f };
                }),
                Recipe("Lucky Conker", Weapons("Acorn Sling"), Charms("Lucky Foot"), garden, GardenArt.Conker, r =>
                {
                    r.Blurb = "The champion. It bursts when it lands";
                    r.Spin = 700f;
                    r.LevelOne = new WeaponStats { Damage = 55f, Cooldown = 1.05f, Count = 3, Spread = 10f, Radius = 0.55f, Speed = 28f, Range = 21f, Push = 6f, MaxHits = 1, Blast = 2.2f };
                }),
                Recipe("Dandelion Clock", Weapons("Dandelion Puff"), Charms("Alarm Clock"), garden, GardenArt.DandelionSeed, r =>
                {
                    r.Blurb = "One puff and the seeds go everywhere";
                    r.DrawHeight = 0.8f;
                    r.Spin = 120f;
                    r.LevelOne = new WeaponStats { Damage = 13f, Cooldown = 1.25f, Count = 10, Spread = 36f, Radius = 0.5f, Speed = 5.5f, Range = 12f, Push = 2f, MaxHits = 1, Blast = 2.2f };
                }),
                Recipe("Angry Hive", Weapons("Bee Escort"), Charms("Angry Compost"), garden, GardenArt.Bee, r =>
                {
                    r.Blurb = "The bees have moved out. Their new house is furious";
                    r.DrawHeight = 0.9f;
                    r.Behaviour = WeaponBehaviour.Plant;
                    r.LevelOne = new WeaponStats { Damage = 24f, Cooldown = 3.6f, Count = 3, Spread = 30f, Radius = 0.55f, Speed = 12f, Range = 12f, Push = 2f, MaxHits = 2, Lifetime = 11f, Tick = 0.7f };
                }, GardenArt.Hive),
                Recipe("The Fishing Club", Weapons("Garden Gnome"), Charms("Extra Helping"), garden, GardenArt.Fish, r =>
                {
                    r.Blurb = "He brought his friends. They brought more fish";
                    r.Behaviour = WeaponBehaviour.Plant;
                    r.LevelOne = new WeaponStats { Damage = 28f, Cooldown = 3.4f, Count = 4, Spread = 16f, Radius = 0.5f, Speed = 18f, Range = 13f, Push = 4f, MaxHits = 2, Lifetime = 9f, Tick = 0.6f };
                }, GardenArt.FishingClub),
                Recipe("Clean Sweep", Weapons("Runaway Mower"), Charms("Slippery Soap"), garden, GardenArt.CleanSweep, r =>
                {
                    r.Blurb = "Somebody put soap in the mowers. All of them";
                    r.DrawHeight = 0.66f;
                    r.LevelOne = new WeaponStats { Damage = 55f, Cooldown = 2f, Count = 3, Spread = 40f, Radius = 1.7f, Speed = 15f, Range = 17f, Push = 8f, Returns = true };
                }),
                Recipe("The Big Skip", Weapons("Wheelie Bin"), Charms("Giant Seeds"), garden, GardenArt.BigSkip, r =>
                {
                    r.Blurb = "It has been outside the house for a month";
                    r.DrawHeight = 0.63f;
                    r.Behaviour = WeaponBehaviour.Roll;
                    r.LevelOne = new WeaponStats { Damage = 40f, Cooldown = 2f, Count = 3, Spread = 45f, Radius = 1.6f, Speed = 10f, Range = 18f, Push = 9f, Lifetime = 3.5f, Tick = 0.4f };
                }),
                Recipe("Rude Awakening", Weapons("Grumpy Cloud"), Charms("Snooze Button"), garden, GardenArt.RudeAwakening, r =>
                {
                    r.Blurb = "Everybody up! Lightning, and lots of it";
                    r.DrawHeight = 0f;
                    r.Behaviour = WeaponBehaviour.Strike;
                    r.LevelOne = new WeaponStats { Damage = 52f, Cooldown = 0.8f, Count = 4, Radius = 2f, Range = 15f, Push = 4f, Lifetime = 0.55f };
                })
            };

            EnemyData[] enemies =
            {
                Load<EnemyData>("Pea", e =>
                {
                    e.Title = "Pea";
                    e.Salad = Sculptor.Palette[(int)Swatch.Pea];
                    e.Weight = 10;
                }),
                Load<EnemyData>("Leek", e =>
                {
                    e.Title = "Leek";
                    e.Salad = Sculptor.Palette[(int)Swatch.LeekWhite];
                    e.Weight = 1;
                    e.FirstSeen = 0.12f;
                    e.Stats = new EnemyStats
                    {
                        Trick = EnemyTrick.Charge, Speed = 3.4f, Health = 28f, Size = 1.15f, Crumbs = 3,
                        ChargeRange = 10f, WindUpSeconds = 1f, ChargeSpeed = 13f, ChargeSeconds = 0.8f, RestSeconds = 1.2f
                    };
                }),
                Load<EnemyData>("Sprout", e =>
                {
                    e.Title = "Sprout";
                    e.Salad = Sculptor.Palette[(int)Swatch.Leaf];
                    e.Weight = 3;
                    e.FirstSeen = 0.06f;
                    e.Stats = new EnemyStats { Trick = EnemyTrick.Roll, Speed = 4.4f, Health = 14f, Size = 1.05f, Crumbs = 2, RollGain = 2f };
                }),
                Load<EnemyData>("Spud", e =>
                {
                    e.Title = "Spud";
                    e.Salad = Sculptor.Palette[(int)Swatch.Spud];
                    e.Weight = 10;
                    e.Stats = new EnemyStats { Speed = 4.1f, Health = 16f, Size = 1.2f, Crumbs = 1 };
                }),
                Load<EnemyData>("Half a Spud", e =>
                {
                    e.Title = "Half a Spud";
                    e.Salad = Sculptor.Palette[(int)Swatch.Cream];
                    // Only ever comes out of a whole one.
                    e.Weight = 0;
                    e.Stats = new EnemyStats { Speed = 5f, Health = 6f, Size = 0.85f, Crumbs = 1 };
                }),
                Load<EnemyData>("Onion", e =>
                {
                    e.Title = "Onion";
                    e.Salad = Sculptor.Palette[(int)Swatch.MarrowStripe];
                    e.Weight = 5;
                    e.FirstSeen = 0.08f;
                    e.Stats = new EnemyStats { Speed = 3.7f, Health = 24f, Size = 1.15f, Crumbs = 2 };
                    e.Leaves = new PatchStats { Radius = 2.4f, Seconds = 4f, Slows = 0.45f };
                }),
                Load<EnemyData>("Chilli", e =>
                {
                    e.Title = "Chilli";
                    e.Salad = Sculptor.Palette[(int)Swatch.Red];
                    e.Weight = 4;
                    e.FirstSeen = 0.22f;
                    e.Stats = new EnemyStats { Speed = 5.6f, Health = 11f, Size = 1f, Crumbs = 2 };
                    e.Leaves = new PatchStats { Radius = 0.8f, Seconds = 2.5f, Every = 0.3f, Hurts = true };
                }),
                Load<EnemyData>("Runner Bean", e =>
                {
                    e.Title = "Runner Bean";
                    e.Salad = Sculptor.Palette[(int)Swatch.Pea];
                    e.Weight = 8;
                    // Faster than Radish can walk, and it bursts at a touch.
                    e.Stats = new EnemyStats { Speed = 7.2f, Health = 5f, Size = 0.95f, Crumbs = 1 };
                }),
                Load<EnemyData>("Tomato", e =>
                {
                    e.Title = "Tomato";
                    e.Salad = Sculptor.Palette[(int)Swatch.Red];
                    e.Weight = 4;
                    e.FirstSeen = 0.08f;
                    e.Stats = new EnemyStats { Speed = 3.2f, Health = 26f, Size = 1.25f, Crumbs = 2 };
                    e.Leaves = new PatchStats { Radius = 1.7f, Seconds = 0.9f, Every = 4.5f, Hurts = true, Throws = 15f, Flight = 1.3f };
                }),
                Load<EnemyData>("Aubergine Knight", e =>
                {
                    e.Title = "Aubergine Knight";
                    e.Salad = Sculptor.Palette[(int)Swatch.Aubergine];
                    e.Weight = 4;
                    e.FirstSeen = 0.18f;
                    e.Stats = new EnemyStats { Speed = 3.8f, Health = 18f, Size = 1.25f, Crumbs = 3, Shield = 0.7f };
                })
            };
            EnemyData[] allotment = { enemies[0], enemies[1], enemies[2] };
            Fill(enemies[0], () => enemies[0].Mesh, m => enemies[0].Mesh = m, GardenArt.Pea);
            Fill(enemies[1], () => enemies[1].Mesh, m => enemies[1].Mesh = m, GardenArt.Leek);
            Fill(enemies[2], () => enemies[2].Mesh, m => enemies[2].Mesh = m, GardenArt.Sprout);
            Fill(enemies[3], () => enemies[3].Mesh, m => enemies[3].Mesh = m, GardenArt.Spud);
            Fill(enemies[3], () => enemies[3].SplitsInto, half => enemies[3].SplitsInto = half, () => enemies[4]);
            Fill(enemies[4], () => enemies[4].Mesh, m => enemies[4].Mesh = m, GardenArt.HalfSpud);

            Fill(enemies[5], () => enemies[5].Mesh, m => enemies[5].Mesh = m, GardenArt.Onion);
            Fill(enemies[5], () => enemies[5].Leaves.Mesh, m => enemies[5].Leaves.Mesh = m, GardenArt.OnionCloud);
            Fill(enemies[6], () => enemies[6].Mesh, m => enemies[6].Mesh = m, GardenArt.Chilli);
            Fill(enemies[6], () => enemies[6].Leaves.Mesh, m => enemies[6].Leaves.Mesh = m, GardenArt.Fire);
            Fill(enemies[7], () => enemies[7].Mesh, m => enemies[7].Mesh = m, GardenArt.RunnerBean);
            Fill(enemies[8], () => enemies[8].Mesh, m => enemies[8].Mesh = m, GardenArt.Tomato);
            Fill(enemies[8], () => enemies[8].Leaves.Mesh, m => enemies[8].Leaves.Mesh = m, GardenArt.TomatoSplat);
            Fill(enemies[8], () => enemies[8].Leaves.Thrown, m => enemies[8].Leaves.Thrown = m, GardenArt.TomatoThrown);
            Fill(enemies[8], () => enemies[8].Leaves.Mark, m => enemies[8].Leaves.Mark = m, GardenArt.LandingMark);
            Fill(enemies[9], () => enemies[9].Mesh, m => enemies[9].Mesh = m, GardenArt.AubergineKnight);

            BossData[] bosses = { Marrow(), Dog() }, canyonBosses = { Fox(), Ferret() }, greenhouseBosses = { Cat(), RideOnMower() };

            BunnyData[] bunnies =
            {
                Bunny("Radish", "Radish", BunnyArt.Radish, new BunnyAbility
                {
                    Title = "Show-off", Blurb = "Higher jumps, bigger twists", HigherBinky = 0.15f, WiderTwist = 1.5f, HarderFling = 0.6f
                }),
                Bunny("Tuzi", "Tuzi", () => BunnyArt.FromModel("Tuzi"), new BunnyAbility
                {
                    Title = "Look out!", Blurb = "Bigger thumps, ready sooner", FurtherThump = 2f, FewerDefeats = 6
                }),
                Bunny("Tokkie", "Tokkie", () => BunnyArt.FromModel("Tokkie"), new BunnyAbility
                {
                    Title = "Chilled", Blurb = "Rests sooner, heals faster", SoonerLoaf = 1f, QuickerHearts = 1f
                }),
                Bunny("Lop", "Pikachu", () => BunnyArt.FromModel("Lop"), new BunnyAbility
                {
                    Title = "Too cute", Blurb = "Vegetables slow down to gaze", GazeSlows = 0.2f, GazeWithin = 6f
                })
            };

            HatData[] hats =
            {
                Hat("Flowerpot", garden, GardenArt.FlowerpotHat, "Flop in the first minute", Feat.FlopWithin, 60),
                Hat("The Poo Hat", garden, GardenArt.PooHat, "Leave 50 droppings in one run", Feat.LeaveDroppings, 50),
                Hat("Molehill", garden, GardenArt.MolehillHat, "Dig 3 tunnels in one run", Feat.DigTunnels, 3),
                Hat("Slice of Marrow", garden, GardenArt.MarrowHat, "Beat a boss", Feat.BeatABoss),
                Hat("Saucepan", garden, GardenArt.SaucepanHat, "Make a recipe", Feat.MakeARecipe),
                Hat("Party Hat", garden, GardenArt.PartyHat, "Stay out until the Stampede", Feat.ReachTheStampede)
            };

            var content = Load<RunContent>("Run content", _ => { });
            content.Weapons = WithNew(content.Weapons, weapons);
            content.Charms = WithNew(content.Charms, charms);
            content.Recipes = WithNew(content.Recipes, recipes);
            content.Enemies = WithNew(content.Enemies, enemies);
            content.Bunnies = WithNew(content.Bunnies, bunnies);
            content.Hats = WithNew(content.Hats, hats);
            if (content.Map == null) content.Map = Allotment();
            if (content.Map.Bosses == null || content.Map.Bosses.Length == 0)
            {
                content.Map.Bosses = bosses;
                EditorUtility.SetDirty(content.Map);
            }
            if (content.Map.Enemies == null || content.Map.Enemies.Length == 0)
            {
                content.Map.Enemies = allotment;
                EditorUtility.SetDirty(content.Map);
            }
            Dress(content.Map, LandArt.Allotment);
            content.FullGameMaps = WithNew(content.FullGameMaps, new[] { Canyon(new[] { enemies[3], enemies[5], enemies[6] }, canyonBosses), Greenhouse(new[] { enemies[7], enemies[8], enemies[9] }, greenhouseBosses) });
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
            return content;
        }

        private static BossData Marrow()
        {
            var boss = Load<BossData>("The Marrow's Big Brother", b =>
            {
                b.Title = "The Marrow's Big Brother";
                b.Hello = "He looks cross. Jump the rings!";
                b.Ending = "Big Brother is salad";
                b.Salad = Sculptor.Palette[(int)Swatch.MarrowStripe];
                b.Steps = Array.Empty<Mesh>();
                b.Stats = new BossStats
                {
                    Health = 2300f, Radius = 1.8f, Speed = 3.6f, StalkSeconds = 2.2f, RingSpeed = 9f, RingReach = 15f, Crumbs = 60,
                    Moves = new[]
                    {
                        new BossMove { Trick = BossTrick.Leap, WindUpSeconds = 0.9f, Seconds = 0.7f, Reach = 9f, Times = 1, DizzySeconds = 1.8f },
                        new BossMove { Trick = BossTrick.Rush, WindUpSeconds = 0.9f, Seconds = 1.3f, Speed = 15f, Times = 1, DizzySeconds = 1.8f }
                    }
                };
            });
            Fill(boss, () => boss.Mesh, m => boss.Mesh = m, GardenArt.Marrow);
            return boss;
        }

        private static BossData Dog()
        {
            var boss = Load<BossData>("The Dog", b =>
            {
                b.Title = "The Dog";
                b.Hello = "He only wants to play. Mind out, and jump his barks!";
                b.Ending = "The Dog needs a nap";
                b.FullGame = true;
                b.Salad = Sculptor.Palette[(int)Swatch.Cream];
                b.Steps = new Mesh[2];
                b.Stats = new BossStats
                {
                    Health = 2300f, Radius = 1.7f, Speed = 4.2f, StalkSeconds = 1.6f, RingSpeed = 9f, RingReach = 13f, Crumbs = 60,
                    Moves = new[]
                    {
                        new BossMove { Trick = BossTrick.Rush, WindUpSeconds = 0.9f, Seconds = 0.8f, Speed = 17f, Times = 3, AgainSeconds = 0.8f, SkidSeconds = 0.5f, DizzySeconds = 1.8f },
                        new BossMove { Trick = BossTrick.Bark, WindUpSeconds = 0.8f, Seconds = 0.35f, Times = 3, AgainSeconds = 1f, DizzySeconds = 1.6f }
                    }
                };
            });
            BossMove[] moves = boss.Stats.Moves;
            Fill(boss, () => boss.Mesh, m => boss.Mesh = m, AnimalArt.DogStanding);
            Fill(boss, () => boss.Steps[0], m => boss.Steps[0] = m, AnimalArt.DogReaching);
            Fill(boss, () => boss.Steps[1], m => boss.Steps[1] = m, AnimalArt.DogGathered);
            Fill(boss, () => boss.Nap, m => boss.Nap = m, AnimalArt.DogNapping);
            Fill(boss, () => moves[0].Ready, m => moves[0].Ready = m, AnimalArt.DogBowing);
            Fill(boss, () => moves[1].Ready, m => moves[1].Ready = m, AnimalArt.DogBreathingIn);
            Fill(boss, () => moves[1].Doing, m => moves[1].Doing = m, AnimalArt.DogBarking);
            return boss;
        }

        private static BossData Fox()
        {
            var boss = Load<BossData>("The Fox", b =>
            {
                b.Title = "The Fox";
                b.Hello = "Tag! Watch which way he points, and jump his tail!";
                b.Ending = "The Fox is worn out";
                b.Salad = Sculptor.Palette[(int)Swatch.Carrot];
                b.Steps = new Mesh[2];
                b.Stats = new BossStats
                {
                    Health = 2300f, Radius = 1.4f, Speed = 5f, StalkSeconds = 1.4f, RingSpeed = 9f, RingReach = 9f, Crumbs = 60,
                    Moves = new[]
                    {
                        new BossMove { Trick = BossTrick.Rush, WindUpSeconds = 0.9f, Seconds = 0.4f, Speed = 18f, Times = 4, Zigzag = 50f, AgainSeconds = 0.4f, SkidSeconds = 0.15f, DizzySeconds = 1.8f },
                        new BossMove { Trick = BossTrick.Bark, WindUpSeconds = 0.8f, Seconds = 0.35f, Times = 2, AgainSeconds = 0.8f, DizzySeconds = 1.6f }
                    }
                };
            });
            BossMove[] moves = boss.Stats.Moves;
            Fill(boss, () => boss.Mesh, m => boss.Mesh = m, AnimalArt.FoxStanding);
            Fill(boss, () => boss.Steps[0], m => boss.Steps[0] = m, AnimalArt.FoxReaching);
            Fill(boss, () => boss.Steps[1], m => boss.Steps[1] = m, AnimalArt.FoxGathered);
            Fill(boss, () => boss.Nap, m => boss.Nap = m, AnimalArt.FoxNapping);
            Fill(boss, () => moves[0].Ready, m => moves[0].Ready = m, AnimalArt.FoxCrouching);
            Fill(boss, () => moves[1].Ready, m => moves[1].Ready = m, AnimalArt.FoxCoiled);
            Fill(boss, () => moves[1].Doing, m => moves[1].Doing = m, AnimalArt.FoxSwishing);
            return boss;
        }

        private static BossData Ferret()
        {
            var boss = Load<BossData>("The Ferret", b =>
            {
                b.Title = "The Ferret";
                b.Hello = "He digs too! Run from the wobbly molehill!";
                b.Ending = "The Ferret has gone to sleep in his own hole";
                b.Salad = Sculptor.Palette[(int)Swatch.Mud];
                b.Steps = new Mesh[2];
                b.Stats = new BossStats
                {
                    Health = 1900f, Radius = 1.3f, Speed = 5f, StalkSeconds = 1.3f, RingSpeed = 9f, RingReach = 9f, Crumbs = 60,
                    Moves = new[]
                    {
                        new BossMove { Trick = BossTrick.Burrow, WindUpSeconds = 0.9f, Seconds = 2.2f, Speed = 11f, Times = 2, AgainSeconds = 0.9f, DizzySeconds = 2f },
                        new BossMove { Trick = BossTrick.Rush, WindUpSeconds = 0.8f, Seconds = 0.28f, Speed = 13f, Times = 5, Zigzag = 70f, AgainSeconds = 0.45f, SkidSeconds = 0.1f, DizzySeconds = 1.6f }
                    }
                };
            });
            BossMove[] moves = boss.Stats.Moves;
            Fill(boss, () => boss.Mesh, m => boss.Mesh = m, AnimalArt.FerretStanding);
            Fill(boss, () => boss.Steps[0], m => boss.Steps[0] = m, AnimalArt.FerretStretched);
            Fill(boss, () => boss.Steps[1], m => boss.Steps[1] = m, AnimalArt.FerretHunched);
            Fill(boss, () => boss.Nap, m => boss.Nap = m, AnimalArt.FerretNapping);
            Fill(boss, () => moves[0].Ready, m => moves[0].Ready = m, AnimalArt.FerretDiving);
            Fill(boss, () => moves[1].Ready, m => moves[1].Ready = m, AnimalArt.FerretBristling);
            Fill(boss, () => moves[1].Doing, m => moves[1].Doing = m, AnimalArt.FerretDancing);
            return boss;
        }

        private static MapData Greenhouse(EnemyData[] enemies, BossData[] bosses) => Dress(Load<MapData>("The Midnight Greenhouse", map =>
        {
            map.Title = "The Midnight Greenhouse";
            map.Start = Piece("The doormat", "........\n.1....1.\n........\n........\n....r...\n........\n.1....1.\n........", "Greenhouse");
            map.Pieces = new[]
            {
                Piece("Potting benches", "........\n.######.\n........\n..c..s..\n........\n.######.\n...g....\n........", "Greenhouse"),
                Piece("Long beds", "........\n.22..22.\n.22..22.\n.2c..s2.\n.22..22.\n.22..22.\n...g....\n........", "Greenhouse"),
                Piece("Water butts", "........\n.#..#...\n......#.\n..#.c...\n.....#..\n.#.s....\n...g..#.\n........", "Greenhouse"),
                Piece("The big pot", "........\n..2222..\n.244442.\n.24c642.\n.246s42.\n.2444g2.\n..2222..\n........", "Greenhouse"),
                Piece("Aisles", "........\n.#.#..#.\n.#.#..#.\n.#c#.s#.\n.#.#..#.\n...#..#.\n.#...g..\n........", "Greenhouse"),
                Piece("Staging", "........\n.222222.\n.444444.\n.46c6s4.\n.444444.\n.222222.\n...g....\n........", "Greenhouse"),
                Piece("Corner bench", "........\n.#####..\n.#......\n.#.c....\n.#...##.\n.....##.\n..s.g...\n........", "Greenhouse"),
                Piece("Seed trays", "........\n.1.1.1..\n..c...1.\n.1.2.1..\n..1.s...\n.1.1.1..\n...g....\n........", "Greenhouse")
            };
            map.Enemies = enemies;
            map.Bosses = bosses;
        }), LandArt.Greenhouse);

        /// <summary>He follows, wiggles, and then jumps further than anybody else can.</summary>
        private static BossData Cat()
        {
            var boss = Load<BossData>("The Cat", b =>
            {
                b.Title = "The Cat";
                b.Hello = "When his bottom wiggles, run! Then jump!";
                b.Ending = "The Cat has found the warmest pot";
                b.Salad = Sculptor.Palette[(int)Swatch.White];
                b.Steps = new Mesh[2];
                b.Stats = new BossStats
                {
                    Health = 2300f, Radius = 1.4f, Speed = 4.4f, StalkSeconds = 1.6f, RingSpeed = 9f, RingReach = 9f, Crumbs = 60,
                    Moves = new[]
                    {
                        new BossMove { Trick = BossTrick.Leap, WindUpSeconds = 1.6f, Seconds = 0.55f, Reach = 20f, Times = 1, DizzySeconds = 1.8f },
                        new BossMove { Trick = BossTrick.Leap, WindUpSeconds = 0.9f, Seconds = 0.4f, Reach = 7f, Times = 3, AgainSeconds = 0.6f, DizzySeconds = 2f }
                    }
                };
            });
            BossMove[] moves = boss.Stats.Moves;
            Fill(boss, () => boss.Mesh, m => boss.Mesh = m, AnimalArt.CatSitting);
            Fill(boss, () => boss.Steps[0], m => boss.Steps[0] = m, AnimalArt.CatReaching);
            Fill(boss, () => boss.Steps[1], m => boss.Steps[1] = m, AnimalArt.CatGathered);
            Fill(boss, () => boss.Nap, m => boss.Nap = m, AnimalArt.CatNapping);
            for (int i = 0; i < moves.Length; i++)
            {
                int move = i;
                Fill(boss, () => moves[move].Ready, m => moves[move].Ready = m, AnimalArt.CatWiggling);
                Fill(boss, () => moves[move].Doing, m => moves[move].Doing = m, AnimalArt.CatPouncing);
            }
            return boss;
        }

        /// <summary>Up and down, up and down. It has to go round before it can come back.</summary>
        private static BossData RideOnMower()
        {
            var boss = Load<BossData>("The Ride-On Mower", b =>
            {
                b.Title = "The Ride-On Mower";
                b.Hello = "It turns like a bus. Get behind it!";
                b.Ending = "The Ride-On Mower has run out of petrol";
                b.Salad = Sculptor.Palette[(int)Swatch.Red];
                b.Steps = new Mesh[2];
                b.Stats = new BossStats
                {
                    Health = 2500f, Radius = 1.6f, Speed = 5f, TurnSpeed = 130f, StalkSeconds = 1.6f, RingSpeed = 9f, RingReach = 9f, Crumbs = 60,
                    Moves = new[]
                    {
                        new BossMove { Trick = BossTrick.Rush, WindUpSeconds = 1.3f, Seconds = 1.7f, Speed = 14f, Times = 4, AgainSeconds = 1.6f, SkidSeconds = 0.4f, DizzySeconds = 2.2f },
                        new BossMove { Trick = BossTrick.Bark, WindUpSeconds = 0.9f, Seconds = 0.9f, Times = 2, AgainSeconds = 0.6f, DizzySeconds = 1.6f }
                    }
                };
            });
            BossMove[] moves = boss.Stats.Moves;
            Fill(boss, () => boss.Mesh, m => boss.Mesh = m, () => GardenArt.RideOnMower(0));
            Fill(boss, () => boss.Steps[0], m => boss.Steps[0] = m, () => GardenArt.RideOnMower(0));
            Fill(boss, () => boss.Steps[1], m => boss.Steps[1] = m, () => GardenArt.RideOnMower(1));
            Fill(boss, () => boss.Nap, m => boss.Nap = m, GardenArt.RideOnMowerAsleep);
            for (int i = 0; i < moves.Length; i++)
            {
                int move = i;
                Fill(boss, () => moves[move].Ready, m => moves[move].Ready = m, GardenArt.RideOnMowerRevving);
            }
            Fill(boss, () => moves[0].Doing, m => moves[0].Doing = m, GardenArt.RideOnMowerMowing);
            return boss;
        }

        private static BunnyData Bunny(string file, string title, Func<BunnyBody> body, BunnyAbility ability)
        {
            var bunny = Load<BunnyData>($"Bunnies/{file}", b => b.Title = title);
            Fill(bunny, () => bunny.Body, b => bunny.Body = b, body);
            Fill(bunny, () => bunny.Icon, i => bunny.Icon = i, () => GardenArt.Portrait(file, bunny.Body));
            if (string.IsNullOrEmpty(bunny.Ability.Title))
            {
                bunny.Ability = ability;
                EditorUtility.SetDirty(bunny);
            }
            return bunny;
        }

        private static HatData Hat(string title, Material garden, Func<Mesh> mesh, string hint, Feat feat, int goal = 0)
        {
            var hat = Load<HatData>($"Hats/{title}", h => (h.Title, h.Hint, h.Feat, h.Goal) = (title, hint, feat, goal));
            Fill(hat, () => hat.Icon, i => hat.Icon = i, () => GardenArt.Icon(title, garden));
            Fill(hat, () => hat.Mesh, m => hat.Mesh = m, mesh);
            return hat;
        }

        private static MapData Allotment()
        {
            var map = Load<MapData>("The Allotment", m => m.Title = "The Allotment");
            map.Start = Piece("Start", "..1111..\n.1....1.\n1......1\n...r....\n........\n.#....#.\n........\n........");
            map.Pieces = new[]
            {
                Piece("Big hill", "........\n.123321.\n.24s542.\n.3566g3.\n.356653.\n.2455c2.\n.123321.\n........"),
                Piece("Jump ramp", "........\n.111111.\n.3333c3.\n.5s5555.\n.77g777.\n.555555.\n.222222.\n........"),
                Piece("Standing stones", "........\n.#..c.#.\n...#....\n....s...\n.#....#.\n...#g...\n.#....#.\n........"),
                Piece("Dell", "........\n.112211.\n.12..21.\n.1.cs.1.\n.1.g..1.\n.12..21.\n.112211.\n........"),
                Piece("Twin humps", "........\n.121....\n.242#...\n.1c1.121\n..#.2s42\n..g..121\n....#...\n........"),
                Piece("Vegetable beds", "........\n.222222.\n.2c2222.\n........\n.333333.\n.3s3g33.\n.111111.\n........"),
                Piece("Hide and seek", "........\n.##..##.\n.#c...#.\n....#...\n...#.s..\n.#....#.\n.##.g##.\n........"),
                Piece("Long ridge", "...11...\n..1221..\n.12c321.\n.2345s2.\n.123g21.\n..1221..\n...11...\n........")
            };
            EditorUtility.SetDirty(map);
            return map;
        }

        /// <summary>Passes, ledges and heaps. Everything is taller and closer together than on the Allotment.</summary>
        private static MapData Canyon(EnemyData[] enemies, BossData[] bosses) => Dress(Load<MapData>("Compost Canyon", map =>
        {
            map.Title = "Compost Canyon";
            map.Start = Piece("The bottom", "........\n.22..22.\n.2....1.\n...#....\n....r...\n.#....#.\n..1..1..\n........", "Canyon");
            map.Pieces = new[]
            {
                Piece("Gorge", "........\n.##..##.\n.#c..s#.\n.##..##.\n.##..##.\n.#....#.\n.##.g##.\n........", "Canyon"),
                Piece("Steaming heap", "........\n.222222.\n.244442.\n.24s642.\n.246c42.\n.2444g2.\n.222222.\n........", "Canyon"),
                Piece("Zigzag", "........\n.#####..\n..c.....\n.#####..\n..#####.\n....s.g.\n..#####.\n........", "Canyon"),
                Piece("High shelf", "........\n.666666.\n.66c6s6.\n.666666.\n.444444.\n.222222.\n...g....\n........", "Canyon"),
                Piece("Egg box", "........\n.2.2.2..\n..c..s..\n.2.2.2..\n........\n.2.g.2..\n..2.2.2.\n........", "Canyon"),
                Piece("Squeeze", "........\n.####...\n.###..s.\n.##..##.\n.c..###.\n...###..\n.g......\n........", "Canyon"),
                Piece("Long ledge", "........\n.244444.\n.2444c4.\n.244444.\n........\n.g...s..\n...##...\n........", "Canyon"),
                Piece("Corner of the bin", "........\n.######.\n.#c...#.\n.#..s.#.\n.#......\n.###.g#.\n........\n........", "Canyon")
            };
            map.Enemies = enemies;
            map.Bosses = bosses;
        }), LandArt.Canyon);

        /// <summary>Looks from before plants had a material of their own are out of date.</summary>
        private static MapData Dress(MapData map, Func<MapLook> look)
        {
            if (map.Look.Plants != null) return map;
            map.Look = look();
            EditorUtility.SetDirty(map);
            return map;
        }

        private static MapPieceData Piece(string name, string drawing, string folder = "Allotment") =>
            Load<MapPieceData>($"{folder}/{name}", p => p.Drawing = drawing);

        private static WeaponData Weapon(string title, Material garden, Func<Mesh> mesh, Action<WeaponData> first, Func<Mesh> planted = null)
        {
            var weapon = Load<WeaponData>(title, w =>
            {
                w.Title = title;
                first(w);
            });
            Draw(weapon, garden, mesh, planted);
            return weapon;
        }

        private static RecipeData Recipe(string title, WeaponData from, CharmData with, Material garden, Func<Mesh> mesh, Action<RecipeData> first, Func<Mesh> planted = null)
        {
            var recipe = Load<RecipeData>($"Recipes/{title}", r =>
            {
                r.Title = title;
                r.From = from;
                r.With = with;
                first(r);
            });
            Draw(recipe, garden, mesh, planted);
            return recipe;
        }

        private static void Draw(WeaponData weapon, Material garden, Func<Mesh> mesh, Func<Mesh> planted)
        {
            Fill(weapon, () => weapon.Mesh, m => weapon.Mesh = m, mesh);
            if (planted != null) Fill(weapon, () => weapon.Planted, m => weapon.Planted = m, planted);
            Fill(weapon, () => weapon.Icon, i => weapon.Icon = i, () => GardenArt.Icon(weapon.name, garden));
        }

        private static CharmData Charm(string title, Material garden, CharmStat stat, float amount, string blurb, int price = 0, bool fullGame = false)
        {
            var charm = Load<CharmData>(title, c =>
            {
                c.Title = title;
                c.Blurb = blurb;
                c.Stat = stat;
                c.AmountPerLevel = amount;
                c.Price = price;
                c.FullGame = fullGame;
            });
            Fill(charm, () => charm.Icon, i => charm.Icon = i, () => GardenArt.Icon(title, garden));
            return charm;
        }

        /// <summary>What is in a list already keeps its place, whoever put it there. Only what is missing goes on the end.</summary>
        public static T[] WithNew<T>(T[] now, T[] ours) where T : UnityEngine.Object => (now ?? Array.Empty<T>()).Union(ours).ToArray();

        private static T Load<T>(string name, Action<T> first) where T : ScriptableObject
        {
            string path = $"{Folder}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            first(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Fill<T>(ScriptableObject owner, Func<T> get, Action<T> set, Func<T> make) where T : UnityEngine.Object
        {
            if (get() != null) return;
            set(make());
            EditorUtility.SetDirty(owner);
        }
    }
}
