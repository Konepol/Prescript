using UnityEngine;

namespace Prescript
{
    public enum FaceMood { Neutral, Smile, Scared, Sad, Closed }

    /// <summary>
    /// Floating eye and mouth images in front of a low-poly head (art bible). Swaps them per mood and blinks.
    /// Only touches the renderers when what is shown changes.
    /// </summary>
    [ExecuteAlways]
    public class FaceDecal : MonoBehaviour
    {
        public enum Eyes { Open, Wide, Closed, Happy }
        public enum Mouth { Neutral, Smile, Open, Sad }

        public Renderer eyes;
        public Renderer mouth;
        [Tooltip("Indexed by Eyes: Open, Wide, Closed, Happy.")]
        public Texture2D[] eyeImages = new Texture2D[4];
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
            bool canBlink = mood == FaceMood.Neutral || mood == FaceMood.Sad || mood == FaceMood.Scared;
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
                _ => Eyes.Open,
            };
            var m = mood switch
            {
                FaceMood.Smile => Mouth.Smile,
                FaceMood.Scared => Mouth.Open,
                FaceMood.Sad => Mouth.Sad,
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
