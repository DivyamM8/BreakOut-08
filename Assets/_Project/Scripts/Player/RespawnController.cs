using System.Collections;
using BreakOut08.Audio;
using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Player
{
    /// <summary>
    /// Death and the one respawn (§2.9, decision 8). On the first death the screen fades to dark red with
    /// "YOU WENT DOWN — LAST CHANCE", and the player comes back at the last checkpoint with full health; weapon, ammo,
    /// medkits and the countdown are left as they were. A death with no respawn left is Game Over ("YOU DIED").
    /// Checkpoints are recorded by CheckpointTrigger (stepping out of a stairwell); the first one is where the player
    /// starts. Lives at Level/Systems/RespawnController (BreakOut08 > Phase 15 > Set Up Health).
    /// </summary>
    public class RespawnController : MonoBehaviour
    {
        [SerializeField] private GameRules rules;
        [SerializeField] private GameStateController gameState;
        [SerializeField] private PlayerHealth health;
        [Tooltip("Player components switched off while down (movement, input, weapons, interaction).")]
        [SerializeField] private Behaviour[] disableWhileDown = new Behaviour[0];
        [SerializeField] private CanvasGroup overlay;
        [SerializeField, Min(0.05f)] private float fadeInSeconds = 1f;
        [SerializeField, Min(0f)] private float holdSeconds = 1.8f;
        [SerializeField, Min(0.05f)] private float fadeOutSeconds = 1f;
        [Tooltip("Seconds without damage after coming back, so the player can get into cover.")]
        [SerializeField, Min(0f)] private float protectionSeconds = 3f;

        private Vector3 checkpointPosition;
        private Quaternion checkpointRotation;
        private int respawnsUsed;

        private static RespawnController instance;

        /// <summary>True while the player is down and coming back.</summary>
        public bool IsRespawning { get; private set; }

        /// <summary>Records a checkpoint (the latest one wins).</summary>
        public static void Record(Vector3 position, Quaternion rotation)
        {
            if (instance == null)
                return;
            instance.checkpointPosition = position;
            instance.checkpointRotation = rotation;
        }

        private void Awake()
        {
            instance = this;
            if (overlay != null)
            {
                overlay.alpha = 0f;
                overlay.blocksRaycasts = false;
            }
        }

        private void Start()
        {
            if (health != null)
            {
                checkpointPosition = health.transform.position;
                checkpointRotation = health.transform.rotation;
            }
        }

        private void OnEnable()
        {
            if (health != null)
                health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Died -= OnDied;
            if (instance == this)
                instance = null;
        }

        private void OnDied()
        {
            if (gameState != null && gameState.State != GameState.Playing)
                return;
            int allowed = rules != null ? rules.Respawns : 1;
            if (respawnsUsed < allowed)
            {
                respawnsUsed++;
                StartCoroutine(Respawn());
            }
            else if (gameState != null)
            {
                gameState.Die();
            }
        }

        private IEnumerator Respawn()
        {
            IsRespawning = true;
            Debug.Log($"[Respawn] Down; back at the checkpoint {checkpointPosition}. Respawns left: {(rules != null ? rules.Respawns : 1) - respawnsUsed}.");
            SetPlayerEnabled(false);

            for (float t = 0f; t < fadeInSeconds; t += Time.deltaTime)
            {
                if (RunEnded())
                    yield break;
                SetOverlay(t / fadeInSeconds);
                yield return null;
            }
            SetOverlay(1f);
            yield return new WaitForSeconds(holdSeconds);
            if (RunEnded())
                yield break;

            Transform player = health.transform;
            var body = player.GetComponent<CharacterController>();
            if (body != null)
                body.enabled = false;
            player.SetPositionAndRotation(checkpointPosition, checkpointRotation);
            if (body != null)
                body.enabled = true;
            health.Restore();
            // The protection starts when the screen clears, not while it is still dark.
            health.Protect(fadeOutSeconds + protectionSeconds);
            SetPlayerEnabled(true);
            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            if (config != null && config.RespawnSting != null)
                SoundSystem.PlayFlat(new[] { config.RespawnSting }, config.RespawnLevel);

            for (float t = 0f; t < fadeOutSeconds; t += Time.deltaTime)
            {
                SetOverlay(1f - t / fadeOutSeconds);
                yield return null;
            }
            SetOverlay(0f);
            IsRespawning = false;
        }

        /// <summary>The countdown ran out (or the player escaped) while down: Game Over takes over.</summary>
        private bool RunEnded()
        {
            if (gameState == null || gameState.State == GameState.Playing)
                return false;
            IsRespawning = false;
            SetOverlay(0f);
            return true;
        }

        private void SetPlayerEnabled(bool on)
        {
            foreach (Behaviour component in disableWhileDown)
            {
                if (component != null)
                    component.enabled = on;
            }
        }

        private void SetOverlay(float alpha)
        {
            if (overlay != null)
                overlay.alpha = Mathf.Clamp01(alpha);
        }
    }
}
