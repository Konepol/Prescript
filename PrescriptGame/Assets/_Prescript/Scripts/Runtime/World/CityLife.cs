using System.Collections.Generic;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Small changes that keep the city breathing: neon signs that stutter, a few street lamps that buzz and drop
    /// out, flats whose lights come on and go off, and the odd window glow that changes colour like a television.
    /// Works through the shared glow copies (<see cref="Glow"/>): signs and televisions in a few groups that each
    /// flicker on their own, a flat by moving its window to the lights-off copy, a faulty lamp through its own bulb copy.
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

        const int Groups = 4;
        const int LightsOff = 1, NeonVariant = 10, TvVariant = 20, BulbVariant = 100;
        const float OffGlow = 0.12f, NeonDark = 0.08f;

        struct Group
        {
            public Material copy;
            public float next, phase;
        }

        struct Flat
        {
            public Renderer r;
            public int index;
            public float next;
            public bool on;
        }

        readonly List<Group> neonGroups = new(), tvGroups = new();
        readonly Dictionary<Material, int> groupOf = new();
        readonly List<Flat> flats = new();
        float[] lampBase;
        float[] lampNext;
        Material[] bulbs;
        TimeOfDay tod;

        void Start()
        {
            tod = FindAnyObjectByType<TimeOfDay>();
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = Glow.SourceOf(mats[i]);
                    if (!m) continue;
                    int g = Random.Range(0, Groups);
                    if (System.Array.IndexOf(neon, m) >= 0)
                        Join(neonGroups, Glow.Use(r, i, Glow.Kind.Window, NeonVariant + g), Time.time + Random.Range(2f, 12f), -10f);
                    else if (m == windowTeal)
                        Join(tvGroups, Glow.Use(r, i, Glow.Kind.Window, TvVariant + g), 0f, g * 13.7f);
                    else if (m == windowWarm)
                    {
                        Glow.Use(r, i, Glow.Kind.Window);
                        flats.Add(new Flat { r = r, index = i, on = true, next = Time.time + Random.Range(10f, 60f) });
                    }
                }
            }
            lampBase = new float[faultyLamps.Length];
            lampNext = new float[faultyLamps.Length];
            bulbs = new Material[faultyLamps.Length];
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
                {
                    var m = Glow.SourceOf(mats[k]);
                    if (m && m.name.StartsWith("M_Sodium")) bulbs[i] = Glow.Use(r, k, Glow.Kind.Bulb, BulbVariant + i);
                }
            }
        }

        void Join(List<Group> groups, Material copy, float next, float phase)
        {
            if (!copy || groupOf.ContainsKey(copy)) return;
            groupOf[copy] = groups.Count;
            groups.Add(new Group { copy = copy, next = next, phase = phase });
        }

        void Update()
        {
            float now = Time.time;
            // Neon: steady, then a stutter of a few quick drop-outs.
            for (int i = 0; i < neonGroups.Count; i++)
            {
                var g = neonGroups[i];
                if (now > g.next)
                {
                    g.next = now + Random.Range(4f, 16f);
                    g.phase = now; // the stutter starts
                    neonGroups[i] = g;
                }
                bool dark = now - g.phase < 0.9f && Mathf.PerlinNoise(now * 22f, i) < 0.45f;
                Glow.SetFactor(g.copy, dark ? NeonDark : 1f);
            }
            // Flats: someone gets home, someone goes to bed.
            for (int i = 0; i < flats.Count; i++)
            {
                var f = flats[i];
                if (now < f.next) continue;
                f.on = !f.on;
                f.next = now + (f.on ? Random.Range(40f, 120f) : Random.Range(15f, 50f));
                var copy = Glow.Use(f.r, f.index, Glow.Kind.Window, f.on ? 0 : LightsOff);
                if (!f.on) Glow.SetFactor(copy, OffGlow);
                flats[i] = f;
            }
            // Televisions: the glow shifts with the picture.
            for (int i = 0; i < tvGroups.Count; i++)
                Glow.SetFactor(tvGroups[i].copy, 0.55f + 0.45f * Mathf.PerlinNoise(now * 1.7f, tvGroups[i].phase));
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
                Glow.SetFactor(bulbs[i], f);
            }
        }
    }
}
