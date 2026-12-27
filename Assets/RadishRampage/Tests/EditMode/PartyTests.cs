using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;

namespace RadishRampage.Tests
{
    /// <summary>A host and some friends, from the lobby to the end of a run.</summary>
    public class PartyTests
    {
        private const string Version = "1.2.3";
        private const ulong Key = 4711;
        private RunContent _content;

        [OneTimeSetUp]
        public void Load()
        {
            _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            // Or a step would sometimes be too early for them.
            SealedLink.Elsewhere = work => work();
        }

        [OneTimeTearDown]
        public void PutBack() => SealedLink.Elsewhere = SealedLink.OnAnotherThread;

        private sealed class Doorstep : IDoor
        {
            public readonly Queue<ILink> Knocking = new Queue<ILink>();

            public ILink Open() => Knocking.Count > 0 ? Knocking.Dequeue() : null;

            public void Dispose() => Knocking.Clear();
        }

        /// <summary>Several phones, each with its own party, and bots for players.</summary>
        private sealed class Family : IDisposable
        {
            private readonly RunContent _content;
            private readonly Doorstep _door = new Doorstep();
            private readonly Dictionary<Party, RunBot> _bots = new Dictionary<Party, RunBot>();
            private readonly List<Run> _runs = new List<Run>();

            public readonly HostParty Host;
            public readonly List<GuestParty> Guests = new List<GuestParty>();
            /// <summary>The friends' ends of the links.</summary>
            public readonly List<MemoryLink> Links = new List<MemoryLink>();
            public readonly List<MemoryLink> HostLinks = new List<MemoryLink>();
            /// <summary>Whether a phone that calls the host again gets through.</summary>
            public bool IsInReach;
            /// <summary>Whom a phone that calls again really gets, or null for the host.</summary>
            public Func<ILink> Between;
            /// <summary>How many runs have begun, on all the phones.</summary>
            public int Begun => _runs.Count;

            public Family(RunContent content, int guests = 0, int delay = 0, ulong key = Key)
            {
                _content = content;
                Host = new HostParty(content, Version, new Friend { Bunny = 3, Hat = 1 }, _door, key);
                Watch(Host);
                for (int i = 0; i < guests; i++) Knock(new Friend { Bunny = i, Hat = Friend.NoHat }, delay, key: key);
                Wait(delay * 5 + 3);
            }

            public IEnumerable<Party> Everybody => Guests.Prepend<Party>(Host);

            public GuestParty Knock(Friend me, int delay = 0, string version = Version, ulong key = Key)
            {
                var guest = new GuestParty(_content, version, me, Connect(delay), key, () => new Redial(this));
                Guests.Add(guest);
                Watch(guest);
                return guest;
            }

            public void KnockAndSayNothing() => Connect();

            public MemoryLink Connect(int delay = 0)
            {
                (MemoryLink near, MemoryLink far) = MemoryLink.Pair(delay);
                _door.Knocking.Enqueue(near);
                HostLinks.Add(near);
                Links.Add(far);
                return far;
            }

            private sealed class Redial : ICall
            {
                private readonly Family _family;

                public Redial(Family family) => _family = family;

                public bool TryTake(out ILink link)
                {
                    link = _family.IsInReach ? _family.Between?.Invoke() ?? _family.Connect() : null;
                    return link != null;
                }

                public void Dispose()
                {
                }
            }

            private void Watch(Party party) => party.Started += run =>
            {
                _runs.Add(run);
                if (_bots.TryGetValue(party, out RunBot last)) last.Dispose();
                _bots[party] = new RunBot(run) { SeekGateAt = 200f };
            };

            public void Start(float length = Run.FullLength, ulong seed = 5)
            {
                Host.Start(seed, length, _content.Map, Burrow.FreeItems(_content));
                Wait(4);
            }

            /// <summary>Time goes by, and nobody touches anything.</summary>
            public void Wait(int steps)
            {
                for (int i = 0; i < steps; i++)
                {
                    foreach (Party party in Everybody) party.Update(RunBot.Dt);
                    foreach (MemoryLink link in Links.Concat(HostLinks)) link.Tick();
                }
            }

            public void Play(float seconds, Func<bool> until = null)
            {
                for (int i = 0; i < seconds / RunBot.Dt && !(until?.Invoke() ?? false); i++)
                {
                    foreach (Party party in Everybody)
                    {
                        if (party.Run == null || party.End != PartyEnd.None) continue;
                        if (party.IsMoving) party.Begin(_bots[party].Think(), RunBot.Dt);
                        else if (party.Run.Me.IsChoosing) party.Choose(_bots[party].PickCard());
                        else if (party == Host && party.Run.Phase == RunPhase.Won) Host.Run.StayForStampede();
                        party.Finish();
                    }
                    Wait(1);
                }
            }

            public void Dispose()
            {
                foreach (Party party in Everybody) party.Dispose();
                foreach (RunBot bot in _bots.Values) bot.Dispose();
                foreach (Run run in _runs) run.Dispose();
            }
        }

