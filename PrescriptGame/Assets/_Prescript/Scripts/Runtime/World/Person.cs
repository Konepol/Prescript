using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Someone the Proselyte can "meet" (in view and within reach) and hand things to.
    /// Placeholder body: a torso transform that bows, and a loaf prop held in front that starts hidden.
    /// </summary>
    [RequireComponent(typeof(Interactable))]
    public class Person : MonoBehaviour
    {
        [SerializeField] Transform torso;
        [SerializeField] Transform heldLoaf;
        public float headHeight = 1.55f;

        public Interactable Interactable { get; private set; }
        public Vector3 Head => transform.position + Vector3.up * headHeight;

        Walker walker;
        ClipMotion motion;

        void Awake()
        {
            Interactable = GetComponent<Interactable>();
            walker = GetComponent<Walker>();
            motion = GetComponent<ClipMotion>();
            if (heldLoaf) heldLoaf.gameObject.SetActive(false);
        }

        /// <summary>True when this person is within <paramref name="distance"/> and nothing solid is between.</summary>
        public bool InViewOf(Transform eye, float distance, float maxAngle)
        {
            if (walker && walker.Inside) return false;
            Vector3 to = Head - eye.position;
            if (to.magnitude > distance + 0.5f) return false;
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            if (flat.magnitude > distance) return false;
            if (Vector3.Angle(eye.forward, to) > maxAngle) return false;
            if (Physics.Linecast(eye.position, Head, out var hit, ~0, QueryTriggerInteraction.Ignore))
                return hit.transform.IsChildOf(transform);
            return true;
        }

        public void FaceTowards(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) StartCoroutine(Turn(Quaternion.LookRotation(d)));
        }

        IEnumerator Turn(Quaternion goal)
        {
            while (Quaternion.Angle(transform.rotation, goal) > 1f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, 220f * Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>Takes the loaf with both hands and bows.</summary>
        public void TakeLoaf(Vector3 giver)
        {
            if (walker) walker.Halt();
            FaceTowards(giver);
            if (heldLoaf) heldLoaf.gameObject.SetActive(true);
            StartCoroutine(BowThenGoOn());
        }

        IEnumerator BowThenGoOn()
        {
            if (motion && motion.Has("Receive"))
            {
                // Reaches for it, draws it in and bows over it: the keyed clip.
                FaceDecal.Set(this, FaceMood.Smile);
                motion.Play("Receive", 0.2f);
                yield return new WaitForSeconds(motion.Length("Receive") * 0.5f);
                FaceDecal.Set(this, FaceMood.Closed);
                yield return new WaitForSeconds(motion.Length("Receive") * 0.4f);
                FaceDecal.Set(this, FaceMood.Smile);
            }
            else yield return Bow();
            yield return new WaitForSeconds(0.8f);
            if (walker) walker.Resume(); // carries the loaf home
        }

        IEnumerator Bow()
        {
            FaceDecal.Set(this, FaceMood.Smile);
            yield return new WaitForSeconds(0.5f);
            FaceDecal.Set(this, FaceMood.Closed);
            if (motion && motion.Play("Bow", 0.2f))
            {
                yield return new WaitForSeconds(motion.Length("Bow"));
                FaceDecal.Set(this, FaceMood.Smile);
                yield break;
            }
            var rest = torso.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
            {
                float k = Mathf.Sin(t * Mathf.PI);
                torso.localRotation = rest * Quaternion.Euler(32f * k, 0f, 0f);
                yield return null;
            }
            torso.localRotation = rest;
            FaceDecal.Set(this, FaceMood.Smile);
        }

        /// <summary>Takes the loaf, then lets it fall to the wet ground and turns away.</summary>
        public void DropLoaf(Vector3 giver)
        {
            if (walker) walker.Halt();
            FaceTowards(giver);
            StartCoroutine(Drop(giver));
        }

        IEnumerator Drop(Vector3 giver)
        {
            if (!heldLoaf) yield break;
            heldLoaf.gameObject.SetActive(true);
            FaceDecal.Set(this, FaceMood.Worried);
            bool keyed = motion && motion.Play("Drop", 0.2f);
            yield return new WaitForSeconds(keyed ? 1.05f : 0.9f);       // the clip's hands open at about a second
            heldLoaf.SetParent(null, true);
            var col = heldLoaf.gameObject.AddComponent<CapsuleCollider>();
            col.direction = 1;
            var rb = heldLoaf.gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.3f;
            rb.AddTorque(Random.insideUnitSphere * 0.2f, ForceMode.Impulse);
            yield return new WaitForSeconds(0.6f);
            Vector3 away = transform.position - giver;
            away.y = 0f;
            if (away.sqrMagnitude > 0.01f) yield return Turn(Quaternion.LookRotation(away));
            if (walker) walker.Resume();
        }
    }
}
