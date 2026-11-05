using System;
using BreakOut08.Audio;
using BreakOut08.Core;
using BreakOut08.Player;
using UnityEngine;

namespace BreakOut08.Weapons
{
    /// <summary>
    /// The player's weapons: the pistol from the start and one primary weapon taken from the spawn-room rack.
    /// Fires hitscan shots from the camera (spread, range, damage fall-off, pellets), aims (zoom and a steadier shot),
    /// reloads (whole magazine, or one round at a time for the shotgun), and switches with Q or the scroll wheel.
    /// No firing while sprinting, switching or reloading. The HUD reads its state; enemies will take damage through
    /// IDamageable. Added to the player prefab by BreakOut08 > Phase 14 > Set Up Weapons.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(FirstPersonController))]
    public class PlayerWeapons : MonoBehaviour
    {
        private sealed class Slot
        {
            public WeaponData Data;
            public int Magazine;
            public int Reserve;
            public GameObject Model;
        }

        [SerializeField] private WeaponData pistol;
        [SerializeField] private Camera view;
        [Tooltip("Child of the camera that holds the weapon in view (moved by WeaponViewPose).")]
        [SerializeField] private WeaponViewPose holder;
        [SerializeField] private WeaponEffects effects;
        [Tooltip("First-person arms that hold the current weapon (optional).")]
        [SerializeField] private ViewArms arms;
        [SerializeField] private LayerMask hitLayers = ~0;

        private readonly RaycastHit[] shotHits = new RaycastHit[32];
        [Tooltip("Seconds to put a weapon away and the same again to raise the next one.")]
        [SerializeField, Min(0.05f)] private float switchSeconds = 0.25f;

        private PlayerInputReader input;
        private FirstPersonController mover;
        private CharacterController body;
        private Slot primary;
        private Slot sidearm;
        private Slot current;
        private Slot pending;
        private float nextShot;
        private float switchTimer;
        private float reloadTimer;
        private float heat;
        private float baseFieldOfView;
        private bool pumpPending;
        private PlayerHealth health;

        /// <summary>Raised when the weapon, its ammunition or its reload state changes (the HUD listens).</summary>
        public event Action Changed;
        /// <summary>Every shot the player fires, with where it was fired from (enemies hear it, Phase 17).</summary>
        public static event Action<Vector3> ShotFired;

        public WeaponData Current => current?.Data;
        public int Magazine => current?.Magazine ?? 0;
        public int Reserve => current?.Reserve ?? 0;
        public bool HasPrimary => primary != null;
        public bool IsReloading { get; private set; }
        public bool IsAiming { get; private set; }
        /// <summary>Holds the aim pose without the right mouse button (the Weapon View Tuner's "Preview aiming").</summary>
        public static bool PreviewAim { get; set; }
        /// <summary>Current spread in degrees (the crosshair widens with it).</summary>
        public float Spread { get; private set; }

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            mover = GetComponent<FirstPersonController>();
            body = GetComponent<CharacterController>();
            if (view == null || holder == null || pistol == null)
            {
                Debug.LogError("PlayerWeapons needs the camera, the weapon holder and the pistol.", this);
                enabled = false;
                return;
            }
            baseFieldOfView = view.fieldOfView;
            health = GetComponent<PlayerHealth>();
            sidearm = CreateSlot(pistol);
            Show(sidearm);
        }

        private void OnDisable()
        {
            if (view != null && baseFieldOfView > 0f)
                view.fieldOfView = baseFieldOfView;
        }

        /// <summary>
        /// Gives the player a primary weapon (from the rack) and switches to it. A primary already held is dropped
        /// and returned, so the rack can put it back.
        /// </summary>
        public WeaponData GivePrimary(WeaponData weapon)
        {
            if (weapon == null)
                return null;
            WeaponData previous = primary?.Data;
            if (primary != null)
            {
                bool holding = current == primary;
                if (primary.Model != null)
                    Destroy(primary.Model);
                primary = CreateSlot(weapon);
                if (holding)
                {
                    // Swap straight in the hands: the dropped gun's model is gone.
                    current = sidearm;
                    pending = null;
                }
            }
            else
            {
                primary = CreateSlot(weapon);
            }
            CancelReload();
            BeginSwitch(primary);
            return previous;
        }

        /// <summary>
        /// Puts a weapon in the hands for the Weapon View Tuner: the pistol, or the given primary (which replaces the
        /// one held, without involving the rack).
        /// </summary>
        public void EquipForTuning(WeaponData weapon)
        {
            // Called on every redraw of the tuner: never restart a switch already under way.
            if (weapon == null || weapon == Current || pending != null)
                return;
            if (weapon == pistol)
                BeginSwitch(sidearm);
            else if (primary != null && primary.Data == weapon)
                BeginSwitch(primary);
            else
                GivePrimary(weapon);
        }

