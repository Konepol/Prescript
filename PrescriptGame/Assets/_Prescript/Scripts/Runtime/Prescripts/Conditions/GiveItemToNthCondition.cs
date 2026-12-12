using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Prescript
{
    /// <summary>
    /// "Buy one loaf of bread. Give it to the third person you meet."
    /// Buy from the seller first. From then on, a person counts as met the first time they are in view and within
    /// <see cref="meetDistance"/>. Handing the loaf to the <see cref="nth"/> person met carries it out; anyone else
    /// voids it. Nothing on screen counts for the player. The seller is never counted.
    /// </summary>
    public class GiveItemToNthCondition : PrescriptCondition
    {
        public Interactable seller;
        public Person[] people = Array.Empty<Person>();
        public int nth = 3;
        public float meetDistance = 3f;
        public float viewAngle = 42f;
        public float perfectSeconds = 60f;
        public string buyPrompt = "[E] Buy one loaf";
        public string givePrompt = "[E] Give the loaf";
        public DialogueLine[] sellerLines = Array.Empty<DialogueLine>();
        public UnityEvent onBought = new UnityEvent();

        readonly List<Person> met = new List<Person>();
        bool bought;
        float elapsed;
        ConditionStatus result;

        public bool Bought => bought;
        public IReadOnlyList<Person> Met => met;
        public override bool Perfect => elapsed < perfectSeconds;

        public override Transform ThreadTarget(Transform stepTarget) => bought ? null : seller.transform;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            met.Clear();
            bought = false;
            elapsed = 0f;
            result = ConditionStatus.Running;
            seller.prompt = buyPrompt;
            seller.Available = true;
            seller.Interacted += OnBuy;
            foreach (var p in people)
            {
                p.Interactable.prompt = givePrompt;
                p.Interactable.Available = false;
                p.Interactable.Interacted += OnGive;
            }
        }

        void OnBuy(Interactable _)
        {
            if (bought) return;
            bought = true;
            seller.Available = false;
            Ctx.Arms.HoldingLoaf = true;
            Ctx.Arms.Reach();
            Sfx.Play(Sfx.Coins, 0.6f);
            Sfx.Play(Sfx.Rustle, 0.4f);
            Ctx.Manager.Say(sellerLines);
            foreach (var p in people) p.Interactable.Available = true;
            onBought.Invoke();
        }

        void OnGive(Interactable it)
        {
            if (!bought || result != ConditionStatus.Running) return;
            var person = it.GetComponent<Person>();
            if (!met.Contains(person)) met.Add(person); // within reach, so met now if not before
            foreach (var p in people) p.Interactable.Available = false;
            Ctx.Arms.HoldingLoaf = false;
            Ctx.Arms.Reach();

            bool right = met.IndexOf(person) == nth - 1;
            if (right) person.TakeLoaf(Ctx.PlayerPosition);
            else
            {
                person.DropLoaf(Ctx.PlayerPosition);
                FailReason = $"Gave it to person #{met.IndexOf(person) + 1}; the Prescript said #{nth}.";
            }
            result = right ? ConditionStatus.Success : ConditionStatus.Fail;
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            if (bought && result == ConditionStatus.Running)
            {
                foreach (var p in people)
                    if (!met.Contains(p) && p.InViewOf(Ctx.Eye, meetDistance, viewAngle))
                        met.Add(p);
            }
            return result;
        }

        public override void End(bool success)
        {
            seller.Interacted -= OnBuy;
            seller.Available = false;
            foreach (var p in people)
            {
                p.Interactable.Interacted -= OnGive;
                p.Interactable.Available = false;
            }
            Ctx.Arms.HoldingLoaf = false;
        }
    }
}