        private static int Seconds(float seconds) => (int)math.ceil(seconds / RunBot.Dt);

        [Test]
        public void FriendsMeetInTheLobby()
        {
            using var family = new Family(_content, 2);
            foreach (Party party in family.Everybody) CollectionAssert.AreEqual(new[] { 3, 0, 1 }, party.Friends.Select(friend => friend.Bunny));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, family.Everybody.Select(party => party.Me));
            Assert.AreEqual(1, family.Guests[0].Friends[0].Hat);

            family.Guests[1].Introduce(new Friend { Bunny = 2, Hat = 4 });
            family.Host.Introduce(new Friend { Bunny = 1, Hat = Friend.NoHat });
            family.Wait(3);
            foreach (Party party in family.Everybody) CollectionAssert.AreEqual(new[] { 1, 0, 2 }, party.Friends.Select(friend => friend.Bunny));

            family.Links[0].Dispose();
            family.Wait(3);
            CollectionAssert.AreEqual(new[] { 1, 2 }, family.Host.Friends.Select(friend => friend.Bunny));
            Assert.AreEqual(1, family.Guests[1].Me, "she has moved up");
        }

        [Test]
        public void ThereIsRoomForFourAndNobodyComesInHalfWayThrough()
        {
            using var family = new Family(_content, 3);
            GuestParty fifth = family.Knock(new Friend());
            family.Wait(3);
            Assert.AreEqual(PartyEnd.Full, fifth.End);
            Assert.AreEqual(4, family.Host.Friends.Count);

            family.Guests[2].Dispose();
            family.Start();
            GuestParty late = family.Knock(new Friend());
            family.Wait(3);
            Assert.AreEqual(PartyEnd.AlreadyPlaying, late.End);
        }

        [Test]
        public void AnotherVersionIsToldSo()
        {
            using var family = new Family(_content);
            GuestParty old = family.Knock(new Friend(), 0, "1.2.2");
            family.Wait(3);
            Assert.AreEqual(PartyEnd.OtherVersion, old.End);
            Assert.AreEqual(1, family.Host.Friends.Count);
        }

        [Test]
        public void NobodyComesInWithoutTheRightWords()
        {
            using var family = new Family(_content, 1);
            GuestParty stranger = family.Knock(new Friend(), key: Key + 1);
            family.Wait(3);
            Assert.AreEqual(PartyEnd.WrongWords, stranger.End);
            Assert.AreEqual(2, family.Host.Friends.Count);
            Assert.IsFalse(family.Host.IsLocked);
            family.Knock(new Friend());
            family.Wait(3);
            Assert.AreEqual(3, family.Host.Friends.Count, "one slip of somebody's finger keeps nobody else out");
        }

        [Test]
        public void TheWordsCannotBeGuessed()
        {
            using var family = new Family(_content, 1);
            for (ulong i = 1; i <= 30; i++) family.Knock(new Friend(), key: Key + i);
            family.Wait(Seconds(15f));
            Assert.IsTrue(family.Host.IsLocked);
            Assert.AreEqual(10, family.Guests.Count(guest => guest.End == PartyEnd.WrongWords), "after a few tries nobody is told any more");
            GuestParty late = family.Knock(new Friend());
            family.Wait(3);
            Assert.AreEqual(PartyEnd.Locked, late.End, "not even for the right ones");
            Assert.AreEqual(2, family.Host.Friends.Count);
            family.Start();
            family.Play(1f);
            Assert.IsTrue(family.Host.IsMoving, "whoever is in already can play");
        }

        [Test]
        public void KnockingWhenNobodyCanComeInTellsNothingAndCountsForNothing()
        {
            using var family = new Family(_content, 1);
            family.Start();
            for (ulong i = 1; i <= 30; i++) family.Knock(new Friend(), key: Key + i);
            family.Wait(Seconds(15f));
            Assert.AreEqual(30, family.Guests.Count(guest => guest.End == PartyEnd.AlreadyPlaying));
            Assert.IsFalse(family.Host.IsLocked, "a friend can still come in after the run");
        }

        /// <summary>Or a stranger could guess as often as she likes while nobody can come in, and come back with the right words.</summary>
        [TestCase("playing")]
        [TestCase("full")]
        [TestCase("locked")]
        public void NobodyLearnsWhetherWordsAreRightWhenTheyCouldNotComeIn(string why)
        {
            using var family = new Family(_content, why == "full" ? 3 : 1);
            if (why == "playing") family.Start();
            if (why == "locked")
            {
                for (ulong i = 1; i <= 10; i++) family.Knock(new Friend(), key: Key + i);
                family.Wait(Seconds(5f));
            }
            byte[] expected = { 3, (byte)(why == "playing" ? PartyEnd.AlreadyPlaying : why == "full" ? PartyEnd.Full : PartyEnd.Locked) };
            foreach (string how in new[] { "right", "wrong", "right, and then rubbish", "right, and then nothing" })
            {
                family.Wait(Seconds(1f));
                GuestParty stranger = family.Knock(new Friend(), key: how == "wrong" ? Key + 99 : Key);
                MemoryLink hers = family.Links[^1], hosts = family.HostLinks[^1];
                if (how.EndsWith("rubbish")) hers.Instead = seal => seal(new byte[] { 0 });
                if (how.EndsWith("nothing")) hers.Instead = seal => seal(Array.Empty<byte>());
                family.Wait(3);
                Assert.AreEqual(2, hosts.Sent, $"{how}: the host's number, and no");
                CollectionAssert.AreEqual(expected, hosts.Last, how);
                Assert.IsFalse(hosts.IsOpen, how);
                Assert.AreEqual((PartyEnd)expected[1], stranger.End, how);
            }
        }

