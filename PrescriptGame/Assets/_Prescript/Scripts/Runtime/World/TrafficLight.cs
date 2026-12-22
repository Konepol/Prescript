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
        public float lampIntensity = 9f;
        [Tooltip("How much an unlit lens still shows its colour, so all three read as lamps.")]
        public float darkLens = 0.08f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        float greenUntil;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            // Unity strips the emission keyword from materials whose emission is black, so turn it back on here.
            foreach (var r in new[] { redLamp, amberLamp, greenLamp })
                if (r) r.material.EnableKeyword("_EMISSION");
        }

        /// <summary>"The broken traffic light flickers green once."</summary>
        public void FlickerGreen() => StartCoroutine(TurnGreen());

        // A flicker, then it holds green for the rest of the night: the street may go on.
        System.Collections.IEnumerator TurnGreen()
        {
            greenUntil = Time.time + 0.25f;
            yield return new WaitForSeconds(0.45f);
            greenUntil = float.MaxValue;
        }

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
            block ??= new MaterialPropertyBlock();     // lost when scripts reload in Play mode
            r.GetPropertyBlock(block);
            block.SetColor(EmissionId, Palette.HDR(c, on ? lampIntensity : darkLens));
            r.SetPropertyBlock(block);
        }
    }
}
