using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Prescript
{
    /// <summary>
    /// The gold thread: a floating path at chest height that leads along the streets toward a place,
    /// bending round corners and obstacles (it follows the walkable NavMesh), with motes of light drifting
    /// along it. Only the stretch ahead of the player is drawn; it fades out at both ends.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class GoldThread : MonoBehaviour
    {
        [SerializeField] Transform origin;
        [Tooltip("Small glowing motes that drift along the path, like guiding insects.")]
        [SerializeField] Transform[] motes = new Transform[0];
        public float height = 1.15f;
        public float startAhead = 0.8f;
        public float drawLength = 22f;
        public float spacing = 0.35f;
        public float repathSeconds = 0.4f;
        public float bob = 0.06f;
        public float moteSpeed = 2.6f;
        public float fadeSeconds = 0.6f;

        LineRenderer line;
        Transform target;
        float visible, targetVisible, repathAt, moteClock;
        NavMeshPath navPath;
        readonly List<Vector3> route = new List<Vector3>();   // full path, smoothed, at floor height
        readonly List<Vector3> drawn = new List<Vector3>();

        /// <summary>A point a few metres along the thread from the player (for tests and NPC hints).</summary>
        public Vector3 Ahead { get; private set; }
        public bool Showing => target && visible > 0.01f;

        void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.enabled = false;
            navPath = new NavMeshPath();
            foreach (var m in motes) if (m) m.gameObject.SetActive(false);
        }

        public void SetTarget(Transform t)
        {
            if (t != target) repathAt = 0f;
            target = t;
            targetVisible = t ? 1f : 0f;
        }

        public void Clear() => targetVisible = 0f;

        void LateUpdate()
        {
            visible = Mathf.MoveTowards(visible, targetVisible, Time.deltaTime / fadeSeconds);
            bool on = target && visible > 0.001f;
            line.enabled = on;
            foreach (var m in motes) if (m && m.gameObject.activeSelf != on) m.gameObject.SetActive(on);
            if (!on) return;

            Vector3 feet = origin.position;
            if (Physics.Raycast(origin.position, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)) feet = hit.point;
            if (Time.time >= repathAt)
            {
                repathAt = Time.time + repathSeconds;
                Repath(feet);
            }
            if (route.Count < 2) return;

            // Walk the route from the player's nearest point; draw only what lies ahead.
            int seg = NearestSegment(feet, out float along);
            BuildDrawn(seg, along);
            if (drawn.Count < 2)
            {
                line.positionCount = 0;
                return;
            }

            float t0 = Time.time;
            for (int i = 0; i < drawn.Count; i++)
                drawn[i] += Vector3.up * (height + Mathf.Sin(i * 0.45f - t0 * 2.2f) * bob);
            // The thread always starts at the hand and curves out to the path, so some of it is in view
            // whichever way the Proselyte faces.
            Vector3 hand = origin.position + origin.forward * 0.55f - origin.up * 0.3f + origin.right * 0.18f;
            // A gentle arc straight toward where the path begins (never a loop out in front).
            Vector3 ctrl = Vector3.Lerp(hand, drawn[0], 0.5f) + Vector3.up * 0.15f;
            int lead = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(hand, drawn[0]) / spacing), 4, 24);
            for (int i = lead - 1; i >= 0; i--)
            {
                float u = i / (float)lead;
                drawn.Insert(0, (1 - u) * (1 - u) * hand + 2 * (1 - u) * u * ctrl + u * u * drawn[0]);
            }
            line.positionCount = drawn.Count;
            for (int i = 0; i < drawn.Count; i++) line.SetPosition(i, drawn[i]);
            Ahead = drawn[Mathf.Min(drawn.Count - 1, lead + Mathf.RoundToInt(2f / spacing))];

            // Fade in after the start, out toward the end (a gradient keeps the colour, changes alpha).
            var g = new Gradient();
            float end = Mathf.Clamp01(1f - 4f / Mathf.Max(4.1f, drawn.Count * spacing));
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(visible, 0.12f), new GradientAlphaKey(visible, end), new GradientAlphaKey(0f, 1f) });
            line.colorGradient = g;
            line.widthMultiplier = 0.6f + 0.4f * visible;

            // Motes drift forward along the drawn stretch and loop.
            moteClock += Time.deltaTime * moteSpeed;
            float len = (drawn.Count - 1) * spacing;
            for (int m = 0; m < motes.Length; m++)
            {
                if (!motes[m]) continue;
                float d = Mathf.Repeat(moteClock + m * len / Mathf.Max(1, motes.Length), len);
                float f = d / spacing;
                int i = Mathf.Min(drawn.Count - 2, Mathf.FloorToInt(f));
                Vector3 p = Vector3.Lerp(drawn[i], drawn[i + 1], f - i);
                motes[m].position = p + Vector3.up * (0.12f * Mathf.Sin(t0 * 3f + m * 1.7f)) + Vector3.right * 0.08f * Mathf.Sin(t0 * 2.3f + m);
                float fade = Mathf.Min(1f, d / 2f, (len - d) / 2f) * visible;
                motes[m].localScale = Vector3.one * (0.06f * Mathf.Max(0f, fade));
            }
        }

        void Repath(Vector3 feet)
        {
            route.Clear();
            Vector3 goal = target.position;
            bool ok = NavMesh.SamplePosition(feet, out var a, 3f, NavMesh.AllAreas)
                      & NavMesh.SamplePosition(goal, out var b, 6f, NavMesh.AllAreas);
            if (ok && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, navPath) && navPath.corners.Length >= 2)
            {
                Smooth(navPath.corners, route);
            }
            else
            {
                // No NavMesh (or no route): a straight line, as before.
                route.Add(feet);
                route.Add(new Vector3(goal.x, feet.y, goal.z));
            }
        }

        /// <summary>Resamples corners every <see cref="spacing"/> metres along a Catmull-Rom curve, so turns bend.</summary>
        void Smooth(Vector3[] c, List<Vector3> output)
        {
            // Round each corner: replace it with two points either side, so the spline curves instead of kinking.
            var pts = new List<Vector3> { c[0] };
            for (int i = 1; i < c.Length - 1; i++)
            {
                Vector3 inDir = (c[i] - c[i - 1]);
                Vector3 outDir = (c[i + 1] - c[i]);
                float r = Mathf.Min(2.2f, inDir.magnitude * 0.45f, outDir.magnitude * 0.45f);
                pts.Add(c[i] - inDir.normalized * r);
                pts.Add(c[i] + outDir.normalized * r);
            }
            pts.Add(c[c.Length - 1]);

            output.Add(pts[0]);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p1, p2) / spacing));
                for (int k = 1; k <= n; k++) output.Add(CatmullRom(p0, p1, p2, p3, k / (float)n));
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        int NearestSegment(Vector3 p, out float along)
        {
            int best = 0;
            float bestD = float.MaxValue;
            along = 0f;
            for (int i = 0; i < route.Count - 1; i++)
            {
                Vector3 a = route[i], b = route[i + 1];
                Vector3 ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                float d = (a + ab * t - p).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                    along = t;
                }
            }
            return best;
        }

        void BuildDrawn(int seg, float along)
        {
            drawn.Clear();
            // Step forward from the player's spot on the route: skip startAhead metres, then take drawLength.
            float skip = startAhead, take = drawLength;
            Vector3 cur = Vector3.Lerp(route[seg], route[seg + 1], along);
            int next = seg + 1;
            float carry = 0f;
            bool drawing = false;
            while (next < route.Count)
            {
                Vector3 to = route[next] - cur;
                float d = to.magnitude;
                if (!drawing)
                {
                    if (d >= skip)
                    {
                        cur += to.normalized * skip;
                        drawing = true;
                        drawn.Add(cur);
                        continue;
                    }
                    skip -= d;
                    cur = route[next++];
                    continue;
                }
                if (d + carry >= spacing)
                {
                    cur += to.normalized * (spacing - carry);
                    carry = 0f;
                    drawn.Add(cur);
                    if (drawn.Count * spacing >= take) break;
                }
                else
                {
                    carry += d;
                    cur = route[next++];
                }
            }
            if (drawing && (drawn.Count == 0 || drawn[drawn.Count - 1] != route[route.Count - 1]) && drawn.Count * spacing < take)
                drawn.Add(route[route.Count - 1]);
        }
    }
}
