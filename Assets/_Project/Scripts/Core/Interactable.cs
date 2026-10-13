using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// Something the player can use with E (doors now; keys, pickups and the weapon selection later).
    /// PlayerInteractor finds it through the collider the player looks at, so the collider must be on this object
    /// or one of its children.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>Short action text for the on-screen prompt, e.g. "Open door".</summary>
        public abstract string Prompt { get; }

        public virtual bool CanInteract => isActiveAndEnabled;

        /// <param name="user">The transform of whoever uses it (the player).</param>
        public abstract void Interact(Transform user);
    }
}
