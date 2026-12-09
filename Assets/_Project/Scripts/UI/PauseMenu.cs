using BreakOut08.Core;
using BreakOut08.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BreakOut08.UI
{
    /// <summary>
    /// Esc pauses the game (Time.timeScale = 0 through the GameStateController, which also freezes the countdown and
    /// switches the player's controls off) and shows Resume, Restart, Settings, Main Menu and Quit. Esc again resumes,
    /// or closes the settings panel. No pausing while the player is down, after Game Over or during the escape.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameStateController gameState;
        [SerializeField] private GameObject panel;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private Button resume;
        [SerializeField] private Button restart;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenu;
        [SerializeField] private Button quit;

        private PlayerHealth playerHealth;

        private void Awake()
        {
            panel.SetActive(false);
            settings.gameObject.SetActive(false);
            resume.onClick.AddListener(Resume);
            restart.onClick.AddListener(() => gameState.Restart());
            settingsButton.onClick.AddListener(OpenSettings);
            mainMenu.onClick.AddListener(() => gameState.QuitToMenu());
            quit.onClick.AddListener(() => gameState.Quit());
            settings.Closed += () => { if (gameState.State == GameState.Paused) ShowPanel(); };
        }

        private void Start()
        {
            playerHealth = FindAnyObjectByType<PlayerHealth>();
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
                return;
            if (settings.IsOpen)
                settings.Hide();
            else if (gameState.State == GameState.Paused)
                Resume();
            else if (CanPause())
                Pause();
        }

        private bool CanPause()
        {
            return gameState.State == GameState.Playing && (playerHealth == null || !playerHealth.IsDead);
        }

        private void Pause()
        {
            gameState.SetPaused(true);
            ShowPanel();
        }

        private void Resume()
        {
            panel.SetActive(false);
            if (settings.IsOpen)
                settings.gameObject.SetActive(false);
            gameState.SetPaused(false);
        }

        private void OpenSettings()
        {
            panel.SetActive(false);
            settings.Show();
        }

        private void ShowPanel()
        {
            panel.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resume.gameObject);
        }
    }
}
