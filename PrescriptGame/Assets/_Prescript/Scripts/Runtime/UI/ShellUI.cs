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
        [Tooltip("The 'ATTACK' temptation that flashes in the corner during P4.")]
        [SerializeField] TextMeshProUGUI temptation;
        [Tooltip("A single word in the middle of the screen (RUN).")]
        [SerializeField] TextMeshProUGUI announce;
        float announceUntil;
        [Tooltip("\"Find the next Prescript\": shown while a slip waits somewhere in the city.")]
        [SerializeField] CanvasGroup seekCue;
        bool seeking;

        [Header("Turning to the speaker")]
        [SerializeField] FirstPersonController player;
        [SerializeField] PrescriptManager manager;
        [Tooltip("People whose story lines turn the view toward them, matched by name to the line's speaker.")]
        [SerializeField] Actor[] speakers = new Actor[0];
        public float turnRange = 14f;
        public float turnHold = 1.5f;
        Coroutine turning;
        Transform turnedTo;

        /// <summary>Shows or hides the cue that a Prescript is waiting to be found.</summary>
        public void SetSeeking(bool on) => seeking = on;

        /// <summary>One word, large and centred, for a few seconds.</summary>
        public void Announce(string text, float seconds)
        {
            if (!announce) return;
            announce.text = Lang.T(text);
            announce.alpha = 1f;
            announceUntil = Time.unscaledTime + seconds;
        }

        public float groupFadeSeconds = 0.3f;

        float titleTarget, pauseTarget, endTarget, promptTarget, subtitleTarget, fadeTarget;
        float fadeAlpha = 1f;
        bool tempting;

        /// <summary>Flashes the ATTACK prompt in the corner. Giving in to it is the fail.</summary>
        public void SetTemptation(bool on) => tempting = on;

        /// <summary>Stops any line still playing on the subtitle.</summary>
        public void StopLines()
        {
            if (saying != null) StopCoroutine(saying);
            saying = null;
            StopVoice();
            subtitleTarget = 0f;
        }

        /// <summary>Cuts the subtitle off mid-word (treatment C): the rest of the line never comes.</summary>
        public void CutOff()
        {
            if (saying != null) StopCoroutine(saying);
            saying = null;
            StopVoice();
            subtitle.alpha = 0f;
            subtitleTarget = 0f;
        }

        [Tooltip("The language key hints on the title screen and pause menu.")]
        [SerializeField] TextMeshProUGUI[] languageHints = new TextMeshProUGUI[0];

        void OnEnable()
        {
            run.StateChanged += OnState;
            Lang.Changed += ShowLanguage;
            ShowLanguage();
        }

        void OnDisable()
        {
            run.StateChanged -= OnState;
            Lang.Changed -= ShowLanguage;
        }

        // The fixed labels (title, pause, end card, HUD) with an entry in ThaiText, by their English.
        readonly System.Collections.Generic.Dictionary<TMP_Text, string> labels = new();
        readonly System.Collections.Generic.Dictionary<TMP_Text, float> spacing = new();
        string promptEn;
        DialogueLine current;

        // The line on the subtitle, in the chosen language: switching language mid-line changes it at once.
        void ShowLine()
        {
            if (string.IsNullOrEmpty(current.text)) return;
            string said = Lang.T(current.text);
            subtitle.text = string.IsNullOrEmpty(current.speaker)
                ? said
                : $"<alpha=#88><size=75%>{Lang.T(current.speaker).ToUpperInvariant()}</size><alpha=#FF>   {said}";
        }

        void ShowLanguage()
        {
            if (labels.Count == 0)
                foreach (var t in GetComponentsInChildren<TMP_Text>(true))
                    if (t && ThaiText.Map.ContainsKey(t.text)) { labels[t] = t.text; spacing[t] = t.characterSpacing; }
            foreach (var kv in labels)
            {
                if (!kv.Key) continue;
                kv.Key.text = Lang.T(kv.Value);
                // Wide tracking pulls Thai's vowel and tone marks off their letters.
                kv.Key.characterSpacing = Lang.Thai ? 0f : spacing[kv.Key];
            }
            foreach (var t in languageHints) if (t) t.text = Lang.KeyHint;
            if (prompt && !string.IsNullOrEmpty(promptEn)) prompt.text = Lang.T(promptEn);
            if (subtitle) ShowLine();
            if (run && run.State == RunState.Ended) FillEndCard();
        }

        void Awake()
        {
            titleGroup.alpha = pauseGroup.alpha = endGroup.alpha = 0f;
            prompt.alpha = subtitle.alpha = 0f;
            if (temptation) temptation.alpha = 0f;
            if (announce) announce.alpha = 0f;
            if (seekCue) seekCue.alpha = 0f;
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
            endTitle.text = Lang.T(run.EndingTitle);
            // Ending name, Grace and playtime only: never how many Prescripts were carried out.
            endTitle.color = Palette.CloakWhite;
            endStats.text = Lang.Thai
                ? $"พระคุณ {run.Grace} / 6      เวลา {secs / 60}:{secs % 60:00}"
                : $"GRACE {run.Grace} / 6      TIME {secs / 60}:{secs % 60:00}";
            endNote.text = run.EndingNote;
        }

        public void SetPrompt(string text)
        {
            promptTarget = string.IsNullOrEmpty(text) ? 0f : 1f;
            if (!string.IsNullOrEmpty(text)) { promptEn = text; prompt.text = Lang.T(text); }
        }

        Coroutine saying, voice;

        void StopVoice()
        {
            if (voice != null) StopCoroutine(voice);
            voice = null;
        }

        /// <summary>Plays lines without blocking; a newer call cuts off the one still playing.</summary>
        public void Say(DialogueLine[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            if (saying != null) StopCoroutine(saying);
            StopVoice();
            saying = StartCoroutine(PlayLines(lines));
        }

        public IEnumerator PlayLines(DialogueLine[] lines)
        {
            if (lines == null) yield break;
            foreach (var line in lines)
            {
                current = line;
                ShowLine();
                subtitleTarget = 1f;
                StopVoice();
                voice = StartCoroutine(Voices.Speak(line));
                TurnToSpeaker(line);
                yield return new WaitForSeconds(Mathf.Max(0.5f, line.seconds));
                subtitleTarget = 0f;
                yield return new WaitForSeconds(0.3f);
            }
        }

        /// <summary>
        /// A story line from someone standing nearby eases the view toward them, then lets go. Never for whispers,
        /// pager messages or chatter, never while a Prescript is being carried out, and never over a cutscene's own framing.
        /// </summary>
        void TurnToSpeaker(DialogueLine line)
        {
            if (!player || string.IsNullOrEmpty(line.speaker) || line.text.StartsWith("(whisper")) return;
            if (run.State != RunState.Playing) return;
            if (manager && manager.CurrentPhase == PrescriptManager.Phase.Active) return;
            if (player.LookTarget && player.LookTarget != turnedTo) return;
            foreach (var a in speakers)
            {
                if (!a || !a.gameObject.activeInHierarchy || !string.Equals(a.name, line.speaker, System.StringComparison.OrdinalIgnoreCase)) continue;
                Transform look = a.Torso ? a.Torso.Find("LookPoint") : null;
                if (!look) look = a.HeadTransform ? a.HeadTransform : a.transform;
                if (Vector3.Distance(look.position, player.transform.position) > turnRange) return;
                if (turning != null) StopCoroutine(turning);
                turning = StartCoroutine(Turn(look, Mathf.Min(line.seconds, turnHold)));
                return;
            }
        }

        IEnumerator Turn(Transform look, float seconds)
        {
            turnedTo = look;
            player.LookTarget = look;
            yield return new WaitForSeconds(seconds);
            if (player.LookTarget == look) player.LookTarget = null;
            turnedTo = null;
            turning = null;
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

            if (temptation)
            {
                // Irregular flicker, like a thought that keeps coming back.
                float flick = Mathf.PerlinNoise(Time.unscaledTime * 3.1f, 0.37f);
                float goal = tempting && run.State == RunState.Playing ? (flick > 0.42f ? 0.95f : 0.15f) : 0f;
                temptation.alpha = Mathf.MoveTowards(temptation.alpha, goal, dt * 9f);
            }

            if (seekCue)
            {
                float breathe = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 2.2f);
                float goal = seeking && run.State == RunState.Playing ? breathe : 0f;
                seekCue.alpha = Mathf.MoveTowards(seekCue.alpha, goal, dt * 2.5f);
            }

            if (announce && Time.unscaledTime > announceUntil)
                announce.alpha = Mathf.MoveTowards(announce.alpha, 0f, dt * 1.5f);

            float pulse = 0.5f + 0.5f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f));
            titlePrompt.alpha = pulse;

            fadeAlpha = Mathf.MoveTowards(fadeAlpha, fadeTarget, dt / 1.2f);
            ApplyFade();
        }

        void ApplyFade() => fade.color = Palette.WithAlpha(Palette.Shadow, fadeAlpha);
    }
}
