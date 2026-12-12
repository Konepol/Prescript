using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The Thumb soldiers of P4. They close around the Proselyte and take turns striking. Every blow lands as
    /// treatment E on the screen and shoves the body back toward where the street began. Never shown as wounds.
    /// </summary>
    public class ThumbBeaters : MonoBehaviour
    {
        public Actor[] soldiers = new Actor[0];
        public Transform[] posts = new Transform[0];
        public float minInterval = 1.5f;
        public float maxInterval = 2.3f;
        public float knockback = 4.2f;
        [Tooltip("How far around the player the soldiers keep while not striking.")]
        public float ringRadius = 2.4f;

        FirstPersonController player;
        ScreenFx fx;
        Vector3 pushDir;
        float pushScale = 1f;
        bool active;
        Coroutine loop;
        int next;

        public bool Active => active;
        public int Hits { get; private set; }

        /// <summary>Starts the beating. pushDirection: where the blows drive the body (back toward the start).</summary>
        public void Begin(FirstPersonController target, ScreenFx screen, Vector3 pushDirection, float pushMultiplier = 1f)
        {
            player = target;
            fx = screen;
            pushDir = new Vector3(pushDirection.x, 0f, pushDirection.z).normalized;
            pushScale = pushMultiplier;
            active = true;
            Hits = 0;
            for (int i = 0; i < soldiers.Length; i++) Escort(i);
            if (loop != null) StopCoroutine(loop);
            loop = StartCoroutine(Beat());
        }

        void Escort(int i)
        {
            float angle = (i + 0.5f) / Mathf.Max(1, soldiers.Length) * 300f - 150f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * ringRadius;
            soldiers[i].Follow(player.transform, offset, 5f);
            soldiers[i].Face(player.transform);
        }

        IEnumerator Beat()
        {
            yield return new WaitForSeconds(0.8f);
            while (active)
            {
                if (soldiers.Length == 0) yield break;
                var s = soldiers[next % soldiers.Length];
                int index = next % soldiers.Length;
                next++;
                // Step in close on its own side, swing, step back out.
                Vector3 side = Flat(s.transform.position - player.transform.position);
                if (side.sqrMagnitude < 0.01f) side = -player.transform.forward;
                Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f)) * side.normalized * 0.95f;
                s.Follow(player.transform, local, 6f);
                yield return new WaitForSeconds(0.45f);
                if (!active) break;
                s.Lunge();
                yield return new WaitForSeconds(0.12f);
                if (!active) break;
                Hits++;
                if (fx) fx.Hit(Random.Range(0.75f, 1f));
                Vector3 shove = pushDir * knockback + Flat(player.transform.position - s.transform.position).normalized * 1.2f;
                player.Push(shove * pushScale);
                yield return new WaitForSeconds(0.35f);
                if (active) Escort(index);
                yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
            }
        }

        /// <summary>Success: the soldiers laugh and step aside.</summary>
        public void LaughAndStepAside()
        {
            Stop();
            for (int i = 0; i < soldiers.Length; i++)
            {
                soldiers[i].Laugh();
                if (i < posts.Length) soldiers[i].WalkTo(posts[i].position, 1.6f);
            }
        }

        /// <summary>Failure: steel rings as they draw, then they hold.</summary>
        public void DrawAndHold()
        {
            Stop();
            Sfx.Play(Sfx.Draw, 0.9f);
            foreach (var s in soldiers)
            {
                s.StopMoving();
                if (player) s.Face(player.transform);
            }
        }

        public void Stop()
        {
            active = false;
            if (loop != null) StopCoroutine(loop);
            loop = null;
            foreach (var s in soldiers) s.StopMoving();
        }

        /// <summary>Back to their posts along the street, for the start of P4.</summary>
        public void ToPosts()
        {
            Stop();
            for (int i = 0; i < soldiers.Length && i < posts.Length; i++)
            {
                soldiers[i].Place(posts[i]);
                soldiers[i].Face(null);
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
