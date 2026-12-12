using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "Carry the four-legged animal to the yard gate before the bell." (P3 Tier 2)
    /// Pick the dog up (it is heavy: walking slows), then reach the gate.
    /// </summary>
    public class CarryToCondition : PrescriptCondition
    {
        public Dog dog;
        public Interactable dogInteract;
        public PrescriptZone marker;
        public PrescriptZone gate;
        public string pickPrompt = "[E] Pick it up";
        public float carrySpeed = 0.55f;
        public float perfectSeconds = 25f;

        bool carrying, delivered;
        float elapsed;

        public override bool Perfect => elapsed < perfectSeconds;
        public override Transform ThreadTarget(Transform stepTarget) => carrying ? gate.transform : dog.transform;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            carrying = delivered = false;
            elapsed = 0f;
            dogInteract.prompt = pickPrompt;
            dogInteract.Available = true;
            dogInteract.Interacted += OnPick;
            if (marker) marker.SetHighlighted(true);
        }

        void OnPick(Interactable _)
        {
            if (carrying) return;
            carrying = true;
            dogInteract.Available = false;
            if (marker) marker.SetHighlighted(false);
            dog.Pet();
            dog.PickUp();
            Ctx.Arms.HoldingDog = true;
            Ctx.Player.SpeedMultiplier = carrySpeed;
            gate.SetHighlighted(true);
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            if (carrying && gate.Contains(Ctx.PlayerPosition))
            {
                delivered = true;
                return ConditionStatus.Success;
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
            if (carrying)
            {
                Ctx.Arms.HoldingDog = false;
                dog.PutDown(Ctx.PlayerPosition + Ctx.Player.transform.forward * 0.9f);
                if (!delivered) dog.WanderOff();
            }
        }
    }
}
