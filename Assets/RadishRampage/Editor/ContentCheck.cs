using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadishRampage.Rules;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace RadishRampage.EditorTools
{
    /// <summary>Fails a build when a data file has a missing mesh, picture, sound, name or number.</summary>
    public sealed class ContentCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            List<string> problems = content == null ? new List<string> { $"{ContentBuilder.ContentPath} is missing" } : Problems(content);
            problems.AddRange(Unreadable());
            problems.AddRange(Unwritten());
            if (problems.Count > 0) throw new BuildFailedException("Content problems:\n" + string.Join("\n", problems));

            // A parent says yes to every recorded voice before it leaves the house, so name them all.
            string[] ours = SoundBank.Load().OurFiles.ToArray();
            if (ours.Length > 0) Debug.LogWarning($"This build has {ours.Length} of the family's own sounds in it: {string.Join(", ", ours)}");
        }

        /// <summary>Files in the family's folder that Unity cannot play.</summary>
        public static IEnumerable<string> Unreadable() =>
            Directory.EnumerateFiles(GardenSounds.OursFolder)
                .Where(file => !Path.GetFileName(file).StartsWith(".") && Path.GetExtension(file) != ".meta" && AssetDatabase.LoadAssetAtPath<AudioClip>(file) == null)
                .Where(file => !File.Exists(VoiceMemos.CopyOf(file)))
                .Select(file => $"{Path.GetFileName(file)}: Unity cannot play this kind of file. Save it as WAV or MP3");

        /// <summary>What is wrong with the words in the credits, on the page about the game and in the small print.</summary>
        public static IEnumerable<string> Unwritten() =>
            new[] { CreditsScreen.Credits, CreditsScreen.About, CreditsScreen.SmallPrint }.SelectMany(page => Unwritten(page, Resources.Load<TextAsset>(page)?.text));

        public static IEnumerable<string> Unwritten(string page, string text)
        {
            string[] groups = CreditsScreen.Groups(text ?? "");
            if (groups.Length == 0) return new[] { $"{page}.txt: has no words. It belongs in Assets/RadishRampage/Resources" };
            var font = AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/RadishRampage/UI/GameFont.asset");
            return string.Concat(groups).Distinct().Where(letter => letter != '\n' && !font.HasCharacter(letter))
                .Select(letter => $"{page}.txt: the game's letters have no {letter}. Leave it out, or add it in SceneBuilder.BuildFont and choose Rebuild fonts");
        }

        /// <param name="sounds">What there is to hear. Left out, it is everything in the project.</param>
        public static List<string> Problems(RunContent content, SoundBank sounds = null)
        {
            var problems = new List<string>();
            void Need(bool good, Object owner, string what)
            {
                if (!good) problems.Add($"{(owner != null ? owner.name : "Run content")}: {what}");
            }

            Need(content.Weapons.Length > 0, content, "needs a starter weapon");
            Need(content.Weapons.Length <= ItemSet.MostOfAKind && content.Charms.Length <= ItemSet.MostOfAKind, content, $"has more than {ItemSet.MostOfAKind} weapons or charms");
            if (content.Weapons.Length > 0 && content.Weapons[0] != null) Need(content.Weapons[0].Price == 0 && !content.Weapons[0].FullGame, content.Weapons[0], "is the starter weapon, so it must be free");
            foreach (IGrouping<string, EnemyData> same in content.Enemies.Where(e => e != null).GroupBy(e => e.Title))
                Need(same.Count() == 1, content, $"has {same.Count()} vegetables called {same.Key}");

            foreach (WeaponData w in content.Weapons)
            {
                Need(w != null, content, "has an empty weapon slot");
                if (w == null) continue;
                Need(!string.IsNullOrWhiteSpace(w.BonusBlurb), w, "has no bonus words");
                CheckWeapon(w);
            }

            var used = new HashSet<WeaponData>();
            foreach (RecipeData r in content.Recipes)
            {
                Need(r != null, content, "has an empty recipe slot");
                if (r == null) continue;
                Need(r.From != null && content.Weapons.Contains(r.From), r, "needs a weapon from the list to be made from");
                Need(r.With != null && content.Charms.Contains(r.With), r, "needs a charm from the list to go with");
                if (r.From != null) Need(used.Add(r.From), r, $"uses {r.From.Title}, which is already in another recipe");
                CheckWeapon(r);
            }

            void CheckWeapon(WeaponData w)
            {
                Named(w, w.Title, w.Blurb);
                Need(w.Mesh != null, w, "has no mesh");
                Need(w.Icon != null, w, "has no picture");
                Need(w.Price >= 0, w, "has a price below 0");
                WeaponStats s = w.LevelOne;
                Need(s.Damage > 0f && s.Cooldown > 0f && s.Radius > 0f && s.Count > 0, w, "needs damage, cooldown, radius and count above 0");
                if (w.Behaviour != WeaponBehaviour.Trail) Need(s.Range > 0f, w, "needs a range above 0");
                if (w.Behaviour != WeaponBehaviour.Trail && w.Behaviour != WeaponBehaviour.Strike) Need(s.Speed > 0f, w, "needs a speed above 0");
                if (w.Behaviour != WeaponBehaviour.Throw && w.Behaviour != WeaponBehaviour.Orbit) Need(s.Lifetime > 0f, w, "needs a lifetime above 0");
                if (w.Behaviour == WeaponBehaviour.Trail || w.Behaviour == WeaponBehaviour.Plant || w.Behaviour == WeaponBehaviour.Roll) Need(s.Tick > 0f, w, "needs a tick above 0");
                Need((w.Behaviour == WeaponBehaviour.Plant) == (w.Planted != null), w, "needs a planted mesh if it is planted, and none if it is not");
                if (s.Blast > 0f) Need(s.MaxHits > 0, w, "pops when it is used up, so it needs a most hits above 0");
            }

            foreach (CharmData c in content.Charms)
            {
                Need(c != null, content, "has an empty charm slot");
                if (c == null) continue;
                Named(c, c.Title, c.Blurb);
                Need(c.Icon != null, c, "has no picture");
                Need(c.Price >= 0, c, "has a price below 0");
                Need(c.AmountPerLevel > 0f, c, "needs an amount above 0");
            }

            foreach (EnemyData e in content.Enemies)
            {
                Need(e != null, content, "has an empty enemy slot");
                if (e == null) continue;
                Named(e, e.Title, "-");
                Need(e.Mesh != null, e, "has no mesh");
                Need(e.Stats.Speed > 0f && e.Stats.Health > 0f && e.Stats.Size > 0f && e.Stats.Crumbs > 0, e, "needs speed, health, size and crumbs above 0");
                Need(e.Stats.Shield >= 0f && e.Stats.Shield <= 0.9f, e, "needs a shield between 0 and 0.9, or nothing would ever get through it");
                if (e.SplitsInto != null) Need(e.SplitsInto.SplitsInto == null && content.Enemies.Any(half => half != null && half.Title == e.SplitsInto.Title), e, "splits into something that splits again, or that is not in the run content");
                Need(content.Maps.Where(map => map != null).SelectMany(map => map.Enemies).Any(grown => grown != null && (grown.Title == e.Title || grown.SplitsInto != null && grown.SplitsInto.Title == e.Title)), e, "grows on no map, so it would never be met");
                if (e.Leaves.Radius > 0f)
                    Need(e.Leaves.Mesh != null && e.Leaves.Seconds > Run.PatchWarning * 2f && e.Leaves.Slows <= 0.8f && (e.Leaves.Hurts || e.Leaves.Slows > 0f),
                        e, "leaves something behind, so that needs a mesh, more than 0.8 seconds, and either to hurt or to slow Radish by up to 0.8");
                if (e.Leaves.Throws > 0f || e.Leaves.Flight > 0f)
                    Need(e.Leaves.Throws > 0f && e.Leaves.Flight >= 0.8f && e.Leaves.Every > 0f && e.Leaves.Thrown != null && e.Leaves.Mark != null,
                        e, "throws what it leaves, so that needs a range, at least 0.8 seconds in the air, seconds between throws, something to fly and a mark");
                if (e.Stats.Trick == EnemyTrick.Charge)
                    Need(e.Stats.ChargeRange > 0f && e.Stats.WindUpSeconds > 0f && e.Stats.ChargeSpeed > 0f && e.Stats.ChargeSeconds > 0f && e.Stats.RestSeconds > 0f,
                        e, "charges, so every charge number must be above 0");
            }

            foreach (EnemyData e in content.Enemies)
                if (e != null && e.Stats.Trick == EnemyTrick.Roll) Need(e.Stats.RollGain > 0f, e, "rolls, so it needs a roll gain above 0");

            Need(content.Map != null, content, "has no map");
            foreach (MapData map in content.Maps)
                if (map != null) CheckMap(map);
            Need(content.FullGameMaps.All(map => map != null), content, "has an empty map slot");

            Need(content.Bunnies.Length > 0, content, "needs a bunny to play as");
            foreach (BunnyData b in content.Bunnies)
            {
                Need(b != null, content, "has an empty bunny slot");
                if (b == null) continue;
                Named(b, b.Title, "-");
                Need(!string.IsNullOrEmpty(b.Ability.Title) && !string.IsNullOrEmpty(b.Ability.Blurb), b, "needs an ability with a title and a blurb");
                Need(b.Body != null, b, "has no body");
                Need(b.Body == null || b.Body.Hat != null, b, "has nowhere to put a hat");
                Need(b.Icon != null, b, "has no picture");
            }

            foreach (HatData h in content.Hats)
            {
                Need(h != null, content, "has an empty hat slot");
                if (h == null) continue;
                Named(h, h.Title, h.Hint);
                Need(h.Mesh != null, h, "has no mesh");
                Need(h.Icon != null, h, "has no icon");
                Need(h.Goal > 0 || h.Feat is Feat.BeatABoss or Feat.MakeARecipe or Feat.ReachTheStampede, h, "needs a goal above 0");
            }

            sounds ??= SoundBank.Load();
            foreach (string noise in Noises.All(content))
                if (sounds.Find(noise).Count == 0) problems.Add($"{noise}: has no sound. Put a file called {noise}.wav in {GardenSounds.OursFolder}");
            foreach (string file in sounds.Misspelt(content))
                problems.Add($"{file}: nothing is called that. The names are {string.Join(", ", Noises.All(content))}");

            RunTuning rules = content.Tuning;
            Need(rules.GrazeSeconds > 0f && rules.MostDroppings > 0 && rules.DroppingBlast > 0f && rules.DroppingDamage > 0f, content, "needs graze seconds, most droppings, blast and damage above 0");
            Need(rules.DigInSeconds > 0f && rules.DigSeconds > 0f && rules.DigSpeed > 0f, content, "needs dig-in seconds, dig seconds and dig speed above 0");
            Need(rules.Tunnels.LengthPercent > 0 && rules.Tunnels.MostInARun >= TunnelRules.NoLimit, content, "needs a tunnel length percent above 0, and -1 or more tunnels in a run");
            Need(rules.AssistHearts > 0 && rules.AssistEnemyPace > 0f && rules.AssistEnemyPace < 1f, content, "needs assist hearts above 0, and an assist enemy pace between 0 and 1");

            return problems;

            void CheckMap(MapData map)
            {
                Named(map, map.Title, "-");
                Need(map.Enemies.Length > 0 && map.Enemies.All(grown => grown != null && content.Enemies.Any(e => e != null && e.Title == grown.Title)), map, "grows something that is not a vegetable in the run content");
                Need(content.Enemies.Any(e => e != null && e.FirstSeen <= 0f && e.Weight > 0 && map.Enemies.Any(grown => grown != null && grown.Title == e.Title)), map, "needs a vegetable that appears from the start");
                CheckPiece(map, map.Start, true);
                Need(map.Pieces.Length > 0, map, "needs at least one piece");
                foreach (MapPieceData piece in map.Pieces) CheckPiece(map, piece, false);
                Need(map.Bosses.Length > 0 && map.Bosses.All(boss => boss != null) && !map.Bosses[0].FullGame, map, "needs a boss, and the first must be for everybody who can play here");
                foreach (BossData boss in map.Bosses)
                    if (boss != null) CheckBoss(boss);
                MapLook look = map.Look;
                Need(look.Ground != null && look.Walls != null && look.Sky != null, map, "needs a ground, walls and a sky");
                Need(new[] { look.Ground, look.Walls }.All(land => land == null || land.shader.name == LandArt.LandShader && !ShaderUtil.ShaderHasError(land.shader)), map, "has ground or walls that cannot fade when they hide Radish");
                Need(look.Tuft != null && look.Tree != null && look.OtherTree != null && look.Fence != null && look.Flowers.Length == 3 && look.Flowers.All(flower => flower != null), map, "needs a tuft, three flowers, two trees and a fence");
                Need(look.Plants != null && !ShaderUtil.ShaderHasError(look.Plants.shader) && look.Stone != null && look.Behind.All(thing => thing != null), map, "needs a material for its plants, a stone, and nothing missing from what stands behind the fence");
                Need(look.SunStrength > 0f && look.Haze.a > 0f, map, "needs a sun and a haze");
            }

            void CheckBoss(BossData boss)
            {
                Named(boss, boss.Title, "-");
                Need(!string.IsNullOrWhiteSpace(boss.Hello) && !string.IsNullOrWhiteSpace(boss.Ending), boss, "needs words for when it wakes and when it is beaten");
                Need(boss.Mesh != null, boss, "has no mesh");
                Need(boss.Steps.Length != 1 && boss.Steps.All(step => step != null), boss, "needs two steps, or none if it rolls");
                BossStats s = boss.Stats;
                Need(s.TurnSpeed >= 0f, boss, "needs a turning speed of 0 or more");
                Need(s.Health > 0f && s.Radius > 0f && s.Speed > 0f && s.StalkSeconds > 0f && s.Crumbs > 0, boss, "needs health, radius, speed, stalk seconds and crumbs above 0");
                Need(s.Moves.Length > 0, boss, "needs a move");
                foreach (BossMove move in s.Moves)
                {
                    Need(move.WindUpSeconds > 0f && move.Seconds > 0f && move.Times > 0 && move.DizzySeconds > 0f, boss, $"{move.Trick}: needs wind-up seconds, seconds, times and dizzy seconds above 0");
                    if (move.Times > 1) Need(move.AgainSeconds > 0f, boss, $"{move.Trick}: happens more than once, so it needs again seconds above 0");
                    if (move.Trick == BossTrick.Rush || move.Trick == BossTrick.Burrow) Need(move.Speed > 0f, boss, $"{move.Trick}: needs a speed above 0");
                    if (move.Trick == BossTrick.Burrow) Need(move.Seconds > Boss.SurfaceWarning * 2f, boss, $"{move.Trick}: needs more than {Boss.SurfaceWarning * 2f} seconds, because it stands still at the end");
                    if (move.Trick == BossTrick.Rush) continue;
                    Need(s.RingSpeed > 0f && s.RingReach > s.Radius, boss, $"{move.Trick}: sends out a ring, so it needs a ring speed, and a ring reach beyond its radius");
                    if (move.Trick == BossTrick.Leap) Need(move.Reach > 0f, boss, $"{move.Trick}: needs a reach above 0");
                    if (move.Times > 1) Need(move.Seconds + move.AgainSeconds > (s.RingReach - s.Radius) / s.RingSpeed, boss, $"{move.Trick}: needs longer again seconds, so that each ring is gone before the next");
                }
            }

            void CheckPiece(MapData map, MapPieceData piece, bool isStart)
            {
                Need(piece != null, map, "has an empty piece slot");
                if (piece == null) return;
                if (!MapPiece.TryRead(piece.Drawing, isStart, out MapPiece read, out string problem)) Need(false, piece, problem);
                else if (!isStart) CheckMarks(map, piece, read);
            }

            // The drawing may join up on paper and still be too steep once the ground is smoothed.
            void CheckMarks(MapData kind, MapPieceData piece, MapPiece read)
            {
                if (kind.Start == null || !MapPiece.TryRead(kind.Start.Drawing, true, out MapPiece start, out _)) return;
                var steep = new SortedSet<char>();
                for (ulong seed = 0; seed < 6; seed++)
                {
                    using var map = new GardenMap(MapLayout.Build(start, new[] { read }, seed));
                    if (map.Chests.Any(map.IsOutOfReach)) steep.Add('c');
                    if (map.Shrines.Any(map.IsOutOfReach)) steep.Add('s');
                    if (map.IsOutOfReach(map.Gate)) steep.Add('g');
                }
                foreach (char mark in steep) Need(false, piece, $"the ground at '{mark}' is too steep. Give it neighbours of about the same height");
            }

            void Named(Object owner, string title, string blurb) =>
                Need(!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(blurb), owner, "has no name or description");
        }
    }
}
