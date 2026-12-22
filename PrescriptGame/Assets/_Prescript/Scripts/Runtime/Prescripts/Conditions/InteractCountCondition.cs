using UnityEngine;
using UnityEngine.Events;

namespace Prescript
{
    /// <summary>
    /// "Find the one who guards nothing. Touch it once more than it has legs, before the bell." (P3)
    /// The first Interact kneels the Proselyte down beside the dog; each Interact after that is one pet.
    /// The dog only waits so long: a pause longer than <see cref="patience"/>, or standing up partway, and it gets up
    /// and leaves (voided). No meter: the player counts. A loophole target (the rusted dog statue at the gate) is
    /// counted on its own and also carries it out. The deadline is the bell.
    /// </summary>
    public class InteractCountCondition : PrescriptCondition
    {
        public Interactable target;
        public int count = 5;
        public string prompt = "[E] Pet";
        public string kneelPrompt = "[E] Kneel by the dog";
        [Tooltip("Seconds the dog waits between pets before it gets up and leaves.")]
        public float patience = 2.6f;
        [Tooltip("The dog itself, so it can sit while petted and leave when ignored.")]
        public Dog dog;
        public float kneelHeight = -0.75f;
        [Tooltip("A clever literal reading that also counts, touched the same number of times.")]
        public Interactable loopholeTarget;
        public string loopholePrompt = "[E] Touch";
        public float cooldown = 0.5f;
        public float perfectSeconds = 30f;
        [Tooltip("Optional gold ring that marks the target. Riddles leave it off.")]
        public PrescriptZone marker;
        public UnityEvent onEach = new UnityEvent();

        int done, doneLoophole;
        float elapsed, nextAllowed, sinceLast;
        bool kneeling, dogLeft;

        public bool Kneeling => kneeling;

        public int Done => done;
        public int DoneLoophole => doneLoophole;
        public override bool Perfect => elapsed < perfectSeconds;
        public override bool Loophole => doneLoophole >= count && done < count;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            done = doneLoophole = 0;
            elapsed = 0f;
            nextAllowed = 0f;
            kneeling = dogLeft = false;
            target.prompt = kneelPrompt;
            target.Available = true;
            target.Interacted += OnInteract;
            if (loopholeTarget)
            {
                loopholeTarget.prompt = loopholePrompt;
                loopholeTarget.Available = true;
                loopholeTarget.Interacted += OnInteractLoophole;
            }
            if (marker) marker.SetHighlighted(true);
        }

        void OnInteract(Interactable _)
        {
            if (Time.time < nextAllowed || done >= count || dogLeft) return;
            nextAllowed = Time.time + cooldown;
            if (!kneeling)
            {
                Kneel(true);
                return;
            }
            done++;
            sinceLast = 0f;
            Ctx.Arms.Reach();
            Ctx.Arms.Pet();
            onEach.Invoke();
        }

        void Kneel(bool down)
        {
            kneeling = down;
            sinceLast = 0f;
            Ctx.Player.MoveLocked = down;
            Ctx.Player.HeightOffset = down ? kneelHeight : 0f;
            Ctx.Arms.Kneel(down);
            target.prompt = down ? prompt : kneelPrompt;
            if (down)
            {
                Sfx.Play(Sfx.Rustle, 0.25f);
                if (dog) dog.Sit();
            }
        }

        void OnInteractLoophole(Interactable _)
        {
            if (Time.time < nextAllowed || doneLoophole >= count) return;
            nextAllowed = Time.time + cooldown;
            doneLoophole++;
            Ctx.Arms.Reach();
            Sfx.Play(Sfx.Rustle, 0.15f);
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            if (done >= count || doneLoophole >= count) return ConditionStatus.Success;
            if (kneeling)
            {
                sinceLast += dt;
                // Pushing to move stands you up: letting go of the dog.
                bool stand = Ctx.Input.Move.ReadValue<Vector2>().sqrMagnitude > 0.25f;
                if (sinceLast > patience || stand)
                {
                    Kneel(false);
                    if (done > 0 || sinceLast > patience)
                    {
                        // It waited, and you stopped. It gets up and goes.
                        dogLeft = true;
                        if (dog) dog.WanderOff();
                        target.Available = false;
                        FailReason = stand ? $"Stood up after {done} pets; the dog left." : $"Stopped after {done} pets; the dog left.";
                        return ConditionStatus.Fail;
                    }
                }
            }
            return ConditionStatus.Running;
        }

        public override ConditionStatus OnDeadline()
        {
            FailReason = $"The bell rang after {Mathf.Max(done, doneLoophole)} of {count}.";
            return ConditionStatus.Fail;
        }

        public override void End(bool success)
        {
            if (kneeling) Kneel(false);
            target.Interacted -= OnInteract;
            target.Available = false;
            if (loopholeTarget)
            {
                loopholeTarget.Interacted -= OnInteractLoophole;
                loopholeTarget.Available = false;
            }
            if (marker) marker.SetHighlighted(false);
        }
    }
}
