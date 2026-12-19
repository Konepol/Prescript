using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A local going about their own evening: chatting, smoking against a wall, sitting on a crate, sweeping a
    /// shopfront or minding a stall. A character made in Maya plays its keyed loop for the activity
    /// (<see cref="ClipMotion"/>) and this only turns them to their partner, walks the sweeper along and lights the
    /// ember; a code-built one gets the small repeating motion here on top of the pose set when it was built.
    /// </summary>
    public class LocalLife : MonoBehaviour
    {
        public enum Activity { Chat, Smoke, Sit, Sweep, Vendor }

        public Activity activity;
        [SerializeField] Transform torso;
        [Tooltip("Who a chatting local talks to.")]
        public Transform partner;
        [Tooltip("The cigarette's ember: brightens on each draw.")]
        public Transform ember;
        [Tooltip("How far a sweeper wanders along their shopfront, in metres.")]
        public float sweepReach = 1.2f;

        Transform head, armL, armR;
        Quaternion headRest, armLRest, armRRest, torsoRest;
        Vector3 start, emberScale;
        FaceDecal face;
        Limbs limbs;
        ClipMotion motion;
        float phase, talkUntil, quietUntil, smileUntil;
        bool talking;

        void Awake()
        {
            if (!torso) torso = transform.Find("Torso");
            head = torso.Find("Head");
            armL = torso.Find("ArmL");
            armR = torso.Find("ArmR");
            if (head) headRest = head.localRotation;
            if (armL) armLRest = armL.localRotation;
            if (armR) armRRest = armR.localRotation;
            torsoRest = torso.localRotation;
            start = transform.position;
            if (ember) emberScale = ember.localScale;
            face = GetComponentInChildren<FaceDecal>(true);
            limbs = Limbs.Find(torso);
            motion = GetComponent<ClipMotion>();
            phase = Random.value * 20f;
            quietUntil = Time.time + Random.Range(0.5f, 3f);
        }

        void Update()
        {
            float t = Time.time + phase;
            if (motion)
            {
                Keyed(t);
                return;
            }
            switch (activity)
            {
                case Activity.Chat: Chat(t); break;
                case Activity.Smoke: Smoke(t); break;
                case Activity.Sit: LookAround(t, 35f, 0.13f); break;
                case Activity.Sweep: Sweep(t); break;
                case Activity.Vendor: Vendor(t); break;
            }
        }

        void Keyed(float t)
        {
            switch (activity)
            {
                case Activity.Chat:
                    TakeTurns();
                    FacePartner();
                    motion.SetBase(talking ? "Talk" : "Listen", 0.6f);
                    Smiles();
                    break;
                case Activity.Smoke:
                    motion.SetBase("Smoke");
                    // The clip's draw: the hand comes up over 0.9 s, stays to 2.6 s, goes down by 3.5 s.
                    float c = motion.BaseTime % 9f;
                    float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(c / 0.9f) * (1f - Mathf.Clamp01((c - 2.6f) / 0.9f)));
                    if (ember) ember.localScale = emberScale * (1f + up * 0.8f);
                    break;
                case Activity.Sit: motion.SetBase("Sit"); break;
                case Activity.Sweep:
                    motion.SetBase("Sweep");
                    transform.position = start + transform.right * (Mathf.Sin(t * 0.12f) * sweepReach * 0.5f);
                    break;
                case Activity.Vendor: motion.SetBase("Vendor"); break;
            }
        }

        void TakeTurns()
        {
            if (talking && Time.time > talkUntil) { talking = false; quietUntil = Time.time + Random.Range(1.5f, 4f); }
            else if (!talking && Time.time > quietUntil) { talking = true; talkUntil = Time.time + Random.Range(2f, 5f); }
        }

        void FacePartner()
        {
            if (!partner) return;
            var to = partner.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 2f);
        }

        void Smiles()
        {
            // Now and then the story lands.
            if (face && talking && Time.time > smileUntil + 6f && Random.value < Time.deltaTime * 0.12f)
            {
                face.SetMood(FaceMood.Smile);
                smileUntil = Time.time + 1.6f;
            }
            if (face && smileUntil > 0f && Time.time > smileUntil) { face.SetMood(FaceMood.Neutral); smileUntil = 0f; }
        }

        void Chat(float t)
        {
            // Take turns: talk a few seconds, then listen.
            if (talking && Time.time > talkUntil) { talking = false; quietUntil = Time.time + Random.Range(1.5f, 4f); }
            else if (!talking && Time.time > quietUntil) { talking = true; talkUntil = Time.time + Random.Range(2f, 5f); }
            if (partner)
            {
                var to = partner.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 2f);
            }
            float talk = talking ? 1f : 0f;
            if (head) head.localRotation = Quaternion.Slerp(head.localRotation,
                headRest * Quaternion.Euler(Mathf.Sin(t * 5.2f) * 4f * talk + (talking ? 0f : Mathf.Sin(t * 0.8f) * 3f), Mathf.Sin(t * 0.6f) * 6f, 0f), Time.deltaTime * 8f);
            if (armR) armR.localRotation = Quaternion.Slerp(armR.localRotation,
                armRRest * Quaternion.Euler(talk * (-28f + Mathf.Sin(t * 2.3f) * 14f), 0f, talk * -8f), Time.deltaTime * 4f);
            // Now and then the story lands.
            if (face && talking && Time.time > smileUntil + 6f && Random.value < Time.deltaTime * 0.12f)
            {
                face.SetMood(FaceMood.Smile);
                smileUntil = Time.time + 1.6f;
            }
            if (face && smileUntil > 0f && Time.time > smileUntil) { face.SetMood(FaceMood.Neutral); smileUntil = 0f; }
        }

        void Smoke(float t)
        {
            // A draw every nine seconds or so: hand up, hold, hand down, the ember brightening while it's up.
            float c = Mathf.Repeat(t, 9f);
            float up = Mathf.Clamp01(c / 0.9f) * (1f - Mathf.Clamp01((c - 2.6f) / 0.9f));
            up = Mathf.SmoothStep(0f, 1f, up);
            if (armR) armR.localRotation = armRRest * Quaternion.Euler(-120f * up, 0f, 22f * up);
            if (ember) ember.localScale = emberScale * (1f + up * 0.8f);
            LookAround(t, 25f, 0.09f);
        }

        void Sweep(float t)
        {
            // Back and forth along the shopfront, the broom swinging in front.
            var right = transform.right;
            transform.position = start + right * (Mathf.Sin(t * 0.18f) * sweepReach);
            float stroke = Mathf.Sin(t * 2.4f);
            torso.localRotation = torsoRest * Quaternion.Euler(14f, stroke * 14f, 0f);
            if (armL) armL.localRotation = armLRest * Quaternion.Euler(-40f + stroke * 10f, 0f, 0f);
            if (armR) armR.localRotation = armRRest * Quaternion.Euler(-30f - stroke * 10f, 0f, 0f);
            limbs.Swing(Mathf.Cos(t * 0.18f) * 6f);
        }

        void Vendor(float t)
        {
            LookAround(t, 45f, 0.15f);
            // Every so often wipe the counter.
            float c = Mathf.Repeat(t, 12f);
            float wipe = c < 2.4f ? Mathf.Sin(c / 2.4f * Mathf.PI) : 0f;
            if (armR) armR.localRotation = armRRest * Quaternion.Euler(-55f * wipe, Mathf.Sin(t * 7f) * 20f * wipe, 0f);
        }

        void LookAround(float t, float range, float speed)
        {
            if (!head) return;
            float yaw = (Mathf.PerlinNoise(t * speed, 1.3f) - 0.5f) * 2f * range;
            float pitch = (Mathf.PerlinNoise(2.7f, t * speed * 0.7f) - 0.5f) * 12f;
            head.localRotation = headRest * Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
