using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A scripted person for P4–P6 and the endings: placed, walked, made to follow, and posed (cower, kneel, fall,
    /// lunge, laugh, nod). Straight-line movement only: the scenes keep paths clear. They ease into a walk and slow
    /// before they arrive. A character made in Maya moves by its keyed clips (<see cref="ClipMotion"/>); a code-built
    /// one steps with the <see cref="Gait"/> and is posed by turning its torso.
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
        float followSlack, followYaw;
        bool catchingUp;
        float followSpeed, curSpeed, yawVel;
        Pose pose = Pose.Stand;
        Vector3 torsoBasePos;
        Quaternion torsoBaseRot, poseRot = Quaternion.identity;
        Vector3 posePos, shownPos;
        Quaternion shownRot = Quaternion.identity;
        float lunge, laugh, nod;
        FaceDecal faceDecal;
        float beam;
        Gait gait;
        ClipMotion motion;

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
            motion = GetComponent<ClipMotion>();
            if (!motion) gait = new Gait(transform, torso);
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
            curSpeed = yawVel = 0f;
            gait?.Reset();
            if (motion) motion.ResetMotion();
        }

        public void Place(Transform mark) => Place(mark.position, mark.eulerAngles.y);

        public void WalkTo(Vector3 point, float walkSpeed = -1f)
        {
            follow = null;
            destination = point;
            if (walkSpeed > 0f) speed = walkSpeed;
        }

        /// <summary>
        /// Keeps to an offset in the target's frame (x right, z forward), e.g. walking at the player's left, but with
        /// slack: they stay put until the target has moved more than <paramref name="slack"/> metres from their spot,
        /// then catch up. Turning on the spot never swings them round; the frame follows the target's heading only
        /// while they are catching up. A slack of zero keeps to the spot exactly (a soldier stepping in to strike).
        /// </summary>
        public void Follow(Transform target, Vector3 offset, float maxSpeed = 5f, float slack = 1.6f)
        {
            destination = null;
            follow = target;
            followOffset = offset;
            followSpeed = maxSpeed;
            followSlack = slack;
            followYaw = target.eulerAngles.y;
            catchingUp = slack <= 0f;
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
        public void Lunge()
        {
            lunge = 1f;
            if (motion) motion.Play("Lunge", 0.08f);
        }

        public void Laugh()
        {
            laugh = motion ? Mathf.Max(1.4f, motion.Length("Laugh")) : 1.4f;
            if (motion) motion.Play("Laugh");
            ShowMood();
        }
        /// <summary>A smile for a while, without the laugh's shaking (a sale, a greeting).</summary>
        public void Beam(float seconds) { beam = seconds; ShowMood(); }
        public void Nod()
        {
            nod = 1f;
            if (motion) motion.Play("Nod", 0.1f);
        }
        /// <summary>
        /// Draws the sword from the hip into both hands and winds up for a cut, slowly, and holds it there.
        /// The blade sits on the "SwordGrip" mark in the right hand (placed in the editor; move it there to adjust).
        /// </summary>
        public void WindUp()
        {
            if (motion) motion.Hold("WindUp", 0.25f);
            if (!sword) sword = FindDeep(transform, "SheathedSword");
            if (!grip) grip = FindDeep(transform, "SwordGrip");
            if (sword && grip && sword.parent != grip)
            {
                swordHome = sword.parent;
                swordPos = sword.localPosition;
                swordRot = sword.localRotation;
                StartCoroutine(TakeSword());
            }
            ShowMood();
        }

        IEnumerator TakeSword()
        {
            // The hand reaches the hilt at the hip a third of a second in; the blade leaves the sheath with it.
            yield return new WaitForSeconds(0.35f);
            if (!sword || !grip) yield break;
            sword.SetParent(grip, false);
            sword.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Sfx.Play(Sfx.Draw, 0.5f);
        }

        /// <summary>The sword back in its sheath, and standing.</summary>
        public void Sheathe()
        {
            if (sword && swordHome && sword.parent != swordHome)
            {
                sword.SetParent(swordHome, false);
                sword.SetLocalPositionAndRotation(swordPos, swordRot);
            }
            Stand();
        }

        Transform sword, grip, swordHome;
        Vector3 swordPos;
        Quaternion swordRot;

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var f = FindDeep(c, name);
                if (f) return f;
            }
            return null;
        }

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
            if (motion)
            {
                switch (p)
                {
                    case Pose.Cower: motion.Hold("Cower", 0.08f); break;
                    case Pose.Kneel: motion.Hold("Kneel"); break;
                    case Pose.Fallen: motion.Hold("Fall", 0.06f); break;
                    default: motion.Stand(); break;
                }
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
                if (catchingUp && followSlack > 0f)
                    followYaw = Mathf.MoveTowardsAngle(followYaw, follow.eulerAngles.y, 90f * dt);
                goal = follow.position + Quaternion.Euler(0f, followYaw, 0f) * followOffset;
                float dist = Vector3.Distance(Flat(goal.Value), Flat(transform.position));
                if (followSlack > 0f)
                {
                    if (!catchingUp && dist > followSlack) catchingUp = true;
                    else if (catchingUp && dist < 0.3f) catchingUp = false;
                    if (!catchingUp) goal = null;
                }
                s = Mathf.Min(followSpeed, Mathf.Max(0.6f, dist * 2.2f));
            }

            Moving = false;
            bool going = false;
            if (goal.HasValue && pose != Pose.Fallen)
            {
                Vector3 to = Flat(goal.Value) - Flat(transform.position);
                float dist = to.magnitude;
                if (dist > 0.08f)
                {
                    going = true;
                    Moving = dist > 0.25f;
                    // Ease into the walk, and slow before the mark (a follower's speed already eases with distance).
                    float rate = Mathf.Lerp(2.6f, 7f, Mathf.InverseLerp(1.4f, 4.5f, s));
                    float target = follow ? s : Mathf.Min(s, Mathf.Sqrt(2f * rate * Mathf.Max(0f, dist - 0.05f)));
                    curSpeed = Mathf.MoveTowards(curSpeed, target, rate * dt);
                    Vector3 step = to / dist * Mathf.Min(dist, Mathf.Max(curSpeed, 0.15f) * dt);
                    transform.position += step;
                    if (!face && Moving) TurnTowards(to, dt);
                }
                else if (destination.HasValue) destination = null;
            }
            if (!going) curSpeed = 0f;
            if (face)
            {
                Vector3 d = face.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f) TurnTowards(d, dt);
            }
            else if (follow && !Moving)
            {
                // Standing by: turn only to keep the player roughly in front, never to copy every turn of theirs.
                Vector3 toward = Flat(follow.position) - Flat(transform.position);
                if (toward.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, toward) > 70f) TurnTowards(toward, dt);
            }

            Animate(dt, s);
        }

        void TurnTowards(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            // Eased: the turn gathers and settles instead of swinging round at one rate.
            float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, Quaternion.LookRotation(dir).eulerAngles.y, ref yawVel, 0.16f, turnSpeed * 1.6f, dt);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void Animate(float dt, float s)
        {

            lunge = Mathf.MoveTowards(lunge, 0f, dt * 3.2f);
            float l = Mathf.Sin(lunge * Mathf.PI);
            if (laugh > 0f && (laugh = Mathf.MoveTowards(laugh, 0f, dt)) == 0f) ShowMood();
            if (beam > 0f && (beam = Mathf.MoveTowards(beam, 0f, dt)) == 0f) ShowMood();
            float shake = laugh > 0f ? Mathf.Sin(Time.time * 38f) * 2.5f * Mathf.Min(1f, laugh) : 0f;
            nod = Mathf.MoveTowards(nod, 0f, dt * 1.3f);
            if (motion) return;             // the clips pose the body
            float n = Mathf.Sin(nod * Mathf.PI);

            // The pose eases in; the step goes on top of it unsmoothed, so its rise and fall keep their snap.
            float k = 1f - Mathf.Exp(-12f * dt);
            shownPos = Vector3.Lerp(shownPos, posePos + new Vector3(0f, 0f, 0.35f * l), k);
            shownRot = Quaternion.Slerp(shownRot, poseRot * Quaternion.Euler(24f * l + 9f * n + shake, 0f, 0f), k);
            gait.Tick(dt, out var stepPos, out var stepTilt);
            torso.localPosition = torsoBasePos + shownPos + stepPos;
            torso.localRotation = torsoBaseRot * shownRot * stepTilt;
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
