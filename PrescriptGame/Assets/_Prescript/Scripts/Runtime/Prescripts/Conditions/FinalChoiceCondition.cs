using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// "The one who walks to your left will not see morning." (P6, Final choice)
    /// A standoff: movement locks and the view stays on Pip, who keeps talking while the deadline runs.
    /// Obey: hold Attack to raise the blade and strike (ending A). Refuse: tear the slip (ending B, handled by the manager).
    /// No choice before the deadline: "Hesitation is refusal." (ending B).
    /// On a perfect-Grace night, Pip's own slip falls out: "The one who walks to your right."
    /// </summary>
    public class FinalChoiceCondition : PrescriptCondition
    {
        public Actor pip;
        public float raiseSeconds = 1.5f;
        public float talkInterval = 3.8f;
        public DialogueLine[] talk = new DialogueLine[0];
        public string choicePrompt = "[Hold Mouse] Draw, release to strike        [Hold R] Tear the slip";

        [Header("Mirrored slip (perfect Grace only)")]
        public int graceForMirror = 5;
        [SerializeField] Transform mirroredSlip;
        public DialogueLine mirroredLine = new DialogueLine("", "[A slip falls from Pip's pouch. It reads: \"The one who walks to your right.\"]", 5f);

        readonly AttackHold hold = new AttackHold();
        float elapsed, nextTalk;
        int line;
        bool mirrored;

        public bool Mirrored => mirrored;
        public override string Prompt => elapsed > 2.5f ? choicePrompt : null;

        public override void Begin(PrescriptContext ctx)
        {
            base.Begin(ctx);
            hold.Reset();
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
            hold.Update(Ctx, raiseSeconds, dt);
            if (hold.Struck) return ConditionStatus.Success;
            return ConditionStatus.Running;
        }

        public override ConditionStatus OnDeadline()
        {
            FailReason = "Hesitation.";
            return ConditionStatus.Fail;
        }

        public override void End(bool success)
        {
            Ctx.Arms.BladeRaise = success ? 1f : 0f;
            if (!success) Ctx.Player.ResetConstraints();
        }

        public override IEnumerator Aftermath(bool success)
        {
            if (!success) yield break;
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
