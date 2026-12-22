using System;
using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// The only body the player sees: the sleeves with the white cloak cuff and gold trim, and the hands.
    /// With the Maya arms (<see cref="motion"/>, Art/Maya/build_fp_arms.py) every gesture is a keyed clip: the wave,
    /// taking and reading a slip, the loaf taken, held, offered, given and eaten, kneeling and petting, lifting and
    /// carrying the dog, the bow under the banner and a blow taken. Without them, a code-built arm does a simple
    /// version of each.
    /// </summary>
    public class ViewArms : MonoBehaviour
    {
        [SerializeField] Transform rightArm;
        [SerializeField] FirstPersonController player;
        [SerializeField] GameObject heldLoaf;
        [SerializeField] GameObject blade;
        [SerializeField] GameObject heldDog;
        [Tooltip("The Maya arms that draw, raise and swing the sword (P5, P6). The procedural arm hides while they show.")]
        [SerializeField] BladeArms sword;
        [Tooltip("The Maya arms' clips. When set, the code-built arm and loaf are hidden and every gesture is keyed.")]
        [SerializeField] ClipMotion motion;
        [Tooltip("Strips of cloak fabric on the sleeve, one per perfect Prescript.")]
        [SerializeField] GameObject[] fabric = new GameObject[0];

        /// <summary>Shows the first <paramref name="count"/> fabric strips on the sleeve.</summary>
        public void SetFabric(int count)
        {
            for (int i = 0; i < fabric.Length; i++)
                if (fabric[i]) fabric[i].SetActive(i < count);
        }

        public float waveDuration = 0.75f;
        public float waveCooldown = 0.12f;
        public float raiseDegrees = 105f;
        public float wiggleDegrees = 30f;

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

        /// <summary>
        /// The standard-issue blade with no name may be drawn (from P4 on). It stays sheathed at the hip until
        /// Attack is held: holding draws and readies it, letting go sheathes it again.
        /// </summary>
        public bool BladeOut { get; set; }
        /// <summary>True while the blade is actually out of its sheath.</summary>
        public bool BladeDrawn => blade && blade.activeSelf;
        Vector3 bladeRest;

        /// <summary>Shows the stray dog held against the chest (P3 Tier 2).</summary>
        /// <summary>0–1: how hard the carried dog is wriggling.</summary>
        public float DogSquirm { get; set; }
        Vector3 heldDogRest;
        Quaternion heldDogRot;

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

        /// <summary>The Maya sword arms, if this player has them.</summary>
        public BladeArms Sword => sword;

        /// <summary>The blade comes down. What it lands on is never shown.</summary>
        public void Strike()
        {
            if (sword)
            {
                sword.Strike();
                return;
            }
            strikeT = 0f;
            Sfx.Play(Sfx.Whoosh, 0.6f);
        }

        /// <summary>Held out at arm's length (offering the loaf) until set false.</summary>
        public bool Offering { get; set; }
        float offer;

        public float reachDuration = 0.45f;
        float reachT = 1f;

        /// <summary>A short reach forward and down: petting, giving. Purely visual.</summary>
        public void Reach()
        {
            reachT = 0f;
            Sfx.Play(Sfx.Whoosh, 0.2f);
            // Holding something, the hold's own clips show it; empty-handed, the hand goes out and back.
            if (Keyed && !HoldingLoaf && !HoldingDog && !Offering && motion.Action == null) motion.Play("Give", 0.12f);
        }

        /// <summary>The Maya arms are in use.</summary>
        public bool Keyed => motion;

        /// <summary>Down on one knee beside something (the stray), or back up.</summary>
        public void Kneel(bool down)
        {
            if (!Keyed) return;
            if (down) motion.Hold("Kneel", 0.2f);
            else motion.Play("Rise", 0.15f);
        }

        /// <summary>One stroke down the dog's back, kneeling.</summary>
        public void Pet()
        {
            if (Keyed) motion.Hold("Pet", 0.08f);
        }

        /// <summary>Kneeling under the banner with the head bowed and the hands low, or let go of it.</summary>
        public void Bow(bool down)
        {
            if (!Keyed) return;
            if (down) motion.Hold("KneelBow", 0.2f);
            else motion.Stand(0.5f);
        }

        /// <summary>A blow lands: the arms are knocked about and come back. Not while kneeling or holding something.</summary>
        public void TakeBlow()
        {
            if (Keyed && motion.Action == null) motion.Play("Blow", 0.05f);
        }

        public float readSeconds = 1.6f;
        float readUntil = -1f;

        /// <summary>A slip taken: pinched up and brought up to read, then put away.</summary>
        public void TakeSlip()
        {
            if (!Keyed || HoldingLoaf || HoldingDog) return;
            motion.Hold("TakeSlip", 0.12f);
            readUntil = Time.time + motion.Length("TakeSlip") + readSeconds;
        }

        /// <summary>Eating the held loaf: bite after bite while true.</summary>
        public bool Eating { get; set; }

        /// <summary>How much of the held loaf is left, 0–1 (eaten down in P2 Tier 2).</summary>
        public float LoafLeft { get; set; } = 1f;
        Transform loafBone;

        /// <summary>The player's arms in this scene.</summary>
        public static ViewArms Current { get; private set; }

        void LateUpdate()
        {
            if (Keyed && loafBone && LoafLeft < 0.999f) loafBone.localScale *= Mathf.Max(0.05f, LoafLeft);
        }

        enum Held { None, Loaf, Offer, Eat, Dog }
        Held held;
        bool raisedSword;

        /// <summary>The Maya arms follow what is held, the sheath and the slip being read.</summary>
        void UpdateKeyed()
        {
            rightArm.gameObject.SetActive(false);
            if (heldLoaf) heldLoaf.SetActive(false);
            Held want = HoldingDog ? Held.Dog : Offering ? Held.Offer : HoldingLoaf ? (Eating ? Held.Eat : Held.Loaf) : Held.None;
            if (want != held)
            {
                switch (want)
                {
                    case Held.Dog: motion.Hold("LiftDog", 0.2f); break;
                    case Held.Offer: motion.Hold("Offer", 0.2f); break;
                    case Held.Eat: motion.Hold("Eat", 0.25f); break;
                    case Held.Loaf:
                        if (held == Held.None) motion.Hold("TakeLoaf", 0.15f);
                        else motion.Hold("HoldLoaf", 0.3f);
                        break;
                    default:
                        if (held == Held.Dog) motion.Play("PutDownDog", 0.15f);
                        else if (held == Held.Offer) motion.Play("Give", 0.1f);
                        else motion.Stand(0.3f);
                        break;
                }
                held = want;
            }
            else if (held == Held.Eat && motion.Action != "Eat") motion.Hold("Eat", 0.2f);   // the next bite
            if (readUntil > 0f && Time.time >= readUntil)
            {
                readUntil = -1f;
                if (motion.Action == "TakeSlip" || motion.Action == "TakeSlipHold") motion.Stand(0.35f);
            }

            // Holding Attack where the blade may be drawn (P4 on, the promotion): the Maya sword arms draw and lift it.
            // The gauge (P5, P6) drives them itself and never sets BladeRaise.
            if (sword)
            {
                if (BladeOut && BladeRaise > 0.01f && !sword.Striking)
                {
                    // Out and lifted partway, never into the full wind-up: that is the gauge's alone.
                    sword.Raise(BladeRaise * 0.5f);
                    raisedSword = true;
                }
                else if (raisedSword)
                {
                    raisedSword = false;
                    if (sword.Shown && !sword.Striking) sword.Lower();
                }
            }
        }

        Quaternion restRot;
        Vector3 restPos;
        bool waving, firedThisWave, waveQueued;
        float bladeRaiseShown;
        float waveT, cooldownUntil;

        void Awake()
        {
            Current = this;
            if (motion) loafBone = Find(motion.transform, "LoafBone");
            restRot = rightArm.localRotation;
            restPos = rightArm.localPosition;
            if (blade) bladeRest = blade.transform.localPosition;
            if (heldDog)
            {
                heldDogRest = heldDog.transform.localPosition;
                heldDogRot = heldDog.transform.localRotation;
            }
            HoldingLoaf = false;
            BladeOut = false;
            if (blade) blade.SetActive(false);
            HoldingDog = false;
        }

        float drawn;

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var f = Find(c, name);
                if (f) return f;
            }
            return null;
        }

        /// <summary>Draws the blade up from the hip while Attack is held (or a strike lands); sheathes it after.</summary>
        void UpdateSheath()
        {
            if (!blade) return;
            if (sword)
            {
                blade.SetActive(false);
                return;
            }
            bool want = BladeOut && (BladeRaise > 0.01f || strikeT < 1f);
            float before = drawn;
            drawn = Mathf.MoveTowards(drawn, want ? 1f : 0f, Time.deltaTime / (want ? 0.22f : 0.35f));
            if (before <= 0f && drawn > 0f) Sfx.Play(Sfx.Draw, 0.55f);
            if (before >= 1f && drawn < 1f) Sfx.Play(Sfx.Whoosh, 0.15f);
            blade.SetActive(drawn > 0f);
            float k = Mathf.SmoothStep(0f, 1f, drawn);
            blade.transform.localPosition = bladeRest + new Vector3(0f, -0.45f, -0.35f) * (1f - k);
        }

        void Update()
        {
            bool playing = NightRun.Instance == null || NightRun.Instance.State == RunState.Playing;
            // A press during a wave is kept for the next one, so a steady rhythm never loses a wave.
            if (playing && !Locked && player.Input.Wave.WasPressedThisFrame() && (waving || Time.time < cooldownUntil)) waveQueued = true;
            bool start = playing && !Locked && !waving && Time.time >= cooldownUntil
                         && (player.Input.Wave.WasPressedThisFrame() || waveQueued);
            if (start)
            {
                waveQueued = false;
                waving = true;
                firedThisWave = false;
                waveT = 0f;
                Sfx.Play(Sfx.Whoosh, 0.35f);
                if (Keyed && motion.Action == null || Keyed && motion.Action == "Wave") motion.Play("Wave", 0.08f);
            }

            // Waving is done standing still, facing what you greet.
            player.GestureSlow = Mathf.MoveTowards(player.GestureSlow, waving ? 0f : 1f, Time.deltaTime * (waving ? 12f : 3f));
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
            offer = Mathf.MoveTowards(offer, Offering ? 1f : 0f, Time.deltaTime * 3.5f);
            reach = Mathf.Max(reach, Mathf.SmoothStep(0f, 1f, offer) * 0.9f);

            float strike = 0f;
            if (strikeT < 1f)
            {
                strikeT = Mathf.MoveTowards(strikeT, 1f, Time.deltaTime / 0.35f);
                strike = Mathf.Sin(strikeT * Mathf.PI);
            }
            bladeRaiseShown = Mathf.MoveTowards(bladeRaiseShown, strikeT < 1f ? 0f : BladeRaise, Time.deltaTime * 4f);
            float lift = bladeRaiseShown;
            UpdateSheath();
            if (heldDog && heldDog.activeSelf)
            {
                float w = DogSquirm;
                heldDog.transform.localPosition = heldDogRest + new Vector3(Mathf.Sin(Time.time * 23f) * 0.03f, Mathf.Abs(Mathf.Sin(Time.time * 17f)) * 0.03f, 0f) * w;
                heldDog.transform.localRotation = heldDogRot * Quaternion.Euler(Mathf.Sin(Time.time * 19f) * 14f * w, 0f, Mathf.Sin(Time.time * 27f) * 10f * w);
            }

            if (Keyed)
            {
                UpdateKeyed();
                return;
            }
            if (sword) rightArm.gameObject.SetActive(!sword.Shown);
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
