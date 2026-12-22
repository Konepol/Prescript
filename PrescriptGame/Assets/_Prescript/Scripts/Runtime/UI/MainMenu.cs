using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Prescript
{
    /// <summary>
    /// The first scene: the title slip over the Backstreets at night. Enter begins the night in the hub, L switches the
    /// language, Q quits.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] TextMeshProUGUI options;
        [SerializeField] TextMeshProUGUI language;
        [SerializeField] string hubScene = "Hub";
        [SerializeField, Min(0.1f)] float fadeSeconds = 0.8f;

        bool leaving;

        void OnEnable() => Lang.Changed += Show;
        void OnDisable() => Lang.Changed -= Show;

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (group) group.alpha = 0f;
            Show();
        }

        void Update()
        {
            if (leaving) return;
            if (group) group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / fadeSeconds);
            if (ProselyteInput.KeyPressed(Key.L)) Lang.Toggle();
            else if (ProselyteInput.KeyPressed(Key.Q) || ProselyteInput.KeyPressed(Key.Escape)) Quit();
            else if (ProselyteInput.KeyPressed(Key.Digit5) || ProselyteInput.KeyPressed(Key.Digit6))
            {
                // For showing the game: straight to the punishment (P5) or the final choice (P6) and its two endings.
                PrescriptManager.StartAtSlot = ProselyteInput.KeyPressed(Key.Digit5) ? 4 : 5;
                StartCoroutine(Begin());
            }
            else if (ProselyteInput.KeyPressed(Key.Enter) || ProselyteInput.KeyPressed(Key.NumpadEnter) || ProselyteInput.KeyPressed(Key.Space)
                     || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                     || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame)))
                StartCoroutine(Begin());
        }

        // The menu's fixed labels (the disclaimer) with an entry in ThaiText, by their English.
        readonly System.Collections.Generic.Dictionary<TMP_Text, (string en, float spacing)> labels = new();

        void Show()
        {
            if (labels.Count == 0)
                foreach (var t in GetComponentsInChildren<TMP_Text>(true))
                    if (t && t != options && t != language && ThaiText.Map.ContainsKey(t.text)) labels[t] = (t.text, t.characterSpacing);
            if (labels.Count == 0 && group)
                foreach (var t in group.GetComponentsInChildren<TMP_Text>(true))
                    if (t && t != options && t != language && ThaiText.Map.ContainsKey(t.text)) labels[t] = (t.text, t.characterSpacing);
            foreach (var kv in labels)
            {
                if (!kv.Key) continue;
                kv.Key.text = Lang.T(kv.Value.en);
                kv.Key.characterSpacing = Lang.Thai ? 0f : kv.Value.spacing;
            }
            if (options) options.text = Lang.Thai ? "[ENTER] เริ่ม    [5] ข้ามไป P5    [6] ข้ามไปตอนจบ    [Q] ออก"
                                                  : "[ENTER] BEGIN    [5] TO P5    [6] TO THE END    [Q] QUIT";
            if (options) options.characterSpacing = Lang.Thai ? 0f : 6f;
            if (language) language.text = Lang.KeyHint;
        }

        IEnumerator Begin()
        {
            leaving = true;
            Sfx.Play(Sfx.Stamp, 0.6f);
            var load = SceneManager.LoadSceneAsync(hubScene);
            load.allowSceneActivation = false;
            while (group && group.alpha > 0f)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime / fadeSeconds);
                yield return null;
            }
            while (load.progress < 0.9f) yield return null;
            NightRun.SkipTitle = true;
            load.allowSceneActivation = true;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
