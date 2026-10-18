using UnityEngine;

namespace BreakOut08.Audio
{
    /// <summary>
    /// A continuous positional sound (computer hum, generator, siren, fire), with its clip taken from the SoundSystem's
    /// AudioConfig at start and its level followed live (Sound Mixer sliders). Alarm sounds wait until the countdown
    /// starts. Put on kit pieces and props by the editor
    /// tools, or added at runtime with Configure.
    /// </summary>
    public class LoopingSound : MonoBehaviour
    {
        [SerializeField] private AudioConfig.Loop sound;
        [Tooltip("This copy's share of the sound's level in AudioConfig (1 = as set there).")]
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Min(1f)] private float maxDistance = 10f;
        [Tooltip("Silent until the countdown starts (sirens).")]
        [SerializeField] private bool onlyDuringAlarm;
        [Tooltip("Height of the sound above this object's pivot.")]
        [SerializeField] private float height = 1f;

        private AudioSource source;

        public AudioSource Source => source;

        /// <summary>Sets the sound up from code; call right after AddComponent, before Start.</summary>
        public void Configure(AudioConfig.Loop loop, float loopVolume, float range, bool alarm, float offsetHeight)
        {
            sound = loop;
            volume = loopVolume;
            maxDistance = range;
            onlyDuringAlarm = alarm;
            height = offsetHeight;
        }

        private void Start()
        {
            SoundSystem system = SoundSystem.Instance;
            AudioClip clip = system != null ? system.Config.LoopClip(sound) : null;
            if (clip == null)
            {
                enabled = false;
                return;
            }

            var holder = new GameObject("Sound");
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = Vector3.up * height;
            source = holder.AddComponent<AudioSource>();
            SoundSystem.Configure3D(source, maxDistance);
            source.clip = clip;
            source.loop = true;
            source.volume = volume * system.Config.LoopLevel(sound);
            // Start each copy at a different point, so identical sounds do not play in step.
            source.time = Random.Range(0f, clip.length * 0.95f);

            if (!onlyDuringAlarm || SoundSystem.AlarmsActive)
                source.Play();
            else
                SoundSystem.AlarmsStarted += Begin;
        }

        private void Update()
        {
            if (source != null && SoundSystem.Instance != null)
                source.volume = volume * SoundSystem.Instance.Config.LoopLevel(sound);
        }

        private void OnDestroy()
        {
            SoundSystem.AlarmsStarted -= Begin;
        }

        private void Begin()
        {
            SoundSystem.AlarmsStarted -= Begin;
            if (source != null)
                source.Play();
        }
    }
}