        /// <summary>
        /// A stranger can seal something that cannot be opened. If she heard anything else than somebody with wrong words,
        /// she could go through all of them during a single run.
        /// </summary>
        [Test]
        public void NobodyLearnsWhetherWordsAreRightFromACrookedMessage([Values(0, 1, 15, 16, 17)] int bytes, [Values] bool isRight)
        {
            using var family = new Family(_content, 1);
            family.Start();
            MemoryLink stranger = family.Connect(), hosts = family.HostLinks[^1];
            Crooked.Knock(stranger, isRight ? Key : Key + 1, Version, bytes, () => family.Wait(2));
            family.Wait(1);
            CollectionAssert.AreEqual(new byte[] { 3, (byte)PartyEnd.AlreadyPlaying }, hosts.Last);
            Assert.IsFalse(hosts.IsOpen);
            Assert.IsFalse(family.Host.IsLocked);
        }

        /// <summary>
        /// Whoever answers in the host's place can try one set of words for each call. Letting a call through now and then
        /// would keep the friend calling for as long as it takes.
        /// </summary>
        [Test]
        public void AFriendDoesNotProveForEverThatSheKnowsTheWords()
        {
            using var family = new Family(_content, 1) { IsInReach = true };
            family.Start();
            int calls = 0, tries = 0;
            SealedLink impostor = null;
            family.Between = () =>
            {
                if (++calls % 5 == 0) return null;
                (MemoryLink near, MemoryLink far) = MemoryLink.Pair();
                impostor = SealedLink.AsHost(near, Key + 1, Version);
                return far;
            };
            family.Links[0].Break();
            for (int step = 0; step < Seconds(120f); step++)
            {
                family.Wait(1);
                impostor?.TryReceive(out _);
                if (impostor is { IsWrong: true })
                {
                    tries++;
                    impostor.Dispose();
                    impostor = null;
                }
                // The host has been heard, and that is enough.
                if (step % 20 == 0) family.Links[^1].Break();
            }
            Assert.AreEqual(10, tries);
            Assert.AreEqual(PartyEnd.LostTouch, family.Guests[0].End);
        }

        [Test]
        public void AFriendWhoseLinkBreaksComesBackToALockedGarden()
        {
            using var family = new Family(_content, 1);
            for (ulong i = 1; i <= 12; i++) family.Knock(new Friend(), key: Key + i);
            family.Wait(Seconds(8f));
            Assert.IsTrue(family.Host.IsLocked);
            family.Start();
            family.Play(2f);
            family.IsInReach = true;
            family.Links[0].Break();
            family.Play(4f);
            Assert.AreEqual(PartyEnd.None, family.Guests[0].End);
            Assert.IsTrue(family.Host.IsMoving && family.Guests[0].IsMoving);
        }

        /// <summary>There are 256 times as many locks there, and anybody in the world can knock.</summary>
        [Test]
        public void MoreWrongWordsAreForgivenOverTheInternet()
        {
            ulong key = GameKey.ForRoom(123, 4567);
            using var family = new Family(_content, 1, key: key);
            Assert.AreEqual(2, family.Host.Friends.Count);
            for (ulong i = 1; i <= 99; i++) family.Knock(new Friend(), key: key + i);
            family.Wait(Seconds(50f));
            Assert.IsFalse(family.Host.IsLocked);
            family.Knock(new Friend(), key: key - 1);
            family.Wait(Seconds(1f));
            Assert.IsTrue(family.Host.IsLocked);
        }

        [Test]
        public void StrangersWhoSayNothingDoNotBlockTheDoor()
        {
            using var family = new Family(_content);
            for (int i = 0; i < 30; i++) family.KnockAndSayNothing();
            family.Wait(Seconds(3f));
            family.Knock(new Friend());
            family.Wait(Seconds(50f));
            Assert.AreEqual(2, family.Host.Friends.Count);
            Assert.IsFalse(family.Host.IsLocked);
        }

