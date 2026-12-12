using System;
using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Walks the night's ordered slots: Idle → Delivering → Active → Resolved, once per Prescript.
    /// Picks each slot's variant by the run's void count, so a voided Prescript swaps the next slip, not the current one.
    /// The weather follows the results: a clean night stays dry until the rain slot; every void makes it worse.
    /// </summary>
    public class PrescriptManager : MonoBehaviour
    {
        public enum Phase { Idle, Intro, Delivering, Active, Resolved, Done }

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

        [Tooltip("Index of the slot where the rain starts even on a clean night (4 = P5).")]
        public int rainStartsAtSlot = 4;

        public float resolveHoldSeconds = 3.5f;
        [Tooltip("Controls hint shown at the start of the night, until the first prompt replaces it.")]
        public string controlsHint = "[WASD] Move   [Mouse] Look   [Shift] Walk slowly   [Tab] Reread the slip";
        public float controlsHintSeconds = 14f;
        [TextArea] public string endNote = "Day 1 build: the night ends after the first Prescript.";

        public Phase CurrentPhase { get; private set; } = Phase.Idle;
        public PrescriptStep Current { get; private set; }
        public int SlotIndex { get; private set; }
        public float TimeRemaining { get; private set; }

        public event Action<PrescriptStep> StepStarted;
        public event Action<PrescriptStep, bool> StepResolved;

        float nightClock;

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
                var step = slots[SlotIndex].Pick(run.FailCount);
                if (weather && SlotIndex >= rainStartsAtSlot) weather.AtLeast(1);
                if (step == null) continue;
                yield return RunStep(step);
                if (run.State == RunState.Ended) yield break;
            }

            CurrentPhase = Phase.Done;
            run.EndRun("THE NIGHT ENDS", endNote);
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

        IEnumerator RunStep(PrescriptStep step)
        {
            Current = step;
            CurrentPhase = Phase.Delivering;
            StepStarted?.Invoke(step);
            slip.Show(step.data, SlotIndex + 1);
            yield return new WaitForSeconds(1.1f);

            if (step.deliverLines.Length > 0) StartCoroutine(shell.PlayLines(step.deliverLines));
            step.condition.Begin(new PrescriptContext(player, arms, this));
            step.onBegin.Invoke();
            thread.SetTarget(step.threadTarget);
            CurrentPhase = Phase.Active;

            float deadline = Mathf.Max(1f, step.data.deadlineSeconds);
            TimeRemaining = deadline;
            var status = ConditionStatus.Running;
            while (status == ConditionStatus.Running)
            {
                float dt = Time.deltaTime;
                TimeRemaining = Mathf.Max(0f, TimeRemaining - dt);
                status = step.condition.Tick(dt);
                if (status == ConditionStatus.Running && TimeRemaining <= 0f)
                {
                    status = step.condition.OnDeadline();
                    if (status == ConditionStatus.Running) status = ConditionStatus.Fail;
                }
                nightClock += dt;
                shell.SetPrompt(step.condition.Prompt ?? (nightClock < controlsHintSeconds ? controlsHint : null));
                yield return null;
            }

            bool success = status == ConditionStatus.Success;
            step.condition.End(success);
            thread.Clear();
            shell.SetPrompt(null);
            CurrentPhase = Phase.Resolved;

            run.RecordResult(success, success && step.condition.Perfect);
            // No verdict on the slip: carried out, it is put away; voided, it simply goes.
            slip.Dismiss(success);
            if (!success && weather) weather.Worsen();
            if (success) step.onSuccess.Invoke();
            else step.onFail.Invoke();
            StepResolved?.Invoke(step, success);
            StartCoroutine(shell.PlayLines(success ? step.successLines : step.failLines));

            yield return new WaitForSeconds(resolveHoldSeconds);
            Current = null;
        }
    }
}
