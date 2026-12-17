using UnityEngine;

namespace Prescript
{
    /// <summary>One-shot 2D sounds through a source on the listener, so the blindfold low-pass applies.</summary>
    public static class Sfx
    {
        static AudioSource source;
        static AudioClip stamp, rustle, pager, whoosh, tear, bell, coins, huff, footstep, thud, ring, draw, heartbeat, drone;

        // Unity-null checks: scene reloads may unload runtime clips and destroy the source.
        public static AudioClip Stamp => stamp ? stamp : (stamp = ProceduralSfx.Stamp());
        public static AudioClip Rustle => rustle ? rustle : (rustle = ProceduralSfx.Rustle());
        public static AudioClip Pager => pager ? pager : (pager = ProceduralSfx.PagerClick());
        public static AudioClip Whoosh => whoosh ? whoosh : (whoosh = ProceduralSfx.Whoosh());
        public static AudioClip Tear => tear ? tear : (tear = ProceduralSfx.Tear());
        public static AudioClip Bell => bell ? bell : (bell = ProceduralSfx.Bell());
        public static AudioClip Coins => coins ? coins : (coins = ProceduralSfx.Coins());
        public static AudioClip Huff => huff ? huff : (huff = ProceduralSfx.Huff());
        public static AudioClip Footstep => footstep ? footstep : (footstep = ProceduralSfx.Footstep());
        public static AudioClip Thud => thud ? thud : (thud = ProceduralSfx.Thud());
        public static AudioClip Ring => ring ? ring : (ring = ProceduralSfx.Ring());
        public static AudioClip Draw => draw ? draw : (draw = ProceduralSfx.Draw());
        public static AudioClip Heartbeat => heartbeat ? heartbeat : (heartbeat = ProceduralSfx.Heartbeat());
        public static AudioClip Drone => drone ? drone : (drone = ProceduralSfx.Drone());

        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (!clip) return;
            if (!source)
            {
                var listener = Object.FindAnyObjectByType<AudioListener>();
                if (!listener) return;
                // Own child object: a source beside the listener's low-pass filter makes Unity warn.
                // The filter sits on the listener, so it still muffles everything heard.
                var go = new GameObject("Sfx");
                go.transform.SetParent(listener.transform, false);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }
            source.PlayOneShot(clip, volume);
        }
    }
}
