using System.Collections.Generic;
using BreakOut08.Environment;
using BreakOut08.Player;
using BreakOut08.Weapons;
using UnityEngine;
using UnityEngine.AI;

namespace BreakOut08.Enemies
{
    /// <summary>
    /// A security guard (Phase 17): patrols around where it was placed, notices the player by sight (view cone and line
    /// of sight; crouching shortens the distance) or by the sound of the player's shots, then fights: turns, aims and
    /// fires short bursts (sometimes crouching), backs off when the player comes too close and closes in when they are
    /// far. When the player breaks line of sight it goes to where they were last seen, searches, then patrols again.
    /// A guard that starts fighting alerts guards nearby. It opens closed doors on its way. Stats rise per floor
    /// (EnemyConfig). Moves with a NavMeshAgent on the building's navigation mesh; the agent never turns it, this does.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(EnemyHealth))]
    public class GuardAI : MonoBehaviour
    {
        private enum State { Patrol, Investigate, Combat, Search, Dead }

        /// <summary>Patrol: wanders around its area. Sentry: holds its post and looks around.</summary>
        public enum Role { Patrol, Sentry }

        [SerializeField] private EnemyConfig config;
        [Tooltip("Floor level the guard is on (0 = B2); set by its floor's EnemySpawner.")]
        [SerializeField] private int floorLevel;
        [Tooltip("Set by the EnemySpawner from the room type (checkpoints, armouries, guard and security rooms get sentries).")]
        [SerializeField] private Role role = Role.Patrol;
        [SerializeField] private Animator animator;
        [SerializeField] private GuardRig rig;
        [Tooltip("The guns this guard may carry; one is picked at random.")]
        [SerializeField] private EnemyGun[] guns = new EnemyGun[0];
        [SerializeField] private int deathAnimations = 5;
        [Tooltip("Index of the crouching death animation, used when killed while crouch-firing.")]
        [SerializeField] private int crouchDeathIndex = 2;

        private static readonly List<GuardAI> All = new List<GuardAI>();
        private static readonly RaycastHit[] Hits = new RaycastHit[24];
        private static readonly Collider[] Nearby = new Collider[16];

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int AlertId = Animator.StringToHash("Alert");
        private static readonly int FiringId = Animator.StringToHash("Firing");
        private static readonly int CrouchId = Animator.StringToHash("Crouch");
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int DeadId = Animator.StringToHash("Dead");
        private static readonly int DeathIndexId = Animator.StringToHash("DeathIndex");

        private NavMeshAgent agent;
        private EnemyHealth health;
        private EnemyGun gun;
        private Transform eye;
        private Transform player;
        private PlayerHealth playerHealth;
        private FirstPersonController playerMove;
        private CharacterController playerBody;

        private State state = State.Patrol;
        private Vector3 home;
        private Vector3 lastSeen;
        private float lastSeenTime = -100f;
        private float seenFor;
        private bool canSee;
        private float senseTimer;
        private float doorTimer;
        private float waitUntil;
        private float searchUntil;
        private float nextBurst;
        private float nextShot;
        private int burstLeft;
        private bool warningGiven;
        private bool crouching;
        private float homeYaw;
        private float lookYaw;
        private Vector3 stuckFrom;
        private float stuckTimer;

        /// <summary>Sets the floor and role of a guard placed at runtime (before its first frame).</summary>
        public void Configure(int level, Role guardRole)
        {
            floorLevel = level;
            role = guardRole;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<EnemyHealth>();
            agent.updateRotation = false;
            if (guns.Length > 0)
            {
                int pick = Random.Range(0, guns.Length);
                for (int i = 0; i < guns.Length; i++)
                {
                    if (guns[i] != null)
                        guns[i].gameObject.SetActive(i == pick);
                }
                gun = guns[pick];
            }
            if (rig != null)
                rig.SetGun(gun);
            if (animator != null)
            {
                eye = animator.GetBoneTransform(HumanBodyBones.Head);
                // Switched off and on again with its floor (EnemySpawner): keep the pose, so a body stays down.
                animator.keepAnimatorStateOnDisable = true;
            }
            if (eye == null)
                eye = transform;
        }

