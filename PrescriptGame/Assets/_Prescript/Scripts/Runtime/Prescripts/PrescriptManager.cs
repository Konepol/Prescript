using System;
using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Walks the night's ordered slots: Idle → (Approach) → (Arrival) → Delivering → Active → Resolved, once per Prescript.
    /// The gold thread is hidden by default: it appears only when the player is lost, and leads to the area, never the answer.
    /// Picks each slot's variant by the run's void count, so a voided Prescript swaps the next slip, not the current one.
    /// Tearing (P4–P6), the third void and the final choice hand the night to the <see cref="EndingDirector"/>.
    /// The weather follows the results: a clean night stays dry until the rain slot; every void makes it worse.
    /// </summary>
    public class PrescriptManager : MonoBehaviour
    {
        public enum Phase { Idle, Intro, Approach, Arrival, Delivering, Active, Resolved, Ending, Done }
        enum Outcome { Success, Fail, Torn }

        public PrescriptSlot[] slots = Array.Empty<PrescriptSlot>();
        public DialogueLine[] introLines = Array.Empty<DialogueLine>();

        [SerializeField] NightRun run;
        [SerializeField] FirstPersonController player;
        [SerializeField] ViewArms arms;
        [SerializeField] SlipUI slip;
        [SerializeField] ShellUI shell;
        [SerializeField] GoldThread thread;
        [SerializeField] BlindfoldVision blindfold;
        [SerializeField] Weather weather;
        [SerializeField] TimeOfDay timeOfDay;
        [SerializeField] PlayerInteractor interactor;
        [SerializeField] ScreenFx fx;
        [SerializeField] EndingDirector endings;

        [Tooltip("Index of the slot where the rain starts even on a clean night (4 = P5).")]
        public int rainStartsAtSlot = 4;

        /// <summary>
        /// For showing the game: the night starts at this slot (the menu's skip keys), with no intro; the guide leads
        /// the player there. -1 plays the whole night.
        /// </summary>
        public static int StartAtSlot = -1;
        [Tooltip("The fail count that makes the Proselyte the hunted.")]
        public int huntedAtFails = 3;

        public float resolveHoldSeconds = 3.5f;
        [Header("Lost guide")]
        [Tooltip("Seconds outside the current area without getting closer before the thread appears.")]
        public float lostAfterSeconds = 14f;
        [Tooltip("The guide also shows, without waiting, once the player is this many metres beyond the area's edge.")]
        public float farAfterMeters = 25f;
        [Tooltip("The ring the guide ends at is never wider than this; reaching the area still counts at its full size.")]
        public float ringRadius = 2.5f;
        [Tooltip("Getting this much closer to the area counts as progress.")]
        public float progressStep = 2f;
        [Tooltip("Controls hint shown at the start of the night, until the first prompt replaces it.")]
        public string controlsHint = "[WASD] Move   [Mouse] Look   [Shift] Walk slowly   [Tab] Reread the slip   [F] Ask Celine";
        [Header("Celine's remarks")]
        [Tooltip("After a perfect Prescript, by Grace so far (1, 2, 3...). Warmer as the promotion draws closer.")]
        public string[] warmRemarks = new string[0];
        [Tooltip("Carried out, but not perfectly.")]
        public string plainRemark = "";
        [Tooltip("Carried out after paging her for a reading.")]
        public string askedRemark = "";
        [Tooltip("After a void, by voids so far (1, 2...).")]
        public string[] voidRemarks = new string[0];

        [Header("Asking Celine")]
        [Tooltip("Seconds between the page and her reply.")]
        public float askReplySeconds = 1.3f;
        [Tooltip("This far into a Prescript, the prompt offers to ask her.")]
        public float askOfferSeconds = 22f;
        public string askPrompt = "[F] Ask Celine what it means";
        public float controlsHintSeconds = 14f;

        public Phase CurrentPhase { get; private set; } = Phase.Idle;
        public PrescriptStep Current { get; private set; }
        public int SlotIndex { get; private set; }
        public float TimeRemaining { get; private set; }
        float heldAt = -1f;
        /// <summary>For tests: how the last Prescript ended ("Success", "Fail", "Torn").</summary>
        public string LastOutcome { get; private set; } = "";
        /// <summary>For tests: was the last Prescript carried out through its loophole.</summary>
        public bool LastLoophole { get; private set; }
        /// <summary>Did the player page Celine during the current (or last) Prescript. It costs that Prescript's Grace.</summary>
        public bool AskedCeline { get; private set; }

        public event Action<PrescriptStep> StepStarted;
        public event Action<PrescriptStep, bool> StepResolved;

        float nightClock;
        Outcome outcome;

        Transform guideArea;
        float guideRadius, guideBest, guideStuck;
        bool guideShown;

        /// <summary>For tests: is the lost-guide thread showing now.</summary>
        bool guideReached;
        public bool GuideShown => guideShown;

        /// <summary>Points the lost guide at an area. The thread stays hidden until the player is lost.</summary>
        void SetGuide(Transform area, float radius)
        {
            if (area == guideArea) return;
            guideArea = area;
            guideRadius = radius;
            guideBest = float.MaxValue;
            guideStuck = 0f;
            guideShown = false;
            guideReached = false;
            thread.Clear();
        }

        void ClearGuide()
        {
            guideArea = null;
            guideShown = false;
            thread.Clear();
        }

        void TickGuide(float dt)
        {
            if (!guideArea)
            {
                if (guideShown) ClearGuide();
                return;
            }
            float d = Flat(guideArea.position - player.transform.position).magnitude;
            if (d <= guideRadius)
            {
                // In the area: the riddle is the navigation from here, for the rest of this Prescript. (Thumb street
                // is crossed end to end; the guide must not call the player back to where they came in.)
                guideReached = true;
                guideBest = d;
                guideStuck = 0f;
                if (guideShown)
                {
                    guideShown = false;
                    thread.Clear();
                }
                return;
            }
            // Only while carrying a Prescript out does reaching the area switch the guide off for good (Thumb street is
            // crossed end to end); looking for the next slip, it comes back if the player wanders far away again.
            if (guideReached && CurrentPhase == Phase.Active) return;
            if (d < guideBest - progressStep)
            {
                guideBest = d;
                if (!guideShown) guideStuck = 0f;
            }
            else guideStuck += dt;
            if (!guideShown && (guideStuck >= lostAfterSeconds || d > guideRadius + farAfterMeters))
            {
                guideShown = true;
                thread.SetTarget(guideArea, Mathf.Min(guideRadius, ringRadius));
            }
        }

        void OnEnable() => run.StateChanged += OnRunState;
        void OnDisable() => run.StateChanged -= OnRunState;

        void OnRunState(RunState s)
        {
            if (s == RunState.Playing && CurrentPhase == Phase.Idle) StartCoroutine(RunNight());
        }

        IEnumerator RunNight()
        {
            CurrentPhase = Phase.Intro;
            nightClock = 0f;
            StartCoroutine(ControlsHint());
            if (blindfold) blindfold.FadeTo(1f, 1.5f);
            yield return new WaitForSeconds(0.6f);
            int first = Mathf.Clamp(StartAtSlot, 0, slots.Length - 1);
            bool skipped = StartAtSlot > 0;
            StartAtSlot = -1;
            // Skipping ahead, the player starts where the night starts and the guide leads them to that Prescript.
            if (!skipped) yield return shell.PlayLines(introLines);

            for (SlotIndex = first; SlotIndex < slots.Length; SlotIndex++)
            {
                var slot = slots[SlotIndex];
                var step = slot.Pick(run.FailCount);
                if (timeOfDay) timeOfDay.GoTo(slot.phase);
                if (weather && SlotIndex >= rainStartsAtSlot) weather.AtLeast(1);
                if (step == null) continue;

                yield return Approach(step);
                yield return RunStep(step);
                if (run.State == RunState.Ended) yield break;

                if (outcome == Outcome.Torn)
                {
                    switch (step.tearOutcome)
                    {
                        case PrescriptStep.TearOutcome.Hunted:
                            yield return Ending(endings.Severed(EndingDirector.Cause.TornAtPunish));
                            yield break;
                        case PrescriptStep.TearOutcome.Refusal:
                            yield return Ending(endings.Severed(EndingDirector.Cause.Refused));
                            yield break;
                    }
                }
                if (run.FailCount >= huntedAtFails && !step.isFinal)
                {
                    yield return Ending(endings.Severed(EndingDirector.Cause.Hunted));
                    yield break;
                }
                if (step.isFinal && outcome != Outcome.Success && step.condition is FinalChoiceCondition fc && fc.TakenByPip)
                {
                    // Pip carried out their own slip; the eyes have closed. No chase: the night is over.
                    run.EndRun("SEVERED", "");
                    yield break;
                }
                if (step.isFinal)
                {
                    yield return Ending(outcome == Outcome.Success
                        ? endings.Grace()
                        : endings.Severed(EndingDirector.Cause.Hesitated));
                    yield break;
                }
            }

            CurrentPhase = Phase.Done;
            run.EndRun("THE NIGHT ENDS", "");
        }

        IEnumerator Ending(IEnumerator ending)
        {
            CurrentPhase = Phase.Ending;
            Current = null;
            shell.SetPrompt(null);
            yield return ending;
            CurrentPhase = Phase.Done;
        }

        /// <summary>Plays lines on the subtitle without blocking the caller (conditions use this).</summary>
        public void Say(DialogueLine[] lines)
        {
            shell.Say(lines);
        }

        IEnumerator ControlsHint()
        {
            while (nightClock < controlsHintSeconds && CurrentPhase != Phase.Active)
            {
                nightClock += Time.deltaTime;
                shell.SetPrompt(controlsHint);
                yield return null;
            }
            if (CurrentPhase != Phase.Active) shell.SetPrompt(null);
        }

        /// <summary>P5 and P6: the thread leads somewhere first; the slip arrives once the player is there.</summary>
        IEnumerator Approach(PrescriptStep step)
        {
            if (!step.approachTarget) yield break;
            CurrentPhase = Phase.Approach;
            Current = step;
            step.onApproach.Invoke();
            SetGuide(step.approachTarget, step.approachRadius);
            shell.SetSeeking(true);
            bool spoke = false;
            while (true)
            {
                TickGuide(Time.deltaTime);
                float d = Flat(step.approachTarget.position - player.transform.position).magnitude;
                if (!spoke && d <= step.overhearRadius)
                {
                    shell.Say(step.approachLines);
                    spoke = true;
                }
                if (d <= step.approachRadius) break;
                yield return null;
            }
            if (!spoke) shell.Say(step.approachLines);
            shell.SetSeeking(false);
            ClearGuide();
            yield return new WaitForSeconds(step.approachLines.Length > 0 ? 1.2f : 0.2f);
        }

        /// <summary>The slip turns up in its own odd way: waiting in the world to be taken, or arriving with a line.</summary>
        IEnumerator Arrive(PrescriptStep step)
        {
            Current = step;
            if (!step.pickup)
            {
                shell.Say(step.arrivalLines);
                if (step.arrivalLines.Length > 0) yield return new WaitForSeconds(Mathf.Min(2.5f, step.arrivalLines[0].seconds));
                yield break;
            }
            CurrentPhase = Phase.Arrival;
            step.pickup.Arm();
            shell.Say(step.arrivalLines);
            // While a slip waits, the thread ends at a small ring round the slip itself.
            SetGuide(step.pickup.transform, step.pickup.ringRadius);
            shell.SetSeeking(true);
            while (!step.pickup.Taken)
            {
                float dt = Time.deltaTime;
                TickGuide(dt);
                nightClock += dt;
                string focusPrompt = interactor && interactor.Focus ? interactor.Focus.prompt : null;
                shell.SetPrompt(focusPrompt ?? (nightClock < controlsHintSeconds ? controlsHint : null));
                yield return null;
            }
            shell.SetSeeking(false);
            ClearGuide();
            shell.SetPrompt(null);
        }

        IEnumerator RunStep(PrescriptStep step)
        {
            yield return Arrive(step);
            Current = step;
            CurrentPhase = Phase.Delivering;
            StepStarted?.Invoke(step);
            slip.TearEnabled = true;
            slip.Show(step.data, SlotIndex + 1);
            yield return new WaitForSeconds(1.1f);

            shell.Say(step.deliverLines);
            step.condition.Begin(new PrescriptContext(player, arms, this, interactor, slip, shell, fx));
            step.onBegin.Invoke();
            SetGuide(step.condition.GuideArea(step.area), step.areaRadius);
            CurrentPhase = Phase.Active;

            float deadline = Mathf.Max(1f, step.data.deadlineSeconds);
            TimeRemaining = deadline;
            heldAt = -1f;
            var status = ConditionStatus.Running;
            bool torn = false;
            AskedCeline = false;
            float elapsed = 0f;
            while (status == ConditionStatus.Running)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                if (!AskedCeline && step.interpretLines.Length > 0 && player.Input.AskCeline.WasPressedThisFrame())
                {
                    AskedCeline = true;
                    StartCoroutine(Interpret(step));
                }
                switch (step.condition.Clock)
                {
                    case DeadlineClock.Running:
                        heldAt = -1f;
                        TimeRemaining = Mathf.Max(0f, TimeRemaining - dt);
                        break;
                    case DeadlineClock.Held:
                        if (heldAt < 0f) heldAt = TimeRemaining;
                        TimeRemaining = heldAt;
                        break;
                    default:
                        if (heldAt < 0f) heldAt = TimeRemaining;
                        TimeRemaining = Mathf.Max(0f, TimeRemaining - dt);
                        break;
                }
                if (step.data.tearable && slip.Torn)
                {
                    torn = true;
                    break;
                }
                status = step.condition.Tick(dt);
                if (status == ConditionStatus.Running && TimeRemaining <= 0f)
                {
                    status = step.condition.OnDeadline();
                    if (status == ConditionStatus.Running) status = ConditionStatus.Fail;
                }
                slip.SetDeadline(TimeRemaining / deadline);
                SetGuide(step.condition.GuideArea(step.area), step.areaRadius);
                TickGuide(dt);
                nightClock += dt;
                string focusPrompt = interactor && interactor.Focus ? interactor.Focus.prompt : null;
                string offer = !AskedCeline && step.interpretLines.Length > 0 && elapsed >= askOfferSeconds ? askPrompt : null;
                shell.SetPrompt(step.condition.Prompt ?? focusPrompt ?? (nightClock < controlsHintSeconds ? controlsHint : offer));
                yield return null;
            }

            bool success = !torn && status == ConditionStatus.Success;
            outcome = torn ? Outcome.Torn : success ? Outcome.Success : Outcome.Fail;
            LastOutcome = outcome.ToString();
            LastLoophole = success && step.condition.Loophole;
            slip.TearEnabled = false;
            step.condition.End(success);
            ClearGuide();
            shell.SetPrompt(null);
            CurrentPhase = Phase.Resolved;

            // Refusing the final Prescript is a choice, not a failure. Obeying it is carried out in full (Grace 6 possible).
            bool refusal = torn && step.tearOutcome == PrescriptStep.TearOutcome.Refusal;
            bool perfect = success && step.condition.Perfect && !AskedCeline;
            if (!step.isFinal) run.RecordResult(success && !refusal, perfect);
            else if (success) run.RecordResult(true, true);
            if (torn && step.tearOutcome == PrescriptStep.TearOutcome.CountsAsTwoFails)
            {
                run.AddFail();
                if (weather) weather.Worsen();
            }
            // No verdict: carried out or voided, the slip crumbles away the same way.
            slip.Crumble(success && step.crumbleInView);
            if (!success && !refusal && !step.isFinal && weather) weather.Worsen();
            if (success) step.onSuccess.Invoke();
            else step.onFail.Invoke();
            StepResolved?.Invoke(step, success);
            string why = success ? "" : torn ? ": the slip was torn" : ": " + step.condition.FailReason;
            Debug.Log($"[Prescript] {step.data.id} {LastOutcome}{why}{(success && step.condition.Loophole ? " (loophole)" : "")}{(AskedCeline ? " (asked Celine)" : "")} fails={run.FailCount} grace={run.Grace}");

            if (arms) arms.SetFabric(run.Grace);
            var said = torn ? step.tearLines
                : success && step.condition.Loophole && step.loopholeLines.Length > 0 ? step.loopholeLines
                : success ? step.successLines : step.failLines;
            shell.Say(step.isFinal || refusal ? said : WithRemark(said, Remark(success, perfect)));
            if (!torn) yield return step.condition.Aftermath(success);

            if (!step.isFinal) yield return new WaitForSeconds(resolveHoldSeconds);
            Current = null;
        }

        /// <summary>Celine's one-line verdict: the only measure of how close the promotion is.</summary>
        string Remark(bool success, bool perfect)
        {
            if (!success) return voidRemarks.Length > 0 ? voidRemarks[Mathf.Clamp(run.FailCount - 1, 0, voidRemarks.Length - 1)] : null;
            if (AskedCeline) return askedRemark;
            if (!perfect) return plainRemark;
            return warmRemarks.Length > 0 ? warmRemarks[Mathf.Clamp(run.Grace - 1, 0, warmRemarks.Length - 1)] : null;
        }

        static DialogueLine[] WithRemark(DialogueLine[] lines, string remark)
        {
            if (string.IsNullOrEmpty(remark)) return lines;
            var all = new DialogueLine[lines.Length + 1];
            lines.CopyTo(all, 0);
            all[lines.Length] = new DialogueLine("Celine", remark, 2.8f);
            return all;
        }

        /// <summary>The page goes out; a moment later Celine's narrower reading comes back, and the guide shows the area at once.</summary>
        IEnumerator Interpret(PrescriptStep step)
        {
            Sfx.Play(Sfx.Pager, 0.55f);
            yield return new WaitForSeconds(askReplySeconds);
            if (Current != step || CurrentPhase != Phase.Active) yield break;
            Sfx.Play(Sfx.Pager, 0.4f);
            shell.Say(step.interpretLines);
            guideStuck = lostAfterSeconds;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
