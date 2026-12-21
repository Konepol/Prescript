using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The cloak as cloth with weight. Each bone chain's joints are points that keep their momentum, fall under
    /// gravity and are pulled gently back toward the shape the cloak was built in. Neighbouring chains are tied
    /// together so the ring moves as one piece of cloth (except across the parting). The cloak keeps out of the
    /// body, the legs and the arms, and can't swing past its limits, so a run flares it back without flipping it up.
    /// Air only resists the cloak's speed through the air; the rest of its motion is measured against the body, so
    /// walking along drags nothing, and starting, stopping and turning swing it.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class CloakSway : MonoBehaviour
    {
        [Tooltip("The torso the cloak hangs on; points are kept outside its rest outline.")]
        public Transform body;
        [Tooltip("The top bone of each chain, in order around the body; each chain is top, low, hem.")]
        public Transform[] chains;
        [Tooltip("Arms the cloak drapes over: shoulder bones. Their Elbow and Hand children are found by name.")]
        public Transform[] arms;
        public float armLength = 0.62f, armRadius = 0.085f;
        [Tooltip("Front-to-back squash of the cloak's outline, as built.")]
        public float depth = 0.7f;
        [Tooltip("The parting, in degrees around the body (0 = front, Maya's side): neighbours across it aren't tied.")]
        public Vector2 slit = new Vector2(-34f, -14f);

        [Tooltip("How strongly each point is drawn back to the built shape, per 1/90 s.")]
        [Range(0f, 0.2f)] public float stiffness = 0.02f;
        [Tooltip("How quickly a swing dies away, per 1/90 s.")]
        [Range(0f, 0.2f)] public float damping = 0.035f;
        [Tooltip("Air resistance to the cloak's speed through the air: how far a run flares it back.")]
        [Range(0f, 0.1f)] public float drag = 0.018f;
        public float gravity = 9.81f;
        [Tooltip("Ripple at the hem, growing with speed.")]
        public float flutter = 1.2f;
        [Range(0.5f, 1f)] public float keepOut = 0.97f;
        [Tooltip("The furthest the top bone swings from its built direction, in degrees.")]
        public float maxSwing = 55f;
        [Tooltip("The furthest the lower bone bends away from the top bone's line, in degrees.")]
        public float maxBend = 40f;
        [Tooltip("The furthest the hem may get from where it hangs on the built cape, in metres; the point " +
                 "halfway down gets its share. A hard stop, so nothing can fling the cloth up or out.")]
        public float maxReach = 0.6f;
        [Tooltip("The fastest the cloth may move against the body, in metres per second.")]
        public float maxSpeed = 4f;
        [Tooltip("How far tied neighbours may spread apart, as a share of their built distance.")]
        public float stretch = 1.12f;
        public float legRadius = 0.085f, cloth = 0.025f;

        const float Sub = 1f / 90f;

        struct Seg { public Transform a, b; public float r; }

        class Chain
        {
            public Transform top, low, parent;
            public Quaternion topRest, lowRest;
            public Vector3 topTip, lowTip;             // child offsets in each bone's own space
            public float len0, len1, phase, reach1;
            public Vector3 pivotLocal, rest1Local, rest2Local;   // in the parent's space, as built
            public Vector3 p1, p2, q1, q2;              // points now and one step ago
            public bool tieNext;
        }

        Chain[] links;
        Seg[] limbs;
        float clock, lastSub = Sub;
        Transform frame;
        Vector3 lastPos;
        Vector3[] pivotPrev, t1Prev, t2Prev;
        bool ready;

        void OnEnable() => Init();

        /// <summary>Puts every point back on the built shape, with no motion left over.</summary>
        public void Init()
        {
            if (chains == null || chains.Length == 0) return;
            if (links == null) Build();
            foreach (var c in links)
            {
                c.top.localRotation = c.topRest;
                c.low.localRotation = c.lowRest;
                c.p1 = c.q1 = c.parent.TransformPoint(c.rest1Local);
                c.p2 = c.q2 = c.parent.TransformPoint(c.rest2Local);
            }
            Remember();
            ready = true;
        }

        void Build()
        {
            links = new Chain[chains.Length];
            int n = chains.Length;
            for (int i = 0; i < n; i++)
            {
                var top = chains[i];
                var low = top.GetChild(0);
                var hem = low.GetChild(0);
                var c = new Chain
                {
                    top = top, low = low, parent = top.parent,
                    topRest = top.localRotation, lowRest = low.localRotation,
                    topTip = low.localPosition, lowTip = hem.localPosition,
                    len0 = Vector3.Distance(top.position, low.position),
                    len1 = Vector3.Distance(low.position, hem.position),
                    phase = i * 0.9f,
                };
                c.pivotLocal = c.parent.InverseTransformPoint(top.position);
                c.rest1Local = c.parent.InverseTransformPoint(low.position);
                c.rest2Local = c.parent.InverseTransformPoint(hem.position);
                c.reach1 = c.len0 / Mathf.Max(c.len0 + c.len1, 1e-4f);
                // Chains run round from the back (-180) in even steps; the tie to the next one sits halfway between.
                float mid = -180f + 360f * (i + 1f) / n;
                bool inSlit = (mid > slit.x && mid < slit.y) || (mid + 360f > slit.x && mid + 360f < slit.y);
                c.tieNext = !inSlit;
                links[i] = c;
            }
            frame = body ? body : links[0].parent;

            var segs = new System.Collections.Generic.List<Seg>();
            var root = frame.parent ? frame.parent : frame;
            foreach (var side in new[] { "L", "R" })
            {
                var hip = Deep(root, "Hip" + side);
                var knee = hip ? Deep(hip, "Knee") : null;
                var foot = knee ? Deep(knee, "Foot") : null;
                if (hip && knee) segs.Add(new Seg { a = hip, b = knee, r = legRadius });
                if (knee && foot) segs.Add(new Seg { a = knee, b = foot, r = legRadius * 0.8f });
            }
            if (arms != null)
                foreach (var arm in arms)
                {
                    if (!arm) continue;
                    var elbow = Deep(arm, "Elbow");
                    var hand = elbow ? Deep(elbow, "Hand") : null;
                    if (elbow) segs.Add(new Seg { a = arm, b = elbow, r = armRadius });
                    if (elbow && hand) segs.Add(new Seg { a = elbow, b = hand, r = armRadius * 0.85f });
                }
            limbs = segs.ToArray();
            pivotPrev = new Vector3[n];
            t1Prev = new Vector3[n];
            t2Prev = new Vector3[n];
        }

        static Transform Deep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void Remember()
        {
            for (int i = 0; i < links.Length; i++)
            {
                var c = links[i];
                pivotPrev[i] = c.parent.TransformPoint(c.pivotLocal);
                t1Prev[i] = c.parent.TransformPoint(c.rest1Local);
                t2Prev[i] = c.parent.TransformPoint(c.rest2Local);
            }
            lastPos = frame.position;
        }

        void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>Old name for one fixed step, kept for the sample films.</summary>
        public void Simulate(float dt) => Tick(dt);

        /// <summary>
        /// Moves the cloak on by dt, after the body has been posed for this frame. The body's move over the frame is
        /// spread across the small steps, so a long frame doesn't jerk the cloth.
        /// </summary>
        public void Tick(float dt)
        {
            if (links == null || !ready) { Init(); if (links == null) return; }
            if (dt <= 0f) return;
            // A cut or a respawn would fling the cloak; start it over instead.
            if ((frame.position - lastPos).sqrMagnitude > 1f) { Init(); return; }
            dt = Mathf.Min(dt, 0.1f);
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / Sub - 0.01f), 1, 8);
            float h = dt / steps;
            int n = links.Length;
            var pivotNow = new Vector3[n];
            var t1Now = new Vector3[n];
            var t2Now = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var c = links[i];
                pivotNow[i] = c.parent.TransformPoint(c.pivotLocal);
                t1Now[i] = c.parent.TransformPoint(c.rest1Local);
                t2Now[i] = c.parent.TransformPoint(c.rest2Local);
            }
            for (int s = 0; s < steps; s++)
            {
                float a0 = (float)s / steps, a1 = (float)(s + 1) / steps;
                Step(h, a0, a1, pivotNow, t1Now, t2Now);
            }
            Pose();
            for (int i = 0; i < n; i++) (pivotPrev[i], t1Prev[i], t2Prev[i]) = (pivotNow[i], t1Now[i], t2Now[i]);
            lastPos = frame.position;
        }

        void Step(float h, float a0, float a1, Vector3[] pivotNow, Vector3[] t1Now, Vector3[] t2Now)
        {
            clock += h;
            float scale = h / Sub;                     // the tuning is per 1/90 s
            float keep = Mathf.Pow(1f - damping, scale), pull = 1f - Mathf.Pow(1f - stiffness, scale);
            float air = 1f - Mathf.Pow(1f - drag, scale);
            float rescale = h / lastSub;
            lastSub = h;
            Vector3 fall = Vector3.down * gravity * h * h;
            int n = links.Length;
            for (int i = 0; i < n; i++)
            {
                var c = links[i];
                Vector3 t1 = Vector3.Lerp(t1Prev[i], t1Now[i], a1), t2 = Vector3.Lerp(t2Prev[i], t2Now[i], a1);
                Vector3 t1b = Vector3.Lerp(t1Prev[i], t1Now[i], a0), t2b = Vector3.Lerp(t2Prev[i], t2Now[i], a0);
                c.p1 = Advance(c.p1, ref c.q1, t1, t1 - t1b, keep, pull, air, rescale, fall, 0f, c.phase);
                c.p2 = Advance(c.p2, ref c.q2, t2, t2 - t2b, keep, pull * 0.7f, air * 1.3f, rescale, fall, h * h, c.phase);
            }
            for (int it = 0; it < 3; it++)
            {
                for (int i = 0; i < n; i++)
                {
                    var c = links[i];
                    Vector3 pivot = Vector3.Lerp(pivotPrev[i], pivotNow[i], a1);
                    Vector3 t1 = Vector3.Lerp(t1Prev[i], t1Now[i], a1), t2 = Vector3.Lerp(t2Prev[i], t2Now[i], a1);
                    // Out of the body and the limbs first, then back to the bones' lengths and limits.
                    c.p1 = OutsideBody(c.p1, t1);
                    c.p2 = OutsideBody(c.p2, t2);
                    c.p1 = Limit(pivot, c.p1, t1 - pivot, c.len0, maxSwing);
                    // The lower bone bends from where the built shape would carry it, turned with the top bone.
                    Vector3 bent = Quaternion.FromToRotation(t1 - pivot, c.p1 - pivot) * (t2 - t1);
                    c.p2 = Limit(c.p1, c.p2, bent, c.len1, maxBend);
                    c.p2 = OffLimbs(c.p1, c.p2, c.len1);
                    c.p1 = OffLimbs(pivot, c.p1, c.len0);
                    c.p2 = c.p1 + (c.p2 - c.p1).normalized * c.len1;
                }
                Ties(n);
                // The hard stop: neither point strays further than its reach from where it hangs as built.
                for (int i = 0; i < n; i++)
                {
                    var c = links[i];
                    Vector3 pivot = Vector3.Lerp(pivotPrev[i], pivotNow[i], a1);
                    Vector3 t1 = Vector3.Lerp(t1Prev[i], t1Now[i], a1), t2 = Vector3.Lerp(t2Prev[i], t2Now[i], a1);
                    c.p1 = t1 + Vector3.ClampMagnitude(c.p1 - t1, maxReach * c.reach1);
                    c.p1 = pivot + (c.p1 - pivot).normalized * c.len0;
                    c.p2 = t2 + Vector3.ClampMagnitude(c.p2 - t2, maxReach);
                    c.p2 = c.p1 + (c.p2 - c.p1).normalized * c.len1;
                }
            }
        }

        void Ties(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var c = links[i];
                if (!c.tieNext) continue;
                var d = links[(i + 1) % n];
                Tie(ref c.p1, ref d.p1, Vector3.Distance(c.rest1Local, d.rest1Local));
                Tie(ref c.p2, ref d.p2, Vector3.Distance(c.rest2Local, d.rest2Local));
            }
        }

        /// <summary>
        /// One Verlet step for a point. Its swing is measured against where its built place moved this step, so
        /// only that swing is damped; the air resists its whole speed.
        /// </summary>
        Vector3 Advance(Vector3 p, ref Vector3 q, Vector3 target, Vector3 carried, float keep, float pull, float air,
                        float rescale, Vector3 fall, float ripple, float phase)
        {
            Vector3 v = (p - q) * rescale;
            Vector3 swing = (v - carried) * keep;
            swing = Vector3.ClampMagnitude(swing, maxSpeed * lastSub);
            v = carried + swing;
            v -= v * air;
            Vector3 next = p + v + fall + (target - p) * pull;
            if (ripple > 0f)
            {
                float speed = v.magnitude / Mathf.Max(lastSub, 1e-4f);
                Vector3 wave = new Vector3(Mathf.Sin(clock * 7.1f + phase), 0.4f * Mathf.Sin(clock * 5.3f + phase * 1.7f), Mathf.Cos(clock * 6.3f + phase * 1.3f));
                next += wave * flutter * (0.15f + speed) * ripple;
            }
            q = p;
            return next;
        }

        /// <summary>Keeps a point at its bone's length from the pivot and within its swing of the given direction.</summary>
        static Vector3 Limit(Vector3 pivot, Vector3 p, Vector3 rest, float length, float maxAngle)
        {
            Vector3 dir = p - pivot;
            if (dir.sqrMagnitude < 1e-10f) dir = rest;
            dir = Vector3.RotateTowards(rest, dir, maxAngle * Mathf.Deg2Rad, 0f);
            return pivot + dir.normalized * length;
        }

        /// <summary>Pulls two tied neighbours back together if they spread too far, and apart if they bunch too much.</summary>
        void Tie(ref Vector3 a, ref Vector3 b, float rest)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-6f) return;
            float want = Mathf.Clamp(len, rest * 0.55f, rest * stretch);
            if (Mathf.Approximately(want, len)) return;
            Vector3 fix = d * ((len - want) / len * 0.5f);
            a += fix;
            b -= fix;
        }

        /// <summary>Pushes a point out to the cloak's built outline at its height if it swung in toward the body.</summary>
        Vector3 OutsideBody(Vector3 p, Vector3 rest)
        {
            if (!body) return p;
            Vector3 local = body.InverseTransformPoint(p), restLocal = body.InverseTransformPoint(rest);
            float reach = Outline(restLocal) * keepOut, now = Outline(local);
            if (now >= reach || now < 1e-4f) return p;
            float grow = reach / now;
            local.x *= grow;
            local.z *= grow;
            return body.TransformPoint(local);
        }

        /// <summary>
        /// Turns a bone away from any leg or arm its line passes through, round the outside of the body, so a
        /// striding knee or a raised arm carries the cloth instead of poking through it.
        /// </summary>
        Vector3 OffLimbs(Vector3 pivot, Vector3 p, float length)
        {
            if (limbs == null) return p;
            for (int k = 0; k < limbs.Length; k++)
            {
                var seg = limbs[k];
                Vector3 a = seg.a.position, b = seg.b.position;
                float r = seg.r + cloth;
                for (int n = 0; n < 4; n++)
                {
                    // The deepest of three points along the bone decides how far it must turn.
                    float worst = 0f;
                    Vector3 push = Vector3.zero;
                    foreach (float t in new[] { 0.5f, 0.8f, 1f })
                    {
                        Vector3 x = Vector3.Lerp(pivot, p, t);
                        Vector3 on = Closest(a, b, x);
                        Vector3 off = x - on;
                        float gap = off.magnitude;
                        if (gap >= r) continue;
                        Vector3 outward = Outward(x);
                        Vector3 dir = gap > 1e-4f ? off / gap : outward;
                        if (Vector3.Dot(dir, outward) < 0f) dir = (dir + outward * 2f).normalized;   // round the outside
                        float depthIn = (r - gap) / t;
                        if (depthIn > worst) { worst = depthIn; push = dir; }
                    }
                    if (worst <= 0f) break;
                    p = pivot + (p + push * worst - pivot).normalized * length;
                }
            }
            return p;
        }

        Vector3 Outward(Vector3 x)
        {
            Vector3 axis = frame.position, up = frame.up;
            Vector3 d = x - axis;
            d -= up * Vector3.Dot(d, up);
            return d.sqrMagnitude > 1e-8f ? d.normalized : frame.forward;
        }

        static Vector3 Closest(Vector3 a, Vector3 b, Vector3 x)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(x - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
            return a + ab * t;
        }

        /// <summary>Turns each bone to point at its moved point.</summary>
        void Pose()
        {
            foreach (var c in links)
            {
                c.top.localRotation = c.topRest;
                Vector3 now = c.top.TransformPoint(c.topTip) - c.top.position;
                c.top.rotation = Quaternion.FromToRotation(now, c.p1 - c.top.position) * c.top.rotation;
                c.low.localRotation = c.lowRest;
                now = c.low.TransformPoint(c.lowTip) - c.low.position;
                c.low.rotation = Quaternion.FromToRotation(now, c.p2 - c.low.position) * c.low.rotation;
            }
        }

        float Outline(Vector3 local) => Mathf.Sqrt(local.x * local.x + local.z / depth * (local.z / depth));
    }
}
