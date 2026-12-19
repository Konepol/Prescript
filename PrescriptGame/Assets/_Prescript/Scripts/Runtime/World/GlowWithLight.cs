using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A building whose windows and bulbs are lit by one light (Hwan's bakery): the glow follows that light, so when
    /// it flickers out the panes go dark with it. Dimmer by day, through the time of day's window level.
    /// Works on a play-mode copy of the glow material shared by the given renderers, so they keep batching.
    /// </summary>
    public class GlowWithLight : MonoBehaviour
    {
        public Light source;
        [Tooltip("The glow material on the renderers below; their slots with it move to the copy.")]
        public Material glow;
        public Renderer[] renderers = new Renderer[0];
        [Tooltip("How much of the glow shows by day, against full at night.")]
        [Range(0f, 1f)] public float dayGlow = 0.35f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        Material copy;
        Color baseColor;
        float baseIntensity, last = -1f;
        TimeOfDay tod;

        void Start()
        {
            if (!glow || !source) { enabled = false; return; }
            tod = FindAnyObjectByType<TimeOfDay>();
            baseIntensity = Mathf.Max(0.001f, source.intensity);
            baseColor = glow.GetColor(EmissionId);
            copy = new Material(glow) { name = glow.name + " (lit)" };
            foreach (var r in renderers)
            {
                if (!r) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] == glow) mats[i] = copy;
                r.sharedMaterials = mats;
            }
        }

        void Update()
        {
            float lit = source.enabled ? source.intensity / baseIntensity : 0f;
            float k = lit * Mathf.Lerp(dayGlow, 1f, tod ? tod.WindowLevel : 1f);
            if (Mathf.Abs(k - last) < 0.002f) return;
            last = k;
            copy.SetColor(EmissionId, baseColor * k);
        }
    }
}
