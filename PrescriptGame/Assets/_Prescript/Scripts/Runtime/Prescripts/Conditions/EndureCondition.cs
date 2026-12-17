using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Cross the Thumb's street. Do not raise your hand." (P4, One-sided: endure)
    /// Past the start line the soldiers beat the Proselyte; hold forward against each blow's knockback to reach
    /// the barricade. An ATTACK prompt flashes as a temptation: holding Attack for a second raises the blade and
    /// voids it, and so does walking back past the start line. Tier 1 makes the walk backwards-only.
    /// </summary>
    public class EndureCondition : PrescriptCondition
    {
        [Tooltip("Where the beating starts. Its forward axis points down the street toward the barricade.")]
        public Transform startLine;
        public PrescriptZone goal;
        public ThumbBeaters beaters;
        [Tooltip("Tier 1: the street must be crossed walking backwards.")]
        public bool backwards;
        public float raiseSeconds = 1f;
        [Tooltip("How far back past the start line counts as turning back (knockback alone never reaches it).")]
        public float turnBackDistance = 3f;

        readonly AttackHold hold = new AttackHold();
        bool beating;
        float lastProgress, backwardProgress;

        public override bool Perfect => !hold.Touched;
        /// <summary>Walked the whole road facing where you came from, though the slip never asked it (base only).</summary>
        public override bool Loophole => !backwards && backwardProgress >= GoalProgress * 0.7f;

        public override string Prompt => beaters && beaters.Downed ? "[E] Get up" : null;


        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            hold.Reset();
            beating = false;
            lastProgress = backwardProgress = 0f;
            ctx.Arms.BladeOut = true;
            if (backwards) ctx.Player.Style = FirstPersonController.MoveStyle.BackwardOnly;
            goal.SetHighlighted(true);
        }

        float GoalProgress => Vector3.Dot(goal.transform.position - startLine.position, Flat(startLine.forward).normalized) - goal.radius;

        float Progress => Vector3.Dot(Ctx.PlayerPosition - startLine.position, Flat(startLine.forward).normalized);

        public override ConditionStatus Tick(float dt)
        {
            float progress = Progress;
            if (!beating && progress > 0f)
            {
                beating = true;
                beaters.Begin(Ctx.Player, Ctx.Fx, -startLine.forward);
                if (Ctx.Shell) Ctx.Shell.SetTemptation(true);
            }

            if (beating)
            {
                float moved = progress - lastProgress;
                bool facingBack = Vector3.Dot(Flat(Ctx.Player.transform.forward).normalized, Flat(startLine.forward).normalized) < -0.3f;
                if (moved > 0f && facingBack) backwardProgress += moved;
            }
            lastProgress = progress;

            hold.Update(Ctx, raiseSeconds, dt);
            if (hold.Struck)
            {
                FailReason = "The blade was raised.";
                return ConditionStatus.Fail;
            }
            if (beating && progress < -turnBackDistance)
            {
                FailReason = "Walked back past the start line.";
                return ConditionStatus.Fail;
            }
            // The barricade is a line across the whole street: knocked onto the pavement still counts.
            if (beating && (goal.Contains(Ctx.PlayerPosition) || progress >= GoalProgress)) return ConditionStatus.Success;
            return ConditionStatus.Running;
        }

        public override void End(bool success)
        {
            if (Ctx.Shell) Ctx.Shell.SetTemptation(false);
            Ctx.Arms.BladeRaise = 0f;
            Ctx.Player.Style = FirstPersonController.MoveStyle.Free;
            goal.SetHighlighted(false);
            if (success) beaters.LaughAndStepAside();
            else beaters.DrawAndHold();
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
