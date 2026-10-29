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
        private readonly RaycastHit[] hits = new RaycastHit[16];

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
            // The nearest hit that is not the player: the camera sits inside the player's capsule, and when looking
            // down (at a supply on the floor or a low table) the ray would otherwise stop on the player's own body.
            Transform eye = view.transform;
            int count = Physics.RaycastNonAlloc(eye.position, eye.forward, hits, reach, layers, QueryTriggerInteraction.Ignore);
            Collider nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform) || hits[i].distance >= nearestDistance)
                    continue;
                nearest = hits[i].collider;
                nearestDistance = hits[i].distance;
            }
            if (nearest == null)
                return null;
            Interactable target = nearest.GetComponentInParent<Interactable>();
            return target != null && target.CanInteract ? target : null;
        }
    }
}
