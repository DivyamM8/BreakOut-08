using UnityEngine;

namespace BreakOut08.Weapons
{
    /// <summary>
    /// One weapon: handling, damage, ammunition, how it sits in view, and its sounds. One asset per weapon in
    /// Config/Weapons, created by BreakOut08 > Phase 14 > Set Up Weapons (existing assets keep their values).
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "BreakOut08/Weapon")]
    public class WeaponData : ScriptableObject
    {
        public enum FireMode { Automatic, SemiAutomatic, Pump }

        [Header("Identity")]
        [SerializeField] private string displayName = "Weapon";
        [Tooltip("One short line shown on the rack, e.g. 'Automatic · 30 rounds · medium range'.")]
        [SerializeField] private string summary = "";
        [Tooltip("The weapon as seen in the hands and on the rack (a prefab made by the setup menu: model scaled, pointing along +Z).")]
        [SerializeField] private GameObject viewPrefab;
        [Tooltip("Model file the view positions were measured from; when the model changes, Set Up Weapons measures again.")]
        [SerializeField, HideInInspector] private string measuredModel = "";

        [Header("Firing")]
        [SerializeField] private FireMode fireMode = FireMode.SemiAutomatic;
        [SerializeField, Min(1f)] private float roundsPerMinute = 400f;
        [Tooltip("Damage per bullet (per pellet for shotguns).")]
        [SerializeField, Min(0f)] private float damage = 25f;
        [SerializeField, Min(1)] private int pellets = 1;
        [Tooltip("Metres a bullet reaches.")]
        [SerializeField, Min(1f)] private float range = 120f;
        [Tooltip("Beyond this distance damage falls off, to half at full range.")]
        [SerializeField, Min(0f)] private float falloffStart = 40f;

        [Header("Accuracy (degrees of spread)")]
        [SerializeField, Min(0f)] private float hipSpread = 2.5f;
        [SerializeField, Min(0f)] private float aimSpread = 0.6f;
        [Tooltip("Extra spread while moving at full speed.")]
        [SerializeField, Min(0f)] private float movingSpread = 2f;
        [Tooltip("Extra spread per shot fired in quick succession (recovers quickly).")]
        [SerializeField, Min(0f)] private float spreadPerShot = 0.4f;

        [Header("Recoil (degrees)")]
        [SerializeField, Min(0f)] private float recoilUp = 1.2f;
        [SerializeField, Min(0f)] private float recoilSide = 0.4f;
        [Tooltip("How far the gun kicks back in the hands (metres).")]
        [SerializeField, Min(0f)] private float kickBack = 0.05f;

        [Header("Ammunition")]
        [SerializeField, Min(1)] private int magazineSize = 12;
        [Tooltip("Spare rounds carried at the start.")]
        [SerializeField, Min(0)] private int startingReserve = 36;
        [SerializeField, Min(0.1f)] private float reloadSeconds = 1.8f;
        [Tooltip("Loads one round at a time (shotgun); reloadSeconds is then per round, and firing interrupts it.")]
        [SerializeField] private bool reloadsOneByOne;

        [Header("Aiming")]
        [SerializeField, Range(20f, 90f)] private float aimFieldOfView = 55f;

        [Header("In view (metres, relative to the camera; set by the setup menu, tune here)")]
        [SerializeField] private Vector3 hipPosition = new Vector3(0.16f, -0.16f, 0.4f);
        [SerializeField] private Vector3 aimPosition = new Vector3(0f, -0.08f, 0.35f);
        [Tooltip("Gun angle while aiming (degrees: x = nose up is negative, y = nose left is negative). With aimPosition " +
                 "it puts the muzzle tip on the crosshair with the barrel coming in from the lower right. " +
                 "All zero = not set: Set Up Weapons then calculates both from the model.")]
        [SerializeField] private Vector3 aimRotation = Vector3.zero;
        [Tooltip("Muzzle in the weapon prefab's local space (for the flash and shells).")]
        [SerializeField] private Vector3 muzzle = new Vector3(0f, 0.05f, 0.4f);
        [Tooltip("Where shells leave the gun, in the weapon prefab's local space.")]
        [SerializeField] private Vector3 ejectionPort = new Vector3(0.03f, 0.04f, 0.05f);

        [Header("Sounds")]
        [SerializeField] private AudioClip[] shots = new AudioClip[0];
        [SerializeField] private AudioClip reload;
        [Tooltip("Pump or slide sound after each shot (shotgun) or at the end of a reload.")]
        [SerializeField] private AudioClip action;
        [SerializeField] private AudioClip dryFire;
        [SerializeField] private AudioClip equip;

        public string DisplayName => displayName;
        public string Summary => summary;
        public GameObject ViewPrefab => viewPrefab;
        public FireMode Mode => fireMode;
        public float SecondsPerShot => 60f / roundsPerMinute;
        public float Damage => damage;
        public int Pellets => pellets;
        public float Range => range;
        public float FalloffStart => falloffStart;
        public float HipSpread => hipSpread;
        public float AimSpread => aimSpread;
        public float MovingSpread => movingSpread;
        public float SpreadPerShot => spreadPerShot;
        public float RecoilUp => recoilUp;
        public float RecoilSide => recoilSide;
        public float KickBack => kickBack;
        public int MagazineSize => magazineSize;
        public int StartingReserve => startingReserve;
        public float ReloadSeconds => reloadSeconds;
        public bool ReloadsOneByOne => reloadsOneByOne;
        public float AimFieldOfView => aimFieldOfView;
        public Vector3 HipPosition => hipPosition;
        public Vector3 AimPosition => aimPosition;
        public Quaternion AimRotation => Quaternion.Euler(aimRotation);
        public Vector3 Muzzle => muzzle;
        public Vector3 EjectionPort => ejectionPort;
        public AudioClip[] Shots => shots;
        public AudioClip Reload => reload;
        public AudioClip Action => action;
        public AudioClip DryFire => dryFire;
        public AudioClip Equip => equip;
    }
}
