using System;
using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Pip has Prescripts too. From P1 to P4 Pip walks beside the Proselyte, reads each of their own slips aloud
    /// and carries it out nearby. At dusk Pip's slip sends Pip to the baker, and Pip goes.
    /// </summary>
    public class PipCompanion : MonoBehaviour
    {
        public enum Act { Stand, Count, Kneel }

        [Serializable]
        public class PipSlip
        {
            public DialogueLine[] lines = Array.Empty<DialogueLine>();
            [Tooltip("Seconds after the Proselyte's slip arrives before Pip reads their own.")]
            public float delay = 5f;
            [Tooltip("Where Pip carries it out. Empty: Pip stays beside the Proselyte.")]
            public Transform spot;
            [Tooltip("Pip keeps walking with the Proselyte until this close to the spot (actors walk straight, so not through houses).")]
            public float goWithin = 16f;
            public Act act;
            [Tooltip("Seconds Pip spends on it, cut short when the Proselyte's Prescript ends.")]
            public float linger = 12f;
            [Tooltip("Pip walks off here and is gone (P4: to keep the baker in his shop).")]
            public Transform leaveTo;
        }

        [SerializeField] PrescriptManager manager;
        [SerializeField] FirstPersonController player;
        [SerializeField] ShellUI shell;
        public Actor pip;
        public Vector3 followOffset = new Vector3(-1.8f, 0f, -2.0f);
        [Tooltip("Pip's own slips, by the Proselyte's Prescript slot (0 = P1).")]
        public PipSlip[] slips = Array.Empty<PipSlip>();

        Coroutine errand;
        bool stepOver, gone, following, stayed;

        void OnEnable()
        {
            manager.StepStarted += OnStepStarted;
            manager.StepResolved += OnStepResolved;
        }

        void OnDisable()
        {
            manager.StepStarted -= OnStepStarted;
            manager.StepResolved -= OnStepResolved;
        }

        void Update()
        {
            // The hunt or an ending: Pip stops where they are and only watches.
            if (!stayed && (following || errand != null) && manager.CurrentPhase == PrescriptManager.Phase.Ending)
            {
                stayed = true;
                if (errand != null) StopCoroutine(errand);
                errand = null;
                following = false;
                pip.StopMoving();
                pip.Stand();
                pip.Face(player.transform);
            }
        }

        void OnStepStarted(PrescriptStep step)
        {
            int i = manager.SlotIndex;
            if (gone || stayed || i >= slips.Length || slips[i] == null) return;
            if (!following) Follow();
            stepOver = false;
            if (errand != null) StopCoroutine(errand);
            errand = StartCoroutine(Errand(slips[i]));
        }

        void OnStepResolved(PrescriptStep step, bool success) => stepOver = true;

        void Follow()
        {
            following = true;
            pip.Show();
            pip.Stand();
            pip.Face(null);
            pip.Follow(player.transform, followOffset, 5f);
        }

        IEnumerator Errand(PipSlip s)
        {
            yield return new WaitForSeconds(s.delay);
            shell.Say(s.lines);
            if (s.spot)
            {
                while (Flat(player.transform.position - s.spot.position).magnitude > s.goWithin && !stepOver) yield return null;
                if (stepOver)
                {
                    errand = null;
                    yield break;
                }
                following = false;
                yield return pip.WalkAndWait(s.spot.position, 3.4f, 25f);
                pip.transform.rotation = s.spot.rotation;
            }
            if (s.leaveTo)
            {
                yield return Leave(s.leaveTo);
                yield break;
            }
            switch (s.act)
            {
                case Act.Kneel: pip.Kneel(); break;
                case Act.Count: break;
                default: pip.Stand(); break;
            }
            float t = 0f, nod = 0f;
            while (t < s.linger && !stepOver)
            {
                t += Time.deltaTime;
                nod += Time.deltaTime;
                if (s.act == Act.Count && nod > 0.9f)
                {
                    nod = 0f;
                    pip.Nod();
                }
                yield return null;
            }
            pip.Stand();
            Follow();
            errand = null;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        IEnumerator Leave(Transform to)
        {
            following = false;
            gone = true;
            pip.Face(null);
            yield return pip.WalkAndWait(to.position, 3.2f, 30f);
            pip.Hide();
            errand = null;
        }
    }
}
