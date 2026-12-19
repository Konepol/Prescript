using System;
using UnityEngine;

namespace Prescript
{
    public enum DayPhase { Afternoon, GoldenHour, Dusk, Night }

    /// <summary>
    /// The light carries the clock: afternoon sun (intro to P2), golden hour (P3), dusk with a heavy sky (P4),
    /// then night (P5 on). Each phase eases in over <see cref="transitionSeconds"/>: sun angle and color,
    /// ambient, fog color and base density, sky, and the street lamps and windows coming on.
    /// The Weather adds rain fog on top of <see cref="FogDensity"/>.
    /// </summary>
    public class TimeOfDay : MonoBehaviour
    {
        [Serializable]
        public struct Preset
        {
            public DayPhase phase;
            public Color sunColor;
            public float sunIntensity;
            public Vector2 sunAngles; // pitch, yaw
            public Color ambientSky, ambientEquator, ambientGround;
            public Color fogColor;
            public float fogDensity;
            public Color sky;
            [Range(0f, 1f)] public float lamps;
            [Range(0f, 1f)] public float windows;
        }

        [SerializeField] Light sun;
        [SerializeField] Camera cam;
        public Preset[] presets = Array.Empty<Preset>();
        public Light[] lamps = Array.Empty<Light>();
        public Renderer[] lampGlows = Array.Empty<Renderer>();
        public Renderer[] windowGlows = Array.Empty<Renderer>();
        [Tooltip("For each lamp glow, the material slot that glows (a Maya model carries its glass beside its paint); -1 for the whole renderer.")]
        public int[] lampGlowSlots = Array.Empty<int>();
        [Tooltip("For each window glow, the material slot that glows; -1 for the whole renderer.")]
        public int[] windowGlowSlots = Array.Empty<int>();
        public float transitionSeconds = 8f;

        public DayPhase Phase { get; private set; }
        /// <summary>How far the street lamps are on now, 0 by day to 1 at night.</summary>
        public float LampLevel { get; private set; }
        /// <summary>How brightly lit windows and signs glow now.</summary>
        public float WindowLevel { get; private set; } = 1f;

        /// <summary>A lamp's full night-time intensity, as the hub was built with it.</summary>
        public float BaseIntensity(Light l)
        {
            int i = Array.IndexOf(lamps, l);
            return i >= 0 && lampBase != null ? lampBase[i] : l.intensity;
        }
        public float FogDensity { get; private set; } = 0.012f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        float[] lampBase;
        Color[] lampGlowBase, windowGlowBase;
        Preset current, from;
        float blend = 1f;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            lampBase = new float[lamps.Length];
            for (int i = 0; i < lamps.Length; i++) lampBase[i] = lamps[i] ? lamps[i].intensity : 0f;
            lampGlowBase = BaseEmission(lampGlows, lampGlowSlots);
            windowGlowBase = BaseEmission(windowGlows, windowGlowSlots);
            if (Application.isPlaying)
            {
                UseShared(lampGlows, lampGlowSlots, Glow.Kind.Bulb);
                UseShared(windowGlows, windowGlowSlots, Glow.Kind.Window);
            }
            current = from = Find(DayPhase.Afternoon);
            Apply(current);
        }

        /// <summary>In Play mode the glow goes through shared material copies, so these renderers keep batching.</summary>
        static void UseShared(Renderer[] rs, int[] slots, Glow.Kind kind)
        {
            for (int i = 0; i < rs.Length; i++)
            {
                if (!rs[i]) continue;
                int s = Slot(slots, i);
                // An editor still may have left a block here; it would keep the renderer off the batcher.
                if (s < 0) rs[i].SetPropertyBlock(null); else rs[i].SetPropertyBlock(null, s);
                Glow.Use(rs[i], Mathf.Max(0, s), kind);
            }
        }

        static int Slot(int[] slots, int i) => slots != null && i < slots.Length ? slots[i] : -1;

