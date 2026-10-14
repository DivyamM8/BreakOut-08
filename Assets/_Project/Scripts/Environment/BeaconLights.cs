using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// Fades a wall beacon's turning beams out while they point back towards the wall it hangs on. The lights cast no
    /// shadows, so a beam aimed at the wall would otherwise shine straight through it into the room behind.
    /// The beacon faces local +Z (into its room). Placed by the Emergency_Beacon kit piece.
    /// </summary>
    public class BeaconLights : MonoBehaviour
    {
        [SerializeField] private Light[] beams = new Light[0];
        [SerializeField, Min(0f)] private float intensity = 20f;
        [Tooltip("Facing (dot product with the beacon's forward) at which a beam is fully off.")]
        [SerializeField, Range(-1f, 1f)] private float offBelow = -0.15f;
        [Tooltip("Facing at which a beam is fully on.")]
        [SerializeField, Range(-1f, 1f)] private float fullAbove = 0.45f;

        private void Update()
        {
            Vector3 forward = transform.forward;
            foreach (Light beam in beams)
            {
                if (beam == null)
                    continue;
                Vector3 direction = beam.transform.forward;
                direction.y = 0f;
                float facing = Vector3.Dot(direction.normalized, forward);
                beam.intensity = intensity * Mathf.InverseLerp(offBelow, fullAbove, facing);
            }
        }
    }
}
