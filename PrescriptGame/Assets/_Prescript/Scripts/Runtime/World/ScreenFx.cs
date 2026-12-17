using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Prescript
{
    /// <summary>
    /// The implication techniques that live on the screen. Violence is never shown:
    /// E (endured hit: view jolt, blindfold edge slips into frame, edges go dark, ringing),
    /// A (white gauze flood with a muffled thud), and cuts to black.
    /// </summary>
    public class ScreenFx : MonoBehaviour
    {
        [SerializeField] FirstPersonController player;
        [SerializeField] RectTransform blindfoldEdge;
        [SerializeField] Image gauze;
        [SerializeField] Image black;
        [SerializeField] Volume hitVolume;

        public float edgeHiddenY = 260f;
        public float edgeSlipY = 175f;

        float edge, dark, gauzeAlpha, gauzeTarget, blackAlpha, blackTarget;
        float gauzeSpeed = 4f, blackSpeed = 4f;

        void Awake()
        {
            if (gauze) gauze.color = Palette.WithAlpha(Palette.Paper, 0f);
            if (black) black.color = Palette.WithAlpha(Palette.Shadow, 0f);
        }

        /// <summary>0–1: a steady red-dark pulse at the edges while something hunts you.</summary>
        public float Dread { get; set; }
        public float DreadRate { get; set; } = 1.1f;
        float dreadPhase;

        /// <summary>Treatment E: one endured hit.</summary>
        public void Hit(float strength = 1f)
        {
            Sfx.Play(Sfx.Thud, 0.9f * strength);
            if (strength > 0.6f) Sfx.Play(Sfx.Ring, 0.5f * strength);
            edge = Mathf.Max(edge, strength);
            dark = Mathf.Max(dark, strength);
            if (player)
                player.Kick(new Vector3(Random.Range(-9f, -4f), Random.Range(-7f, 7f), Random.Range(-10f, 10f)) * strength);
        }

        /// <summary>Treatment A: the screen floods to white gauze, then clears.</summary>
        public IEnumerator Gauze(float hold = 1.2f, float inSeconds = 0.12f, float outSeconds = 1.6f)
        {
            Sfx.Play(Sfx.Thud, 0.8f);
            gauzeSpeed = 1f / Mathf.Max(0.01f, inSeconds);
            gauzeTarget = 1f;
            yield return new WaitForSeconds(inSeconds + hold);
            gauzeSpeed = 1f / Mathf.Max(0.01f, outSeconds);
            gauzeTarget = 0f;
        }

        public void SetGauze(float alpha, float seconds)
        {
            gauzeSpeed = 1f / Mathf.Max(0.01f, seconds);
            gauzeTarget = alpha;
        }

        public void SetBlack(float alpha, float seconds)
        {
            blackSpeed = 1f / Mathf.Max(0.01f, seconds);
            blackTarget = alpha;
        }

        /// <summary>A hard cut: black now, then fade back.</summary>
        public IEnumerator Cut(float hold = 0.35f, float outSeconds = 0.6f)
        {
            blackAlpha = blackTarget = 1f;
            Apply();
            yield return new WaitForSeconds(hold);
            SetBlack(0f, outSeconds);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            edge = Mathf.MoveTowards(edge, 0f, dt * 0.9f);
            dark = Mathf.MoveTowards(dark, 0f, dt * 0.7f);
            gauzeAlpha = Mathf.MoveTowards(gauzeAlpha, gauzeTarget, dt * gauzeSpeed);
            blackAlpha = Mathf.MoveTowards(blackAlpha, blackTarget, dt * blackSpeed);
            Apply();
        }

        void Apply()
        {
            if (blindfoldEdge)
            {
                float k = Mathf.SmoothStep(0f, 1f, edge);
                blindfoldEdge.anchoredPosition = new Vector2(0f, Mathf.Lerp(edgeHiddenY, edgeSlipY, k));
                blindfoldEdge.localRotation = Quaternion.Euler(0f, 0f, -3f * k);
            }
            dreadPhase += Time.deltaTime * DreadRate;
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(dreadPhase * Mathf.PI * 2f)), 6f);
            if (hitVolume) hitVolume.weight = Mathf.Max(dark, Dread * (0.35f + 0.4f * beat));
            if (gauze) gauze.color = Palette.WithAlpha(Palette.Paper, gauzeAlpha);
            if (black) black.color = Palette.WithAlpha(Palette.Shadow, blackAlpha);
        }
    }
}
