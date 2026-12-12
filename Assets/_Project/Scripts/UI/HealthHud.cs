using BreakOut08.Player;
using TMPro;
using UnityEngine;

namespace BreakOut08.UI
{
    /// <summary>
    /// Health HUD: a bar with the health number and the medkit count at the bottom left; red screen edges that flash
    /// on every hit and pulse while health is low. Hidden while the player is down or after the run ends.
    /// Built by BreakOut08 > Phase 15 > Set Up Health.
    /// </summary>
    public class HealthHud : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private RectTransform barFill;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text medkitText;
        [Tooltip("Red screen-edge overlay (hits and low health).")]
        [SerializeField] private CanvasGroup damageEdges;
        [SerializeField, Min(0.1f)] private float flashFade = 2.5f;
        [SerializeField, Min(0.1f)] private float pulseSpeed = 3.5f;

        private float barWidth;
        private float flash;

        private void Awake()
        {
            if (barFill != null)
                barWidth = barFill.sizeDelta.x;
            if (damageEdges != null)
                damageEdges.alpha = 0f;
        }

        private void OnEnable()
        {
            if (health != null)
                health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Damaged -= OnDamaged;
        }

        private void OnDamaged(float amount)
        {
            flash = Mathf.Clamp01(flash + 0.35f + amount / 60f);
        }

        private void LateUpdate()
        {
            if (health == null)
                return;
            bool visible = health.isActiveAndEnabled && !health.IsDead;
            panel.alpha = visible ? 1f : 0f;

            float fraction = Mathf.Clamp01(health.Health / Mathf.Max(1f, health.MaxHealth));
            if (barFill != null)
                barFill.sizeDelta = new Vector2(barWidth * fraction, barFill.sizeDelta.y);
            healthText.text = Mathf.CeilToInt(health.Health).ToString();
            healthText.color = health.IsLow ? new Color(0.95f, 0.3f, 0.25f) : new Color(0.92f, 0.92f, 0.88f);
            medkitText.text = $"x{health.Medkits}" + (health.Invulnerable ? "   NO DAMAGE (F7)" : health.IsProtected ? "   PROTECTED" : "");

            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * flashFade * 0.5f);
            float pulse = health.IsLow ? 0.25f + 0.2f * Mathf.Sin(Time.unscaledTime * pulseSpeed) : 0f;
            if (damageEdges != null)
                damageEdges.alpha = visible ? Mathf.Max(flash, pulse) : 0f;
        }
    }
}
