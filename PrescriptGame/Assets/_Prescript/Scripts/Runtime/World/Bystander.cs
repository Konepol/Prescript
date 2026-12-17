using UnityEngine;

namespace Prescript
{
    /// <summary>A Backstreets local. Breathes, and on a failed Prescript freezes and stares at the cloak.</summary>
    public class Bystander : MonoBehaviour
    {
        [SerializeField] Transform body;
        public float turnSpeed = 140f;
        [Tooltip("The face they turn on the Proselyte when they stare.")]
        public FaceMood stareMood = FaceMood.Worried;

        Transform stareTarget;
        float restYaw, phase;
        Vector3 bodyScale;

        void Awake()
        {
            restYaw = transform.eulerAngles.y;
            phase = Random.value * 10f;
            if (body) bodyScale = body.localScale;
        }

        public void StareAt(Transform t)
        {
            stareTarget = t;
            FaceDecal.Set(this, stareMood);
        }

        public void Release()
        {
            stareTarget = null;
            FaceDecal.Set(this, FaceMood.Neutral);
        }

        void Update()
        {
            float yaw = restYaw;
            if (stareTarget)
            {
                Vector3 d = stareTarget.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f) yaw = Quaternion.LookRotation(d).eulerAngles.y;
            }
            var goal = Quaternion.Euler(0f, yaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, turnSpeed * Time.deltaTime);

            if (body && !stareTarget)
            {
                float b = 1f + Mathf.Sin((Time.time + phase) * Mathf.PI * 2f * 0.25f) * 0.015f;
                body.localScale = new Vector3(bodyScale.x, bodyScale.y * b, bodyScale.z);
            }
        }
    }
}
