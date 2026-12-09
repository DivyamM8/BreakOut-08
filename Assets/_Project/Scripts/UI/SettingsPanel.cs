using System;
using BreakOut08.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BreakOut08.UI
{
    /// <summary>
    /// The settings panel used by both the main menu and the pause menu: mouse sensitivity and volume sliders, a
    /// graphics quality button (cycles through the quality levels) and a fullscreen button. Changes apply and save at once.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider sensitivity;
        [SerializeField] private TMP_Text sensitivityValue;
        [SerializeField] private Slider volume;
        [SerializeField] private TMP_Text volumeValue;
        [SerializeField] private Button quality;
        [SerializeField] private TMP_Text qualityLabel;
        [SerializeField] private Button fullscreen;
        [SerializeField] private TMP_Text fullscreenLabel;
        [SerializeField] private Button back;

        /// <summary>Raised when the panel is closed with Back (or Hide).</summary>
        public event Action Closed;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            sensitivity.minValue = GameSettings.MinSensitivity;
            sensitivity.maxValue = GameSettings.MaxSensitivity;
            volume.minValue = 0f;
            volume.maxValue = 1f;
            sensitivity.onValueChanged.AddListener(value => { GameSettings.MouseSensitivity = value; Refresh(); });
            volume.onValueChanged.AddListener(value => { GameSettings.MasterVolume = value; Refresh(); });
            quality.onClick.AddListener(() => { GameSettings.Quality = (GameSettings.Quality + 1) % QualitySettings.names.Length; Refresh(); });
            fullscreen.onClick.AddListener(() => { GameSettings.Fullscreen = !GameSettings.Fullscreen; Refresh(); });
            back.onClick.AddListener(Hide);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            sensitivity.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            volume.SetValueWithoutNotify(GameSettings.MasterVolume);
            Refresh();
        }

        public void Hide()
        {
            if (!gameObject.activeSelf)
                return;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private void Refresh()
        {
            sensitivityValue.text = GameSettings.MouseSensitivity.ToString("0.0") + "x";
            volumeValue.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%";
            qualityLabel.text = "GRAPHICS: " + QualitySettings.names[GameSettings.Quality].ToUpperInvariant();
            fullscreenLabel.text = "FULLSCREEN: " + (GameSettings.Fullscreen ? "ON" : "OFF");
        }
    }
}
