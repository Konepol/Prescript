using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// First-person Proselyte: walk, walk slow, look. Yaw turns the body, pitch and head bob go on CameraRoot,
    /// which the Cinemachine camera follows. No jump and no sprint: the GDD's controls are move and walk slow.
    /// Prescripts can bend it: knockback (P4), backward-only walking (P4 Tier 1), heavy held steps (P5),
    /// kneeling with the head held down (P4 Tier 2), and holding the view on someone (P6, endings).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public enum MoveStyle { Free, BackwardOnly, Heavy }

        [SerializeField] Transform cameraRoot;
        [SerializeField] ProselyteInput input;

        [Header("Movement")]
        public float walkSpeed = 4f;
        public float slowSpeed = 1.6f;
        public float acceleration = 14f;
        public float gravity = -20f;

        [Header("Heavy steps (P5)")]
        [Tooltip("Seconds of held movement for one step.")]
        public float heavyStepHold = 0.55f;
        public float heavyStepLength = 0.6f;
        public float heavyStepSeconds = 0.35f;

        [Header("Look")]
        public float mouseSensitivity = 0.08f;
        public float stickDegreesPerSecond = 150f;
        public float minPitch = -80f;
        public float maxPitch = 80f;
        public float lookTargetSpeed = 90f;

        [Header("Head bob")]
        public float bobFrequency = 1.7f;
        public float bobAmplitude = 0.035f;
        public float bobRoll = 0.6f;
        public float breatheAmplitude = 0.006f;

        public bool MoveLocked { get; set; }
        public bool LookLocked { get; set; }
        public float SpeedMultiplier { get; set; } = 1f;
        /// <summary>Set by the arms: you stand still while you wave.</summary>
        public float GestureSlow { get; set; } = 1f;
        public MoveStyle Style { get; set; } = MoveStyle.Free;
        /// <summary>When set, the view turns to this point and ignores look input.</summary>
        public Transform LookTarget { get; set; }
        /// <summary>When set, pitch is held here (degrees, positive looks down).</summary>
        public float? PitchHold { get; set; }
        /// <summary>Lowers the eyes, e.g. -0.75 to kneel.</summary>
        public float HeightOffset { get; set; }

        public float NormalizedSpeed { get; private set; }
        /// <summary>Raw move input this frame (after locks), for restraint checks.</summary>
        public Vector2 MoveInput { get; private set; }
        public Transform CameraRoot => cameraRoot;
        public ProselyteInput Input => input;
        public float Yaw => yaw;

        CharacterController cc;
        Vector3 velocity, push;
        Vector3 rootBase;
        float yaw, pitch, bobPhase, bobBlend, height;
        float heavyCharge, heavyStepLeft, heavyDip;
        Vector3 kick, kickVel;
        Vector3 heavyDir;

        static bool Playing => NightRun.Instance == null || NightRun.Instance.State == RunState.Playing;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (!input) input = GetComponent<ProselyteInput>();
            yaw = transform.eulerAngles.y;
            rootBase = cameraRoot.localPosition;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool canAct = Playing;

            UpdateLook(dt, canAct);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Vector2 mv = canAct && !MoveLocked ? Vector2.ClampMagnitude(input.Move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            if (Style == MoveStyle.BackwardOnly) mv.y = Mathf.Min(mv.y, 0f);
            MoveInput = mv;

            Vector3 horiz;
            if (Style == MoveStyle.Heavy)
            {
                horiz = HeavyMove(mv, dt);
            }
            else
            {
                float speed = (input.WalkSlow.IsPressed() ? slowSpeed : walkSpeed) * SpeedMultiplier * GestureSlow;
                Vector3 wish = (transform.right * mv.x + transform.forward * mv.y) * speed;
                horiz = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), wish, acceleration * dt);
            }
            velocity.x = horiz.x;
            velocity.z = horiz.z;
            if (cc.isGrounded && velocity.y < 0f) velocity.y = -2f;
            velocity.y += gravity * dt;

            push = Vector3.MoveTowards(push, Vector3.zero, 7f * dt);
            cc.Move((velocity + push) * dt);

            NormalizedSpeed = walkSpeed > 0f ? horiz.magnitude / walkSpeed : 0f;
            height = Mathf.MoveTowards(height, HeightOffset, dt * 1.6f);
            UpdateHeadBob(dt);
        }

        void UpdateLook(float dt, bool canAct)
        {
            if (LookTarget)
            {
                Vector3 d = LookTarget.position - cameraRoot.position;
                Vector3 flat = new Vector3(d.x, 0f, d.z);
                if (flat.sqrMagnitude > 0.0001f)
                {
                    float goalYaw = Quaternion.LookRotation(flat).eulerAngles.y;
                    float goalPitch = -Mathf.Atan2(d.y, flat.magnitude) * Mathf.Rad2Deg;
                    yaw = Mathf.MoveTowardsAngle(yaw, goalYaw, lookTargetSpeed * dt);
                    pitch = Mathf.MoveTowards(pitch, goalPitch, lookTargetSpeed * dt);
                }
                return;
            }
            if (canAct && !LookLocked)
            {
                Vector2 m = input.LookMouse.ReadValue<Vector2>() * mouseSensitivity;
                Vector2 s = input.LookStick.ReadValue<Vector2>() * (stickDegreesPerSecond * dt);
                yaw += m.x + s.x;
                pitch = Mathf.Clamp(pitch - (m.y + s.y), minPitch, maxPitch);
            }
            if (PitchHold.HasValue) pitch = Mathf.MoveTowards(pitch, PitchHold.Value, 120f * dt);
        }

        /// <summary>Each step is earned: hold a direction, then the body lurches one short step.</summary>
        Vector3 HeavyMove(Vector2 mv, float dt)
        {
            if (heavyStepLeft > 0f)
            {
                float step = heavyStepLength / heavyStepSeconds * dt;
                heavyStepLeft = Mathf.Max(0f, heavyStepLeft - step);
                return heavyDir * (heavyStepLength / heavyStepSeconds);
            }
            if (mv.sqrMagnitude > 0.09f)
            {
                heavyCharge += dt;
                if (heavyCharge >= heavyStepHold)
                {
                    heavyCharge = 0f;
                    heavyDir = (transform.right * mv.x + transform.forward * mv.y).normalized;
                    heavyStepLeft = heavyStepLength;
                    heavyDip = 1f;
                    Sfx.Play(Sfx.Footstep, 0.7f);
                }
            }
            else heavyCharge = Mathf.MoveTowards(heavyCharge, 0f, dt);
            return Vector3.zero;
        }

        void UpdateHeadBob(float dt)
        {
            // Settle, never freeze: gait blends out over 0.3 s and hands off to a slow breathe.
            bobBlend = Mathf.MoveTowards(bobBlend, Mathf.Clamp01(NormalizedSpeed), dt / 0.3f);
            bobPhase += dt * bobFrequency * Mathf.PI * 2f * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(NormalizedSpeed));
            heavyDip = Mathf.MoveTowards(heavyDip, 0f, dt * 2.5f);
            float bobY = Mathf.Sin(bobPhase * 2f) * bobAmplitude * bobBlend - Mathf.Sin(heavyDip * Mathf.PI) * 0.06f;
            float roll = Mathf.Sin(bobPhase) * bobRoll * bobBlend;
            float breathe = Mathf.Sin(Time.time * Mathf.PI * 2f * 0.22f) * breatheAmplitude;
            cameraRoot.localPosition = rootBase + new Vector3(0f, bobY + breathe + height, 0f);
            // Kicks spring back like a struck head: fast out, damped return.
            kickVel += (-kick * 90f - kickVel * 13f) * dt;
            kick += kickVel * dt;
            cameraRoot.localRotation = Quaternion.Euler(pitch + kick.x, kick.y, roll + kick.z);
        }

        /// <summary>Shoves the body, e.g. a hit's knockback. Decays over a fraction of a second.</summary>
        public void Push(Vector3 velocityChange)
        {
            velocityChange.y = 0f;
            push += velocityChange;
        }

        /// <summary>Jolts the view (degrees: pitch, yaw, roll), e.g. a blow landing.</summary>
        public void Kick(Vector3 euler)
        {
            kick += euler;
            kickVel += euler * 6f;
        }

        /// <summary>Moves the player instantly, for checkpoints and cutscenes.</summary>
        public void Teleport(Vector3 position, float newYaw)
        {
            cc.enabled = false;
            transform.position = position;
            yaw = newYaw;
            pitch = 0f;
            velocity = Vector3.zero;
            push = Vector3.zero;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cc.enabled = true;
        }

        /// <summary>Turns the body to a heading without moving it (cutscenes, test drivers).</summary>
        public void FaceYaw(float newYaw) => yaw = newYaw;
        /// <summary>Sets the view pitch directly (degrees, positive looks down). For tests and staging.</summary>
        public void FacePitch(float newPitch) => pitch = newPitch;

        /// <summary>Clears every Prescript constraint.</summary>
        public void ResetConstraints()
        {
            MoveLocked = LookLocked = false;
            SpeedMultiplier = 1f;
            Style = MoveStyle.Free;
            LookTarget = null;
            PitchHold = null;
            HeightOffset = 0f;
        }
    }
}
