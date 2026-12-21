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

        RectTransform lidTop, lidBottom;

        /// <summary>
        /// The eyes close: dark lids come down from the top and up from the bottom, slowly, falter half open once,
        /// then shut. Ends black (the black layer takes over, so <see cref="SetBlack"/> can open it again).
        /// </summary>
        public IEnumerator CloseEyes(float seconds = 3.2f)
        {
            if (!black) yield break;
            if (!lidTop)
            {
                lidTop = Lid("LidTop", 1f);
                lidBottom = Lid("LidBottom", 0f);
            }
            // Down most of the way, a heavy flutter back up, then closed.
            float[] keyT = { 0f, 0.45f, 0.58f, 1f };
            float[] keyV = { 0f, 0.72f, 0.55f, 1.02f };
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds;
                int i = 0;
                while (i < keyT.Length - 2 && u > keyT[i + 1]) i++;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(keyT[i], keyT[i + 1], u));
                SetLids(Mathf.Lerp(keyV[i], keyV[i + 1], k));
                yield return null;
            }
            SetLids(1.02f);
            blackAlpha = blackTarget = 1f;
            Apply();
            SetLids(0f);
        }

        RectTransform Lid(string name, float anchorY)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(black.transform.parent, false);
            rt.SetSiblingIndex(black.transform.GetSiblingIndex());
            rt.anchorMin = new Vector2(0f, anchorY);
            rt.anchorMax = new Vector2(1f, anchorY);
            rt.pivot = new Vector2(0.5f, anchorY);
            rt.anchoredPosition = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = Palette.Shadow;
            img.raycastTarget = false;
            go.SetActive(false);
            return rt;
        }

        void SetLids(float closed)
        {
            float h = ((RectTransform)black.transform.parent).rect.height * 0.5f * closed;
            foreach (var lid in new[] { lidTop, lidBottom })
            {
                lid.gameObject.SetActive(closed > 0.001f);
                lid.sizeDelta = new Vector2(0f, h);
            }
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
