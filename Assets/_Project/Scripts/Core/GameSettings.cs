using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// The player's settings (mouse sensitivity, volume, graphics quality, fullscreen), saved in PlayerPrefs so they
    /// survive restarts. Read by the movement and sound code; changed by the settings panel in the main and pause menus.
    /// </summary>
    public static class GameSettings
    {
        private const string SensitivityKey = "settings.sensitivity";
        private const string VolumeKey = "settings.volume";
        private const string QualityKey = "settings.quality";
        private const string FullscreenKey = "settings.fullscreen";

        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        /// <summary>Multiplies the mouse sensitivity from PlayerMovementConfig (1 = as designed).</summary>
        public static float MouseSensitivity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);
            set
            {
                PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, MinSensitivity, MaxSensitivity));
                PlayerPrefs.Save();
            }
        }

        /// <summary>Overall volume, 0 to 1 (multiplies the mix in AudioConfig).</summary>
        public static float MasterVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                AudioListener.volume = Mathf.Clamp01(value);
            }
        }

        /// <summary>Index into QualitySettings.names.</summary>
        public static int Quality
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
            set
            {
                int level = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
                PlayerPrefs.SetInt(QualityKey, level);
                PlayerPrefs.Save();
                QualitySettings.SetQualityLevel(level, true);
            }
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Screen.fullScreen = value;
            }
        }

        /// <summary>Applies the saved quality and fullscreen choice when the game starts.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySaved()
        {
            if (PlayerPrefs.HasKey(QualityKey))
                QualitySettings.SetQualityLevel(Quality, true);
            if (PlayerPrefs.HasKey(FullscreenKey) && !Application.isEditor)
                Screen.fullScreen = Fullscreen;
            AudioListener.volume = MasterVolume;
        }
    }
}
