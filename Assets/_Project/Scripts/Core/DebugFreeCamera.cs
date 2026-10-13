using BreakOut08.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BreakOut08.Core
{
    /// <summary>
    /// Debug free-fly camera, Editor and development builds only (removed at start-up in release builds).
    /// F1 toggles between the player and a flying camera: WASD to move, mouse to look, Shift fast, Space up, C down.
    /// The player stays where it was and resumes when you switch back; F2 while flying instead puts the player on the
    /// floor below the camera and switches back. Input comes through PlayerInputReader.
    /// </summary>
    public class DebugFreeCamera : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Camera playerCamera;
        [SerializeField, Min(0.1f)] private float speed = 10f;
        [SerializeField, Min(0.1f)] private float fastSpeed = 35f;
        [Tooltip("Degrees per pixel of mouse movement.")]
        [SerializeField, Min(0.001f)] private float lookSensitivity = 0.1f;

        private Camera flyCamera;
        private float yaw;
        private float pitch;

        public bool IsFlying => flyCamera != null && flyCamera.enabled;

        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                Destroy(this);
                return;
            }
            if (input == null || player == null || playerCamera == null)
            {
                Debug.LogWarning("DebugFreeCamera needs the player's input reader, controller and camera.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            if (IsFlying)
                StopFlying();
        }

        private void Update()
        {
            if (input.FreeCameraTogglePressed)
            {
                if (IsFlying)
                    StopFlying();
                else
                    StartFlying();
            }
            else if (IsFlying && input.PlacePlayerPressed)
            {
                PlacePlayerBelowCamera();
                StopFlying();
            }

            if (IsFlying)
                Fly(Time.unscaledDeltaTime);
        }

        private void StartFlying()
        {
            if (flyCamera == null)
            {
                var cameraObject = new GameObject("DebugFreeCamera");
                // Tagged so Camera.main (used e.g. by LightZoneController) follows the free camera while flying.
                cameraObject.tag = "MainCamera";
                flyCamera = cameraObject.AddComponent<Camera>();
            }
            flyCamera.CopyFrom(playerCamera);
            flyCamera.GetUniversalAdditionalCameraData().renderPostProcessing = playerCamera.GetUniversalAdditionalCameraData().renderPostProcessing;
            flyCamera.transform.SetPositionAndRotation(playerCamera.transform.position, playerCamera.transform.rotation);
            Vector3 euler = playerCamera.transform.eulerAngles;
            yaw = euler.y;
            pitch = euler.x > 180f ? euler.x - 360f : euler.x;

            player.enabled = false;
            playerCamera.enabled = false;
            flyCamera.enabled = true;
            Debug.Log("[DebugFreeCamera] Flying (F1 to return to the player).");
        }

        /// <summary>Moves the player onto the first surface below the free camera (or to the camera itself if there is none).</summary>
        private void PlacePlayerBelowCamera()
        {
            Vector3 target = flyCamera.transform.position;
            if (Physics.Raycast(target, Vector3.down, out RaycastHit hit, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                target = hit.point + Vector3.up * 0.05f;

            // A CharacterController overrides transform changes while enabled, so switch it off for the move.
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.SetPositionAndRotation(target, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;
            Debug.Log($"[DebugFreeCamera] Player placed at {target}.");
        }

        private void StopFlying()
        {
            flyCamera.enabled = false;
            playerCamera.enabled = true;
            player.enabled = true;
            Debug.Log("[DebugFreeCamera] Back to the player.");
        }

        private void Fly(float deltaTime)
        {
            Vector2 look = input.Look * lookSensitivity;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -89f, 89f);
            Transform cameraTransform = flyCamera.transform;
            cameraTransform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            Vector2 move = input.Move;
            float vertical = (input.JumpHeld ? 1f : 0f) - (input.CrouchHeld ? 1f : 0f);
            Vector3 direction = cameraTransform.forward * move.y + cameraTransform.right * move.x + Vector3.up * vertical;
            float currentSpeed = input.SprintHeld ? fastSpeed : speed;
            cameraTransform.position += Vector3.ClampMagnitude(direction, 1f) * currentSpeed * deltaTime;
        }
    }
}
