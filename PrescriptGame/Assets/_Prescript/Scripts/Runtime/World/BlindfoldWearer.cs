using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// A blindfold that can come off: hides the band, shows the eyes under it and lets the fringe fall a little lower
    /// onto the bare forehead. Pip takes it off at dusk.
    /// </summary>
    public class BlindfoldWearer : MonoBehaviour
    {
        public GameObject blindfold;
        public Renderer eyes;
        public Transform fringe;
        public SpringChain hair;
        [Tooltip("How far the fringe drops, in degrees, once the blindfold is off.")]
        public float fringeDrop = 14f;
        [SerializeField] bool worn = true;

        Quaternion fringeRest;
        bool ready;

        public bool Worn => worn;

        void Awake() => Apply();

        public void Wear(bool on)
        {
            worn = on;
            Apply();
        }

        void Apply()
        {
            if (!ready && fringe)
            {
                fringeRest = fringe.localRotation;
                ready = true;
            }
            if (blindfold) blindfold.SetActive(worn);
            if (eyes) eyes.gameObject.SetActive(!worn);
            if (!fringe) return;
            var rest = worn ? fringeRest : fringeRest * Quaternion.Euler(fringeDrop, 0f, 0f);
            var motion = GetComponent<ClipMotion>();
            if (motion) motion.SetOffset(fringe, worn ? Quaternion.identity : Quaternion.Euler(fringeDrop, 0f, 0f));
            else if (hair) hair.SetRest(fringe, rest);
            else fringe.localRotation = rest;
        }
    }
}
