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
