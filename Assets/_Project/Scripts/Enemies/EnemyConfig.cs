using UnityEngine;

namespace BreakOut08.Enemies
{
    /// <summary>
    /// Settings for one enemy type (Config/Enemies/Guard.asset): how many on each floor, its stats on B2, and how much
    /// each stat changes per floor up (difficulty rises as the player climbs). Floor level 0 = B2 … 7 = G6.
    /// Read live, so values changed in Play Mode take effect for new shots and checks.
    /// </summary>
    [CreateAssetMenu(fileName = "Guard", menuName = "BreakOut08/Enemy Config")]
    public class EnemyConfig : ScriptableObject
    {
        [Header("How many (index = floor: B2, B1, G1, G2, G3, G4, G5, G6)")]
        [SerializeField] private int[] perFloor = { 8, 4, 4, 0, 0, 0, 0, 0 };

        [Header("Stats on B2, and the change per floor up")]
        [SerializeField, Min(1f)] private float health = 100f;
        [SerializeField] private float healthPerFloor = 15f;
        [Tooltip("Damage of one hit on the player.")]
        [SerializeField, Min(0f)] private float damage = 7f;
        [SerializeField] private float damagePerFloor = 1.5f;
        [Tooltip("Aiming spread in degrees (smaller = more accurate).")]
        [SerializeField, Min(0.1f)] private float spread = 4.5f;
        [SerializeField] private float spreadPerFloor = -0.5f;
        [SerializeField, Min(0.1f)] private float minSpread = 1.5f;
        [Tooltip("Seconds from first seeing the player to shooting.")]
        [SerializeField, Min(0f)] private float reaction = 0.9f;
        [SerializeField] private float reactionPerFloor = -0.12f;
        [SerializeField, Min(0f)] private float minReaction = 0.25f;
        [SerializeField, Min(1f)] private float viewDistance = 22f;
        [SerializeField] private float viewDistancePerFloor = 2f;

        [Header("Senses")]
        [SerializeField, Range(10f, 360f)] private float viewAngle = 110f;
        [Tooltip("Within this distance the player is noticed in any direction (if in line of sight).")]
        [SerializeField, Min(0f)] private float closeAwareness = 3f;
        [Tooltip("Crouching shortens the distance the player is seen from by this factor.")]
        [SerializeField, Range(0.1f, 1f)] private float crouchedVisibility = 0.6f;
        [Tooltip("Gunshots within this distance on the same floor are heard and investigated.")]
        [SerializeField, Min(0f)] private float hearing = 25f;
        [Tooltip("A guard that starts fighting alerts other guards within this distance.")]
        [SerializeField, Min(0f)] private float alertRadius = 15f;

        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.3f;
        [SerializeField, Min(0.1f)] private float runSpeed = 3.6f;
        [Tooltip("How far a patrolling guard wanders from where it was placed (sentries stay at their post).")]
        [SerializeField, Min(1f)] private float patrolRadius = 18f;
        [Tooltip("Seconds between a sentry's looks around.")]
        [SerializeField, Min(0.5f)] private float sentryLookInterval = 5f;
        [Tooltip("How far a sentry turns its head and body from its post's facing (degrees).")]
        [SerializeField, Range(0f, 180f)] private float sentryLookAngle = 70f;
        [Tooltip("Backs off when the player is closer than this.")]
        [SerializeField, Min(0f)] private float keepDistance = 4f;
        [Tooltip("Closes in when the player is further than this.")]
        [SerializeField, Min(1f)] private float engageDistance = 16f;
        [Tooltip("Seconds spent searching where the player was last seen.")]
        [SerializeField, Min(0f)] private float searchTime = 7f;

        [Header("Shooting")]
        [SerializeField, Min(1)] private int burstMin = 3;
        [SerializeField, Min(1)] private int burstMax = 5;
        [SerializeField, Min(0.03f)] private float shotInterval = 0.12f;
        [SerializeField, Min(0f)] private float burstPauseMin = 0.9f;
        [SerializeField, Min(0f)] private float burstPauseMax = 1.8f;
        [Tooltip("Chance that a burst is fired crouching.")]
        [SerializeField, Range(0f, 1f)] private float crouchChance = 0.3f;
        [SerializeField, Min(1f)] private float range = 60f;
        [Tooltip("Spread is multiplied by this while the player moves.")]
        [SerializeField, Min(1f)] private float movingTargetSpread = 1.6f;
        [Tooltip("Head hits do this many times the damage.")]
        [SerializeField, Min(1f)] private float headMultiplier = 2f;
        [SerializeField, Range(0f, 1f)] private float shotVolume = 0.9f;

        public int CountOn(int floor) => floor >= 0 && floor < perFloor.Length ? Mathf.Max(0, perFloor[floor]) : 0;
        public float Health(int floor) => Mathf.Max(1f, health + healthPerFloor * floor);
        public float Damage(int floor) => Mathf.Max(0f, damage + damagePerFloor * floor);
        public float Spread(int floor) => Mathf.Max(minSpread, spread + spreadPerFloor * floor);
        public float Reaction(int floor) => Mathf.Max(minReaction, reaction + reactionPerFloor * floor);
        public float ViewDistance(int floor) => Mathf.Max(1f, viewDistance + viewDistancePerFloor * floor);
        public float ViewAngle => viewAngle;
        public float CloseAwareness => closeAwareness;
        public float CrouchedVisibility => crouchedVisibility;
        public float Hearing => hearing;
        public float AlertRadius => alertRadius;
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => runSpeed;
        public float PatrolRadius => patrolRadius;
        public float SentryLookInterval => sentryLookInterval;
        public float SentryLookAngle => sentryLookAngle;
        public float KeepDistance => keepDistance;
        public float EngageDistance => engageDistance;
        public float SearchTime => searchTime;
        public int BurstMin => burstMin;
        public int BurstMax => Mathf.Max(burstMin, burstMax);
        public float ShotInterval => shotInterval;
        public float BurstPauseMin => burstPauseMin;
        public float BurstPauseMax => Mathf.Max(burstPauseMin, burstPauseMax);
        public float CrouchChance => crouchChance;
        public float Range => range;
        public float MovingTargetSpread => movingTargetSpread;
        public float HeadMultiplier => headMultiplier;
        public float ShotVolume => shotVolume;
    }
}
