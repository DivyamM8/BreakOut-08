using System;
using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Enemies
{
    /// <summary>
    /// An enemy's health (Phase 17). Hit through IDamageable by the player's shots: the body collider on the enemy's
    /// root, or an EnemyHitbox (the head) that multiplies the damage. Raises Damaged (with the shot's direction) and
    /// Died once.
    /// </summary>
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        public float Health { get; private set; } = 100f;
        public float MaxHealth { get; private set; } = 100f;
        public bool IsDead { get; private set; }

        /// <summary>Damage taken, and the direction the shot travelled.</summary>
        public event Action<float, Vector3> Damaged;
        public event Action Died;

        /// <summary>Sets the starting health (from the enemy's config and floor).</summary>
        public void Init(float maxHealth)
        {
            MaxHealth = Health = Mathf.Max(1f, maxHealth);
            IsDead = false;
        }

        public void TakeDamage(float amount, Vector3 point, Vector3 direction)
        {
            if (IsDead || amount <= 0f)
                return;
            Health = Mathf.Max(0f, Health - amount);
            Damaged?.Invoke(amount, direction);
            if (Health <= 0f)
            {
                IsDead = true;
                Died?.Invoke();
            }
        }
    }
}
