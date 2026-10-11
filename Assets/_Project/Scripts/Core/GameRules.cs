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

        public float CountdownSeconds => countdownSeconds;
    }
}
