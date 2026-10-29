using BreakOut08.Audio;
using BreakOut08.Core;
using BreakOut08.Player;
using BreakOut08.Weapons;
using UnityEngine;

namespace BreakOut08.Items
{
    /// <summary>
    /// A supply to pick up by looking at it and pressing E (§2.7): a medkit (up to the carry limit), a box of pistol
    /// ammunition, or a box of primary ammunition that fits whichever primary weapon the player chose (a magazine's
    /// worth, up to the carry limit). When there is no room the prompt says so and the item stays. Placed in side rooms
    /// by Build Building (Phase 15).
    /// </summary>
    public class Pickup : Interactable
    {
        public enum Kind { Medkit, PistolAmmo, PrimaryAmmo }

        [SerializeField] private Kind kind;

        private PlayerHealth health;
        private PlayerWeapons weapons;

        public Kind Type => kind;

        public override string Prompt
        {
            get
            {
                Find();
                switch (kind)
                {
                    case Kind.Medkit:
                        if (health == null)
                            return "Take medkit";
                        return health.Medkits >= health.MaxMedkits ? $"Medkits full ({health.MaxMedkits})" : "Take medkit";
                    case Kind.PistolAmmo:
                        int pistolRoom = weapons != null ? weapons.AmmoRoom(false) : 0;
                        return pistolRoom > 0 ? $"Take pistol ammo  (+{pistolRoom})" : "Pistol ammo full";
                    default:
                        if (weapons == null || weapons.PrimaryName == null)
                            return "Primary ammo  (no primary weapon)";
                        int room = weapons.AmmoRoom(true);
                        return room > 0 ? $"Take {weapons.PrimaryName} ammo  (+{room})" : $"{weapons.PrimaryName} ammo full";
                }
            }
        }

        public override void Interact(Transform user)
        {
            Find();
            bool taken;
            switch (kind)
            {
                case Kind.Medkit:
                    taken = health != null && health.AddMedkit();
                    break;
                case Kind.PistolAmmo:
                    taken = weapons != null && weapons.AddAmmo(false) > 0;
                    break;
                default:
                    taken = weapons != null && weapons.AddAmmo(true) > 0;
                    break;
            }
            if (!taken)
                return;

            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            if (config != null)
            {
                AudioClip clip = kind == Kind.Medkit ? config.PickupMedkit : config.PickupAmmo;
                if (clip != null)
                    SoundSystem.PlayFlat(new[] { clip }, config.PickupLevel, 0.05f);
            }
            gameObject.SetActive(false);
        }

        private void Find()
        {
            if (health != null && weapons != null)
                return;
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null)
                return;
            health = player.GetComponent<PlayerHealth>();
            weapons = player.GetComponent<PlayerWeapons>();
        }
    }
}
