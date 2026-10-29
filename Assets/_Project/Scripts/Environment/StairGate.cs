using System.Collections;
using BreakOut08.Audio;
using BreakOut08.Core;
using BreakOut08.Player;
using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// The barred gate in front of a stair up (decisions 32–33, changed in Phase 16): closed and locked, with its own
    /// key board on a wall nearby. With a key from that board in hand, E tries it (about 1.5 s): a wrong key rattles the
    /// gate (the player fetches the next one), the right one unlocks it and it swings into the room (towards the gate
    /// piece's local +Z) and stays open. This object is the hinge inside Wall_StairGate; Build Building sets the floor
    /// and places the board. Once unlocked, the leaf no longer blocks the player who opened it (like doors).
    /// </summary>
    public class StairGate : Interactable
    {
        [SerializeField] private string floorId;
        [SerializeField, Range(10f, 170f)] private float openAngle = 90f;
        [SerializeField, Min(0.05f)] private float swingDuration = 0.9f;
        [Tooltip("Seconds to try one key.")]
        [SerializeField, Min(0.1f)] private float trySeconds = 1.5f;
        [Tooltip("Starts unlocked and open (the gates before Phase 16).")]
        [SerializeField] private bool startOpen;

        private float currentAngle;
        private float targetAngle;
        private bool trying;
        private Collider[] leafColliders;

        public string FloorId => floorId;
        public bool IsUnlocked { get; private set; }

        public override string Prompt
        {
            get
            {
                if (trying)
                    return "Trying a key…";
                HangingKey key = PlayerKeys.Local != null ? PlayerKeys.Local.HeldKey : null;
                if (key == null)
                    return "Locked  –  find this gate's key board";
                if (key.Board == null || key.Board.Gate != this)
                    return $"Key {key.Number} is from another gate's board";
                if (key.DidNotFit)
                    return $"Key {key.Number} does not fit  –  take another";
                return $"Try key {key.Number}";
            }
        }

        public override bool CanInteract => base.CanInteract && !IsUnlocked;

        // A negative angle swings the leaf towards the gate piece's local +Z side (into the room).
        private float OpenAngle => -openAngle;

        private void Awake()
        {
            leafColliders = GetComponentsInChildren<Collider>(true);
            IsUnlocked = startOpen;
            currentAngle = targetAngle = startOpen ? OpenAngle : 0f;
            transform.localRotation = Quaternion.Euler(0f, currentAngle, 0f);
        }

        public override void Interact(Transform user)
        {
            if (trying || IsUnlocked || user == null || !user.TryGetComponent(out PlayerKeys keys))
                return;
            HangingKey key = keys.HeldKey;
            if (key == null || key.Board == null || key.Board.Gate != this || key.DidNotFit)
            {
                Play(Clip(config => config.GateLocked), 1f);
                return;
            }
            StartCoroutine(TryKey(keys, key, user));
        }

        private IEnumerator TryKey(PlayerKeys keys, HangingKey key, Transform user)
        {
            trying = true;
            Play(Clip(config => config.KeyPickup), 0.8f);
            // Scaled time: the pause menu freezes a try like everything else.
            yield return new WaitForSeconds(trySeconds);
            trying = false;
            if (IsUnlocked)
                yield break;
            if (key.TryInLock())
            {
                keys.Release(key);
                Unlock(user);
            }
            else
            {
                keys.NotifyTried();
                Play(Clip(config => config.WrongKey), 1f);
            }
        }

        /// <summary>Unlocks and opens the gate (the right key, or F4 in debug builds).</summary>
        public void Unlock(Transform user)
        {
            if (IsUnlocked)
                return;
            IsUnlocked = true;
            targetAngle = OpenAngle;
            if (user != null && user.TryGetComponent(out Collider userCollider))
            {
                foreach (Collider leaf in leafColliders)
                {
                    if (leaf != null)
                        Physics.IgnoreCollision(leaf, userCollider, true);
                }
            }
            Play(Clip(config => config.GateUnlock), 1f);
            Debug.Log($"[StairGate] A {floorId} stair gate was unlocked.");
        }

        private static AudioClip Clip(System.Func<AudioConfig, AudioClip> pick)
        {
            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            return config != null ? pick(config) : null;
        }

        private void Play(AudioClip clip, float level)
        {
            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            if (clip != null && config != null)
                SoundSystem.PlayAt(new[] { clip }, transform.position + Vector3.up, config.GateLevel * level, 18f);
        }

        private void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle))
                return;
            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, openAngle / swingDuration * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0f, currentAngle, 0f);
        }
    }
}
