using System;
using BreakOut08.Core;
using BreakOut08.Timer;
using UnityEngine;

namespace BreakOut08.Audio
{
    /// <summary>Short sounds other systems can ask for by name.</summary>
    public enum SoundCue { DoorOpen, DoorClose, Explosion, BigExplosion }

    /// <summary>
    /// The game's sound hub (Level/Systems/SoundSystem). Plays short sounds from a small pool of voices, so doors and
    /// other objects need no audio setup of their own; when the countdown starts, sounds the klaxon and then one
    /// building-wide alarm wail in waves (on/off from AudioConfig); beeps the nearest wall clock in the last minute;
    /// plays the detonation on Game Over and silences the alarm when the run ends.
    /// Created by BreakOut08 > Phase 13 > Set Up Sound. Without it every call is silently ignored.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class SoundSystem : MonoBehaviour
    {
        /// <summary>Volume group of a short sound (each has its own level in AudioConfig).</summary>
        public enum Group { Effects, Gunshots }

        [SerializeField] private AudioConfig config;
        [SerializeField] private CountdownTimer timer;
        [SerializeField] private GameStateController gameState;
        [Tooltip("Positional voices for short sounds; the oldest is reused when all are busy.")]
        [SerializeField, Min(4)] private int voices = 24;

        private AudioSource[] pool;
        private AudioSource[] flatVoices;
        private AudioSource flat;
        private int nextVoice;
        private int nextFlatVoice;
        private AudioSource alarm;
        private AudioSource klaxon;
        private float alarmClock;
        private bool runOver;
        private WallClockDisplay[] clocks = new WallClockDisplay[0];

        public static SoundSystem Instance { get; private set; }

        /// <summary>True once the countdown has started; sirens and other alarm sounds play from then on.</summary>
        public static bool AlarmsActive { get; private set; }

        /// <summary>Raised once, when the countdown starts.</summary>
        public static event Action AlarmsStarted;

        public AudioConfig Config => config;

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogError("SoundSystem needs the AudioConfig.", this);
                enabled = false;
                return;
            }
            Instance = this;
            AlarmsActive = false;
            pool = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                var voice = new GameObject($"Voice_{i:00}");
                voice.transform.SetParent(transform, false);
                pool[i] = voice.AddComponent<AudioSource>();
                Configure3D(pool[i], 20f);
            }
            flat = gameObject.AddComponent<AudioSource>();
            flat.playOnAwake = false;
            flat.spatialBlend = 0f;
            klaxon = gameObject.AddComponent<AudioSource>();
            klaxon.playOnAwake = false;
            klaxon.spatialBlend = 0f;
            alarm = gameObject.AddComponent<AudioSource>();
            alarm.playOnAwake = false;
            alarm.spatialBlend = 0f;
            alarm.loop = true;
            alarm.volume = 0f;
            // Enough flat voices for fast gunfire overlapping footsteps and reloads.
            flatVoices = new AudioSource[8];
            for (int i = 0; i < flatVoices.Length; i++)
            {
                flatVoices[i] = gameObject.AddComponent<AudioSource>();
                flatVoices[i].playOnAwake = false;
                flatVoices[i].spatialBlend = 0f;
            }
        }

        private void OnEnable()
        {
            if (timer != null)
            {
                timer.Started += OnCountdownStarted;
                timer.SecondTicked += OnSecond;
            }
            if (gameState != null)
                gameState.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (timer != null)
            {
                timer.Started -= OnCountdownStarted;
                timer.SecondTicked -= OnSecond;
            }
            if (gameState != null)
                gameState.StateChanged -= OnStateChanged;
            if (Instance == this)
                Instance = null;
        }

        private void Start()
        {
            clocks = FindObjectsByType<WallClockDisplay>(FindObjectsInactive.Exclude);
            Helicopter helicopter = Helicopter.Current;
            if (helicopter != null)
                helicopter.gameObject.AddComponent<HelicopterSound>();
        }

        /// <summary>Sets a source up as a positional sound that fades out linearly to <paramref name="maxDistance"/>.</summary>
        public static void Configure3D(AudioSource source, float maxDistance)
        {
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
        }

        /// <summary>Plays a named sound at a position (does nothing without a SoundSystem in the scene).</summary>
        public static void Play(SoundCue cue, Vector3 position)
        {
            if (Instance == null)
                return;
            AudioConfig c = Instance.config;
            switch (cue)
            {
                case SoundCue.DoorOpen:
                    PlayAt(c.DoorOpen, position, c.DoorOpenLevel, 15f, 0.05f, c.DoorPitch);
                    break;
                case SoundCue.DoorClose:
                    PlayAt(c.DoorClose, position, c.DoorCloseLevel, 22f, 0.05f, c.DoorPitch);
                    break;
                case SoundCue.Explosion:
                    PlayAt(c.Explosions, position, c.ExplosionLevel, 250f, 0.15f);
                    break;
                default:
                    PlayFlat(c.BigExplosions, c.BigExplosionLevel);
                    break;
            }
        }

        /// <summary>Plays one of <paramref name="clips"/> at a position, with a little random pitch.</summary>
        public static void PlayAt(AudioClip[] clips, Vector3 position, float volume, float maxDistance, float pitchJitter = 0.06f, float pitch = 1f)
        {
            AudioClip clip = Pick(clips);
            if (Instance == null || clip == null)
                return;
            AudioSource voice = Instance.pool[Instance.nextVoice];
            Instance.nextVoice = (Instance.nextVoice + 1) % Instance.pool.Length;
            voice.transform.position = position;
            voice.maxDistance = maxDistance;
            voice.pitch = pitch + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            voice.volume = volume * Instance.config.EffectsVolume;
            voice.clip = clip;
            voice.Play();
        }

        /// <summary>Plays one of <paramref name="clips"/> without position (the player's own sounds, stingers).</summary>
        public static void PlayFlat(AudioClip[] clips, float volume, float pitchJitter = 0f, float pitch = 1f, Group group = Group.Effects)
        {
            AudioClip clip = Pick(clips);
            if (Instance == null || clip == null)
                return;
            AudioSource voice = Instance.flatVoices[Instance.nextFlatVoice];
            Instance.nextFlatVoice = (Instance.nextFlatVoice + 1) % Instance.flatVoices.Length;
            voice.pitch = pitch + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            voice.volume = volume * Instance.config.EffectsVolume * (group == Group.Gunshots ? Instance.config.GunshotLevel : 1f);
            voice.clip = clip;
            voice.Play();
        }

        private static AudioClip Pick(AudioClip[] clips)
        {
            return clips == null || clips.Length == 0 ? null : clips[UnityEngine.Random.Range(0, clips.Length)];
        }

        private void OnCountdownStarted()
        {
            PlayKlaxon();
            AlarmsActive = true;
            AlarmsStarted?.Invoke();
            if (config.Siren != null)
            {
                alarm.clip = config.Siren;
                alarm.Play();
                // The first wave begins just after the klaxon.
                alarmClock = -2.5f;
            }
        }

        /// <summary>Sounds the klaxon (also used by the Sound Mixer's test button).</summary>
        public void PlayKlaxon()
        {
            if (config.Klaxon == null)
                return;
            klaxon.pitch = config.KlaxonPitch;
            klaxon.PlayOneShot(config.Klaxon, config.KlaxonLevel * config.AlarmVolume);
        }

        /// <summary>Plays one alarm wave at once (Sound Mixer test button), even before the countdown starts.</summary>
        public void TestAlarm()
        {
            if (config.Siren == null)
                return;
            alarm.clip = config.Siren;
            if (!alarm.isPlaying)
                alarm.Play();
            testAlarmUntil = Time.unscaledTime + 8f;
        }

        private float testAlarmUntil = -1f;

        private void Update()
        {
            AudioListener.volume = config.MasterVolume * GameSettings.MasterVolume;
            klaxon.pitch = config.KlaxonPitch;
            alarm.pitch = config.AlarmWailPitch;
            if (Time.unscaledTime < testAlarmUntil)
            {
                alarm.volume = config.LoopLevel(AudioConfig.Loop.Siren);
                return;
            }
            if (!AlarmsActive && alarm.isPlaying)
            {
                alarm.volume = Mathf.MoveTowards(alarm.volume, 0f, Time.unscaledDeltaTime * 0.3f);
                if (alarm.volume <= 0f)
                    alarm.Stop();
            }
            if (!AlarmsActive || alarm.clip == null)
                return;
            alarmClock += Time.unscaledDeltaTime;
            float cycle = config.AlarmOnSeconds + config.AlarmOffSeconds;
            float inCycle = cycle > 0f ? Mathf.Repeat(alarmClock, cycle) : 0f;
            bool sounding = !runOver && alarmClock >= 0f && inCycle < config.AlarmOnSeconds;
            float target = sounding ? config.LoopLevel(AudioConfig.Loop.Siren) : 0f;
            // Waves swell in and fade out over about two seconds (a slider change is followed just as smoothly).
            alarm.volume = Mathf.MoveTowards(alarm.volume, target, Time.unscaledDeltaTime * 0.3f);
        }

        private void OnSecond(int remaining)
        {
            if (remaining <= 0 || remaining > config.BeepFromSeconds || config.ClockBeep == null)
                return;
            // The nearest wall clock beeps; a quiet flat beep keeps the tension when no clock is near.
            Vector3 listener = ListenerPosition();
            WallClockDisplay nearest = null;
            float best = float.MaxValue;
            foreach (WallClockDisplay clock in clocks)
            {
                if (clock == null)
                    continue;
                float distance = (clock.transform.position - listener).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = clock;
                }
            }
            if (nearest != null)
                PlayAt(new[] { config.ClockBeep }, nearest.transform.position + Vector3.up * 2.6f, config.ClockBeepLevel * config.AlarmVolume, 30f, 0f, config.ClockBeepPitch);
            PlayFlat(new[] { config.ClockBeep }, config.ClockBeepEverywhereLevel * config.AlarmVolume / Mathf.Max(0.01f, config.EffectsVolume), 0f, config.ClockBeepPitch);
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Failed || state == GameState.Escaped)
                runOver = true;
            // Only the countdown detonates the bombs; a death (no respawn left) just fades out.
            if (state != GameState.Failed || gameState.Reason != FailReason.Countdown)
                return;
            PlayFlat(config.BigExplosions, config.BigExplosionLevel);
            if (config.Ringing != null)
                flat.PlayOneShot(config.Ringing, config.EffectsVolume * config.RingingLevel);
        }

        /// <summary>Where the sound is heard from (the audio listener, normally the player's camera).</summary>
        public static Vector3 ListenerPosition()
        {
            AudioListener listener = FindAnyObjectByType<AudioListener>();
            if (listener != null)
                return listener.transform.position;
            return Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        }
    }
}