        /// <summary>Each of them costs the host's phone a sum, in the middle of a run too.</summary>
        [Test]
        public void KnocksAreAnsweredOneAfterTheOther()
        {
            int sums = 0;
            SealedLink.Elsewhere = work =>
            {
                sums++;
                work();
            };
            using var family = new Family(_content);
            for (ulong i = 1; i <= 100; i++) family.Knock(new Friend(), key: Key + i);
            sums = 0;
            family.Wait(Seconds(10f));
            SealedLink.Elsewhere = work => work();
            Assert.Less(family.HostLinks.Count(link => link.Sent > 0), 32);
            Assert.Greater(sums, 0);
        }

        [Test]
        public void SomebodyInBetweenCanOnlyBreakALink()
        {
            using var family = new Family(_content, 1);
            family.Start();
            family.Play(2f);
            family.IsInReach = true;
            foreach (MemoryLink link in new[] { family.Links[0], family.HostLinks[0] })
            {
                family.Links[^1].Send(new byte[] { 9, 8, 7 });
                family.HostLinks[^1].Send(link.Last);
                family.Play(3f);
                Assert.AreEqual(PartyEnd.None, family.Guests[0].End);
                Assert.IsTrue(family.Host.IsMoving && family.Guests[0].IsMoving, "she has called again");
            }
            Assert.Greater(family.Links.Count, 2);
        }

        [Test]
        public void EverybodyStartsInTheSameGarden()
        {
            using var family = new Family(_content, 2);
            family.Start(Run.QuickHopLength, 77);
            foreach (Party party in family.Everybody)
            {
                Assert.AreEqual(family.Host.Run.Map.Fingerprint, party.Run.Map.Fingerprint);
                Assert.AreEqual(Run.QuickHopLength, party.Run.Length);
                Assert.AreEqual(3, party.Run.Players.Count);
                Assert.AreSame(party.Run.Players[party.Me], party.Run.Me);
                for (int i = 0; i < 3; i++) Assert.AreEqual(_content.Bunnies[party.Friends[i].Bunny].Ability, party.Run.Players[i].Ability);
            }
            Assert.IsTrue(family.Guests[0].Run.IsCopy);
            Assert.IsFalse(family.Host.Run.IsCopy);
        }

        [Test]
        public void AWholeRunAndThenAnother()
        {
            using var family = new Family(_content, 2, 3);
            family.Start(Run.QuickHopLength);
            family.Play(900f, () => family.Everybody.All(party => party.Run.Phase == RunPhase.Over));
            Run host = family.Host.Run;
            TestContext.WriteLine($"{host.Clock:0} s, level {host.Experience.Level}, splats {string.Join("/", host.Players.Select(player => player.Defeats))}");
            Assert.Greater(host.Clock, 60f);
            foreach (Party party in family.Everybody)
            {
                Assert.AreEqual(RunPhase.Over, party.Run.Phase);
                Assert.AreEqual(host.Defeats, party.Run.Defeats);
                Assert.AreEqual(host.Clover, party.Run.Clover);
            }

            family.Start(Run.QuickHopLength, 6);
            family.Play(5f);
            foreach (Party party in family.Everybody)
            {
                Assert.AreEqual(6UL, party.Run.Seed);
                Assert.Greater(party.Run.Clock, 3f);
            }
        }

        [Test]
        public void TheLastWordOfARunIsNotLostWhenTheHostIsQuick()
        {
            using var family = new Family(_content, 1);
            family.Start();
            family.Play(3f);
            Run copy = family.Guests[0].Run;
            family.Host.Run.GoHome();
            family.Host.BackToLobby();
            family.Wait(3);
            Assert.IsNull(family.Guests[0].Run);
            Assert.AreEqual(RunPhase.Over, copy.Phase);
        }

        [Test]
        public void OnePauseStopsEverybody()
        {
            using var family = new Family(_content, 2);
            family.Start();
            family.Play(2f);
            family.Guests[1].Pause(true);
            family.Wait(3);
            float clock = family.Host.Run.Clock;
            foreach (Party party in family.Everybody)
            {
                Assert.IsFalse(party.IsMoving);
                Assert.IsTrue(party.IsHeldBy(2));
                Assert.IsFalse(party.IsHeldBy(1));
            }
            family.Play(2f);
            Assert.AreEqual(clock, family.Host.Run.Clock);

            family.Guests[1].Pause(false);
            family.Wait(3);
            family.Play(1f);
            Assert.Greater(family.Host.Run.Clock, clock + 0.8f);

            family.Host.Pause(true);
            family.Wait(3);
            Assert.IsTrue(family.Guests[0].IsHeldBy(0));
        }

        /// <summary>A phone that is put away stops the game at once, so there is no next update to say it in.</summary>
        [Test]
        public void AHostThatIsPutAwaySaysSoAtOnce([Values] bool manyWordsAreOnTheWay)
        {
            using var family = new Family(_content, 1);
            family.Start();
            family.Play(2f);
            if (manyWordsAreOnTheWay)
            {
                family.Links[0].Delay = Seconds(1.5f);
                family.Play(1f);
            }
            int before = family.HostLinks[0].Sent;
            family.Host.Begin(default, RunBot.Dt);
            family.Host.Pause(true);
            family.Host.Pause(true);
            Assert.AreEqual(1, family.HostLinks[0].Sent - before, "once is enough");

            // The host's phone does nothing from here on.
            GuestParty friend = family.Guests[0];
            friend.Update(RunBot.Dt);
            Assert.IsTrue(friend.IsHeldBy(0));
            Assert.IsFalse(friend.IsMoving, "or the garden would jump back when the host is there again");
        }

