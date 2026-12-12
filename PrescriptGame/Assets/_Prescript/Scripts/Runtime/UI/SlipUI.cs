using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Prescript
{
    /// <summary>
    /// The Prescript slip, top right: cream paper, the order, a counter, a deadline bar and the gold stamp.
    /// It slides in with a rustle and a stamp, folds up to its counter after a few seconds, and Tab reopens it.
    /// </summary>
    public class SlipUI : MonoBehaviour
    {
        [SerializeField] RectTransform paper;
        [SerializeField] TextMeshProUGUI header;
        [SerializeField] TextMeshProUGUI body;
        [SerializeField] TextMeshProUGUI counter;
        [SerializeField] TextMeshProUGUI stamp;
        [SerializeField] TextMeshProUGUI reason;
        [SerializeField] TextMeshProUGUI hint;
        [SerializeField] RectTransform barFill;
        [SerializeField] Image barFillImage;
        [SerializeField] ProselyteInput input;

        public Vector2 shownPosition = new Vector2(-40f, -40f);
        [Tooltip("How far the slip rises when folded, leaving only the counter and deadline bar on screen.")]
        public float foldedRise = 225f;
        public float hiddenOffsetX = 720f;
        public float readSeconds = 6f;
        public float rereadSeconds = 5f;

        enum Mode { Hidden, Open, Folded }

        Mode mode = Mode.Hidden;
        float openUntil;
        float stampTime = -1f;
        bool hasSlip;

        public bool IsOpen => mode == Mode.Open;

        Vector2 HiddenPosition => shownPosition + new Vector2(hiddenOffsetX, 0f);

        void Awake()
        {
            paper.anchoredPosition = HiddenPosition;
            stamp.alpha = 0f;
        }

        public void Show(PrescriptData data, int number)
        {
            header.text = $"PRESCRIPT  ·  NO. {number}";
            body.text = data.slipTextEn;
            counter.text = "";
            reason.text = "";
            hint.alpha = 0.55f;
            stamp.alpha = 0f;
            stampTime = -1f;
            SetBar(1f);
            hasSlip = true;
            Open(readSeconds);
            Sfx.Play(Sfx.Rustle, 0.8f);
            StartCoroutine(DelayedStampSound(0.35f, 0.55f));
        }

        IEnumerator DelayedStampSound(float delay, float volume)
        {
            yield return new WaitForSeconds(delay);
            Sfx.Play(Sfx.Stamp, volume);
        }

        public void SetLive(float fraction, string progress)
        {
            SetBar(fraction);
            counter.text = progress ?? "";
        }

        public void Stamp(bool success, string why)
        {
            stamp.text = success ? "FULFILLED" : "UNFULFILLED";
            stamp.color = success ? Palette.Gold : Palette.InkRed;
            reason.text = why ?? "";
            hint.alpha = 0f;
            stampTime = 0f;
            Open(999f);
            Sfx.Play(success ? Sfx.Stamp : Sfx.Pager, 1f);
        }

        public void Hide()
        {
            mode = Mode.Hidden;
            hasSlip = false;
        }

        void Open(float seconds)
        {
            mode = Mode.Open;
            openUntil = Time.time + seconds;
        }

        void SetBar(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            barFill.anchorMax = new Vector2(fraction, 1f);
            barFillImage.color = fraction < 0.25f ? Palette.InkRed : Palette.WithAlpha(Palette.Ink, 0.85f);
        }

        void Update()
        {
            bool playing = NightRun.Instance == null || NightRun.Instance.State == RunState.Playing;
            if (playing && hasSlip && input.Reread.WasPressedThisFrame())
            {
                Open(rereadSeconds);
                Sfx.Play(Sfx.Rustle, 0.6f);
            }
            if (mode == Mode.Open && Time.time > openUntil) mode = Mode.Folded;

            Vector2 goal = mode switch
            {
                Mode.Open => shownPosition,
                Mode.Folded => shownPosition + new Vector2(0f, foldedRise),
                _ => HiddenPosition,
            };
            float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            paper.anchoredPosition = Vector2.Lerp(paper.anchoredPosition, goal, k);

            if (stampTime >= 0f)
            {
                stampTime += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(stampTime / 0.16f);
                float ease = 1f - (1f - t) * (1f - t) * (1f - t);
                stamp.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, ease);
                stamp.alpha = t;
            }
        }
    }
}
