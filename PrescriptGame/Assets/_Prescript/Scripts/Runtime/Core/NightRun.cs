using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Prescript
{
    public enum RunState { Title, Playing, Paused, Ended }

    /// <summary>
    /// The one owner of run state: title, playing, paused, ended. Grace, fail count and play time live here,
    /// and every other system (UI, Prescripts, audio) listens to <see cref="StateChanged"/>.
    /// </summary>
    public class NightRun : MonoBehaviour
    {
        public static NightRun Instance { get; private set; }

        [SerializeField] ProselyteInput input;

        public RunState State { get; private set; } = RunState.Title;
        public event Action<RunState> StateChanged;

        /// <summary>Hidden score, one point per Prescript carried out perfectly (0–6).</summary>
        public int Grace { get; private set; }
        /// <summary>Prescripts voided this night (not carried out). Drives the replacement tiers and the weather.</summary>
        public int FailCount { get; private set; }
        public int Fulfilled { get; private set; }
        public float PlayTime { get; private set; }
        public string EndingTitle { get; private set; } = "";
        public string EndingNote { get; private set; } = "";

        RunState stateBeforePause;

        /// <summary>Set by the main menu (and by Begin again) so the hub goes straight into the night.</summary>
        public static bool SkipTitle;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            SetState(RunState.Title);
        }

        void Update()
        {
            switch (State)
            {
                case RunState.Title:
                    if (SkipTitle) { SkipTitle = false; BeginNight(); }
                    else if (ProselyteInput.KeyPressed(Key.L)) Lang.Toggle();
                    else if (ProselyteInput.AnyKeyPressed()) BeginNight();
                    break;
                case RunState.Playing:
                    PlayTime += Time.deltaTime;
                    if (input.Pause.WasPressedThisFrame()) PauseRun();
                    break;
                case RunState.Paused:
                    if (input.Pause.WasPressedThisFrame()) ResumeRun();
                    else if (ProselyteInput.KeyPressed(Key.R)) Restart();
                    else if (ProselyteInput.KeyPressed(Key.Q)) Quit();
                    else if (ProselyteInput.KeyPressed(Key.L)) Lang.Toggle();
                    break;
                case RunState.Ended:
                    if (input.Confirm.WasPressedThisFrame()) Restart();
                    break;
            }
        }

        public void RecordResult(bool success, bool perfect)
        {
            if (success)
            {
                Fulfilled++;
                if (perfect) Grace++;
            }
            else
            {
                FailCount++;
            }
        }

        /// <summary>An extra fail with no Prescript of its own: tearing the slip at P4 counts as two.</summary>
        public void AddFail() => FailCount++;

        /// <summary>Title → Playing. The Prescript manager starts the intro on this transition.</summary>
        public void BeginNight()
        {
            if (State != RunState.Title) return;
            SetState(RunState.Playing);
        }

        public void PauseRun()
        {
            if (State != RunState.Playing) return;
            stateBeforePause = State;
            Time.timeScale = 0f;
            SetState(RunState.Paused);
        }

        public void ResumeRun()
        {
            if (State != RunState.Paused) return;
            Time.timeScale = 1f;
            SetState(stateBeforePause);
        }

        public void EndRun(string title, string note)
        {
            if (State == RunState.Ended) return;
            EndingTitle = title;
            EndingNote = note;
            SetState(RunState.Ended);
        }

        /// <summary>Reloads the scene: a clean night. Nothing static carries run state.</summary>
        public void Restart()
        {
            Time.timeScale = 1f;
            SkipTitle = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Back to the main menu when the build has one in front of the hub; otherwise out of the game.</summary>
        public void Quit()
        {
            int here = SceneManager.GetActiveScene().buildIndex;
            if (here > 0)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(0);
                return;
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void SetState(RunState s)
        {
            State = s;
            bool locked = s == RunState.Playing;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            StateChanged?.Invoke(s);
        }
    }
}
