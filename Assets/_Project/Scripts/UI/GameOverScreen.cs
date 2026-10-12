using System.Collections;
using BreakOut08.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace BreakOut08.UI
{
    /// <summary>
    /// Game Over sequence when the game state becomes Failed: a white detonation flash and camera shake, then the
    /// screen fades to dark desaturated red (a dedicated post-processing volume blends in), then the title and the
    /// Restart / Quit buttons fade in. Runs on unscaled time because the world is frozen.
    /// </summary>
    public class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private GameStateController gameState;
        [SerializeField] private CanvasGroup flash;
        [SerializeField] private CanvasGroup tint;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private Volume gameOverVolume;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        [Tooltip("Shaken during the detonation; usually the player's camera.")]
        [SerializeField] private Transform shakeTarget;

        [Header("Timing (seconds, real time)")]
        [SerializeField, Min(0f)] private float flashFadeDuration = 1.4f;
        [SerializeField, Min(0f)] private float shakeDuration = 0.9f;
        [SerializeField, Min(0f)] private float shakeStrength = 0.12f;
        [SerializeField, Min(0.01f)] private float volumeFadeDuration = 2.5f;
        [SerializeField, Min(0f)] private float contentDelay = 1.6f;
        [SerializeField, Min(0.01f)] private float contentFadeDuration = 1.2f;

        private void Awake()
        {
            Hide(flash);
            Hide(tint);
            Hide(content);
            if (gameOverVolume != null)
                gameOverVolume.weight = 0f;
            if (restartButton != null && gameState != null)
                restartButton.onClick.AddListener(gameState.Restart);
            if (quitButton != null && gameState != null)
                quitButton.onClick.AddListener(gameState.Quit);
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
            if (state == GameState.Failed)
                StartCoroutine(PlaySequence());
        }

        private IEnumerator PlaySequence()
        {
            Vector3 restPosition = shakeTarget != null ? shakeTarget.localPosition : Vector3.zero;
            flash.alpha = 1f;

            float elapsed = 0f;
            float total = Mathf.Max(flashFadeDuration, shakeDuration, volumeFadeDuration);
            while (elapsed < total)
            {
                elapsed += Time.unscaledDeltaTime;

                flash.alpha = 1f - Mathf.Clamp01(elapsed / Mathf.Max(flashFadeDuration, 0.01f));
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / volumeFadeDuration));
                tint.alpha = fade;
                if (gameOverVolume != null)
                    gameOverVolume.weight = fade;

                if (shakeTarget != null)
                {
                    float strength = shakeStrength * (1f - Mathf.Clamp01(elapsed / Mathf.Max(shakeDuration, 0.01f)));
                    shakeTarget.localPosition = restPosition + Random.insideUnitSphere * strength;
                }

                if (elapsed >= contentDelay)
                    content.alpha = Mathf.Clamp01((elapsed - contentDelay) / contentFadeDuration);
                yield return null;
            }

            if (shakeTarget != null)
                shakeTarget.localPosition = restPosition;

            while (content.alpha < 1f)
            {
                content.alpha = Mathf.Min(1f, content.alpha + Time.unscaledDeltaTime / contentFadeDuration);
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
