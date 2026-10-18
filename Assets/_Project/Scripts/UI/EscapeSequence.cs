using System.Collections;
using BreakOut08.Audio;
using BreakOut08.Core;
using BreakOut08.Timer;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BreakOut08.UI
{
    /// <summary>
    /// Escape ending when the game state becomes Escaped: the camera moves out to a chase position beside the
    /// helicopter, which lifts off and flies away while the view looks back past it at the prison; the prison explodes (flash, shake, fireballs) and keeps burning
    /// (fires and smoke columns on the roof and walls); then the ESCAPED screen shows the time that was left, with
    /// Restart and Quit, over the burning prison.
    /// </summary>
    public class EscapeSequence : MonoBehaviour
    {
        [SerializeField] private GameStateController gameState;
        [SerializeField] private CountdownTimer timer;
        [SerializeField] private CanvasGroup flash;
        [SerializeField] private CanvasGroup tint;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private TMP_Text timeLeftLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Fireball fireballPrefab;
        [SerializeField] private GameObject firePrefab;
        [SerializeField] private GameObject smokePrefab;
        [Tooltip("The building's volume in world space; fireballs spawn inside it and the camera looks at its centre.")]
        [SerializeField] private Bounds buildingBounds = new Bounds(new Vector3(42f, 16f, 30f), new Vector3(84f, 32f, 60f));

        [Header("Timing (seconds)")]
        [SerializeField, Min(0.1f)] private float boardDuration = 1.5f;
        [SerializeField, Min(0.1f)] private float flightDuration = 6f;
        [SerializeField, Min(0f)] private float explosionTime = 4.5f;
        [SerializeField, Min(0f)] private float explosionSpread = 1.8f;
        [SerializeField, Min(1)] private int fireballCount = 9;
        [Tooltip("Fires with smoke that keep burning after the explosion, half on the roof and half on the outer walls.")]
        [SerializeField, Min(0)] private int burnPoints = 14;
        [SerializeField, Min(0f)] private float burnSpread = 2.5f;
        [SerializeField, Min(0f)] private float screenTime = 10f;
        [SerializeField, Min(0.1f)] private float fadeDuration = 1.5f;

        [Header("Flight (metres)")]
        [SerializeField, Min(0f)] private float climb = 18f;
        [SerializeField, Min(0f)] private float travel = 45f;
        [SerializeField, Min(0f)] private float shakeStrength = 0.35f;

        [Header("Chase camera (metres from the helicopter)")]
        [Tooltip("Sideways offset, so the helicopter sits at the side of the frame instead of hiding the prison.")]
        [SerializeField] private float chaseSide = 8f;
        [SerializeField] private float chaseHeight = 3f;
        [Tooltip("How far beyond the helicopter, away from the prison, the camera sits.")]
        [SerializeField] private float chaseDistance = 6f;
        [Tooltip("0 looks at the helicopter, 1 looks at the prison's centre.")]
        [SerializeField, Range(0f, 1f)] private float lookAtPrison = 0.75f;

        private float shake;

        private void Awake()
        {
            Hide(flash);
            Hide(tint);
            Hide(content);
            if (gameState != null)
            {
                if (restartButton != null)
                    restartButton.onClick.AddListener(gameState.Restart);
                if (quitButton != null)
                    quitButton.onClick.AddListener(gameState.Quit);
            }
        }

        private void OnEnable()
        {
            if (gameState != null)
                gameState.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (gameState != null)
                gameState.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Escaped)
                StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            int secondsLeft = timer != null ? timer.RemainingWholeSeconds : 0;
            if (timeLeftLabel != null)
                timeLeftLabel.text = $"with {secondsLeft / 60:00}:{secondsLeft % 60:00} left on the clock";

            Camera view = Camera.main;
            Helicopter helicopter = Helicopter.Current;
            if (view != null && helicopter != null)
                yield return Fly(view.transform, helicopter);

            yield return ShowScreen();
        }

        private IEnumerator Fly(Transform view, Helicopter helicopter)
        {
            Vector3 target = buildingBounds.center;
            Transform body = helicopter.transform;
            Vector3 startPosition = body.position;
            Quaternion startRotation = body.rotation;
            Vector3 away = startPosition - target;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            Quaternion flightRotation = Quaternion.LookRotation(away) * Quaternion.Euler(8f, 0f, 0f);
            Vector3 side = Vector3.Cross(Vector3.up, away).normalized;

            view.SetParent(null, true);
            Vector3 viewStart = view.position;
            Quaternion viewStartRotation = view.rotation;
            helicopter.SetRotorSpeed(1f);

            bool exploded = false;
            float elapsed = 0f;
            while (elapsed < screenTime)
            {
                elapsed += Time.deltaTime;

                float flight = Mathf.Clamp01((elapsed - boardDuration) / flightDuration);
                float eased = Mathf.SmoothStep(0f, 1f, flight);
                body.position = startPosition + Vector3.up * (climb * eased) + away * (travel * flight * flight);
                body.rotation = Quaternion.Slerp(startRotation, flightRotation, eased);

                // Move out to the chase position, then follow it, looking back past the helicopter at the prison.
                float board = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / boardDuration));
                Vector3 chase = body.position + side * chaseSide + Vector3.up * chaseHeight + away * chaseDistance;
                view.position = Vector3.Lerp(viewStart, chase, board) + Random.insideUnitSphere * shake;
                Vector3 focus = Vector3.Lerp(body.position, target, lookAtPrison);
                view.rotation = Quaternion.Slerp(viewStartRotation, Quaternion.LookRotation(focus - view.position), board);

                if (!exploded && elapsed >= explosionTime)
                {
                    exploded = true;
                    StartCoroutine(Explode());
                    StartCoroutine(Burn());
                }
                yield return null;
            }
        }

        private IEnumerator Explode()
        {
            var random = new System.Random(8);
            float nextFireball = 0f;
            int spawned = 0;
            float elapsed = 0f;
            while (elapsed < explosionSpread + 1.5f)
            {
                elapsed += Time.deltaTime;
                flash.alpha = Mathf.Clamp01(1f - elapsed / 1.2f);
                shake = shakeStrength * Mathf.Clamp01(1f - elapsed / (explosionSpread + 1.5f));

                while (spawned < fireballCount && elapsed >= nextFireball && fireballPrefab != null)
                {
                    Vector3 min = buildingBounds.min;
                    Vector3 size = buildingBounds.size;
                    var point = new Vector3(
                        min.x + size.x * (float)random.NextDouble(),
                        min.y + size.y * (0.3f + 0.7f * (float)random.NextDouble()),
                        min.z + size.z * (float)random.NextDouble());
                    Instantiate(fireballPrefab, point, Quaternion.identity);
                    SoundSystem.Play(spawned == 0 ? SoundCue.BigExplosion : SoundCue.Explosion, point);
                    spawned++;
                    nextFireball = explosionSpread * spawned / fireballCount;
                }
                yield return null;
            }
            shake = 0f;
        }

        /// <summary>Starts the fires one after another, so the blaze spreads across the building.</summary>
        private IEnumerator Burn()
        {
            var random = new System.Random(21);
            for (int i = 0; i < burnPoints; i++)
            {
                Vector3 point = BurnPoint(random, i);
                if (firePrefab != null)
                {
                    GameObject fire = Instantiate(firePrefab, point, Quaternion.identity);
                    // Only some fires roar, so the blaze is loud without stacking 14 identical loops.
                    if (i % 3 == 0)
                        fire.AddComponent<LoopingSound>().Configure(AudioConfig.Loop.Fire, 1f, 90f, false, 0f);
                }
                if (smokePrefab != null)
                    Instantiate(smokePrefab, point + Vector3.up, Quaternion.identity);
                yield return new WaitForSeconds(burnSpread / Mathf.Max(1, burnPoints));
            }
        }

        /// <summary>Even points are on the roof; odd points are on an outer wall, in the upper part of the building.</summary>
        private Vector3 BurnPoint(System.Random random, int index)
        {
            Vector3 min = buildingBounds.min;
            Vector3 max = buildingBounds.max;
            float u = (float)random.NextDouble();
            float v = (float)random.NextDouble();
            if (index % 2 == 0)
                return new Vector3(Mathf.Lerp(min.x + 3f, max.x - 3f, u), max.y + 0.2f, Mathf.Lerp(min.z + 3f, max.z - 3f, v));

            float y = Mathf.Lerp(min.y + buildingBounds.size.y * 0.45f, max.y - 1f, v);
            switch (random.Next(4))
            {
                case 0: return new Vector3(Mathf.Lerp(min.x, max.x, u), y, min.z - 0.5f);
                case 1: return new Vector3(Mathf.Lerp(min.x, max.x, u), y, max.z + 0.5f);
                case 2: return new Vector3(min.x - 0.5f, y, Mathf.Lerp(min.z, max.z, u));
                default: return new Vector3(max.x + 0.5f, y, Mathf.Lerp(min.z, max.z, u));
            }
        }

        private IEnumerator ShowScreen()
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float fade = Mathf.Clamp01(elapsed / fadeDuration);
                tint.alpha = fade;
                content.alpha = fade;
                yield return null;
            }

            content.interactable = true;
            content.blocksRaycasts = true;
            if (EventSystem.current != null && restartButton != null)
                EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
        }

        private static void Hide(CanvasGroup group)
        {
            if (group == null)
                return;
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
    }
}