        private void OnEnable()
        {
            All.Add(this);
            PlayerWeapons.ShotFired += OnShotHeard;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            // A body whose floor was switched off before it finished falling finishes now.
            if (state == State.Dead && animator != null && animator.enabled)
                StartCoroutine(FreezeBody());
        }

        private void OnDisable()
        {
            All.Remove(this);
            PlayerWeapons.ShotFired -= OnShotHeard;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void Start()
        {
            health.Init(config != null ? config.Health(floorLevel) : 100f, config != null ? config.BodyArmour : 0f);
            home = transform.position;
            homeYaw = lookYaw = transform.eulerAngles.y;
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null)
            {
                player = found.transform;
                found.TryGetComponent(out playerHealth);
                found.TryGetComponent(out playerMove);
                found.TryGetComponent(out playerBody);
            }
            agent.speed = config != null ? config.WalkSpeed : 1.3f;
            waitUntil = Time.time + Random.Range(0.5f, 3f);
        }

        private void Update()
        {
            if (state == State.Dead || config == null)
                return;
            if (!agent.isOnNavMesh)
            {
                // Not on the navigation mesh (not baked yet, or placed off it): stand still.
                Animate();
                return;
            }
            float now = Time.time;

            // A downed or respawning player is forgotten: the guards go back to patrolling.
            bool playerAlive = player != null && (playerHealth == null || !playerHealth.IsDead);
            if (!playerAlive && state != State.Patrol)
                EnterPatrol();

            senseTimer -= Time.deltaTime;
            if (senseTimer <= 0f)
            {
                senseTimer = 0.15f;
                canSee = playerAlive && CanSeePlayer();
                if (canSee)
                {
                    lastSeen = player.position;
                    lastSeenTime = now;
                }
            }

            switch (state)
            {
                case State.Patrol: Patrol(now); break;
                case State.Investigate: Investigate(now); break;
                case State.Combat: Combat(now); break;
                case State.Search: Search(now); break;
            }

            OpenDoorsAhead();
            UnstickIfNeeded();
            Turn();
            Animate();
        }

        // ------------------------------------------------------------------ States

        private void Patrol(float now)
        {
            Notice(now);
            agent.speed = config.WalkSpeed;
            if (role == Role.Sentry)
            {
                // Back to the post, then look around now and then.
                if ((transform.position - home).sqrMagnitude > 0.5f)
                {
                    GoTo(home);
                }
                else if (now >= waitUntil)
                {
                    agent.ResetPath();
                    lookYaw = homeYaw + Random.Range(-config.SentryLookAngle, config.SentryLookAngle);
                    waitUntil = now + config.SentryLookInterval * Random.Range(0.6f, 1.4f);
                }
                return;
            }
            if (Arrived() && now >= waitUntil)
            {
                if (!agent.hasPath || agent.remainingDistance < 0.5f)
                {
                    GoTo(RandomPointNear(home, config.PatrolRadius));
                    waitUntil = now + Random.Range(2f, 5f);
                }
            }
        }

        private void Investigate(float now)
        {
            Notice(now);
            agent.speed = config.RunSpeed;
            if (Arrived())
                EnterSearch(now);
        }

        private void Search(float now)
        {
            Notice(now);
            agent.speed = config.WalkSpeed;
            if (now >= searchUntil)
            {
                EnterPatrol();
                return;
            }
            if (Arrived() && now >= waitUntil)
            {
                GoTo(RandomPointNear(lastSeen, 6f));
                waitUntil = now + Random.Range(1.5f, 3f);
            }
        }

        private void Combat(float now)
        {
            if (!canSee)
            {
                StopFiring();
                // Lost sight: go to where the player was last seen.
                if (now - lastSeenTime > 0.6f)
                {
                    agent.speed = config.RunSpeed;
                    GoTo(lastSeen);
                    if (Arrived())
                        EnterSearch(now);
                }
                return;
            }

            float distance = Vector3.Distance(transform.position, player.position);
            if (crouching && burstLeft > 0)
            {
                agent.isStopped = true;
            }
            else
            {
                agent.isStopped = false;
                if (distance < config.KeepDistance)
                {
                    // Too close: back off, still facing the player.
                    agent.speed = config.WalkSpeed;
                    Vector3 away = (transform.position - player.position).normalized;
                    GoTo(transform.position + away * 2.5f);
                }
                else if (distance > config.EngageDistance)
                {
                    agent.speed = config.WalkSpeed;
                    GoTo(player.position);
                }
                else
                {
                    agent.ResetPath();
                }
            }

            if (distance > config.Range)
                return;
            if (burstLeft <= 0 && now >= nextBurst)
            {
                burstLeft = Random.Range(config.BurstMin(floorLevel), config.BurstMax(floorLevel) + 1);
                crouching = Random.value < config.CrouchChance && distance > config.KeepDistance + 1f;
                nextShot = now;
            }
            if (burstLeft > 0 && now >= nextShot)
            {
                Fire();
                burstLeft--;
                nextShot = now + config.ShotInterval;
                if (burstLeft == 0)
                {
                    nextBurst = now + Random.Range(config.BurstPauseMin(floorLevel), config.BurstPauseMax(floorLevel));
                    warningGiven = true;
                    crouching = false;
                }
            }
        }