        /// <summary>The host's phone tells everybody to start before it lays out the garden itself, which may take a second.</summary>
        [Test]
        public void NobodySetsOffBeforeTheHost()
        {
            using var family = new Family(_content, 1);
            family.Host.Start(5, Run.FullLength, _content.Map, Burrow.FreeItems(_content));
            GuestParty friend = family.Guests[0];
            for (int i = 0; i < Seconds(1f); i++) friend.Update(RunBot.Dt);
            Assert.AreEqual(5, friend.Run.Seed);
            Assert.IsFalse(friend.IsMoving);
            family.Wait(3);
            Assert.IsTrue(family.Host.IsMoving);
            Assert.IsTrue(friend.IsMoving);
        }

        [Test]
        public void AQuietPhoneIsWaitedForUntilTheHostGoesOnWithoutIt()
        {
            using var family = new Family(_content, 2);
            family.Start();
            family.Play(2f);
            family.Links[0].IsStuck = true;
            family.Play(3f);
            Assert.IsTrue(family.Host.IsHeldBy(1), "nothing has been heard for a while");
            Assert.IsFalse(family.Host.IsMoving);
            family.Links[0].Unstick();
            family.Wait(3);
            Assert.IsTrue(family.Host.IsMoving, "there she is again");

            family.Links[0].IsStuck = true;
            family.Play(3f);
            family.Host.GoOnWithout(1);
            family.Wait(3);
            Assert.IsTrue(family.Host.IsMoving);
            Assert.IsTrue(family.Host.Run.Players[1].HasLeft);
            Assert.IsTrue(family.Guests[1].Run.Players[1].HasLeft);
            Assert.AreNotEqual(PartyEnd.None, family.Guests[0].End);
        }

        [Test]
        public void AFriendWhoseLinkBreaksHasHerPlaceAgain()
        {
            using var family = new Family(_content, 2);
            family.Start();
            family.Play(3f);
            // Her last steps never arrive.
            family.Links[0].IsStuck = true;
            family.Play(0.5f);
            family.Links[0].Break();
            family.Play(0.1f);
            float clock = family.Host.Run.Clock;
            family.Play(20f);
            Assert.AreEqual(clock, family.Host.Run.Clock, "everybody waits for her");
            Assert.IsTrue(family.Host.IsHeldBy(1));
            Assert.IsTrue(family.Guests[1].IsHeldBy(1));
            Assert.IsFalse(family.Guests[0].IsMoving);
            Assert.AreEqual(PartyEnd.None, family.Guests[0].End);

            family.IsInReach = true;
            family.Play(0.2f);
            Assert.IsTrue(family.Everybody.All(party => party.IsMoving), "there she is again");
            RunPlayer real = family.Host.Run.Players[1], copy = family.Guests[0].Run.Me;
            // The host does the last that she asked for, and she asks for no more.
            family.Wait(5);
            family.Host.Begin(default, RunBot.Dt);
            family.Host.Finish();
            family.Wait(20);
            Assert.Less(math.distance(real.Radish.Position, copy.Radish.Position), 1e-3f, "and nothing is done twice");
            family.Play(4f);
            Assert.Greater(family.Host.Run.Clock, clock + 3f);
            Assert.AreEqual(family.Host.Run.Clock, family.Guests[0].Run.Clock, 0.2f);
            Assert.AreEqual(3, family.Host.Friends.Count);
            Assert.AreEqual(3, family.Begun, "it is still the same run");
        }

        [Test]
        public void StepsThatWereStillWaitingWhenTheLinkBrokeAreForgotten()
        {
            using var family = new Family(_content, 1) { IsInReach = true };
            family.Start();
            family.Play(1f);
            // Her last steps get to the host, but it stands still already.
            family.Host.Pause(true);
            family.Play(0.2f);
            family.Links[0].Break();
            family.Wait(4);
            family.Host.Pause(false);
            family.Play(0.5f);
            family.Wait(5);
            family.Host.Begin(default, RunBot.Dt);
            family.Host.Finish();
            family.Wait(20);

            // One more step that the host has not heard of. Her own phone has to keep it in mind.
            GuestParty guest = family.Guests[0];
            family.Links[^1].IsStuck = true;
            float3 before = guest.Run.Me.Radish.Position;
            guest.Begin(new RunInput { Move = new float2(1f, 0f) }, 0.05f);
            guest.Finish();
            float3 ahead = guest.Run.Me.Radish.Position;
            Assert.Greater(math.distance(before, ahead), 0.05f);
            family.Wait(20);
            Assert.Less(math.distance(ahead, guest.Run.Me.Radish.Position), 1e-3f);
        }

