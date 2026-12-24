using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using UnityEditor;

namespace RadishRampage.Tests
{
    /// <summary>
    /// Whether one bunny is plainly the best. It plays whole runs for many minutes, so it only runs when it is asked for by name.
    /// </summary>
    [Explicit, Timeout(900000)]
    public class BunnyBalance
    {
        private const int Gardens = 24;

        // -1 is a bunny with no ability.
        [Test]
        public void TheSameGardensWith([Values(-1, 0, 1, 2, 3)] int bunny, [Values] BurrowTests.Has has, [Values(0, 1, 2, 3)] int batch)
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            BunnyAbility ability = bunny < 0 ? default : content.Bunnies[bunny].Ability;
            int beaten = 0;
            var ends = new float[Gardens];
            var defeats = new int[Gardens];
            float rested = 0f;
            int twists = 0, thumps = 0;
            for (int garden = 0; garden < Gardens; garden++)
            {
                using var run = new Run(content, (ulong)(batch * Gardens + garden + 1), Run.FullLength, Assists.None, BurrowTests.Items(content, has)) { Ability = ability };
                using var bot = new RunBot(run) { SeekGateAt = 300f, Rests = true, Twists = true };
                bot.PlayUntil(() =>
                {
                    if (run.Phase == RunPhase.Choosing) return false;
                    if (run.IsLoafing) rested += RunBot.Dt;
                    if ((run.Events & RunEvents.Twist) != 0) twists++;
                    if ((run.Events & RunEvents.Thump) != 0) thumps++;
                    return run.Phase == RunPhase.Over || run.Phase == RunPhase.Won;
                }, 900f);
                if (run.BossBeaten) beaten++;
                ends[garden] = run.Clock;
                defeats[garden] = run.Defeats;
            }
            string name = bunny < 0 ? "Nobody" : content.Bunnies[bunny].Title;
            TestContext.WriteLine($"BALANCE {name} {has} {batch}: boss beaten in {beaten} of {Gardens}, middle run {ends.OrderBy(e => e).ElementAt(Gardens / 2):0} s, middle splats {defeats.OrderBy(d => d).ElementAt(Gardens / 2)}, a run rests {rested / Gardens:0.0} s, twists {twists / (float)Gardens:0} and thumps {thumps / (float)Gardens:0.0}, ends {string.Join(" ", ends.Select(e => $"{e:0}"))}");
        }
    }
}
