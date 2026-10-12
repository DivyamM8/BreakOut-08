using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// Tunable game rules. Lives in _Project/Config. Further rules (health, respawns) are added in the phases that use them.
    /// </summary>
    [CreateAssetMenu(fileName = "GameRules", menuName = "BreakOut08/Game Rules")]
    public class GameRules : ScriptableObject
    {
        [Header("Countdown")]
        [Tooltip("Length of the escape countdown in seconds (20:00 = 1200).")]
        [SerializeField, Min(1f)] private float countdownSeconds = 1200f;

        [Header("Debug (Editor and development builds only)")]
        [Tooltip("Use the short debug countdown instead, e.g. to test Game Over. Ignored in release builds.")]
        [SerializeField] private bool useDebugCountdown;
        [SerializeField, Min(1f)] private float debugCountdownSeconds = 30f;

        public float CountdownSeconds => countdownSeconds;

        /// <summary>True when the debug countdown is switched on and this is the Editor or a development build.</summary>
        public bool DebugCountdownActive => useDebugCountdown && Debug.isDebugBuild;

        /// <summary>The countdown length actually used: the debug length when active, otherwise the real one.</summary>
        public float EffectiveCountdownSeconds => DebugCountdownActive ? debugCountdownSeconds : countdownSeconds;
    }
}
