using System.Collections;
using UnityEngine;

namespace Prescript
{
    /// <summary>The scrapyard bell: time told in the world. Swings and tolls, or tolls once and hangs.</summary>
    public class BellTower : MonoBehaviour
    {
        [SerializeField] Transform bell;
        [SerializeField] AudioSource source;
        public float interval = 1.7f;

        Quaternion rest;
        float swing;

        void Awake()
        {
            if (bell) rest = bell.localRotation;
            source.playOnAwake = false;
        }

        public void Toll() => Toll(3);

        public void Toll(int times)
        {
            StopAllCoroutines();
            StartCoroutine(TollRoutine(times, 1f));
        }

        /// <summary>The last toll hangs: one low strike left ringing.</summary>
        public void TollHanging()
        {
            StopAllCoroutines();
            StartCoroutine(TollRoutine(1, 0.85f));
        }

        IEnumerator TollRoutine(int times, float pitch)
        {
            for (int i = 0; i < times; i++)
            {
                source.pitch = pitch;
                source.PlayOneShot(Sfx.Bell, 0.9f);
                swing = 1f;
                yield return new WaitForSeconds(interval);
            }
        }

        void Update()
        {
            swing = Mathf.MoveTowards(swing, 0f, Time.deltaTime * 0.5f);
            if (bell) bell.localRotation = rest * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 4f) * 14f * swing);
        }
    }
}