        [Test]
        public void ACardThatWasPickedAsTheLinkBrokeIsPickedAgain()
        {
            using var family = new Family(_content, 1) { IsInReach = true };
            family.Start();
            GuestParty guest = family.Guests[0];
            family.Play(60f, () => guest.Run.Me.IsChoosing);
            guest.Choose(1);
            family.Links[0].Break();
            Assert.IsFalse(guest.Run.Me.IsChoosing);
            family.Wait(4);
            RunPlayer real = family.Host.Run.Players[1];
            Assert.IsTrue(real.IsChoosing && guest.Run.Me.IsChoosing);
            CollectionAssert.AreEqual(real.Offers, guest.Run.Me.Offers);
            float clock = family.Host.Run.Clock;
            family.Play(3f);
            Assert.Greater(family.Host.Run.Clock, clock);
            CollectionAssert.AreEqual(real.Loadout.Weapons, guest.Run.Me.Loadout.Weapons);
            CollectionAssert.AreEqual(real.Loadout.Charms, guest.Run.Me.Loadout.Charms);
        }

        [Test]
        public void ALinkThatOnlyLooksOpenIsReplaced()
        {
            using var family = new Family(_content, 1) { IsInReach = true };
            family.Start();
            family.Play(2f);
            family.Links[0].IsStuck = family.HostLinks[0].IsStuck = true;
            family.Play(8f);
            Assert.IsTrue(family.Host.IsMoving && family.Guests[0].IsMoving);
            Assert.IsFalse(family.Links[0].IsOpen, "the old one is put away");
            Assert.AreEqual(2, family.Links.Count, "one new link was enough");
            Assert.IsFalse(family.Host.Run.Players[1].HasLeft);
        }

        [Test]
        public void AFriendWhoMissedTheStartIsToldAgain()
        {
            using var family = new Family(_content, 1);
            family.Host.Start(5, Run.FullLength, _content.Map, Burrow.FreeItems(_content));
            family.Links[0].Break();
            family.Wait(5);
            Assert.IsNull(family.Guests[0].Run);
            family.IsInReach = true;
            family.Play(3f);
            Assert.AreEqual(5, family.Guests[0].Run.Seed);
            Assert.IsTrue(family.Host.IsMoving && family.Guests[0].IsMoving);
        }

        [Test]
        public void NobodyIsWaitedForLongerThanAMinute()
        {
            using var family = new Family(_content, 2);
            family.Start();
            family.Play(2f);
            family.Links[0].Break();
            family.Play(59f);
            Assert.IsFalse(family.Host.Run.Players[1].HasLeft);
            family.Play(2f);
            Assert.IsTrue(family.Host.Run.Players[1].HasLeft);
            Assert.IsTrue(family.Host.IsMoving);
            Assert.AreEqual(PartyEnd.LostTouch, family.Guests[0].End);

            // Nor when the host does not want to.
            family.Links[1].Break();
            family.Play(1f);
            family.Host.GoOnWithout(2);
            family.IsInReach = true;
            family.Play(1f);
            Assert.IsTrue(family.Host.IsMoving);
            Assert.AreEqual(PartyEnd.AlreadyPlaying, family.Guests[1].End);
        }

        [Test]
        public void ALinkThatBreaksInTheLobbyIsMadeAgain()
        {
            using var family = new Family(_content, 2);
            family.Links[0].Break();
            family.Wait(3);
            Assert.AreEqual(2, family.Host.Friends.Count, "nobody starts a run with somebody who is not there");
            family.IsInReach = true;
            family.Wait(5);
            CollectionAssert.AreEqual(new[] { 3, 1, 0 }, family.Host.Friends.Select(friend => friend.Bunny));
            Assert.AreEqual(2, family.Guests[0].Me);
            Assert.AreEqual(1, family.Guests[1].Me);
        }

        [Test]
        public void ComingBackGivesNobodyMoreTime()
        {
            using var family = new Family(_content, 1) { IsInReach = true };
            family.Start();
            family.Play(1f);
            float2 start = family.Host.Run.Players[1].Radish.Position.xz;
            for (int i = 0; i < 20; i++)
            {
                for (int step = 0; step < 40; step++) family.Links[^1].SendAsIfMeant(Wish(new float2(1f, 0f), 0.05f));
                family.Wait(1);
                family.Links[^1].Break();
                family.Play(0.05f);
            }
            // Two seconds may have been saved up before, and a rabbit runs about 7 metres in one.
            Assert.Less(math.distance(start, family.Host.Run.Players[1].Radish.Position.xz), 30f);
        }

        [Test]
        public void AFriendWhoLeavesDoesNotEndTheRun()
        {
            using var family = new Family(_content, 2);
            family.Start();
            family.Play(2f);
            family.Guests[0].Dispose();
            family.Play(2f);
            Assert.IsTrue(family.Host.Run.Players[1].HasLeft);
            Assert.AreEqual(RunPhase.Playing, family.Guests[1].Run.Phase);
            Assert.AreEqual(2, family.Guests[1].Me, "nobody changes places in a run");

            // There are two of them for the next one.
            family.Start(Run.FullLength, 8);
            Assert.AreEqual(2, family.Host.Run.Players.Count);
            Assert.AreEqual(1, family.Guests[1].Me);
        }

