using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Where the familia and the Proxy stand as the night moves: Celine watching past the Thumb barricade (P4),
    /// everyone outside the bakery while Hwan is overheard after dark (P5), and the walk back to the alley
    /// with Pip on the Proselyte's left (P6). Placements happen while the player is elsewhere.
    /// </summary>
    public class NightStaging : MonoBehaviour
    {
        [SerializeField] FirstPersonController player;
        public Actor celine;
        public Actor pip;
        public Actor[] familia = new Actor[0];
        public Actor customer;

        [Header("P4: Thumb street")]
        public Transform celineThumb;

        [Header("P5: bakery")]
        public Transform celineBakery;
        public Transform celineDeliver;
        public Transform pipBakery;
        public Transform[] familiaBakery = new Transform[0];
        public Transform customerCounter;
        public Transform customerExit;

        [Header("Dusk: Pip warns the baker")]
        public Actor hwan;
        [SerializeField] ShellUI shell;
        [Tooltip("Outside the bakery door, where Pip whispers.")]
        public Transform pipWarn;
        [Tooltip("In the doorway, where Hwan listens.")]
        public Transform hwanWarn;
        [Tooltip("The Proselyte sees it from this far, walking back toward the bakery.")]
        public float witnessRadius = 40f;
        public DialogueLine[] warnLines = new DialogueLine[0];
        /// <summary>Pip has warned the baker and torn their slip (seen by the Proselyte, or at least begun).</summary>
        public bool Warned { get; private set; }

        [Header("P6: back to the alley")]
        public Transform celineAlley;
        public Vector3[] celineAlleyPath = new Vector3[0];
        public Vector3 pipOffset = new Vector3(-1.15f, 0f, 0.15f);
        public Vector3[] familiaOffsets = { new Vector3(-0.5f, 0f, -2.2f), new Vector3(0.7f, 0f, -3.1f), new Vector3(-0.2f, 0f, -4.1f) };

        void Awake()
        {
            if (customer) customer.Hide();
        }

        public void ToThumbStreet()
        {
            celine.Place(celineThumb);
            celine.Face(null);
        }

        public void ToBakery() => StageBakery(celineBakery);
        public void ToDeliverSpot() => StageBakery(celineDeliver);

        void StageBakery(Transform celineMark)
        {
            celine.Place(celineMark);
            if (!Warned && hwan && pipWarn && hwanWarn) StartCoroutine(Warn());
            else
            {
                pip.Show();
                pip.Place(pipBakery);
            }
            for (int i = 0; i < familia.Length && i < familiaBakery.Length; i++) familia[i].Place(familiaBakery[i]);
            if (customer && customerCounter)
            {
                customer.Show();
                customer.Place(customerCounter);
            }
        }

        /// <summary>
        /// Dusk. Pip's slip said to keep the baker in his shop until night. Pip whispers to him at the door instead,
        /// tears the slip and steps back into line. The Proselyte watches it from down the street.
        /// </summary>
        IEnumerator Warn()
        {
            Warned = true;
            Vector3 hwanHome = hwan.transform.position;
            Quaternion hwanYaw = hwan.transform.rotation;
            pip.Show();
            pip.Stand();
            pip.Place(pipWarn);
            hwan.Place(hwanWarn);
            pip.Face(hwan.Torso ? hwan.Torso : hwan.transform);
            hwan.Face(pip.Torso ? pip.Torso : pip.transform);
            // The warning lands on their faces: Pip anxious, Hwan afraid for the rest of the night.
            pip.Mood(FaceMood.Worried);
            hwan.Mood(FaceMood.Worried);

            float waited = 0f;
            while (Flat(player.transform.position - pipWarn.position).magnitude > witnessRadius && waited < 120f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            float total = 0f;
            foreach (var l in warnLines) total += l.seconds;
            if (shell) shell.Say(warnLines);
            // Cut short if the Proselyte is already at the door: Pip must not stand in the doorway.
            float said = 0f;
            while (said < total - 0.6f && Flat(player.transform.position - pipWarn.position).magnitude > 6f)
            {
                said += Time.deltaTime;
                yield return null;
            }
            Sfx.Play(Sfx.Tear, 0.45f);
            pip.Nod();
            yield return new WaitForSeconds(0.8f);
            hwan.Face(null);
            pip.Face(null);
            pip.Mood(FaceMood.Smile);
            StartCoroutine(ReturnHome(hwan, hwanHome, hwanYaw));
            yield return pip.WalkAndWait(pipBakery.position, 2.4f, 8f);
            pip.transform.rotation = pipBakery.rotation;
        }

        static IEnumerator ReturnHome(Actor a, Vector3 home, Quaternion yaw)
        {
            yield return a.WalkAndWait(home, 2.2f, 5f);
            a.transform.rotation = yaw;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>The slip arrives: the customer hurries out into the rain.</summary>
        public void CustomerLeaves()
        {
            if (customer && customer.gameObject.activeSelf) StartCoroutine(Leave());
        }

        IEnumerator Leave()
        {
            yield return customer.WalkAndWait(customerExit.position, 2.6f, 12f);
            customer.Hide();
        }

        /// <summary>The familia walks back with the Proselyte. Pip keeps to the left.</summary>
        public void WalkBackToAlley()
        {
            pip.Stand();
            pip.Face(null);
            pip.Follow(player.transform, pipOffset, 5f);
            for (int i = 0; i < familia.Length && i < familiaOffsets.Length; i++)
            {
                familia[i].Face(null);
                familia[i].Follow(player.transform, familiaOffsets[i], 5f);
            }
            StartCoroutine(WalkPath(celine, celineAlleyPath, celineAlley, 3.4f));
        }

        /// <summary>The standoff: everyone stops where they are and turns to the Proselyte.</summary>
        public void StandOff()
        {
            // Anyone who fell behind on the walk back comes up to their place, then everyone turns to the Proselyte.
            Quaternion yaw = Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f);
            for (int i = 0; i < familia.Length; i++)
            {
                var f = familia[i];
                Vector3 slot = player.transform.position + yaw * (i < familiaOffsets.Length ? familiaOffsets[i] : Vector3.back * 3f);
                float far = Vector3.Distance(f.transform.position, slot);
                if (far > 9f) f.Place(slot, player.transform.eulerAngles.y); // lagged far behind out of view: just be there
                else if (far > 3f) f.WalkTo(slot, 3.2f);
                else f.StopMoving();
                f.Face(player.transform);
            }
            Vector3 pipSlot = player.transform.position + yaw * pipOffset;
            float pipFar = Vector3.Distance(pip.transform.position, pipSlot);
            if (pipFar > 9f) pip.Place(pipSlot, player.transform.eulerAngles.y);
            else if (pipFar > 0.6f) pip.WalkTo(pipSlot, 3.2f);
            else pip.StopMoving();
            pip.Face(player.transform);
            celine.Face(player.transform);
        }

        static IEnumerator WalkPath(Actor a, Vector3[] path, Transform end, float speed)
        {
            foreach (var p in path) yield return a.WalkAndWait(p, speed, 30f);
            if (end)
            {
                yield return a.WalkAndWait(end.position, speed, 10f);
                a.transform.rotation = end.rotation;
            }
        }
    }
}
