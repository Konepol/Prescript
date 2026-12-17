using System;
using UnityEngine;
using UnityEngine.Events;

namespace Prescript
{
    /// <summary>
    /// "Buy bread from the one who rises before the sun. Give it to the one whose hands are emptiest." (P2)
    /// Buy from the seller, then hand the loaf to someone. The intended receiver carries it out; so does the
    /// loophole receiver (the stray dog: it has no hands at all). Anyone else lets it fall into a puddle.
    /// </summary>
    public class GiveItemToCondition : PrescriptCondition
    {
        public Interactable seller;
        [Tooltip("Everyone the loaf can be handed to, right or wrong.")]
        public Person[] people = Array.Empty<Person>();
        [Tooltip("The intended answer.")]
        public Person rightPerson;
        [Tooltip("A clever literal reading that also counts (the dog has no hands at all).")]
        public Interactable loopholeReceiver;
        public Dog loopholeDog;
        public float perfectSeconds = 75f;
        public string buyPrompt = "[E] Buy one loaf";
        public string givePrompt = "[Hold E] Hold out the loaf";
        [Tooltip("How long the loaf must be held out before they take it.")]
        public float offerSeconds = 1.2f;
        public DialogueLine[] sellerLines = Array.Empty<DialogueLine>();
        public UnityEvent onBought = new UnityEvent();

        bool bought, loophole;
        float elapsed;
        ConditionStatus result;
        string loopholePrompt;

        public bool Bought => bought;
        public override bool Perfect => elapsed < perfectSeconds;
        public override bool Loophole => loophole;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            bought = loophole = false;
            elapsed = 0f;
            result = ConditionStatus.Running;
            seller.prompt = buyPrompt;
            seller.Available = true;
            seller.Interacted += OnBuy;
            foreach (var p in people)
            {
                p.Interactable.prompt = givePrompt;
                p.Interactable.Available = false;
                p.Interactable.holdSeconds = offerSeconds;
                p.Interactable.Interacted += OnGive;
                p.Interactable.HoldBegan += OnOffer;
                p.Interactable.HoldCancelled += OnWithdraw;
            }
            if (loopholeReceiver)
            {
                loopholePrompt = loopholeReceiver.prompt;
                loopholeReceiver.Available = false;
                loopholeReceiver.Interacted += OnGiveLoophole;
                loopholeReceiver.HoldBegan += OnOffer;
                loopholeReceiver.HoldCancelled += OnWithdraw;
            }
        }

        /// <summary>The loaf is held out: they stop and turn to it.</summary>
        void OnOffer(Interactable it)
        {
            if (!bought || result != ConditionStatus.Running) return;
            Ctx.Arms.Offering = true;
            var w = it.GetComponent<Walker>();
            if (w) w.Halt();
            var person = it.GetComponent<Person>();
            if (person) person.FaceTowards(Ctx.PlayerPosition);
            if (loopholeDog && it == loopholeReceiver) loopholeDog.Sit();
        }

        /// <summary>Let go too soon: the loaf is pulled back and they carry on.</summary>
        void OnWithdraw(Interactable it)
        {
            Ctx.Arms.Offering = false;
            var w = it.GetComponent<Walker>();
            if (w) w.Resume();
        }

        void OnBuy(Interactable _)
        {
            if (bought) return;
            bought = true;
            seller.Available = false;
            HandedOverBy(seller);
            Ctx.Arms.HoldingLoaf = true;
            Ctx.Arms.Reach();
            Sfx.Play(Sfx.Coins, 0.6f);
            Sfx.Play(Sfx.Rustle, 0.4f);
            Ctx.Manager.Say(sellerLines);
            foreach (var p in people) p.Interactable.Available = true;
            if (loopholeReceiver)
            {
                loopholeReceiver.prompt = givePrompt;
                loopholeReceiver.holdSeconds = offerSeconds;
                loopholeReceiver.Available = true;
            }
            onBought.Invoke();
        }

        void HandOver()
        {
            foreach (var p in people) p.Interactable.Available = false;
            if (loopholeReceiver) loopholeReceiver.Available = false;
            Ctx.Arms.Offering = false;
            Ctx.Arms.HoldingLoaf = false;
            Ctx.Arms.Reach();
        }

        void OnGive(Interactable it)
        {
            if (!bought || result != ConditionStatus.Running) return;
            HandOver();
            var person = it.GetComponent<Person>();
            if (person == rightPerson)
            {
                person.TakeLoaf(Ctx.PlayerPosition);
                result = ConditionStatus.Success;
            }
            else
            {
                person.DropLoaf(Ctx.PlayerPosition);
                FailReason = $"Gave it to {person.name}; their hands were not the emptiest.";
                result = ConditionStatus.Fail;
            }
        }

        void OnGiveLoophole(Interactable _)
        {
            if (!bought || result != ConditionStatus.Running) return;
            HandOver();
            if (loopholeDog) loopholeDog.Pet();
            loophole = true;
            result = ConditionStatus.Success;
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            return result;
        }

        public override void End(bool success)
        {
            seller.Interacted -= OnBuy;
            seller.Available = false;
            foreach (var p in people)
            {
                p.Interactable.Interacted -= OnGive;
                p.Interactable.HoldBegan -= OnOffer;
                p.Interactable.HoldCancelled -= OnWithdraw;
                p.Interactable.holdSeconds = 0f;
                p.Interactable.Available = false;
            }
            if (loopholeReceiver)
            {
                loopholeReceiver.Interacted -= OnGiveLoophole;
                loopholeReceiver.HoldBegan -= OnOffer;
                loopholeReceiver.HoldCancelled -= OnWithdraw;
                loopholeReceiver.holdSeconds = 0f;
                loopholeReceiver.Available = false;
                loopholeReceiver.prompt = loopholePrompt;
            }
            Ctx.Arms.HoldingLoaf = false;
            Ctx.Arms.Offering = false;
        }
    }
}
