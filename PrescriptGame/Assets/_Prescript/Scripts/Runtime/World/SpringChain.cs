using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Secondary motion for one part of a character's rig: hair locks, a ponytail. Each chain is bones named
    /// "Name_0", "Name_1"... ending in an empty "Name_End". Every bone's tip lags behind in world space, springs back
    /// toward its rest pose and is pushed out of the collider spheres, so each part gets its own weight and bounce.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class SpringChain : MonoBehaviour
    {
        [Tooltip("The first bone of each chain.")]
        public Transform[] roots;
        [Tooltip("The character's root, to restart after a teleport.")]
        public Transform body;

        [Range(0f, 1f)] public float stiffness = 0.1f;
        [Range(0f, 1f)] public float damping = 0.15f;
        public float gravity = 1f;
        public float flutter = 0.5f;
        [Tooltip("The furthest a bone swings from its rest direction, in degrees.")]
        public float maxSwing = 30f;

        [Tooltip("Spheres the tips stay out of: the bone they ride, an offset on it, a radius.")]
        public Transform[] colliderBones;
        public Vector3[] colliderOffsets;
        public float[] colliderRadii;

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
            if (roots == null) return;
            if (joints == null)
            {
                var list = new System.Collections.Generic.List<Joint>();
                for (int c = 0; c < roots.Length; c++)
                {
                    var bone = roots[c];
                    if (!bone) continue;
                    string prefix = bone.name.Substring(0, bone.name.LastIndexOf('_') + 1);
                    while (bone)
                    {
                        Transform next = null;
                        foreach (Transform child in bone)
                            if (child.name.StartsWith(prefix)) { next = child; break; }
                        if (!next) break;
                        list.Add(new Joint
                        {
                            bone = bone,
                            rest = bone.localRotation,
                            tipLocal = next.localPosition,
                            length = bone.TransformVector(next.localPosition).magnitude,
                            phase = c * 1.3f + list.Count * 0.4f,
                        });
                        bone = next.name.EndsWith("_End") ? null : next;
                    }
                }
                joints = list.ToArray();
            }
            foreach (var j in joints)
            {
                j.bone.localRotation = j.rest;
                j.tip = j.prev = j.bone.TransformPoint(j.tipLocal);
            }
            if (body) lastBodyPos = body.position;
        }

        /// <summary>Changes where a bone rests (a fringe falling lower once the blindfold is off).</summary>
        public void SetRest(Transform bone, Quaternion localRotation)
        {
            if (joints != null)
                foreach (var j in joints)
                    if (j.bone == bone) j.rest = localRotation;
            bone.localRotation = localRotation;
        }

        void LateUpdate()
        {
            if (joints == null) return;
            if (body && (body.position - lastBodyPos).sqrMagnitude > 4f) Init();
            carry = Mathf.Min(carry + Time.deltaTime, Step * 6f);
            while (carry >= Step)
            {
                Simulate(Step);
                carry -= Step;
            }
            if (body) lastBodyPos = body.position;
        }

        /// <summary>One fixed step, each chain from its root down.</summary>
        public void Simulate(float dt)
        {
            if (joints == null) Init();
            clock += dt;
            foreach (var j in joints)
            {
                j.bone.localRotation = j.rest;
                Vector3 pivot = j.bone.position, target = j.bone.TransformPoint(j.tipLocal);
                Vector3 wind = new Vector3(Mathf.Sin(clock * 2.1f + j.phase), 0f, Mathf.Cos(clock * 1.6f + j.phase * 1.4f)) * flutter;
                Vector3 next = j.tip + (j.tip - j.prev) * (1f - damping) + (target - j.tip) * stiffness
                               + (Vector3.down * gravity + wind) * (dt * dt);
                next = OutOfColliders(next);
                Vector3 restDir = target - pivot, dir = Vector3.RotateTowards(restDir, next - pivot, maxSwing * Mathf.Deg2Rad, 0f);
                next = pivot + dir.normalized * j.length;
                j.prev = j.tip;
                j.tip = next;
                j.bone.rotation = Quaternion.FromToRotation(target - pivot, next - pivot) * j.bone.rotation;
            }
        }

        Vector3 OutOfColliders(Vector3 p)
        {
            if (colliderBones == null) return p;
            for (int i = 0; i < colliderBones.Length; i++)
            {
                if (!colliderBones[i]) continue;
                Vector3 c = colliderBones[i].TransformPoint(colliderOffsets[i]);
                float r = colliderRadii[i];
                Vector3 d = p - c;
                if (d.sqrMagnitude < r * r && d.sqrMagnitude > 1e-8f) p = c + d.normalized * r;
            }
            return p;
        }
    }
}
