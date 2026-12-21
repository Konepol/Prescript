using UnityEngine;
using UnityEngine.UI;

namespace Prescript
{
    /// <summary>
    /// The gauge for raising the blade: an upright pill-shaped track at the right of the screen, a knob in it and the
    /// track filled grey below the knob. Drawn here from its own shapes (no textures in the project). Fades in and
    /// out; the knob trembles with the strain of the pull.
    /// </summary>
    public class BladeGauge : MonoBehaviour
    {
        static BladeGauge instance;

        const float TrackW = 64f, TrackH = 300f, Knob = 52f, Line = 3f;
        CanvasGroup group;
        RectTransform knob, fill;
        float shown, want, progress, strain;

        public static BladeGauge Get()
        {
            if (instance) return instance;
            var go = new GameObject("BladeGauge", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            instance = go.AddComponent<BladeGauge>();
            instance.Build();
            return instance;
        }

        /// <summary>Shows or hides the gauge (it fades).</summary>
        public void Show(bool on) => want = on ? 1f : 0f;

        /// <summary>Where the knob sits (0 bottom, 1 top) and how hard it is being pulled (0–1).</summary>
        public void Set(float p, float pullStrain)
        {
            progress = p;
            strain = pullStrain;
        }

        void Build()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = group.interactable = false;
            var track = Shape("Track", transform, Pill(TrackW, TrackH, Line, true), TrackW, TrackH, Palette.Paper);
            track.anchorMin = track.anchorMax = new Vector2(0.86f, 0.5f);
            track.anchoredPosition = Vector2.zero;
            // The grey below the knob, clipped to the inside of the track.
            var mask = Shape("Inside", track, Pill(TrackW, TrackH, 0f, false), TrackW - Line * 2f, TrackH - Line * 2f, Color.white);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            fill = Shape("Fill", mask, Box(), TrackW, TrackH, new Color(0.62f, 0.62f, 0.6f));
            fill.anchorMin = fill.anchorMax = new Vector2(0.5f, 0f);
            fill.pivot = new Vector2(0.5f, 1f);
            var outline = Shape("Outline", track, Pill(TrackW, TrackH, Line, false), TrackW, TrackH, Palette.Shadow);
            outline.SetAsLastSibling();
            knob = Shape("Knob", track, Disc(Knob, Line), Knob, Knob, Color.white);
            knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0f);
        }

        void Update()
        {
            shown = Mathf.MoveTowards(shown, want, Time.unscaledDeltaTime * (want > shown ? 2.5f : 1.2f));
            group.alpha = Mathf.SmoothStep(0f, 1f, shown);
            float travel = TrackH - TrackW;
            float y = TrackW * 0.5f + travel * progress;
            float shake = strain * 1.6f;
            knob.anchoredPosition = new Vector2(Mathf.Sin(Time.time * 61f) * shake, y + Mathf.Sin(Time.time * 47f) * shake);
            fill.anchoredPosition = new Vector2(0f, y);
            fill.sizeDelta = new Vector2(TrackW, TrackH);
        }

        static RectTransform Shape(string name, Transform parent, Sprite sprite, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        // ---- shapes, drawn once at twice the size they are shown, with soft edges
        static Sprite Pill(float w, float h, float line, bool filled)
        {
            int W = Mathf.RoundToInt(w * 2f), H = Mathf.RoundToInt(h * 2f);
            float r = W * 0.5f, lw = line * 2f;
            return Draw(W, H, (x, y) =>
            {
                float cy = Mathf.Clamp(y, r, H - r);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(r, cy)) - r;   // <0 inside
                if (filled || line <= 0f) return Mathf.Clamp01(0.5f - d);
                return Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(0.5f + d + lw);
            });
        }

        static Sprite Disc(float size, float line)
        {
            int S = Mathf.RoundToInt(size * 2f);
            float r = S * 0.5f, lw = line * 2f;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) - r + 1f;
                float a = Mathf.Clamp01(0.5f - d);
                float ink = Mathf.Clamp01(0.5f + d + lw);                     // the outline ring
                Color c = Color.Lerp(Palette.Paper, Palette.Shadow, ink);
                c.a = a;
                px[y * S + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 200f);
        }

        static Sprite Box()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite Draw(int W, int H, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                px[y * W + x] = new Color(1f, 1f, 1f, alpha(x + 0.5f, y + 0.5f));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 200f);
        }
    }
}
