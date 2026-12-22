using System;
using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A Backstreets local running their own errands: out of one door, along the street, into another.
    /// Each errand is one route walked once; at its end they linger (looking at a stall, waiting) or go inside
    /// for a while before the next errand. They step round the cloak rather than walk into it: they know what it means.
    /// </summary>
    public class Walker : MonoBehaviour
    {
        [Serializable]
        public class Errand
        {
            public Vector3[] points = new Vector3[0];
            [Tooltip("Seconds spent at the end of this route.")]
            public float linger = 4f;
            [Tooltip("At the end they go inside (out of sight) instead of standing there.")]
            public bool goInside;
        }

        public Errand[] errands = new Errand[0];
        public float speed = 1.2f;
        public float startDelay;
        public bool walkOnStart = true;
        [SerializeField] Transform torso;

        /// <summary>Indoors, out of sight: nobody can meet them.</summary>
        public bool Inside { get; private set; }
        public bool Moving { get; private set; }

        Transform player;
        bool halted;
        float curSpeed, yawVel;
        Vector3 torsoRest;
        Quaternion torsoRestRot;
        Gait gait;
        ClipMotion motion;
        Collider[] colliders;

        void Awake()
        {
            var fpc = FindAnyObjectByType<FirstPersonController>();
            if (fpc) player = fpc.transform;
            if (torso)
            {
                torsoRest = torso.localPosition;
                torsoRestRot = torso.localRotation;
            }
            motion = GetComponent<ClipMotion>();
            if (!motion) gait = new Gait(transform, torso);
            colliders = GetComponentsInChildren<Collider>(true);
        }

        void Start()
        {
            if (walkOnStart) Begin();
        }

        public void Begin()
        {
            StopAllCoroutines();
            StartCoroutine(Run());
        }

        /// <summary>Stops where they are (taking a loaf, staring). <see cref="Resume"/> carries on with the errand.</summary>
        public void Halt() => halted = true;
        public void Resume() => halted = false;

        IEnumerator Run()
        {
            if (errands.Length == 0) yield break;
            if (errands[0].points.Length > 0) transform.position = errands[0].points[0];
            yield return new WaitForSeconds(startDelay);
            for (int e = 0; ; e = (e + 1) % errands.Length)
            {
                var errand = errands[e];
                if (errand.points.Length == 0) continue;
                if (Inside)
                {
                    // Nobody steps out of thin air: wait until the door is out of the player's sight.
                    while (Seen(errand.points[0])) yield return null;
                    transform.position = errand.points[0];
                    SetInside(false);
                }
                for (int i = 1; i < errand.points.Length; i++)
                    yield return WalkTo(errand.points[i], i == errand.points.Length - 1);
                if (errand.goInside)
                {
                    // Nor vanishes in plain view: they linger where they are until the player looks away.
                    while (Seen(transform.position)) yield return null;
                    SetInside(true);
                    gait?.Reset();
                    if (motion) motion.ResetMotion();
                }
                float until = Time.time + errand.linger;
                while (Time.time < until || halted) yield return null;
            }
        }

        /// <summary>Walks to a point of the route: easing in, carrying on through the corners, slowing before the last.</summary>
        IEnumerator WalkTo(Vector3 goal, bool last)
        {
            while (true)
            {
                float dt = Time.deltaTime;
                Vector3 d = goal - transform.position;
                d.y = 0f;
                if (d.magnitude < 0.08f) break;
                float target = halted ? 0f : last ? Mathf.Min(speed, Mathf.Sqrt(2f * 2.4f * Mathf.Max(0f, d.magnitude - 0.05f))) : speed;
                curSpeed = Mathf.MoveTowards(curSpeed, target, (halted ? 4f : 2.6f) * dt);
                Moving = curSpeed > 0.05f;
                if (!halted || Moving)
                {
                    Vector3 dir = d.normalized;
                    // The cloak ahead: sidestep to the right of it instead of stopping dead.
                    if (player && IsInFront(player.position, 1.6f))
                        dir = (dir + transform.right * 1.4f).normalized;
                    float step = (halted ? curSpeed : Mathf.Max(curSpeed, 0.12f)) * dt;
                    transform.position += dir * Mathf.Min(step, d.magnitude);
                    float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, Quaternion.LookRotation(d).eulerAngles.y, ref yawVel, 0.16f, 480f, dt);
                    transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                }
                yield return null;
            }
            Moving = false;
            if (last) curSpeed = 0f;
        }

        void SetInside(bool inside)
        {
            Inside = inside;
            if (torso) torso.gameObject.SetActive(!inside);
            foreach (var c in colliders) if (c) c.enabled = !inside;
        }

        void Update()
        {
            if (!torso || Inside || motion) return;       // a Maya character's clips step for it
            gait.Tick(Time.deltaTime, out var stepPos, out var stepTilt);
            torso.localPosition = torsoRest + stepPos;
            // While halted the body is someone else's to move (taking a loaf, a bow), so only the walk tilts it.
            if (!halted) torso.localRotation = torsoRestRot * stepTilt;
        }

        /// <summary>Whether the player's view takes in this spot, near enough to notice someone there.</summary>
        /// <summary>
        /// True while the player could see someone standing at spot: in the view, near or far, with a clear line to
        /// their head or their middle. Only a wall or a building that hides both counts as out of sight; a thin pole or
        /// the person's own body does not.
        /// </summary>
        bool Seen(Vector3 spot)
        {
            var cam = Camera.main;
            if (!cam) return false;
            Vector3 v = cam.WorldToViewportPoint(spot + Vector3.up);
            if (!(v.z > 0f && v.z < 250f && v.x > -0.15f && v.x < 1.15f && v.y > -0.15f && v.y < 1.15f)) return false;
            return ClearTo(cam.transform.position, spot + Vector3.up * 1.6f) || ClearTo(cam.transform.position, spot + Vector3.up * 0.9f);
        }

        bool ClearTo(Vector3 from, Vector3 to)
        {
            if (!Physics.Linecast(from, to, out var hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return (hit.point - to).magnitude < 0.8f || hit.transform.IsChildOf(transform);
        }

        bool IsInFront(Vector3 p, float distance)
        {
            Vector3 to = p - transform.position;
            to.y = 0f;
            return to.magnitude < distance && Vector3.Dot(transform.forward, to.normalized) > 0.3f;
        }
    }
}
