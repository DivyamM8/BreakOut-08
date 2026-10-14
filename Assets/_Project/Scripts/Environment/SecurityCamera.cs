using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// Decorative security camera: the head pans slowly left and right and a red LED blinks. It does not detect the player.
    /// Runs on scaled time, so it freezes with the rest of the game. Placed by the Security_Camera kit piece.
    /// </summary>
    public class SecurityCamera : MonoBehaviour
    {
        [Tooltip("The part that pans (rotates about its local Y).")]
        [SerializeField] private Transform head;
        [SerializeField] private Renderer led;
        [SerializeField, Range(0f, 90f)] private float panAngle = 35f;
        [Tooltip("Seconds for one full sweep left, right and back.")]
        [SerializeField, Min(1f)] private float panPeriod = 10f;
        [SerializeField, Min(0.2f)] private float blinkPeriod = 1.2f;
        [Tooltip("Fraction of each blink period the LED is lit.")]
        [SerializeField, Range(0.05f, 0.95f)] private float blinkLitFraction = 0.35f;

        private Quaternion restRotation;
        private float phase;

        private void Awake()
        {
            if (head == null)
            {
                Debug.LogError("SecurityCamera needs its head.", this);
                enabled = false;
                return;
            }
            restRotation = head.localRotation;
            // Cameras start at different points of their sweep so they do not move in step.
            phase = Random.value;
        }

        private void Update()
        {
            float time = Time.time;
            float yaw = Mathf.Sin((time / panPeriod + phase) * Mathf.PI * 2f) * panAngle;
            head.localRotation = restRotation * Quaternion.Euler(0f, yaw, 0f);
            if (led != null)
                led.enabled = Mathf.Repeat(time / blinkPeriod + phase, 1f) < blinkLitFraction;
        }
    }
}
