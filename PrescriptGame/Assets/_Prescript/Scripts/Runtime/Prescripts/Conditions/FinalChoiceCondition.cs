using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "The one who walks to your left will not see morning." (P6, Final choice)
    /// A standoff: movement locks and the view stays on Pip, who keeps talking while the deadline runs.
    /// Obey: raise the blade with the gauge (<see cref="BladeDraw"/>) and let go at the top to strike (ending A).
    /// Refuse: tear the slip (ending B, handled by the manager). Lower the blade all the way, or make no choice before
    /// the deadline: "Hesitation is refusal." (ending B). Left standing twenty seconds, Pip carries out their own
    /// slip: they wind up at you and the eyes close (<see cref="TakenByPip"/>).
    /// On a perfect-Grace night, Pip's own slip falls out: "The one who walks to your right."
    /// </summary>
    public class FinalChoiceCondition : PrescriptCondition
    {
        public Actor pip;
        [Tooltip("Left standing this long with the blade offered, Pip carries out their own slip.")]
        public float idleSeconds = 20f;
        public float talkInterval = 3.8f;
        public DialogueLine[] talk = new DialogueLine[0];
        public string dragPrompt = "[Hold Mouse] Drag up to raise the blade, let go at the top to strike        [Hold R] Tear the slip";

        [Header("Mirrored slip (perfect Grace only)")]
        public int graceForMirror = 5;
        [SerializeField] Transform mirroredSlip;
        public DialogueLine mirroredLine = new DialogueLine("", "[A slip falls from Pip's pouch. It reads: \"The one who walks to your right.\"]", 5f);

        readonly BladeDraw draw = new BladeDraw();
        float elapsed, nextTalk;
        int line;
        bool mirrored, abandoned;

        public bool Mirrored => mirrored;
        /// <summary>The player stood still too long and Pip struck first.</summary>
        public bool TakenByPip => abandoned;
        bool Offered => elapsed > 2.5f;
        public override DeadlineClock Clock => draw.Clock;

        public override string Prompt => Offered && draw.Progress < 0.995f ? dragPrompt : null;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            draw.Reset();
            draw.idleSeconds = idleSeconds;
            abandoned = false;
            elapsed = 0f;
            nextTalk = 1.2f;
            line = 0;
            mirrored = false;
            ctx.Arms.BladeOut = true;
            ctx.Player.MoveLocked = true;
            ctx.Player.LookTarget = pip.HeadTransform;
            pip.Face(ctx.Player.transform);
            pip.Mood(FaceMood.Sad); // Pip knows what the slip says
            if (mirroredSlip) mirroredSlip.gameObject.SetActive(false);
            if (NightRun.Instance && NightRun.Instance.Grace >= graceForMirror && mirroredSlip) StartCoroutine(DropMirroredSlip());
        }

        IEnumerator DropMirroredSlip()
        {
            yield return new WaitForSeconds(7f);
            if (Ctx == null) yield break;
            mirrored = true;
            mirroredSlip.gameObject.SetActive(true);
            Vector3 from = pip.transform.position + pip.transform.right * 0.25f + Vector3.up * 0.95f;
            Vector3 to = pip.transform.position + pip.transform.forward * 0.5f + pip.transform.right * 0.35f + Vector3.up * 0.02f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
            {
                mirroredSlip.position = Vector3.Lerp(from, to, t) + Vector3.right * Mathf.Sin(t * 9f) * 0.12f * (1f - t);
                mirroredSlip.rotation = Quaternion.Euler(Mathf.Lerp(30f, 0f, t), t * 220f, Mathf.Sin(t * 7f) * 30f * (1f - t));
                yield return null;
            }
            mirroredSlip.position = to;
            Sfx.Play(Sfx.Rustle, 0.5f);
            Ctx.Manager.Say(new[] { mirroredLine });
            nextTalk = elapsed + mirroredLine.seconds + 0.6f;
        }

        public override ConditionStatus Tick(float dt)
        {
            elapsed += dt;
            if (elapsed >= nextTalk && talk.Length > 0)
            {
                var l = talk[line % talk.Length];
                Ctx.Manager.Say(new[] { l });
                line++;
                nextTalk = elapsed + Mathf.Max(talkInterval, l.seconds + 0.6f);
            }
            draw.Update(Ctx, dt, Offered);
            draw.Present(Ctx, Offered);
            if (draw.Struck) return ConditionStatus.Success;
            if (draw.Lowered)
            {
                FailReason = "Hesitation.";
                return ConditionStatus.Fail;
            }
            if (draw.Abandoned)
            {
                FailReason = "Stood still; Pip struck first.";
                abandoned = true;
                return ConditionStatus.Fail;
            }
            return ConditionStatus.Running;
        }

        public override ConditionStatus OnDeadline()
        {
            FailReason = "Hesitation.";
            return ConditionStatus.Fail;
        }

        public override void End(bool success)
        {
            draw.Close(Ctx);
            if (!success && Ctx.Arms.Sword) Ctx.Arms.Sword.Lower();
            Ctx.Arms.BladeRaise = success ? 1f : 0f;
            if (!success) Ctx.Player.ResetConstraints();
        }

        public override IEnumerator Aftermath(bool success)
        {
            if (!success)
            {
                if (abandoned) yield return BladeDraw.TakenFromYou(Ctx, pip, Ctx.Player.transform);
                yield break;
            }
            // The blade comes down. A white flood and a thud; Pip's words stop mid-word.
            Ctx.Arms.Strike();
            Ctx.Arms.BladeRaise = 0f;
            if (Ctx.Shell) Ctx.Shell.CutOff();
            yield return new WaitForSeconds(0.18f);
            if (Ctx.Fx) StartCoroutine(Ctx.Fx.Gauze(1.6f, 0.08f, 2f));
            yield return new WaitForSeconds(0.5f);
        }
    }
}
