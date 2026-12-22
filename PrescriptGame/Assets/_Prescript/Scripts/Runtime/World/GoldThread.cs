using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The gold thread: a straight floating line from the Proselyte toward a place, ending at a ring drawn
    /// around that area. It points the general way and never solves the route; motes drift along it.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class GoldThread : MonoBehaviour
    {
        [SerializeField] Transform origin;
        [Tooltip("Small glowing motes that drift along the line, like guiding insects.")]
        [SerializeField] Transform[] motes = new Transform[0];
        [Tooltip("The circle drawn on the ground around the target area.")]
        [SerializeField] LineRenderer ring;
        public float height = 1.05f;
        public float startAhead = 1.8f;
        public float maxLength = 16f;
        public float moteSpeed = 2.6f;
        public float fadeSeconds = 0.6f;
        public int ringSegments = 64;

        LineRenderer line;
        Transform target;
        float radius, visible, targetVisible, moteClock, smoothGround;
        bool groundSeen;
        Vector3 start, end;

        /// <summary>A point a few metres along the thread from the player (for tests and NPC hints).</summary>
        public Vector3 Ahead { get; private set; }
        public bool Showing => target && visible > 0.01f;

        void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.enabled = false;
            if (ring) ring.enabled = false;
            foreach (var m in motes) if (m) m.gameObject.SetActive(false);
        }

        /// <summary>Points the thread at a place. A radius above zero draws a ring around that area.</summary>
        public void SetTarget(Transform t, float areaRadius = 0f)
        {
            target = t;
            radius = areaRadius;
            targetVisible = t ? 1f : 0f;
        }

        public void Clear() => targetVisible = 0f;

        void LateUpdate()
        {
            visible = Mathf.MoveTowards(visible, targetVisible, Time.deltaTime / fadeSeconds);
            bool on = target && visible > 0.001f;
            line.enabled = on;
            if (ring) ring.enabled = on && radius > 0.5f;
            foreach (var m in motes) if (m && m.gameObject.activeSelf != on) m.gameObject.SetActive(on);
            if (!on) return;

            // The ground under the player, eased: kerbs, steps and clutter underfoot never jolt the thread, and the
            // view's bob and sway never reach it.
            float groundY = groundSeen ? smoothGround : origin.position.y - 1.6f;
            if (Physics.Raycast(origin.position, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)) groundY = hit.point.y;
            smoothGround = groundSeen ? Mathf.Lerp(smoothGround, groundY, 1f - Mathf.Exp(-3f * Time.deltaTime)) : groundY;
            groundSeen = true;
            Vector3 feet = new Vector3(origin.position.x, smoothGround, origin.position.z);
            Vector3 goal = target.position;
            Vector3 dir = new Vector3(goal.x - feet.x, 0f, goal.z - feet.z);
            float dist = dir.magnitude;
            dir = dist > 0.01f ? dir / dist : Flat(origin.forward).normalized;

            float length = Mathf.Clamp(dist - radius - startAhead, 0f, maxLength);
            start = feet + dir * startAhead + Vector3.up * height;
            end = start + dir * length;
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            Ahead = start + dir * Mathf.Min(length, 2f);

            var g = new Gradient();
            float fadeIn = Mathf.Clamp01(1.2f / Mathf.Max(1.3f, length));
            float fadeOut = Mathf.Clamp01(1f - 3f / Mathf.Max(3.1f, length));
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(visible, fadeIn), new GradientAlphaKey(visible, Mathf.Max(fadeIn, fadeOut)), new GradientAlphaKey(0f, 1f) });
            line.colorGradient = g;

            DrawRing(goal);
            DriftMotes(length);
        }

        void DrawRing(Vector3 centre)
        {
            if (!ring || radius <= 0.5f) return;
            float ground = centre.y;
            if (Physics.Raycast(centre + Vector3.up * 2f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) ground = hit.point.y;
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.positionCount = ringSegments;
            for (int i = 0; i < ringSegments; i++)
            {
                float a = i / (float)ringSegments * Mathf.PI * 2f;
                ring.SetPosition(i, new Vector3(centre.x + Mathf.Cos(a) * radius, ground + 0.06f, centre.z + Mathf.Sin(a) * radius));
            }
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 2.4f);
            var c = new Color(1f, 1f, 1f, visible * pulse);
            ring.startColor = c;
            ring.endColor = c;
        }

        void DriftMotes(float length)
        {
            moteClock += Time.deltaTime * moteSpeed;
            float t0 = Time.time;
            for (int m = 0; m < motes.Length; m++)
            {
                if (!motes[m]) continue;
                if (length < 0.5f)
                {
                    motes[m].localScale = Vector3.zero;
                    continue;
                }
                float d = Mathf.Repeat(moteClock + m * length / Mathf.Max(1, motes.Length), length);
                Vector3 p = Vector3.Lerp(start, end, d / length);
                motes[m].position = p + Vector3.up * (0.1f * Mathf.Sin(t0 * 3f + m * 1.7f));
                float fade = Mathf.Min(1f, d / 1.5f, (length - d) / 1.5f) * visible;
                motes[m].localScale = Vector3.one * (0.05f * Mathf.Max(0f, fade));
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
