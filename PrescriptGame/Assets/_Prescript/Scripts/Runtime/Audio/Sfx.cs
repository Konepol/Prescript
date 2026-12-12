using UnityEngine;

namespace Prescript
{
    /// <summary>One-shot 2D sounds through a source on the listener, so the blindfold low-pass applies.</summary>
    public static class Sfx
    {
        static AudioSource source;
        static AudioClip stamp, rustle, pager, whoosh;

        // Unity-null checks: scene reloads may unload runtime clips and destroy the source.
        public static AudioClip Stamp => stamp ? stamp : (stamp = ProceduralSfx.Stamp());
        public static AudioClip Rustle => rustle ? rustle : (rustle = ProceduralSfx.Rustle());
        public static AudioClip Pager => pager ? pager : (pager = ProceduralSfx.PagerClick());
        public static AudioClip Whoosh => whoosh ? whoosh : (whoosh = ProceduralSfx.Whoosh());

        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (!clip) return;
            if (!source)
            {
                var listener = Object.FindAnyObjectByType<AudioListener>();
                if (!listener) return;
                source = listener.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }
            source.PlayOneShot(clip, volume);
        }
    }
}
