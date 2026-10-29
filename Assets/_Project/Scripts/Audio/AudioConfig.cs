using UnityEngine;

namespace BreakOut08.Audio
{
    /// <summary>
    /// Every sound clip and volume of the game. Lives in _Project/Config; created and filled by
    /// BreakOut08 > Phase 13 > Set Up Sound (empty fields are filled, chosen clips are kept).
    /// Volumes are grouped (effects, footsteps, ambience, alarms) so a settings menu can change them later.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "BreakOut08/Audio Config")]
    public class AudioConfig : ScriptableObject
    {
        /// <summary>Continuous sounds that props and pieces can play.</summary>
        public enum Loop { Computer, Generator, Fire, Helicopter, Siren }

        [Header("Volume groups (0-1); every level below is also a slider in BreakOut08 > Sound Mixer")]
        [Tooltip("Everything (sets the listener's volume).")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float alarmVolume = 0.55f;

        [Header("Footsteps")]
        [SerializeField] private AudioClip[] concreteSteps = new AudioClip[0];
        [SerializeField] private AudioClip[] grassSteps = new AudioClip[0];
        [SerializeField] private AudioClip[] metalSteps = new AudioClip[0];
        [SerializeField] private AudioClip[] landings = new AudioClip[0];
        [Tooltip("Metres walked between steps.")]
        [SerializeField, Min(0.3f)] private float walkStride = 1.7f;
        [SerializeField, Min(0.3f)] private float sprintStride = 2.3f;
        [SerializeField, Min(0.3f)] private float crouchStride = 1.1f;
        [SerializeField, Range(0f, 1f)] private float walkStepVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float sprintStepVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float crouchStepVolume = 0.35f;
        [Tooltip("Played a little lower than recorded, for heavy prison boots.")]
        [SerializeField, Range(0.5f, 1.5f)] private float footstepPitch = 0.85f;

        [Header("Doors and impacts")]
        [SerializeField] private AudioClip[] doorOpen = new AudioClip[0];
        [SerializeField] private AudioClip[] doorClose = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float doorOpenLevel = 0.55f;
        [SerializeField, Range(0f, 1f)] private float doorCloseLevel = 0.7f;
        [SerializeField, Range(0f, 1f)] private float landingLevel = 1f;
        [SerializeField, Range(0f, 1f)] private float explosionLevel = 1f;
        [SerializeField, Range(0f, 1f)] private float bigExplosionLevel = 1f;
        [Tooltip("Weapons: shots, reloads, clicks (Phase 14).")]
        [SerializeField, Range(0f, 1f)] private float gunshotLevel = 0.8f;
        [Tooltip("Played lower than recorded, so the doors sound like heavy steel.")]
        [SerializeField, Range(0.5f, 1.5f)] private float doorPitch = 0.8f;
        [SerializeField] private AudioClip[] explosions = new AudioClip[0];
        [SerializeField] private AudioClip[] bigExplosions = new AudioClip[0];

        [Header("Health and pickups (Phase 15)")]
        [SerializeField] private AudioClip[] hurt = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float hurtLevel = 0.7f;
        [Tooltip("Plays while health is low.")]
        [SerializeField] private AudioClip heartbeat;
        [SerializeField, Range(0f, 1f)] private float heartbeatLevel = 0.6f;
        [SerializeField] private AudioClip pickupAmmo;
        [SerializeField] private AudioClip pickupMedkit;
        [SerializeField] private AudioClip medkitUse;
        [SerializeField, Range(0f, 1f)] private float pickupLevel = 0.7f;
        [Tooltip("Played when the player comes back after their one respawn.")]
        [SerializeField] private AudioClip respawnSting;
        [SerializeField, Range(0f, 1f)] private float respawnLevel = 0.8f;

        [Header("Keys and stair gates (Phase 16)")]
        [SerializeField] private AudioClip keyPickup;
        [Tooltip("Rattle of a locked gate tried without its key.")]
        [SerializeField] private AudioClip gateLocked;
        [Tooltip("The gate unlocking and swinging open (the right key).")]
        [SerializeField] private AudioClip gateUnlock;
        [Tooltip("A key that does not fit.")]
        [SerializeField] private AudioClip wrongKey;
        [SerializeField, Range(0f, 1f)] private float keyLevel = 0.75f;
        [SerializeField, Range(0f, 1f)] private float gateLevel = 0.8f;

        [Header("Ambience (2D beds mixed by where the listener is)")]
        [SerializeField] private AudioClip sea;
        [SerializeField] private AudioClip wind;
        [SerializeField] private AudioClip buildingHum;
        [SerializeField] private AudioClip undergroundHum;
        [SerializeField] private AudioClip[] drips = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float seaLevel = 0.75f;
        [SerializeField, Range(0f, 1f)] private float windLevel = 0.35f;
        [SerializeField, Range(0f, 1f)] private float humLevel = 0.2f;
        [SerializeField, Range(0f, 1f)] private float undergroundLevel = 0.45f;
        [Tooltip("How much of the sea is heard inside an above-ground floor, next to its outer walls.")]
        [SerializeField, Range(0f, 1f)] private float seaThroughWalls = 0.15f;
        [SerializeField, Range(0f, 1f)] private float dripLevel = 0.35f;
        [Tooltip("Seconds between drips on underground floors (random in this range).")]
        [SerializeField] private Vector2 dripInterval = new Vector2(3f, 9f);

        [Header("Machines")]
        [SerializeField] private AudioClip computer;
        [SerializeField] private AudioClip generator;
        [SerializeField] private AudioClip fire;
        [SerializeField] private AudioClip helicopter;
        [SerializeField, Range(0f, 1f)] private float computerLevel = 0.4f;
        [SerializeField, Range(0f, 1f)] private float generatorLevel = 0.7f;
        [SerializeField, Range(0f, 1f)] private float fireLevel = 0.8f;
        [SerializeField, Range(0f, 1f)] private float helicopterLevel = 1f;

        [Header("Alarms and countdown")]
        [Tooltip("Played once when the countdown starts (leaving the spawn room); the sirens start with it.")]
        [SerializeField] private AudioClip klaxon;
        [SerializeField, Range(0f, 1f)] private float klaxonLevel = 1f;
        [Tooltip("Playback pitch: 0.5 = an octave lower (deeper, softer), 1 = as generated, 1.5 = higher.")]
        [SerializeField, Range(0.5f, 1.5f)] private float klaxonPitch = 1f;
        [Tooltip("One building-wide alarm wail (not one per siren), heard everywhere once the countdown starts.")]
        [SerializeField] private AudioClip siren;
        [Tooltip("The alarm sounds in waves: seconds on, then seconds off.")]
        [SerializeField, Min(1f)] private float alarmOnSeconds = 15f;
        [SerializeField, Min(0f)] private float alarmOffSeconds = 25f;
        [SerializeField, Range(0f, 1f)] private float alarmWailLevel = 0.6f;
        [Tooltip("Playback pitch of the alarm wail (follows live): 0.5 = an octave lower, 1 = as generated.")]
        [SerializeField, Range(0.5f, 1.5f)] private float alarmWailPitch = 1f;
        [SerializeField] private AudioClip clockBeep;
        [Tooltip("The beep from the nearest wall clock.")]
        [SerializeField, Range(0f, 1f)] private float clockBeepLevel = 1f;
        [Tooltip("A quiet copy heard everywhere, so the last minute is tense even far from a clock.")]
        [SerializeField, Range(0f, 1f)] private float clockBeepEverywhereLevel = 0.15f;
        [SerializeField, Range(0.5f, 1.5f)] private float clockBeepPitch = 1f;
        [Tooltip("The wall clocks beep every second for this many seconds before 00:00.")]
        [SerializeField, Min(0)] private int beepFromSeconds = 60;
        [Tooltip("Ear ringing under the Game Over detonation.")]
        [SerializeField] private AudioClip ringing;
        [SerializeField, Range(0f, 1f)] private float ringingLevel = 0.35f;

        public float MasterVolume => masterVolume;
        public float EffectsVolume => effectsVolume;
        public float DoorOpenLevel => doorOpenLevel;
        public float DoorCloseLevel => doorCloseLevel;
        public float LandingLevel => landingLevel;
        public float ExplosionLevel => explosionLevel;
        public float BigExplosionLevel => bigExplosionLevel;
        public float GunshotLevel => gunshotLevel;
        public AudioClip[] Hurt => hurt;
        public float HurtLevel => hurtLevel;
        public AudioClip Heartbeat => heartbeat;
        public float HeartbeatLevel => heartbeatLevel;
        public AudioClip PickupAmmo => pickupAmmo;
        public AudioClip PickupMedkit => pickupMedkit;
        public AudioClip MedkitUse => medkitUse;
        public float PickupLevel => pickupLevel;
        public AudioClip RespawnSting => respawnSting;
        public float RespawnLevel => respawnLevel;
        public AudioClip KeyPickup => keyPickup;
        public AudioClip GateLocked => gateLocked;
        public AudioClip GateUnlock => gateUnlock;
        public AudioClip WrongKey => wrongKey;
        public float KeyLevel => keyLevel;
        public float GateLevel => gateLevel;
        public float DripLevel => dripLevel;
        public float KlaxonLevel => klaxonLevel;
        public float KlaxonPitch => klaxonPitch;
        public float AlarmWailPitch => alarmWailPitch;
        public float ClockBeepPitch => clockBeepPitch;
        public float AlarmWailLevel => alarmWailLevel;
        public float ClockBeepLevel => clockBeepLevel;
        public float ClockBeepEverywhereLevel => clockBeepEverywhereLevel;
        public float RingingLevel => ringingLevel;
        public float FootstepVolume => footstepVolume;
        public float AmbienceVolume => ambienceVolume;
        public float AlarmVolume => alarmVolume;
        public AudioClip[] ConcreteSteps => concreteSteps;
        public AudioClip[] GrassSteps => grassSteps;
        public AudioClip[] MetalSteps => metalSteps;
        public AudioClip[] Landings => landings;
        public float WalkStride => walkStride;
        public float SprintStride => sprintStride;
        public float CrouchStride => crouchStride;
        public float WalkStepVolume => walkStepVolume;
        public float SprintStepVolume => sprintStepVolume;
        public float CrouchStepVolume => crouchStepVolume;
        public float FootstepPitch => footstepPitch;
        public float DoorPitch => doorPitch;
        public AudioClip[] DoorOpen => doorOpen;
        public AudioClip[] DoorClose => doorClose;
        public AudioClip[] Explosions => explosions;
        public AudioClip[] BigExplosions => bigExplosions;
        public AudioClip Sea => sea;
        public AudioClip Wind => wind;
        public AudioClip BuildingHum => buildingHum;
        public AudioClip UndergroundHum => undergroundHum;
        public AudioClip[] Drips => drips;
        public float SeaLevel => seaLevel;
        public float WindLevel => windLevel;
        public float HumLevel => humLevel;
        public float UndergroundLevel => undergroundLevel;
        public float SeaThroughWalls => seaThroughWalls;
        public Vector2 DripInterval => dripInterval;
        public AudioClip Klaxon => klaxon;
        public AudioClip ClockBeep => clockBeep;
        public AudioClip Siren => siren;
        public float AlarmOnSeconds => alarmOnSeconds;
        public float AlarmOffSeconds => alarmOffSeconds;
        public int BeepFromSeconds => beepFromSeconds;
        public AudioClip Ringing => ringing;

        /// <summary>Level of a looping sound (the siren loop is the building-wide alarm, on the alarm group).</summary>
        public float LoopLevel(Loop loop)
        {
            switch (loop)
            {
                case Loop.Computer: return computerLevel * effectsVolume;
                case Loop.Generator: return generatorLevel * effectsVolume;
                case Loop.Fire: return fireLevel * effectsVolume;
                case Loop.Helicopter: return helicopterLevel * effectsVolume;
                default: return alarmWailLevel * alarmVolume;
            }
        }

        public AudioClip LoopClip(Loop loop)
        {
            switch (loop)
            {
                case Loop.Computer: return computer;
                case Loop.Generator: return generator;
                case Loop.Fire: return fire;
                case Loop.Helicopter: return helicopter;
                default: return siren;
            }
        }
    }
}
