using UnityEngine;

namespace Prescript
{
    /// <summary>
    /// First-person Proselyte: walk, walk slow, look. Yaw turns the body, pitch and head bob go on CameraRoot,
    /// which the Cinemachine camera follows. No jump and no sprint: the GDD's controls are move and walk slow.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] Transform cameraRoot;
        [SerializeField] ProselyteInput input;

        [Header("Movement")]
        public float walkSpeed = 4f;
        public float slowSpeed = 1.6f;
        public float acceleration = 14f;
        public float gravity = -20f;

        [Header("Look")]
        public float mouseSensitivity = 0.08f;
        public float stickDegreesPerSecond = 150f;
        public float minPitch = -80f;
        public float maxPitch = 80f;

        [Header("Head bob")]
        public float bobFrequency = 1.7f;
        public float bobAmplitude = 0.035f;
        public float bobRoll = 0.6f;
        public float breatheAmplitude = 0.006f;

        public bool MoveLocked { get; set; }
        public bool LookLocked { get; set; }
        public float SpeedMultiplier { get; set; } = 1f;
        public float NormalizedSpeed { get; private set; }
        public Transform CameraRoot => cameraRoot;
        public ProselyteInput Input => input;

        CharacterController cc;
        Vector3 velocity;
        Vector3 rootBase;
        float yaw, pitch, bobPhase, bobBlend;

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

            if (canAct && !LookLocked)
            {
                Vector2 m = input.LookMouse.ReadValue<Vector2>() * mouseSensitivity;
                Vector2 s = input.LookStick.ReadValue<Vector2>() * (stickDegreesPerSecond * dt);
                yaw += m.x + s.x;
                pitch = Mathf.Clamp(pitch - (m.y + s.y), minPitch, maxPitch);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Vector2 mv = canAct && !MoveLocked ? Vector2.ClampMagnitude(input.Move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            float speed = (input.WalkSlow.IsPressed() ? slowSpeed : walkSpeed) * SpeedMultiplier;
            Vector3 wish = (transform.right * mv.x + transform.forward * mv.y) * speed;
            Vector3 horiz = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), wish, acceleration * dt);
            velocity.x = horiz.x;
            velocity.z = horiz.z;
            if (cc.isGrounded && velocity.y < 0f) velocity.y = -2f;
            velocity.y += gravity * dt;
            cc.Move(velocity * dt);

            NormalizedSpeed = walkSpeed > 0f ? horiz.magnitude / walkSpeed : 0f;
            UpdateHeadBob(dt);
        }

        void UpdateHeadBob(float dt)
        {
            // Settle, never freeze: gait blends out over 0.3 s and hands off to a slow breathe.
            bobBlend = Mathf.MoveTowards(bobBlend, Mathf.Clamp01(NormalizedSpeed), dt / 0.3f);
            bobPhase += dt * bobFrequency * Mathf.PI * 2f * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(NormalizedSpeed));
            float bobY = Mathf.Sin(bobPhase * 2f) * bobAmplitude * bobBlend;
            float roll = Mathf.Sin(bobPhase) * bobRoll * bobBlend;
            float breathe = Mathf.Sin(Time.time * Mathf.PI * 2f * 0.22f) * breatheAmplitude;
            cameraRoot.localPosition = rootBase + new Vector3(0f, bobY + breathe, 0f);
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, roll);
        }

        /// <summary>Moves the player instantly, for checkpoints and cutscenes.</summary>
        public void Teleport(Vector3 position, float newYaw)
        {
            cc.enabled = false;
            transform.position = position;
            yaw = newYaw;
            pitch = 0f;
            velocity = Vector3.zero;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cc.enabled = true;
        }
    }
}
