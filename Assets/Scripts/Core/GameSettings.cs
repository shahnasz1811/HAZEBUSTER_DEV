using UnityEngine;

namespace HazeBuster.Core
{
    /// <summary>
    /// The options from the main menu's Options screen. They belong to the player, not to a save slot, so all
    /// three saves share them. They are stored in PlayerPrefs and applied as soon as the game starts, so they
    /// already work in the very first scene.
    ///
    ///  - Master volume: the overall volume of everything (AudioListener).
    ///  - Sound effects volume: the volume of SoundManager's effects.
    ///  - Fullscreen: only applied once the player has changed it, so a build keeps its own window setting until then.
    ///  - Screen shake: turns the camera shake of hits, explosions and the boss off.
    /// </summary>
    public static class GameSettings
    {
        private const string KeyMaster = "HB_Opt_Master";
        private const string KeySfx = "HB_Opt_Sfx";
        private const string KeyFullscreen = "HB_Opt_Fullscreen";
        private const string KeyShake = "HB_Opt_Shake";

        public static float MasterVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMaster, 1f)); }
            set
            {
                PlayerPrefs.SetFloat(KeyMaster, Mathf.Clamp01(value));
                AudioListener.volume = MasterVolume;
            }
        }

        public static float SfxVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfx, 1f)); }
            set { PlayerPrefs.SetFloat(KeySfx, Mathf.Clamp01(value)); }
        }

        public static bool Fullscreen
        {
            get
            {
                if (PlayerPrefs.HasKey(KeyFullscreen)) return PlayerPrefs.GetInt(KeyFullscreen, 1) == 1;
                return Screen.fullScreen;
            }
            set
            {
                PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0);
                ApplyFullscreen();
            }
        }

        public static bool ScreenShake
        {
            get { return PlayerPrefs.GetInt(KeyShake, 1) == 1; }
            set { PlayerPrefs.SetInt(KeyShake, value ? 1 : 0); }
        }

        /// <summary>Writes the options to disk. The Options screen calls this when it closes.</summary>
        public static void Save()
        {
            PlayerPrefs.Save();
        }

        /// <summary>Puts the saved options into effect.</summary>
        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            if (PlayerPrefs.HasKey(KeyFullscreen))
            {
                ApplyFullscreen();
            }
        }

        private static void ApplyFullscreen()
        {
            bool full = PlayerPrefs.GetInt(KeyFullscreen, 1) == 1;
            Screen.fullScreenMode = full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            Apply();
        }
    }
}
