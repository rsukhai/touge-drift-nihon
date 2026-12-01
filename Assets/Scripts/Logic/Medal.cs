using System;

namespace TougeDrift.Core
{
    // Pure logic (no UnityEngine): adopted from docs/03_qa/cases/unit_tests_proposed/QaReference.cs.
    public enum Medal { None = 0, Bronze = 1, Silver = 2, Gold = 3 }

    public enum BossOutcome { Loss = 0, SuddenDeath = 1, Bronze = 2, Silver = 3, Gold = 4 }

    /// <summary>race_01: "chain with M &gt;= 4.0" is an achievement (REP +20), not a medal condition.</summary>
    public static class Achievements
    {
        public const float ChainMultiplierThreshold = 4.0f;
        public const int ChainMultiplierRep = 20;
        public static bool ChainMultiplier(float maxChainMultiplier) { return maxChainMultiplier >= ChainMultiplierThreshold; }
    }

    /// <summary>Per-car score handicap (drift_model.md).</summary>
    public static class CarHandicaps
    {
        public static float Get(string carId)
        {
            switch (carId)
            {
                case "car_ae86": return 1.10f;
                case "car_180sx": return 1.05f;
                case "car_s15": return 1.00f;
                case "car_fd3s": return 0.95f;
                case "car_a80": return 0.92f;
                default: throw new ArgumentException("Unknown car id: " + carId, "carId");
            }
        }
    }
}
