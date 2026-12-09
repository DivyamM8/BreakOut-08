using BreakOut08.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BreakOut08.UI
{
    /// <summary>
    /// The title screen (MainMenu scene): Play loads the game scene, plus How to Play, Settings, Credits and Quit.
    /// Esc goes back from any sub-panel.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string gameScene = "Main";
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject howToPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private Button play;
        [SerializeField] private Button howTo;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button credits;
        [SerializeField] private Button quit;
        [SerializeField] private Button howToBack;
        [SerializeField] private Button creditsBack;
        [SerializeField] private TMP_Text loading;

        private bool starting;

        private void Awake()
        {
            play.onClick.AddListener(Play);
            howTo.onClick.AddListener(() => Open(howToPanel));
            settingsButton.onClick.AddListener(() => { mainPanel.SetActive(false); settings.Show(); });
            credits.onClick.AddListener(() => Open(creditsPanel));
            quit.onClick.AddListener(Quit);
            howToBack.onClick.AddListener(Back);
            creditsBack.onClick.AddListener(Back);
            settings.Closed += Back;
        }

        private void Start()
        {
            // Coming back from the game: unfreeze and free the cursor.
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AudioListener.volume = GameSettings.MasterVolume;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            loading.gameObject.SetActive(false);
            howToPanel.SetActive(false);
            creditsPanel.SetActive(false);
            settings.gameObject.SetActive(false);
            mainPanel.SetActive(true);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !mainPanel.activeSelf)
            {
                if (settings.IsOpen)
                    settings.Hide();
                else
                    Back();
            }
        }

        private void Open(GameObject subPanel)
        {
            mainPanel.SetActive(false);
            subPanel.SetActive(true);
        }

        private void Back()
        {
            howToPanel.SetActive(false);
            creditsPanel.SetActive(false);
            if (settings.IsOpen)
                settings.gameObject.SetActive(false);
            mainPanel.SetActive(true);
        }

        private void Play()
        {
            if (starting)
                return;
            starting = true;
            mainPanel.SetActive(false);
            loading.gameObject.SetActive(true);
            SceneManager.LoadSceneAsync(gameScene);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
