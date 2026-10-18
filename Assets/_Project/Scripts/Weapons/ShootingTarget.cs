using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Weapons
{
    /// <summary>
    /// A pop-up shooting target for testing weapons (Sandbox_Weapons). Logs every hit with its damage, falls back
    /// when its health runs out, and stands up again after a few seconds with full health.
    /// The object it is on is the hinge at the target's foot.
    /// </summary>
    public class ShootingTarget : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float health = 100f;
        [SerializeField, Min(0.5f)] private float resetSeconds = 3f;

        private float remaining;
        private float downUntil;
        private float tilt;

        private void Awake()
        {
            remaining = health;
        }

        public void TakeDamage(float amount, Vector3 point, Vector3 direction)
        {
            if (remaining <= 0f)
                return;
            remaining -= amount;
            float distance = Camera.main != null ? Vector3.Distance(Camera.main.transform.position, point) : 0f;
            Debug.Log($"[Target] {name}: hit for {amount:0.#} at {distance:0} m, {Mathf.Max(0f, remaining):0} left");
            if (remaining <= 0f)
                downUntil = Time.time + resetSeconds;
        }

        private void Update()
        {
            bool down = remaining <= 0f;
            if (down && Time.time >= downUntil)
            {
                remaining = health;
                down = false;
            }
            tilt = Mathf.MoveTowards(tilt, down ? 85f : 0f, 400f * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(-tilt, 0f, 0f);
        }
    }
}
