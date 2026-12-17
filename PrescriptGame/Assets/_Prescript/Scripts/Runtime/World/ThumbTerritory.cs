using UnityEngine;
using UnityEngine.Rendering;

namespace Prescript
{
    /// <summary>
    /// Thumb street announces itself: as the Proselyte walks in, the city's hum drains away, a low drone
    /// rises, the light turns red and dim, and the posted soldiers turn their heads to follow the cloak.
    /// </summary>
    public class ThumbTerritory : MonoBehaviour
    {
        [Tooltip("The street's footprint on the ground (x/z), in world space.")]
        public Vector2 min = new Vector2(104f, 12f);
        public Vector2 max = new Vector2(117f, 66f);
        [Tooltip("Metres over which the mood fades in at the edges.")]
        public float blend = 7f;
        [SerializeField] Volume mood;
        [SerializeField] Weather weather;
        [SerializeField] AudioSource drone;
        public float droneVolume = 0.35f;
        [Tooltip("Soldiers who watch the cloak as it passes.")]
        public Transform[] watchers = new Transform[0];
        public float watchRange = 22f;
        [SerializeField] ThumbBeaters beaters;

        Transform player;
        float depth;

        /// <summary>0 outside, 1 well inside the street.</summary>
        public float Depth => depth;

        void Awake()
        {
            var fpc = FindAnyObjectByType<FirstPersonController>();
            if (fpc) player = fpc.transform;
            if (mood) mood.weight = 0f;
        }

        void Update()
        {
            if (!player) return;
            Vector3 p = player.position;
            float dx = Mathf.Min(p.x - min.x, max.x - p.x);
            float dz = Mathf.Min(p.z - min.y, max.y - p.z);
            // Inside distance to the nearest edge (negative outside), measured on the ground.
            float inside = Mathf.Min(dx, dz);
            float goal = Mathf.Clamp01((inside + blend * 0.5f) / blend);
            depth = Mathf.MoveTowards(depth, goal, Time.deltaTime * 0.8f);

            if (mood) mood.weight = depth;
            if (weather) weather.HumDuck = 1f - 0.85f * depth;
            if (drone)
            {
                if (depth > 0.01f && !drone.isPlaying)
                {
                    if (!drone.clip) drone.clip = Sfx.Drone;
                    drone.loop = true;
                    drone.Play();
                }
                drone.volume = droneVolume * depth;
                if (depth <= 0.01f && drone.isPlaying) drone.Stop();
            }

            if (beaters && beaters.Active) return; // the beating moves them now
            foreach (var w in watchers)
            {
                if (!w) continue;
                Vector3 to = p - w.position;
                to.y = 0f;
                if (to.magnitude > watchRange || to.sqrMagnitude < 0.01f) continue;
                w.rotation = Quaternion.RotateTowards(w.rotation, Quaternion.LookRotation(to), 90f * Time.deltaTime);
            }
        }
    }
}
