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
        public float transitionSeconds = 8f;

        public DayPhase Phase { get; private set; }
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
            lampGlowBase = BaseEmission(lampGlows);
            windowGlowBase = BaseEmission(windowGlows);
            current = from = Find(DayPhase.Afternoon);
            Apply(current);
        }

        static Color[] BaseEmission(Renderer[] rs)
        {
            var c = new Color[rs.Length];
            for (int i = 0; i < rs.Length; i++)
            {
                var m = rs[i] ? rs[i].sharedMaterial : null;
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
            SetEmission(lampGlows, lampGlowBase, Mathf.Lerp(0.04f, 1f, p.lamps));
            SetEmission(windowGlows, windowGlowBase, p.windows);
        }

        void SetEmission(Renderer[] rs, Color[] baseColors, float k)
        {
            for (int i = 0; i < rs.Length; i++)
            {
                if (!rs[i]) continue;
                rs[i].GetPropertyBlock(block);
                block.SetColor(EmissionId, baseColors[i] * k);
                rs[i].SetPropertyBlock(block);
            }
        }
    }
}
