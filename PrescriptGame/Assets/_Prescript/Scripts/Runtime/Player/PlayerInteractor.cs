using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Picks the available <see cref="Interactable"/> nearest the center of view and within reach,
    /// and acts on it when Interact is pressed. The Prescript manager shows its prompt.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] Transform view;
        [SerializeField] ProselyteInput input;
        public float maxAngle = 28f;

        public Interactable Focus { get; private set; }
        public Transform View => view;
        /// <summary>The thing Interact is being held on, if any.</summary>
        public Interactable Holding { get; private set; }
        public float HoldProgress { get; private set; }

        void Update()
        {
            bool playing = NightRun.Instance == null || NightRun.Instance.State == RunState.Playing;
            Focus = playing ? FindFocus() : null;
            if (Holding)
            {
                bool stillThere = playing && Holding.Available && Holding.isActiveAndEnabled
                    && Flat(Holding.FocusPoint - view.position) <= Holding.reach * 1.4f;
                if (!input.Interact.IsPressed() || !stillThere)
                {
                    var h = Holding;
                    Holding = null;
                    HoldProgress = 0f;
                    h.CancelHold();
                    return;
                }
                HoldProgress += Time.deltaTime / Mathf.Max(0.01f, Holding.holdSeconds);
                if (HoldProgress >= 1f)
                {
                    var h = Holding;
                    Holding = null;
                    HoldProgress = 0f;
                    h.Interact();
                }
                return;
            }
            if (Focus && input.Interact.WasPressedThisFrame())
            {
                if (Focus.holdSeconds > 0f)
                {
                    Holding = Focus;
                    HoldProgress = 0f;
                    Focus.BeginHold();
                }
                else Focus.Interact();
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        Interactable FindFocus()
        {
            Interactable best = null;
            float bestAngle = maxAngle;
            Vector3 eye = view.position;
            foreach (var it in Interactable.All)
            {
                if (!it.Available || !it.isActiveAndEnabled) continue;
                Vector3 to = it.FocusPoint - eye;
                float dist = new Vector2(to.x, to.z).magnitude;
                if (dist > it.reach) continue;
                // Judge by where the player is facing, not pitch: looking straight ahead still finds a dog at your feet.
                // Close things are big, so allow a wider angle the nearer they are.
                Vector3 flatForward = new Vector3(view.forward.x, 0f, view.forward.z);
                // Something right at your feet is in reach whichever way you face.
                float angle = dist < 0.6f ? 0f : Vector3.Angle(flatForward, new Vector3(to.x, 0f, to.z)) - Mathf.Lerp(18f, 0f, dist / it.reach);
                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    best = it;
                }
            }
            return best;
        }
    }
}
