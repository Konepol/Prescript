using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A scripted placeholder person for P4–P6 and the endings: placed, walked, made to follow, and posed
    /// (cower, kneel, fall, lunge, laugh, nod). Straight-line movement only: the scenes keep paths clear.
    /// </summary>
    public class Actor : MonoBehaviour
    {
        [SerializeField] Transform torso;
        public float speed = 1.4f;
        public float turnSpeed = 300f;
        [Tooltip("The face this person wears when nothing is happening to them.")]
        public FaceMood restMood = FaceMood.Neutral;

        enum Pose { Stand, Cower, Kneel, Fallen }

        Vector3? destination;
        Transform follow, face;
        Vector3 followOffset;
        float followSpeed, bob;
        Pose pose = Pose.Stand;
        Vector3 torsoBasePos;
        Quaternion torsoBaseRot, poseRot = Quaternion.identity;
        Vector3 posePos;
        float lunge, laugh, nod;
        FaceDecal faceDecal;
        float beam, stride;
        Limbs limbs;

        public bool Moving { get; private set; }
        public Transform Torso => torso;
        /// <summary>The head object, for holding the view on someone.</summary>
        public Transform HeadTransform { get; private set; }

        void Awake()
        {
            if (!torso) torso = transform.Find("Torso");
            torsoBasePos = torso.localPosition;
            torsoBaseRot = torso.localRotation;
            HeadTransform = torso.Find("Head");
            if (!HeadTransform) HeadTransform = torso;
            faceDecal = GetComponentInChildren<FaceDecal>(true);
            limbs = Limbs.Find(torso);
            if (restMood == FaceMood.Neutral && faceDecal) restMood = faceDecal.Mood; // a face built with a mood keeps it
            ShowMood();
        }

        /// <summary>Changes the face this person rests in (their pose can still override it for a while).</summary>
        public void Mood(FaceMood m)
        {
            restMood = m;
            ShowMood();
        }

        void ShowMood()
        {
            if (!faceDecal) return;
            var m = pose switch
            {
                Pose.Cower => FaceMood.Scared,
                Pose.Kneel => FaceMood.Sad,
                Pose.Fallen => FaceMood.Closed,
                _ => laugh > 0f || beam > 0f ? FaceMood.Smile : restMood,
            };
            if (faceDecal.Mood != m) faceDecal.SetMood(m);
        }

        public void Place(Vector3 position, float yaw)
        {
            StopMoving();
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        public void Place(Transform mark) => Place(mark.position, mark.eulerAngles.y);

        public void WalkTo(Vector3 point, float walkSpeed = -1f)
        {
            follow = null;
            destination = point;
            if (walkSpeed > 0f) speed = walkSpeed;
        }

        /// <summary>Keeps to an offset in the target's own frame (x right, z forward), e.g. walking at the player's left.</summary>
        public void Follow(Transform target, Vector3 offset, float maxSpeed = 5f)
        {
            destination = null;
            follow = target;
            followOffset = offset;
            followSpeed = maxSpeed;
        }

        public void StopMoving()
        {
            destination = null;
            follow = null;
            Moving = false;
        }

        public void Face(Transform target) => face = target;

        public void FacePoint(Vector3 point)
        {
            face = null;
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        }

        public void Stand() => SetPose(Pose.Stand);
        public void Cower() => SetPose(Pose.Cower);
        public void Kneel() => SetPose(Pose.Kneel);
        public void Fall() => SetPose(Pose.Fallen);
        public void Lunge() => lunge = 1f;
        public void Laugh() { laugh = 1.4f; ShowMood(); }
        /// <summary>A smile for a while, without the laugh's shaking (a sale, a greeting).</summary>
        public void Beam(float seconds) { beam = seconds; ShowMood(); }
        public void Nod() => nod = 1f;
        public void Hide() => gameObject.SetActive(false);
        public void Show() => gameObject.SetActive(true);

        void SetPose(Pose p)
        {
            pose = p;
            switch (p)
            {
                case Pose.Cower: posePos = new Vector3(0f, -0.28f, -0.1f); poseRot = Quaternion.Euler(-14f, 0f, 6f); break;
                case Pose.Kneel: posePos = new Vector3(0f, -0.55f, 0f); poseRot = Quaternion.Euler(18f, 0f, 0f); break;
                case Pose.Fallen: posePos = new Vector3(0f, 0.22f, 0.2f); poseRot = Quaternion.Euler(-88f, 0f, 12f); break;
                default: posePos = Vector3.zero; poseRot = Quaternion.identity; break;
            }
            ShowMood();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3? goal = destination;
            float s = speed;
            if (follow)
            {
                Quaternion yaw = Quaternion.Euler(0f, follow.eulerAngles.y, 0f);
                goal = follow.position + yaw * followOffset;
                float dist = Vector3.Distance(Flat(goal.Value), Flat(transform.position));
                s = Mathf.Min(followSpeed, Mathf.Max(0.6f, dist * 2.2f));
            }

            Moving = false;
            if (goal.HasValue && pose != Pose.Fallen)
            {
                Vector3 to = Flat(goal.Value) - Flat(transform.position);
                float dist = to.magnitude;
                if (dist > 0.08f)
                {
                    Moving = dist > 0.25f;
                    Vector3 step = to / dist * Mathf.Min(dist, s * dt);
                    transform.position += step;
                    if (!face && Moving) TurnTowards(to, dt);
                }
                else if (destination.HasValue) destination = null;
            }
            if (face)
            {
                Vector3 d = face.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f) TurnTowards(d, dt);
            }
            else if (follow && !Moving) TurnTowards(follow.forward, dt);

            Animate(dt, s);
        }

        void TurnTowards(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * dt);
        }

        void Animate(float dt, float s)
        {
            if (Moving) bob += dt * Mathf.Lerp(5f, 11f, Mathf.InverseLerp(1f, 4.5f, s));
            float walkBob = Moving ? Mathf.Abs(Mathf.Sin(bob)) * 0.05f : 0f;
            float sway = Moving ? Mathf.Sin(bob) * 3f : 0f;

            lunge = Mathf.MoveTowards(lunge, 0f, dt * 3.2f);
            float l = Mathf.Sin(lunge * Mathf.PI);
            if (laugh > 0f && (laugh = Mathf.MoveTowards(laugh, 0f, dt)) == 0f) ShowMood();
            if (beam > 0f && (beam = Mathf.MoveTowards(beam, 0f, dt)) == 0f) ShowMood();
            float shake = laugh > 0f ? Mathf.Sin(Time.time * 38f) * 2.5f * Mathf.Min(1f, laugh) : 0f;
            nod = Mathf.MoveTowards(nod, 0f, dt * 1.3f);
            float n = Mathf.Sin(nod * Mathf.PI);

            Vector3 pos = torsoBasePos + posePos + new Vector3(0f, walkBob, 0.35f * l);
            Quaternion rot = torsoBaseRot * poseRot * Quaternion.Euler(24f * l + 9f * n + shake, 0f, sway);
            float k = 1f - Mathf.Exp(-12f * dt);
            torso.localPosition = Vector3.Lerp(torso.localPosition, pos, k);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, rot, k);

            // Legs and arms swing with the step, wider at a run; they settle when standing.
            stride = Mathf.MoveTowards(stride, Moving && pose == Pose.Stand ? Mathf.Lerp(24f, 38f, Mathf.InverseLerp(1.4f, 4.5f, s)) : 0f, dt * 160f);
            limbs.Swing(Mathf.Sin(bob) * stride);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>Walks to a point and waits until there (for staged beats).</summary>
        public IEnumerator WalkAndWait(Vector3 point, float walkSpeed, float timeout = 20f)
        {
            WalkTo(point, walkSpeed);
            float t = 0f;
            while (destination.HasValue && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }
    }
}
