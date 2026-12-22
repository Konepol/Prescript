using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Raising the blade for a strike (P5, P6). Holding Attack grabs the knob of the gauge and dragging the mouse up
    /// pulls it up the track. It is stiff: the knob trails the pull and never rises faster than one track in
    /// <see cref="minSeconds"/>, so a full raise takes five to ten seconds however hard the mouse is pushed.
    /// Let go at the top and the blade comes down. Let go lower than <see cref="holdAbove"/> and the knob sinks back
    /// on its own; if it sinks all the way, the blade is lowered and the Prescript is not carried out. Above that it
    /// stays where it was left. Twenty seconds without a hand on the gauge and the moment is taken from you; once the
    /// pulling has begun, only the seconds the knob spends sinking count, and taking hold again starts them over.
    /// </summary>
    public class BladeDraw
    {
        public float minSeconds = 6.5f;
        public float holdAbove = 0.7f;
        public float sinkSeconds = 9f;
        public float idleSeconds = 20f;
        [Tooltip("Track lengths per pixel of mouse travel.")]
        public float pull = 1f / 520f;
        [Tooltip("How far the pull may run ahead of the knob (track lengths): the slack in the line.")]
        public float slack = 0.05f;

        /// <summary>0 at the bottom of the track, 1 at the top.</summary>
        public float Progress { get; private set; }
        public bool Grabbed { get; private set; }
        /// <summary>True for the one frame the knob is let go at the top: the strike.</summary>
        public bool Struck { get; private set; }
        /// <summary>The knob sank back to the bottom after being raised: the blade was lowered.</summary>
        public bool Lowered { get; private set; }
        /// <summary>The gauge was left alone for <see cref="idleSeconds"/>.</summary>
        public bool Abandoned { get; private set; }
        /// <summary>Seconds since the player last had a hand on the gauge.</summary>
        public float Idle { get; private set; }
        /// <summary>The pull's strain, 0–1: how far the hand is ahead of the knob (for the knob's shake and sound).</summary>
        public float Strain { get; private set; }
        public bool AtTop => Progress >= 0.995f;
        /// <summary>The player has taken hold of the gauge at least once.</summary>
        public bool Begun => Grabbed || peak > 0.002f;
        /// <summary>Let go below <see cref="holdAbove"/>: the knob is sinking back.</summary>
        public bool Sinking => !Grabbed && Progress > 0f && Progress < holdAbove;
        /// <summary>The deadline stands still from the first pull, and only runs while the knob sinks.</summary>
        public DeadlineClock Clock => !Begun || Lowered || Abandoned ? DeadlineClock.Running : Sinking ? DeadlineClock.Draining : DeadlineClock.Held;

        float target, peak;
        bool blocked;

        public void Reset()
        {
            Progress = target = peak = 0f;
            Grabbed = Struck = Lowered = Abandoned = blocked = false;
            Idle = Strain = 0f;
        }

        /// <summary>
        /// Shows the gauge and moves the arms to match: the blade comes out at the first pull and follows the knob;
        /// sunk back to nothing, it is put away. The view holds still while the knob is held.
        /// </summary>
        public void Present(PrescriptContext ctx, bool visible)
        {
            var gauge = BladeGauge.Get();
            gauge.Show(visible && !Lowered && !Abandoned);
            gauge.Set(Progress, Strain);
            var sword = ctx.Arms.Sword;
            if (sword)
            {
                if (Struck || sword.Striking) { }
                else if (Progress > 0.002f || Grabbed) sword.Raise(Progress);
                else if (sword.Shown) sword.Lower();
            }
            else ctx.Arms.BladeRaise = Progress;
            ctx.Player.LookLocked = Grabbed;
        }

        /// <summary>The gauge goes away and the view is free again.</summary>
        public void Close(PrescriptContext ctx)
        {
            BladeGauge.Get().Show(false);
            ctx.Player.LookLocked = false;
        }

        /// <summary>
        /// Left standing too long: the moment is taken. The gauge goes, the blade is lowered, the view turns to
        /// <paramref name="who"/>, who draws and winds up slowly at <paramref name="facing"/>, and the eyes close.
        /// </summary>
        public static IEnumerator TakenFromYou(PrescriptContext ctx, Actor who, Transform facing)
        {
            BladeGauge.Get().Show(false);
            if (ctx.Arms.Sword) ctx.Arms.Sword.Lower();
            ctx.Arms.BladeRaise = 0f;
            ctx.Player.LookLocked = false;
            ctx.Player.MoveLocked = true;
            who.StopMoving();
            who.Face(facing);
            ctx.Player.LookTarget = who.HeadTransform;
            yield return new WaitForSeconds(0.9f);
            who.Mood(FaceMood.Stern);
            who.WindUp();
            yield return new WaitForSeconds(3.6f);
            if (ctx.Fx) yield return ctx.Fx.CloseEyes(3.2f);
            yield return new WaitForSeconds(0.8f);
        }

        /// <param name="active">False while the gauge is not offered (out of reach): the knob only sinks.</param>
        public void Update(PrescriptContext ctx, float dt, bool active = true)
        {
            Struck = false;
            if (Lowered || Abandoned) return;
            var attack = ctx.Input.Attack;
            bool pressed = active && attack.IsPressed();
            bool slipHolds = ctx.Slip && ctx.Slip.HoldsPointer;
            Vector2 mouse = ctx.Input.LookMouse.ReadValue<Vector2>();
            Vector2 stick = ctx.Input.LookStick.ReadValue<Vector2>();

            // A press that starts on the slip belongs to the slip until it is let go.
            if (!pressed) blocked = false;
            else if (!Grabbed && slipHolds) blocked = true;
            bool was = Grabbed;
            Grabbed = pressed && !blocked;

            if (Grabbed)
            {
                if (!was) target = Progress;
                float dy = mouse.y * pull + stick.y * dt * 0.6f;
                target = Mathf.Clamp(target + dy, Mathf.Max(0f, Progress - 0.3f), Mathf.Min(1f, Progress + slack));
                float gap = target - Progress;
                // Stiff: the knob closes on the pull slowly, and never faster than the cap upward.
                float rate = gap > 0f ? Mathf.Min(gap * 5f, 1f / minSeconds) : Mathf.Max(gap * 4f, -0.5f);
                Progress = Mathf.Clamp01(Progress + rate * dt);
                Strain = Mathf.Clamp01(gap / slack);
            }
            else
            {
                Strain = 0f;
                if (was && Progress >= 0.995f)
                {
                    Struck = true;
                    return;
                }
                if (Progress < holdAbove && Progress > 0f)
                {
                    Progress = Mathf.Max(0f, Progress - dt / sinkSeconds);
                    if (Progress <= 0f && peak > 0.08f) Lowered = true;
                }
                target = Progress;
            }
            peak = Mathf.Max(peak, Progress);

            // Looking about while the blade waits is still hesitating: only a hand on the gauge counts.
            bool touched = attack.IsPressed() || attack.WasReleasedThisFrame();
            Idle = touched || !active || (Begun && !Sinking) ? 0f : Idle + dt;
            if (Idle >= idleSeconds) Abandoned = true;
        }
    }
}
