using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// Something bullets can hurt (shooting targets now; enemies later). Found through the hit collider
    /// (GetComponentInParent), so the collider may be on this object or one of its children.
    /// </summary>
    public interface IDamageable
    {
        /// <param name="amount">Damage in health points.</param>
        /// <param name="point">Where it was hit.</param>
        /// <param name="direction">Direction the shot travelled.</param>
        void TakeDamage(float amount, Vector3 point, Vector3 direction);
    }
}