        /// <summary>Name of the primary weapon, or null before one is chosen.</summary>
        public string PrimaryName => primary?.Data.DisplayName;

        /// <summary>Rounds an ammunition box would add (a magazine's worth), limited by what can still be carried.</summary>
        public int AmmoRoom(bool forPrimary)
        {
            Slot slot = forPrimary ? primary : sidearm;
            if (slot == null)
                return 0;
            return Mathf.Clamp(slot.Data.MaxReserve - slot.Reserve, 0, slot.Data.MagazineSize);
        }

        /// <summary>Adds a box of ammunition (a magazine's worth) to the primary or the pistol. Returns the rounds added.</summary>
        public int AddAmmo(bool forPrimary)
        {
            int added = AmmoRoom(forPrimary);
            if (added <= 0)
                return 0;
            (forPrimary ? primary : sidearm).Reserve += added;
            Changed?.Invoke();
            return added;
        }

        private Slot CreateSlot(WeaponData weapon)
        {
            var slot = new Slot { Data = weapon, Magazine = weapon.MagazineSize, Reserve = weapon.StartingReserve };
            if (weapon.ViewPrefab != null)
            {
                slot.Model = Instantiate(weapon.ViewPrefab, holder.transform, false);
                WeaponViewPose.PrepareForView(slot.Model);
                slot.Model.SetActive(false);
            }
            return slot;
        }

        private void Show(Slot slot)
        {
            if (current?.Model != null)
                current.Model.SetActive(false);
            current = slot;
            if (current.Model != null)
                current.Model.SetActive(true);
            holder.SetWeapon(current.Data);
            if (effects != null)
                effects.SetWeapon(current.Data, current.Model != null ? current.Model.transform : null);
            if (arms != null)
                arms.SetWeapon(current.Data);
            Play(current.Data.Equip, 0.7f);
            Changed?.Invoke();
        }

        private void BeginSwitch(Slot next)
        {
            if (next == null || next == current && pending == null)
                return;
            CancelReload();
            pending = next;
            switchTimer = switchSeconds;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;
            heat = Mathf.Max(0f, heat - deltaTime * 6f);

            // Switching: lower the current weapon, swap, raise the next one.
            if (pending != null)
            {
                switchTimer -= deltaTime;
                holder.Lowered = Mathf.Clamp01(1f - switchTimer / switchSeconds);
                if (switchTimer <= 0f)
                {
                    Show(pending);
                    pending = null;
                    switchTimer = -switchSeconds;
                }
                UpdateView(deltaTime);
                return;
            }
            if (switchTimer < 0f)
            {
                switchTimer = Mathf.Min(0f, switchTimer + deltaTime);
                holder.Lowered = -switchTimer / switchSeconds;
            }
            else
            {
                holder.Lowered = health != null && health.IsHealing ? 0.7f : IsReloading ? 0.25f : 0f;
            }

            if (input.SwitchWeaponPressed && primary != null)
                BeginSwitch(current == primary ? sidearm : primary);
            else if (input.ReloadPressed)
                StartReload();

            UpdateReload(deltaTime);
            UpdateFiring();
            UpdateView(deltaTime);
        }

        private void UpdateFiring()
        {
            WeaponData weapon = current.Data;
            bool wantsToFire = weapon.Mode == WeaponData.FireMode.Automatic ? input.AttackHeld : input.AttackPressed;
            if (!wantsToFire || mover.IsSprinting || switchTimer < 0f || Time.time < nextShot || health != null && health.IsHealing)
                return;

            // Firing interrupts a one-by-one reload once a round is loaded.
            if (IsReloading)
            {
                if (!weapon.ReloadsOneByOne || current.Magazine == 0)
                    return;
                CancelReload();
            }

            if (current.Magazine <= 0)
            {
                if (input.AttackPressed)
                    Play(weapon.DryFire, 0.8f);
                nextShot = Time.time + 0.25f;
                if (current.Reserve > 0)
                    StartReload();
                return;
            }
            Fire(weapon);
        }

