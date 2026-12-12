using System;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The only body the player sees: a sleeve, the white cloak cuff with gold trim, a hand.
    /// Procedural motion only (no rig yet): idle sway, walk bob, the wave gesture, a reach (pet, hand over)
    /// and a held loaf in the other hand.
    /// </summary>
    public class ViewArms : MonoBehaviour
    {
        [SerializeField] Transform rightArm;
        [SerializeField] FirstPersonController player;
        [SerializeField] GameObject heldLoaf;

        public float waveDuration = 0.55f;
        public float waveCooldown = 0.1f;
        public float raiseDegrees = 80f;
        public float wiggleDegrees = 22f;

        /// <summary>Fires once per wave, at the top of the gesture.</summary>
        public event Action Waved;
        public bool Locked { get; set; }
        public bool IsWaving => waving;

        /// <summary>Shows or hides the loaf carried in the left hand.</summary>
        public bool HoldingLoaf
        {
            get => heldLoaf && heldLoaf.activeSelf;
            set { if (heldLoaf) heldLoaf.SetActive(value); }
        }

        public float reachDuration = 0.45f;
        float reachT = 1f;

        /// <summary>A short reach forward and down: petting, giving. Purely visual.</summary>
        public void Reach()
        {
            reachT = 0f;
            Sfx.Play(Sfx.Whoosh, 0.2f);
        }

        Quaternion restRot;
        Vector3 restPos;
        bool waving, firedThisWave;
        float waveT, cooldownUntil;

        void Awake()
        {
            restRot = rightArm.localRotation;
            restPos = rightArm.localPosition;
            HoldingLoaf = false;
        }

        void Update()
        {
            bool playing = NightRun.Instance == null || NightRun.Instance.State == RunState.Playing;
            if (playing && !Locked && !waving && Time.time >= cooldownUntil && player.Input.Wave.WasPressedThisFrame())
            {
                waving = true;
                firedThisWave = false;
                waveT = 0f;
                Sfx.Play(Sfx.Whoosh, 0.35f);
            }

            float raise = 0f, wiggle = 0f;
            if (waving)
            {
                waveT += Time.deltaTime / waveDuration;
                float t = Mathf.Clamp01(waveT);
                raise = Mathf.Sin(t * Mathf.PI);
                wiggle = Mathf.Sin(t * Mathf.PI * 4f) * raise;
                if (!firedThisWave && t >= 0.5f)
                {
                    firedThisWave = true;
                    Waved?.Invoke();
                }
                if (waveT >= 1f)
                {
                    waving = false;
                    cooldownUntil = Time.time + waveCooldown;
                }
            }

            float reach = 0f;
            if (reachT < 1f)
            {
                reachT = Mathf.MoveTowards(reachT, 1f, Time.deltaTime / reachDuration);
                reach = Mathf.Sin(reachT * Mathf.PI);
            }

            float speed = player.NormalizedSpeed;
            float walk = Mathf.Sin(Time.time * Mathf.PI * 2f * 1.7f) * 0.012f * speed;
            float idle = Mathf.Sin(Time.time * Mathf.PI * 2f * 0.22f) * 0.004f;
            rightArm.localPosition = restPos + new Vector3(-0.08f * reach, walk + idle + raise * 0.12f - 0.1f * reach, raise * -0.05f + 0.16f * reach);
            rightArm.localRotation = restRot * Quaternion.Euler(-raiseDegrees * raise + 28f * reach, wiggle * wiggleDegrees, wiggle * wiggleDegrees * 0.5f);
        }
    }
}
