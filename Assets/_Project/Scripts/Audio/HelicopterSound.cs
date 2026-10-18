using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Audio
{
    /// <summary>
    /// The helicopter's rotor sound: a quiet slow idle while it waits on the pad, rising in pitch and loudness with
    /// the rotor speed for the take-off. While it waits it is only heard on the roof (the listener no more than a
    /// few metres below the pad, fading in up the last stairs); once its rotors speed up for the escape it is heard
    /// from everywhere. Added to the helicopter at runtime by the SoundSystem.
    /// </summary>
    [RequireComponent(typeof(Helicopter))]
    public class HelicopterSound : MonoBehaviour
    {
        // On the roof the listener (eye height) is about 1.6 m above the pad; one floor down (G5) about 2.4 m below it.
        [Tooltip("While idle, fully heard when the listener is no lower than this below the helipad (m).")]
        [SerializeField] private float roofBelow = 0f;
        [Tooltip("Metres below that height over which the idle sound fades out (the top of the roof stairs).")]
        [SerializeField, Min(0.1f)] private float fadeHeight = 1.5f;

        private Helicopter helicopter;
        private AudioSource source;
        private AudioListener listener;
        private float idleSpeed = -1f;

        private void Start()
        {
            helicopter = GetComponent<Helicopter>();
            SoundSystem system = SoundSystem.Instance;
            AudioClip clip = system != null ? system.Config.LoopClip(AudioConfig.Loop.Helicopter) : null;
            if (clip == null)
            {
                enabled = false;
                return;
            }
            var holder = new GameObject("Rotor_Sound");
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = Vector3.up * 2f;
            source = holder.AddComponent<AudioSource>();
            SoundSystem.Configure3D(source, 120f);
            source.clip = clip;
            source.loop = true;
            source.Play();
        }

        private void Update()
        {
            float speed = helicopter.RotorSpeed;
            if (idleSpeed < 0f)
                idleSpeed = speed;
            source.pitch = 0.55f + 0.6f * speed;
            float level = SoundSystem.Instance != null ? SoundSystem.Instance.Config.LoopLevel(AudioConfig.Loop.Helicopter) : 0f;

            // Taking off (rotors above their idle speed): heard everywhere. Waiting: only on the roof.
            float reach = 1f;
            if (speed <= idleSpeed + 0.01f)
            {
                if (listener == null)
                    listener = FindAnyObjectByType<AudioListener>();
                float below = listener != null ? transform.position.y - listener.transform.position.y : 0f;
                reach = Mathf.Clamp01(1f - (below - roofBelow) / fadeHeight);
            }
            source.volume = level * (0.25f + 0.75f * speed) * reach;
        }
    }
}
