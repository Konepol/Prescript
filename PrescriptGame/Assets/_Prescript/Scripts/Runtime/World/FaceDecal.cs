using UnityEngine;

namespace Prescript
{
    public enum FaceMood { Neutral, Smile, Scared, Sad, Closed, Stern, Worried }

    /// <summary>
    /// Floating eye and mouth images in front of a low-poly head (art bible). Swaps them per mood and blinks.
    /// Only touches the renderers when what is shown changes.
    /// </summary>
    [ExecuteAlways]
    public class FaceDecal : MonoBehaviour
    {
        public enum Eyes { Open, Wide, Closed, Happy, Narrow, Worried }
        public enum Mouth { Neutral, Smile, Open, Sad }

        public Renderer eyes;
        public Renderer mouth;
        [Tooltip("Indexed by Eyes: Open, Wide, Closed, Happy, Narrow, Worried.")]
        public Texture2D[] eyeImages = new Texture2D[6];
        [Tooltip("Indexed by Mouth: Neutral, Smile, Open, Sad.")]
        public Texture2D[] mouthImages = new Texture2D[4];
        public FaceMood mood = FaceMood.Neutral;
        public Vector2 blinkEvery = new Vector2(2.5f, 5.5f);
        public float blinkLength = 0.12f;

        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        MaterialPropertyBlock block;
        float nextBlink, blinkUntil;
        int shownEyes = -1, shownMouth = -1;

        public FaceMood Mood => mood;

        /// <summary>Sets the mood on the face under who, if it has one (Proselytes' blindfolds leave only a mouth).</summary>
        public static void Set(Component who, FaceMood m)
        {
            if (!who) return;
            var face = who.GetComponentInChildren<FaceDecal>(true);
            if (face) face.SetMood(m);
        }

        public void SetMood(FaceMood m)
        {
            mood = m;
            Show(false);
        }

        void OnEnable()
        {
            nextBlink = Time.time + Random.Range(blinkEvery.x, blinkEvery.y);
            shownEyes = shownMouth = -1;
            Show(false);
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            bool canBlink = mood != FaceMood.Smile && mood != FaceMood.Closed;
            if (canBlink && Time.time >= nextBlink)
            {
                blinkUntil = Time.time + blinkLength;
                nextBlink = Time.time + Random.Range(blinkEvery.x, blinkEvery.y);
            }
            Show(Time.time < blinkUntil);
        }

        void Show(bool blink)
        {
            var e = blink ? Eyes.Closed : mood switch
            {
                FaceMood.Smile => Eyes.Happy,
                FaceMood.Scared => Eyes.Wide,
                FaceMood.Closed => Eyes.Closed,
                FaceMood.Stern => Eyes.Narrow,
                FaceMood.Sad or FaceMood.Worried => Eyes.Worried,
                _ => Eyes.Open,
            };
            var m = mood switch
            {
                FaceMood.Smile => Mouth.Smile,
                FaceMood.Scared => Mouth.Open,
                FaceMood.Sad or FaceMood.Stern or FaceMood.Worried => Mouth.Sad,
                _ => Mouth.Neutral,
            };
            block ??= new MaterialPropertyBlock();
            if ((int)e != shownEyes) shownEyes = Set(eyes, eyeImages, (int)e);
            if ((int)m != shownMouth) shownMouth = Set(mouth, mouthImages, (int)m);
        }

        int Set(Renderer r, Texture2D[] images, int index)
        {
            if (!r || images == null || index >= images.Length || !images[index]) return -1;
            r.GetPropertyBlock(block);
            block.SetTexture(BaseMap, images[index]);
            r.SetPropertyBlock(block);
            return index;
        }
    }
}