        [Test]
        public void WhenTheHostGoesHomeEverybodyIsTold()
        {
            using var family = new Family(_content, 1);
            family.Start();
            family.Play(2f);
            family.Host.Dispose();
            family.Wait(2);
            Assert.AreEqual(PartyEnd.HostLeft, family.Guests[0].End);
            Assert.IsFalse(family.Guests[0].IsMoving);
        }

        [Test]
        public void AFriendWhoIsBehindIsToldLessButMissesNothing()
        {
            using var family = new Family(_content, 1);
            family.Start();
            family.Play(3f);
            family.HostLinks[0].IsStuck = true;
            int before = family.HostLinks[0].Sent, plops = family.Host.Run.Players[0].DroppingsMade;
            family.Play(1.5f);
            Assert.Less(family.HostLinks[0].Sent - before, 6, "no more than a few, or they would never catch up");
            family.HostLinks[0].Unstick();
            family.Play(1f);
            Assert.AreEqual(family.Host.Run.Defeats, family.Guests[0].Run.Defeats, 2);
            Assert.AreEqual(family.Host.Run.Clock, family.Guests[0].Run.Clock, 0.2f);
        }

        /// <summary>
        /// Over the internet words can pile up where the host cannot see them, and each would reach her later than the last.
        /// There are half as many of them there, because a phone may have to pay for each.
        /// </summary>
        [TestCase(false, 45, 8)]
        [TestCase(true, 30, 4)]
        public void NoMoreThanAFewWordsAreOnTheWayAtOnce(bool far, int inThreeSeconds, int most)
        {
            using var family = new Family(_content, 1, key: far ? GameKey.ForRoom(1, 2) : Key);
            family.Start();
            family.Play(2f);

            // A fifth of a second there and back is usual, and nothing is held back for it.
            MemoryLink host = family.HostLinks[0], friend = family.Links[0];
            host.Delay = friend.Delay = Seconds(0.1f);
            family.Play(1f);
            int before = host.Sent;
            family.Play(3f);
            Assert.AreEqual(inThreeSeconds, host.Sent - before, inThreeSeconds * 0.25f);

            host.Delay = Seconds(4f);
            before = host.Sent;
            family.Play(3f);
            // Some are heard that were on their way already, and news that cannot wait does not.
            Assert.LessOrEqual(host.Sent - before, most * 2);
            Assert.AreEqual(PartyEnd.None, family.Guests[0].End);

            host.Delay = friend.Delay = 0;
            family.Play(5f);
            Assert.IsTrue(family.Host.IsMoving);
            Assert.AreEqual(family.Host.Run.Clock, family.Guests[0].Run.Clock, 0.2f, "and she catches up");
        }

        [Test]
        public void RubbishIsShownTheDoorAndTheGameGoesOn()
        {
            using var family = new Family(_content, 2);
            family.Start();
            family.Play(1f);
            family.Links[0].SendAsIfMeant(new byte[] { 200, 1, 2, 3 });
            family.Wait(2);
            Assert.IsFalse(family.Links[0].IsOpen);
            Assert.IsTrue(family.Host.Run.Players[1].HasLeft);
            family.HostLinks[1].SendAsIfMeant(Array.Empty<byte>());
            family.Wait(2);
            Assert.AreEqual(PartyEnd.LostTouch, family.Guests[1].End);

            // Whatever anybody sends, nothing throws.
            var random = new Unity.Mathematics.Random(3);
            for (int i = 0; i < 200; i++)
            {
                var rubbish = new byte[random.NextInt(1, 60)];
                for (int b = 0; b < rubbish.Length; b++) rubbish[b] = (byte)random.NextInt(b == 0 ? 12 : 256);
                family.Knock(new Friend());
                Assert.DoesNotThrow(() =>
                {
                    // Some of it is sealed by somebody who knows the words.
                    if (i % 2 == 0) family.Wait(Seconds(0.5f));
                    family.Links[^1].SendAsIfMeant(rubbish);
                    family.HostLinks[^1].SendAsIfMeant(rubbish);
                    family.Wait(Seconds(0.5f));
                });
                family.Guests[^1].Dispose();
            }
        }

        [Test]
        public void AFriendCannotAskForMoreThanAPlayerCould()
        {
            using var family = new Family(_content, 1);
            family.Start();
            float2 start = family.Host.Run.Players[1].Radish.Position.xz;
            // One step that lasts a minute, with a stick a kilometre long. Then a stick that is nowhere at all.
            family.Links[0].SendAsIfMeant(Wish(new float2(1000f, 0f), 60f));
            family.Wait(3);
            family.Play(0.2f);
            float2 end = family.Host.Run.Players[1].Radish.Position.xz;
            Assert.IsTrue(math.all(math.isfinite(end)));
            Assert.Less(math.distance(start, end), 5f);

            family.Links[0].SendAsIfMeant(Wish(new float2(float.NaN, 0f), 0.02f));
            family.Wait(2);
            Assert.IsFalse(family.Links[0].IsOpen);

        }

