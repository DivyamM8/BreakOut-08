using UnityEngine;

namespace BreakOut08.Player
{
    /// <summary>
    /// Tunable values for the first-person controller. Lives in _Project/Config.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "BreakOut08/Player Movement Config")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Header("Speeds (m/s)")]
        [SerializeField, Min(0f)] private float walkSpeed = 4f;
        [SerializeField, Min(0f)] private float sprintSpeed = 7.5f;
        [SerializeField, Min(0f)] private float crouchSpeed = 2f;
        [Tooltip("How quickly the player speeds up and slows down on the ground (m/s²).")]
        [SerializeField, Min(0.1f)] private float groundAcceleration = 40f;
        [Tooltip("How much the player can steer while in the air (m/s²).")]
        [SerializeField, Min(0f)] private float airAcceleration = 8f;

        [Header("Jumping and gravity")]
        [SerializeField, Min(0f)] private float jumpHeight = 1f;
        [Tooltip("Downward acceleration (m/s²). Real gravity is 9.81; games usually feel better a bit higher.")]
        [SerializeField, Min(0.1f)] private float gravity = 15f;
        [Tooltip("Small downward speed applied while grounded so the player sticks to slopes and stairs.")]
        [SerializeField, Min(0f)] private float groundStickForce = 2f;

        [Header("Body (m)")]
        [SerializeField, Min(0.5f)] private float standingHeight = 1.8f;
        [SerializeField, Min(0.5f)] private float crouchHeight = 1f;
        [SerializeField, Min(0.1f)] private float radius = 0.35f;
        [Tooltip("Distance from the top of the body down to the camera.")]
        [SerializeField, Min(0f)] private float eyeOffsetFromTop = 0.15f;
        [Tooltip("How fast the body height changes when crouching or standing (m/s).")]
        [SerializeField, Min(0.1f)] private float crouchTransitionSpeed = 5f;
        [SerializeField, Range(0f, 90f)] private float slopeLimit = 45f;
        [Tooltip("Highest step the player walks up without jumping.")]
        [SerializeField, Min(0f)] private float stepOffset = 0.3f;
        [SerializeField, Min(0.001f)] private float skinWidth = 0.035f;
        [Tooltip("Layers that block standing up from a crouch.")]
        [SerializeField] private LayerMask ceilingCheckLayers = ~0;

        [Header("Camera")]
        [SerializeField, Range(50f, 110f)] private float fieldOfView = 75f;
        [Tooltip("Degrees of rotation per pixel of mouse movement.")]
        [SerializeField, Min(0.001f)] private float mouseSensitivity = 0.1f;
        [SerializeField, Range(0f, 89f)] private float maxLookAngle = 85f;
        [SerializeField] private bool invertLookY;

        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float CrouchSpeed => crouchSpeed;
        public float GroundAcceleration => groundAcceleration;
        public float AirAcceleration => airAcceleration;
        public float JumpHeight => jumpHeight;
        public float Gravity => gravity;
        public float GroundStickForce => groundStickForce;
        public float StandingHeight => standingHeight;
        public float CrouchHeight => crouchHeight;
        public float Radius => radius;
        public float EyeOffsetFromTop => eyeOffsetFromTop;
        public float CrouchTransitionSpeed => crouchTransitionSpeed;
        public float SlopeLimit => slopeLimit;
        public float StepOffset => stepOffset;
        public float SkinWidth => skinWidth;
        public LayerMask CeilingCheckLayers => ceilingCheckLayers;
        public float FieldOfView => fieldOfView;
        public float MouseSensitivity => mouseSensitivity;
        public float MaxLookAngle => maxLookAngle;
        public bool InvertLookY => invertLookY;

        private void OnValidate()
        {
            // The capsule must stay at least as tall as it is wide, and crouching must not make the player taller.
            standingHeight = Mathf.Max(standingHeight, radius * 2f);
            crouchHeight = Mathf.Clamp(crouchHeight, radius * 2f, standingHeight);
            stepOffset = Mathf.Min(stepOffset, crouchHeight);
            eyeOffsetFromTop = Mathf.Min(eyeOffsetFromTop, crouchHeight * 0.5f);
        }
    }
}
