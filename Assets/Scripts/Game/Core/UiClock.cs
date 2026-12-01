using UnityEngine;

namespace TougeDrift.Core
{
    /// <summary>
    /// Clock for UI timers and decorative animation: ignores Time.timeScale (pause, dialogue), like Time.unscaled*, but when frames
    /// are captured at a fixed step (Time.captureDeltaTime &gt; 0: video recording) it advances one capture step per frame, so text
    /// stays on screen for its real duration in the recording. In normal play it is exactly Time.unscaledTime / unscaledDeltaTime.
    /// </summary>
    public static class UiClock
    {
        public static bool Capturing { get { return Time.captureDeltaTime > 0f; } }
        public static float Delta { get { return Capturing ? Time.captureDeltaTime : Time.unscaledDeltaTime; } }
        public static float Now { get { return Capturing ? Time.frameCount * Time.captureDeltaTime : Time.unscaledTime; } }
    }
}
