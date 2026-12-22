using System;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Buy one loaf. Eat it before the one who sold it, in silence." (P2 Tier 2)
    /// Stand still facing the baker while he talks, for <see cref="eatSeconds"/>. Walking away, turning away,
    /// or making a sound (wave, interact) voids it.
    /// </summary>
    public class EatBeforeCondition : BuyLoafCondition
    {
        public Transform face;
        public float eatSeconds = 20f;
        public float maxDistance = 3.5f;
        public float maxAngle = 40f;
        public float graceSeconds = 1f;
        public DialogueLine[] chatter = Array.Empty<DialogueLine>();
        public float chatterInterval = 4f;
        [SerializeField] Transform loafInHand;

        float eaten, away, nextChat;
        int chat;
        Vector3 loafScale;

        public override bool Perfect => away <= 0.01f;
        public override string Prompt => bought ? "" : null;

        protected override void OnBought()
        {
            eaten = 0f;
            nextChat = elapsed + 9f;
            chat = 0;
            if (loafInHand) loafScale = loafInHand.localScale;
        }

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            eaten = away = 0f;
            Ctx.Arms.Waved += OnSound;
        }

        void OnSound() => away += 10f;

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            if (!bought) return ConditionStatus.Running;

            Vector3 to = face.position - Ctx.Eye.position;
            float dist = new Vector3(to.x, 0f, to.z).magnitude;
            Vector3 fwd = Ctx.Eye.forward;
            float angle = Vector3.Angle(new Vector3(fwd.x, 0f, fwd.z), new Vector3(to.x, 0f, to.z));
            bool still = Ctx.Player.NormalizedSpeed < 0.08f;
            bool facing = dist <= maxDistance && angle <= maxAngle;
            if (still && facing)
            {
                eaten += dt;
                away = Mathf.Max(0f, away - dt * 0.5f);
            }
            else away += dt;
            if (Ctx.Input.Interact.WasPressedThisFrame()) away += 10f;

            if (loafInHand) loafInHand.localScale = loafScale * Mathf.Lerp(1f, 0.15f, eaten / eatSeconds);
            Ctx.Arms.LoafLeft = Mathf.Lerp(1f, 0.15f, eaten / eatSeconds);
            Ctx.Arms.Eating = still && facing;
            if (elapsed >= nextChat && chatter.Length > 0)
            {
                Ctx.Manager.Say(new[] { chatter[chat % chatter.Length] });
                chat++;
                nextChat = elapsed + chatterInterval;
            }
            if (away > graceSeconds)
            {
                FailReason = "Broke the silence or walked away while eating.";
                return ConditionStatus.Fail;
            }
            return eaten >= eatSeconds ? ConditionStatus.Success : ConditionStatus.Running;
        }

        public override void End(bool success)
        {
            base.End(success);
            Ctx.Arms.Waved -= OnSound;
            Ctx.Arms.Eating = false;
            Ctx.Arms.LoafLeft = 1f;
            if (loafInHand && loafScale != Vector3.zero) loafInHand.localScale = loafScale;
        }
    }
}
