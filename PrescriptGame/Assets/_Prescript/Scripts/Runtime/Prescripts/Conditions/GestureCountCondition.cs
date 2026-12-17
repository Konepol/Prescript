using System;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Greet the light that cannot change, once for each day of the week." (P1)
    /// A wave counts only while the Proselyte is near one of the <see cref="targets"/> and looking at it. The first
    /// counted wave picks the target; after that, only waves at it count. Exactly <see cref="target"/> waves, then
    /// <see cref="settleSeconds"/> without another, carries it out. One too many, or walking away from the chosen
    /// target, voids it. Waving at anything else does nothing at all.
    /// </summary>
    public class GestureCountCondition : PrescriptCondition
    {
        [Serializable]
        public class GreetTarget
        {
            public Transform point;
            public float radius = 10f;
            [Tooltip("A clever literal reading rather than the intended answer.")]
            public bool loophole;
        }

        public int target = 7;
        public GreetTarget[] targets = Array.Empty<GreetTarget>();
        [Tooltip("How far off the line of sight a target may be and still be the one greeted.")]
        public float facingAngle = 22f;
        [Tooltip("Seconds without another wave after reaching the target before it counts as fulfilled.")]
        public float settleSeconds = 2f;

        int count;
        float sinceLastWave;
        bool overCount;
        GreetTarget chosen;

        public int Count => count;
        public GreetTarget Chosen => chosen;
        public override string Prompt => "[Q] Wave";
        public override bool Loophole => chosen != null && chosen.loophole;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            count = 0;
            sinceLastWave = 0f;
            overCount = false;
            chosen = null;
            Ctx.Arms.Waved += OnWaved;
        }

        bool Near(GreetTarget t)
        {
            Vector3 d = t.point.position - Ctx.PlayerPosition;
            d.y = 0f;
            return d.magnitude <= t.radius;
        }

        bool Facing(GreetTarget t) => Vector3.Angle(Ctx.Eye.forward, t.point.position - Ctx.Eye.position) <= facingAngle;

        /// <summary>The target being waved at right now, or null.</summary>
        public GreetTarget Greeted()
        {
            if (chosen != null) return Near(chosen) && Facing(chosen) ? chosen : null;
            GreetTarget best = null;
            float bestAngle = float.MaxValue;
            foreach (var t in targets)
            {
                if (!t.point || !Near(t)) continue;
                float a = Vector3.Angle(Ctx.Eye.forward, t.point.position - Ctx.Eye.position);
                if (a <= facingAngle && a < bestAngle)
                {
                    best = t;
                    bestAngle = a;
                }
            }
            return best;
        }

        void OnWaved()
        {
            var t = Greeted();
            if (t == null) return;
            chosen = t;
            count++;
            sinceLastWave = 0f;
            if (count > target) overCount = true;
        }

        public override ConditionStatus Tick(float dt)
        {
            if (overCount)
            {
                FailReason = $"{count} waves. The Prescript meant {target}.";
                return ConditionStatus.Fail;
            }
            if (chosen != null && !Near(chosen))
            {
                FailReason = "Walked away from what you were greeting.";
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
            FailReason = count == 0 ? "The deadline passed with no greeting." : $"{count} waves before the deadline. The Prescript meant {target}.";
            return ConditionStatus.Fail;
        }

        public override void End(bool success)
        {
            Ctx.Arms.Waved -= OnWaved;
        }
    }
}
