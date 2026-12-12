using UnityEngine;

namespace Prescript
{
    /// <summary>Nothing is statuary: a slow breathe on placeholder figures.</summary>
    public class IdleBreathe : MonoBehaviour
    {
        public float frequency = 0.25f;
        public float amount = 0.015f;

        Vector3 baseScale;
        float phase;

        void Awake()
        {
            baseScale = transform.localScale;
            phase = Random.value * 10f;
        }

        void Update()
        {
            float b = 1f + Mathf.Sin((Time.time + phase) * Mathf.PI * 2f * frequency) * amount;
            transform.localScale = new Vector3(baseScale.x, baseScale.y * b, baseScale.z);
        }
    }
}
