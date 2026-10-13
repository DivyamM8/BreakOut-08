using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Player
{
    /// <summary>
    /// Finds the Interactable the player is looking at (within reach) and uses it when E is pressed.
    /// The HUD prompt reads Focus.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField, Min(0.5f)] private float reach = 2.5f;
        [SerializeField] private LayerMask layers = ~0;

        private PlayerInputReader input;

        /// <summary>The usable thing currently looked at, or null.</summary>
        public Interactable Focus { get; private set; }

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            if (view == null)
            {
                Debug.LogError("PlayerInteractor needs the player's camera.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            Focus = null;
        }

        private void Update()
        {
            Focus = FindFocus();
            if (Focus != null && input.InteractPressed)
                Focus.Interact(transform);
        }

        private Interactable FindFocus()
        {
            Transform eye = view.transform;
            if (!Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, reach, layers, QueryTriggerInteraction.Ignore))
                return null;
            Interactable target = hit.collider.GetComponentInParent<Interactable>();
            return target != null && target.CanInteract ? target : null;
        }
    }
}