        static Color[] BaseEmission(Renderer[] rs, int[] slots)
        {
            var c = new Color[rs.Length];
            for (int i = 0; i < rs.Length; i++)
            {
                int s = Slot(slots, i);
                var m = !rs[i] ? null : s < 0 ? rs[i].sharedMaterial : rs[i].sharedMaterials[s];
                c[i] = m && m.HasProperty(EmissionId) ? m.GetColor(EmissionId) : Color.black;
            }
            return c;
        }

        Preset Find(DayPhase p)
        {
            foreach (var pr in presets) if (pr.phase == p) return pr;
            return presets.Length > 0 ? presets[0] : default;
        }

        /// <summary>Ease into a phase. Time only moves forward within a run.</summary>
        public void GoTo(DayPhase p, bool instant = false)
        {
            if (p < Phase && !instant) return;
            if (p == Phase && blend >= 1f && !instant) return;
            from = Blend(from, current, Mathf.SmoothStep(0f, 1f, blend));
            current = Find(p);
            Phase = p;
            blend = instant ? 1f : 0f;
            if (instant) from = current;
        }

        /// <summary>Show a phase at once, also outside Play mode (editor stills).</summary>
        public void Preview(DayPhase p)
        {
            if (block == null) Awake();
            current = from = Find(p);
            Phase = p;
            blend = 1f;
            Apply(current);
        }

        void Update()
        {
            if (blend >= 1f) return;
            blend = Mathf.MoveTowards(blend, 1f, Time.deltaTime / Mathf.Max(0.01f, transitionSeconds));
            Apply(Blend(from, current, Mathf.SmoothStep(0f, 1f, blend)));
        }

        static Preset Blend(Preset a, Preset b, float t) => new Preset
        {
            phase = b.phase,
            sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
            sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
            sunAngles = new Vector2(Mathf.LerpAngle(a.sunAngles.x, b.sunAngles.x, t), Mathf.LerpAngle(a.sunAngles.y, b.sunAngles.y, t)),
            ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t),
            ambientEquator = Color.Lerp(a.ambientEquator, b.ambientEquator, t),
            ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t),
            fogColor = Color.Lerp(a.fogColor, b.fogColor, t),
            fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
            sky = Color.Lerp(a.sky, b.sky, t),
            lamps = Mathf.Lerp(a.lamps, b.lamps, t),
            windows = Mathf.Lerp(a.windows, b.windows, t),
        };

        void Apply(Preset p)
        {
            if (sun)
            {
                sun.color = p.sunColor;
                sun.intensity = p.sunIntensity;
                sun.transform.rotation = Quaternion.Euler(p.sunAngles.x, p.sunAngles.y, 0f);
            }
            RenderSettings.ambientSkyColor = p.ambientSky;
            RenderSettings.ambientEquatorColor = p.ambientEquator;
            RenderSettings.ambientGroundColor = p.ambientGround;
            RenderSettings.fogColor = p.fogColor;
            FogDensity = p.fogDensity;
            if (cam) cam.backgroundColor = p.sky;

            for (int i = 0; i < lamps.Length; i++)
            {
                if (!lamps[i]) continue;
                lamps[i].intensity = lampBase[i] * p.lamps;
                lamps[i].enabled = p.lamps > 0.01f;
            }
            LampLevel = p.lamps;
            WindowLevel = p.windows;
            float bulbs = Mathf.Lerp(0.04f, 1f, p.lamps);
            if (Application.isPlaying) Glow.SetLevels(p.windows, bulbs);
            else
            {
                SetEmission(lampGlows, lampGlowSlots, lampGlowBase, bulbs);
                SetEmission(windowGlows, windowGlowSlots, windowGlowBase, p.windows);
            }
        }

        void SetEmission(Renderer[] rs, int[] slots, Color[] baseColors, float k)
        {
            for (int i = 0; i < rs.Length; i++)
            {
                if (!rs[i]) continue;
                int s = Slot(slots, i);
                if (s < 0) rs[i].GetPropertyBlock(block); else rs[i].GetPropertyBlock(block, s);
                block.SetColor(EmissionId, baseColors[i] * k);
                if (s < 0) rs[i].SetPropertyBlock(block); else rs[i].SetPropertyBlock(block, s);
            }
        }
    }
}
