using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The broken traffic light at the three-way intersection: stuck on red, the light that cannot change.
    /// On P1 it flickers green once.
    /// </summary>
    public class TrafficLight : MonoBehaviour
    {
        [SerializeField] Renderer redLamp;
        [SerializeField] Renderer amberLamp;
        [SerializeField] Renderer greenLamp;
        [SerializeField] Light glow;
        public float lampIntensity = 4f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        float greenUntil;

        void Awake() => block = new MaterialPropertyBlock();

        /// <summary>"The broken traffic light flickers green once."</summary>
        public void FlickerGreen() => greenUntil = Time.time + 0.9f;

        void Update()
        {
            bool green = Time.time < greenUntil;
            Set(redLamp, Palette.SignalRed, !green);
            Set(amberLamp, Palette.SignalAmber, false);
            Set(greenLamp, Palette.SignalGreen, green);
            if (glow)
            {
                glow.enabled = true;
                glow.color = green ? Palette.SignalGreen : Palette.SignalRed;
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
