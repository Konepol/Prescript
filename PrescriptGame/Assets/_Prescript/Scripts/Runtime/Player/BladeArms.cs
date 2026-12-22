using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The Maya arms (Art/Maya/build_fp_arms.py) for the sword: the draw from the hip, the slow rise into the
    /// wind-up that follows the gauge, the strike and the sheathe. Lives under the camera and is shown only while
    /// the blade is in play; the old procedural arm hides meanwhile.
    /// The Draw clip's first 17 frames take the blade out to the low guard; frames 17 to 66 rise into the wind-up,
    /// and the gauge's 0–1 scrubs through them. At the top the RaisedHold loop breathes.
    /// </summary>
    public class BladeArms : MonoBehaviour
    {
        [SerializeField] GameObject rig;
        [SerializeField] Transform view;
        [SerializeField] AnimationClip draw, raisedHold, strike, sheathe;
        [Tooltip("Frame of the Draw clip where the blade is out at the low guard, and where the wind-up tops out.")]
        public int guardFrame = 17, topFrame = 66;
        public float drawSeconds = 0.75f;

        enum State { Hidden, Drawing, Raising, Striking, Sheathing, Lowering }
        State state = State.Hidden;
        float t, raise, shownRaise, hold;
        const float Fps = 30f;

        public bool Shown => state != State.Hidden;
        /// <summary>True from the moment the blade starts down until it is put away.</summary>
        public bool Striking => state == State.Striking || state == State.Sheathing;

        /// <summary>The arms' everyday clips (<see cref="ViewArms"/>), paused while the sword is in hand.</summary>
        ClipMotion motion;

        void Awake()
        {
            motion = rig ? rig.GetComponent<ClipMotion>() : null;
            if (rig && !motion)
            {
                var anim = rig.GetComponent<Animator>();
                if (anim) anim.enabled = false;
                rig.SetActive(false);
            }
        }

        /// <summary>The gauge's raise, 0–1: draws the blade if it is not out yet, then lifts it toward the wind-up.</summary>
        public void Raise(float progress)
        {
            raise = Mathf.Clamp01(progress);
            if (state == State.Hidden)
            {
                Sfx.Play(Sfx.Draw, 0.55f);
                state = State.Drawing;
                t = 0f;
                Take();
            }
            else if (state == State.Lowering) state = shownRaise > 0.001f ? State.Raising : State.Drawing;
        }

        /// <summary>The blade comes down from wherever it is raised to, then is put away.</summary>
        public void Strike()
        {
            if (state == State.Hidden) Take();
            state = State.Striking;
            t = 0f;
            Sfx.Play(Sfx.Whoosh, 0.6f);
        }

        /// <summary>Lowered and sheathed without striking.</summary>
        public void Lower()
        {
            if (state == State.Hidden || state == State.Striking || state == State.Sheathing) return;
            state = State.Lowering;
            t = Mathf.Min(drawSeconds, t);
        }

        /// <summary>Gone at once (a cut to black).</summary>
        public void Hide()
        {
            state = State.Hidden;
            if (motion) motion.enabled = true;
            else if (rig) rig.SetActive(false);
            shownRaise = raise = 0f;
        }

        void Take()
        {
            if (motion) motion.enabled = false;
            rig.SetActive(true);
        }

        void LateUpdate()
        {
            if (state == State.Hidden || !rig) return;
            float dt = Time.deltaTime;
            switch (state)
            {
                case State.Drawing:
                    t += dt;
                    Sample(draw, Mathf.Min(t / drawSeconds, 1f) * guardFrame / Fps);
                    if (t >= drawSeconds)
                    {
                        state = State.Raising;
                        shownRaise = 0f;
                    }
                    break;
                case State.Raising:
                    // A touch of lag so the arms carry the blade's weight rather than snap to the knob.
                    shownRaise = Mathf.Lerp(shownRaise, raise, 1f - Mathf.Exp(-dt * 6f));
                    if (shownRaise >= 0.995f)
                    {
                        hold += dt;
                        Sample(raisedHold, hold % raisedHold.length);
                    }
                    else
                    {
                        hold = 0f;
                        Sample(draw, Mathf.Lerp(guardFrame, topFrame, Ease(shownRaise)) / Fps);
                    }
                    break;
                case State.Striking:
                    t += dt;
                    Sample(strike, Mathf.Min(t, strike.length));
                    if (t >= strike.length)
                    {
                        state = State.Sheathing;
                        t = 0f;
                    }
                    break;
                case State.Sheathing:
                    t += dt;
                    Sample(sheathe, Mathf.Min(t, sheathe.length));
                    if (t >= sheathe.length) Hide();
                    break;
                case State.Lowering:
                    // Back down the rise, then the draw played backward puts the blade away.
                    if (shownRaise > 0.001f)
                    {
                        shownRaise = Mathf.MoveTowards(shownRaise, 0f, dt / 1.2f);
                        Sample(draw, Mathf.Lerp(guardFrame, topFrame, Ease(shownRaise)) / Fps);
                        break;
                    }
                    t -= dt;
                    Sample(draw, Mathf.Max(t / drawSeconds, 0f) * guardFrame / Fps);
                    if (t <= 0f)
                    {
                        Sfx.Play(Sfx.Whoosh, 0.15f);
                        Hide();
                    }
                    break;
            }
        }

        // The rise's keys already ease in and out; the gauge's travel is mapped straight onto them.
        static float Ease(float p) => p;

        void Sample(AnimationClip clip, float time)
        {
            if (!clip) return;
            clip.SampleAnimation(rig, time);
            // The arms stay fixed to the view; the clip's small view dip is the camera's business, not theirs.
            if (view) view.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
    }
}
