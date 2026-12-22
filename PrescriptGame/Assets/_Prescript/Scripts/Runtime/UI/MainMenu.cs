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
            else if (ProselyteInput.KeyPressed(Key.Enter) || ProselyteInput.KeyPressed(Key.NumpadEnter) || ProselyteInput.KeyPressed(Key.Space)
                     || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                     || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame)))
                StartCoroutine(Begin());
        }

        void Show()
        {
            if (options) options.text = Lang.Thai ? "[ENTER] เริ่ม        [Q] ออก" : "[ENTER] BEGIN        [Q] QUIT";
            if (options) options.characterSpacing = Lang.Thai ? 0f : 18f;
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
