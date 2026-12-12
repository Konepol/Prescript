using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Kneel before the Thumb's banner until the bell. Do not raise your head." (P4 Tier 2)
    /// Stepping onto the marked spot kneels the Proselyte with the view held on the ground while the soldiers
    /// strike. Moving, looking up or raising the blade voids it. Kneeling when the bell rings carries it out.
    /// </summary>
    public class KneelCondition : PrescriptCondition
    {
        public PrescriptZone spot;
        public Transform banner;
        public ThumbBeaters beaters;
        public float raiseSeconds = 1f;
        public float kneelPitch = 62f;
        public float kneelDrop = -0.8f;
        [Tooltip("Seconds of movement input while kneeling that count as getting up.")]
        public float riseSeconds = 0.3f;
        [Tooltip("Degrees of upward look that count as raising the head.")]
        public float headRaiseDegrees = 22f;

        readonly AttackHold hold = new AttackHold();
        bool kneeling;
        float rising, lookUp, elapsed, kneltAt;

        public bool Kneeling => kneeling;
        public override bool Perfect => !hold.Touched && kneltAt < 25f;
        public override Transform ThreadTarget(Transform stepTarget) => kneeling ? null : spot.transform;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            hold.Reset();
            kneeling = false;
            rising = lookUp = elapsed = 0f;
            kneltAt = 999f;
            ctx.Arms.BladeOut = true;
            spot.SetHighlighted(true);
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            if (!kneeling && spot.Contains(Ctx.PlayerPosition)) StartKneeling();

            if (hold.Update(Ctx, raiseSeconds, dt) >= 1f)
            {
                FailReason = "The blade was raised.";
                return ConditionStatus.Fail;
            }
            if (!kneeling) return ConditionStatus.Running;

            Vector2 move = Ctx.Input.Move.ReadValue<Vector2>();
            rising = move.sqrMagnitude > 0.12f ? rising + dt : Mathf.MoveTowards(rising, 0f, dt);
            if (rising >= riseSeconds)
            {
                FailReason = "Got up while kneeling.";
                return ConditionStatus.Fail;
            }
            float up = Ctx.Input.LookMouse.ReadValue<Vector2>().y * Ctx.Player.mouseSensitivity
                       + Ctx.Input.LookStick.ReadValue<Vector2>().y * Ctx.Player.stickDegreesPerSecond * dt;
            lookUp = Mathf.Max(0f, lookUp + Mathf.Max(0f, up) - dt * 10f);
            if (lookUp >= headRaiseDegrees)
            {
                FailReason = "Raised the head.";
                return ConditionStatus.Fail;
            }
            return ConditionStatus.Running;
        }

        void StartKneeling()
        {
            kneeling = true;
            kneltAt = elapsed;
            spot.SetHighlighted(false);
            Vector3 toBanner = banner.position - Ctx.PlayerPosition;
            toBanner.y = 0f;
            float yaw = Quaternion.LookRotation(toBanner).eulerAngles.y;
            Ctx.Player.Teleport(Ctx.PlayerPosition, yaw);
            Ctx.Player.MoveLocked = true;
            Ctx.Player.LookLocked = true;
            Ctx.Player.PitchHold = kneelPitch;
            Ctx.Player.HeightOffset = kneelDrop;
            Sfx.Play(Sfx.Footstep, 0.8f);
            beaters.Begin(Ctx.Player, Ctx.Fx, -toBanner, 0.15f);
        }

        /// <summary>The bell: kneeling through it is the order carried out.</summary>
        public override ConditionStatus OnDeadline()
        {
            if (kneeling) return ConditionStatus.Success;
            FailReason = "The bell rang before kneeling.";
            return ConditionStatus.Fail;
        }

        public override void End(bool success)
        {
            Ctx.Arms.BladeRaise = 0f;
            Ctx.Player.ResetConstraints();
            spot.SetHighlighted(false);
            if (success) beaters.LaughAndStepAside();
            else beaters.DrawAndHold();
        }
    }
}
