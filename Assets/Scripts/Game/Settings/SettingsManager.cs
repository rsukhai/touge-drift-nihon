using UnityEngine;
using TougeDrift.Audio;

namespace TougeDrift.Settings
{
    /// <summary>Loads / saves GameSettings (PlayerPrefs JSON) and applies audio volumes and the quality level.</summary>
    public static class SettingsManager
    {
        /// <summary>PlayerPrefs key; test runs use their own so they never overwrite the player's settings.</summary>
        static string Key { get { return TougeDrift.Core.GameManager.IsTestRun ? "touge2d_settings_tests" : "touge2d_settings_v1"; } }
        static GameSettings current;

        internal static void ResetStatics() { current = null; }

        public static GameSettings Current { get { if (current == null) Load(); return current; } }
        /// <summary>The profile of the chosen difficulty (normal = no change).</summary>
        public static TougeDrift.Core.DifficultyProfile Profile { get { return TougeDrift.Core.Difficulty.For(Current.difficulty); } }

        public static void Load()
        {
            current = new GameSettings();
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, current);
            }
            catch (System.Exception e) { Debug.LogWarning("Settings: could not read saved settings: " + e.Message); }
            ApplyAudio();
        }

        public static void Save()
        {
            try { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current)); PlayerPrefs.Save(); }
            catch (System.Exception e) { Debug.LogWarning("Settings: could not save: " + e.Message); }
        }

        public static void ApplyAudio()
        {
            var s = Current;
            GameAudio.Master = s.masterVolume; GameAudio.Engine = s.engineVolume; GameAudio.Sfx = s.sfxVolume; GameAudio.Music = s.musicVolume;
            bool mute = TougeDrift.Core.GameManager.IsTestRun;   // test runs are silent (they ran in the background on the player's Mac)
            AudioListener.volume = mute ? 0f : 1f; AudioListener.pause = mute;
        }

        /// <summary>Mutes every test run (batch -runTests or the PlayMode test fixture) before the first scene plays anything.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void MuteTestRuns() { if (TougeDrift.Core.GameManager.IsTestRun) { AudioListener.volume = 0f; AudioListener.pause = true; } }

        /// <summary>0 low (no particles/rain), 1 medium, 2 high.</summary>
        public static void ApplyQuality()
        {
            QualitySettings.vSyncCount = Current.quality >= 1 ? 1 : 0;
            Application.targetFrameRate = Current.quality >= 1 ? -1 : 60;
        }
    }
}