        [Test]
        public void AFriendCannotLiveFasterThanTheClock()
        {
            using var family = new Family(_content, 1);
            family.Start();
            family.Play(1f);
            // Three minutes of running, all at once.
            byte[] sprint = Wishes(new float2(1f, 0f), 0.05f, 240);
            for (int i = 0; i < 15; i++) family.Links[0].SendAsIfMeant(sprint);
            float2 start = family.Host.Run.Players[1].Radish.Position.xz;
            family.Play(0.5f);
            Assert.IsTrue(family.Host.IsMoving);
            // A phone that was not heard for a moment may make up for it, but no more than that.
            Assert.Less(math.distance(start, family.Host.Run.Players[1].Radish.Position.xz), 7f * 3.5f);
        }

        [Test]
        public void NobodySavesUpStepsDuringAPause()
        {
            using var family = new Family(_content, 1);
            family.Start();
            family.Play(1f);
            family.Host.Pause(true);
            float2 start = family.Host.Run.Players[1].Radish.Position.xz;
            for (int i = 0; i < 30f / RunBot.Dt; i++)
            {
                if (i % 20 == 0) family.Links[0].SendAsIfMeant(Wishes(new float2(1f, 0f), 0.05f, 10));
                family.Wait(1);
            }
            family.Host.Pause(false);
            family.Play(0.5f);
            Assert.IsTrue(family.Host.IsMoving);
            Assert.Less(math.distance(start, family.Host.Run.Players[1].Radish.Position.xz), 7f * 3.5f);
        }

        [Test]
        public void AFriendWhoAskedForTooMuchIsStillWhereSheThinksSheIs()
        {
            using var family = new Family(_content, 1);
            family.Start();
            family.Play(1f);
            for (int i = 0; i < 15; i++) family.Links[0].SendAsIfMeant(Wishes(default, 0.05f, 240));
            family.Play(4f);
            Assert.AreEqual(PartyEnd.None, family.Guests[0].End);
            Assert.Less(math.distance(family.Host.Run.Players[1].Radish.Position, family.Guests[0].Run.Me.Radish.Position), 1f);
        }

        [TestCase("nothing", true)]
        [TestCase("no time", false)]
        [TestCase("before the start", false)]
        [TestCase("tomorrow", false)]
        [TestCase("no such phase", false)]
        [TestCase("fewer than no splats", false)]
        [TestCase("nowhere", false)]
        public void AHostCannotSayWhatCannotBe(string what, bool believed)
        {
            using var family = new Family(_content, 1);
            family.Start();
            family.Play(2f);
            int clover = family.Guests[0].Run.Clover;

            // One byte for who holds everybody up, and then the clock, the phase and the splats.
            const int clock = 2, phase = 6, splats = 7;
            byte[] message = Garden(family.Host.Run);
            switch (what)
            {
                case "no time": Put(BitConverter.GetBytes(float.NaN), clock); break;
                case "before the start": Put(BitConverter.GetBytes(-50f), clock); break;
                case "tomorrow": Put(BitConverter.GetBytes(86400f), clock); break;
                case "no such phase": message[phase] = 9; break;
                case "fewer than no splats": Put(BitConverter.GetBytes(-5), splats); break;
                case "nowhere":
                    byte[] x = BitConverter.GetBytes(family.Host.Run.Players[1].Radish.Position.x);
                    int at = Enumerable.Range(0, message.Length - 4).First(i => message.Skip(i).Take(4).SequenceEqual(x));
                    Put(BitConverter.GetBytes(float.NaN), at);
                    break;
            }
            family.HostLinks[0].SendAsIfMeant(message);
            Assert.DoesNotThrow(() => family.Guests[0].Update(RunBot.Dt));
            Assert.AreEqual(believed ? PartyEnd.None : PartyEnd.LostTouch, family.Guests[0].End);
            Assert.AreEqual(clover, family.Guests[0].Run.Clover, 1, "and nobody is paid for it");

            void Put(byte[] bytes, int place) => bytes.CopyTo(message, place);
        }

        private static byte[] Garden(Run run)
        {
            using var stream = new MemoryStream();
            using var to = new BinaryWriter(stream);
            to.Write((byte)8);
            to.Write((byte)0);
            run.Tell(to, new RunNews(run.Players.Count));
            return stream.ToArray();
        }

        private static byte[] Wish(float2 move, float dt) => Wishes(move, dt, 1);

        private static byte[] Wishes(float2 move, float dt, byte count) => new byte[] { 3, count }
            .Concat(Enumerable.Repeat(new[] { move.x, move.y, dt }.SelectMany(BitConverter.GetBytes).Append((byte)0), count).SelectMany(wish => wish)).ToArray();
    }
}
