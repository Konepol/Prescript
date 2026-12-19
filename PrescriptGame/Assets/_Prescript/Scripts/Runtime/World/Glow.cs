using System.Collections.Generic;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Play-mode copies of the glowing materials (windows, signs, lamp bulbs), each shared by every renderer that uses it.
    /// Changing a copy's glow keeps those renderers on the SRP Batcher, where a property block per renderer would not.
    /// A variant is a separate copy of the same material, for things that glow differently: a flat with its lights off,
    /// one group of signs stuttering, one faulty lamp's bulb.
    /// </summary>
    public static class Glow
    {
        public enum Kind { Window, Bulb }

        class Entry
        {
            public Material source, copy;
            public Color baseColor;
            public float factor = 1f;
            public Kind kind;
        }

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly Dictionary<(Material, int), Entry> entries = new();
        static readonly Dictionary<Material, Entry> byCopy = new();
        static float windowLevel = 1f, bulbLevel = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            entries.Clear();
            byCopy.Clear();
            windowLevel = bulbLevel = 1f;
        }

        /// <summary>The material asset a copy was made from, or the material itself.</summary>
        public static Material SourceOf(Material m) => m && byCopy.TryGetValue(m, out var e) ? e.source : m;

        /// <summary>Put a variant's shared copy into one material slot of a renderer and return the copy.</summary>
        public static Material Use(Renderer r, int slot, Kind kind, int variant = 0)
        {
            if (!r) return null;
            var mats = r.sharedMaterials;
            if (slot < 0 || slot >= mats.Length || !mats[slot]) return null;
            var src = SourceOf(mats[slot]);
            if (!entries.TryGetValue((src, variant), out var e))
            {
                e = new Entry
                {
                    source = src,
                    copy = new Material(src) { name = src.name + " (glow)" },
                    kind = kind,
                    baseColor = src.HasProperty(EmissionId) ? src.GetColor(EmissionId) : Color.black,
                };
                entries[(src, variant)] = e;
                byCopy[e.copy] = e;
                Write(e);
            }
            if (mats[slot] != e.copy)
            {
                mats[slot] = e.copy;
                r.sharedMaterials = mats;
            }
            return e.copy;
        }

        /// <summary>Scale one copy's glow against its material's (a flicker, a light switched off).</summary>
        public static void SetFactor(Material copy, float factor)
        {
            if (!copy || !byCopy.TryGetValue(copy, out var e) || e.factor == factor) return;
            e.factor = factor;
            Write(e);
        }

        /// <summary>How far the time of day has the windows and signs, and the lamp bulbs, lit.</summary>
        public static void SetLevels(float window, float bulb)
        {
            if (window == windowLevel && bulb == bulbLevel) return;
            windowLevel = window;
            bulbLevel = bulb;
            foreach (var e in byCopy.Values) Write(e);
        }

        static void Write(Entry e)
        {
            if (e.copy) e.copy.SetColor(EmissionId, e.baseColor * (e.factor * (e.kind == Kind.Bulb ? bulbLevel : windowLevel)));
        }
    }
}
