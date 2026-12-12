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

        public PrescriptContext(FirstPersonController player, ViewArms arms, PrescriptManager manager, PlayerInteractor interactor)
        {
            Player = player;
            Arms = arms;
            Manager = manager;
            Interactor = interactor;
        }

        /// <summary>The player's eyes (camera root): for "in view" checks.</summary>
        public Transform Eye => Interactor ? Interactor.View : Player.CameraRoot;

        public Vector3 PlayerPosition => Player.transform.position;
    }

    /// <summary>
    /// Base for every Prescript check (GestureCount, InteractWith, GiveItemToNth, EndureHits, ...).
    /// The manager calls Begin, then Tick every frame until it returns Success or Fail, then End.
    /// </summary>
    public abstract class PrescriptCondition : MonoBehaviour
    {
        protected PrescriptContext Ctx { get; private set; }

        /// <summary>Why the Prescript was voided. For logs and tests only; the player is never told.</summary>
        public string FailReason { get; protected set; } = "";

        /// <summary>Small interaction prompt at the bottom of the screen. Null for none.</summary>
        public virtual string Prompt => null;

        /// <summary>Where the gold thread points now. Default: the step's own target. Null hides the thread.</summary>
        public virtual Transform ThreadTarget(Transform stepTarget) => stepTarget;

        /// <summary>Carried out perfectly (adds 1 Grace on success).</summary>
        public virtual bool Perfect => true;

        public virtual void Begin(PrescriptContext ctx)
        {
            Ctx = ctx;
            FailReason = "";
        }

        public abstract ConditionStatus Tick(float dt);

        /// <summary>Called when the deadline runs out while still running.</summary>
        public virtual ConditionStatus OnDeadline()
        {
            FailReason = "The deadline passed.";
            return ConditionStatus.Fail;
        }

        public virtual void End(bool success) { }
    }
}
