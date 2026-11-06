using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Enemies
{
    /// <summary>
    /// A collider on a body part (the head) that passes the player's damage to the enemy's EnemyHealth, multiplied.
    /// The player's shots find it before the body because it sits on its own collider on the head bone.
    /// </summary>
    public class EnemyHitbox : MonoBehaviour, IDamageable
    {
        [SerializeField] private EnemyHealth health;
        [SerializeField, Min(0f)] private float multiplier = 2f;

        public void SetUp(EnemyHealth owner, float damageMultiplier)
        {
            health = owner;
            multiplier = damageMultiplier;
        }

        public void TakeDamage(float amount, Vector3 point, Vector3 direction)
        {
            if (health != null)
                health.TakeUnarmoured(amount * multiplier, point, direction);
        }
    }
}
