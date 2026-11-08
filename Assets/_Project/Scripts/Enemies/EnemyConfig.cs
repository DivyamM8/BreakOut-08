using System;
using UnityEngine;

namespace BreakOut08.Enemies
{
    /// <summary>
    /// Settings for one enemy type (Config/Enemies/Guard.asset). Every combat stat has a value on B2 (the easiest
    /// floor) and on G6 (the hardest); the floors in between are blended along a curve (decision 85), so difficulty
    /// rises as the player climbs. Placement: how many guards stand in each major room and each corridor, on which
    /// floors. Read live, so values changed in Play Mode take effect at once.
    /// Every enemy type (guard, riot officer, SWAT, soldier) has its own asset in Config/Enemies (decision 89).
    /// </summary>
    [CreateAssetMenu(fileName = "Guard", menuName = "BreakOut08/Enemy Config")]
    public class EnemyConfig : ScriptableObject
    {
        private const int TopFloor = 7;

        /// <summary>A stat from its B2 value to its G6 value.</summary>
        [Serializable]
        public struct Scaled
        {
            public float b2;
            public float g6;

            public Scaled(float atB2, float atG6)
            {
                b2 = atB2;
                g6 = atG6;
            }
        }

        [Header("Placement (Build Building)")]
        [Tooltip("Room types that count as major rooms (each gets 'Guards Per Major Room').")]
        [SerializeField] private string[] majorRooms = { "hall", "checkpoint", "security", "armoury", "guardroom", "mess", "warden" };
        [SerializeField, Min(0)] private int guardsPerMajorRoom = 1;
        [SerializeField, Min(0)] private int corridorGuardsMin = 2;
        [SerializeField, Min(0)] private int corridorGuardsMax = 3;
        [Tooltip("Room types whose guards hold their post (sentries); everyone else patrols.")]
        [SerializeField] private string[] sentryRooms = { "checkpoint", "security", "armoury", "guardroom" };
        [Tooltip("Most of this enemy on each floor (B2, B1, G1, G2, G3, G4, G5, G6); 0 = none on that floor. The G4 yard and the G6 roof count on their own.")]
        [SerializeField] private int[] maxPerFloor = { 14, 8, 8, 0, 0, 0, 0, 0 };
        [Tooltip("How many stand in an open outdoor area (the G4 yard, the G6 roof), if 'outdoor' is a major room.")]
        [SerializeField, Min(0)] private int outdoorCount = 8;

        [Header("Armour and drops")]
        [Tooltip("Share of every body hit the armour takes away (0 = none, 0.5 = half). Head shots ignore it.")]
        [SerializeField, Range(0f, 0.9f)] private float bodyArmour;
        [Tooltip("Chance that a dead enemy drops one of the pickups below (ammo boxes and a medkit).")]
        [SerializeField, Range(0f, 1f)] private float ammoDropChance = 0.35f;
        [SerializeField] private GameObject[] ammoDrops = new GameObject[0];

        [Header("Difficulty: value on B2 → value on G6")]
        [Tooltip("1 = straight line; above 1 the first floors stay easy for longer.")]
        [SerializeField, Range(0.3f, 3f)] private float curve = 1.3f;
        [SerializeField] private Scaled health = new Scaled(60f, 200f);
        [Tooltip("Damage of one hit on the player.")]
        [SerializeField] private Scaled damage = new Scaled(3f, 12f);
        [Tooltip("Aiming spread in degrees (smaller = more accurate).")]
        [SerializeField] private Scaled spread = new Scaled(10f, 2.5f);
        [Tooltip("Seconds from first seeing the player to shooting.")]
        [SerializeField] private Scaled reaction = new Scaled(1.8f, 0.4f);
        [SerializeField] private Scaled viewDistance = new Scaled(14f, 35f);
        [SerializeField] private Scaled viewAngle = new Scaled(90f, 130f);
        [Tooltip("The player's shots are heard within this distance (same floor).")]
        [SerializeField] private Scaled hearing = new Scaled(10f, 30f);
        [Tooltip("A guard that starts fighting alerts other guards within this distance.")]
        [SerializeField] private Scaled alertRadius = new Scaled(6f, 20f);
        [SerializeField] private Scaled burstMin = new Scaled(2f, 4f);
        [SerializeField] private Scaled burstMax = new Scaled(3f, 6f);
        [Tooltip("Seconds between bursts.")]
        [SerializeField] private Scaled burstPauseMin = new Scaled(2f, 0.6f);
        [SerializeField] private Scaled burstPauseMax = new Scaled(3f, 1f);
        [Tooltip("Up to this floor (0 = B2, 2 = G1) a guard's first burst at the player always misses: a warning.")]
        [SerializeField, Range(-1, 7)] private int warningBurstUpToFloor = 2;

