using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests
{
    /// <summary>
    /// Before any PlayMode test (also from the editor's Test Runner window): the GameManager and the settings use test files, so
    /// ResetSaveForTests() and settings changes never touch the player's touge_save.json / PlayerPrefs settings. (Until 2026-11-29
    /// every test run reset the real career save.)
    /// </summary>
    [SetUpFixture]
    public class TestRunIsolation
    {
        [OneTimeSetUp]
        public void UseTestSaves()
        {
            GameManager.IsTestRun = true; UnityEngine.AudioListener.volume = 0f; UnityEngine.AudioListener.pause = true;   // silent: no music / engine / effects from tests
            if (GameManager.Instance != null) UnityEngine.Object.DestroyImmediate(GameManager.Instance.gameObject);   // recreated on the test save by Ensure()
        }
    }
}
