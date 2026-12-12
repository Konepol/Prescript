using System;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Buy one loaf. Do not let it touch the sunlight." (P2 Tier 1)
    /// Carry it to the scrapyard gate through the shade of buildings and awnings. More than
    /// <see cref="sunTolerance"/> seconds at a stretch in direct sun voids it.
    /// </summary>
    public class ShadeCarryCondition : BuyLoafCondition
    {
        public PrescriptZone destination;
        public Light sun;
        public float sunTolerance = 2f;
        public float perfectSeconds = 60f;
        [Tooltip("Height of the loaf above the feet when carried.")]
        public float loafHeight = 1.2f;

        float inSun, worstSun;

        public float InSun => inSun;
        public override bool Perfect => elapsed < perfectSeconds && worstSun < 0.5f;
        public override Transform ThreadTarget(Transform stepTarget) => bought ? destination.transform : seller.transform;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            inSun = worstSun = 0f;
        }

        protected override void OnBought() => destination.SetHighlighted(true);

        /// <summary>True when nothing stands between the loaf and the sun.</summary>
        public bool Sunlit(Vector3 point)
        {
            if (!sun || !sun.enabled || sun.intensity < 0.3f) return false;
            return !Physics.Raycast(point, -sun.transform.forward, 300f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            if (!bought) return ConditionStatus.Running;
            Vector3 loaf = Ctx.PlayerPosition + Vector3.up * loafHeight + Ctx.Player.transform.forward * 0.45f;
            inSun = Sunlit(loaf) ? inSun + dt : 0f;
            worstSun = Mathf.Max(worstSun, inSun);
            if (inSun > sunTolerance)
            {
                FailReason = "The loaf was in the sun.";
                return ConditionStatus.Fail;
            }
            return destination.Contains(Ctx.PlayerPosition) ? ConditionStatus.Success : ConditionStatus.Running;
        }

        public override void End(bool success)
        {
            base.End(success);
            destination.SetHighlighted(false);
        }
    }
}
