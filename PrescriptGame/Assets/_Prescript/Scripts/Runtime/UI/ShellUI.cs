using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Prescript
{
    /// <summary>
    /// Title, pause and end card, plus the subtitle line and the single interaction prompt.
    /// Follows <see cref="NightRun"/>; never owns run state itself.
    /// </summary>
    public class ShellUI : MonoBehaviour
    {
        [SerializeField] NightRun run;
        [SerializeField] CanvasGroup titleGroup;
        [SerializeField] CanvasGroup pauseGroup;
        [SerializeField] CanvasGroup endGroup;
        [SerializeField] Image fade;
        [SerializeField] TextMeshProUGUI titlePrompt;
        [SerializeField] TextMeshProUGUI prompt;
        [SerializeField] TextMeshProUGUI subtitle;
        [SerializeField] TextMeshProUGUI endTitle;
        [SerializeField] TextMeshProUGUI endStats;
        [SerializeField] TextMeshProUGUI endNote;

        public float groupFadeSeconds = 0.3f;

        float titleTarget, pauseTarget, endTarget, promptTarget, subtitleTarget, fadeTarget;
        float fadeAlpha = 1f;

        void OnEnable() => run.StateChanged += OnState;
        void OnDisable() => run.StateChanged -= OnState;

        void Awake()
        {
            titleGroup.alpha = pauseGroup.alpha = endGroup.alpha = 0f;
            prompt.alpha = subtitle.alpha = 0f;
            fadeAlpha = 1f;
            ApplyFade();
        }

        void OnState(RunState s)
        {
            titleTarget = s == RunState.Title ? 1f : 0f;
            pauseTarget = s == RunState.Paused ? 1f : 0f;
            endTarget = s == RunState.Ended ? 1f : 0f;
            if (s == RunState.Ended) FillEndCard();
        }

        void FillEndCard()
        {
            int secs = Mathf.FloorToInt(run.PlayTime);
            endTitle.text = run.EndingTitle;
            // Ending name, Grace and playtime only: never how many Prescripts were carried out.
            endTitle.color = Palette.CloakWhite;
            endStats.text = $"GRACE {run.Grace} / 6      TIME {secs / 60}:{secs % 60:00}";
            endNote.text = run.EndingNote;
        }

        public void SetPrompt(string text)
        {
            promptTarget = string.IsNullOrEmpty(text) ? 0f : 1f;
            if (!string.IsNullOrEmpty(text)) prompt.text = text;
        }

        Coroutine saying;

        /// <summary>Plays lines without blocking; a newer call cuts off the one still playing.</summary>
        public void Say(DialogueLine[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            if (saying != null) StopCoroutine(saying);
            saying = StartCoroutine(PlayLines(lines));
        }

        public IEnumerator PlayLines(DialogueLine[] lines)
        {
            if (lines == null) yield break;
            foreach (var line in lines)
            {
                subtitle.text = string.IsNullOrEmpty(line.speaker)
                    ? line.text
                    : $"<alpha=#88><size=75%>{line.speaker.ToUpperInvariant()}</size><alpha=#FF>   {line.text}";
                subtitleTarget = 1f;
                yield return new WaitForSeconds(Mathf.Max(0.5f, line.seconds));
                subtitleTarget = 0f;
                yield return new WaitForSeconds(0.3f);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float step = dt / groupFadeSeconds;
            titleGroup.alpha = Mathf.MoveTowards(titleGroup.alpha, titleTarget, step);
            pauseGroup.alpha = Mathf.MoveTowards(pauseGroup.alpha, pauseTarget, step);
            endGroup.alpha = Mathf.MoveTowards(endGroup.alpha, endTarget, step * 0.5f);
            prompt.alpha = Mathf.MoveTowards(prompt.alpha, promptTarget * 0.85f, step);
            subtitle.alpha = Mathf.MoveTowards(subtitle.alpha, subtitleTarget, step);

            float pulse = 0.5f + 0.5f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f));
            titlePrompt.alpha = pulse;

            fadeAlpha = Mathf.MoveTowards(fadeAlpha, fadeTarget, dt / 1.2f);
            ApplyFade();
        }

        void ApplyFade() => fade.color = Palette.WithAlpha(Palette.Shadow, fadeAlpha);
    }
}
