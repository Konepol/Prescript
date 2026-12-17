using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The scrapyard stray. Noses around its spot, wags when petted, and afterwards either follows
    /// the Proselyte to the yard gate and sits, or wanders off.
    /// </summary>
    public class Dog : MonoBehaviour
    {
        public enum Mode { Idle, Follow, Leave, Sit, Roam, Carried }

        [SerializeField] Transform body;
        [SerializeField] Transform head;
        [SerializeField] Transform tail;
        [SerializeField] Transform[] legs = new Transform[0];

        public float wanderRadius = 3f;
        public float walkSpeed = 1.1f;
        public float trotSpeed = 3.2f;
        public Vector3 gate;
        public Vector3 leavePoint;
        [Tooltip("Corners of the area the dog roams in P3 Tier 1.")]
        public Vector3 roamMin, roamMax;
        public float roamSpeed = 1.7f;

        public Mode Current { get; private set; } = Mode.Idle;

        Transform player;
        Vector3 home, wanderGoal;
        float nextWander, wag, wagExcite, gait, headTilt;

        void Awake()
        {
            home = transform.position;
            wanderGoal = home;
            var fpc = FindAnyObjectByType<FirstPersonController>();
            if (fpc) player = fpc.transform;
        }

        /// <summary>One pet: a burst of wagging, a huff, the head leans into the hand.</summary>
        public void Pet()
        {
            wagExcite = 1f;
            headTilt = 1f;
            Sfx.Play(Sfx.Huff, 0.45f);
            if (Current == Mode.Idle) nextWander = Time.time + 2.5f; // stays put while petted
        }

        public void FollowToGate() => Current = Mode.Follow;
        /// <summary>Sits where it is and stays (a slip tied to its collar).</summary>
        public void Sit() => Current = Mode.Sit;
        public void WanderOff() => Current = Mode.Leave;

        /// <summary>P3 Tier 1: noses all over the yard without stopping for long.</summary>
        /// <summary>A roam point the dog can trot to in a straight line without passing through scrap.</summary>
        Vector3 PickClearWanderGoal()
        {
            Vector3 from = transform.position + Vector3.up * 0.4f;
            for (int i = 0; i < 12; i++)
            {
                var g = new Vector3(Random.Range(roamMin.x, roamMax.x), 0f, Random.Range(roamMin.z, roamMax.z));
                Vector3 to = g + Vector3.up * 0.4f - from;
                if (to.magnitude < 3f) continue;
                bool blocked = false;
                foreach (var hit in Physics.SphereCastAll(from, 0.35f, to.normalized, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(transform) || (player && hit.transform.IsChildOf(player))) continue;
                    blocked = true;
                    break;
                }
                if (!blocked) return g;
            }
            return transform.position; // boxed in for now: wait a beat and try again

        }

        public void Roam()
        {
            Current = Mode.Roam;
            nextWander = 0f;
        }

        /// <summary>P3 Tier 2: lifted into the Proselyte's arms. The dog in the world hides; the arms show it.</summary>
        public void PickUp()
        {
            Current = Mode.Carried;
            gameObject.SetActive(false);
        }

        /// <summary>Set down where the player stands, then it sits.</summary>
        public void PutDown(Vector3 at)
        {
            gameObject.SetActive(true);
            transform.position = new Vector3(at.x, 0f, at.z);
            Current = Mode.Sit;
            wagExcite = 1f;
        }

        void Update()
        {
            Vector3 goal = transform.position;
            float speed = walkSpeed;
            switch (Current)
            {
                case Mode.Idle:
                    if (Time.time > nextWander)
                    {
                        Vector2 r = Random.insideUnitCircle * wanderRadius;
                        wanderGoal = home + new Vector3(r.x, 0f, r.y);
                        nextWander = Time.time + Random.Range(3f, 6f);
                    }
                    goal = wanderGoal;
                    break;
                case Mode.Follow:
                    // Trot just behind the player while they are in the yard; once they leave, wait at the gate.
                    bool inYard = player && player.position.z > gate.z - 1f;
                    goal = inYard ? player.position - player.forward * 1.2f : gate;
                    speed = trotSpeed;
                    if (Flat(transform.position - gate).magnitude < 1.5f) Current = Mode.Sit;
                    break;
                case Mode.Leave:
                    goal = leavePoint;
                    break;
                case Mode.Roam:
                    if (Time.time > nextWander || Flat(transform.position - wanderGoal).magnitude < 0.5f)
                    {
                        wanderGoal = PickClearWanderGoal();
                        nextWander = Time.time + Random.Range(4f, 8f);
                    }
                    goal = wanderGoal;
                    speed = roamSpeed;
                    break;
                case Mode.Sit:
                    if (player) Face(player.position - transform.position, 180f);
                    break;
            }

            Vector3 d = Flat(goal - transform.position);
            bool moving = Current != Mode.Sit && d.magnitude > 0.4f;
            if (moving)
            {
                transform.position += d.normalized * Mathf.Min(speed * Time.deltaTime, d.magnitude);
                Face(d, 360f);
            }

            Animate(moving ? speed : 0f);
        }

        void Face(Vector3 dir, float degreesPerSecond)
        {
            dir = Flat(dir);
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), degreesPerSecond * Time.deltaTime);
        }

        void Animate(float speed)
        {
            float dt = Time.deltaTime;
            wagExcite = Mathf.MoveTowards(wagExcite, Current == Mode.Follow || Current == Mode.Sit ? 0.6f : 0f, dt * 0.4f);
            headTilt = Mathf.MoveTowards(headTilt, 0f, dt * 1.2f);
            wag += dt * Mathf.Lerp(3f, 14f, wagExcite);
            if (tail) tail.localRotation = Quaternion.Euler(-35f, Mathf.Sin(wag) * Mathf.Lerp(12f, 40f, wagExcite), 0f);
            if (head) head.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -18f, headTilt), 0f, Mathf.Lerp(0f, 14f, headTilt));

            gait += dt * speed * 6f;
            for (int i = 0; i < legs.Length; i++)
            {
                if (!legs[i]) continue;
                float phase = gait + (i % 2 == 0 ? 0f : Mathf.PI) + (i < 2 ? 0f : Mathf.PI * 0.5f);
                legs[i].localRotation = Quaternion.Euler(speed > 0f ? Mathf.Sin(phase) * 28f : 0f, 0f, 0f);
            }
            if (body)
            {
                bool sitting = Current == Mode.Sit;
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(sitting ? -22f : 0f, 0f, 0f), dt * 4f);
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
