using System;
using System.Collections.Generic;

namespace TougeDrift.Core
{
    /// <summary>Pure bonus rules from the design: economy.md / progression.md and the race_0N documents.</summary>
    public static class RewardRules
    {
        public const int RivalFirstWinMoney = 5000, RivalFirstWinRep = 40;
        public const int BossFirstWinMoney = 20000, BossFirstWinRep = 200;
        public const int CleanLapMoney = 2000;
        public const float StyleBonusFraction = 0.05f;         // race_03: yen = bank * 0.05

        /// <summary>race_03 style bonus: 5% of the drift bank in yen.</summary>
        public static int StyleBonus(float bank) { return bank <= 0f ? 0 : (int)Math.Round(bank * StyleBonusFraction); }

        /// <summary>race_04 clean lap bonus: yen per lap without contacts.</summary>
        public static int CleanLapBonus(int cleanLaps) { return Math.Max(0, cleanLaps) * CleanLapMoney; }

        /// <summary>Sum of the scored laps (the first warmupLaps are not counted) plus contact penalties (seconds).</summary>
        public static float ScoredTime(IReadOnlyList<float> lapTimes, int warmupLaps, float penaltySeconds)
        {
            float sum = 0f;
            for (int i = Math.Max(0, warmupLaps); i < lapTimes.Count; i++) sum += lapTimes[i];
            return sum + Math.Max(0f, penaltySeconds);
        }

        /// <summary>Best of the scored laps (0 if none).</summary>
        public static float BestScoredLap(IReadOnlyList<float> lapTimes, int warmupLaps)
        {
            float best = 0f;
            for (int i = Math.Max(0, warmupLaps); i < lapTimes.Count; i++)
                if (best <= 0f || lapTimes[i] < best) best = lapTimes[i];
            return best;
        }

        /// <summary>Round score after cone penalties (race_02: -100 per cone), never negative.</summary>
        public static float RoundScore(float banked, int cones)
        {
            return Math.Max(0f, banked - 100f * Math.Max(0, cones));
        }

        /// <summary>Time-attack rival ghost: how far ahead (negative) or behind (positive) the player is at a lap fraction.</summary>
        public static float GhostDelta(float lapTime, float lapFraction, float ghostLapSeconds)
        {
            return lapTime - lapFraction * ghostLapSeconds;
        }
    }
}
