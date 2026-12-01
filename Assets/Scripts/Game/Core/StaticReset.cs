using UnityEngine;

namespace TougeDrift.Core
{
    /// <summary>
    /// Static state survives between Play sessions when Enter Play Mode Options has "Reload Domain" off. This resets every static of the game
    /// before each play session (SubsystemRegistration runs before any scene loads), so input maps, singletons and caches are rebuilt.
    /// </summary>
    public static class StaticReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Run()
        {
            Time.timeScale = 1f;
            Settings.PlayerControls.ResetStatics(); Settings.SettingsManager.ResetStatics();
            GameManager.ResetStatics(); DebugUnlock.ResetStatics();
            FX.SpritePool.ResetStatics(); FX.FxAssets.ResetStatics(); UI.UIAssets.ResetStatics(); UI.PixelText.ResetStatics();
            Audio.Sfx.ResetStatics(); Tracks.TrackCone2D.ResetStatics(); Race.RaceSession.ResetStatics();
        }

        /// <summary>Same reset, callable from tests to simulate a fresh play session inside one domain.</summary>
        public static void RunForTests() { Run(); }
    }
}
