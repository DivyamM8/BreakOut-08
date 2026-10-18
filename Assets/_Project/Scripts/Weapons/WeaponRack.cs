using BreakOut08.Audio;
using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Weapons
{
    /// <summary>
    /// The glass-fronted gun cabinet in the spawn room (open question 6, answered 18 Oct 2026). Press E to open the
    /// glass doors; they stay open. The guns inside (RackWeapon) can be looked at and taken with E; taking another one
    /// swaps them (the previous gun goes back on its peg), so the player can try them in the spawn room. The choice
    /// becomes final when they leave: the spawn-room door locks behind them (CountdownStartTrigger).
    /// Placed at the spawn room's weapon area ('R' cells) by Build Building.
    /// </summary>
    public class WeaponRack : Interactable
    {
        [Tooltip("Hinge objects of the two glass doors (they rotate about Y; the left one opens to -angle, the right one to +angle).")]
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField, Range(30f, 170f)] private float openAngle = 105f;
        [SerializeField, Min(0.05f)] private float swingSeconds = 0.6f;

        private float angle;
        private bool opening;

        public bool IsOpen { get; private set; }

        public override string Prompt => "Open weapon rack";

        public override bool CanInteract => base.CanInteract && !opening && !IsOpen;

        public override void Interact(Transform user)
        {
            if (opening || IsOpen)
                return;
            opening = true;
            SoundSystem.Play(SoundCue.DoorOpen, transform.position + Vector3.up * 1.2f);
        }

        /// <summary>Gives a gun from the rack to the user; the gun they held before goes back on the rack.</summary>
        public void Take(RackWeapon choice, Transform user)
        {
            if (!IsOpen || choice == null)
                return;
            PlayerWeapons weapons = user != null ? user.GetComponentInParent<PlayerWeapons>() : null;
            if (weapons == null)
                return;
            WeaponData previous = weapons.GivePrimary(choice.Weapon);
            choice.gameObject.SetActive(false);
            if (previous != null)
            {
                foreach (RackWeapon slot in GetComponentsInChildren<RackWeapon>(true))
                {
                    if (slot.Weapon == previous)
                        slot.gameObject.SetActive(true);
                }
            }
            Debug.Log($"[WeaponRack] Took the {choice.Weapon.DisplayName}" + (previous != null ? $" (returned the {previous.DisplayName})." : "."));
        }

        private void Update()
        {
            if (!opening)
                return;
            angle = Mathf.MoveTowards(angle, openAngle, openAngle / swingSeconds * Time.deltaTime);
            if (leftDoor != null)
                leftDoor.localRotation = Quaternion.Euler(0f, -angle, 0f);
            if (rightDoor != null)
                rightDoor.localRotation = Quaternion.Euler(0f, angle, 0f);
            if (Mathf.Approximately(angle, openAngle))
            {
                opening = false;
                IsOpen = true;
            }
        }
    }
}
