using UnityEngine;

namespace Prescript
{
    /// <summary>A marked spot on the ground. Shows a faint gold ring while a Prescript needs it.</summary>
    public class PrescriptZone : MonoBehaviour
    {
        public float radius = 1.6f;
        [SerializeField] LineRenderer ring;

        void Awake()
        {
            SetHighlighted(false);
        }

        public bool Contains(Vector3 worldPos)
        {
            Vector3 d = worldPos - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= radius * radius;
        }

        public void SetHighlighted(bool on)
        {
            if (ring) ring.enabled = on;
        }

        void Update()
        {
            if (ring && ring.enabled)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * Mathf.PI * 2f * 0.5f);
                ring.widthMultiplier = 0.05f * pulse;
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Palette.Gold;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
