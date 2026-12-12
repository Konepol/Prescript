using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Treatment D: the act shows only as shadows on a wall, broken up by the rain. A hard spot light throws the
    /// two figures large onto the brick; one lunges, the other falls, the light dies, and only something
    /// left behind remains (treatment H).
    /// </summary>
    public class ShadowStage : MonoBehaviour
    {
        public Transform executorMark;
        public Transform victimMark;
        [Tooltip("Optional point both walk through first, so nobody cuts through a wall.")]
        public Transform via;
        [SerializeField] Light shadowLight;
        [Tooltip("What is left on the wet ground afterwards (Hwan's apron).")]
        [SerializeField] GameObject aftermath;
        public float lightIntensity = 90f;

        public bool Playing { get; private set; }

        void Awake()
        {
            if (shadowLight) shadowLight.enabled = false;
            if (aftermath) aftermath.SetActive(false);
        }

        public IEnumerator Play(Actor executor, Actor victim)
        {
            Playing = true;
            victim.Show();
            victim.Stand();
            float t = 0f;
            if (via && Vector3.Distance(victim.transform.position, victimMark.position) > 6f)
            {
                victim.WalkTo(via.position, 1.9f);
                executor.WalkTo(via.position + via.right * 1.2f, 2.1f);
                yield return null;
                while ((executor.Moving || victim.Moving) && t < 10f)
                {
                    t += Time.deltaTime;
                    yield return null;
                }
                t = 0f;
            }
            victim.WalkTo(victimMark.position, 1.9f);
            executor.WalkTo(executorMark.position, 2.1f);
            yield return null;
            while ((executor.Moving || victim.Moving) && t < 14f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            executor.Face(victim.transform);
            victim.Face(executor.transform);
            yield return new WaitForSeconds(0.3f);
            victim.Cower();

            shadowLight.enabled = true;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.5f)
            {
                shadowLight.intensity = lightIntensity * k;
                yield return null;
            }
            shadowLight.intensity = lightIntensity;
            yield return new WaitForSeconds(1.1f);

            executor.Lunge();
            yield return new WaitForSeconds(0.12f);
            Sfx.Play(Sfx.Thud, 0.55f);
            victim.Fall();
            yield return new WaitForSeconds(0.9f);

            // The light stutters and dies.
            foreach (float f in new[] { 0.2f, 0.8f, 0.05f, 0.5f, 0f })
            {
                shadowLight.intensity = lightIntensity * f;
                yield return new WaitForSeconds(0.09f);
            }
            shadowLight.enabled = false;
            yield return new WaitForSeconds(0.4f);
            if (aftermath)
            {
                aftermath.transform.position = new Vector3(victim.transform.position.x, 0.02f, victim.transform.position.z);
                aftermath.SetActive(true);
            }
            victim.Hide();
            executor.Face(null);
            Playing = false;
        }
    }
}
