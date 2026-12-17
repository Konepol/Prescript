using System;
using UnityEngine;

namespace Prescript
{
    /// <summary>Shared buying from the baker, for the P2 replacements.</summary>
    public abstract class BuyLoafCondition : PrescriptCondition
    {
        public Interactable seller;
        public string buyPrompt = "[E] Buy one loaf";
        public DialogueLine[] sellerLines = Array.Empty<DialogueLine>();

        protected bool bought;
        protected float elapsed;

        public bool Bought => bought;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            bought = false;
            elapsed = 0f;
            seller.prompt = buyPrompt;
            seller.Available = true;
            seller.Interacted += OnBuy;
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
            OnBought();
        }

        protected virtual void OnBought() { }

        public override void End(bool success)
        {
            seller.Interacted -= OnBuy;
            seller.Available = false;
            Ctx.Arms.HoldingLoaf = false;
        }
    }
}
