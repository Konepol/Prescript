using System.Collections.Generic;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Small changes that keep the city breathing: neon signs that stutter, a few street lamps that buzz and drop
    /// out, flats whose lights come on and go off, and the odd window glow that changes colour like a television.
    /// Works on the merged facades through material property blocks, one sub-mesh at a time.
    /// </summary>
    public class CityLife : MonoBehaviour
    {
        [Tooltip("Sign materials that flicker.")]
        public Material[] neon;
        [Tooltip("Warm window material: whole flats switch on and off.")]
        public Material windowWarm;
        [Tooltip("Teal window material: the television glow that shifts.")]
        public Material windowTeal;
        [Tooltip("Street lamps that buzz and drop out now and then. Their bulb dims with them.")]
        public Light[] faultyLamps;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        struct Slot
        {
            public Renderer r;
            public int index;
            public Material m;
            public float next, phase;
            public bool on;
        }

        readonly List<Slot> neonSlots = new(), windowSlots = new(), tvSlots = new();
        float[] lampBase;
        float[] lampNext;
        Slot[] bulbs;
        MaterialPropertyBlock block;
        TimeOfDay tod;

        void Start()
        {
            block = new MaterialPropertyBlock();
            tod = FindAnyObjectByType<TimeOfDay>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || !m.HasProperty(Emission)) continue;
                    var slot = new Slot { r = r, index = i, m = m, on = true, phase = Random.value * 50f };
                    if (System.Array.IndexOf(neon, m) >= 0) { slot.next = Time.time + Random.Range(2f, 12f); slot.phase = -10f; neonSlots.Add(slot); }
                    else if (m == windowWarm) { slot.next = Time.time + Random.Range(10f, 60f); windowSlots.Add(slot); }
                    else if (m == windowTeal) tvSlots.Add(slot);
                }
            }
            lampBase = new float[faultyLamps.Length];
            lampNext = new float[faultyLamps.Length];
            bulbs = new Slot[faultyLamps.Length];
            for (int i = 0; i < faultyLamps.Length; i++)
            {
                if (!faultyLamps[i]) continue;
                lampBase[i] = faultyLamps[i].intensity;
                lampNext[i] = Time.time + Random.Range(3f, 10f);
                // The bulb is the lamp's glowing sub-mesh.
                var r = faultyLamps[i].GetComponentInParent<MeshRenderer>();
                if (!r) continue;
                var mats = r.sharedMaterials;
                for (int k = 0; k < mats.Length; k++)
                    if (mats[k] && mats[k].name.StartsWith("M_Sodium") && mats[k].HasProperty(Emission))
                        bulbs[i] = new Slot { r = r, index = k, m = mats[k] };
            }
        }

        float WindowLevel => tod ? tod.WindowLevel : 1f;
        float BulbLevel => tod ? Mathf.Lerp(0.04f, 1f, tod.LampLevel) : 1f;

        /// <summary>Scale a sub-mesh's glow against its material's, times how far the time of day has it on.</summary>
        void Set(Slot s, float k, float level)
        {
            block.Clear();
            block.SetColor(Emission, s.m.GetColor(Emission) * (k * level));
            s.r.SetPropertyBlock(block, s.index);
        }

        void Update()
        {
            float now = Time.time;
            // Neon: steady, then a stutter of a few quick drop-outs.
            for (int i = 0; i < neonSlots.Count; i++)
            {
                var s = neonSlots[i];
                if (now > s.next)
                {
                    s.next = now + Random.Range(4f, 16f);
                    s.phase = now; // the stutter starts
                }
                float k = now - s.phase;
                bool dark = k < 0.9f && Mathf.PerlinNoise(now * 22f, i) < 0.45f;
                if (dark != !s.on) s.on = !dark;
                if (!s.on || dark) Set(s, 0.08f, WindowLevel); else if (k < 1.2f) Set(s, 1f, WindowLevel);
                neonSlots[i] = s;
            }
            // Flats: someone gets home, someone goes to bed.
            for (int i = 0; i < windowSlots.Count; i++)
            {
                var s = windowSlots[i];
                if (now >= s.next)
                {
                    s.on = !s.on;
                    s.next = now + (s.on ? Random.Range(40f, 120f) : Random.Range(15f, 50f));
                    if (s.on) Set(s, 1f, WindowLevel);
                    windowSlots[i] = s;
                }
                if (!s.on) Set(s, 0.12f, WindowLevel);
            }
            // Televisions: the glow shifts with the picture.
            for (int i = 0; i < tvSlots.Count; i++)
            {
                var s = tvSlots[i];
                float f = 0.55f + 0.45f * Mathf.PerlinNoise(now * 1.7f, s.phase);
                Set(s, f, WindowLevel);
            }
            // Faulty lamps: a buzz of flicker, sometimes dark for a second.
            for (int i = 0; i < faultyLamps.Length; i++)
            {
                var l = faultyLamps[i];
                if (!l) continue;
                float f = 1f;
                if (now > lampNext[i])
                {
                    float k = now - lampNext[i];
                    f = Mathf.PerlinNoise(now * 30f, i * 3.1f) > 0.5f ? 1f : 0.05f;
                    if (k > 1.6f) lampNext[i] = now + Random.Range(5f, 14f);
                }
                // Against the time of day's level, not the intensity at Start: by day that is nought.
                l.intensity = (tod ? tod.BaseIntensity(l) * tod.LampLevel : lampBase[i]) * f;
                if (bulbs[i].r) Set(bulbs[i], f, BulbLevel);
            }
        }
    }
}
