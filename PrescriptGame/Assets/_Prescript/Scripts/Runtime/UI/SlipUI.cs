using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Prescript
{
    /// <summary>
    /// The Prescript slip: cream paper, the gold Index seal, the order, and a deadline bar. No counter, no progress,
    /// no result. A new slip rises into the middle of the screen to be read, then flies to the top right.
    /// Tab (gamepad North) brings it back to the middle; Tab, North or a click there sends it back to the corner.
    /// When the Prescript ends, carried out or not, it crumbles away the same way, so the player is never told which.
    /// </summary>
    public class SlipUI : MonoBehaviour
    {
        [SerializeField] RectTransform paper;
        [SerializeField] CanvasGroup group;
        [SerializeField] TextMeshProUGUI header;
        [SerializeField] TextMeshProUGUI body;
        [SerializeField] RectTransform deadlineFill;
        [SerializeField] ProselyteInput input;
        [Tooltip("Faint 'hold to tear' line on tearable slips, shown while reading.")]
        [SerializeField] TextMeshProUGUI tearHint;
        [Tooltip("The rip that opens down the paper as it is torn.")]
        [SerializeField] RectTransform rip;

        [Header("Corner (top right)")]
        public Vector2 cornerPosition = new Vector2(-40f, -40f);
        [Range(0.4f, 1f)] public float cornerScale = 0.78f;
        public float cornerTilt = -1.5f;

        [Header("Reading (middle)")]
        public float readingScale = 1.3f;
        [Tooltip("Lift above the exact center, in canvas units, so the reticle area stays a little clearer.")]
        public float readingLift = 60f;

        [Header("Paper")]
        [Tooltip("Paper height for a one- or two-line order; longer orders grow the paper.")]
        public float minHeight = 180f;
        [Tooltip("Paper height outside the order text: seal and header above, deadline bar below.")]
        public float textMargin = 108f;

        [Header("Tearing (P4–P6)")]
        [Tooltip("Seconds of holding Tear to rip the slip through. Taps work too.")]
        public float tearHoldSeconds = 1.1f;
        public float tearPerTap = 0.34f;
        public float tearHealPerSecond = 0.4f;

        [Header("Timing")]
        public float readSeconds = 6f;
        public float rereadSeconds = 5f;
        public float crumbleSeconds = 0.9f;
        public float moveSharpness = 9f;

        enum Mode { Hidden, Reading, Corner, Crumbling }

        Mode mode = Mode.Hidden;
        float readUntil, crumbleT, scale = 1f, tilt;
        int clickFrame = -10;
        bool hasSlip, tearable, torn;
        float tearProgress, lastTearInput;

        public bool HasSlip => hasSlip;
        /// <summary>True once the player has ripped the current slip through. Cleared by the next slip.</summary>
        public bool Torn => torn;
        /// <summary>The manager turns tearing off during cutscene beats.</summary>
        public bool TearEnabled { get; set; } = true;
        /// <summary>The slip is in the middle of the screen being read.</summary>
        public bool IsReading => mode == Mode.Reading;

        /// <summary>
        /// True while reading, and for a frame after a click put the slip away. Conditions that listen for the
        /// attack button (P4) ignore presses while this holds, so putting the slip away never counts as an attack.
        /// </summary>
        public bool HoldsPointer => mode == Mode.Reading || Time.frameCount - clickFrame <= 1;

        Vector2 Canvas => ((RectTransform)paper.parent).rect.size;

        Vector2 CenterPosition
        {
            get
            {
                Vector2 size = paper.sizeDelta * readingScale;
                return new Vector2(-(Canvas.x - size.x) * 0.5f, -(Canvas.y - size.y) * 0.5f + readingLift);
            }
        }

        Vector2 HiddenPosition => cornerPosition + new Vector2(720f, 0f);

        void Awake()
        {
            paper.anchoredPosition = HiddenPosition;
            group.alpha = 0f;
            SetDeadline(1f);
        }

        PrescriptData shown;

        void OnEnable() => Lang.Changed += Relabel;
        void OnDisable() => Lang.Changed -= Relabel;

        void Relabel()
        {
            if (shown && hasSlip) SetBody(Lang.Pick(shown.slipTextEn, shown.slipTextTh));
        }

        void SetBody(string text)
        {
            body.text = text;
            float textHeight = body.GetPreferredValues(body.text, paper.sizeDelta.x - 60f, 0f).y;
            paper.sizeDelta = new Vector2(paper.sizeDelta.x, Mathf.Max(minHeight, textHeight + textMargin));
        }

        public void Show(PrescriptData data, int number)
        {
            header.text = $"PRESCRIPT  ·  NO. {number}";
            shown = data;
            SetBody(Lang.Pick(data.slipTextEn, data.slipTextTh));
            SetDeadline(1f);
            hasSlip = true;
            tearable = data.tearable;
            torn = false;
            tearProgress = 0f;
            if (tearHint) tearHint.gameObject.SetActive(tearable);

            // Rise into the middle from a little below, fading in.
            scale = readingScale * 0.92f;
            tilt = 4f;
            paper.anchoredPosition = CenterPosition + new Vector2(0f, -90f);
            group.alpha = 0f;
            Read(readSeconds);
            Sfx.Play(Sfx.Rustle, 0.8f);
        }

        /// <summary>Fraction of the deadline left, 1 → 0. Shown only as the bar's length.</summary>
        public void SetDeadline(float fraction)
        {
            if (deadlineFill) deadlineFill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }

        /// <summary>
        /// A new slip arrives but is never read: it rises, and the scene cuts away before the text can be made out
        /// (ending A's final beat).
        /// </summary>
        public void ShowUnread(int number)
        {
            header.text = $"PRESCRIPT  ·  NO. {number}";
            shown = null;
            body.text = "<alpha=#00>The one who</alpha>";
            if (tearHint) tearHint.gameObject.SetActive(false);
            tearable = false;
            hasSlip = true;
            scale = readingScale * 0.9f;
            tilt = 6f;
            paper.anchoredPosition = CenterPosition + new Vector2(0f, -260f);
            group.alpha = 0f;
            Read(30f);
            Sfx.Play(Sfx.Rustle, 0.9f);
        }

        /// <summary>The Prescript is over. Same for carried out and voided: the paper crumbles away.</summary>
        /// <param name="inView">Snap to the middle first, so the paper sound replaces the hit (treatment B).</param>
        public void Crumble(bool inView = false)
        {
            if (!hasSlip) return;
            if (inView)
            {
                scale = readingScale;
                tilt = 0f;
                paper.anchoredPosition = CenterPosition;
                group.alpha = 1f;
            }
            hasSlip = false;
            mode = Mode.Crumbling;
            crumbleT = 0f;
            Sfx.Play(Sfx.Tear, 0.75f);
        }

        void Read(float seconds)
        {
            mode = Mode.Reading;
            readUntil = Time.time + seconds;
        }

        void ToCorner()
        {
            mode = Mode.Corner;
            Sfx.Play(Sfx.Rustle, 0.35f);
        }

        void UpdateTear()
        {
            bool pressed = input.Tear.WasPressedThisFrame();
            bool held = input.Tear.IsPressed();
            if (pressed || held)
            {
                if (mode != Mode.Reading) Read(rereadSeconds);
                else readUntil = Mathf.Max(readUntil, Time.time + 1.5f);
                if (pressed)
                {
                    tearProgress += tearPerTap;
                    Sfx.Play(Sfx.Tear, 0.35f);
                }
                else tearProgress += Time.deltaTime / tearHoldSeconds;
                lastTearInput = Time.time;
            }
            else if (Time.time - lastTearInput > 0.6f)
            {
                tearProgress = Mathf.MoveTowards(tearProgress, 0f, tearHealPerSecond * Time.deltaTime);
            }
            if (tearProgress >= 1f)
            {
                torn = true;
                tearProgress = 1f;
                Sfx.Play(Sfx.Tear, 1f);
            }
        }

        void Update()
        {
            bool playing = NightRun.Instance == null || NightRun.Instance.State == RunState.Playing;
            if (playing && hasSlip && tearable && !torn && TearEnabled && mode != Mode.Crumbling) UpdateTear();
            if (playing && hasSlip)
            {
                bool toggle = input.Reread.WasPressedThisFrame();
                bool click = mode == Mode.Reading && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
                if (mode == Mode.Corner && toggle)
                {
                    Read(rereadSeconds);
                    Sfx.Play(Sfx.Rustle, 0.6f);
                }
                else if (mode == Mode.Reading && (toggle || click))
                {
                    if (click) clickFrame = Time.frameCount;
                    ToCorner();
                }
            }
            if (mode == Mode.Reading && Time.time > readUntil) ToCorner();

            float dt = Time.unscaledDeltaTime;
            if (mode == Mode.Crumbling)
            {
                // Crushed and torn where it is: it shrinks, twists and falls a little as it fades.
                crumbleT += dt / crumbleSeconds;
                float t = Mathf.Clamp01(crumbleT);
                float ease = t * t;
                paper.localScale = new Vector3(scale * (1f - 0.55f * ease), scale * (1f - 0.75f * ease), 1f);
                paper.localRotation = Quaternion.Euler(0f, 0f, tilt - 24f * ease + Mathf.Sin(t * 40f) * 3f * (1f - t));
                paper.anchoredPosition += new Vector2(0f, -140f * dt * t);
                group.alpha = 1f - Mathf.SmoothStep(0.25f, 1f, t);
                if (t >= 1f)
                {
                    mode = Mode.Hidden;
                    paper.anchoredPosition = HiddenPosition;
                }
                return;
            }

            Vector2 goalPos;
            float goalScale, goalTilt, goalAlpha = 1f;
            switch (mode)
            {
                case Mode.Reading:
                    goalPos = CenterPosition;
                    goalScale = readingScale;
                    goalTilt = 0f;
                    break;
                case Mode.Corner:
                    goalPos = cornerPosition;
                    goalScale = cornerScale;
                    goalTilt = cornerTilt;
                    break;
                default:
                    goalPos = HiddenPosition;
                    goalScale = cornerScale;
                    goalTilt = cornerTilt;
                    goalAlpha = 0f;
                    break;
            }
            float k = 1f - Mathf.Exp(-moveSharpness * dt);
            paper.anchoredPosition = Vector2.Lerp(paper.anchoredPosition, goalPos, k);
            scale = Mathf.Lerp(scale, goalScale, k);
            tilt = Mathf.Lerp(tilt, goalTilt, k);
            float strain = hasSlip ? tearProgress : 0f;
            float shake = strain > 0f ? Mathf.Sin(Time.unscaledTime * 55f) * 1.6f * strain : 0f;
            paper.localScale = new Vector3(scale, scale, 1f);
            paper.localRotation = Quaternion.Euler(0f, 0f, tilt + shake);
            group.alpha = Mathf.MoveTowards(group.alpha, goalAlpha, dt * 4f);
            if (rip) rip.anchorMin = new Vector2(rip.anchorMin.x, 1f - Mathf.Clamp01(strain));
        }
    }
}
