using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Wave seven times at the three-way intersection."
    /// Waves only count inside the zone. Exactly <see cref="target"/> waves, then hold still for
    /// <see cref="settleSeconds"/> to fulfil it. One wave too many, or leaving the spot after the first wave, fails.
    /// </summary>
    public class GestureCountCondition : PrescriptCondition
    {
        public int target = 7;
        public PrescriptZone zone;
        [Tooltip("Seconds without another wave after reaching the target before it counts as fulfilled.")]
        public float settleSeconds = 2f;

        int count;
        float sinceLastWave;
        bool overCount;

        public int Count => count;
        public override string Progress => $"Waves: {count}/{target}";
        public override string Prompt => zone.Contains(Ctx.PlayerPosition) ? "[Q] Wave" : null;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            count = 0;
            sinceLastWave = 0f;
            overCount = false;
            zone.SetHighlighted(true);
            Ctx.Arms.Waved += OnWaved;
        }

        void OnWaved()
        {
            if (!zone.Contains(Ctx.PlayerPosition)) return;
            count++;
            sinceLastWave = 0f;
            if (count > target) overCount = true;
        }

        public override ConditionStatus Tick(float dt)
        {
            if (overCount)
            {
                FailReason = $"{count} waves. The Prescript said {target}.";
                return ConditionStatus.Fail;
            }
            if (count > 0 && !zone.Contains(Ctx.PlayerPosition))
            {
                FailReason = "You left the spot.";
                return ConditionStatus.Fail;
            }
            if (count == target)
            {
                sinceLastWave += dt;
                if (sinceLastWave >= settleSeconds) return ConditionStatus.Success;
            }
            return ConditionStatus.Running;
        }

        public override ConditionStatus OnDeadline()
        {
            FailReason = count == 0 ? "The deadline passed." : $"{count} waves before the deadline. The Prescript said {target}.";
            return ConditionStatus.Fail;
        }

        public override void End(bool success)
        {
            Ctx.Arms.Waved -= OnWaved;
            zone.SetHighlighted(false);
        }
    }
}
