using UnityEngine;
using UnityEngine.InputSystem;

namespace BreakOut08.Player
{
    /// <summary>
    /// The only component that reads player input. Wraps the "Player" map of the
    /// project-wide input actions asset (Project Settings > Input System Package).
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        private const string PlayerMapName = "Player";

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction crouchAction;
        private InputAction sprintAction;
        private InputAction interactAction;
        private InputAction freeCameraAction;
        private InputAction placePlayerAction;

        public Vector2 Move => moveAction?.ReadValue<Vector2>() ?? Vector2.zero;
        public Vector2 Look => lookAction?.ReadValue<Vector2>() ?? Vector2.zero;
        public bool JumpPressed => jumpAction != null && jumpAction.WasPressedThisFrame();
        public bool CrouchPressed => crouchAction != null && crouchAction.WasPressedThisFrame();
        public bool SprintHeld => sprintAction != null && sprintAction.IsPressed();
        public bool InteractPressed => interactAction != null && interactAction.WasPressedThisFrame();
        public bool JumpHeld => jumpAction != null && jumpAction.IsPressed();
        public bool CrouchHeld => crouchAction != null && crouchAction.IsPressed();
        /// <summary>F1: toggles the debug free-fly camera (Editor and development builds only).</summary>
        public bool FreeCameraTogglePressed => freeCameraAction != null && freeCameraAction.WasPressedThisFrame();
        /// <summary>F2: while flying the debug camera, put the player where the camera is (Editor and development builds only).</summary>
        public bool PlacePlayerPressed => placePlayerAction != null && placePlayerAction.WasPressedThisFrame();

        private void Awake()
        {
            InputActionAsset actions = InputSystem.actions;
            if (actions == null)
            {
                Debug.LogError("No project-wide input actions asset is assigned (Project Settings > Input System Package).", this);
                enabled = false;
                return;
            }

            playerMap = actions.FindActionMap(PlayerMapName, throwIfNotFound: true);
            moveAction = playerMap.FindAction("Move", throwIfNotFound: true);
            lookAction = playerMap.FindAction("Look", throwIfNotFound: true);
            jumpAction = playerMap.FindAction("Jump", throwIfNotFound: true);
            crouchAction = playerMap.FindAction("Crouch", throwIfNotFound: true);
            sprintAction = playerMap.FindAction("Sprint", throwIfNotFound: true);
            interactAction = playerMap.FindAction("Interact", throwIfNotFound: true);
            freeCameraAction = playerMap.FindAction("ToggleFreeCamera", throwIfNotFound: true);
            placePlayerAction = playerMap.FindAction("PlacePlayerHere", throwIfNotFound: true);
        }

        private void OnEnable()
        {
            playerMap?.Enable();
        }

        private void OnDisable()
        {
            playerMap?.Disable();
        }
    }
}
