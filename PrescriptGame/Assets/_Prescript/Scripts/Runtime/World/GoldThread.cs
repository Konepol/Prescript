using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The faint gold thread from the Proselyte's hand to the active target: the one clear thing under the blindfold.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class GoldThread : MonoBehaviour
    {
        [SerializeField] Transform origin;
        public int segments = 32;
        public float sagPerMeter = 0.04f;
        public float maxSag = 1.2f;
        public float shimmer = 0.02f;
        public float fadeSeconds = 0.6f;

        LineRenderer line;
        Transform target;
        float visible, targetVisible;

        void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = segments;
            line.enabled = false;
        }

        public void SetTarget(Transform t)
        {
            target = t;
            targetVisible = t ? 1f : 0f;
        }

        public void Clear() => targetVisible = 0f;

        void LateUpdate()
        {
            visible = Mathf.MoveTowards(visible, targetVisible, Time.deltaTime / fadeSeconds);
            line.enabled = target && visible > 0.001f;
            if (!line.enabled) return;

            Vector3 a = origin.position + origin.forward * 0.55f - origin.up * 0.3f + origin.right * 0.18f;
            Vector3 b = target.position + Vector3.up * 0.05f;
            float dist = Vector3.Distance(a, b);
            float sag = Mathf.Min(dist * sagPerMeter, maxSag);
            float t0 = Time.time;
            if (line.positionCount != segments) line.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float t = i / (segments - 1f);
                Vector3 p = Vector3.Lerp(a, b, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * sag;
                float wobble = Mathf.Sin(t * 23f + t0 * 3.1f) * shimmer * Mathf.Sin(t * Mathf.PI);
                p += origin.right * wobble;
                line.SetPosition(i, p);
            }
            line.widthMultiplier = visible;
        }
    }
}
