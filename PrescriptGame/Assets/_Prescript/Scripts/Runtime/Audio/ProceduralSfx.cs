using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Placeholder sounds synthesized at runtime, so the game is never silent before real audio lands (Day 7).
    /// </summary>
    public static class ProceduralSfx
    {
        const int Rate = 44100;

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void Normalize(float[] d, float peak)
        {
            float max = 0.0001f;
            foreach (var v in d) max = Mathf.Max(max, Mathf.Abs(v));
            float k = peak / max;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        /// <summary>Steady rain on concrete: filtered noise plus scattered drops, crossfaded to loop.</summary>
        public static AudioClip Rain(float seconds = 8f)
        {
            int fade = Rate / 2;
            int n = (int)(Rate * seconds) + fade;
            var d = new float[n];
            var rng = new System.Random(7);
            float lp = 0f, lp2 = 0f, drop = 0f, dropDecay = 0f;
            for (int i = 0; i < n; i++)
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.3f;
                lp2 += (lp - lp2) * 0.02f;
                if (rng.NextDouble() < 0.0016)
                {
                    drop = (float)(rng.NextDouble() * 0.8 + 0.2);
                    dropDecay = 0.985f + (float)rng.NextDouble() * 0.01f;
                }
                drop *= dropDecay;
                d[i] = (lp - lp2) * 0.55f + lp2 * 1.4f + w * drop * 0.35f;
            }
            var looped = new float[n - fade];
            for (int i = 0; i < looped.Length; i++) looped[i] = d[i];
            for (int k = 0; k < fade; k++)
            {
                float t = k / (float)fade;
                looped[k] = d[k] * t + d[n - fade + k] * (1f - t);
            }
            Normalize(looped, 0.5f);
            return Make("Rain", looped);
        }

        /// <summary>Distant city hum for dry hours: low rumble with a slow swell, crossfaded to loop.</summary>
        public static AudioClip CityHum(float seconds = 10f)
        {
            int fade = Rate;
            int n = (int)(Rate * seconds) + fade;
            var d = new float[n];
            var rng = new System.Random(31);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.02f;
                lp2 += (lp - lp2) * 0.05f;
                float swell = 0.75f + 0.25f * Mathf.Sin(t * 0.7f) * Mathf.Sin(t * 0.23f + 1f);
                float mains = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.04f + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.02f;
                d[i] = (lp2 * 6f + mains) * swell;
            }
            var looped = new float[n - fade];
            for (int i = 0; i < looped.Length; i++) looped[i] = d[i];
            for (int k = 0; k < fade; k++)
            {
                float t = k / (float)fade;
                looped[k] = d[k] * t + d[n - fade + k] * (1f - t);
            }
            Normalize(looped, 0.5f);
            return Make("CityHum", looped);
        }

        static float[] Loop(float[] d, int fade)
        {
            var looped = new float[d.Length - fade];
            for (int i = 0; i < looped.Length; i++) looped[i] = d[i];
            for (int k = 0; k < fade; k++)
            {
                float t = k / (float)fade;
                looped[k] = d[k] * t + d[d.Length - fade + k] * (1f - t);
            }
            return looped;
        }

        /// <summary>Two or three people talking low across a street: syllables of band-passed noise, with pauses.</summary>
        public static AudioClip Murmur(float seconds = 9f)
        {
            int fade = Rate / 2;
            int n = (int)(Rate * seconds) + fade;
            var d = new float[n];
            var rng = new System.Random(57);
            float lp = 0f, lp2 = 0f, hp = 0f, env = 0f, target = 0f, pitch = 1f;
            int nextSyllable = 0;
            for (int i = 0; i < n; i++)
            {
                if (i >= nextSyllable)
                {
                    bool pause = rng.NextDouble() < 0.18;
                    target = pause ? 0f : 0.4f + (float)rng.NextDouble() * 0.6f;
                    pitch = 0.7f + (float)rng.NextDouble() * 0.6f;
                    nextSyllable = i + (int)(Rate * (pause ? 0.35f + rng.NextDouble() * 0.5f : 0.09f + rng.NextDouble() * 0.12f));
                }
                env += (target - env) * 0.004f;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.08f * pitch;
                lp2 += (lp - lp2) * 0.12f * pitch;
                hp += (lp2 - hp) * 0.01f;
                d[i] = (lp2 - hp) * env;
            }
            var looped = Loop(d, fade);
            Normalize(looped, 0.5f);
            return Make("Murmur", looped);
        }

        /// <summary>A radio through an open window: a tinny little tune over a talking voice.</summary>
        public static AudioClip Radio(float seconds = 10f)
        {
            int fade = Rate / 2;
            int n = (int)(Rate * seconds) + fade;
            var talk = Murmur(seconds + 0.5f);
            var voice = new float[talk.samples];
            talk.GetData(voice, 0);
            var d = new float[n];
            var rng = new System.Random(91);
            float[] scale = { 220f, 247f, 277f, 330f, 370f, 440f };
            float note = scale[0], phase = 0f, lp = 0f;
            int nextNote = 0;
            for (int i = 0; i < n; i++)
            {
                if (i >= nextNote) { note = scale[rng.Next(scale.Length)]; nextNote = i + Rate / 3; }
                phase += 2f * Mathf.PI * note / Rate;
                float tone = Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 2f) + 0.2f * Mathf.Sin(phase * 3f);
                float hiss = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.06f;
                float v = tone * 0.35f + voice[i % voice.Length] * 0.8f + hiss;
                lp += (v - lp) * 0.35f;
                d[i] = v - lp * 0.6f;
            }
            var looped = Loop(d, fade);
            Normalize(looped, 0.35f);
            return Make("Radio", looped);
        }

        /// <summary>A failing neon tube or street lamp: mains buzz with crackle.</summary>
        public static AudioClip Buzz(float seconds = 4f)
        {
            int fade = Rate / 4;
            int n = (int)(Rate * seconds) + fade;
            var d = new float[n];
            var rng = new System.Random(77);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float b = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 120f * t)) * 0.3f + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.2f;
                float crackle = rng.NextDouble() < 0.0006 ? (float)(rng.NextDouble() * 2.0 - 1.0) * 3f : 0f;
                d[i] = b * (0.7f + 0.3f * Mathf.Sin(t * 3.1f)) + crackle;
            }
            var looped = Loop(d, fade);
            Normalize(looped, 0.25f);
            return Make("Buzz", looped);
        }

        /// <summary>The gold stamp landing: a low thump with a paper slap on top.</summary>
        public static AudioClip Stamp()
        {
            int n = (int)(Rate * 0.3f);
            var d = new float[n];
            var rng = new System.Random(11);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(130f, 52f, Mathf.Clamp01(t / 0.12f));
                phase += 2f * Mathf.PI * f / Rate;
                float thump = Mathf.Sin(phase) * Mathf.Exp(-t * 22f);
                float slap = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 140f) * 0.7f;
                d[i] = thump + slap;
            }
            Normalize(d, 0.9f);
            return Make("Stamp", d);
        }

        /// <summary>A paper slip being unfolded.</summary>
        public static AudioClip Rustle()
        {
            int n = (int)(Rate * 0.45f);
            var d = new float[n];
            var rng = new System.Random(23);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.6f;
                float hp = w - lp;
                float env = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)) *
                            (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 31f) * Mathf.Sin(t * 13f)));
                d[i] = hp * env;
            }
            Normalize(d, 0.45f);
            return Make("Rustle", d);
        }

        /// <summary>The Proxy's pager: two dry clicks.</summary>
        public static AudioClip PagerClick()
        {
            int n = (int)(Rate * 0.18f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float a = ClickAt(t, 0f) + ClickAt(t, 0.075f);
                d[i] = a;
            }
            Normalize(d, 0.5f);
            return Make("PagerClick", d);
        }

        static float ClickAt(float t, float start)
        {
            float u = t - start;
            if (u < 0f || u > 0.014f) return 0f;
            float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 2400f * u));
            return sq * Mathf.Exp(-u * 300f);
        }

        /// <summary>A cloak sleeve moving through the air.</summary>
        public static AudioClip Whoosh()
        {
            int n = (int)(Rate * 0.35f);
            var d = new float[n];
            var rng = new System.Random(5);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * Mathf.Lerp(0.05f, 0.25f, Mathf.Sin(t * Mathf.PI));
                d[i] = lp * Mathf.Sin(t * Mathf.PI);
            }
            Normalize(d, 0.4f);
            return Make("Whoosh", d);
        }
        /// <summary>A slip crumbling away: crackling paper, a soft tear in the middle.</summary>
        public static AudioClip Tear()
        {
            int n = (int)(Rate * 0.7f);
            var d = new float[n];
            var rng = new System.Random(41);
            float lp = 0f, crackle = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.45f;
                float hp = w - lp;
                if (rng.NextDouble() < 0.004) crackle = 1f;
                crackle *= 0.993f;
                float tear = Mathf.Exp(-Mathf.Pow((t - 0.45f) / 0.12f, 2f)) * 0.9f;
                float env = Mathf.Pow(1f - t, 1.5f) * 0.5f;
                d[i] = hp * (env + tear) + hp * crackle * 0.6f;
            }
            Normalize(d, 0.45f);
            return Make("Tear", d);
        }

        /// <summary>One toll of the scrapyard bell: bronze partials with a long decay.</summary>
        public static AudioClip Bell(float seconds = 4.5f)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            float[] partials = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.52f, 3.01f };
            float[] amps = { 0.6f, 1f, 0.55f, 0.35f, 0.4f, 0.22f, 0.15f };
            const float f0 = 220f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float v = 0f;
                for (int k = 0; k < partials.Length; k++)
                {
                    float decay = Mathf.Exp(-t * (0.6f + k * 0.45f));
                    v += Mathf.Sin(2f * Mathf.PI * f0 * partials[k] * t + k) * amps[k] * decay;
                }
                float strike = Mathf.Min(1f, t / 0.004f);
                d[i] = v * strike;
            }
            Normalize(d, 0.8f);
            return Make("Bell", d);
        }

        /// <summary>Coins set down on a wooden counter.</summary>
        public static AudioClip Coins()
        {
            int n = (int)(Rate * 0.4f);
            var d = new float[n];
            float[] starts = { 0f, 0.07f, 0.12f, 0.2f };
            float[] freqs = { 3150f, 3720f, 2890f, 4100f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float v = 0f;
                for (int k = 0; k < starts.Length; k++)
                {
                    float u = t - starts[k];
                    if (u < 0f) continue;
                    v += (Mathf.Sin(2f * Mathf.PI * freqs[k] * u) + 0.5f * Mathf.Sin(2f * Mathf.PI * freqs[k] * 2.76f * u)) * Mathf.Exp(-u * 38f);
                }
                d[i] = v;
            }
            Normalize(d, 0.35f);
            return Make("Coins", d);
        }

        /// <summary>A stray dog's soft huff.</summary>
        public static AudioClip Huff()
        {
            int n = (int)(Rate * 0.32f);
            var d = new float[n];
            var rng = new System.Random(17);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.12f;
                float voice = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(330f, 240f, t) * i / Rate) * 0.25f;
                d[i] = (lp * 2.5f + voice * 0.5f) * Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-t * 2f);
            }
            Normalize(d, 0.4f);
            return Make("Huff", d);
        }
        /// <summary>A heavy footfall on wet concrete.</summary>
        public static AudioClip Footstep()
        {
            int n = (int)(Rate * 0.25f);
            var d = new float[n];
            var rng = new System.Random(3);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.08f;
                float body = Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 30f);
                d[i] = lp * 3f * Mathf.Exp(-t * 18f) + body * 0.6f;
            }
            Normalize(d, 0.6f);
            return Make("Footstep", d);
        }

        /// <summary>A blow landing: muffled body thud.</summary>
        public static AudioClip Thud()
        {
            int n = (int)(Rate * 0.4f);
            var d = new float[n];
            var rng = new System.Random(29);
            float lp = 0f, phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.05f;
                phase += 2f * Mathf.PI * Mathf.Lerp(95f, 45f, Mathf.Clamp01(t / 0.2f)) / Rate;
                d[i] = (Mathf.Sin(phase) + lp * 2f) * Mathf.Exp(-t * 11f);
            }
            Normalize(d, 0.95f);
            return Make("Thud", d);
        }

        /// <summary>Ringing ears after a hit.</summary>
        public static AudioClip Ring(float seconds = 2.2f)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.05f) * Mathf.Exp(-t * 1.6f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * 3520f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 3561f * t)) * env;
            }
            Normalize(d, 0.18f);
            return Make("Ring", d);
        }

        /// <summary>One heartbeat: two low thumps (lub-dub).</summary>
        public static AudioClip Heartbeat()
        {
            int n = (int)(Rate * 0.55f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float a = t < 0.16f ? Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Sin(Mathf.PI * t / 0.16f) : 0f;
                float u = t - 0.22f;
                float b = u > 0f && u < 0.18f ? 0.75f * Mathf.Sin(2f * Mathf.PI * 46f * u) * Mathf.Sin(Mathf.PI * u / 0.18f) : 0f;
                d[i] = a + b;
            }
            Normalize(d, 0.9f);
            return Make("Heartbeat", d);
        }

        /// <summary>Low ambient drone for the key beats: detuned low sines, slowly beating. Loops.</summary>
        public static AudioClip Drone(float seconds = 8f)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / seconds);
                d[i] = (Mathf.Sin(2f * Mathf.PI * 55f * t) + 0.7f * Mathf.Sin(2f * Mathf.PI * 55.5f * t)
                        + 0.35f * Mathf.Sin(2f * Mathf.PI * 82.5f * t) + 0.15f * Mathf.Sin(2f * Mathf.PI * 110.25f * t)) * swell;
            }
            Normalize(d, 0.5f);
            return Make("Drone", d);
        }

        /// <summary>Steel drawn from a scabbard.</summary>
        public static AudioClip Draw()
        {
            int n = (int)(Rate * 0.9f);
            var d = new float[n];
            var rng = new System.Random(61);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.7f;
                float scrape = (w - lp) * Mathf.Sin(Mathf.Clamp01(t / 0.55f) * Mathf.PI) * 0.5f;
                float u = (i / (float)Rate) - 0.5f;
                float ring = u > 0f ? (Mathf.Sin(2f * Mathf.PI * 2650f * u) + 0.6f * Mathf.Sin(2f * Mathf.PI * 4120f * u)) * Mathf.Exp(-u * 7f) : 0f;
                d[i] = scrape + ring * 0.5f;
            }
            Normalize(d, 0.5f);
            return Make("Draw", d);
        }
        // Vowel formants (F1, F2) for the spoken syllables: a, e, i, o, u.
        static readonly Vector2[] Vowels = { new(800, 1200), new(450, 1900), new(320, 2300), new(520, 920), new(360, 820) };

        /// <summary>
        /// One spoken syllable: a voiced pulse at pitch hz through two vowel formants, or breath through them when
        /// whispered. Short and soft, so a run of them reads as speech without words.
        /// </summary>
        public static AudioClip Syllable(float hz, int vowel, bool whisper, int seed)
        {
            float seconds = whisper ? 0.11f : 0.09f;
            int n = (int)(Rate * seconds);
            var d = new float[n];
            var rng = new System.Random(seed);
            var f = Vowels[((vowel % Vowels.Length) + Vowels.Length) % Vowels.Length];
            float phase = 0f, glide = (float)(rng.NextDouble() * 0.16 - 0.08);
            float a1 = 0f, a2 = 0f, b1 = 0f, b2 = 0f;
            Resonator(f.x, 90f, out float ca1, out float ca2);
            Resonator(f.y, 140f, out float cb1, out float cb2);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float src;
                if (whisper) src = (float)(rng.NextDouble() * 2.0 - 1.0);
                else
                {
                    phase += hz * (1f + glide * t) / Rate;
                    phase -= Mathf.Floor(phase);
                    src = phase < 0.12f ? 1f - phase / 0.06f : -0.12f;
                    src += (float)(rng.NextDouble() * 2.0 - 1.0) * 0.04f;
                }
                float ya = src + ca1 * a1 - ca2 * a2; a2 = a1; a1 = ya;
                float yb = src + cb1 * b1 - cb2 * b2; b2 = b1; b1 = yb;
                float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((1f - t) / 0.35f);
                d[i] = (ya + yb * 0.6f) * env;
            }
            Normalize(d, whisper ? 0.22f : 0.35f);
            return Make(whisper ? "Whisper" : "Syllable", d);
        }

        static void Resonator(float hz, float bandwidth, out float c1, out float c2)
        {
            float r = Mathf.Exp(-Mathf.PI * bandwidth / Rate);
            c1 = 2f * r * Mathf.Cos(2f * Mathf.PI * hz / Rate);
            c2 = r * r;
        }
    }
}
