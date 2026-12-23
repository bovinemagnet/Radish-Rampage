using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace RadishRampage.EditorTools
{
    /// <summary>
    /// Makes a stand-in for every noise, so there is always something to hear until the family records its own.
    /// Change a noise here and make them again, or drop a file in "Our sounds" to replace it.
    /// </summary>
    public static class GardenSounds
    {
        public const string Folder = "Assets/RadishRampage/Resources/" + SoundBank.StandIns;
        public const string OursFolder = "Assets/RadishRampage/Resources/" + SoundBank.Ours;
        private const int Rate = 22050;
        private const float Loudest = 0.8f;

        private enum Wave { Tone, Buzz, Hiss }

        /// <summary>One sweep. For a hiss, the pitches are how bright it is.</summary>
        private struct Voice
        {
            public Wave Wave;
            public float At, For, From, To, Loud, Wobble;
        }

        private static Voice Tone(float at, float seconds, float from, float to, float loud = 0.5f, float wobble = 0f) =>
            new Voice { Wave = Wave.Tone, At = at, For = seconds, From = from, To = to, Loud = loud, Wobble = wobble };

        private static Voice Buzz(float at, float seconds, float from, float to, float loud = 0.4f, float wobble = 0f) =>
            new Voice { Wave = Wave.Buzz, At = at, For = seconds, From = from, To = to, Loud = loud, Wobble = wobble };

        private static Voice Hiss(float at, float seconds, float from, float to, float loud = 0.5f) =>
            new Voice { Wave = Wave.Hiss, At = at, For = seconds, From = from, To = to, Loud = loud };

        private static readonly Dictionary<string, Voice[]> Recipes = new Dictionary<string, Voice[]>
        {
            ["Carrot Boomerang"] = new[] { Hiss(0f, 0.22f, 600f, 2200f), Tone(0f, 0.2f, 300f, 500f, 0.2f) },
            ["Watering Can"] = new[] { Hiss(0f, 0.35f, 3500f, 1200f) },
            ["Muddy Paws"] = new[] { Hiss(0f, 0.1f, 700f, 200f), Tone(0f, 0.09f, 170f, 80f) },
            ["Acorn Sling"] = new[] { Tone(0f, 0.08f, 900f, 480f), Hiss(0f, 0.03f, 4000f, 2000f, 0.3f) },
            ["Dandelion Puff"] = new[] { Hiss(0f, 0.3f, 1500f, 400f) },
            ["Bee Escort"] = new[] { Buzz(0f, 0.2f, 230f, 270f, 0.4f, 28f) },
            ["Runaway Mower"] = new[] { Buzz(0f, 0.5f, 70f, 115f, 0.5f, 22f), Hiss(0f, 0.4f, 900f, 1400f, 0.15f) },
            ["Garden Gnome"] = new[] { Tone(0f, 0.1f, 520f, 520f), Tone(0.12f, 0.18f, 390f, 380f) },
            ["Wheelie Bin"] = new[] { Hiss(0f, 0.45f, 500f, 250f, 0.7f), Buzz(0f, 0.4f, 50f, 42f, 0.3f, 14f) },
            ["Grumpy Cloud"] = new[] { Hiss(0f, 0.06f, 7000f, 3000f, 0.6f), Hiss(0.03f, 0.8f, 600f, 90f, 0.9f) },

            ["The Whole Bunch"] = new[] { Hiss(0f, 0.4f, 500f, 3000f), Tone(0f, 0.12f, 300f, 520f, 0.25f), Tone(0.08f, 0.12f, 380f, 640f, 0.25f), Tone(0.16f, 0.14f, 480f, 800f, 0.25f) },
            ["Soup of the Day"] = new[] { Hiss(0f, 0.3f, 900f, 250f, 0.7f), Tone(0f, 0.25f, 260f, 90f, 0.6f, 12f) },
            ["Muddy Puddles"] = new[] { Hiss(0f, 0.2f, 1800f, 200f), Tone(0f, 0.16f, 200f, 70f) },
            ["Lucky Conker"] = new[] { Tone(0f, 0.1f, 700f, 330f, 0.6f), Tone(0.06f, 0.14f, 1320f, 1320f, 0.25f) },
            ["Dandelion Clock"] = new[] { Hiss(0f, 0.45f, 2600f, 400f), Tone(0f, 0.05f, 1500f, 1500f, 0.25f), Tone(0.16f, 0.05f, 1200f, 1200f, 0.25f) },
            ["Angry Hive"] = new[] { Buzz(0f, 0.55f, 170f, 290f, 0.5f, 34f) },
            ["The Fishing Club"] = new[] { Tone(0f, 0.1f, 520f, 520f), Tone(0.1f, 0.1f, 650f, 650f), Tone(0.2f, 0.2f, 390f, 380f), Hiss(0.05f, 0.25f, 1600f, 500f, 0.3f) },
            ["Clean Sweep"] = new[] { Buzz(0f, 0.45f, 90f, 150f, 0.4f, 22f), Tone(0.05f, 0.08f, 900f, 1400f, 0.25f), Tone(0.18f, 0.08f, 1000f, 1600f, 0.25f), Tone(0.3f, 0.08f, 1100f, 1800f, 0.25f) },
            ["The Big Skip"] = new[] { Hiss(0f, 0.5f, 400f, 150f, 0.8f), Buzz(0f, 0.5f, 42f, 34f, 0.4f, 12f), Tone(0f, 0.12f, 180f, 120f, 0.4f) },
            ["Rude Awakening"] = new[] { Hiss(0f, 0.6f, 5000f, 120f, 0.8f), Buzz(0f, 0.08f, 1200f, 1200f, 0.3f), Buzz(0.12f, 0.08f, 1200f, 1200f, 0.3f), Buzz(0.24f, 0.08f, 1200f, 1200f, 0.3f) },

            ["Pea"] = new[] { Hiss(0f, 0.08f, 2500f, 700f, 0.4f), Tone(0f, 0.09f, 620f, 260f) },
            ["Leek"] = new[] { Hiss(0f, 0.16f, 1800f, 300f), Tone(0f, 0.14f, 340f, 130f) },
            ["Sprout"] = new[] { Hiss(0f, 0.1f, 1200f, 300f), Tone(0f, 0.12f, 450f, 170f, 0.5f, 25f) },
            ["Spud"] = new[] { Hiss(0f, 0.12f, 900f, 200f), Tone(0f, 0.16f, 240f, 90f) },
            ["Onion"] = new[] { Hiss(0f, 0.4f, 1600f, 250f, 0.6f), Tone(0f, 0.14f, 380f, 150f, 0.5f) },
            ["Chilli"] = new[] { Hiss(0f, 0.07f, 6000f, 2500f, 0.6f), Tone(0f, 0.1f, 880f, 300f, 0.4f) },
            ["Half a Spud"] = new[] { Hiss(0f, 0.08f, 1300f, 400f), Tone(0f, 0.09f, 420f, 190f) },
            ["The Marrow's Big Brother"] = new[] { Buzz(0f, 1.1f, 95f, 52f, 0.6f, 9f), Hiss(0f, 0.9f, 500f, 150f, 0.4f) },
            ["Tomato"] = new[] { Hiss(0f, 0.16f, 1300f, 250f, 0.6f), Tone(0f, 0.12f, 330f, 110f) },
            ["Aubergine Knight"] = new[] { Hiss(0f, 0.12f, 1000f, 220f, 0.6f), Tone(0f, 0.16f, 260f, 90f), Tone(0.1f, 0.22f, 1250f, 1180f, 0.35f) },
            ["Runner Bean"] = new[] { Hiss(0f, 0.05f, 3000f, 1200f, 0.4f), Tone(0f, 0.05f, 700f, 900f), Tone(0.06f, 0.07f, 900f, 380f) },
            ["The Ride-On Mower"] = new[] { Buzz(0f, 0.12f, 60f, 70f, 0.7f, 18f), Buzz(0.16f, 0.12f, 60f, 75f, 0.7f, 18f), Buzz(0.32f, 0.5f, 70f, 170f, 0.8f, 26f) },
            ["The Cat"] = new[] { Buzz(0f, 0.16f, 520f, 880f, 0.4f, 6f), Buzz(0.16f, 0.3f, 880f, 430f, 0.4f, 6f) },
            ["The Ferret"] = new[] { Tone(0f, 0.06f, 420f, 640f, 0.6f), Tone(0.09f, 0.06f, 480f, 720f, 0.6f), Tone(0.18f, 0.06f, 440f, 680f, 0.6f), Tone(0.27f, 0.09f, 560f, 860f, 0.6f) },
            ["The Fox"] = new[] { Tone(0f, 0.12f, 620f, 980f, 0.6f), Tone(0.16f, 0.12f, 700f, 1100f, 0.6f), Buzz(0.34f, 0.25f, 900f, 420f, 0.45f, 14f) },
            ["The Dog"] = new[] { Buzz(0f, 0.16f, 240f, 130f, 0.7f, 6f), Hiss(0f, 0.1f, 1400f, 300f, 0.35f), Buzz(0.24f, 0.2f, 260f, 110f, 0.7f, 6f), Hiss(0.24f, 0.12f, 1400f, 300f, 0.35f) },

            [Noises.Binky] = new[] { Tone(0f, 0.17f, 360f, 820f) },
            [Noises.Twist] = new[] { Tone(0f, 0.22f, 500f, 1150f, 0.4f, 16f), Hiss(0f, 0.2f, 1500f, 4000f, 0.2f) },
            [Noises.Thump] = new[] { Tone(0f, 0.35f, 140f, 40f, 0.9f), Hiss(0f, 0.15f, 900f, 120f) },
            [Noises.Dig] = new[] { Hiss(0f, 0.1f, 1400f, 400f, 0.5f), Hiss(0.12f, 0.1f, 1200f, 350f, 0.5f), Hiss(0.24f, 0.22f, 1000f, 150f, 0.6f), Tone(0.24f, 0.2f, 160f, 60f, 0.4f) },
            [Noises.PopUp] = new[] { Tone(0f, 0.09f, 180f, 900f, 0.7f), Hiss(0.05f, 0.18f, 2500f, 500f, 0.35f) },
            [Noises.CaveIn] = new[] { Hiss(0f, 0.5f, 900f, 90f, 0.7f), Tone(0f, 0.45f, 120f, 38f, 0.7f), Hiss(0.3f, 0.3f, 500f, 80f, 0.4f) },
            [Noises.Plop] = new[] { Tone(0f, 0.12f, 700f, 210f) },
            [Noises.Burst] = new[] { Hiss(0f, 0.2f, 2200f, 200f, 0.6f), Tone(0f, 0.16f, 240f, 70f) },
            [Noises.Ouch] = new[] { Tone(0f, 0.22f, 1000f, 520f, 0.5f, 30f) },
            [Noises.Flop] = new[] { Tone(0f, 0.75f, 640f, 120f, 0.5f, 7f), Hiss(0.75f, 0.2f, 500f, 100f, 0.6f), Tone(0.75f, 0.2f, 110f, 50f, 0.6f) },
            [Noises.Heart] = new[] { Tone(0f, 0.1f, 660f, 660f, 0.4f), Tone(0.09f, 0.2f, 880f, 880f, 0.4f) },
            [Noises.LevelUp] = new[] { Tone(0f, 0.14f, 523f, 523f), Tone(0.1f, 0.14f, 659f, 659f), Tone(0.2f, 0.14f, 784f, 784f), Tone(0.3f, 0.35f, 1047f, 1047f) },
            [Noises.Crate] = new[] { Hiss(0f, 0.08f, 1800f, 500f, 0.5f), Tone(0.08f, 0.12f, 587f, 587f, 0.4f), Tone(0.18f, 0.25f, 880f, 880f, 0.4f) },
            [Noises.Scarecrow] = new[] { Tone(0f, 0.9f, 220f, 185f, 0.4f, 6f), Tone(0f, 0.9f, 233f, 196f, 0.3f, 5f) },
            [Noises.Stampede] = new[] { Buzz(0f, 0.45f, 147f, 147f), Buzz(0.4f, 0.9f, 220f, 215f, 0.5f, 5f), Hiss(0f, 1.2f, 200f, 300f, 0.4f) },
            [Noises.BossBeaten] = new[] { Tone(0f, 0.16f, 523f, 523f), Tone(0.15f, 0.16f, 523f, 523f), Tone(0.3f, 0.2f, 659f, 659f), Tone(0.48f, 0.7f, 784f, 784f), Tone(0.48f, 0.7f, 1047f, 1047f, 0.3f) },
            [Noises.Clang] = new[] { Tone(0f, 0.16f, 1480f, 1420f, 0.45f), Tone(0f, 0.1f, 2230f, 2140f, 0.3f) },
            [Noises.Splat] = new[] { Hiss(0f, 0.2f, 1100f, 160f, 0.8f), Tone(0f, 0.1f, 210f, 70f) },
            [Noises.Sniff] = new[] { Hiss(0f, 0.09f, 2200f, 3600f, 0.4f), Hiss(0.13f, 0.14f, 2400f, 4200f, 0.5f) },
            [Noises.Snooze] = new[] { Buzz(0f, 0.09f, 880f, 880f, 0.3f), Buzz(0.14f, 0.09f, 880f, 880f, 0.3f), Buzz(0.28f, 0.09f, 880f, 880f, 0.3f), Tone(0.45f, 0.3f, 300f, 900f) },
            [Noises.Recipe] = new[] { Tone(0f, 0.12f, 392f, 392f), Tone(0.1f, 0.12f, 523f, 523f), Tone(0.2f, 0.12f, 659f, 659f), Tone(0.3f, 0.6f, 1047f, 1047f), Tone(0.3f, 0.6f, 1319f, 1319f, 0.3f), Hiss(0.3f, 0.5f, 5000f, 9000f, 0.15f) },
            [Noises.Button] = new[] { Tone(0f, 0.06f, 720f, 600f) }
        };

        [MenuItem("Radish Rampage/Make stand-in sounds")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory(OursFolder);
            foreach (KeyValuePair<string, Voice[]> recipe in Recipes) File.WriteAllBytes($"{Folder}/{recipe.Key}.wav", Wav(Mix(recipe.Value)));
            AssetDatabase.Refresh();
        }

        private static float[] Mix(Voice[] voices)
        {
            float seconds = 0f;
            foreach (Voice voice in voices) seconds = Math.Max(seconds, voice.At + voice.For);
            var mix = new float[(int)(seconds * Rate) + 1];
            // The same hiss every time, so making them again changes nothing.
            var hiss = new Random(1);
            foreach (Voice voice in voices) Sing(voice, mix, hiss);

            float peak = 0f;
            foreach (float sample in mix) peak = Math.Max(peak, Math.Abs(sample));
            for (int i = 0; i < mix.Length; i++) mix[i] *= Loudest / peak;
            return mix;
        }

        private static void Sing(in Voice voice, float[] mix, Random random)
        {
            int start = (int)(voice.At * Rate), count = (int)(voice.For * Rate);
            double turn = 0;
            float smooth = 0f, smoother = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                double pitch = voice.From * Math.Pow(voice.To / voice.From, t) * (1 + 0.06 * Math.Sin(2 * Math.PI * voice.Wobble * i / Rate));
                turn += pitch / Rate;
                float sample;
                if (voice.Wave == Wave.Hiss)
                {
                    float open = 1f - (float)Math.Exp(-2 * Math.PI * pitch / Rate);
                    smooth += open * ((float)random.NextDouble() * 2f - 1f - smooth);
                    smoother += open * (smooth - smoother);
                    // Duller hisses lose more, so they are given it back.
                    sample = smoother / (float)Math.Sqrt(open);
                }
                else
                {
                    sample = (float)Math.Sin(2 * Math.PI * turn);
                    if (voice.Wave == Wave.Buzz) sample = (float)Math.Tanh(sample * 4f);
                }
                // In over 5 ms and gone by the end, so nothing clicks.
                float fade = Math.Min(1f, i / (0.005f * Rate)) * (1f - t) * (1f - t * 0.5f);
                mix[start + i] += sample * voice.Loud * fade;
            }
        }

        private static byte[] Wav(float[] samples)
        {
            using var stream = new MemoryStream();
            using var to = new BinaryWriter(stream);
            void Say(string word) => to.Write(System.Text.Encoding.ASCII.GetBytes(word));
            int bytes = samples.Length * 2;
            Say("RIFF");
            to.Write(36 + bytes);
            Say("WAVEfmt ");
            to.Write(16);
            to.Write((short)1);
            to.Write((short)1);
            to.Write(Rate);
            to.Write(Rate * 2);
            to.Write((short)2);
            to.Write((short)16);
            Say("data");
            to.Write(bytes);
            foreach (float sample in samples) to.Write((short)(sample * short.MaxValue));
            to.Flush();
            return stream.ToArray();
        }
    }
}
