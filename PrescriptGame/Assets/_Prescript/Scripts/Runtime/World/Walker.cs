using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A Backstreets local walking a set pattern, back and forth along waypoints. Waits rather than
    /// walk into the cloak: they know what it means.
    /// </summary>
    public class Walker : MonoBehaviour
    {
        public Vector3[] path = new Vector3[0];
        public float speed = 1.2f;
        public float startDelay;
        public bool walkOnStart;
        [SerializeField] Transform torso;

        Transform player;
        bool walking, halted;
        int index, dir = 1;
        float stepPhase;
        Vector3 torsoRest;

        void Awake()
        {
            var fpc = FindAnyObjectByType<FirstPersonController>();
            if (fpc) player = fpc.transform;
            if (torso) torsoRest = torso.localPosition;
        }

        void Start()
        {
            if (walkOnStart) Begin();
        }

        /// <summary>Starts the pattern from the first waypoint after <see cref="startDelay"/>.</summary>
        public void Begin()
        {
            StopAllCoroutines();
            StartCoroutine(BeginAfterDelay());
        }

        IEnumerator BeginAfterDelay()
        {
            if (path.Length == 0) yield break;
            transform.position = path[0];
            index = path.Length > 1 ? 1 : 0;
            dir = 1;
            halted = false;
            yield return new WaitForSeconds(startDelay);
            walking = true;
        }

        public void Halt() => halted = true;
        public void Resume() => halted = false;

        void Update()
        {
            bool moving = false;
            if (walking && !halted && path.Length > 1)
            {
                Vector3 goal = path[index];
                Vector3 d = goal - transform.position;
                d.y = 0f;
                bool blocked = player && IsInFront(player.position, 1.5f);
                if (!blocked)
                {
                    float step = speed * Time.deltaTime;
                    if (d.magnitude <= step)
                    {
                        transform.position = new Vector3(goal.x, transform.position.y, goal.z);
                        if (index + dir >= path.Length || index + dir < 0) dir = -dir;
                        index += dir;
                    }
                    else
                    {
                        transform.position += d.normalized * step;
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 300f * Time.deltaTime);
                        moving = true;
                    }
                }
            }

            if (torso)
            {
                stepPhase += Time.deltaTime * (moving ? speed * 4.2f : 0f);
                float bob = moving ? Mathf.Abs(Mathf.Sin(stepPhase)) * 0.04f : 0f;
                torso.localPosition = Vector3.Lerp(torso.localPosition, torsoRest + Vector3.up * bob, 12f * Time.deltaTime);
            }
        }

        bool IsInFront(Vector3 p, float distance)
        {
            Vector3 to = p - transform.position;
            to.y = 0f;
            return to.magnitude < distance && Vector3.Dot(transform.forward, to.normalized) > 0.3f;
        }
    }
}
