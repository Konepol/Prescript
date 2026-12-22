using System.Collections;
using UnityEngine;

namespace Prescript
{
    public enum ConditionStatus { Running, Success, Fail }

    /// <summary>What a condition can reach while it judges the player.</summary>
    public class PrescriptContext
    {
        public readonly FirstPersonController Player;
        public readonly ViewArms Arms;
        public readonly PrescriptManager Manager;
        public readonly PlayerInteractor Interactor;
        public readonly SlipUI Slip;
        public readonly ShellUI Shell;
        public readonly ScreenFx Fx;

        public PrescriptContext(FirstPersonController player, ViewArms arms, PrescriptManager manager, PlayerInteractor interactor,
            SlipUI slip = null, ShellUI shell = null, ScreenFx fx = null)
        {
            Player = player;
            Arms = arms;
            Manager = manager;
            Interactor = interactor;
            Slip = slip;
            Shell = shell;
            Fx = fx;
        }

        public ProselyteInput Input => Player.Input;

        /// <summary>The player's eyes (camera root): for "in view" checks.</summary>
        public Transform Eye => Interactor ? Interactor.View : Player.CameraRoot;

        public Vector3 PlayerPosition => Player.transform.position;
    }

    /// <summary>
    /// Holding Attack draws and raises the blade; letting go once it is fully raised strikes (<see cref="Struck"/>).
    /// Letting go earlier lowers it again and sheathes it. A press only counts if it began while the slip was not being read,
    /// so the click that puts the slip away never raises the blade.
    /// </summary>
    public class AttackHold
    {
        public float Held { get; private set; }
        /// <summary>True from the first counted press until the Prescript ends.</summary>
        public bool Touched { get; private set; }
        /// <summary>True for the one frame the button is let go with the blade fully raised: the strike.</summary>
        public bool Struck { get; private set; }
        bool armed, blocked;

        public void Reset()
        {
            Held = 0f;
            Touched = false;
            Struck = false;
            armed = blocked = false;
        }

        /// <summary>Returns how far the blade is raised, 0–1, against holdSeconds.</summary>
        public float Update(PrescriptContext ctx, float holdSeconds, float dt)
        {
            var attack = ctx.Input.Attack;
            bool slipHolds = ctx.Slip && ctx.Slip.HoldsPointer;
            // A press that starts on the slip (reading it, or the click that puts it away) belongs to the slip
            // until the button is let go; any other held press raises the blade.
            Struck = false;
            if (!attack.IsPressed())
            {
                if (armed && Held >= holdSeconds)
                {
                    Struck = true;
                    Held = 0f;
                }
                armed = false;
                blocked = false;
            }
            else if (!armed && slipHolds) blocked = true;
            else if (!blocked) armed = true;
            if (armed)
            {
                Touched = true;
                Held += dt;
            }
            else Held = Mathf.MoveTowards(Held, 0f, dt * 3f);
            float raise = Mathf.Clamp01(Held / Mathf.Max(0.01f, holdSeconds));
            ctx.Arms.BladeRaise = raise;
            return raise;
        }
    }

    /// <summary>
    /// Base for every Prescript check (GestureCount, InteractWith, GiveItemToNth, EndureHits, ...).
    /// The manager calls Begin, then Tick every frame until it returns Success or Fail, then End.
    /// </summary>
    public enum DeadlineClock { Running, Held, Draining }

    public abstract class PrescriptCondition : MonoBehaviour
    {
        protected PrescriptContext Ctx { get; private set; }

        /// <summary>Why the Prescript was voided. For logs and tests only; the player is never told.</summary>
        public string FailReason { get; protected set; } = "";

        /// <summary>Small interaction prompt at the bottom of the screen. Null for none.</summary>
        public virtual string Prompt => null;

        /// <summary>
        /// The area a lost player is guided to right now. Default: the step's area. Override only when the
        /// Prescript moves to another area partway (carry the loaf to the yard gate). Never the answer itself.
        /// </summary>
        public virtual Transform GuideArea(Transform stepArea) => stepArea;

        /// <summary>Carried out by a clever literal reading rather than the intended one.</summary>
        public virtual bool Loophole => false;

        /// <summary>Carried out perfectly (adds 1 Grace on success).</summary>
        public virtual bool Perfect => true;

        public virtual void Begin(PrescriptContext ctx)
        {
            Ctx = ctx;
            FailReason = "";
        }

        /// <summary>The view turns to someone for a moment (they speak, they hand something over), then lets go.</summary>
        protected void TurnTo(Component who, float seconds)
        {
            if (!who) return;
            var point = who.transform.Find("Torso/LookPoint") ?? who.transform;
            StartCoroutine(TurnToRoutine(point, seconds));
        }

        IEnumerator TurnToRoutine(Transform point, float seconds)
        {
            Ctx.Player.LookTarget = point;
            yield return new WaitForSeconds(seconds);
            if (Ctx.Player.LookTarget == point) Ctx.Player.LookTarget = null;
        }

        /// <summary>The seller turns to the Proselyte, the view turns to them, and the loaf is handed over.</summary>
        protected void HandedOverBy(Interactable seller)
        {
            var actor = seller.GetComponent<Actor>();
            if (actor)
            {
                actor.FacePoint(Ctx.PlayerPosition);
                actor.Beam(2.5f);
            }
            TurnTo(seller, 1.3f);
        }

        public abstract ConditionStatus Tick(float dt);

        /// <summary>Called when the deadline runs out while still running.</summary>
        /// <summary>
        /// How the deadline runs now. Held: it stands still. Draining: it runs from where it stood when it was first
        /// held, and goes back there the moment it is held again.
        /// </summary>
        public virtual DeadlineClock Clock => DeadlineClock.Running;

        public virtual ConditionStatus OnDeadline()
        {
            FailReason = "The deadline passed.";
            return ConditionStatus.Fail;
        }

        public virtual void End(bool success) { }

        /// <summary>
        /// Plays after End, before the next slip: the consequence the world shows (a strike into gauze, shadows on a wall).
        /// The manager waits for it.
        /// </summary>
        public virtual IEnumerator Aftermath(bool success)
        {
            yield break;
        }
    }
}
