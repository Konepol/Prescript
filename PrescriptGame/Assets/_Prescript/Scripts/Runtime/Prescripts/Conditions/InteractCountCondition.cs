using UnityEngine;
using UnityEngine.Events;

namespace Prescript
{
    /// <summary>
    /// "Pet a four-legged animal five times before the bell."
    /// Each Interact on the target counts once, after a short gesture cooldown. No meter: the player counts.
    /// The deadline is the bell.
    /// </summary>
    public class InteractCountCondition : PrescriptCondition
    {
        public Interactable target;
        public int count = 5;
        public string prompt = "[E] Pet";
        public float cooldown = 0.5f;
        public float perfectSeconds = 20f;
        [Tooltip("Gold ring that marks the target while this Prescript is out.")]
        public PrescriptZone marker;
        public UnityEvent onEach = new UnityEvent();

        int done;
        float elapsed, nextAllowed;

        public int Done => done;
        public override bool Perfect => elapsed < perfectSeconds;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            done = 0;
            elapsed = 0f;
            nextAllowed = 0f;
            target.prompt = prompt;
            target.Available = true;
            target.Interacted += OnInteract;
            if (marker) marker.SetHighlighted(true);
        }

        void OnInteract(Interactable _)
        {
            if (Time.time < nextAllowed || done >= count) return;
            nextAllowed = Time.time + cooldown;
            done++;
            Ctx.Arms.Reach();
            onEach.Invoke();
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            return done >= count ? ConditionStatus.Success : ConditionStatus.Running;
        }

        public override ConditionStatus OnDeadline()
        {
            FailReason = $"The bell rang after {done} of {count}.";
            return ConditionStatus.Fail;
        }

        public override void End(bool success)
        {
            target.Interacted -= OnInteract;
            target.Available = false;
            if (marker) marker.SetHighlighted(false);
        }
    }
}
