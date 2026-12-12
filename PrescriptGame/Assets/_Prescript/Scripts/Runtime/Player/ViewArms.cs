using System;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The only body the player sees: a sleeve, the white cloak cuff with gold trim, a hand.
    /// Procedural motion only (no rig yet): idle sway, walk bob, and the wave gesture.
    /// </summary>
    public class ViewArms : MonoBehaviour
    {
        [SerializeField] Transform rightArm;
        [SerializeField] FirstPersonController player;

        public float waveDuration = 0.55f;
        public float waveCooldown = 0.1f;
        public float raiseDegrees = 80f;
        public float wiggleDegrees = 22f;

        /// <summary>Fires once per wave, at the top of the gesture.</summary>
        public event Action Waved;
        public bool Locked { get; set; }
        public bool IsWaving => waving;

        Quaternion restRot;
        Vector3 restPos;
        bool waving, firedThisWave;
        float waveT, cooldownUntil;

        void Awake()
        {
            restRot = rightArm.localRotation;
            restPos = rightArm.localPosition;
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

            float speed = player.NormalizedSpeed;
            float walk = Mathf.Sin(Time.time * Mathf.PI * 2f * 1.7f) * 0.012f * speed;
            float idle = Mathf.Sin(Time.time * Mathf.PI * 2f * 0.22f) * 0.004f;
            rightArm.localPosition = restPos + new Vector3(0f, walk + idle + raise * 0.12f, raise * -0.05f);
            rightArm.localRotation = restRot * Quaternion.Euler(-raiseDegrees * raise, wiggle * wiggleDegrees, wiggle * wiggleDegrees * 0.5f);
        }
    }
}
