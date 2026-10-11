using UnityEngine;

namespace BreakOut08.Environment
{
    public enum LayoutMarkerType
    {
        PlayerSpawn,
        WeaponSelection,
        TimerStart,
        WallClock,
    }

    /// <summary>
    /// A named spot generated from a floor layout (spawn point, weapon-selection area, timer start, clock).
    /// Later systems find these instead of hard-coding positions.
    /// </summary>
    public class LayoutMarker : MonoBehaviour
    {
        [SerializeField] private LayoutMarkerType type;

        public LayoutMarkerType Type => type;

        private void OnDrawGizmos()
        {
            Gizmos.color = type switch
            {
                LayoutMarkerType.PlayerSpawn => Color.green,
                LayoutMarkerType.WeaponSelection => Color.cyan,
                LayoutMarkerType.TimerStart => Color.red,
                _ => Color.yellow,
            };
            Vector3 centre = transform.position + Vector3.up * 0.5f;
            Gizmos.DrawWireSphere(centre, 0.4f);
            Gizmos.DrawLine(centre, centre + transform.forward);
        }
    }
}
