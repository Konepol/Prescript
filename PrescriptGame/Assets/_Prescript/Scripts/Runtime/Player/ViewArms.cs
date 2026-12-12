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
        [SerializeField] GameObject blade;
        [SerializeField] GameObject heldDog;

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

        /// <summary>The standard-issue blade with no name, in the right hand from P4 on.</summary>
        public bool BladeOut
        {
            get => blade && blade.activeSelf;
            set { if (blade) blade.SetActive(value); }
        }

        /// <summary>Shows the stray dog held against the chest (P3 Tier 2).</summary>
        public bool HoldingDog
        {
            get => heldDog && heldDog.activeSelf;
            set { if (heldDog) heldDog.SetActive(value); }
        }

        /// <summary>0 = blade low, 1 = raised to strike. Conditions set it from how long Attack is held.</summary>
        public float BladeRaise { get; set; }

        float strikeT = 1f;

        /// <summary>Promotion: the cloak's gold trim at the cuff grows with Grace.</summary>
        public void SetTrimLength(int grace)
        {
            var trim = rightArm.Find("Trim");
            var cuff = rightArm.Find("Cuff");
            float k = 1f + Mathf.Clamp(grace, 0, 6) * 0.55f;
            if (cuff) cuff.localScale = new Vector3(cuff.localScale.x, cuff.localScale.y, 0.1f * (1f + Mathf.Clamp(grace, 0, 6) * 0.25f));
            if (trim) trim.localScale = new Vector3(trim.localScale.x, trim.localScale.y, 0.022f * k);
        }

        /// <summary>The blade comes down. What it lands on is never shown.</summary>
        public void Strike()
        {
            strikeT = 0f;
            Sfx.Play(Sfx.Whoosh, 0.6f);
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
        float bladeRaiseShown;
        float waveT, cooldownUntil;

        void Awake()
        {
            restRot = rightArm.localRotation;
            restPos = rightArm.localPosition;
            HoldingLoaf = false;
            BladeOut = false;
            HoldingDog = false;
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

            float strike = 0f;
            if (strikeT < 1f)
            {
                strikeT = Mathf.MoveTowards(strikeT, 1f, Time.deltaTime / 0.35f);
                strike = Mathf.Sin(strikeT * Mathf.PI);
            }
            bladeRaiseShown = Mathf.MoveTowards(bladeRaiseShown, strikeT < 1f ? 0f : BladeRaise, Time.deltaTime * 4f);
            float lift = bladeRaiseShown;

            float speed = player.NormalizedSpeed;
            float walk = Mathf.Sin(Time.time * Mathf.PI * 2f * 1.7f) * 0.012f * speed;
            float idle = Mathf.Sin(Time.time * Mathf.PI * 2f * 0.22f) * 0.004f;
            rightArm.localPosition = restPos + new Vector3(-0.08f * reach - 0.1f * strike, walk + idle + raise * 0.12f - 0.1f * reach + 0.22f * lift - 0.18f * strike,
                raise * -0.05f + 0.16f * reach - 0.08f * lift + 0.2f * strike);
            rightArm.localRotation = restRot * Quaternion.Euler(-raiseDegrees * raise + 28f * reach - 75f * lift + 70f * strike,
                wiggle * wiggleDegrees - 10f * lift, wiggle * wiggleDegrees * 0.5f + 20f * lift);
        }
    }
}
