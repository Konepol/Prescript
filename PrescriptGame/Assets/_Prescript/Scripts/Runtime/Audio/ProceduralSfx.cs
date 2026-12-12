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
    }
}
