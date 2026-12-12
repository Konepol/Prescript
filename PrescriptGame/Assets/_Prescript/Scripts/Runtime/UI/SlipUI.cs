using System.Collections;
using TMPro;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The Prescript slip: just paper with the order on it. No counter, no timer, no verdict.
    /// It slides in with a rustle and a stamp, tucks away after a few seconds (Tab takes it out again),
    /// and when the Prescript resolves it simply goes: put away when carried out, gone in place when voided.
    /// </summary>
    public class SlipUI : MonoBehaviour
    {
        [SerializeField] RectTransform paper;
        [SerializeField] CanvasGroup group;
        [SerializeField] TextMeshProUGUI header;
        [SerializeField] TextMeshProUGUI body;
        [SerializeField] ProselyteInput input;

        public Vector2 shownPosition = new Vector2(-40f, -40f);
        public float hiddenOffsetX = 720f;
        public float readSeconds = 6f;
        public float rereadSeconds = 5f;
        public float voidFadeSeconds = 1.2f;

        enum Mode { Hidden, Open, Tucked, Voiding }

        Mode mode = Mode.Hidden;
        float openUntil;
        bool hasSlip;

        public bool IsOpen => mode == Mode.Open;
        public bool HasSlip => hasSlip;

        Vector2 HiddenPosition => shownPosition + new Vector2(hiddenOffsetX, 0f);

        void Awake()
        {
            paper.anchoredPosition = HiddenPosition;
            group.alpha = 1f;
        }

        public void Show(PrescriptData data, int number)
        {
            header.text = $"PRESCRIPT  ·  NO. {number}";
            body.text = data.slipTextEn;
            group.alpha = 1f;
            paper.anchoredPosition = HiddenPosition;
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

        /// <summary>The Prescript is over. Carried out: the slip is put away. Voided: it fades where it is.</summary>
        public void Dismiss(bool carriedOut)
        {
            if (!hasSlip) return;
            hasSlip = false;
            if (carriedOut)
            {
                mode = Mode.Hidden;
                Sfx.Play(Sfx.Rustle, 0.5f);
            }
            else
            {
                mode = Mode.Voiding;
                Sfx.Play(Sfx.Pager, 0.8f);
            }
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

            if (mode == Mode.Voiding)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime / voidFadeSeconds);
                if (group.alpha <= 0f)
                {
                    mode = Mode.Hidden;
                    paper.anchoredPosition = HiddenPosition;
                }
                return;
            }

            Vector2 goal = mode == Mode.Open ? shownPosition : HiddenPosition;
            float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            paper.anchoredPosition = Vector2.Lerp(paper.anchoredPosition, goal, k);
        }
    }
}
