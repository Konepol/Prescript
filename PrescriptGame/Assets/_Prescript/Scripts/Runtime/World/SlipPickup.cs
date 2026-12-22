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
        [Tooltip("The ring the gold thread ends at while this slip waits, centred on the slip.")]
        public float ringRadius = 2.5f;

        [Header("Highlight when near")]
        [SerializeField] Renderer paper;
        [SerializeField] Light glow;
        [Tooltip("A small gold lozenge that turns above the slip.")]
        [SerializeField] Transform marker;
        public float highlightRadius = 8f;
        [Tooltip("The lozenge shows from this far, held at the same size on screen, so it can be spotted down a street.")]
        public float markerRadius = 45f;
        public float glowIntensity = 2.2f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        Transform viewer;
        float shine, near = 1f, seen, far = 1f;
        Vector3 markerScale;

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
            block = new MaterialPropertyBlock();
            // Unity strips the emission keyword from materials whose emission is black, so turn it back on here.
            if (paper) paper.material.EnableKeyword("_EMISSION");
            if (marker)
            {
                // Free of the holder's scale (a dog's body, a passerby), so the lozenge never stretches.
                marker.SetParent(null, true);
                markerScale = new Vector3(0.17f, 0.17f, 0.03f);
                marker.gameObject.SetActive(false);
            }
            if (glow) glow.enabled = false;
        }

        void Update()
        {
            if (!viewer && Camera.main) viewer = Camera.main.transform;
            float goal = 0f, seenGoal = 0f;
            if (Armed && viewer)
            {
                float d = Vector3.Distance(viewer.position, transform.position);
                seenGoal = Mathf.InverseLerp(markerRadius, markerRadius * 0.8f, d);
                far = Mathf.Max(1f, d / 5f);
                goal = Mathf.InverseLerp(highlightRadius, highlightRadius * 0.45f, d);
                // Up close it is already found: the glow dims so the slip itself can be read, the marker stays.
                near = Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(1.2f, 3.2f, d));
            }
            shine = Mathf.MoveTowards(shine, goal, Time.deltaTime * 2f);
            seen = Mathf.MoveTowards(seen, seenGoal, Time.deltaTime * 2f);
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 3.2f);
            if (paper)
            {
                paper.GetPropertyBlock(block);
                block.SetColor(EmissionId, Palette.HDR(Palette.Gold, 0.9f * shine * pulse * near));
                paper.SetPropertyBlock(block);
            }
            if (glow)
            {
                glow.enabled = shine > 0.01f;
                glow.intensity = glowIntensity * shine * pulse * near;
            }
            if (marker)
            {
                bool show = seen > 0.01f;
                if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
                if (show)
                {
                    // Past 5 m it grows with distance, so it keeps the size it has at 5 m on screen.
                    marker.localScale = markerScale * (seen * far);
                    marker.position = transform.position + Vector3.up * (0.45f + 0.1f * far + 0.06f * Mathf.Sin(Time.time * 2f));
                    marker.rotation = Quaternion.Euler(0f, Time.time * 90f, 45f);
                }
            }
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

        void OnDestroy()
        {
            if (marker) Destroy(marker.gameObject);
        }

        void OnTake(Interactable _)
        {
            Taken = true;
            Disarm();
            if (ViewArms.Current) ViewArms.Current.TakeSlip();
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
