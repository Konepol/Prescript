using System;
using UnityEngine;
using UnityEngine.Events;

namespace Prescript
{
    /// <summary>
    /// A Prescript waiting in the world: pinned in a mailbox, tied to a collar, held out by a passerby.
    /// The Index delivers in any way it likes; the player has to find the slip and take it.
    /// </summary>
    [RequireComponent(typeof(Interactable))]
    public class SlipPickup : MonoBehaviour
    {
        public string prompt = "[E] Take the slip";
        [Tooltip("The paper that shows while the slip waits here.")]
        [SerializeField] GameObject visual;
        [Tooltip("The area the gold thread leads to if the player is lost. Not the slip itself.")]
        public Transform area;
        public float areaRadius = 12f;

        public Interactable Interactable { get; private set; }
        public bool Armed { get; private set; }
        public bool Taken { get; private set; }

        public event Action<SlipPickup> TakenEvent;
        [Tooltip("When the slip starts waiting here (the dog sits so its collar can be reached).")]
        public UnityEvent onArmed = new UnityEvent();

        void Awake()
        {
            Interactable = GetComponent<Interactable>();
            if (visual) visual.SetActive(false);
        }

        public void Arm()
        {
            if (Armed) return;
            Armed = true;
            Taken = false;
            Interactable.prompt = prompt;
            Interactable.Available = true;
            Interactable.Interacted += OnTake;
            if (visual) visual.SetActive(true);
            onArmed.Invoke();
        }

        void OnTake(Interactable _)
        {
            Taken = true;
            Disarm();
            Sfx.Play(Sfx.Rustle, 0.5f);
            TakenEvent?.Invoke(this);
        }

        public void Disarm()
        {
            if (!Armed) return;
            Armed = false;
            Interactable.Interacted -= OnTake;
            Interactable.Available = false;
            if (visual) visual.SetActive(false);
        }
    }
}
