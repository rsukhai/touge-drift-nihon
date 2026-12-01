namespace TougeDrift.Audio
{
    /// <summary>Global volume levels (0..1) set from Settings.</summary>
    public static class GameAudio
    {
        public static float Master = 1f, Engine = 0.8f, Sfx = 0.8f, Music = 0.6f;
        /// <summary>Test runs make no sound at all (they run in the background on the player's Mac): every source checks this.</summary>
        public static bool Silent { get { return TougeDrift.Core.GameManager.IsTestRun; } }
    }
}