        /// <summary>Seeing the player long enough (the reaction time) starts a fight.</summary>
        private void Notice(float now)
        {
            if (!canSee)
            {
                seenFor = 0f;
                return;
            }
            seenFor += Time.deltaTime;
            agent.ResetPath();
            if (seenFor >= config.Reaction(floorLevel))
                EnterCombat(now, true);
        }

        private void EnterCombat(float now, bool alertOthers)
        {
            if (state == State.Combat)
                return;
            state = State.Combat;
            nextBurst = now + 0.2f;
            if (!alertOthers)
                return;
            foreach (GuardAI other in All)
            {
                if (other == this || other.state == State.Combat || other.state == State.Dead)
                    continue;
                Vector3 offset = other.transform.position - transform.position;
                if (Mathf.Abs(offset.y) < 2f && offset.sqrMagnitude < config.AlertRadius(floorLevel) * config.AlertRadius(floorLevel))
                    other.Investigate(lastSeen);
            }
        }

        private void EnterSearch(float now)
        {
            state = State.Search;
            searchUntil = now + config.SearchTime;
            waitUntil = now + 1f;
            StopFiring();
        }

        private void EnterPatrol()
        {
            state = State.Patrol;
            seenFor = 0f;
            StopFiring();
            if (agent.isOnNavMesh)
                agent.isStopped = false;
            GoTo(home);
        }

        /// <summary>Heads for a spot (a noise, an alert from another guard) at a run.</summary>
        public void Investigate(Vector3 point)
        {
            if (state == State.Dead || state == State.Combat)
                return;
            state = State.Investigate;
            lastSeen = point;
            if (agent.isOnNavMesh)
                agent.isStopped = false;
            GoTo(point);
        }

        private void StopFiring()
        {
            burstLeft = 0;
            crouching = false;
        }

        // ------------------------------------------------------------------ Senses

        private bool CanSeePlayer()
        {
            Vector3 target = PlayerChest();
            Vector3 from = eye.position;
            Vector3 offset = target - from;
            float distance = offset.magnitude;
            float view = config.ViewDistance(floorLevel) * (playerMove != null && playerMove.IsCrouched ? config.CrouchedVisibility : 1f);
            if (distance > view)
                return false;
            Vector3 flat = Vector3.ProjectOnPlane(offset, Vector3.up);
            if (distance > config.CloseAwareness && Vector3.Angle(transform.forward, flat) > config.ViewAngle(floorLevel) * 0.5f && state != State.Combat)
                return false;
            return FirstHitIsPlayer(from, offset / distance, distance + 0.5f);
        }

        private void OnShotHeard(Vector3 position)
        {
            if (state == State.Dead || state == State.Combat || config == null)
                return;
            Vector3 offset = position - transform.position;
            if (Mathf.Abs(offset.y) < 2f && offset.sqrMagnitude < config.Hearing(floorLevel) * config.Hearing(floorLevel))
                Investigate(position);
        }

        private void OnDamaged(float amount, Vector3 direction)
        {
            if (state == State.Dead)
                return;
            if (animator != null && Random.value < 0.6f)
                animator.SetTrigger(HitId);
            // Shot by the player: turn on them at once.
            if (player != null)
            {
                lastSeen = player.position;
                lastSeenTime = Time.time;
            }
            seenFor = config != null ? config.Reaction(floorLevel) : 0f;
            EnterCombat(Time.time, true);
        }

