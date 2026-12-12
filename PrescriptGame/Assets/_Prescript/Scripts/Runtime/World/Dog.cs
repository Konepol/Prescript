using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The scrapyard stray. Noses around its spot, wags when petted, and afterwards either follows
    /// the Proselyte to the yard gate and sits, or wanders off.
    /// </summary>
    public class Dog : MonoBehaviour
    {
        public enum Mode { Idle, Follow, Leave, Sit }

        [SerializeField] Transform body;
        [SerializeField] Transform head;
        [SerializeField] Transform tail;
        [SerializeField] Transform[] legs = new Transform[0];

        public float wanderRadius = 3f;
        public float walkSpeed = 1.1f;
        public float trotSpeed = 3.2f;
        public Vector3 gate;
        public Vector3 leavePoint;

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
        public void WanderOff() => Current = Mode.Leave;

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
                    // Trot just behind the player until the gate, then sit there.
                    goal = player ? player.position - player.forward * 1.2f : gate;
                    speed = trotSpeed;
                    if (Flat(transform.position - gate).magnitude < 1.5f) Current = Mode.Sit;
                    break;
                case Mode.Leave:
                    goal = leavePoint;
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
