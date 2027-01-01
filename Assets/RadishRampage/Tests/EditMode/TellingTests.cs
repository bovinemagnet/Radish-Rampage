using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    /// <summary>One run on a host and a copy of it on a friend's phone, with nothing but bytes in between.</summary>
    public class TellingTests
    {
        private RunContent _content;

        [OneTimeSetUp]
        public void Load() => _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);

        /// <summary>A host with one friend. Messages take a while each way, like on a real network.</summary>
        private sealed class Pair : IDisposable
        {
            private readonly RunNews _news = new RunNews(2);
            private readonly Queue<(int due, byte[] bytes)> _toFriend = new Queue<(int, byte[])>();
            private readonly Queue<(int due, RunInput input)> _toHost = new Queue<(int, RunInput)>();
            private readonly Queue<(int due, int card)> _picks = new Queue<(int, int)>();
            private readonly int _delay;
            private readonly int _every;
            private readonly int _wobble;
            private SeededRandom _random = new SeededRandom(5, 0);
            private int _step;
            private int _lastDue;

            public readonly Run Host;
            public readonly Run Friend;
            public readonly RunBot HostBot;
            public readonly RunBot FriendBot;
            public RunEvents HostSaw, FriendSaw;
            public int LargestMessage;
            public bool FriendStepped;

            /// <param name="delay">Steps that a message takes to arrive.</param>
            /// <param name="every">Steps between two messages from the host.</param>
            /// <param name="wobble">Steps that a message from the host can take longer than that. They still come in order.</param>
            public Pair(RunContent content, ulong seed, int delay, int every, float length = Run.FullLength, int wobble = 0)
            {
                _wobble = wobble;
                Host = new Run(content, seed, length, players: 2);
                Friend = new Run(content, seed, length, players: 2, me: 1);
                Friend.FollowHost();
                _delay = delay;
                _every = every;
                HostBot = new RunBot(Host) { SeekGateAt = 200f };
                FriendBot = new RunBot(Friend);
            }

            public RunPlayer FriendOnHost => Host.Players[1];

            public static byte[] Tell(Run host, RunNews news)
            {
                using var stream = new MemoryStream();
                using var to = new BinaryWriter(stream);
                host.Tell(to, news);
                news.Clear();
                return stream.ToArray();
            }

            public void Step(RunInput? hostWants = null, RunInput? friendWants = null)
            {
                _step++;
                while (_toHost.Count > 0 && _toHost.Peek().due <= _step) FriendOnHost.Ask(_toHost.Dequeue().input, RunBot.Dt);
                while (_picks.Count > 0 && _picks.Peek().due <= _step) Host.Choose(FriendOnHost, _picks.Dequeue().card);
                if (Host.Phase == RunPhase.Playing)
                {
                    Host.Step(hostWants ?? HostBot.Think(), RunBot.Dt);
                    HostSaw |= Host.Events;
                    _news.Gather(Host);
                }
                else if (Host.Me.IsChoosing) Host.Choose(HostBot.PickCard());
                else Host.StayForStampede();

                if (_step % _every == 0)
                {
                    byte[] told = Tell(Host, _news);
                    LargestMessage = math.max(LargestMessage, told.Length);
                    _lastDue = math.max(_lastDue, _step + _delay + _random.NextInt(_wobble + 1));
                    _toFriend.Enqueue((_lastDue, told));
                }
                while (_toFriend.Count > 0 && _toFriend.Peek().due <= _step)
                {
                    using var from = new BinaryReader(new MemoryStream(_toFriend.Dequeue().bytes));
                    Assert.IsTrue(Friend.Hear(from));
                    Assert.AreEqual(from.BaseStream.Length, from.BaseStream.Position, "all of it was read");
                }

                RunInput input = friendWants ?? FriendBot.Think();
                if (Friend.Phase == RunPhase.Playing) _toHost.Enqueue((_step + _delay, input));
                else if (Friend.Me.IsChoosing)
                {
                    int card = FriendBot.PickCard();
                    Friend.Choose(card);
                    _picks.Enqueue((_step + _delay, card));
                }
                FriendStepped = Friend.Phase == RunPhase.Playing || Friend.HasNews;
                if (!FriendStepped) return;
                Friend.Step(input, RunBot.Dt);
                FriendSaw |= Friend.Events;
            }

            public void Dispose()
            {
                HostBot.Dispose();
                FriendBot.Dispose();
                Host.Dispose();
                Friend.Dispose();
            }
        }

        [Test]
        public void AFriendSeesTheSameGarden()
        {
            using var pair = new Pair(_content, 3, 0, 1);
            Autopilot.FillLoadout(pair.Host.Loadout, _content, "Bee Escort", "Runaway Mower", "Garden Gnome");
            for (int i = 0; i < 90f / RunBot.Dt; i++) pair.Step();
            Run host = pair.Host, friend = pair.Friend;

            Assert.AreEqual(host.Clock, friend.Clock, 0.1f);
            Assert.AreEqual(host.Defeats, friend.Defeats);
            Assert.AreEqual(host.Experience.Level, friend.Experience.Level);
            Assert.AreEqual(host.Swarm.Count, friend.Swarm.Count);
            for (int i = 0; i < host.Swarm.Count; i++)
            {
                Assert.AreEqual(host.Swarm.Kinds[i], friend.Swarm.Kinds[i]);
                Assert.Less(math.distance(host.Swarm.Positions[i], friend.Swarm.Positions[i]), 1f, $"vegetable {i}");
            }
            // Eating is shown a step early on the copy.
            Assert.AreEqual(host.Crumbs.Count, friend.Crumbs.Count, 4);
            Assert.AreEqual(host.Patches.Count, friend.Patches.Count, 1);
            for (int i = 0; i < 2; i++)
            {
                RunPlayer real = host.Players[i], seen = friend.Players[i];
                Assert.AreEqual((real.Hearts, real.MaxHearts, real.Defeats, real.DroppingsMade), (seen.Hearts, seen.MaxHearts, seen.Defeats, seen.DroppingsMade));
                CollectionAssert.AreEqual(real.Loadout.Weapons, seen.Loadout.Weapons);
                CollectionAssert.AreEqual(real.Loadout.Charms, seen.Loadout.Charms);
                Assert.Less(math.distance(real.Radish.Position, seen.Radish.Position), 0.5f);
                Assert.Greater(real.DamageBy(0), 0f);
                Assert.AreEqual(real.DamageBy(0), seen.DamageBy(0));
                Assert.AreEqual(real.Projectiles.Count, seen.Projectiles.Count, 6, $"things thrown by {i}");
            }
        }

        /// <summary>How evenly things move from one step to the next: what the eye sees as a twitch when it does not.</summary>
        private sealed class Steadiness
        {
            private readonly Dictionary<int, (float2 place, float2 speed)> _last = new Dictionary<int, (float2, float2)>();
            private readonly List<float> _changes = new List<float>();

            public void Look(Swarm swarm)
            {
                var now = new Dictionary<int, (float2, float2)>();
                for (int i = 0; i < swarm.Count; i++)
                {
                    float2 place = ((float3)swarm.Poses[i].GetPosition()).xz;
                    int name = swarm.Names[i];
                    bool known = _last.TryGetValue(name, out (float2 place, float2 speed) last) && math.distance(last.place, place) < 2f;
                    float2 speed = known ? (place - last.place) / RunBot.Dt : math.NAN;
                    if (known && math.all(math.isfinite(last.speed))) _changes.Add(math.distance(speed, last.speed));
                    now[name] = (place, speed);
                }
                _last.Clear();
                foreach (KeyValuePair<int, (float2, float2)> one in now) _last.Add(one.Key, one.Value);
            }

            /// <summary>The change of speed from one step to the next, in m/s, that only one in so many goes over.</summary>
            public float WorstOf(int oneIn)
            {
                _changes.Sort();
                return _changes[_changes.Count - 1 - _changes.Count / oneIn];
            }
        }

        [Test]
        public void TheCrowdWalksAsSteadilyOnAFriendsPhone()
        {
            using var pair = new Pair(_content, 3, 1, 2, wobble: 2);
            var host = new Steadiness();
            var friend = new Steadiness();
            for (int i = 0; i < 60f / RunBot.Dt; i++)
            {
                pair.Step();
                if (pair.Host.Phase == RunPhase.Playing) host.Look(pair.Host.Swarm);
                if (pair.FriendStepped) friend.Look(pair.Friend.Swarm);
            }
            TestContext.WriteLine($"host {host.WorstOf(20):0.00} {host.WorstOf(100):0.00}, friend {friend.WorstOf(20):0.00} {friend.WorstOf(100):0.00} m/s");
            Assert.Less(friend.WorstOf(20), host.WorstOf(20) + 0.6f);
            Assert.Less(friend.WorstOf(100), host.WorstOf(100) + 1.5f);
        }

        /// <summary>Every word from the host has the whole crowd in it, and only the new ones are new.</summary>
        [Test]
        public void AVegetableGrowsOnlyOnceOnAFriendsPhone()
        {
            using var pair = new Pair(_content, 3, 2, 3);
            var firstSeen = new Dictionary<int, float>();
            var places = new Dictionary<int, float2>();
            int grew = 0;
            while (pair.Host.Clock < 20f)
            {
                pair.Step();
                if (!pair.FriendStepped || pair.Friend.Phase != RunPhase.Playing) continue;
                Swarm swarm = pair.Friend.Swarm;
                var here = new HashSet<int>();
                for (int i = 0; i < swarm.Count; i++)
                {
                    // A name is used again once its owner has been splatted.
                    int name = swarm.Names[i] << 8 | swarm.Kinds[i];
                    here.Add(name);
                    float share = swarm.Poses[i].lossyScale.y / _content.Enemies[swarm.Kinds[i]].Stats.Size;
                    // One that has been left far behind comes up again near her.
                    if (places.TryGetValue(name, out float2 was) && math.distance(was, swarm.Positions[i]) > 10f) firstSeen.Remove(name);
                    places[name] = swarm.Positions[i];
                    if (!firstSeen.ContainsKey(name))
                    {
                        firstSeen[name] = pair.Friend.Clock;
                        if (share < 0.5f) grew++;
                    }
                    else if (pair.Friend.Clock - firstSeen[name] > Swarm.SproutSeconds + 0.1f) Assert.Greater(share, 0.6f, $"{name} at {pair.Friend.Clock:0.00}, seen since {firstSeen[name]:0.00}");
                }
                foreach (int gone in firstSeen.Keys.Where(name => !here.Contains(name)).ToArray()) firstSeen.Remove(gone);
            }
            Assert.Greater(grew, 10);
        }

        [Test]
        public void AVegetableKeepsItsSizeAndNameWhenAnotherIsSplatted()
        {
            var ground = new HeightField(33, 1f, Unity.Collections.Allocator.Persistent);
            using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { new EnemyStats { Health = 1f, Speed = 0f, Size = 1f } }, 8);
            for (int i = 0; i < 5; i++) swarm.Add(0, new float2(i * 2f - 4f, 6f), 1f, grown: i != 1);
            swarm.Schedule(ground, new float3(0f, 0f, -10f), 0f, 1f, 1e-4f).Complete();
            int name = swarm.Names[4];
            Matrix4x4 before = swarm.Poses[4];
            swarm.Defeated.Add(new Defeat { Index = 1 });
            swarm.RemoveDefeated();
            swarm.Schedule(ground, new float3(0f, 0f, -10f), 0f, 1f, 1e-4f).Complete();
            Assert.AreEqual(name, swarm.Names[1], "the last one fills the gap");
            for (int row = 0; row < 3; row++)
                for (int column = 0; column < 4; column++) Assert.AreEqual(before[row, column], swarm.Poses[1][row, column], 0.01f);
            swarm.Add(0, new float2(0f, 0f), 1f);
            CollectionAssert.AllItemsAreUnique(Enumerable.Range(0, swarm.Count).Select(i => (int)swarm.Names[i]));
            ground.Dispose();
        }

        /// <summary>The host's crowd comes in another order whenever one is splatted, and each keeps the way it was looking.</summary>
        [Test]
        public void AVegetableDoesNotLookTheOtherWayOnAFriendsPhoneWhenAnotherIsSplatted()
        {
            using var pair = new Pair(_content, 3, 1, 2, wobble: 2);
            var last = new Dictionary<int, (float2 place, float2 left)>();
            int looked = 0, flipped = 0;
            for (int i = 0; i < 60f / RunBot.Dt; i++)
            {
                pair.Step();
                if (!pair.FriendStepped) continue;
                Swarm swarm = pair.Friend.Swarm;
                var now = new Dictionary<int, (float2, float2)>();
                for (int v = 0; v < swarm.Count; v++)
                {
                    // Its left stays its left when it rolls head over heels.
                    float2 place = ((float3)swarm.Poses[v].GetPosition()).xz, left = math.normalizesafe(((float4x4)swarm.Poses[v]).c0.xz);
                    int name = swarm.Names[v];
                    if (last.TryGetValue(name, out (float2 place, float2 left) before) && math.distance(before.place, place) < 1f)
                    {
                        looked++;
                        // Nobody turns further than this in one step.
                        if (math.dot(before.left, left) < math.cos(0.8f)) flipped++;
                    }
                    now[name] = (place, left);
                }
                last = now;
            }
            TestContext.WriteLine($"{flipped} of {looked}");
            Assert.Greater(looked, 10000);
            Assert.AreEqual(0, flipped);
        }

        [Test]
        public void WhatTheHostThrowsFliesEvenlyOnAFriendsPhone()
        {
            using var pair = new Pair(_content, 3, 1, 2, wobble: 2);
            int flew = 0, jumped = 0;
            var last = new List<(float2 place, float2 speed)>();
            for (int i = 0; i < 60f / RunBot.Dt; i++)
            {
                pair.Step();
                if (!pair.FriendStepped) continue;
                List<(float2 place, float2 speed)> now = pair.Friend.Players[0].Projectiles
                    .Where(thrown => thrown.Behaviour == WeaponBehaviour.Throw).Select(thrown => (thrown.Position, thrown.Velocity)).ToList();
                foreach ((float2 place, float2 speed) in last)
                {
                    float off = now.Where(one => math.distance(one.speed, speed) < 1f).Select(one => math.distance(one.place, place + speed * RunBot.Dt)).DefaultIfEmpty(9f).Min();
                    // Further off than this it is another one, because this one has hit something.
                    if (off > 1.2f) continue;
                    flew++;
                    if (off > 0.2f) jumped++;
                }
                last = now;
            }
            TestContext.WriteLine($"{jumped} of {flew} jumped");
            Assert.Greater(flew, 200);
            Assert.Less(jumped, flew / 50);
        }

        [Test]
        public void HerOwnBunnyMovesAtOnceAndEndsUpWhereTheHostSays()
        {
            using var pair = new Pair(_content, 1, 5, 2);
            for (int i = 0; i < 20; i++) pair.Step(default(RunInput), default(RunInput));
            float2 start = pair.Friend.Radish.Position.xz;
            pair.Step(default(RunInput), new RunInput { Move = new float2(1f, 0f) });
            Assert.Greater(pair.Friend.Radish.Position.x, start.x, "not after the message has been there and back");

            // Walking, jumping and sliding about, she is never put anywhere but where she is already.
            var random = new Unity.Mathematics.Random(7);
            RunInput input = default;
            string apart = "";
            for (int i = 0; i < 400; i++)
            {
                if (i % 9 == 0) input = new RunInput { Move = random.NextFloat2Direction(), ButtonHeld = random.NextBool() };
                float3 before = pair.Friend.Radish.Position;
                pair.Step(default(RunInput), input);
                if (pair.Friend.Phase != RunPhase.Playing) break;
                Assert.Less(math.distance(before, pair.Friend.Radish.Position), 1.2f, $"step {i}");
            }
            for (int i = 0; i < 40; i++)
            {
                pair.Step(default(RunInput), default(RunInput));
                apart += $" {math.distance(pair.Friend.Radish.Position, pair.FriendOnHost.Radish.Position):0.000}";
            }
            TestContext.WriteLine($"apart, step by step:{apart} | {pair.Friend.Radish.Position} {pair.FriendOnHost.Radish.Position} hurt {pair.HostSaw}");
            Assert.Less(math.distance(pair.Friend.Radish.Position, pair.FriendOnHost.Radish.Position), 0.02f);
        }

        [Test]
        public void EverythingThatHappensIsToldOnce()
        {
            // Between two messages there are several steps, and what happens in them must not get lost.
            using var pair = new Pair(_content, 2, 3, 4);
            int plops = 0, seen = 0, splats = 0, shown = 0;
            for (int i = 0; i < 40f / RunBot.Dt; i++)
            {
                int before = pair.Host.Players[1].DroppingsMade;
                float clock = pair.Host.Clock;
                pair.Step(null, default(RunInput));
                plops += pair.Host.Players[1].DroppingsMade - before;
                if (pair.Host.Clock > clock) splats += pair.Host.Splats.Count;
                if (!pair.FriendStepped) continue;
                if ((pair.Friend.Events & RunEvents.Plop) != 0) seen++;
                shown += pair.Friend.Splats.Count;
            }
            Assert.Greater(plops, 10);
            Assert.AreEqual(plops, seen, 2);
            Assert.Greater(splats, 30);
            Assert.AreEqual(splats, shown, 5);
        }

        [Test]
        public void CardsAreTheSameOnBothPhonesAndAPickIsNotUndone()
        {
            using var pair = new Pair(_content, 4, 6, 2);
            int picks = 0;
            for (int i = 0; i < 60f / RunBot.Dt; i++)
            {
                Offer[] offers = pair.Friend.Me.IsChoosing ? pair.Friend.Offers : null;
                if (offers != null && pair.FriendOnHost.IsChoosing) CollectionAssert.AreEqual(pair.FriendOnHost.Offers, offers);
                int held = Held(pair.Friend.Me);
                pair.Step();
                Assert.GreaterOrEqual(Held(pair.Friend.Me), held, "what she picked stays picked");
                if (Held(pair.Friend.Me) > held) picks++;
            }
            Assert.Greater(picks, 4);

            int Held(RunPlayer player) => player.Loadout.Weapons.Sum(item => item.Level) + player.Loadout.Charms.Sum(item => item.Level);
        }

        [Test]
        public void HalfAMessageIsNoMessage()
        {
            using var pair = new Pair(_content, 3, 0, 1);
            for (int i = 0; i < 20f / RunBot.Dt; i++) pair.Step();
            byte[] whole = Pair.Tell(pair.Host, new RunNews(2));
            for (int length = 0; length < whole.Length; length += 13)
            {
                using var from = new BinaryReader(new MemoryStream(whole, 0, length));
                Assert.IsFalse(pair.Friend.Hear(from), $"{length} of {whole.Length} bytes");
            }

            // Nor may any other rubbish bring the game down.
            var random = new Unity.Mathematics.Random(99);
            for (int i = 0; i < 300; i++)
            {
                var rubbish = (byte[])whole.Clone();
                for (int hit = 0; hit < 12; hit++) rubbish[random.NextInt(rubbish.Length)] = (byte)random.NextInt(256);
                using var from = new BinaryReader(new MemoryStream(rubbish));
                Assert.DoesNotThrow(() => pair.Friend.Hear(from));
            }
        }

        [Test]
        public void NumbersThatAreNoneNeverReachTheGame()
        {
            using var pair = new Pair(_content, 3, 0, 1, Run.QuickHopLength);
            Autopilot.FillLoadout(pair.Host.Loadout, _content, "Bee Escort", "Runaway Mower", "Garden Gnome");
            for (int i = 0; i < 400f / RunBot.Dt && pair.Friend.Boss == null; i++) pair.Step();
            for (int i = 0; i < 5f / RunBot.Dt || pair.Host.Phase == RunPhase.Choosing; i++) pair.Step();
            Assert.IsNotNull(pair.Friend.Boss);
            Assert.AreEqual(RunPhase.Playing, pair.Host.Phase);
            byte[] whole = Pair.Tell(pair.Host, new RunNews(2));
            float[] bad = { float.NaN, float.PositiveInfinity, 1e38f, -1e38f };
            var random = new Unity.Mathematics.Random(5);
            int believed = 0;
            for (int i = 0; i < 1200; i++)
            {
                var rubbish = (byte[])whole.Clone();
                // Most of a message is about the crowd, and most of the numbers come before that.
                int at = random.NextInt((i & 1) == 0 ? 700 : rubbish.Length - 4);
                BitConverter.GetBytes(bad[i / 2 % bad.Length]).CopyTo(rubbish, at);
                using (var from = new BinaryReader(new MemoryStream(rubbish)))
                    if (pair.Friend.Hear(from, 2000f))
                    {
                        believed++;
                        if (pair.Friend.Phase == RunPhase.Playing) pair.Friend.Step(new RunInput { Move = new float2(1f, 0f) }, RunBot.Dt);
                        foreach (RunPlayer player in pair.Friend.Players) Assert.Less(math.cmax(math.abs(player.Radish.Position)), 500f, $"byte {at}");
                        if (pair.Friend.Boss != null) Assert.Less(math.cmax(math.abs(pair.Friend.Boss.Position)), 500f, $"byte {at}");
                        for (int v = 0; v < pair.Friend.Swarm.Count; v++) Assert.IsTrue(math.all(math.isfinite(pair.Friend.Swarm.Positions[v])), $"byte {at}");
                    }
                using var good = new BinaryReader(new MemoryStream(whole));
                Assert.IsTrue(pair.Friend.Hear(good));
            }
            TestContext.WriteLine($"{believed} believed, {whole.Length} bytes");
        }

        [Test]
        public void TwoWordsAtNearlyTheSameTimeDoNotFlingTheBossAway()
        {
            using var pair = new Pair(_content, 3, 0, 1, Run.QuickHopLength);
            Autopilot.FillLoadout(pair.Host.Loadout, _content, "Bee Escort", "Runaway Mower", "Garden Gnome");
            for (int i = 0; i < 400f / RunBot.Dt && pair.Friend.Boss == null; i++) pair.Step();
            for (int i = 0; i < 20 || pair.Host.Phase == RunPhase.Choosing; i++) pair.Step();
            Assert.IsNotNull(pair.Friend.Boss);
            byte[] first = Pair.Tell(pair.Host, new RunNews(2));
            float2 stood = pair.Host.Boss.Position;
            for (int i = 0; i < 60 && math.distance(stood, pair.Host.Boss.Position) < 0.3f; i++) pair.Host.Step(default, RunBot.Dt);
            Assert.Greater(math.distance(stood, pair.Host.Boss.Position), 0.2f, "it has walked");
            byte[] second = Pair.Tell(pair.Host, new RunNews(2));
            // A message begins with the clock.
            BitConverter.GetBytes(BitConverter.ToSingle(first, 0) + 1e-4f).CopyTo(second, 0);

            foreach (byte[] word in new[] { first, second })
            {
                using var from = new BinaryReader(new MemoryStream(word));
                Assert.IsTrue(pair.Friend.Hear(from));
            }
            pair.Friend.Step(default, RunBot.Dt);
            Assert.Less(math.distance(pair.Friend.Boss.Position, pair.Host.Boss.Position), 3f);
        }

        [Test]
        public void AWholeRunTogetherOverASlowNetwork([Values(1, 2)] int seed)
        {
            // A fifth of a second there and back, and 15 messages a second.
            using var pair = new Pair(_content, (ulong)seed, 3, 2);
            float furthest = 0f;
            for (int i = 0; i < 1000f / RunBot.Dt && pair.Friend.Phase != RunPhase.Over; i++)
            {
                pair.Step();
                if (pair.Host.Phase == RunPhase.Playing) furthest = math.max(furthest, math.distance(pair.Friend.Me.Radish.Position.xz, pair.FriendOnHost.Radish.Position.xz));
            }
            TestContext.WriteLine($"seed {seed}: {pair.Host.Clock:0} s, level {pair.Host.Experience.Level}, boss beaten {pair.Host.BossBeaten}, splats {string.Join("/", pair.Host.Players.Select(p => p.Defeats))}, largest message {pair.LargestMessage} bytes, furthest apart {furthest:0.0} m, never seen by the friend: {pair.HostSaw & ~pair.FriendSaw}");
            Assert.AreEqual(RunPhase.Over, pair.Host.Phase);
            Assert.AreEqual(RunPhase.Over, pair.Friend.Phase);
            Assert.AreEqual(pair.Host.Clock, pair.Friend.Clock, 0.05f);
            Assert.AreEqual(pair.Host.Defeats, pair.Friend.Defeats);
            Assert.AreEqual(pair.Host.Clover, pair.Friend.Clover, "both phones earn the same");
            Assert.Less(pair.LargestMessage, 16 * 1024);
            const RunEvents ofEverybody = RunEvents.BossWoke | RunEvents.BossBeaten | RunEvents.Stampede | RunEvents.ChestOpened | RunEvents.ShrineWoke | RunEvents.Splat | RunEvents.Clang;
            Assert.AreEqual(RunEvents.None, pair.HostSaw & ofEverybody & ~pair.FriendSaw);
        }
    }
}
