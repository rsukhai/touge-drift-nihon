using UnityEngine;

namespace TougeDrift.AI
{
    /// <summary>Speed-scale rules: rubber-banding and tandem lead/chase gap keeping.</summary>
    public static class RivalPacing
    {
        /// <param name="gapM">Player progress minus AI progress (positive = AI is behind).</param>
        public static float RubberBand(float gapM, float boostMax, float slowMax, float distM)
        {
            float t = Mathf.Clamp(gapM / Mathf.Max(1f, distM), -1f, 1f);
            return t >= 0f ? 1f + t * boostMax : 1f + t * slowMax;
        }

        /// <summary>
        /// Lead: wait for the player when too far ahead, push when the player is on the bumper.
        /// Chase: stay at the target gap behind the player (close up when too far, back off when too near).
        /// </summary>
        public static float Tandem(TandemRole role, float gapM, float targetGapM)
        {
            if (role == TandemRole.Off) return 1f;
            float separation = Mathf.Abs(gapM);
            float err = Mathf.Clamp((separation - targetGapM) / Mathf.Max(1f, targetGapM), -1f, 1f);
            const float k = 0.15f;
            return role == TandemRole.Lead ? 1f - k * err : 1f + k * err;
        }
    }
}
