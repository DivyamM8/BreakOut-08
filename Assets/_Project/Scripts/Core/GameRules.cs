using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// Tunable game rules. Lives in _Project/Config.
    /// </summary>
    [CreateAssetMenu(fileName = "GameRules", menuName = "BreakOut08/Game Rules")]
    public class GameRules : ScriptableObject
    {
        [Header("Countdown")]
        [Tooltip("Length of the escape countdown in seconds (20:00 = 1200).")]
        [SerializeField, Min(1f)] private float countdownSeconds = 1440f;

        [Header("Health (decision 12, §2.9)")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [Tooltip("Health restored by one medkit.")]
        [SerializeField, Min(1f)] private float medkitHeal = 25f;
        [Tooltip("Seconds a medkit takes to use (the weapon is lowered meanwhile).")]
        [SerializeField, Min(0.1f)] private float medkitSeconds = 1f;
        [SerializeField, Min(1)] private int maxMedkits = 6;
        [Tooltip("Respawns per run; the death after the last one is Game Over.")]
        [SerializeField, Min(0)] private int respawns = 1;
        [Tooltip("Below this health the screen edges pulse red and a heartbeat plays.")]
        [SerializeField, Min(0f)] private float lowHealth = 25f;

        [Header("Debug (Editor and development builds only)")]
        [Tooltip("F3 hurts the player by this much, to test damage and respawn before enemies exist.")]
        [SerializeField, Min(0f)] private float debugHurtAmount = 20f;
        [Tooltip("Use the short debug countdown instead, e.g. to test Game Over. Ignored in release builds.")]
        [SerializeField] private bool useDebugCountdown;
        [SerializeField, Min(1f)] private float debugCountdownSeconds = 30f;

        public float CountdownSeconds => countdownSeconds;
        public float MaxHealth => maxHealth;
        public float MedkitHeal => medkitHeal;
        public float MedkitSeconds => medkitSeconds;
        public int MaxMedkits => maxMedkits;
        public int Respawns => respawns;
        public float LowHealth => lowHealth;
        public float DebugHurtAmount => debugHurtAmount;

        /// <summary>True when the debug countdown is switched on and this is the Editor or a development build.</summary>
        public bool DebugCountdownActive => useDebugCountdown && Debug.isDebugBuild;

        /// <summary>The countdown length actually used: the debug length when active, otherwise the real one.</summary>
        public float EffectiveCountdownSeconds => DebugCountdownActive ? debugCountdownSeconds : countdownSeconds;
    }
}
