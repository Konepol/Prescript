using System;
using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Walks the night's ordered slots: Idle → (Approach) → Delivering → Active → Resolved, once per Prescript.
    /// Picks each slot's variant by the run's void count, so a voided Prescript swaps the next slip, not the current one.
    /// Tearing (P4–P6), the third void and the final choice hand the night to the <see cref="EndingDirector"/>.
    /// The weather follows the results: a clean night stays dry until the rain slot; every void makes it worse.
    /// </summary>
    public class PrescriptManager : MonoBehaviour
    {
        public enum Phase { Idle, Intro, Approach, Delivering, Active, Resolved, Ending, Done }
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
        [Tooltip("The fail count that makes the Proselyte the hunted.")]
        public int huntedAtFails = 3;

        public float resolveHoldSeconds = 3.5f;
        [Tooltip("Controls hint shown at the start of the night, until the first prompt replaces it.")]
        public string controlsHint = "[WASD] Move   [Mouse] Look   [Shift] Walk slowly   [Tab] Reread the slip";
        public float controlsHintSeconds = 14f;

        public Phase CurrentPhase { get; private set; } = Phase.Idle;
        public PrescriptStep Current { get; private set; }
        public int SlotIndex { get; private set; }
        public float TimeRemaining { get; private set; }
        /// <summary>For tests: how the last Prescript ended ("Success", "Fail", "Torn").</summary>
        public string LastOutcome { get; private set; } = "";

        public event Action<PrescriptStep> StepStarted;
        public event Action<PrescriptStep, bool> StepResolved;

        float nightClock;
        Outcome outcome;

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
            yield return shell.PlayLines(introLines);

            for (SlotIndex = 0; SlotIndex < slots.Length; SlotIndex++)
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
            thread.SetTarget(step.approachTarget);
            bool spoke = false;
            while (true)
            {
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
            thread.Clear();
            yield return new WaitForSeconds(step.approachLines.Length > 0 ? 1.2f : 0.2f);
        }

        IEnumerator RunStep(PrescriptStep step)
        {
            Current = step;
            CurrentPhase = Phase.Delivering;
            StepStarted?.Invoke(step);
            slip.TearEnabled = true;
            slip.Show(step.data, SlotIndex + 1);
            yield return new WaitForSeconds(1.1f);

            shell.Say(step.deliverLines);
            step.condition.Begin(new PrescriptContext(player, arms, this, interactor, slip, shell, fx));
            step.onBegin.Invoke();
            Transform threadTarget = step.condition.ThreadTarget(step.threadTarget);
            if (threadTarget) thread.SetTarget(threadTarget);
            else thread.Clear();
            CurrentPhase = Phase.Active;

            float deadline = Mathf.Max(1f, step.data.deadlineSeconds);
            TimeRemaining = deadline;
            var status = ConditionStatus.Running;
            bool torn = false;
            while (status == ConditionStatus.Running)
            {
                float dt = Time.deltaTime;
                TimeRemaining = Mathf.Max(0f, TimeRemaining - dt);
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
                var wanted = step.condition.ThreadTarget(step.threadTarget);
                if (wanted != threadTarget)
                {
                    threadTarget = wanted;
                    if (wanted) thread.SetTarget(wanted);
                    else thread.Clear();
                }
                nightClock += dt;
                string focusPrompt = interactor && interactor.Focus ? interactor.Focus.prompt : null;
                shell.SetPrompt(step.condition.Prompt ?? focusPrompt ?? (nightClock < controlsHintSeconds ? controlsHint : null));
                yield return null;
            }

            bool success = !torn && status == ConditionStatus.Success;
            outcome = torn ? Outcome.Torn : success ? Outcome.Success : Outcome.Fail;
            LastOutcome = outcome.ToString();
            slip.TearEnabled = false;
            step.condition.End(success);
            if (!step.isFinal || !success) thread.Clear();
            shell.SetPrompt(null);
            CurrentPhase = Phase.Resolved;

            // Refusing the final Prescript is a choice, not a failure. Obeying it is carried out in full (Grace 6 possible).
            bool refusal = torn && step.tearOutcome == PrescriptStep.TearOutcome.Refusal;
            if (!step.isFinal) run.RecordResult(success && !refusal, success && step.condition.Perfect);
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
            Debug.Log($"[Prescript] {step.data.id} {LastOutcome}{why} fails={run.FailCount} grace={run.Grace}");

            if (torn) shell.Say(step.tearLines);
            else shell.Say(success ? step.successLines : step.failLines);
            if (!torn) yield return step.condition.Aftermath(success);

            if (!step.isFinal) yield return new WaitForSeconds(resolveHoldSeconds);
            Current = null;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
