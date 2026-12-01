using UnityEngine;
using UnityEngine.SceneManagement;

namespace TougeDrift.Core
{
    /// <summary>Scene names and loading helpers. Scenes must be added to Build Settings.</summary>
    public static class SceneLoader
    {
        public const string MainMenu = "MainMenu", Garage = "Garage", Race = "Race", Settings = "Settings";

        public static void Load(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public static AsyncOperation LoadAsync(string sceneName)
        {
            Time.timeScale = 1f;
            return SceneManager.LoadSceneAsync(sceneName);
        }

        public static void ReloadCurrent() => Load(SceneManager.GetActiveScene().name);
    }
}
