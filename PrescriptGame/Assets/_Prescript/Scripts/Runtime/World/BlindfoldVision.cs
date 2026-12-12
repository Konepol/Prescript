using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Prescript
{
    /// <summary>
    /// The world seen through gauze: a URP Volume (vignette, low saturation, short-range blur, grain)
    /// plus a low-pass filter on everything the player hears. Strength 0 = blindfold off (ending A).
    /// </summary>
    public class BlindfoldVision : MonoBehaviour
    {
        [SerializeField] Volume volume;
        [SerializeField] AudioLowPassFilter lowPass;
        [Range(0f, 1f)] public float strength = 1f;
        public float clearCutoff = 22000f;
        public float blindCutoff = 2400f;

        Coroutine fade;

        void Update()
        {
            if (volume) volume.weight = strength;
            if (lowPass) lowPass.cutoffFrequency = Mathf.Lerp(clearCutoff, blindCutoff, strength);
        }

        public void FadeTo(float target, float seconds)
        {
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(FadeRoutine(target, seconds));
        }

        IEnumerator FadeRoutine(float target, float seconds)
        {
            float start = strength;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                strength = Mathf.Lerp(start, target, k * k * (3f - 2f * k));
                yield return null;
            }
            strength = target;
            fade = null;
        }
    }
}