        /// <summary>Sometimes leaves an ammo box at the body (config: chance and boxes).</summary>
        private void DropAmmo()
        {
            if (config == null || Random.value >= config.AmmoDropChance)
                return;
            GameObject drop = config.RandomAmmoDrop;
            if (drop == null)
                return;
            Vector3 spot = transform.position + transform.right * 0.5f;
            if (Physics.Raycast(spot + Vector3.up, Vector3.down, out RaycastHit ground, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                spot = ground.point;
            Instantiate(drop, spot, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform.parent);
        }

        /// <summary>
        /// Once the death animation has fully played, the body stops being animated (saves time with many bodies).
        /// The animator keeps animating off-screen until then, so a body never stops mid-fall or standing.
        /// </summary>
        private bool IsDeathState(AnimatorStateInfo state)
        {
            for (int i = 0; i < Mathf.Max(1, deathAnimations); i++)
            {
                if (state.IsName($"Death_{i}"))
                    return true;
            }
            return false;
        }

        private System.Collections.IEnumerator FreezeBody()
        {
            if (animator != null)
            {
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                float giveUp = Time.time + 15f;
                yield return new WaitForSeconds(1f);
                while (Time.time < giveUp)
                {
                    AnimatorStateInfo now = animator.GetCurrentAnimatorStateInfo(0);
                    if (!animator.IsInTransition(0) && IsDeathState(now) && now.normalizedTime >= 1f)
                        break;
                    yield return null;
                }
                yield return new WaitForSeconds(0.5f);
                animator.enabled = false;
            }
            if (rig != null)
                rig.enabled = false;
            enabled = false;
        }

        private void OnDied()
        {
            bool wasCrouching = crouching;
            state = State.Dead;
            StopFiring();
            if (agent.isOnNavMesh)
                agent.isStopped = true;
            agent.enabled = false;
            foreach (Collider part in GetComponentsInChildren<Collider>())
                part.enabled = false;
            if (animator != null)
            {
                animator.SetInteger(DeathIndexId, wasCrouching ? crouchDeathIndex : Random.Range(0, Mathf.Max(1, deathAnimations)));
                animator.SetBool(DeadId, true);
                animator.SetBool(FiringId, false);
            }
            if (rig != null)
                rig.LetGo();
            if (gun != null)
            {
                gun.Drop();
                gun.transform.SetParent(transform.parent, true);
            }
            DropAmmo();
            StartCoroutine(FreezeBody());
            Debug.Log($"[GuardAI] A {(config != null ? config.name : "guard")} on floor {floorLevel} was killed.");
        }

        // ------------------------------------------------------------------ Shooting

        private void Fire()
        {
            if (gun == null || gun.Muzzle == null)
                return;
            gun.ShowShot(config.ShotVolume);
            Vector3 from = gun.Muzzle.position;
            Vector3 aimAt = PlayerChest();
            float spread = config.Spread(floorLevel);
            if (playerBody != null && new Vector2(playerBody.velocity.x, playerBody.velocity.z).sqrMagnitude > 1f)
                spread *= config.MovingTargetSpread;
            if (crouching)
                spread *= 0.8f;
            // Low floors: the first burst at the player is a warning that always misses (passes over a shoulder).
            bool warning = !warningGiven && config.WarningBurst(floorLevel);
            if (warning)
                aimAt += (Random.value < 0.5f ? -1f : 1f) * transform.right * 0.9f + Vector3.up * 0.7f;
            Vector3 direction = (aimAt - from).normalized;
            Vector2 offset = warning ? Vector2.zero : Random.insideUnitCircle * Mathf.Tan(spread * Mathf.Deg2Rad);
            Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 up = Vector3.Cross(direction, right);
            direction = (direction + right * offset.x + up * offset.y).normalized;

            if (NearestHit(from, direction, config.Range, out RaycastHit hit) && player != null && hit.collider.transform.IsChildOf(player) && playerHealth != null)
                playerHealth.TakeDamage(config.Damage(floorLevel), hit.point, direction);
        }

        /// <summary>Nearest hit along a ray that is not this guard or another enemy.</summary>
        private bool NearestHit(Vector3 from, Vector3 direction, float distance, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(from, direction, Hits, distance, ~(1 << 2), QueryTriggerInteraction.Ignore);
            nearest = default;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider other = Hits[i].collider;
                if (other.transform.IsChildOf(transform) || other.GetComponentInParent<EnemyHealth>() != null)
                    continue;
                if (!found || Hits[i].distance < nearest.distance)
                {
                    nearest = Hits[i];
                    found = true;
                }
            }
            return found;
        }

        private bool FirstHitIsPlayer(Vector3 from, Vector3 direction, float distance)
        {
            return NearestHit(from, direction, distance, out RaycastHit hit) && player != null && hit.collider.transform.IsChildOf(player);
        }

        private Vector3 PlayerChest()
        {
            if (player == null)
                return transform.position + transform.forward;
            float height = playerMove != null && playerMove.IsCrouched ? 0.7f : 1.3f;
            return player.position + Vector3.up * height;
        }

        // ------------------------------------------------------------------ Moving

        private void GoTo(Vector3 point)
        {
            if (!agent.isOnNavMesh)
                return;
            if (!agent.hasPath || (agent.destination - point).sqrMagnitude > 0.25f)
                agent.SetDestination(point);
        }

        private bool Arrived()
        {
            return agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;
        }

        private static Vector3 RandomPointNear(Vector3 centre, float radius)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                if (NavMesh.SamplePosition(centre + new Vector3(offset.x, 0f, offset.y), out NavMeshHit hit, 1.5f, NavMesh.AllAreas)
                    && Mathf.Abs(hit.position.y - centre.y) < 1f)
                    return hit.position;
            }
            return centre;
        }

