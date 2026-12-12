using System;
using UnityEngine;
using UnityEngine.Events;

namespace Prescript
{
    /// <summary>
    /// One Prescript placed in the scene: its slip data, the condition that judges it, where the gold thread points,
    /// what people say, and what the world does on success or failure.
    /// </summary>
    public class PrescriptStep : MonoBehaviour
    {
        /// <summary>What tearing this slip does (P4–P6 only).</summary>
        public enum TearOutcome { None, CountsAsTwoFails, Hunted, Refusal }

        public PrescriptData data;
        public PrescriptCondition condition;
        [Tooltip("Where the gold thread leads while this Prescript is active.")]
        public Transform threadTarget;

        [Header("Before the slip")]
        [Tooltip("Optional: the thread leads here first, and the slip arrives only once the player is close (P5, P6).")]
        public Transform approachTarget;
        public float approachRadius = 8f;
        [Tooltip("Within this distance the approach lines play (P5: Hwan overheard after dark).")]
        public float overhearRadius = 22f;
        public DialogueLine[] approachLines = Array.Empty<DialogueLine>();
        public UnityEvent onApproach = new UnityEvent();

        [Header("Ending")]
        public TearOutcome tearOutcome = TearOutcome.None;
        public DialogueLine[] tearLines = Array.Empty<DialogueLine>();
        [Tooltip("The last Prescript: success leads to ending A, anything else to ending B.")]
        public bool isFinal;
        [Tooltip("On success the slip crumbles in the middle of the view (treatment B: the paper sound replaces the hit).")]
        public bool crumbleInView;

        [Header("Lines")]
        public DialogueLine[] deliverLines = Array.Empty<DialogueLine>();
        public DialogueLine[] successLines = Array.Empty<DialogueLine>();
        public DialogueLine[] failLines = Array.Empty<DialogueLine>();

        public UnityEvent onBegin = new UnityEvent();
        public UnityEvent onSuccess = new UnityEvent();
        public UnityEvent onFail = new UnityEvent();

        void Reset()
        {
            condition = GetComponent<PrescriptCondition>();
            threadTarget = transform;
        }
    }

    /// <summary>
    /// One position in the night's order. Failing swaps the next slip for a harder variant:
    /// index 0 = base (0 fails), 1 = Tier 1 (1 fail), 2 = Tier 2 (2 fails).
    /// </summary>
    [Serializable]
    public class PrescriptSlot
    {
        public string label;
        [Tooltip("The light while this Prescript is out: the clock is told by the sky.")]
        public DayPhase phase = DayPhase.Afternoon;
        public PrescriptStep[] variantsByFailTier = Array.Empty<PrescriptStep>();

        public PrescriptStep Pick(int failCount)
        {
            if (variantsByFailTier == null || variantsByFailTier.Length == 0) return null;
            int i = Mathf.Clamp(failCount, 0, variantsByFailTier.Length - 1);
            return variantsByFailTier[i];
        }
    }
}
