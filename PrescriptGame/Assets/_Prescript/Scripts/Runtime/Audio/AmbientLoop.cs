using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A small sound that belongs to one spot in the street (people talking, a radio in a window, a buzzing
    /// sign), looping quietly in 3D so it rises as the player walks past.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmbientLoop : MonoBehaviour
    {
        public enum Kind { Murmur, Radio, Buzz }

        public Kind kind;
        [Range(0f, 1f)] public float volume = 0.5f;

        static AudioClip murmur, radio, buzz;

        void Start()
        {
            var src = GetComponent<AudioSource>();
            src.clip = kind switch
            {
                Kind.Murmur => murmur ? murmur : (murmur = ProceduralSfx.Murmur()),
                Kind.Radio => radio ? radio : (radio = ProceduralSfx.Radio()),
                _ => buzz ? buzz : (buzz = ProceduralSfx.Buzz()),
            };
            src.loop = true;
            src.volume = volume;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 1.5f;
            src.maxDistance = kind == Kind.Buzz ? 9f : 14f;
            src.time = Random.value * src.clip.length * 0.9f;
            src.Play();
        }
    }
}
