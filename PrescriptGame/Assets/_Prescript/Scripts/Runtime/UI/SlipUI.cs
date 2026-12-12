using TMPro;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The Prescript slip (top right): cream paper, the gold Index seal, the order, and a deadline bar.
    /// No counter, no progress, no result. It slides in with a rustle, tucks up after a few seconds so only
    /// the deadline strip shows (Tab takes it out again), and when the Prescript ends, carried out or not,
    /// it crumbles away the same way, so the player is never told which.
    /// </summary>
    public class SlipUI : MonoBehaviour
    {
        [SerializeField] RectTransform paper;
        [SerializeField] CanvasGroup group;
        [SerializeField] TextMeshProUGUI header;
        [SerializeField] TextMeshProUGUI body;
        [SerializeField] RectTransform deadlineFill;
        [SerializeField] ProselyteInput input;

        public Vector2 shownPosition = new Vector2(-40f, -40f);
        public float hiddenOffsetX = 720f;
        [Tooltip("Paper height for a one- or two-line order; longer orders grow the paper.")]
        public float minHeight = 180f;
        [Tooltip("Paper height outside the order text: seal and header above, deadline bar below.")]
        public float textMargin = 108f;
        [Tooltip("How much of the paper's bottom (the deadline strip) stays on screen when tucked.")]
        public float tuckedVisible = 34f;
        public float readSeconds = 6f;
        public float rereadSeconds = 5f;
        public float crumbleSeconds = 0.9f;

        enum Mode { Hidden, Open, Tucked, Crumbling }

        Mode mode = Mode.Hidden;
        float openUntil, crumbleT;
        Quaternion restRotation;
        bool hasSlip;

        public bool IsOpen => mode == Mode.Open;
        public bool HasSlip => hasSlip;

        Vector2 HiddenPosition => shownPosition + new Vector2(hiddenOffsetX, 0f);
        Vector2 TuckedPosition => new Vector2(shownPosition.x, paper.sizeDelta.y - tuckedVisible);

        void Awake()
        {
            restRotation = paper.localRotation;
            paper.anchoredPosition = HiddenPosition;
            group.alpha = 1f;
            SetDeadline(1f);
        }

        public void Show(PrescriptData data, int number)
        {
            header.text = $"PRESCRIPT  ·  NO. {number}";
            body.text = data.slipTextEn;
            float textHeight = body.GetPreferredValues(body.text, paper.sizeDelta.x - 60f, 0f).y;
            paper.sizeDelta = new Vector2(paper.sizeDelta.x, Mathf.Max(minHeight, textHeight + textMargin));
            group.alpha = 1f;
            paper.localScale = Vector3.one;
            paper.localRotation = restRotation;
            paper.anchoredPosition = HiddenPosition;
            SetDeadline(1f);
            hasSlip = true;
            Open(readSeconds);
            Sfx.Play(Sfx.Rustle, 0.8f);
        }

        /// <summary>Fraction of the deadline left, 1 → 0. Shown only as the bar's length.</summary>
        public void SetDeadline(float fraction)
        {
            if (deadlineFill) deadlineFill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }

        /// <summary>The Prescript is over. Same for carried out and voided: the paper crumbles away.</summary>
        public void Crumble()
        {
            if (!hasSlip) return;
            hasSlip = false;
            mode = Mode.Crumbling;
            crumbleT = 0f;
            Sfx.Play(Sfx.Tear, 0.75f);
        }

        void Open(float seconds)
        {
            mode = Mode.Open;
            openUntil = Time.time + seconds;
        }

        void Update()
        {
            bool playing = NightRun.Instance == null || NightRun.Instance.State == RunState.Playing;
            if (playing && hasSlip && mode == Mode.Tucked && input.Reread.WasPressedThisFrame())
            {
                Open(rereadSeconds);
                Sfx.Play(Sfx.Rustle, 0.6f);
            }
            if (mode == Mode.Open && Time.time > openUntil)
            {
                mode = Mode.Tucked;
                Sfx.Play(Sfx.Rustle, 0.35f);
            }

            if (mode == Mode.Crumbling)
            {
                // Crushed and torn: it shrinks, twists and falls a little as it fades.
                crumbleT += Time.unscaledDeltaTime / crumbleSeconds;
                float t = Mathf.Clamp01(crumbleT);
                float ease = t * t;
                paper.localScale = new Vector3(1f - 0.55f * ease, 1f - 0.75f * ease, 1f);
                paper.localRotation = restRotation * Quaternion.Euler(0f, 0f, -24f * ease + Mathf.Sin(t * 40f) * 3f * (1f - t));
                paper.anchoredPosition += new Vector2(0f, -140f * Time.unscaledDeltaTime * t);
                group.alpha = 1f - Mathf.SmoothStep(0.25f, 1f, t);
                if (t >= 1f)
                {
                    mode = Mode.Hidden;
                    paper.anchoredPosition = HiddenPosition;
                }
                return;
            }

            Vector2 goal = mode switch
            {
                Mode.Open => shownPosition,
                Mode.Tucked => TuckedPosition,
                _ => HiddenPosition,
            };
            float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            paper.anchoredPosition = Vector2.Lerp(paper.anchoredPosition, goal, k);
        }
    }
}
