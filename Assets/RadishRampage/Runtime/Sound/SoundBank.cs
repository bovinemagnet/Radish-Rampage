using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>
    /// Finds sounds by file name, so dropping a file in a folder is all it takes. The family's own sounds
    /// play instead of the stand-ins. Nothing in the project points at them, because they are not in git.
    /// </summary>
    public sealed class SoundBank
    {
        /// <summary>Folders inside Resources.</summary>
        public const string StandIns = "Sounds";
        public const string Ours = "Our sounds";

        private readonly Dictionary<string, List<AudioClip>> _clips = new Dictionary<string, List<AudioClip>>(StringComparer.OrdinalIgnoreCase);
        private readonly AudioClip[] _ours;

        public SoundBank(IEnumerable<AudioClip> standIns, IEnumerable<AudioClip> ours)
        {
            _ours = ours.ToArray();
            foreach (IGrouping<string, AudioClip> noise in _ours.GroupBy(clip => NoiseOf(clip.name), StringComparer.OrdinalIgnoreCase)) _clips[noise.Key] = noise.ToList();
            foreach (AudioClip clip in standIns)
                if (!_clips.ContainsKey(clip.name)) _clips[clip.name] = new List<AudioClip> { clip };
        }

        public static SoundBank Load() => new SoundBank(Resources.LoadAll<AudioClip>(StandIns), Resources.LoadAll<AudioClip>(Ours));

        /// <summary>The names of the family's own files.</summary>
        public IEnumerable<string> OurFiles => _ours.Select(clip => clip.name);

        /// <summary>Every sound for a noise. When there are several, any of them will do.</summary>
        public IReadOnlyList<AudioClip> Find(string noise) => _clips.TryGetValue(noise, out List<AudioClip> clips) ? clips : (IReadOnlyList<AudioClip>)Array.Empty<AudioClip>();

        /// <summary>The family's own files that are not named after anything, most likely a slip of the keyboard.</summary>
        public IEnumerable<string> Misspelt(RunContent content)
        {
            var noises = new HashSet<string>(Noises.All(content), StringComparer.OrdinalIgnoreCase);
            return OurFiles.Where(file => !noises.Contains(NoiseOf(file)));
        }

        /// <summary>"Pea 2" and "Pea (3)" are both noises for a Pea.</summary>
        public static string NoiseOf(string file) => Regex.Replace(file.Replace('’', '\''), @"[\s_-]*\(?\d+\)?$", "").Trim();
    }
}