        [Header("Senses")]
        [Tooltip("Within this distance the player is noticed in any direction (if in line of sight).")]
        [SerializeField, Min(0f)] private float closeAwareness = 3f;
        [Tooltip("Crouching shortens the distance the player is seen from by this factor.")]
        [SerializeField, Range(0.1f, 1f)] private float crouchedVisibility = 0.6f;

        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.3f;
        [SerializeField, Min(0.1f)] private float runSpeed = 3.6f;
        [Tooltip("How far a patrolling guard wanders from where it was placed (sentries stay at their post).")]
        [SerializeField, Min(1f)] private float patrolRadius = 18f;
        [Tooltip("Seconds between a sentry's looks around.")]
        [SerializeField, Min(0.5f)] private float sentryLookInterval = 5f;
        [Tooltip("How far a sentry turns from its post's facing (degrees).")]
        [SerializeField, Range(0f, 180f)] private float sentryLookAngle = 70f;
        [Tooltip("Backs off when the player is closer than this.")]
        [SerializeField, Min(0f)] private float keepDistance = 4f;
        [Tooltip("Closes in when the player is further than this.")]
        [SerializeField, Min(1f)] private float engageDistance = 16f;
        [Tooltip("Seconds spent searching where the player was last seen.")]
        [SerializeField, Min(0f)] private float searchTime = 7f;

        [Header("Shooting")]
        [SerializeField, Min(0.03f)] private float shotInterval = 0.12f;
        [Tooltip("Chance that a burst is fired crouching.")]
        [SerializeField, Range(0f, 1f)] private float crouchChance = 0.3f;
        [SerializeField, Min(1f)] private float range = 60f;
        [Tooltip("Spread is multiplied by this while the player moves.")]
        [SerializeField, Min(1f)] private float movingTargetSpread = 1.6f;
        [Tooltip("Head hits do this many times the damage.")]
        [SerializeField, Min(1f)] private float headMultiplier = 2f;
        [SerializeField, Range(0f, 1f)] private float shotVolume = 0.9f;

        private float At(Scaled stat, int floor)
        {
            float t = Mathf.Pow(Mathf.Clamp01(floor / (float)TopFloor), curve);
            return Mathf.Lerp(stat.b2, stat.g6, t);
        }

        // Placement
        public bool IsMajorRoom(string type) => Array.IndexOf(majorRooms, type) >= 0;
        public bool IsSentryRoom(string type) => Array.IndexOf(sentryRooms, type) >= 0;
        public int GuardsPerMajorRoom => guardsPerMajorRoom;
        public int CorridorGuardsMin => corridorGuardsMin;
        public int CorridorGuardsMax => Mathf.Max(corridorGuardsMin, corridorGuardsMax);
        public int OutdoorCount => outdoorCount;
        public float BodyArmour => bodyArmour;
        public float AmmoDropChance => ammoDropChance;
        public GameObject RandomAmmoDrop => ammoDrops != null && ammoDrops.Length > 0 ? ammoDrops[UnityEngine.Random.Range(0, ammoDrops.Length)] : null;
        public int MaxOn(int floor) => floor >= 0 && floor < maxPerFloor.Length ? Mathf.Max(0, maxPerFloor[floor]) : 0;

        // Difficulty by floor
        public float Health(int floor) => Mathf.Max(1f, At(health, floor));
        public float Damage(int floor) => Mathf.Max(0f, At(damage, floor));
        public float Spread(int floor) => Mathf.Max(0.1f, At(spread, floor));
        public float Reaction(int floor) => Mathf.Max(0f, At(reaction, floor));
        public float ViewDistance(int floor) => Mathf.Max(1f, At(viewDistance, floor));
        public float ViewAngle(int floor) => Mathf.Clamp(At(viewAngle, floor), 10f, 360f);
        public float Hearing(int floor) => Mathf.Max(0f, At(hearing, floor));
        public float AlertRadius(int floor) => Mathf.Max(0f, At(alertRadius, floor));
        public int BurstMin(int floor) => Mathf.Max(1, Mathf.RoundToInt(At(burstMin, floor)));
        public int BurstMax(int floor) => Mathf.Max(BurstMin(floor), Mathf.RoundToInt(At(burstMax, floor)));
        public float BurstPauseMin(int floor) => Mathf.Max(0f, At(burstPauseMin, floor));
        public float BurstPauseMax(int floor) => Mathf.Max(BurstPauseMin(floor), At(burstPauseMax, floor));
        public bool WarningBurst(int floor) => floor <= warningBurstUpToFloor;

        public float CloseAwareness => closeAwareness;
        public float CrouchedVisibility => crouchedVisibility;
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => runSpeed;
        public float PatrolRadius => patrolRadius;
        public float SentryLookInterval => sentryLookInterval;
        public float SentryLookAngle => sentryLookAngle;
        public float KeepDistance => keepDistance;
        public float EngageDistance => engageDistance;
        public float SearchTime => searchTime;
        public float ShotInterval => shotInterval;
        public float CrouchChance => crouchChance;
        public float Range => range;
        public float MovingTargetSpread => movingTargetSpread;
        public float HeadMultiplier => headMultiplier;
        public float ShotVolume => shotVolume;
    }
}
