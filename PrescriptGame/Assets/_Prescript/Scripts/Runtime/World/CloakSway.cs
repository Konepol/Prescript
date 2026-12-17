using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Swings a cloak's bone chains after the body has moved: each bone's tip lags behind in world space, springs
    /// back toward the rest pose and flutters a little, and never sinks into the body. Running flares the cloak
    /// out behind; stopping lets it swing forward and settle.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class CloakSway : MonoBehaviour
    {
        [Tooltip("The torso the cloak hangs on; tips are kept outside its rest outline.")]
        public Transform body;
        [Tooltip("The top bone of each chain; each chain is top, low, hem.")]
        public Transform[] chains;
        [Tooltip("Arms the cloak drapes over instead of letting them through: shoulder pivots, arm hanging along -y.")]
        public Transform[] arms;
        public float armLength = 0.62f, armRadius = 0.085f;
        [Tooltip("Front-to-back squash of the cloak's outline, as built.")]
        public float depth = 0.7f;

        [Range(0f, 1f)] public float stiffness = 0.06f;
        [Range(0f, 1f)] public float damping = 0.14f;
        public float gravity = 2f;
        public float flutter = 2.5f;
        [Range(0.5f, 1f)] public float keepOut = 0.97f;
        [Tooltip("The furthest a bone swings from its rest direction, in degrees.")]
        public float maxSwing = 50f;

        const float Step = 1f / 60f;

        class Joint
        {
            public Transform bone;
            public Quaternion rest;
            public Vector3 tipLocal, tip, prev;
            public float length, phase;
        }

        Joint[] joints;
        float carry, clock;
        Vector3 lastBodyPos;

        void OnEnable() => Init();

        /// <summary>Puts every tip back on the rest pose, with no motion left over.</summary>
        public void Init()
        {
            if (chains == null) return;
            if (joints == null)
            {
                joints = new Joint[chains.Length * 2];
                for (int i = 0; i < chains.Length; i++)
                {
                    var top = chains[i];
                    var low = top.GetChild(0);
                    joints[i * 2] = Make(top, low.localPosition, i);
                    joints[i * 2 + 1] = Make(low, low.GetChild(0).localPosition, i);
                }
            }
            foreach (var j in joints)
            {
                j.bone.localRotation = j.rest;
                j.tip = j.prev = j.bone.TransformPoint(j.tipLocal);
            }
            if (body) lastBodyPos = body.position;
        }

        Joint Make(Transform bone, Vector3 tipLocal, int chain) => new Joint
        {
            bone = bone,
            rest = bone.localRotation,
            tipLocal = tipLocal,
            length = bone.TransformVector(tipLocal).magnitude,
            phase = chain * 0.9f,
        };

        void LateUpdate()
        {
            if (joints == null) return;
            // A teleport (a cut, a respawn) would fling the cloak; start it over instead.
            if (body && (body.position - lastBodyPos).sqrMagnitude > 4f) Init();
            carry = Mathf.Min(carry + Time.deltaTime, Step * 6f);
            while (carry >= Step)
            {
                Simulate(Step);
                carry -= Step;
            }
            if (body) lastBodyPos = body.position;
        }

        /// <summary>One fixed step: chains top to bottom, each bone turned to point at its moved tip.</summary>
        public void Simulate(float dt)
        {
            clock += dt;
            foreach (var j in joints)
            {
                j.bone.localRotation = j.rest;
                Vector3 pivot = j.bone.position, target = j.bone.TransformPoint(j.tipLocal);
                Vector3 wind = new Vector3(Mathf.Sin(clock * 2.3f + j.phase), 0f, Mathf.Cos(clock * 1.7f + j.phase * 1.3f)) * flutter;
                Vector3 next = j.tip + (j.tip - j.prev) * (1f - damping) + (target - j.tip) * stiffness
                               + (Vector3.down * gravity + wind) * (dt * dt);
                if (body) next = OutsideBody(next, target);
                Vector3 restDir = target - pivot, dir = Vector3.RotateTowards(restDir, next - pivot, maxSwing * Mathf.Deg2Rad, 0f);
                next = pivot + dir.normalized * j.length;
                if (arms != null) next = OverArms(pivot, next, j.length);
                j.prev = j.tip;
                j.tip = next;
                j.bone.rotation = Quaternion.FromToRotation(target - pivot, next - pivot) * j.bone.rotation;
            }
        }

        /// <summary>Pushes a tip out to the cloak's rest outline at its height if it swung in toward the body.</summary>
        Vector3 OutsideBody(Vector3 p, Vector3 rest)
        {
            Vector3 local = body.InverseTransformPoint(p), restLocal = body.InverseTransformPoint(rest);
            float reach = Outline(restLocal) * keepOut, now = Outline(local);
            if (now >= reach || now < 1e-4f) return p;
            float grow = reach / now;
            local.x *= grow;
            local.z *= grow;
            return body.TransformPoint(local);
        }

        /// <summary>
        /// Lifts a bone outward and up, a few degrees at a time, while it passes through an arm, so a raised arm
        /// carries the cloak on top of it instead of poking through.
        /// </summary>
        Vector3 OverArms(Vector3 pivot, Vector3 tip, float length)
        {
            Vector3 lift = body ? pivot - body.TransformPoint(0f, body.InverseTransformPoint(pivot).y, 0f) : Vector3.zero;
            lift = lift.normalized + Vector3.up * 0.6f;
            foreach (var arm in arms)
            {
                if (!arm || !Raised(arm)) continue;
                Vector3 a = arm.position, b = arm.TransformPoint(0f, -armLength, 0f);
                for (int n = 0; n < 12 && SegmentGap(pivot, tip, a, b) < armRadius; n++)
                    tip = pivot + Vector3.RotateTowards(tip - pivot, lift, 7f * Mathf.Deg2Rad, 0f).normalized * length;
            }
            return tip;
        }

        /// <summary>A hanging arm already sits inside the cloak's outline; only a raised one should lift it.</summary>
        bool Raised(Transform arm) => Vector3.Angle(-arm.up, body ? -body.up : Vector3.down) > 30f;

        /// <summary>Shortest distance between segments pq and ab.</summary>
        static float SegmentGap(Vector3 p, Vector3 q, Vector3 a, Vector3 b)
        {
            Vector3 d1 = q - p, d2 = b - a, r = p - a;
            float aa = Vector3.Dot(d1, d1), ee = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r), c = Vector3.Dot(d1, r), bb = Vector3.Dot(d1, d2);
            float denom = aa * ee - bb * bb;
            float s = denom > 1e-8f ? Mathf.Clamp01((bb * f - c * ee) / denom) : 0f;
            float t = (bb * s + f) / ee;
            if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / aa); }
            else if (t > 1f) { t = 1f; s = Mathf.Clamp01((bb - c) / aa); }
            return ((p + d1 * s) - (a + d2 * t)).magnitude;
        }

        float Outline(Vector3 local) => Mathf.Sqrt(local.x * local.x + local.z / depth * (local.z / depth));
    }
}
