using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Carry the four-legged animal to the yard gate before the bell." (P3 Tier 2)
    /// Kneel and lift the dog (it is heavy: walking slows), then reach the gate. Hurry and it squirms;
    /// keep hurrying and it wriggles free and runs (voided). Walking gently (Shift) or standing still calms it.
    /// </summary>
    public class CarryToCondition : PrescriptCondition
    {
        public Dog dog;
        public Interactable dogInteract;
        public PrescriptZone marker;
        public PrescriptZone gate;
        public string pickPrompt = "[E] Pick it up";
        public float carrySpeed = 0.55f;
        [Tooltip("Seconds of hurrying before the dog wriggles free.")]
        public float squirmSeconds = 3.5f;
        public string calmPrompt = "[Hold Shift] Walk gently";
        public float perfectSeconds = 25f;

        bool carrying, delivered, lifting, escaped;
        float elapsed, squirm, huffAt;

        public float Squirm => squirm;
        public bool Carrying => carrying;
        public override string Prompt => carrying && squirm > 0.25f ? calmPrompt : null;

        public override bool Perfect => elapsed < perfectSeconds;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            carrying = delivered = lifting = escaped = false;
            elapsed = squirm = 0f;
            dogInteract.prompt = pickPrompt;
            dogInteract.Available = true;
            dogInteract.Interacted += OnPick;
            if (marker) marker.SetHighlighted(true);
        }

        void OnPick(Interactable _)
        {
            if (carrying || lifting) return;
            StartCoroutine(Lift());
        }

        /// <summary>Down on one knee, arms under the dog, and up again with it.</summary>
        System.Collections.IEnumerator Lift()
        {
            lifting = true;
            dogInteract.Available = false;
            if (marker) marker.SetHighlighted(false);
            dog.Sit();
            dog.Pet();
            Ctx.Player.MoveLocked = true;
            Ctx.Player.HeightOffset = -0.75f;
            Ctx.Arms.Reach();
            yield return new WaitForSeconds(0.75f);
            dog.PickUp();
            Ctx.Arms.HoldingDog = true;
            Sfx.Play(Sfx.Huff, 0.4f);
            Ctx.Player.HeightOffset = 0f;
            yield return new WaitForSeconds(0.4f);
            Ctx.Player.MoveLocked = false;
            Ctx.Player.SpeedMultiplier = carrySpeed;
            carrying = true;
            lifting = false;
            gate.SetHighlighted(true);
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            if (escaped) return ConditionStatus.Fail;
            if (carrying && gate.Contains(Ctx.PlayerPosition))
            {
                delivered = true;
                return ConditionStatus.Success;
            }
            if (carrying)
            {
                bool hurrying = Ctx.Player.MoveInput.sqrMagnitude > 0.25f && !Ctx.Input.WalkSlow.IsPressed();
                squirm = Mathf.Clamp01(squirm + (hurrying ? dt / squirmSeconds : -dt * 0.5f));
                Ctx.Arms.DogSquirm = squirm;
                if (squirm > 0.3f && Time.time > huffAt)
                {
                    huffAt = Time.time + Mathf.Lerp(1.4f, 0.5f, squirm);
                    Sfx.Play(Sfx.Huff, 0.3f + 0.4f * squirm);
                }
                if (squirm >= 1f)
                {
                    // It wriggles out of your arms, lands, and bolts.
                    escaped = true;
                    FailReason = "Hurried; the dog wriggled free.";
                    return ConditionStatus.Fail;
                }
            }
            return ConditionStatus.Running;
        }

        public override void End(bool success)
        {
            dogInteract.Interacted -= OnPick;
            dogInteract.Available = false;
            if (marker) marker.SetHighlighted(false);
            gate.SetHighlighted(false);
            Ctx.Player.SpeedMultiplier = 1f;
            Ctx.Player.MoveLocked = false;
            Ctx.Player.HeightOffset = 0f;
            Ctx.Arms.DogSquirm = 0f;
            if (carrying)
            {
                Ctx.Arms.HoldingDog = false;
                dog.PutDown(Ctx.PlayerPosition + Ctx.Player.transform.forward * 0.9f);
                if (!delivered) dog.WanderOff();
            }
        }
    }
}
