using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// A simple explosion: a glowing sphere that swells, holds and collapses, with a light that flares and fades.
    /// Destroys itself when done. Spawned by the escape sequence.
    /// </summary>
    public class Fireball : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float duration = 1.8f;
        [SerializeField, Min(0.1f)] private float maxDiameter = 14f;
        [SerializeField] private Light flash;
        [SerializeField, Min(0f)] private float flashIntensity = 60f;

        private float elapsed;

        private void Start()
        {
            transform.localScale = Vector3.zero;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            if (progress >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // Swell quickly over the first 35 %, then collapse.
            float size = progress < 0.35f
                ? Mathf.Sqrt(progress / 0.35f)
                : 1f - Mathf.SmoothStep(0f, 1f, (progress - 0.35f) / 0.65f);
            transform.localScale = Vector3.one * (maxDiameter * size);
            if (flash != null)
                flash.intensity = flashIntensity * (1f - progress) * (1f - progress);
        }
    }
}
