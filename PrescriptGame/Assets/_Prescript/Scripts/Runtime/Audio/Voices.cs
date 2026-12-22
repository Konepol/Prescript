using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Wordless voices under the subtitles: a run of short syllables in each speaker's pitch and pace, or breath for
    /// a whisper. Narration in brackets and pager text stay silent; stage directions in brackets are not spoken.
    /// </summary>
    public static class Voices
    {
        struct Voice { public float hz, gap, volume; public Voice(float hz, float gap, float volume) { this.hz = hz; this.gap = gap; this.volume = volume; } }

        static readonly Dictionary<string, Voice> ByName = new(System.StringComparer.OrdinalIgnoreCase)
        {
            ["Hwan"] = new Voice(118f, 0.095f, 0.55f),
            ["Celine"] = new Voice(178f, 0.12f, 0.5f),
            ["Pip"] = new Voice(232f, 0.085f, 0.5f),
            ["Old woman"] = new Voice(205f, 0.13f, 0.45f),
        };
        static readonly Voice Stranger = new(150f, 0.1f, 0.45f);

        static readonly Dictionary<string, AudioClip[]> clips = new();
        static AudioSource source;

        /// <summary>Speaks a line for about as long as it shows; stop the returned routine to cut it off.</summary>
        public static IEnumerator Speak(DialogueLine line)
        {
            if (string.IsNullOrEmpty(line.speaker) || line.speaker.Contains("pager") || string.IsNullOrEmpty(line.text)) yield break;
            string text = line.text.TrimStart();
            bool whisper = text.StartsWith("(whisper");
            bool soft = text.StartsWith("(quiet") || text.StartsWith("(soft") || text.StartsWith("(from inside");
            string spoken = StripDirections(text);
            int letters = 0;
            foreach (char c in spoken) if (char.IsLetter(c)) letters++;
            if (letters == 0) yield break;

            var v = ByName.TryGetValue(line.speaker, out var known) ? known : Stranger;
            var set = Clips(line.speaker, v.hz, whisper);
            var rng = new System.Random(line.text.GetHashCode());
            float gap = whisper ? v.gap * 1.25f : v.gap;
            int syllables = Mathf.Clamp(letters / 3, 2, Mathf.Max(2, (int)(line.seconds * 0.8f / gap)));
            float volume = v.volume * (whisper ? 0.8f : soft ? 0.6f : 1f);
            int i = 0;
            foreach (char c in spoken)
            {
                if (i >= syllables) break;
                // A beat of silence at each pause in the line.
                if (c == ',' || c == '.' || c == '?' || c == '!') { yield return new WaitForSeconds(gap * 1.6f); continue; }
                if (!char.IsLetter(c) || rng.NextDouble() > 0.34) continue;
                Play(set[rng.Next(set.Length)], volume * (0.85f + 0.15f * (float)rng.NextDouble()));
                i++;
                yield return new WaitForSeconds(gap * (0.85f + 0.3f * (float)rng.NextDouble()));
            }
        }

        static string StripDirections(string text)
        {
            var sb = new System.Text.StringBuilder(text.Length);
            int depth = 0;
            foreach (char c in text)
            {
                if (c == '(' || c == '[') { depth++; continue; }
                if (c == ')' || c == ']') { depth = Mathf.Max(0, depth - 1); continue; }
                if (depth == 0) sb.Append(c);
            }
            return sb.ToString();
        }

        static AudioClip[] Clips(string speaker, float hz, bool whisper)
        {
            string key = speaker + (whisper ? "/w" : "");
            if (clips.TryGetValue(key, out var set) && set[0]) return set;
            set = new AudioClip[10];
            for (int k = 0; k < set.Length; k++)
                set[k] = ProceduralSfx.Syllable(hz * (k % 2 == 0 ? 1f : 1.07f), k / 2, whisper, key.GetHashCode() + k);
            clips[key] = set;
            return set;
        }

        static void Play(AudioClip clip, float volume)
        {
            if (!source)
            {
                var listener = Object.FindAnyObjectByType<AudioListener>();
                if (!listener) return;
                var go = new GameObject("Voice");
                go.transform.SetParent(listener.transform, false);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }
            source.PlayOneShot(clip, volume);
        }
    }
}
