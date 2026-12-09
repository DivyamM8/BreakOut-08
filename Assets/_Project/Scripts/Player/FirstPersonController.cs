using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Player
{
    /// <summary>
    /// CharacterController-based first-person movement: look, walk, sprint, toggle crouch, jump and gravity.
    /// The transform pivot is at the player's feet; the camera is a child placed at eye height.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputReader))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfig config;
        [SerializeField] private Camera playerCamera;

        private CharacterController controller;
        private PlayerInputReader input;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float pitch;

        public bool IsGrounded => controller.isGrounded;
        public bool IsCrouched { get; private set; }
        public bool IsSprinting { get; private set; }

        /// <summary>Kicks the view up (degrees) and sideways (degrees), e.g. weapon recoil.</summary>
        public void AddRecoil(float upDegrees, float sideDegrees)
        {
            pitch = Mathf.Clamp(pitch - upDegrees, -config.MaxLookAngle, config.MaxLookAngle);
            transform.Rotate(0f, sideDegrees, 0f);
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();

            if (config == null || playerCamera == null)
            {
                Debug.LogError("FirstPersonController needs a PlayerMovementConfig and a Camera assigned.", this);
                enabled = false;
                return;
            }

            controller.radius = config.Radius;
            controller.slopeLimit = config.SlopeLimit;
            controller.stepOffset = config.StepOffset;
            controller.skinWidth = config.SkinWidth;
            SetHeight(config.StandingHeight);
            playerCamera.fieldOfView = config.FieldOfView;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            UpdateLook();
            UpdateCrouch(deltaTime);
            UpdateMovement(deltaTime);
        }

        private void UpdateLook()
        {
            // Mouse delta is already per frame, so it is not scaled by deltaTime.
            Vector2 look = input.Look * config.MouseSensitivity * GameSettings.MouseSensitivity;
            float vertical = config.InvertLookY ? look.y : -look.y;

            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch + vertical, -config.MaxLookAngle, config.MaxLookAngle);
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void UpdateCrouch(float deltaTime)
        {
            if (input.CrouchPressed)
            {
                // Standing up is refused while something is overhead; the player stays crouched.
                if (!IsCrouched)
                    IsCrouched = true;
                else if (HasHeadroomFor(config.StandingHeight))
                    IsCrouched = false;
            }

            float targetHeight = IsCrouched ? config.CrouchHeight : config.StandingHeight;
            if (Mathf.Approximately(controller.height, targetHeight))
                return;

            float nextHeight = Mathf.MoveTowards(controller.height, targetHeight, config.CrouchTransitionSpeed * deltaTime);
            if (nextHeight > controller.height && !HasHeadroomFor(nextHeight))
                return;

            SetHeight(nextHeight);
        }

        private void UpdateMovement(float deltaTime)
        {
            bool grounded = controller.isGrounded;
            Vector2 move = Vector2.ClampMagnitude(input.Move, 1f);

            IsSprinting = input.SprintHeld && !IsCrouched && move.y > 0.1f;
            float speed = IsCrouched ? config.CrouchSpeed : IsSprinting ? config.SprintSpeed : config.WalkSpeed;

            Vector3 targetVelocity = (transform.right * move.x + transform.forward * move.y) * speed;
            float acceleration = grounded ? config.GroundAcceleration : config.AirAcceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * deltaTime);

            if (grounded && verticalVelocity < 0f)
                verticalVelocity = -config.GroundStickForce;

            if (grounded && !IsCrouched && input.JumpPressed)
                verticalVelocity = Mathf.Sqrt(2f * config.JumpHeight * config.Gravity);

            verticalVelocity -= config.Gravity * deltaTime;

            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            CollisionFlags collisions = controller.Move(velocity * deltaTime);

            if ((collisions & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f;
        }

        private bool HasHeadroomFor(float height)
        {
            float extraHeight = height - controller.height;
            if (extraHeight <= 0f)
                return true;

            // Cast the top of the capsule upward. Colliders that already overlap the start sphere
            // (including the player's own) are ignored by SphereCast.
            float radius = controller.radius;
            Vector3 topSphereCenter = transform.position + Vector3.up * (controller.height - radius);
            return !Physics.SphereCast(topSphereCenter, radius * 0.95f, Vector3.up, out _,
                extraHeight + controller.skinWidth, config.CeilingCheckLayers, QueryTriggerInteraction.Ignore);
        }

        private void SetHeight(float height)
        {
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
            playerCamera.transform.localPosition = new Vector3(0f, height - config.EyeOffsetFromTop, 0f);
        }
    }
}
