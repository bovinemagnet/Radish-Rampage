#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RadishRampage.Tests
{
    /// <summary>Loads each milestone scene and plays it with a controller. Any logged error fails the test.</summary>
    public partial class SceneSmokeTests
    {
        private Gamepad _pad;
        private Relay _ourRelay;
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;

        [SetUp]
        public void PlugInController()
        {
            // The editor has no focus during a batch run, and would otherwise ignore the controller.
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _pad = InputSystem.AddDevice<Gamepad>();
            SavedRun.Folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
            // A family's own has nothing to do with the tests.
            _ourRelay = OurRelay.Address;
            OurRelay.Address = null;
        }

        [TearDown]
        public void UnplugController()
        {
            Desk.Is = false;
            // A game that is still open would save where somebody's own game keeps its runs.
            foreach (RunDriver driver in Object.FindObjectsByType<RunDriver>())
            {
                driver.SendMessage("FinishStep");
                driver.gameObject.SetActive(false);
            }
            OurRelay.Address = _ourRelay;
            InputSystem.RemoveDevice(_pad);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
            SavedRun.Delete();
            Directory.Delete(SavedRun.Folder, true);
            SavedRun.Folder = null;
        }

        [UnityTest]
        public IEnumerator FeelSceneMovesRadishWithAController()
        {
            yield return Load("Feel");
            var rabbit = Object.FindAnyObjectByType<RabbitController>();
            float3 start = rabbit.State.Position;

            InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = Vector2.up });
            yield return new WaitForSeconds(1.5f);

            Assert.Greater(rabbit.State.Position.z - start.z, 5f);
            Assert.AreEqual((Vector3)rabbit.State.Position, rabbit.transform.position);
        }

        [UnityTest]
        public IEnumerator SwarmSceneClosesInOnRadish()
        {
            yield return Load("Swarm");
            var swarm = Object.FindAnyObjectByType<SwarmSystem>();
            float before = AverageDistance(swarm.Swarm);

            yield return new WaitForSeconds(3f);

            Assert.AreEqual(300, swarm.Swarm.Count);
            Assert.Less(AverageDistance(swarm.Swarm), before - 5f);
        }

        [UnityTest]
        public IEnumerator RunSceneStartsPausesAndCarriesOnWithAController()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            Assert.IsTrue(driver.OnTitle);

            // Sent straight to the button in focus: menus ignore devices while the editor is in the background.
            var focused = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.focusController.focusedElement as Button;
            Assert.AreEqual("play", focused?.name);
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = focused;
                focused.SendEvent(submit);
            }
            yield return null;
            yield return null;
            Assert.IsFalse(driver.OnTitle);

            float3 start = driver.State.Position;
            InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = Vector2.up });
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(math.distance(driver.State.Position, start), 4f);
            Assert.Greater(driver.Run.Swarm.Count, 0);

            yield return Press(GamepadButton.Start);
            Assert.IsTrue(driver.Paused);
            float clock = driver.Run.Clock;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(clock, driver.Run.Clock);

            yield return Press(GamepadButton.Start);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(driver.Run.Clock, clock);
        }

        [UnityTest]
        public IEnumerator FingersOnACardDoNotSteerButAStickThumbIsPickedUpAgain()
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            var input = Object.FindAnyObjectByType<PlayerInput>();
            driver.Play(Run.FullLength);
            yield return null;

            Vector2 left = new Vector2(Screen.width * 0.2f, Screen.height * 0.4f);
            Touch(screen, 1, UnityEngine.InputSystem.TouchPhase.Began, left);
            yield return null;
            yield return null;
            Assert.IsTrue(input.Zones.StickActive);

            driver.Pause();
            yield return null;
            yield return null;
            Assert.IsFalse(input.Zones.StickActive, "a menu lets go of every finger");
            Touch(screen, 2, UnityEngine.InputSystem.TouchPhase.Began, new Vector2(Screen.width * 0.9f, Screen.height * 0.24f));
            yield return null;

            driver.CarryOn();
            yield return null;
            yield return null;
            Assert.IsTrue(input.Zones.StickActive, "the thumb that stayed down steers again");
            Assert.IsFalse(input.ButtonHeld, "the finger that was on the menu does not jump");
            InputSystem.RemoveDevice(screen);
        }

        [UnityTest]
        public IEnumerator ATapOnTheClockPausesWithoutABackButton()
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Play(Run.FullLength);
            yield return null;
            yield return null;

            Rect clock = root.Q("clock").worldBound;
            Assert.Greater(clock.width, 60f);
            Assert.Greater(clock.height, 40f);
            float scale = Screen.height / root.layout.height;
            Assert.Greater(math.abs(scale - 1f), 0.1f, "at the panel's own size, forgetting to convert would not show");
            foreach (Vector2 corner in new[] { clock.min, clock.center, clock.max })
            {
                var place = new Vector2(corner.x * scale, Screen.height - corner.y * scale);
                Vector2 there = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(place.x, Screen.height - place.y));
                Assert.Less(Vector2.Distance(corner, there), 1f, "Unity agrees where that is");
                Touch(screen, 1, UnityEngine.InputSystem.TouchPhase.Began, place);
                yield return null;
                yield return null;
                Assert.IsFalse(driver.Paused, "not until the finger lifts");
                Touch(screen, 1, UnityEngine.InputSystem.TouchPhase.Ended, place);
                yield return null;
                yield return null;
                Assert.IsTrue(driver.Paused, $"tapped at {corner} of {clock}");
                driver.CarryOn();
                yield return null;
            }
            InputSystem.RemoveDevice(screen);
        }

        [UnityTest]
        public IEnumerator AFlopEndsWithARideHomeInAWheelbarrow()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            var barrow = Object.FindAnyObjectByType<Wheelbarrow>();
            driver.Play(Run.FullLength);
            yield return null;
            yield return null;
            Assert.IsFalse(barrow.IsHere);

            Time.timeScale = 20f;
            while (driver.Run.Phase != RunPhase.Over)
            {
                if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
                yield return null;
            }
            Time.timeScale = 1f;
            Assert.AreEqual(0, driver.Run.Hearts);
            yield return new WaitForSeconds(4f);

            Transform body = Object.FindAnyObjectByType<BunnyBody>().transform;
            Assert.IsTrue(barrow.IsHere);
            Assert.Greater(Vector3.Distance(body.position, driver.State.Position), 4f, "on her way");
            Assert.Less(Vector3.Distance(body.position, barrow.Place), 1.5f, "in the barrow");

            driver.PlayAgain();
            yield return null;
            yield return null;
            Assert.IsFalse(barrow.IsHere);
            Assert.Less(Vector3.Distance(body.position, driver.State.Position), 1f, "back on her feet");
        }

        [UnityTest]
        public IEnumerator G12_TheEndPageShowsWhatEachWeaponDidAndTheClosestUnlock()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Play(Run.FullLength);
            yield return null;
            driver.Run.Loadout.Take(ItemKind.Weapon, 1);

            Time.timeScale = 20f;
            while (driver.Run.Phase != RunPhase.Over)
            {
                if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
                yield return null;
            }
            Time.timeScale = 1f;
            yield return new WaitForSeconds(3f);

            Assert.AreEqual(DisplayStyle.Flex, root.Q("over").resolvedStyle.display);
            int weapons = driver.Run.Loadout.Weapons.Count;
            Assert.GreaterOrEqual(weapons, 2);
            VisualElement[] rows = root.Q("damage").Children().ToArray();
            int[] slots = Enumerable.Range(0, weapons).ToArray();
            foreach (int slot in slots) Assert.AreEqual(driver.Run.Weapon(slot).Title, rows[slot].Q<Label>().text);
            CollectionAssert.AreEqual(slots.OrderByDescending(driver.Run.DamageBy), slots.OrderByDescending(slot => rows[slot].Q(className: "damage-bar").resolvedStyle.width), "the best weapon has the longest bar");
            string next = root.Q<Label>("over-next").text;
            Assert.IsTrue(driver.Content.Weapons.Select(w => w.Title).Concat(driver.Content.Charms.Select(c => c.Title)).Any(next.Contains), next);
        }

        /// <summary>A slow player flops early about every other time, and hardly ever with this on. Nobody looks for it in Settings.</summary>
        [UnityTest]
        public IEnumerator AnEarlyFlopOffersHelpAndOneTapTurnsItOn()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            const Assists help = Assists.ExtraHearts | Assists.SlowerEnemies;
            driver.Play(Run.FullLength);
            yield return Flop();
            Assert.Less(driver.Run.Clock, 180f);
            Assert.IsTrue(IsShown(root.Q("over-help")) && IsShown(root.Q("over-tricky")));
            Assert.IsTrue(IsShown(root.Q("again")), "nobody has to");
            Assert.AreSame(root.Q("again"), root.focusController.focusedElement, "and whoever is still pressing a button does not do it by mistake");

            yield return Submit("over-help");
            Assert.AreEqual(RunPhase.Playing, driver.Run.Phase, "straight into another go");
            Assert.AreEqual(help, driver.Settings.Assists);
            Assert.AreEqual(driver.Content.Tuning.Hearts + driver.Content.Tuning.AssistHearts, driver.Run.MaxHearts);
            Assert.AreEqual(help, Settings.Load().Assists, "and it stays on until somebody turns it off");

            yield return Flop();
            Assert.IsFalse(IsShown(root.Q("over-help")) || IsShown(root.Q("over-tricky")), "there is no more help to give");
            Assert.AreSame(root.Q("again"), root.focusController.focusedElement, "a controller has somewhere to start");

            // Going home is not a flop.
            driver.Settings.Assists = Assists.None;
            driver.KeepSettings();
            driver.PlayAgain();
            yield return null;
            driver.Run.GoHome();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(IsShown(root.Q("again")));
            Assert.IsFalse(IsShown(root.Q("over-help")));

            IEnumerator Flop()
            {
                yield return null;
                Time.timeScale = 20f;
                while (driver.Run.Phase != RunPhase.Over)
                {
                    if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
                    yield return null;
                }
                Time.timeScale = 1f;
                yield return new WaitForSeconds(2.5f);
            }
        }

        [UnityTest]
        public IEnumerator ABossInFrontOfRadishIsSeenThrough()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Play(Run.FullLength);
            yield return null;
            float2 gate = driver.Run.Gate;
            Put(driver, gate);
            yield return null;
            yield return null;
            Assert.IsTrue(driver.Run.GateOpen);

            float widest = 0f;
            for (float waited = 0f; waited < 1f; waited += Time.deltaTime)
            {
                // As far on as he is, seen from the camera.
                Put(driver, driver.Run.Boss.Position + ((float3)Camera.main.transform.forward).xz * 3f);
                yield return null;
                if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
                widest = math.max(widest, Shader.GetGlobalVector("_Radish").w);
            }
            Assert.AreEqual(FollowCamera.HoleRadius, widest, 0.01f);
        }

        /// <summary>From in there, all there is to see is the inside of his dark edge.</summary>
        [UnityTest]
        public IEnumerator OnlyTheShadowOfTheMarrowIsDrawnWhileTheCameraIsInsideHim()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            // Where no cliff by the gate lifts the camera over his head.
            driver.PlayFamily(FamilySeed.From(8, 1, 4, 1));
            yield return WakeTheBoss(driver);
            var skin = GameObject.Find("Boss").GetComponent<MeshRenderer>();
            Assert.AreEqual((ShadowCastingMode.On, 0f), (skin.shadowCastingMode, skin.sharedMaterial.GetFloat("_Cutoff")), "from further away");

            for (int i = 0; i < 5; i++) yield return PutTheCameraIn(driver);
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, skin.shadowCastingMode, "from inside him");

            Put(driver, driver.Run.Radish.Position.xz * 0.5f);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual((ShadowCastingMode.On, 0f), (skin.shadowCastingMode, skin.sharedMaterial.GetFloat("_Cutoff")), "from further away again");
        }

        /// <summary>There is mostly air between a cat's legs, so he would blink out in plain sight.</summary>
        [UnityTest]
        public IEnumerator ABossWithLegsIsDrawnHoweverNearTheCameraIs()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Burrow.HasFullGame = true;
            while (driver.NextMap.Bosses.Any(boss => boss.Steps.Length == 0)) driver.SwapMap();
            int near = 0;
            for (int garden = 0; near < 10; garden++)
            {
                Assert.Less(garden, 20, "the camera was never near him");
                driver.Play(Run.FullLength);
                yield return WakeTheBoss(driver);
                var boss = GameObject.Find("Boss").GetComponent<MeshRenderer>();
                Bounds shape = boss.GetComponent<MeshFilter>().sharedMesh.bounds;
                // Low down, where he is.
                InputSystem.QueueStateEvent(_pad, new GamepadState { rightStick = Vector2.up });
                for (int i = 0; i < 60; i++)
                {
                    yield return PutTheCameraIn(driver);
                    if (CameraOrbit.Inside(shape, boss.transform.localToWorldMatrix, Camera.main.transform.position) == 1f) near++;
                    Assert.AreEqual(ShadowCastingMode.On, boss.shadowCastingMode);
                    Assert.AreEqual(0f, boss.sharedMaterial.GetFloat("_Cutoff"));
                }
                InputSystem.QueueStateEvent(_pad, new GamepadState());
            }
        }

        private static IEnumerator WakeTheBoss(RunDriver driver)
        {
            yield return null;
            Put(driver, driver.Run.Gate);
            yield return null;
            yield return null;
            Assert.IsTrue(driver.Run.GateOpen);
        }

        /// <summary>Puts her so far on from the boss that the camera behind her is where he is.</summary>
        private static IEnumerator PutTheCameraIn(RunDriver driver)
        {
            Vector3 back = Camera.main.transform.position - (Vector3)driver.Run.Radish.Position;
            Put(driver, driver.Run.Boss.Position - new float2(back.x, back.z));
            yield return null;
            if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
        }

        [UnityTest]
        public IEnumerator AScarecrowAndACrateInFrontOfRadishAreSeenThrough()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Play(Run.FullLength);
            yield return null;
            HeightField ground = Object.FindAnyObjectByType<HillWorld>().Ground;
            foreach (float2[] things in new[] { driver.Run.Map.Shrines, driver.Run.Map.Chests })
            {
                float widest = 0f;
                foreach (float2 thing in things)
                {
                    for (float waited = 0f; waited < 0.4f; waited += Time.deltaTime)
                    {
                        // Just behind it, seen from the camera, where no rock hides her.
                        Put(driver, thing + math.normalize(((float3)Camera.main.transform.forward).xz) * 1.4f);
                        yield return null;
                        if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
                        if (CameraOrbit.Hides(ground, driver.Run.Radish.Position, Camera.main.transform.position)) break;
                        if (waited > 0.3f) widest = math.max(widest, Shader.GetGlobalVector("_Radish").w);
                    }
                }
                Assert.AreEqual(FollowCamera.HoleRadius, widest, 0.01f);
            }
        }

        [UnityTest]
        public IEnumerator AnArrowPointsAtTheBossOnlyWhileHeIsOffTheScreen()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement arrows = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q("arrows");
            driver.Play(Run.FullLength);
            yield return null;

            // On the gate's doorstep, which lets him out. Then well away from him.
            float2 gate = driver.Run.Gate;
            Put(driver, gate);
            yield return null;
            yield return null;
            Assert.IsTrue(driver.Run.GateOpen);
            Put(driver, gate - math.normalize(gate) * 20f);

            // Right round on the spot, a bit more than once.
            int on = 0, off = 0;
            for (float turned = 0f; turned < 3f; turned += Time.deltaTime)
            {
                InputSystem.QueueStateEvent(_pad, new GamepadState { rightStick = Vector2.right });
                yield return null;
                if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
                if (!driver.Moving) continue;

                float2 boss = driver.Run.Boss.Position;
                Vector3 view = Camera.main.WorldToViewportPoint(new Vector3(boss.x, driver.State.Position.y + 1f, boss.y));
                float across = view.x - 0.5f, furthest = math.max(math.abs(across), math.abs(view.y - 0.5f));
                VisualElement[] red = arrows.Children().Where(arrow => arrow.resolvedStyle.display == DisplayStyle.Flex && arrow.resolvedStyle.unityBackgroundImageTintColor.g < 0.4f).ToArray();
                // Near the edge it depends on which of the two moved last.
                if (view.z > 1f && furthest < 0.4f)
                {
                    Assert.IsEmpty(red, "he can be seen");
                    on++;
                }
                else if (view.z < -1f || view.z > 1f && furthest > 0.6f)
                {
                    Assert.AreEqual(1, red.Length, "he cannot be seen");
                    Vector2 at = red[0].layout.center / arrows.layout.size;
                    Assert.Less(math.max(math.abs(at.x - 0.5f), math.abs(at.y - 0.5f)), 0.5f, "on the screen");
                    Assert.Greater(math.max(math.abs(at.x - 0.5f), math.abs(at.y - 0.5f)), 0.4f, "at its edge");
                    if (math.abs(across) > 0.6f) Assert.AreEqual(view.z > 0f == across > 0f, at.x > 0.5f, "on his side");
                    off++;
                }
            }
            Assert.Greater(on, 0);
            Assert.Greater(off, 0);
        }

        private static void Put(RunDriver driver, float2 at)
        {
            FieldInfo field = typeof(RunPlayer).GetField("_radish", BindingFlags.Instance | BindingFlags.NonPublic);
            var radish = (RabbitState)field.GetValue(driver.Run.Me);
            radish.Position = new float3(at.x, driver.Run.Map.Ground.Height(at), at.y);
            field.SetValue(driver.Run.Me, radish);
        }

        [UnityTest]
        public IEnumerator G8_ARunIsWaitingAfterTheAppIsClosed()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            Assert.IsFalse(driver.CanCarryOn);
            driver.Play(Run.FullLength);
            yield return new WaitForSeconds(2f);
            // What the phone tells the game when it goes to the background.
            driver.SendMessage("OnApplicationPause", true);
            float clock = driver.Run.Clock;
            ulong seed = driver.Run.Seed;

            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            Assert.IsTrue(driver.CanCarryOn);
            Assert.AreEqual(seed, driver.Run.Seed);
            Assert.AreEqual(clock, driver.Run.Clock);

            driver.CarryOn();
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(driver.Run.Clock, clock);

            driver.Run.GoHome();
            yield return null;
            yield return Load("Run");
            Assert.IsFalse(Object.FindAnyObjectByType<RunDriver>().CanCarryOn, "a finished run is not offered again");
        }

        [UnityTest]
        public IEnumerator G8_ACrashLosesOnlyAFewSeconds()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Play(Run.FullLength);
            while (driver.Run.Clock < 8f)
            {
                if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
                yield return null;
            }
            float clock = driver.Run.Clock;

            // Straight to a fresh start, with no warning to the game.
            yield return Load("Run");
            Assert.Less(clock - Object.FindAnyObjectByType<RunDriver>().Run.Clock, 5.5f);
        }

        [UnityTest]
        public IEnumerator SlidersChangeTheRunBeingPlayedAndTheNextOne()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Play(Run.FullLength);
            yield return null;
            driver.Pause();
            yield return null;

            root.Q<SliderInt>(nameof(Dial.WeaponDamage)).value = 203;
            Assert.AreEqual(200, driver.Run.Dials[Dial.WeaponDamage], "it moves in tens");
            driver.PlayAgain();
            Assert.AreEqual(200, driver.Run.Dials[Dial.WeaponDamage]);
        }

        [UnityTest]
        public IEnumerator ARunCanBeHeard()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            var sounds = Object.FindAnyObjectByType<RunSounds>();
            var play = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Button>("play");
            using (NavigationSubmitEvent press = NavigationSubmitEvent.GetPooled())
            {
                press.target = play;
                play.SendEvent(press);
            }
            yield return null;
            Assert.AreEqual(1, sounds.TimesPlayed(Noises.Button));

            while (driver.Run.Defeats == 0 && driver.Run.Clock < 30f) yield return null;
            yield return null;
            Assert.Greater(sounds.TimesPlayed(driver.Content.Weapons[0].Title), 0);
            Assert.Greater(driver.Content.Enemies.Sum(enemy => sounds.TimesPlayed(enemy.Title)), 0);
        }

        [UnityTest]
        public IEnumerator TheMusicFollowsTheGameAtItsOwnVolume()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            var music = Object.FindAnyObjectByType<RunMusic>();
            // Its own files, because the real ones are not in git. There is nothing for the boss.
            string map = driver.NextMap.Title;
            music.Use(new SoundBank(new AudioClip[0], new[] { RunMusic.Title, map, RunMusic.Stampede }.Select(name =>
            {
                AudioClip clip = AudioClip.Create(name, 44100, 1, 44100, false);
                clip.name = name;
                return clip;
            })));
            AudioSource[] sources = music.GetComponents<AudioSource>();
            Assert.AreEqual(2, sources.Length);
            // A frame can take no time at all, such as the first one.
            music.Step(0f);
            yield return Playing(RunMusic.Title, 1f);

            driver.Play(Run.FullLength);
            yield return new WaitForSecondsRealtime(RunMusic.FadeSeconds / 2f);
            Assert.AreEqual(2, sources.Count(source => source.clip != null && source.volume > 0.05f), "one fades into the other");
            yield return Playing(map, 1f);

            driver.Pause();
            driver.Settings.MusicPercent = 35;
            driver.Settings.VolumePercent = 0;
            driver.KeepSettings();
            yield return Playing(map, 0.35f);
            Assert.AreEqual(0f, AudioListener.volume);
            Assert.IsTrue(sources.All(source => source.ignoreListenerVolume), "the noises are off, and the music is not");

            driver.Settings.MusicPercent = driver.Settings.VolumePercent = 100;
            driver.KeepSettings();
            driver.GoToTitle();
            yield return Playing(RunMusic.Title, 1f);

            IEnumerator Playing(string track, float volume)
            {
                yield return new WaitForSecondsRealtime(RunMusic.FadeSeconds + 0.3f);
                AudioSource on = sources.Single(source => source.clip != null);
                Assert.AreEqual(track, on.clip.name);
                Assert.AreEqual(volume, on.volume, 1e-3f);
            }
        }

        [UnityTest]
        public IEnumerator G9_HelpCountsAtOnceAndIsRemembered()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Play(Run.FullLength);
            int hearts = driver.Run.MaxHearts;
            yield return null;
            driver.Pause();
            yield return Submit("paused-settings");
            yield return Submit("more-hearts");
            Assert.Greater(driver.Run.MaxHearts, hearts);
            yield return Submit("settings-done");
            Assert.IsTrue(driver.Paused);

            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            Assert.AreEqual(Assists.ExtraHearts, driver.Settings.Assists);
            driver.Play(Run.FullLength);
            Assert.Greater(driver.Run.Hearts, hearts);
        }

        [UnityTest]
        public IEnumerator G17_SettingsCountAtOnceAndAreRemembered()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            var input = Object.FindAnyObjectByType<PlayerInput>();
            driver.Play(Run.FullLength);
            yield return null;
            float before = input.Zones.ButtonCentre.x, size = input.Zones.ButtonRadius;
            driver.Pause();
            yield return Submit("paused-settings");
            yield return Submit("tunnel-after");
            yield return Submit("tunnel-most");
            yield return Submit("tunnel-length");
            yield return Submit("hand");
            yield return Submit("button-size");
            yield return Submit("volume");
            yield return Submit("music");
            yield return Submit("music");
            Check();
            Assert.Less(input.Zones.ButtonCentre.x, before);
            Assert.Greater(input.Zones.ButtonRadius, size);
            yield return Submit("settings-done");
            Assert.IsTrue(driver.Paused);

            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            Check();
            driver.Settings.VolumePercent = driver.Settings.MusicPercent = 100;
            driver.KeepSettings();

            void Check()
            {
                Assert.AreEqual(TunnelEnd.CavesIn, driver.Run.Tunnels.After);
                Assert.AreEqual(10, driver.Run.Tunnels.MostInARun);
                Assert.AreEqual(150, driver.Run.Tunnels.LengthPercent);
                Assert.IsTrue(driver.Settings.LeftHanded);
                Assert.AreEqual(0.35f, AudioListener.volume, 1e-3f);
                Assert.AreEqual(0, driver.Settings.MusicPercent, "each has its own");
            }
        }

        [UnityTest]
        public IEnumerator G15_ThePickedBunnyIsDrawnAndRemembered()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            BunnyData[] bunnies = driver.Content.Bunnies;
            Assert.AreEqual(0, driver.Bunny);

            yield return Submit("bunny-before");
            Assert.AreEqual(bunnies.Length - 1, driver.Bunny, "round to the last one");
            AssertDrawn(bunnies[driver.Bunny]);
            AssertSaidAndDone(bunnies[driver.Bunny]);

            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            Assert.AreEqual(bunnies.Length - 1, driver.Bunny);
            AssertDrawn(bunnies[driver.Bunny]);
            AssertSaidAndDone(bunnies[driver.Bunny]);

            yield return Submit("bunny-after");
            Assert.AreEqual(0, driver.Bunny);
            AssertSaidAndDone(bunnies[0]);

            driver.Play(Run.FullLength);
            Assert.AreEqual(bunnies[0].Ability, driver.Run.Ability, "a new run knows who is playing");

            void AssertSaidAndDone(BunnyData bunny)
            {
                VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
                Assert.AreEqual($"{bunny.Title}: {bunny.Ability.Title}", root.Q<Label>("bunny-name").text);
                Assert.AreEqual(bunny.Ability.Blurb, root.Q<Label>("bunny-ability").text);
                Assert.AreEqual(bunny.Ability, driver.Run.Ability, "the run that is waiting plays as this bunny now");
            }

            static void AssertDrawn(BunnyData bunny) =>
                StringAssert.StartsWith(bunny.Body.name, Object.FindObjectsByType<BunnyBody>(FindObjectsSortMode.None).Single().name);
        }

        [UnityTest]
        public IEnumerator CloverIsPaidOnceWhenARunEndsAndBuysThingsForTheNextOne()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Play(Run.FullLength);
            Time.timeScale = 8f;
            while (driver.Run.Clock < 11f)
            {
                if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
                yield return null;
            }
            Time.timeScale = 1f;
            driver.Run.GoHome();
            yield return new WaitForSeconds(0.2f);
            int earned = driver.Run.Clover;
            Assert.Greater(earned, 0);
            Assert.AreEqual(earned, driver.Burrow.Clover);
            Assert.AreEqual(driver.Run.Defeats, driver.Burrow.Best);
            StringAssert.Contains($"{driver.Run.Defeats} splats, the best yet!", Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Label>("over-line").text);

            // A run thrown away half way pays too.
            driver.Play(Run.FullLength);
            Assert.AreEqual(earned, driver.Burrow.Clover, "the finished run is not paid again");
            driver.Burrow.Bank(100);
            driver.GoToTitle();
            yield return null;

            Assert.IsTrue(driver.Burrow.TryFindNext(driver.Content, out ShelfItem next));
            yield return Submit("title-burrow");
            yield return Submit(next.Key);
            Assert.IsTrue(driver.Burrow.Has(next));
            Assert.AreEqual(earned + 100 - next.Price, driver.Burrow.Clover);
            yield return Submit("burrow-done");

            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            Assert.AreEqual(earned + 100 - next.Price, driver.Burrow.Clover);
            driver.Play(Run.FullLength);
            Assert.IsTrue(driver.Run.Open.Has(next.Kind, next.Id));
        }

        [UnityTest]
        public IEnumerator ARunAmongTheBestIsSaidAtTheEndAndListedInTheBurrow()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            MapData home = driver.Content.Map;
            yield return Submit("title-burrow");
            yield return Submit("burrow-best");
            Assert.IsTrue(IsShown(root.Q("best-none")));
            Assert.AreEqual(home.Title, root.Q<Label>("best-where").text);
            Assert.IsFalse(IsShown(root.Q("best-next")), "nobody is told about what they do not have");
            yield return Submit("best-done");
            Assert.IsTrue(IsShown(root.Q("burrow")));
            yield return Submit("burrow-done");

            driver.Burrow.KeepRun(home, new BestRun(99999, 600, 3));
            driver.Play(Run.FullLength);
            Time.timeScale = 8f;
            while (driver.Run.Defeats == 0)
            {
                if (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
                yield return null;
            }
            Time.timeScale = 1f;
            driver.Run.GoHome();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(IsShown(root.Q("over-place")));
            Assert.IsFalse(IsShown(root.Q("hud")), "the page is tall enough to reach the clock");
            Assert.AreEqual($"Number 2 on {home.Title}!", root.Q<Label>("over-place").text);

            yield return Submit("over-burrow");
            yield return Submit("burrow-best");
            Assert.IsFalse(IsShown(root.Q("hud")));
            int splats = driver.Run.Defeats, seconds = (int)driver.Run.Clock;
            CheckHome();
            driver.Burrow.HasFullGame = true;
            yield return Submit("best-done");
            yield return Submit("burrow-best");
            foreach (MapData map in driver.Content.FullGameMaps)
            {
                yield return Submit("best-next");
                Assert.AreEqual(map.Title, root.Q<Label>("best-where").text);
                Assert.IsTrue(IsShown(root.Q("best-none")));
            }
            yield return Submit("best-next");
            CheckHome();

            // One that did nothing takes no place, and nor did the one that was thrown away.
            driver.Play(Run.FullLength);
            yield return null;
            driver.Run.GoHome();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(IsShown(root.Q("over")));
            Assert.IsFalse(IsShown(root.Q("over-place")));

            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            yield return Submit("title-burrow");
            yield return Submit("burrow-best");
            CheckHome();

            void CheckHome()
            {
                Assert.AreEqual(home.Title, root.Q<Label>("best-where").text);
                Assert.IsFalse(IsShown(root.Q("best-none")));
                CollectionAssert.AreEqual(new[]
                {
                    $"1 {driver.Content.Bunnies[3].Title} 99999 splats 10:00",
                    $"2 {driver.Content.Bunnies[0].Title} {(splats == 1 ? "1 splat" : $"{splats} splats")} {seconds / 60}:{seconds % 60:00}"
                }, root.Query(className: "best-run").ToList().Select(row => string.Join(" ", row.Query<Label>().ToList().Select(label => label.text))));
                CollectionAssert.AreEqual(new[] { driver.Content.Bunnies[3].Icon, driver.Content.Bunnies[0].Icon },
                    root.Query(className: "best-picture").ToList().Select(picture => picture.resolvedStyle.backgroundImage.texture));
            }
        }

        [UnityTest]
        public IEnumerator TwoFingersSpreadOnTheCameraSideZoomInWithoutTurning([Values] bool leftHanded)
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Settings.LeftHanded = leftHanded;
            driver.KeepSettings();
            driver.Play(Run.FullLength);
            yield return new WaitForSeconds(0.5f);
            Transform eye = Camera.main.transform;
            float turn = eye.eulerAngles.y;
            float Away() => Vector3.Distance(eye.position, driver.State.Position + new float3(0f, 1.4f, 0f));
            Vector2 At(float across) => new Vector2(Screen.width * (leftHanded ? 1f - across : across), Screen.height * 0.8f);

            Touch(screen, 1, UnityEngine.InputSystem.TouchPhase.Began, At(0.7f));
            Touch(screen, 2, UnityEngine.InputSystem.TouchPhase.Began, At(0.8f));
            yield return null;
            for (int i = 1; i <= 10; i++)
            {
                Touch(screen, 1, UnityEngine.InputSystem.TouchPhase.Moved, At(0.7f - i * 0.0015f));
                Touch(screen, 2, UnityEngine.InputSystem.TouchPhase.Moved, At(0.8f + i * 0.0015f));
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
            // The fingers end up 1.3 times as far apart.
            Assert.AreEqual(CameraOrbit.Usual / 1.3f, Away(), 0.4f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(turn, eye.eulerAngles.y), 0.5f, "a pinch does not turn the camera");
            InputSystem.RemoveDevice(screen);
        }

        // Wide by tall. Rounding to whole pixels differs from one to the next, so a layout with no room to spare breaks on some.
        private static readonly Vector2Int[] Phones =
        {
            new Vector2Int(1280, 720), new Vector2Int(1334, 750), new Vector2Int(1480, 720), new Vector2Int(1600, 720), new Vector2Int(1792, 828),
            new Vector2Int(1920, 1080), new Vector2Int(2340, 1080), new Vector2Int(2400, 1080), new Vector2Int(2532, 1170), new Vector2Int(2556, 1179),
            new Vector2Int(2622, 1206), new Vector2Int(2796, 1290), new Vector2Int(2868, 1320), new Vector2Int(2960, 1440)
        };

        [UnityTest]
        public IEnumerator EveryPageFitsEveryPhone([Values] bool desk)
        {
            Desk.Is = desk;
            var wrong = new List<string>();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;

            driver.Play(Run.FullLength);
            Time.timeScale = 8f;
            while (driver.Run.Phase != RunPhase.Choosing) yield return null;
            Time.timeScale = 1f;
            yield return OnEveryPhone("cards", "card-row", wrong);
            while (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
            yield return null;
            driver.Pause();
            yield return OnEveryPhone("paused", "carry-on", wrong);
            driver.SendMessage("OnApplicationPause", true);

            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.IsTrue(driver.CanCarryOn);
            yield return Submit("title-grown-ups");
            yield return OnEveryPhone("grown-ups", "gate-check", wrong);
            yield return DoTheSum(root);
            yield return OnEveryPhone("grown-ups", "buy", wrong);
            OurRelay.Address = new Relay("a-rather-long-name.example.org", 1);
            yield return Submit("offer-done");
            yield return Submit("title-grown-ups");
            yield return DoTheSum(root);
            yield return OnEveryPhone("grown-ups", "grown-ups-far", wrong);
            yield return Submit("grown-ups-far");
            yield return OnEveryPhone("grown-ups", "far-friends", wrong);
            yield return Submit("offer-done");

            // With a run to carry on, and another map to choose with the longest name, the title has all its buttons.
            driver.Burrow.HasFullGame = true;
            while (driver.NextMap.Title.Length < driver.Content.Maps.Max(map => map.Title.Length)) driver.SwapMap();
            yield return Submit("title-settings");
            yield return OnEveryPhone("settings", "settings-done", wrong);
            yield return Submit("settings-sliders");
            yield return OnEveryPhone("sliders", nameof(Dial.WeaponDamage), wrong);
            yield return Submit("dials-done");
            yield return Submit("settings-credits");
            yield return OnEveryPhone("credits", "credits-more", wrong);
            yield return Submit("credits-done");
            yield return Submit("settings-about");
            yield return OnEveryPhone("credits", "credits-more", wrong);
            yield return Submit("credits-done");
            yield return Submit("settings-done");
            yield return OnEveryPhone("title", "resume", wrong);
            Assert.IsTrue(IsShown(root.Q("title-map")));
            yield return Submit("title-burrow");
            yield return OnEveryPhone("burrow", "burrow-done", wrong);
            yield return Submit("burrow-hats");
            yield return OnEveryPhone("burrow", driver.Content.Hats[0].name, wrong);
            yield return Submit("burrow-best");
            yield return OnEveryPhone("best", "best-none", wrong);
            yield return Submit("best-done");
            // Full, by the bunny with the longest name, and longer than anybody will play.
            int longest = Enumerable.Range(0, driver.Content.Bunnies.Length).OrderByDescending(i => driver.Content.Bunnies[i].Title.Length).First();
            for (int i = 0; i < Burrow.MostBestRuns; i++) driver.Burrow.KeepRun(driver.Run.MapKind, new BestRun(88888, 35999, longest));
            yield return Submit("burrow-best");
            yield return OnEveryPhone("best", "best-next", wrong);
            yield return Submit("best-done");
            yield return Submit("burrow-done");
            yield return Submit("title-family");
            yield return OnEveryPhone("family", "seed-play", wrong);
            yield return Submit("seed-back");

            driver.CarryOn();
            driver.Run.GoHome();
            yield return new WaitForSeconds(0.2f);
            yield return OnEveryPhone("over", "again", wrong);
            // The most it can ever say at once.
            string word = FamilySeed.Words.OrderByDescending(w => w.Length).First();
            root.Q<Label>("over-seed").text = $"Family seed:  {string.Join(" ", Enumerable.Repeat(word, 4))}";
            string ending = driver.Content.Maps.SelectMany(map => map.Bosses).Select(boss => boss.Ending).Append("The vegetables will wait").OrderByDescending(words => words.Length).First();
            root.Q<Label>("over-line").text = $"{ending}.  599:59  ·  88888 splats (best 88888)  ·  Level 88";
            root.Q<Label>("over-place").text = $"Number 10 on {driver.Content.Maps.OrderByDescending(map => map.Title.Length).First().Title}!";
            root.Q<Label>("over-hat").text = $"New hat! {string.Join(", ", driver.Content.Hats.OrderByDescending(hat => hat.Title.Length).Take(2).Select(hat => hat.Title))}. Put it on in the Burrow";
            foreach (string line in new[] { "over-seed", "over-place", "over-hat" }) root.Q(line).style.display = DisplayStyle.Flex;
            VisualElement damage = root.Q("damage");
            while (damage.childCount < Loadout.SlotsPerKind + 1)
            {
                var row = new VisualElement();
                row.AddToClassList("damage-row");
                damage.Add(row);
            }
            yield return OnEveryPhone("over", "again", wrong);
            // An early flop has no long list of weapons, and no boss.
            while (damage.childCount > 3) damage.RemoveAt(0);
            foreach (string line in new[] { "over-tricky", "over-help" }) root.Q(line).style.display = DisplayStyle.Flex;
            yield return OnEveryPhone("over", "over-help", wrong);
            // Winning takes a whole run, so this one is only laid out.
            root.Q("over").AddToClassList("hidden");
            root.Q("won").RemoveFromClassList("hidden");
            yield return OnEveryPhone("won", "stay", wrong);

            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        private static IEnumerator OnEveryPhone(string page, string with, List<string> wrong)
        {
            var document = Object.FindAnyObjectByType<UIDocument>();
            PanelSettings panel = document.panelSettings;
            foreach (Vector2Int phone in Screens)
            {
                var screen = new RenderTexture(phone.x, phone.y, 0);
                panel.targetTexture = screen;
                for (int frame = 0; frame < 3; frame++) yield return null;
                VisualElement layer = document.rootVisualElement.Q(page);
                Assert.IsTrue(IsShown(layer) && IsShown(layer.Q(with)), $"{page} is not showing {with}");
                Assert.AreEqual((float)phone.x / phone.y, document.rootVisualElement.layout.width / document.rootVisualElement.layout.height, 0.01f, "laid out for another screen");
                wrong.AddRange(Squashed().Select(what => $"{page} on {phone.x}x{phone.y}: {what}"));
                panel.targetTexture = null;
                Object.Destroy(screen);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ATipMakesRoomForTheCardsAndComesBackAfterThem()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            var banner = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Label>("banner");
            driver.Play(Run.FullLength);
            yield return null;
            typeof(RunScreens).GetMethod("Banner", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Object.FindAnyObjectByType<RunScreens>(), new object[] { "A tip!" });
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(banner.visible && banner.ClassListContains("banner-shown"));

            driver.Pause();
            yield return null;
            yield return null;
            Assert.IsFalse(banner.visible, "gone at once, because the page has words in the same place");
            // Longer than any tip is shown.
            yield return new WaitForSecondsRealtime(3f);
            driver.CarryOn();
            yield return null;
            yield return null;
            Assert.IsTrue(banner.visible && banner.ClassListContains("banner-shown"), "nobody has had time to read it yet");
        }

        [UnityTest]
        public IEnumerator TheLongestTipIsInTheMiddleOfEveryPhoneAndOnTopOfNothing([Values] bool desk)
        {
            Desk.Is = desk;
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            var document = Object.FindAnyObjectByType<UIDocument>();
            VisualElement root = document.rootVisualElement;
            var banner = root.Q<Label>("banner");
            driver.Play(Run.FullLength);
            yield return null;
            // As many things as she can carry.
            for (int i = 0; i < 2 * Loadout.SlotsPerKind; i++)
            {
                var icon = new VisualElement();
                icon.AddToClassList("item");
                root.Q("items").Add(icon);
            }
            string tip = driver.Content.Maps.SelectMany(map => map.Bosses).Select(boss => boss.Hello).OrderByDescending(words => words.Length).First();
            // With time standing still the game has no tips of its own.
            Time.timeScale = 0f;
            yield return null;
            banner.text = tip;
            var wrong = new List<string>();
            foreach (Vector2Int phone in Screens)
            {
                var screen = new RenderTexture(phone.x, phone.y, 0);
                document.panelSettings.targetTexture = screen;
                for (int frame = 0; frame < 3; frame++) yield return null;
                Rect words = banner.worldBound, all = root.worldBound;
                if (Mathf.Abs(words.center.x - all.center.x) > 2f) wrong.Add($"{phone}: {words.center.x - all.center.x:0} to the side");
                Vector2 needs = banner.MeasureTextSize(tip, words.width + 3f, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);
                if (needs.x > words.width + 1f || needs.y > words.height + 1f) wrong.Add($"{phone}: needs {needs} and has {words.size}");
                foreach (string side in new[] { "hud-left", "hud-right" })
                    if (root.Q(className: side).worldBound is var column && column.xMin < words.xMax - 1f && words.xMin < column.xMax - 1f) wrong.Add($"{phone}: runs into {side}");
                document.panelSettings.targetTexture = null;
                Object.Destroy(screen);
            }
            Time.timeScale = 1f;
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [UnityTest]
        public IEnumerator EveryCardHasRoomForItsWords()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            RunContent content = driver.Content;
            driver.Play(Run.FullLength);
            Time.timeScale = 8f;
            while (driver.Run.Phase != RunPhase.Choosing) yield return null;
            Time.timeScale = 1f;
            yield return null;

            VisualElement card = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q("card-row")[0];
            Label title = card.Q<Label>(className: "card-title"), tag = card.Q<Label>(className: "card-tag"), blurb = card.Q<Label>(className: "card-blurb");
            tag.text = "Level 5, the best!";
            var words = content.Weapons.SelectMany(weapon => Enumerable.Range(1, Loadout.MaxLevel).Select(level => (weapon.Title, Blurb: weapon.DescribeLevel(level))))
                .Concat(content.Charms.Select(charm => (charm.Title, charm.Blurb)))
                .Concat(content.Recipes.SelectMany(recipe => new[] { recipe.From.Title, recipe.With.Title }.Select(name => (name, $"Turns {recipe.From.Title} into {recipe.Title}"))));
            var wrong = new List<string>();
            foreach ((string name, string does) in words.Distinct())
            {
                (title.text, blurb.text) = (name, does);
                yield return null;
                yield return null;
                if (blurb.layout.yMax > card.contentRect.yMax + 0.5f || math.max(tag.layout.width, title.layout.width) > card.contentRect.width + 0.5f) wrong.Add($"{name}: {does} ends at {blurb.layout.yMax} of {card.contentRect.yMax}");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>Things to press that are off the screen, or on top of each other or of the name of the game.</summary>
        private static IEnumerable<string> Squashed()
        {
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            VisualElement[] all = root.Query().Where(e => (e is Button || e is SliderInt || e is ScrollView) && IsShown(e) && (e is ScrollView || e.GetFirstAncestorOfType<ScrollView>() == null)).ToList().ToArray();
            for (int i = 0; i < all.Length; i++)
            {
                Rect one = all[i].worldBound;
                if (one.xMin < -1f || one.yMin < -1f || one.xMax > root.worldBound.xMax + 1f || one.yMax > root.worldBound.yMax + 1f) yield return $"{Name(all[i])} is off the screen";
                for (int j = i + 1; j < all.Length; j++)
                {
                    Rect two = all[j].worldBound;
                    if (math.min(one.xMax, two.xMax) - math.max(one.xMin, two.xMin) > 1f && math.min(one.yMax, two.yMax) - math.max(one.yMin, two.yMin) > 1f) yield return $"{Name(all[i])} is on top of {Name(all[j])}";
                }
            }

            // Nobody presses the name of the game or the words under it, but a button must not cover them.
            foreach (string words in new[] { "game-title", "title-hint", "small-hint" })
            {
                VisualElement label = root.Q(className: words);
                if (!IsShown(label)) continue;
                Rect one = label.worldBound;
                // There is empty room above the capitals.
                if (words == "game-title") one.yMin += 0.2f * label.resolvedStyle.fontSize;
                if (one.xMin < 0f || one.xMax > root.worldBound.xMax || one.yMax > root.worldBound.yMax) yield return $"{words} is off the screen";
                foreach (VisualElement button in all)
                    if (button.worldBound.Overlaps(one)) yield return $"{Name(button)} is on top of {words}";
            }
            foreach (string page in new[] { "over", "best" })
            foreach (Label words in root.Q(page).Query<Label>().Where(IsShown).ToList())
            {
                Rect one = words.worldBound;
                if (one.xMin < -1f || one.yMin < -1f || one.xMax > root.worldBound.xMax + 1f || one.yMax > root.worldBound.yMax + 1f) yield return $"\"{words.text}\" is off the screen";
                // Words that do not fit are drawn over whatever is beside them.
                float wide = words.MeasureTextSize(words.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
                if (wide > words.contentRect.width + 1f) yield return $"\"{words.text}\" is {wide} wide and has room for {words.contentRect.width}";
            }

            VisualElement hint = root.Q(className: "title-hint"), bunny = root.Q(className: "picker-words");
            if (IsShown(hint) && IsShown(bunny) && hint.worldBound.Overlaps(bunny.worldBound)) yield return "the words under the name of the game run into the bunny's";

            static string Name(VisualElement e) => string.IsNullOrEmpty(e.name) ? (e as Button)?.text ?? e.GetType().Name : e.name;
        }

        private static bool IsShown(VisualElement e)
        {
            for (VisualElement up = e; up != null; up = up.parent)
                if (up.resolvedStyle.display == DisplayStyle.None) return false;
            return e != null;
        }

        [UnityTest]
        public IEnumerator TheLawnGoesOnFurtherThanTheCameraCan()
        {
            yield return Load("Run");
            var world = Object.FindAnyObjectByType<HillWorld>();
            Object.FindAnyObjectByType<RunDriver>().Play(Run.FullLength);
            yield return null;

            MeshRenderer[] parts = world.GetComponentsInChildren<MeshRenderer>();
            Bounds drawn = parts[0].bounds;
            foreach (MeshRenderer part in parts) drawn.Encapsulate(part.bounds);
            Assert.Greater(math.min(drawn.extents.x, drawn.extents.z), world.Ground.HalfSize + CameraOrbit.FurthestOnADesk);
        }

        [UnityTest]
        public IEnumerator TheWheelZoomsInPlayOnlyAndIsRemembered()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            float Away() => Vector3.Distance(Camera.main.transform.position, driver.State.Position + new float3(0f, 1.4f, 0f));
            IEnumerator Scroll(float notches)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { scroll = new Vector2(0f, notches) });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return new WaitForSeconds(0.5f);
            }

            yield return Scroll(1f);
            driver.Play(Run.FullLength);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(CameraOrbit.Usual, Away(), 0.4f, "the title does not zoom");
            Vector4 hole = Shader.GetGlobalVector("_Radish");
            Assert.Less(math.distance(new float3(hole.x, hole.y, hole.z), driver.State.Position), 0.01f, "a wall fades where she is");

            for (int i = 0; i < 8; i++) yield return Scroll(1f);
            Assert.AreEqual(CameraOrbit.Nearest, Away(), 0.4f);
            driver.Pause();
            InputSystem.RemoveDevice(mouse);

            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            yield return null;
            Assert.AreEqual(FollowCamera.TitleDistance, Away(), 0.4f, "the title looks the same for everybody");
            driver.Play(Run.FullLength);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(CameraOrbit.Nearest, Away(), 0.4f);
        }

        [UnityTest]
        public IEnumerator G13_AHatIsEarnedPutOnInTheBurrowAndStillOnTomorrow()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Mesh OnHerHead() => Object.FindAnyObjectByType<BunnyBody>().Hat.sharedMesh;
            HatData hat = driver.Content.Hats.Single(h => h.Feat == Feat.ReachTheStampede);

            yield return Submit("title-burrow");
            yield return Submit("burrow-hats");
            yield return Submit(hat.name);
            Assert.IsNull(driver.Hat, "not earned yet");
            StringAssert.Contains(hat.Hint, root.Q<Label>("shelf-hint").text);
            yield return Submit("burrow-done");

            // The Stampede is on from the start.
            driver.Play(1f);
            yield return new WaitForSeconds(1.5f);
            driver.Run.GoHome();
            yield return new WaitForSeconds(0.2f);
            CollectionAssert.Contains(driver.NewHats, hat);
            StringAssert.Contains(hat.Title, root.Q<Label>("over-hat").text);
            Assert.AreEqual(DisplayStyle.Flex, root.Q("over-hat").style.display.value);

            driver.GoToTitle();
            yield return null;
            yield return Submit("title-burrow");
            yield return Submit("burrow-hats");
            yield return Submit(hat.name);
            yield return null;
            Assert.AreSame(hat.Mesh, OnHerHead());

            yield return Load("Run");
            yield return null;
            Assert.AreSame(hat.Mesh, OnHerHead());
            yield return Submit("title-burrow");
            yield return Submit("burrow-hats");
            yield return Submit(hat.name);
            yield return null;
            Assert.IsNull(OnHerHead(), "a second tap takes it off");
        }

        [UnityTest]
        public IEnumerator TheFullGameIsSoldOnlyBehindASumAndTakesNothingAway()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var shop = new SlowShop();
            driver.Shop = shop;
            driver.Burrow.Bank(7);
            Assert.IsTrue(root.Q("title").Contains(root.Q("title-grown-ups")), "the only way in is from the title screen");

            yield return Submit("title-grown-ups");
            Assert.AreEqual(DisplayStyle.None, root.Q("offer").resolvedStyle.display);
            yield return Submit("key-1");
            yield return Submit("gate-check");
            Assert.AreEqual(DisplayStyle.None, root.Q("offer").resolvedStyle.display, "that was the wrong answer");
            yield return DoTheSum(root);
            Assert.AreEqual(DisplayStyle.Flex, root.Q("offer").resolvedStyle.display);
            StringAssert.Contains(shop.Price, root.Q<Button>("buy").text);

            foreach (ShopAnswer no in new[] { ShopAnswer.CannotAsk, ShopAnswer.NotTheirs })
            {
                yield return Submit("restore");
                Assert.IsFalse(root.Q<Button>("buy").enabledSelf, "one question at a time");
                shop.Answer(no);
                Assert.IsFalse(driver.Burrow.HasFullGame);
                Assert.IsTrue(root.Q<Button>("buy").enabledSelf);
            }

            yield return Submit("buy");
            Assert.IsFalse(driver.Burrow.HasFullGame, "the shop has not answered yet");
            shop.Answer(ShopAnswer.Theirs);
            Assert.IsTrue(driver.Burrow.HasFullGame);
            Assert.AreEqual(7, driver.Burrow.Clover);
            Assert.AreEqual(DisplayStyle.None, root.Q<Button>("buy").style.display.value, "nothing left to sell");

            yield return Submit("offer-done");
            yield return Submit("title-grown-ups");
            Assert.AreEqual(DisplayStyle.None, root.Q("offer").resolvedStyle.display, "the sum comes first every time");
        }

        [UnityTest]
        public IEnumerator OnlyTheFullGameHasAChoiceOfMapsAndItIsRemembered()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            var button = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Button>("title-map");
            MapData home = driver.Content.Map, away = driver.Content.FullGameMaps.Last();
            yield return null;
            Assert.AreEqual(DisplayStyle.None, button.resolvedStyle.display, "nobody is told about what they do not have");

            yield return Submit("title-grown-ups");
            driver.Burrow.HasFullGame = true;
            yield return Submit("gate-back");
            Assert.AreEqual(DisplayStyle.Flex, button.resolvedStyle.display);
            StringAssert.Contains(home.Title, button.text);
            foreach (MapData map in driver.Content.FullGameMaps)
            {
                yield return Submit("title-map");
                StringAssert.Contains(map.Title, button.text);
                Assert.AreSame(map, driver.Run.MapKind, "it is there to see behind the title");
                Assert.AreSame(map.Look.Sky, RenderSettings.skybox);
            }

            driver.Play(Run.QuickHopLength);
            Assert.AreSame(away, driver.Run.MapKind);
            driver.PlayAgain();
            Assert.AreSame(away, driver.Run.MapKind);
            yield return new WaitForSeconds(0.5f);
            driver.Pause();
            yield return null;
            yield return Submit("give-up");
            float clock = driver.Run.Clock;
            Assert.IsTrue(driver.CanCarryOn);
            yield return Submit("title-map");
            StringAssert.Contains(home.Title, button.text);
            Assert.AreEqual(clock, driver.Run.Clock, "the run that is waiting is left alone");
            Assert.AreSame(away, driver.Run.MapKind);
            foreach (MapData _ in driver.Content.FullGameMaps) yield return Submit("title-map");

            driver.PlayFamily(FamilySeed.From(3, 1, 4, 1));
            Assert.AreSame(home, driver.Run.MapKind, "a family seed is the same garden for everybody");
            driver.Pause();
            yield return null;
            yield return Submit("give-up");
            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Play(Run.FullLength);
            Assert.AreSame(away, driver.Run.MapKind);
        }

        [UnityTest]
        public IEnumerator ABossOfTheFullGameIsDrawnAndNamedAllTheWayToTheEnd()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Burrow.HasFullGame = true;
            driver.Burrow.KeepBest(99999);
            for (int i = 0; i < 60 && driver.Run.Phase != RunPhase.Won; i++)
            {
                driver.Play(Run.FullLength);
                if (driver.Run.BossKind == driver.Content.Map.Bosses[0]) continue;
                using var bot = new RunBot(driver.Run) { SeekGateAt = 240f };
                bot.PlayUntil(() => driver.Run.Phase == RunPhase.Won || driver.Run.Phase == RunPhase.Over, 600f);
            }
            Assert.AreEqual(RunPhase.Won, driver.Run.Phase);
            // The bot has played it all in one long frame. She wins once more in one of the usual length.
            PropertyInfo phase = typeof(Run).GetProperty("Phase");
            phase.SetValue(driver.Run, RunPhase.Playing);
            yield return null;
            phase.SetValue(driver.Run, RunPhase.Won);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(IsShown(root.Q("won")), "first she sees him fall asleep");
            float since = Time.realtimeSinceStartup;
            yield return Until(() => IsShown(root.Q("won")), "the page comes");
            Assert.That(Time.realtimeSinceStartup - since, Is.InRange(0.5f, 1.5f));

            BossData kind = driver.Run.BossKind;
            Assert.AreEqual($"{kind.Ending}!", root.Q<Label>("won-title").text);
            StringAssert.Contains($"{driver.Run.Defeats} splats (best 99999)", root.Q<Label>("won-line").text, "something to stay for");
            Assert.AreSame(kind.Nap, GameObject.Find("Boss").GetComponent<MeshFilter>().sharedMesh);
            driver.Run.GoHome();
            yield return null;
            yield return null;
            StringAssert.StartsWith(kind.Ending, root.Q<Label>("over-line").text);
            StringAssert.Contains($"{driver.Run.Defeats} splats (best 99999)", root.Q<Label>("over-line").text);
        }

        [UnityTest]
        public IEnumerator TheBackButtonClosesAPageBeforeItUnpauses()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Play(Run.FullLength);
            yield return null;
            driver.Pause();
            yield return null;
            yield return Submit("paused-settings");

            yield return Press(GamepadButton.Start);
            Assert.IsTrue(driver.Paused);
            Assert.IsFalse(root.Q("paused").ClassListContains("hidden"));
            yield return Press(GamepadButton.Start);
            Assert.IsFalse(driver.Paused);
        }

        [UnityTest]
        public IEnumerator TheCreditsAndWhatTheGameIsMadeOfOpenFromSettings()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var words = root.Q<ScrollView>("credits-words");
            string[] credits = CreditsScreen.Groups(Resources.Load<TextAsset>(CreditsScreen.Credits).text);
            string[] about = CreditsScreen.Groups(Resources.Load<TextAsset>(CreditsScreen.About).text).Prepend($"Version {Application.version}").ToArray();
            string[] smallPrint = CreditsScreen.Groups(Resources.Load<TextAsset>(CreditsScreen.SmallPrint).text);

            yield return Submit("title-settings");
            yield return Submit("settings-credits");
            Assert.IsTrue(IsShown(words));
            Check(credits);
            yield return Submit("credits-more");
            Check(about);
            yield return Submit("credits-done");
            yield return Submit("settings-about");
            Check(about);
            yield return Submit("credits-more");
            Check(smallPrint);

            // A finger that lands on a paragraph half out of sight is about to drag, so nothing may jump under it.
            VisualElement half = words.Children().First(group => group.worldBound.yMax > words.worldBound.yMax + 1f);
            using (PointerDownEvent press = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = half.worldBound.min + Vector2.one }))
            {
                press.target = half.Q<Label>();
                press.target.SendEvent(press);
            }
            yield return null;
            Assert.AreEqual(0f, words.scrollOffset.y, "jumped under a finger");

            // A controller has no finger to drag with, so it walks through the words.
            using (NavigationMoveEvent up = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Up))
            {
                up.target = root.Q("credits-done");
                ((VisualElement)up.target).Focus();
                up.target.SendEvent(up);
            }
            yield return null;
            Assert.IsTrue(words.Contains((VisualElement)root.focusController.focusedElement), "up from the buttons are the words");
            words.Children().Last().Focus();
            yield return null;
            Assert.Greater(words.scrollOffset.y, 0f);

            yield return Submit("credits-more");
            Check(about);
            Assert.AreEqual(0f, words.scrollOffset.y, "back at the top");
            yield return Submit("credits-more");
            yield return Submit("credits-done");
            Assert.IsTrue(IsShown(root.Q("settings-done")));
            yield return Submit("settings-done");

            driver.Play(Run.FullLength);
            yield return null;
            driver.Pause();
            yield return Submit("paused-settings");
            yield return Submit("settings-credits");
            Check(credits);
            Assert.IsFalse(IsShown(root.Q("hud")));
            yield return Submit("credits-done");
            yield return Submit("settings-done");
            Assert.IsTrue(driver.Paused);

            void Check(string[] groups)
            {
                Label[] shown = words.Query<Label>().ToList().ToArray();
                Assert.AreEqual(string.Join("\n", groups), string.Join("\n", shown.Select(label => label.text)));
                foreach (Label label in shown) Assert.LessOrEqual(label.worldBound.xMax, words.worldBound.xMax + 1f, $"runs off the side: {label.text}");
            }
        }

        /// <summary>Answers when it is told to.</summary>
        private sealed class SlowShop : IShop
        {
            private System.Action<ShopAnswer> _answered;

            public string Price => "$1.23";
            public void Buy(System.Action<ShopAnswer> answered) => _answered = answered;
            public void Restore(System.Action<ShopAnswer> answered) => _answered = answered;
            public void Answer(ShopAnswer answer) => _answered(answer);
        }

        private static IEnumerator DoTheSum(VisualElement root)
        {
            string[] words = { "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen" };
            string[] sum = root.Q<Label>("gate-question").text.TrimEnd('?').Split(' ');
            int answer = (System.Array.IndexOf(words, sum[2]) + 6) * (System.Array.IndexOf(words, sum[4]) + 6);
            foreach (char digit in answer.ToString()) yield return Submit($"key-{digit}");
            yield return Submit("gate-check");
        }

        [UnityTest]
        public IEnumerator G10_FourWordsPlayTheSameGardenAgainAndAgain()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            yield return Submit("title-family");
            foreach (string word in new[] { "Moon", "Duck", "Teapot", "Egg" }) yield return Submit(word);
            yield return Submit("seed-undo");
            yield return Submit("Sock");
            yield return Submit("seed-play");

            Assert.IsFalse(driver.OnTitle);
            Assert.AreEqual("Moon Duck Teapot Sock", FamilySeed.Say(driver.Run.Seed));
            Assert.AreEqual(Burrow.FreeItems(driver.Content), driver.Run.Open, "the whole free game, though none of it was bought");

            ulong map = driver.Run.Map.Fingerprint;
            driver.Run.GoHome();
            yield return new WaitForSeconds(0.2f);
            yield return Submit("again");
            Assert.AreEqual(map, driver.Run.Map.Fingerprint);
            Assert.AreEqual(RunPhase.Playing, driver.Run.Phase);
        }

        // Sent straight to the button: menus ignore devices while the editor is in the background.
        private static IEnumerator Submit(string name)
        {
            var button = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Button>(name);
            Assert.IsNotNull(button, name);
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
            yield return null;
            yield return null;
        }

        private IEnumerator Press(GamepadButton button)
        {
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(button));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            yield return null;
        }

        private static void Touch(Touchscreen screen, int id, UnityEngine.InputSystem.TouchPhase phase, Vector2 position) =>
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = position });

        private static IEnumerator Load(string scene)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/RadishRampage/Scenes/{scene}.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        private static float AverageDistance(Swarm swarm)
        {
            float total = 0f;
            foreach (float2 position in swarm.Positions) total += math.distance(position, GreyHill.Start);
            return total / swarm.Count;
        }
    }
}
#endif
