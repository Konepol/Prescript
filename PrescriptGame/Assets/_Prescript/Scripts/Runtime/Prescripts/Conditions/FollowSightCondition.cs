using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Follow the four-legged animal until the bell. Do not lose sight of it." (P3 Tier 1)
    /// The dog roams the yard. Fall behind or lose sight of it and it stops, sits and looks back for you;
    /// stay out of sight longer than <see cref="lostSeconds"/> and it gives up and trots off (voided).
    /// Still with it at the bell carries it out.
    /// </summary>
    public class FollowSightCondition : PrescriptCondition
    {
        public Dog dog;
        public PrescriptZone marker;
        public float maxDistance = 9f;
        public float viewAngle = 55f;
        public float lostSeconds = 4f;
        [Tooltip("Out of sight (or this far behind) this long and the dog stops to look back.")]
        public float waitAfter = 0.6f;
        [Tooltip("Seconds to reach the dog before it starts to count.")]
        public float findSeconds = 25f;

        float lost, worst, elapsed;
        bool found, waiting;

        public override bool Perfect => found && worst < 0.75f;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            lost = worst = elapsed = 0f;
            found = waiting = false;
            if (marker) marker.SetHighlighted(true);
        }

        public bool InSight()
        {
            Vector3 eye = Ctx.Eye.position;
            Vector3 target = dog.transform.position + Vector3.up * 0.45f;
            Vector3 to = target - eye;
            if (to.magnitude > maxDistance) return false;
            Vector3 fwd = Ctx.Eye.forward;
            if (Vector3.Angle(new Vector3(fwd.x, 0f, fwd.z), new Vector3(to.x, 0f, to.z)) > viewAngle) return false;
            return !Physics.Linecast(eye, target, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(dog.transform);
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            bool sight = InSight();
            if (!found)
            {
                if (sight)
                {
                    found = true;
                    dog.Roam();
                }
                return ConditionStatus.Running;
            }
            lost = sight ? 0f : lost + dt;
            worst = Mathf.Max(worst, lost);
            float behind = Vector3.Distance(dog.transform.position, Ctx.PlayerPosition);
            bool fallingBehind = behind > maxDistance * 0.8f;
            if (!waiting && (lost > waitAfter || fallingBehind))
            {
                // It stops, sits, and looks back over its shoulder for you.
                waiting = true;
                dog.Sit();
                Sfx.Play(Sfx.Huff, 0.35f);
            }
            if (waiting)
            {
                Vector3 to = Ctx.PlayerPosition - dog.transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    dog.transform.rotation = Quaternion.RotateTowards(dog.transform.rotation, Quaternion.LookRotation(to), 200f * dt);
                if (sight && behind < maxDistance * 0.6f)
                {
                    waiting = false;
                    dog.Roam();
                }
            }
            if (lost > lostSeconds)
            {
                dog.WanderOff();
                FailReason = "Lost sight of the dog; it gave up waiting.";
                return ConditionStatus.Fail;
            }
            return ConditionStatus.Running;
        }

        public override ConditionStatus OnDeadline()
        {
            if (found) return ConditionStatus.Success;
            FailReason = "Never found the dog before the bell.";
            return ConditionStatus.Fail;
        }

        public override void End(bool success)
        {
            if (marker) marker.SetHighlighted(false);
        }
    }
}
