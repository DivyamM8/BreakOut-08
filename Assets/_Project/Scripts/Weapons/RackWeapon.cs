using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Weapons
{
    /// <summary>
    /// One gun standing in the weapon rack. While the rack is open, looking at it shows its name and summary, and E
    /// takes it (swapping it for the gun already held). Its collider is on this object or a child.
    /// </summary>
    public class RackWeapon : Interactable
    {
        [SerializeField] private WeaponData weapon;
        [SerializeField] private WeaponRack rack;

        public WeaponData Weapon => weapon;

        public override string Prompt => weapon == null ? "Take weapon"
            : string.IsNullOrEmpty(weapon.Summary) ? $"Take {weapon.DisplayName}" : $"Take {weapon.DisplayName}   <size=75%>{weapon.Summary}</size>";

        public override bool CanInteract => base.CanInteract && weapon != null && rack != null && rack.IsOpen;

        public override void Interact(Transform user)
        {
            rack.Take(this, user);
        }
    }
}
