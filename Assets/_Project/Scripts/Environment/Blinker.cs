using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// Switches renderers (e.g. an LED or a strobe lens) on and off in a repeating pattern. Runs on scaled time, so it
    /// freezes with the rest of the game. Used by motion detectors and warning strobes.
    /// </summary>
    public class Blinker : MonoBehaviour
    {
        [SerializeField] private Renderer[] lit = new Renderer[0];
        [SerializeField, Min(0.1f)] private float period = 1f;
        [Tooltip("Fraction of each period the renderers are on.")]
        [SerializeField, Range(0.02f, 0.98f)] private float litFraction = 0.5f;

        private float phase;
        private bool shown = true;

        private void Awake()
        {
            phase = Random.value;
        }

        private void Update()
        {
            bool on = Mathf.Repeat(Time.time / period + phase, 1f) < litFraction;
            if (on == shown)
                return;
            shown = on;
            foreach (Renderer part in lit)
            {
                if (part != null)
                    part.enabled = on;
            }
        }
    }
}
