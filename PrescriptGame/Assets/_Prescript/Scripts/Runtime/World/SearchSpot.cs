using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A place someone could hide: a cupboard whose doors swing open, a curtain that lifts, sacks that shift aside.
    /// Searching it plays the motion once.
    /// </summary>
    public class SearchSpot : MonoBehaviour
    {
        [Tooltip("What moves when searched.")]
        public Transform[] parts = new Transform[0];
        [Tooltip("Local rotation added to each part when open (same order as parts).")]
        public Vector3[] openEuler = new Vector3[0];
        [Tooltip("Local offset added to each part when open.")]
        public Vector3[] openOffset = new Vector3[0];
        public float seconds = 0.45f;

        public bool Opened { get; private set; }

        public void Open()
        {
            if (Opened) return;
            Opened = true;
            StartCoroutine(Animate());
        }

        IEnumerator Animate()
        {
            var startRot = new Quaternion[parts.Length];
            var startPos = new Vector3[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                startRot[i] = parts[i].localRotation;
                startPos[i] = parts[i].localPosition;
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                for (int i = 0; i < parts.Length; i++)
                {
                    Vector3 e = i < openEuler.Length ? openEuler[i] : Vector3.zero;
                    Vector3 o = i < openOffset.Length ? openOffset[i] : Vector3.zero;
                    parts[i].localRotation = startRot[i] * Quaternion.Euler(e * k);
                    parts[i].localPosition = startPos[i] + o * k;
                }
                yield return null;
            }
        }
    }
}
