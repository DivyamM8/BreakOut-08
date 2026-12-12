using System;
using BreakOut08.Audio;
using BreakOut08.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BreakOut08.Player
{
    /// <summary>
    /// The player's health (decision 12): 100 HP, no regeneration. Damage comes through IDamageable (enemies, and F3
    /// in the Editor and development builds); H uses a medkit (25 HP over about a second, weapon lowered). Below the
    /// low-health mark a heartbeat plays. Death is reported through Died; the RespawnController decides what happens.
    /// Added to the player prefab by BreakOut08 > Phase 15 > Set Up Health.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private GameRules rules;

        private PlayerInputReader input;
        private AudioSource heartbeat;
        private float healLeft;
        private float healRate;

        public float Health { get; private set; }
        public float MaxHealth => rules != null ? rules.MaxHealth : 100f;
        public int Medkits { get; private set; }
        public int MaxMedkits => rules != null ? rules.MaxMedkits : 3;
        public bool IsDead { get; private set; }
        public bool IsHealing => healLeft > 0f;
        public bool IsLow => !IsDead && Health <= (rules != null ? rules.LowHealth : 25f);

        /// <summary>Raised on every hit with the damage taken (the HUD flashes red).</summary>
        public event Action<float> Damaged;
        /// <summary>Raised when health or medkits change.</summary>
        public event Action Changed;
        /// <summary>Raised once when health reaches zero.</summary>
        public event Action Died;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            Health = MaxHealth;
        }

        private void Start()
        {
            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            if (config != null && config.Heartbeat != null)
            {
                heartbeat = gameObject.AddComponent<AudioSource>();
                heartbeat.clip = config.Heartbeat;
                heartbeat.loop = true;
                heartbeat.spatialBlend = 0f;
                heartbeat.playOnAwake = false;
                heartbeat.volume = 0f;
            }
        }

        /// <summary>Debug only (F7): no damage is taken, so the roof and the escape can be tested without fighting.</summary>
        public bool Invulnerable { get; private set; }

        private float protectedUntil;

        /// <summary>True for a few seconds after a respawn: no damage is taken.</summary>
        public bool IsProtected => Time.time < protectedUntil;

        /// <summary>Set when the player boards the helicopter: enemies stop aiming at them and no damage is taken.</summary>
        public bool OutOfReach { get; set; }

        /// <summary>Whether enemies should fight the player (alive and still in the building).</summary>
        public bool IsTarget => !IsDead && !OutOfReach;

        /// <summary>No damage for the given time (after a respawn).</summary>
        public void Protect(float seconds)
        {
            protectedUntil = Time.time + seconds;
            Changed?.Invoke();
        }

        public void TakeDamage(float amount, Vector3 point, Vector3 direction)
        {
            if (IsDead || amount <= 0f || Invulnerable || IsProtected || OutOfReach)
                return;
            Health = Mathf.Max(0f, Health - amount);
            healLeft = 0f;
            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            if (config != null)
                SoundSystem.PlayFlat(config.Hurt, config.HurtLevel, 0.08f);
            Damaged?.Invoke(amount);
            Changed?.Invoke();
            if (Health <= 0f)
            {
                IsDead = true;
                Debug.Log("[PlayerHealth] Died.");
                Died?.Invoke();
            }
        }

        /// <summary>Adds a medkit if there is room. Returns false when already carrying the most.</summary>
        public bool AddMedkit()
        {
            if (Medkits >= MaxMedkits)
                return false;
            Medkits++;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Back to full health after a respawn (ammunition and medkits are not restored, §2.9).</summary>
        public void Restore()
        {
            IsDead = false;
            healLeft = 0f;
            Health = MaxHealth;
            Changed?.Invoke();
        }

        private void Update()
        {
            if (!IsDead)
            {
                if (input.MedkitPressed)
                    UseMedkit();
                if (input.DebugHurtPressed && Debug.isDebugBuild && rules != null)
                    TakeDamage(rules.DebugHurtAmount, transform.position, Vector3.zero);
                if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame)
                {
                    Invulnerable = !Invulnerable;
                    Debug.Log($"[PlayerHealth] No-damage mode {(Invulnerable ? "on" : "off")} (F7).");
                    Changed?.Invoke();
                }
            }

            if (healLeft > 0f && !IsDead)
            {
                float step = Mathf.Min(healLeft, healRate * Time.deltaTime);
                healLeft -= step;
                Health = Mathf.Min(MaxHealth, Health + step);
                if (Health >= MaxHealth)
                    healLeft = 0f;
                Changed?.Invoke();
            }

            if (heartbeat != null)
            {
                AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
                float target = IsLow && config != null ? config.HeartbeatLevel * config.EffectsVolume : 0f;
                heartbeat.volume = Mathf.MoveTowards(heartbeat.volume, target, Time.unscaledDeltaTime);
                if (heartbeat.volume > 0f && !heartbeat.isPlaying)
                    heartbeat.Play();
                else if (heartbeat.volume <= 0f && heartbeat.isPlaying)
                    heartbeat.Stop();
            }
        }

        private void UseMedkit()
        {
            if (Medkits <= 0 || IsHealing || Health >= MaxHealth)
                return;
            Medkits--;
            float heal = rules != null ? rules.MedkitHeal : 25f;
            float seconds = rules != null ? rules.MedkitSeconds : 1f;
            healLeft = heal;
            healRate = heal / seconds;
            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            if (config != null && config.MedkitUse != null)
                SoundSystem.PlayFlat(new[] { config.MedkitUse }, config.PickupLevel);
            Changed?.Invoke();
        }
    }
}
