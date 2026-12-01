using System;

namespace TougeDrift.Core
{
    // Pure logic (no UnityEngine): adopted from docs/03_qa/cases/unit_tests_proposed/QaReference.cs.
    /// <summary>Pure drift formulas (drift_model.md): pts/s = 100 * A(beta) * S(v) * Zone * Handicap * M.</summary>
    public static class DriftMath
    {
        public const float BasePointsPerSecond = 100f;
        public const float MinAngleDeg = 15f;
        public const float MinSpeedKmh = 40f;

        private static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

        /// <summary>A(beta): <15:0 | 15..30: 0.4..1.0 | 30..50: 1.0..1.3 | 50..65: 1.3..1.0 | >65: 0.5.</summary>
        public static float AngleFactor(float betaDeg)
        {
            float b = Math.Abs(betaDeg);
            if (float.IsNaN(b) || b < 15f) return 0f;
            if (b <= 30f) return Lerp(0.4f, 1.0f, (b - 15f) / 15f);
            if (b <= 50f) return Lerp(1.0f, 1.3f, (b - 30f) / 20f);
            if (b <= 65f) return Lerp(1.3f, 1.0f, (b - 50f) / 15f);
            return 0.5f;
        }

        /// <summary>S(v) = clamp(v / 80, 0.5, 2.0).</summary>
        public static float SpeedFactor(float speedKmh)
        {
            float s = speedKmh / 80f;
            if (s < 0.5f) return 0.5f;
            if (s > 2.0f) return 2.0f;
            return s;
        }

        public static float PointsPerSecond(float betaDeg, float speedKmh, float zone, float handicap, float multiplier)
        {
            return BasePointsPerSecond * AngleFactor(betaDeg) * SpeedFactor(speedKmh) * zone * handicap * multiplier;
        }

        /// <summary>Drift is counted only when beta >= 15 deg and speed >= 40 km/h (inclusive thresholds).</summary>
        public static bool IsDriftCondition(float betaDeg, float speedKmh)
        {
            return Math.Abs(betaDeg) >= MinAngleDeg && speedKmh >= MinSpeedKmh;
        }
    }
}