        /// <summary>Opens a closed (unlocked) door just ahead of the guard.</summary>
        private void OpenDoorsAhead()
        {
            doorTimer -= Time.deltaTime;
            if (doorTimer > 0f || agent.velocity.sqrMagnitude < 0.04f && !agent.hasPath)
                return;
            doorTimer = 0.25f;
            Vector3 ahead = transform.position + Vector3.up + (agent.desiredVelocity.sqrMagnitude > 0.01f ? agent.desiredVelocity.normalized : transform.forward) * 0.9f;
            int count = Physics.OverlapSphereNonAlloc(ahead, 0.8f, Nearby, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Door door = Nearby[i].GetComponentInParent<Door>();
                if (door != null && !door.IsOpen && !door.IsLocked)
                    door.Open(transform);
            }
        }

        /// <summary>A guard that has not moved for two seconds while trying to (a locked door, a crowd) picks a new spot.</summary>
        private void UnstickIfNeeded()
        {
            bool trying = agent.isOnNavMesh && agent.hasPath && !agent.isStopped && agent.remainingDistance > 1f;
            if (!trying || (transform.position - stuckFrom).sqrMagnitude > 0.04f)
            {
                stuckFrom = transform.position;
                stuckTimer = 0f;
                return;
            }
            stuckTimer += Time.deltaTime;
            if (stuckTimer < 2f)
                return;
            stuckTimer = 0f;
            agent.ResetPath();
            if (state == State.Patrol)
                waitUntil = Time.time;
            else if (state != State.Combat)
                EnterSearch(Time.time);
        }

        private void Turn()
        {
            Vector3 facing;
            if (state == State.Combat && canSee)
                facing = player.position - transform.position;
            else if (agent.desiredVelocity.sqrMagnitude > 0.05f)
                facing = agent.desiredVelocity;
            else if (role == Role.Sentry && state == State.Patrol)
                facing = Quaternion.Euler(0f, lookYaw, 0f) * Vector3.forward;
            else
                return;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.001f)
                return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), 300f * Time.deltaTime);
        }

        private void Animate()
        {
            bool aiming = state == State.Combat && canSee;
            if (rig != null)
            {
                rig.AimTarget = aiming ? 1f : (state == State.Patrol && role == Role.Patrol ? 0f : 0.5f);
                rig.AimPoint = aiming ? PlayerChest() : eye.position + transform.forward * 5f;
            }
            if (animator == null)
                return;
            Vector3 local = transform.InverseTransformDirection(agent.velocity);
            animator.SetFloat(SpeedId, local.z, 0.15f, Time.deltaTime);
            animator.SetBool(AlertId, state != State.Patrol);
            animator.SetBool(FiringId, aiming && burstLeft > 0);
            animator.SetBool(CrouchId, crouching && burstLeft > 0);
        }
    }
}
