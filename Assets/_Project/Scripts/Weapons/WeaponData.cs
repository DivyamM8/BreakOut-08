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

        /// <summary>Model file the view positions were measured from (written by Set Up Weapons).</summary>
        public string MeasuredModel => measuredModel;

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
        [Tooltip("Most spare rounds that can be carried (0 = six magazines).")]
        [SerializeField, Min(0)] private int maxReserve;
        [SerializeField, Min(0.1f)] private float reloadSeconds = 1.8f;
        [Tooltip("Loads one round at a time (shotgun); reloadSeconds is then per round, and firing interrupts it.")]
        [SerializeField] private bool reloadsOneByOne;

        [Header("Aiming")]
        [SerializeField, Range(20f, 90f)] private float aimFieldOfView = 55f;

        [Header("In view (metres, relative to the camera; set by the setup menu, tune here)")]
        [SerializeField] private Vector3 hipPosition = new Vector3(0.16f, -0.16f, 0.4f);
        [Tooltip("Gun angle at the hip (degrees).")]
        [SerializeField] private Vector3 hipRotation = Vector3.zero;
        [SerializeField] private Vector3 aimPosition = new Vector3(0f, -0.08f, 0.35f);
        [Tooltip("Gun angle while aiming (degrees: x = nose up is negative, y = nose left is negative). Set Up Weapons " +
                 "sets zero (gun level, sight on the crosshair) when it measures a new model.")]
        [SerializeField] private Vector3 aimRotation = Vector3.zero;
        [Tooltip("Muzzle in the weapon prefab's local space (for the flash and shells).")]
        [SerializeField] private Vector3 muzzle = new Vector3(0f, 0.05f, 0.4f);
        [Tooltip("Where shells leave the gun, in the weapon prefab's local space.")]
        [SerializeField] private Vector3 ejectionPort = new Vector3(0.03f, 0.04f, 0.05f);

        [Header("Hands (weapon space; set by the setup menu when a model is measured, tune here in Play Mode)")]
        [Tooltip("Middle of the pistol grip where the right hand holds it.")]
        [SerializeField] private Vector3 rightHandPosition = new Vector3(0f, -0.08f, -0.15f);
        [Tooltip("Right hand frame (z = wrist towards knuckles, y = out of the palm), degrees.")]
        [SerializeField] private Vector3 rightHandRotation = Vector3.zero;
        [Tooltip("Middle of the handguard, pump or (pistol) grip where the left hand holds it.")]
        [SerializeField] private Vector3 leftHandPosition = new Vector3(0f, -0.02f, 0.15f);
        [Tooltip("Left hand frame (z = wrist towards knuckles, y = out of the palm), degrees.")]
        [SerializeField] private Vector3 leftHandRotation = Vector3.zero;

        [Header("Arms for this weapon (Weapon View Tuner; until set, Config/ViewArms is used)")]
        [SerializeField] private bool ownArmSettings;
        [SerializeField, Range(0.5f, 2f)] private float armScale = 1.25f;
        [SerializeField] private Vector3 shoulderOffset = new Vector3(0f, -0.3f, 0.1f);
        [SerializeField] private Vector3 shoulderRotation = Vector3.zero;
        [SerializeField] private Vector3 rightElbowHint = new Vector3(0.7f, -1f, -0.2f);
        [SerializeField] private Vector3 leftElbowHint = new Vector3(-0.7f, -1f, -0.1f);
        [SerializeField, Range(0f, 0.06f)] private float gripRadius = 0.022f;
        [SerializeField] private Vector3 rightCurl = new Vector3(25f, 55f, 15f);
        [SerializeField] private Vector3 leftCurl = new Vector3(40f, 45f, 10f);

        [Header("Arms while aiming (Weapon View Tuner; blended in as the gun comes up)")]
        [SerializeField] private bool ownAimPose;
        [SerializeField] private Vector3 aimShoulderOffset = new Vector3(0f, -0.3f, 0.1f);
        [SerializeField] private Vector3 aimShoulderRotation = Vector3.zero;
        [SerializeField] private Vector3 aimRightElbowHint = new Vector3(0.7f, -1f, -0.2f);
        [SerializeField] private Vector3 aimLeftElbowHint = new Vector3(-0.7f, -1f, -0.1f);
        [SerializeField] private Vector3 aimRightHandPosition = new Vector3(0f, -0.08f, -0.15f);
        [SerializeField] private Vector3 aimRightHandRotation = Vector3.zero;
        [SerializeField] private Vector3 aimLeftHandPosition = new Vector3(0f, -0.02f, 0.15f);
        [SerializeField] private Vector3 aimLeftHandRotation = Vector3.zero;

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
        public int MaxReserve => maxReserve > 0 ? maxReserve : magazineSize * 6;
        public float ReloadSeconds => reloadSeconds;
        public bool ReloadsOneByOne => reloadsOneByOne;
        public float AimFieldOfView => aimFieldOfView;
        public Vector3 HipPosition => hipPosition;
        public Vector3 AimPosition => aimPosition;
        public Quaternion AimRotation => Quaternion.Euler(aimRotation);
        public Quaternion HipRotation => Quaternion.Euler(hipRotation);
        public bool OwnAimPose => ownAimPose;

        /// <summary>Shoulders, elbows and hands for one moment between hip (0) and aim (1).</summary>
        public struct ArmPose
        {
            public Vector3 Shoulder;
            public Quaternion ShoulderRotation;
            public Vector3 RightElbow, LeftElbow;
            public Vector3 RightHand, LeftHand;
            public Quaternion RightHandRotation, LeftHandRotation;
        }

        /// <summary>The arm pose blended between the hip and aim settings (the hip settings alone until the aim pose is set).</summary>
        public ArmPose PoseAt(float aim)
        {
            var hip = new ArmPose
            {
                Shoulder = shoulderOffset, ShoulderRotation = Quaternion.Euler(shoulderRotation),
                RightElbow = rightElbowHint, LeftElbow = leftElbowHint,
                RightHand = rightHandPosition, LeftHand = leftHandPosition,
                RightHandRotation = Quaternion.Euler(rightHandRotation), LeftHandRotation = Quaternion.Euler(leftHandRotation),
            };
            if (!ownAimPose || aim <= 0f)
                return hip;
            return new ArmPose
            {
                Shoulder = Vector3.Lerp(hip.Shoulder, aimShoulderOffset, aim),
                ShoulderRotation = Quaternion.Slerp(hip.ShoulderRotation, Quaternion.Euler(aimShoulderRotation), aim),
                RightElbow = Vector3.Lerp(hip.RightElbow, aimRightElbowHint, aim),
                LeftElbow = Vector3.Lerp(hip.LeftElbow, aimLeftElbowHint, aim),
                RightHand = Vector3.Lerp(hip.RightHand, aimRightHandPosition, aim),
                LeftHand = Vector3.Lerp(hip.LeftHand, aimLeftHandPosition, aim),
                RightHandRotation = Quaternion.Slerp(hip.RightHandRotation, Quaternion.Euler(aimRightHandRotation), aim),
                LeftHandRotation = Quaternion.Slerp(hip.LeftHandRotation, Quaternion.Euler(aimLeftHandRotation), aim),
            };
        }
        public Vector3 Muzzle => muzzle;
        public bool OwnArmSettings => ownArmSettings;
        public float ArmScale => armScale;
        public Vector3 ShoulderOffset => shoulderOffset;
        public Quaternion ShoulderRotation => Quaternion.Euler(shoulderRotation);
        public Vector3 RightElbowHint => rightElbowHint;
        public Vector3 LeftElbowHint => leftElbowHint;
        public float GripRadius => gripRadius;
        public Vector3 RightCurl => rightCurl;
        public Vector3 LeftCurl => leftCurl;
        public Vector3 RightHandPosition => rightHandPosition;
        public Quaternion RightHandRotation => Quaternion.Euler(rightHandRotation);
        public Vector3 LeftHandPosition => leftHandPosition;
        public Quaternion LeftHandRotation => Quaternion.Euler(leftHandRotation);
        public Vector3 EjectionPort => ejectionPort;
        public AudioClip[] Shots => shots;
        public AudioClip Reload => reload;
        public AudioClip Action => action;
        public AudioClip DryFire => dryFire;
        public AudioClip Equip => equip;
    }
}