        private void Fire(WeaponData weapon)
        {
            ShotFired?.Invoke(transform.position);
            current.Magazine--;
            nextShot = Time.time + weapon.SecondsPerShot;

            Transform eye = view.transform;
            for (int i = 0; i < weapon.Pellets; i++)
            {
                Vector3 direction = SpreadDirection(eye, Spread);
                if (!CastShot(eye.position, direction, weapon.Range, out RaycastHit hit))
                    continue;
                float falloff = hit.distance <= weapon.FalloffStart ? 1f
                    : Mathf.Lerp(1f, 0.5f, Mathf.InverseLerp(weapon.FalloffStart, weapon.Range, hit.distance));
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                target?.TakeDamage(weapon.Damage * falloff, hit.point, direction);
                if (effects != null)
                    effects.Impact(hit, target != null);
            }

            heat += 1f;
            float aimFactor = IsAiming ? 0.6f : 1f;
            mover.AddRecoil(weapon.RecoilUp * aimFactor, UnityEngine.Random.Range(-weapon.RecoilSide, weapon.RecoilSide) * aimFactor);
            holder.Kick(weapon.KickBack * aimFactor);
            if (effects != null)
                effects.Fire();
            SoundSystem.PlayFlat(weapon.Shots, 1f, 0.04f, 1f, SoundSystem.Group.Gunshots);
            if (weapon.Mode == WeaponData.FireMode.Pump)
                pumpPending = true;
            Changed?.Invoke();
        }

        /// <summary>
        /// The nearest hit along a bullet's path, ignoring the player's own colliders (the camera sits inside the
        /// player's capsule, and shots aimed down or against a wall otherwise hit the shooter) and the Ignore Raycast
        /// layer (spent shells).
        /// </summary>
        private bool CastShot(Vector3 origin, Vector3 direction, float range, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, shotHits, range, hitLayers & ~(1 << 2), QueryTriggerInteraction.Ignore);
            nearest = default;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (shotHits[i].collider.transform.IsChildOf(transform) || (found && shotHits[i].distance >= nearest.distance))
                    continue;
                nearest = shotHits[i];
                found = true;
            }
            return found;
        }

        private static Vector3 SpreadDirection(Transform eye, float spreadDegrees)
        {
            // Random point in a cone, denser towards the middle.
            Vector2 offset = UnityEngine.Random.insideUnitCircle * Mathf.Tan(spreadDegrees * Mathf.Deg2Rad);
            return (eye.forward + eye.right * offset.x + eye.up * offset.y).normalized;
        }

        private void StartReload()
        {
            if (IsReloading || current.Magazine >= current.Data.MagazineSize || current.Reserve <= 0)
                return;
            IsReloading = true;
            reloadTimer = current.Data.ReloadSeconds;
            Play(current.Data.Reload, 0.8f);
            Changed?.Invoke();
        }

        private void UpdateReload(float deltaTime)
        {
            WeaponData weapon = current.Data;
            if (pumpPending && Time.time >= nextShot - weapon.SecondsPerShot * 0.6f)
            {
                pumpPending = false;
                Play(weapon.Action, 0.8f);
            }
            if (!IsReloading)
                return;
            reloadTimer -= deltaTime;
            if (reloadTimer > 0f)
                return;

            if (weapon.ReloadsOneByOne)
            {
                current.Magazine++;
                current.Reserve--;
                bool more = current.Magazine < weapon.MagazineSize && current.Reserve > 0;
                if (more)
                {
                    reloadTimer = weapon.ReloadSeconds;
                    Play(weapon.Reload, 0.8f);
                }
                else
                {
                    IsReloading = false;
                    Play(weapon.Action, 0.8f);
                }
            }
            else
            {
                int loaded = Mathf.Min(weapon.MagazineSize - current.Magazine, current.Reserve);
                current.Magazine += loaded;
                current.Reserve -= loaded;
                IsReloading = false;
                Play(weapon.Action, 0.6f);
            }
            Changed?.Invoke();
        }

        private void CancelReload()
        {
            if (!IsReloading)
                return;
            IsReloading = false;
            Changed?.Invoke();
        }

        private void UpdateView(float deltaTime)
        {
            WeaponData weapon = current.Data;
            IsAiming = (input.AimHeld || PreviewAim) && !mover.IsSprinting && pending == null && !IsReloading;

            Vector3 velocity = body.velocity;
            float moving = Mathf.Clamp01(new Vector2(velocity.x, velocity.z).magnitude / 4f);
            float baseSpread = IsAiming ? weapon.AimSpread : weapon.HipSpread;
            Spread = baseSpread + weapon.MovingSpread * moving * (IsAiming ? 0.5f : 1f) + weapon.SpreadPerShot * heat;

            holder.Aim = IsAiming ? 1f : 0f;
            holder.Sprinting = mover.IsSprinting;
            holder.Moving = mover.IsGrounded ? moving : 0f;
            holder.LookDelta = input.Look;

            float targetFieldOfView = IsAiming ? weapon.AimFieldOfView : baseFieldOfView;
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, targetFieldOfView, 160f * deltaTime);
        }

        private static void Play(AudioClip clip, float volume)
        {
            if (clip != null)
                SoundSystem.PlayFlat(new[] { clip }, volume, 0.03f, 1f, SoundSystem.Group.Gunshots);
        }
    }
}
