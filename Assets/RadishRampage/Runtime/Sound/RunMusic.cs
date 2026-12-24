using System;
using System.Collections.Generic;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>
    /// Plays the music, and the sounds of the place under it, and fades to whatever suits the moment. Tracks are found
    /// by file name, as noises are. They are not in git, so there may be none.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class RunMusic : MonoBehaviour
    {
        /// <summary>Folders inside Resources.</summary>
        public const string Music = "Music", Ambience = "Ambience";
        /// <summary>Tracks. Every map has one as well, called after the map.</summary>
        public const string Title = "Title", Boss = "Boss", Stampede = "Stampede";
        public const float FadeSeconds = 1.5f;

        [SerializeField] private RunDriver _driver;

        private Layer[] _layers = Array.Empty<Layer>();

        /// <summary>What suits the moment. Cards and pauses change nothing.</summary>
        public static string TrackFor(bool resting, bool stampede, bool boss, string map) => resting ? Title : stampede ? Stampede : boss ? Boss : map;

        private void Awake() => Use(Load(Music), Load(Ambience));

        /// <summary>Plays from these instead, for tests.</summary>
        public void Use(params SoundBank[] banks)
        {
            foreach (AudioSource source in GetComponents<AudioSource>()) DestroyImmediate(source);
            _layers = Array.ConvertAll(banks, bank => new Layer(bank, gameObject));
        }

        private static SoundBank Load(string folder) => new SoundBank(Array.Empty<AudioClip>(), Resources.LoadAll<AudioClip>(folder));

        private void LateUpdate() => Step(Time.unscaledDeltaTime);

        public void Step(float seconds)
        {
            Run run = _driver.Run;
            string track = TrackFor(_driver.OnTitle || run.Phase == RunPhase.Over, run.IsStampede, run.Boss != null && !run.BossBeaten, run.MapKind.Title);
            foreach (Layer layer in _layers) layer.Step(track, _driver.Settings.MusicPercent / 100f, seconds / FadeSeconds);
        }

        /// <summary>One track at a time, except while the next one fades in over the last.</summary>
        private sealed class Layer
        {
            private readonly SoundBank _bank;
            private readonly AudioSource[] _sources = new AudioSource[2];
            private readonly float[] _levels = new float[2];
            private string _track;
            private int _on;

            public Layer(SoundBank bank, GameObject owner)
            {
                _bank = bank;
                for (int i = 0; i < _sources.Length; i++)
                {
                    _sources[i] = owner.AddComponent<AudioSource>();
                    _sources[i].playOnAwake = false;
                    _sources[i].loop = true;
                    // The other volume setting is for the noises.
                    _sources[i].ignoreListenerVolume = true;
                }
            }

            public void Step(string track, float volume, float fade)
            {
                IReadOnlyList<AudioClip> clips = _bank.Find(track);
                // With nothing for this moment, the last track plays on.
                if (track != _track && clips.Count > 0)
                {
                    _track = track;
                    _on = 1 - _on;
                    _levels[_on] = 0f;
                    _sources[_on].clip = clips[UnityEngine.Random.Range(0, clips.Count)];
                    _sources[_on].Play();
                }
                for (int i = 0; i < _sources.Length; i++)
                {
                    _levels[i] = Mathf.MoveTowards(_levels[i], i == _on ? 1f : 0f, fade);
                    _sources[i].volume = _levels[i] * volume;
                    if (i == _on || _levels[i] > 0f || _sources[i].clip == null) continue;
                    _sources[i].Stop();
                    _sources[i].clip = null;
                }
            }
        }
    }
}
