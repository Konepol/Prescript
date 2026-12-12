using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Follow the four-legged animal until the bell. Do not lose sight of it." (P3 Tier 1)
    /// The dog roams the yard. Stay within range with it in view; out of sight longer than
    /// <see cref="lostSeconds"/> voids it. Still with it at the bell carries it out.
    /// </summary>
    public class FollowSightCondition : PrescriptCondition
    {
        public Dog dog;
        public PrescriptZone marker;
        public float maxDistance = 9f;
        public float viewAngle = 55f;
        public float lostSeconds = 2.5f;
        [Tooltip("Seconds to reach the dog before it starts to count.")]
        public float findSeconds = 25f;

        float lost, worst, elapsed;
        bool found;

        public override bool Perfect => found && worst < 0.75f;
        public override Transform ThreadTarget(Transform stepTarget) => dog.transform;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            lost = worst = elapsed = 0f;
            found = false;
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
            if (lost > lostSeconds)
            {
                FailReason = "Lost sight of the dog.";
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
