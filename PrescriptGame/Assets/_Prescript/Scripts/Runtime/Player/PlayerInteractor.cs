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

        void Update()
        {
            bool playing = NightRun.Instance == null || NightRun.Instance.State == RunState.Playing;
            Focus = playing ? FindFocus() : null;
            if (Focus && input.Interact.WasPressedThisFrame()) Focus.Interact();
        }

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
                float angle = Vector3.Angle(flatForward, new Vector3(to.x, 0f, to.z)) - Mathf.Lerp(18f, 0f, dist / it.reach);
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
