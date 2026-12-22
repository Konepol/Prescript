using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A Backstreets local. Breathes, and on a failed Prescript freezes and stares at the cloak. Given a way out, they
    /// spend the night indoors until the Proselyte comes near, step out of their door to their spot, and walk home
    /// through that same door once the Prescript there is over.
    /// </summary>
    public class Bystander : MonoBehaviour
    {
        [SerializeField] Transform body;
        public float turnSpeed = 140f;
        [Tooltip("The face they turn on the Proselyte when they stare.")]
        public FaceMood stareMood = FaceMood.Worried;

        [Tooltip("From their door to their spot: the door's threshold, the step in front of it, then the way to where they " +
            "stand. Empty: they stand there all night.")]
        public Vector3[] wayOut = new Vector3[0];
        [Tooltip("They step out once the Proselyte is this close to their spot.")]
        public float comeOutDistance = 38f;
        public float walkSpeed = 1.2f;
        [Tooltip("They don't leave while this slip is still theirs to hand over.")]
        public SlipPickup keepUntilTaken;

        Transform stareTarget, player;
        float restYaw, phase, yawVel;
        Vector3 bodyScale;
        Collider[] colliders;
        bool inside, walking, sentHome;

        void Awake()
        {
            restYaw = transform.eulerAngles.y;
            phase = Random.value * 10f;
            if (body) bodyScale = body.localScale;
            colliders = GetComponentsInChildren<Collider>(true);
        }

        void Start()
        {
            if (wayOut.Length < 2) return;
            var fpc = FindAnyObjectByType<FirstPersonController>();
            if (fpc) player = fpc.transform;
            transform.position = wayOut[0];
            SetInside(true);
            StartCoroutine(ComeOut());
        }

        IEnumerator ComeOut()
        {
            while (!sentHome && !(player && Flat(player.position - wayOut[^1]).magnitude < comeOutDistance)) yield return null;
            if (sentHome) yield break;
            SetInside(false);
            yield return Walk(wayOut, 1, wayOut.Length);
        }

        /// <summary>Back through their own door once the moment has passed: after delay, and once their slip is taken.</summary>
        public void GoHome(float delay)
        {
            if (wayOut.Length < 2 || sentHome) return;
            sentHome = true;
            if (inside) return;
            StartCoroutine(Home(delay));
        }

        IEnumerator Home(float delay)
        {
            yield return new WaitForSeconds(delay);
            while (walking || (keepUntilTaken && !keepUntilTaken.Taken)) yield return null;
            Release();
            var back = (Vector3[])wayOut.Clone();
            System.Array.Reverse(back);
            yield return Walk(back, 0, back.Length);
            SetInside(true);
        }

        IEnumerator Walk(Vector3[] path, int from, int to)
        {
            walking = true;
            float speed = 0f;
            for (int i = from; i < to; i++)
            {
                bool last = i == to - 1;
                while (true)
                {
                    float dt = Time.deltaTime;
                    Vector3 d = Flat(path[i] - transform.position);
                    if (d.magnitude < 0.06f) break;
                    float want = last ? Mathf.Min(walkSpeed, Mathf.Sqrt(2f * 2.4f * Mathf.Max(0f, d.magnitude - 0.04f))) : walkSpeed;
                    speed = Mathf.MoveTowards(speed, want, 2.6f * dt);
                    transform.position += d.normalized * Mathf.Min(Mathf.Max(speed, 0.12f) * dt, d.magnitude);
                    float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, Quaternion.LookRotation(d).eulerAngles.y, ref yawVel, 0.16f, 480f, dt);
                    transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    yield return null;
                }
            }
            walking = false;
        }

        void SetInside(bool value)
        {
            inside = value;
            foreach (Transform c in transform) c.gameObject.SetActive(!value);
            foreach (var c in colliders) if (c) c.enabled = !value;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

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
            if (inside || walking) return;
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
