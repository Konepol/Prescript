using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A soft light from the player's side that comes up while the view is held on someone (a story line), so
    /// their face images read even in the night streets, and fades away after.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class SpeakerFill : MonoBehaviour
    {
        [SerializeField] FirstPersonController player;
        public float intensity = 0.55f;
        public float fadeSeconds = 0.6f;

        Light fill;

        void Awake()
        {
            fill = GetComponent<Light>();
            fill.intensity = 0f;
            fill.enabled = false;
        }

        void LateUpdate()
        {
            float goal = player && player.LookTarget ? intensity : 0f;
            fill.intensity = Mathf.MoveTowards(fill.intensity, goal, intensity / fadeSeconds * Time.deltaTime);
            fill.enabled = fill.intensity > 0.001f;
            if (fill.enabled && player.LookTarget)
            {
                // Sit between the eye and the speaker, a little up and to the side, so the light lands on the face.
                Vector3 eye = transform.parent ? transform.parent.position : transform.position;
                Vector3 to = player.LookTarget.position - eye;
                transform.position = eye + to * 0.45f + Vector3.up * 0.25f + Vector3.Cross(Vector3.up, to.normalized) * 0.3f;
            }
        }
    }
}
