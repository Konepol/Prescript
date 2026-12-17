using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Something the Proselyte can act on with Interact: a person, the dog, a counter.
    /// Only offered while <see cref="Available"/>; a Prescript turns its targets on and off.
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        public string prompt = "[E] Interact";
        [Tooltip("Point the player must look at and be near, relative to this object.")]
        public Vector3 focusOffset = new Vector3(0f, 1.2f, 0f);
        public float reach = 2.3f;
        public bool Available { get; set; }

        public event Action<Interactable> Interacted;

        [Tooltip("0: a press acts at once. Above 0: Interact must be held this long (holding a loaf out).")]
        public float holdSeconds;
        /// <summary>Interact started being held on this (only when <see cref="holdSeconds"/> &gt; 0).</summary>
        public event Action<Interactable> HoldBegan;
        /// <summary>The hold was let go or broken off before it finished.</summary>
        public event Action<Interactable> HoldCancelled;
        public void BeginHold() => HoldBegan?.Invoke(this);
        public void CancelHold() => HoldCancelled?.Invoke(this);

        static readonly List<Interactable> all = new List<Interactable>();
        public static IReadOnlyList<Interactable> All => all;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public Vector3 FocusPoint => transform.TransformPoint(focusOffset);

        public void Interact() => Interacted?.Invoke(this);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Palette.Gold;
            Gizmos.DrawWireSphere(FocusPoint, 0.15f);
        }
    }
}
