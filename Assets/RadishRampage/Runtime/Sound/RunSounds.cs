using System.Collections.Generic;
using RadishRampage.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>Makes the noises for a run, by watching it as <see cref="RunView"/> does. A run never knows it can be heard.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class RunSounds : MonoBehaviour
    {
        // Few enough to stay clear, and cheap, when hundreds of vegetables burst at once.
        private const int MostAtOnce = 12;
        private const float WeaponLoudness = 0.3f;
        private const float SplatLoudness = 0.45f;
        private const float MomentLoudness = 0.8f;
        private const float ShortestGap = 0.07f;
        /// <summary>For stings and footprints, which would otherwise never stop.</summary>
        private const float LongGap = 0.5f;

        [SerializeField] private RunDriver _driver;
        [SerializeField] private UIDocument _screens;

        private readonly Dictionary<string, float> _playedAt = new Dictionary<string, float>();
        private readonly Dictionary<string, int> _asked = new Dictionary<string, int>();
        private readonly float[] _damage = new float[Loadout.SlotsPerKind];
        private AudioSource[] _sources;
        private SoundBank _bank;
        private Run _run;
        private int _next;
        private int _level;
        private bool _over;
        private BossMood _mood;

        /// <summary>How often a noise has been played, for tests: a test run has no loudspeaker.</summary>
        public int TimesPlayed(string noise) => _asked.TryGetValue(noise, out int times) ? times : 0;

        private void Awake()
        {
            _bank = SoundBank.Load();
            _sources = new AudioSource[MostAtOnce];
            for (int i = 0; i < MostAtOnce; i++)
            {
                _sources[i] = gameObject.AddComponent<AudioSource>();
                _sources[i].playOnAwake = false;
            }
        }

        private void Start()
        {
            _screens.rootVisualElement.RegisterCallback<ClickEvent>(tap => Press(tap.target), TrickleDown.TrickleDown);
            _screens.rootVisualElement.RegisterCallback<NavigationSubmitEvent>(press => Press(press.target), TrickleDown.TrickleDown);
#if UNITY_EDITOR
            foreach (string file in _bank.Misspelt(_driver.Content))
                Debug.LogWarning($"Nothing in the game is called \"{SoundBank.NoiseOf(file)}\", so {file} will not be heard.");
#endif
        }

        private void Press(IEventHandler pressed)
        {
            if (pressed is Button) Play(Noises.Button, MomentLoudness);
        }

        private void LateUpdate()
        {
            Run run = _driver.Run;
            if (run != _run) Meet(run);
            if (_driver.Stepped) Listen(run);
        }

        /// <summary>A run that has just been loaded has levels and damage already. They are old news.</summary>
        private void Meet(Run run)
        {
            _run = run;
            _level = run.Experience.Level;
            _over = run.Phase == RunPhase.Over;
            _mood = BossMood.Stalk;
            for (int slot = 0; slot < _damage.Length; slot++) _damage[slot] = run.DamageBy(slot);
        }

        private void Listen(Run run)
        {
            RunContent content = _driver.Content;
            RunEvents events = run.Events;
            void On(RunEvents happened, string noise)
            {
                if ((events & happened) != 0) Play(noise, MomentLoudness);
            }

            On(RunEvents.Binky, Noises.Binky);
            On(RunEvents.Twist, Noises.Twist);
            On(RunEvents.Thump, Noises.Thump);
            On(RunEvents.Dug, Noises.Dig);
            On(RunEvents.PoppedUp, Noises.PopUp);
            On(RunEvents.CavedIn, Noises.CaveIn);
            On(RunEvents.Plop, Noises.Plop);
            On(RunEvents.DroppingBurst, Noises.Burst);
            On(RunEvents.Hurt, Noises.Ouch);
            On(RunEvents.Healed, Noises.Heart);
            On(RunEvents.ChestOpened, Noises.Crate);
            On(RunEvents.ShrineWoke, Noises.Scarecrow);
            On(RunEvents.Stampede, Noises.Stampede);
            On(RunEvents.Snooze, Noises.Snooze);
            On(RunEvents.Combined, Noises.Recipe);
            On(RunEvents.Sniff, Noises.Sniff);
            On(RunEvents.Splat, Noises.Splat);
            On(RunEvents.BossWoke, run.BossKind.Title);
            On(RunEvents.BossBeaten, Noises.BossBeaten);

            foreach (Splat splat in run.Splats)
                if (splat.Kind != Run.BossSplat) Play(content.Enemies[splat.Kind].Title, SplatLoudness);
            if (run.Pops.Count > 0) Play(Noises.Burst, WeaponLoudness);
            if ((events & RunEvents.Clang) != 0) Play(Noises.Clang, WeaponLoudness, LongGap);

            for (int slot = 0; slot < run.Loadout.Weapons.Count; slot++)
            {
                WeaponData weapon = run.Weapon(slot);
                // What circles Radish never stops, so it is only heard when it stings.
                bool stings = weapon.Behaviour == WeaponBehaviour.Orbit;
                if (stings ? run.DamageBy(slot) > _damage[slot] : run.HasFired(slot))
                    Play(weapon.Title, WeaponLoudness, stings || weapon.Behaviour == WeaponBehaviour.Trail ? LongGap : ShortestGap);
                _damage[slot] = run.DamageBy(slot);
            }

            if (run.Experience.Level > _level) Play(Noises.LevelUp, MomentLoudness);
            _level = run.Experience.Level;

            // It roars to warn that something is coming, and again for every bark.
            Boss boss = run.Boss;
            if (boss != null && boss.Mood != _mood)
            {
                bool warns = boss.Mood == BossMood.WindUp && boss.Done == 0, barks = boss.Mood == BossMood.Act && boss.Move.Trick == BossTrick.Bark;
                if (warns || barks) Play(run.BossKind.Title, MomentLoudness);
                if (boss.IsUnder) Play(Noises.Dig, MomentLoudness);
                else if (_mood == BossMood.Act && boss.Move.Trick == BossTrick.Burrow) Play(Noises.PopUp, MomentLoudness);
                _mood = boss.Mood;
            }

            bool over = run.Phase == RunPhase.Over;
            if (over && !_over && run.Hearts <= 0) Play(Noises.Flop, MomentLoudness);
            _over = over;
        }

        private void Play(string noise, float loudness, float gap = ShortestGap)
        {
            if (_playedAt.TryGetValue(noise, out float last) && Time.unscaledTime - last < gap) return;
            IReadOnlyList<AudioClip> clips = _bank.Find(noise);
            if (clips.Count == 0) return;

            _playedAt[noise] = Time.unscaledTime;
            _asked[noise] = TimesPlayed(noise) + 1;
            AudioSource source = _sources[_next];
            _next = (_next + 1) % MostAtOnce;
            source.clip = clips[Random.Range(0, clips.Count)];
            source.volume = loudness;
            // A little different every time, or the same splat twice a second soon grates.
            source.pitch = Random.Range(0.93f, 1.07f);
            source.Play();
        }
    }
}
