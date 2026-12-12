using UnityEngine;

namespace Prescript
{
    /// <summary>Constant rain bed. Music comes only at key beats, so this is the night's floor.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class RainAmbience : MonoBehaviour
    {
        [Range(0f, 1f)] public float volume = 0.55f;

        void Start()
        {
            var src = GetComponent<AudioSource>();
            src.clip = ProceduralSfx.Rain();
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = volume;
            src.Play();
        }
    }
}
