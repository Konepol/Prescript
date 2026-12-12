using UnityEngine;

namespace Prescript
{
    /// <summary>The broken traffic light at the three-way intersection: amber stutters, green flickers once on P1.</summary>
    public class TrafficLight : MonoBehaviour
    {
        [SerializeField] Renderer redLamp;
        [SerializeField] Renderer amberLamp;
        [SerializeField] Renderer greenLamp;
        [SerializeField] Light glow;
        public float lampIntensity = 4f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        float nextFlick, greenUntil;
        bool amberOn;

        void Awake() => block = new MaterialPropertyBlock();

        /// <summary>"The broken traffic light flickers green once."</summary>
        public void FlickerGreen() => greenUntil = Time.time + 0.9f;

        void Update()
        {
            bool green = Time.time < greenUntil;
            if (!green && Time.time >= nextFlick)
            {
                amberOn = !amberOn;
                nextFlick = Time.time + Random.Range(0.04f, amberOn ? 0.5f : 1.6f);
            }
            Set(redLamp, Palette.SignalRed, false);
            Set(amberLamp, Palette.SignalAmber, !green && amberOn);
            Set(greenLamp, Palette.SignalGreen, green);
            if (glow)
            {
                glow.enabled = green || amberOn;
                glow.color = green ? Palette.SignalGreen : Palette.SignalAmber;
            }
        }

        void Set(Renderer r, Color c, bool on)
        {
            if (!r) return;
            r.GetPropertyBlock(block);
            block.SetColor(EmissionId, on ? Palette.HDR(c, lampIntensity) : Palette.Unlit);
            r.SetPropertyBlock(block);
        }
    }
}
