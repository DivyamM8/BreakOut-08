using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>Makes a light flicker like fire by varying its intensity with smooth noise.</summary>
    [RequireComponent(typeof(Light))]
    public class Flicker : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float baseIntensity = 6f;
        [SerializeField, Range(0f, 1f)] private float variation = 0.45f;
        [SerializeField, Min(0.1f)] private float speed = 9f;

        private Light fireLight;
        private float seed;

        private void Awake()
        {
            fireLight = GetComponent<Light>();
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float noise = Mathf.PerlinNoise(seed, Time.time * speed);
            fireLight.intensity = baseIntensity * (1f - variation + 2f * variation * noise);
        }
    }
}
