using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The weather follows the Prescripts. It starts dry with only the city's hum; on a clean run the rain comes at P5.
    /// Level 1 = rain, level 2 = heavy rain and thicker fog. It only ever gets worse within a night.
    /// Wet streets, puddles, rain sound and fog all ease toward the current level.
    /// </summary>
    public class Weather : MonoBehaviour
    {
        [SerializeField] ParticleSystem rain;
        [SerializeField] AudioSource rainAudio;
        [SerializeField] AudioSource humAudio;
        [Tooltip("Base fog comes from the time of day; rain adds to it.")]
        [SerializeField] TimeOfDay timeOfDay;
        public Renderer[] wetSurfaces = new Renderer[0];
        [Tooltip("Off: the streets keep their dry finish in the rain (the wet shine broke up into blotches under the lamps).")]
        public bool shine = false;
        public Transform[] puddles = new Transform[0];

        [Header("Per level: dry, rain, heavy rain")]
        public float[] rainRate = { 0f, 2200f, 3800f };
        public float[] rainVolume = { 0f, 0.55f, 0.8f };
        [Tooltip("Fog the rain adds on top of the time of day's own.")]
        public float[] rainFog = { 0f, 0.012f, 0.025f };
        public float[] wetness = { 0f, 1f, 1f };

        [Tooltip("Seconds for the weather to roll in to a new level.")]
        public float transitionSeconds = 9f;
        [Range(0f, 1f)] public float dryGloss = 0.4f;
        public float humVolume = 0.22f;
        [Tooltip("Puddle size on dry streets: old puddles shrink but never quite go.")]
        [Range(0f, 1f)] public float dryPuddle = 0.45f;

        public int Level { get; private set; }

        static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        // One copy per street material, shared by every surface that uses it, so the streets stay batched.
        readonly System.Collections.Generic.Dictionary<Material, Material> wetCopies = new();
        Material[] wetMats;
        float[] baseGloss;
        Vector3[] puddleScale;
        float rate, volume, fog, wet;

        void Awake()
        {
            foreach (var r in wetSurfaces)
            {
                if (!r) continue;
                var mats = r.sharedMaterials;
                for (int k = 0; k < mats.Length; k++)
                {
                    var m = mats[k];
                    if (!m || !m.HasProperty(SmoothnessId)) continue;
                    if (!wetCopies.TryGetValue(m, out var copy))
                        wetCopies[m] = copy = new Material(m) { name = m.name + " (wet)" };
                    mats[k] = copy;
                }
                r.sharedMaterials = mats;
            }
            wetMats = new Material[wetCopies.Count];
            baseGloss = new float[wetCopies.Count];
            int n = 0;
            foreach (var kv in wetCopies)
            {
                wetMats[n] = kv.Value;
                baseGloss[n++] = kv.Key.GetFloat(SmoothnessId);
            }
            puddleScale = new Vector3[puddles.Length];
            for (int i = 0; i < puddles.Length; i++) if (puddles[i]) puddleScale[i] = puddles[i].localScale;

            rate = rainRate[0];
            volume = rainVolume[0];
            fog = rainFog[0];
            wet = wetness[0];
            Apply();
        }

        void Start()
        {
            rainAudio.clip = ProceduralSfx.Rain();
            rainAudio.loop = true;
            rainAudio.spatialBlend = 0f;
            rainAudio.Play();
            humAudio.clip = ProceduralSfx.CityHum();
            humAudio.loop = true;
            humAudio.spatialBlend = 0f;
            humAudio.volume = humVolume;
            humAudio.Play();
            if (!rain.isPlaying) rain.Play();
        }

        /// <summary>Raise the weather to at least this level. It never clears within a night.</summary>
        public void AtLeast(int level) => Level = Mathf.Clamp(Mathf.Max(Level, level), 0, rainRate.Length - 1);

        /// <summary>One step worse.</summary>
        public void Worsen() => AtLeast(Level + 1);

        void Update()
        {
            float k = Time.deltaTime / Mathf.Max(0.01f, transitionSeconds);
            rate = Mathf.MoveTowards(rate, rainRate[Level], k * rainRate[rainRate.Length - 1]);
            volume = Mathf.MoveTowards(volume, rainVolume[Level], k);
            fog = Mathf.MoveTowards(fog, rainFog[Level], k * rainFog[rainFog.Length - 1]);
            // Streets lag the rain a little: they darken and shine as it keeps coming down.
            wet = Mathf.MoveTowards(wet, wetness[Level], k * 0.7f);
            Apply();
        }

        /// <summary>Multiplies the city's hum and the rain (Thumb street drains the sound away).</summary>
        public float HumDuck { get; set; } = 1f;

        void Apply()
        {
            var em = rain.emission;
            em.rateOverTime = rate;
            rainAudio.volume = volume * Mathf.Lerp(0.45f, 1f, HumDuck);
            if (humAudio) humAudio.volume = humVolume * HumDuck;
            RenderSettings.fogDensity = (timeOfDay ? timeOfDay.FogDensity : 0.02f) + fog;

            for (int i = 0; i < wetMats.Length; i++)
                wetMats[i].SetFloat(SmoothnessId, Mathf.Lerp(baseGloss[i] * dryGloss, baseGloss[i], shine ? wet : 0f));
            for (int i = 0; i < puddles.Length; i++)
            {
                if (!puddles[i]) continue;
                puddles[i].localScale = Vector3.Scale(puddleScale[i], new Vector3(Mathf.Lerp(dryPuddle, 1f, wet), 1f, Mathf.Lerp(dryPuddle, 1f, wet)));
            }
        }
    }
}
