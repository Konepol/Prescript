using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// Crows wheeling round the bell tower: each child circles at its own radius, height and speed, beating its
    /// wings now and then and gliding the rest of the time.
    /// </summary>
    public class Birds : MonoBehaviour
    {
        public float radius = 9f;
        public float speed = 0.25f;

        Transform[] birds;
        float[] phase, rad, lift, rate;

        void Awake()
        {
            int n = transform.childCount;
            birds = new Transform[n];
            phase = new float[n];
            rad = new float[n];
            lift = new float[n];
            rate = new float[n];
            for (int i = 0; i < n; i++)
            {
                birds[i] = transform.GetChild(i);
                phase[i] = Random.value * Mathf.PI * 2f;
                rad[i] = radius * Random.Range(0.6f, 1.3f);
                lift[i] = Random.Range(-2f, 3f);
                rate[i] = speed * Random.Range(0.8f, 1.25f) * (Random.value < 0.3f ? -1f : 1f);
            }
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < birds.Length; i++)
            {
                float a = phase[i] + t * rate[i];
                var p = new Vector3(Mathf.Cos(a) * rad[i], lift[i] + Mathf.Sin(t * 0.4f + phase[i]) * 1.5f, Mathf.Sin(a) * rad[i]);
                var tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Sign(rate[i]);
                birds[i].localPosition = p;
                birds[i].localRotation = Quaternion.LookRotation(tangent) * Quaternion.Euler(0f, 0f, 18f * Mathf.Sign(rate[i]));
                // Flap in short bursts, glide between.
                float burst = Mathf.PerlinNoise(t * 0.5f, i) > 0.55f ? 1f : 0f;
                float flap = burst * Mathf.Sin(t * 14f + i);
                foreach (Transform wing in birds[i])
                    if (wing.name.StartsWith("Wing"))
                        wing.localRotation = Quaternion.Euler(0f, 0f, (wing.localPosition.x < 0f ? 1f : -1f) * (10f + flap * 35f));
            }
        }
    }
}
