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
    /// Escape ending when the game state becomes Escaped. A short fade to black, then a cinematic with letterbox bars
    /// (the HUD, the player's gun and arms are hidden and the enemies stop shooting): the helicopter's rotors spin up
    /// and it lifts off, seen from the roof; the camera then follows it out to sea, looking back at the prison, which
    /// explodes (flash, shake, fire, smoke and sparks along the roof and walls) and keeps burning. Then the ESCAPED
    /// screen shows the time that was left, with Play Again, Main Menu and Quit, over the burning prison.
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
        [Tooltip("Not used since the particle explosions (ExplosionEffect); kept so Set Up Escape still fills it.")]
        [SerializeField] private Fireball fireballPrefab;
        [SerializeField] private GameObject firePrefab;
        [SerializeField] private GameObject smokePrefab;
        [Tooltip("The building's volume in world space; explosions go on its roof and walls and the camera looks at its centre.")]
        [SerializeField] private Bounds buildingBounds = new Bounds(new Vector3(42f, 16f, 30f), new Vector3(84f, 32f, 60f));

        [Header("Timing (seconds)")]
        [SerializeField, Min(0.1f)] private float blackoutDuration = 0.6f;
        [Tooltip("From the cut until the helicopter leaves the pad (the rotors spin up meanwhile).")]
        [SerializeField, Min(0.1f)] private float spinUpDuration = 1.6f;
        [SerializeField, Min(0.1f)] private float flightDuration = 7f;
        [Tooltip("When the camera starts to move from the roof to the chase position.")]
        [SerializeField, Min(0f)] private float chaseTime = 3.2f;
        [SerializeField, Min(0.1f)] private float chaseBlend = 2f;
        [SerializeField, Min(0f)] private float explosionTime = 6f;
        [SerializeField, Min(0f)] private float explosionSpread = 2.2f;
        [SerializeField, Min(1)] private int fireballCount = 9;
        [Tooltip("Fires with smoke that keep burning after the explosion, half on the roof and half on the outer walls.")]
        [SerializeField, Min(0)] private int burnPoints = 14;
        [SerializeField, Min(0f)] private float burnSpread = 2.5f;
        [SerializeField, Min(0f)] private float screenTime = 12.5f;
        [SerializeField, Min(0.1f)] private float fadeDuration = 1.5f;

        [Header("Flight (metres)")]
        [SerializeField, Min(0f)] private float climb = 18f;
        [SerializeField, Min(0f)] private float travel = 55f;
        [SerializeField, Min(0f)] private float shakeStrength = 0.35f;

        [Header("Cameras (metres from the helicopter)")]
        [Tooltip("Roof shot: how far to the side of the helipad and how high the camera stands.")]
        [SerializeField] private float roofSide = 13f;
        [SerializeField] private float roofHeight = 2.5f;
        [Tooltip("Sideways offset, so the helicopter sits at the side of the frame instead of hiding the prison.")]
        [SerializeField] private float chaseSide = 8f;
        [SerializeField] private float chaseHeight = 3f;
        [Tooltip("How far beyond the helicopter, away from the prison, the camera sits.")]
        [SerializeField] private float chaseDistance = 6f;
        [Tooltip("0 looks at the helicopter, 1 looks at the prison's centre.")]
        [SerializeField, Range(0f, 1f)] private float lookAtPrison = 0.75f;

        private const float LetterboxHeight = 0.11f;

        private float shake;
        private CanvasGroup blackout;
        private RectTransform[] letterbox;

        private void Awake()
        {
            Hide(flash);
            Hide(tint);
            Hide(content);
            AddMainMenuButton();
            BuildCinemaOverlay();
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
                timeLeftLabel.text = $"You made it off the island with {secondsLeft / 60:00}:{secondsLeft % 60:00} left on the clock.";

            // The player is on board: the enemies stop aiming at them.
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null && player.TryGetComponent(out Player.PlayerHealth health))
                health.OutOfReach = true;

            Camera view = Camera.main;
            Helicopter helicopter = Helicopter.Current;
            for (float t = 0f; t < blackoutDuration; t += Time.deltaTime)
            {
                blackout.alpha = t / blackoutDuration;
                yield return null;
            }
            blackout.alpha = 1f;

            HideGameplayView(view);
            SetLetterbox(1f);
            if (view != null && helicopter != null)
                yield return Fly(view.transform, helicopter);
            blackout.alpha = 0f;

            yield return ShowScreen();
        }

        /// <summary>Hides every other screen overlay (HUD, prompts, menus) and whatever hangs under the camera (arms, gun).</summary>
        private void HideGameplayView(Camera view)
        {
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (canvas.isRootCanvas && canvas.gameObject != gameObject)
                    canvas.enabled = false;
            }
            if (view == null)
                return;
            foreach (Transform child in view.transform)
                child.gameObject.SetActive(false);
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
            Quaternion flightRotation = Quaternion.LookRotation(away) * Quaternion.Euler(10f, 0f, 0f);
            Vector3 side = Vector3.Cross(Vector3.up, away).normalized;
            float idleRotor = helicopter.RotorSpeed;

            view.SetParent(null, true);
            // Roof shot: standing on the roof beside the helipad, a little towards the building, looking at the helicopter.
            Vector3 roofCamera = startPosition + side * roofSide - away * 4f + Vector3.up * roofHeight;

            bool exploded = false;
            float elapsed = 0f;
            while (elapsed < screenTime)
            {
                elapsed += Time.deltaTime;
                blackout.alpha = 1f - Mathf.Clamp01(elapsed / 0.9f);
                helicopter.SetRotorSpeed(Mathf.Lerp(idleRotor, 1f, Mathf.Clamp01(elapsed / spinUpDuration)));

                // A short hover straight up, then the nose dips and it speeds away from the prison.
                float flight = Mathf.Clamp01((elapsed - spinUpDuration) / flightDuration);
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(flight * 2.2f));
                float forward = Mathf.Clamp01((flight - 0.15f) / 0.85f);
                body.position = startPosition + Vector3.up * (climb * lift) + away * (travel * forward * forward);
                body.rotation = Quaternion.Slerp(startRotation, flightRotation, Mathf.SmoothStep(0f, 1f, forward * 1.5f));
                if (flight > 0f && flight < 0.12f)
                    body.position += Random.insideUnitSphere * 0.04f;

                Vector3 chase = body.position + side * chaseSide + Vector3.up * chaseHeight + away * chaseDistance;
                Vector3 chaseFocus = Vector3.Lerp(body.position, target, lookAtPrison);
                Vector3 roofFocus = body.position + Vector3.up * 1.5f;
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - chaseTime) / chaseBlend));
                view.position = Vector3.Lerp(roofCamera, chase, blend) + Random.insideUnitSphere * shake;
                Vector3 focus = Vector3.Lerp(roofFocus, chaseFocus, blend);
                view.rotation = Quaternion.LookRotation(focus - view.position);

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
            Material fire = ParticleMaterial(firePrefab);
            Material smoke = ParticleMaterial(smokePrefab);
            var random = new System.Random(8);
            Vector3 roofCentre = new Vector3(buildingBounds.center.x, buildingBounds.max.y, buildingBounds.center.z);
            float nextFireball = 0f;
            int spawned = 0;
            float elapsed = 0f;
            while (elapsed < explosionSpread + 1.5f)
            {
                elapsed += Time.deltaTime;
                flash.alpha = 0.85f * Mathf.Clamp01(1f - elapsed / 1.2f);
                shake = shakeStrength * Mathf.Clamp01(1f - elapsed / (explosionSpread + 1.5f));

                while (spawned < fireballCount && elapsed >= nextFireball)
                {
                    // The first and biggest blast is in the middle of the roof; the rest run along the roof and walls.
                    Vector3 point = spawned == 0 ? roofCentre : BurnPoint(random, spawned);
                    float scale = spawned == 0 ? 2.4f : 1f + 0.6f * (float)random.NextDouble();
                    ExplosionEffect.Spawn(point, fire, smoke, scale);
                    SoundSystem.Play(spawned == 0 ? SoundCue.BigExplosion : SoundCue.Explosion, point);
                    spawned++;
                    nextFireball = explosionSpread * spawned / fireballCount;
                }
                yield return null;
            }
            shake = 0f;
        }

        private static Material ParticleMaterial(GameObject prefab)
        {
            return prefab != null && prefab.TryGetComponent(out ParticleSystemRenderer particles) ? particles.sharedMaterial : null;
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

        /// <summary>Main Menu button between Play Again and Quit: a copy of the Quit button, which moves down one place.</summary>
        private void AddMainMenuButton()
        {
            if (quitButton == null || gameState == null)
                return;
            var quitRect = (RectTransform)quitButton.transform;
            Button menu = Instantiate(quitButton, quitButton.transform.parent);
            menu.name = "MainMenuButton";
            ((RectTransform)menu.transform).anchoredPosition = quitRect.anchoredPosition;
            quitRect.anchoredPosition -= new Vector2(0f, 110f);
            TMP_Text label = menu.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = "MAIN MENU";
            menu.onClick.AddListener(gameState.QuitToMenu);
        }

        /// <summary>The black fade and the two letterbox bars, made here so the canvas needs no new setup run.</summary>
        private void BuildCinemaOverlay()
        {
            letterbox = new[] { NewBar("LetterboxTop", 1f), NewBar("LetterboxBottom", 0f) };
            var blackObject = new GameObject("Blackout", typeof(RectTransform), typeof(Image));
            blackObject.transform.SetParent(transform, false);
            var blackRect = (RectTransform)blackObject.transform;
            blackRect.anchorMin = Vector2.zero;
            blackRect.anchorMax = Vector2.one;
            blackRect.offsetMin = blackRect.offsetMax = Vector2.zero;
            var image = blackObject.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            blackout = blackObject.AddComponent<CanvasGroup>();
            Hide(blackout);
            // The end screen's text and buttons stay above the bars.
            if (content != null)
                content.transform.SetAsLastSibling();
            if (flash != null)
                flash.transform.SetAsLastSibling();
            blackObject.transform.SetAsLastSibling();
            SetLetterbox(0f);
        }

        private RectTransform NewBar(string barName, float edge)
        {
            var bar = new GameObject(barName, typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(transform, false);
            var rect = (RectTransform)bar.transform;
            rect.anchorMin = new Vector2(0f, edge);
            rect.anchorMax = new Vector2(1f, edge);
            rect.pivot = new Vector2(0.5f, edge);
            rect.anchoredPosition = Vector2.zero;
            var image = bar.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            return rect;
        }

        private void SetLetterbox(float amount)
        {
            if (letterbox == null)
                return;
            var canvasRect = (RectTransform)transform;
            float height = canvasRect.rect.height * LetterboxHeight * amount;
            foreach (RectTransform bar in letterbox)
                bar.sizeDelta = new Vector2(0f, height);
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
