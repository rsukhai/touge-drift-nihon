using System;

namespace TougeDrift.Core
{
    // Pure logic (no UnityEngine): adopted from docs/03_qa/cases/unit_tests_proposed/QaReference.cs.
    /// <summary>Medal rules from tracks/race_0N_*.md and difficulty.md.</summary>
    public static class MedalEvaluator
    {
        /// <summary>Generic score thresholds: value >= threshold (inclusive).</summary>
        public static Medal ByScore(float score, float bronze, float silver, float gold)
        {
            if (float.IsNaN(score)) return Medal.None;
            if (score >= gold) return Medal.Gold;
            if (score >= silver) return Medal.Silver;
            if (score >= bronze) return Medal.Bronze;
            return Medal.None;
        }

        /// <summary>Time attack (race_04): seconds <= threshold (inclusive); invalid (NaN or <= 0) time gives None.</summary>
        public static Medal ByTime(float seconds, float bronze, float silver, float gold)
        {
            if (float.IsNaN(seconds) || seconds <= 0f) return Medal.None;
            if (seconds <= gold) return Medal.Gold;
            if (seconds <= silver) return Medal.Silver;
            if (seconds <= bronze) return Medal.Bronze;
            return Medal.None;
        }

        /// <summary>Sprint (race_03): 1st gold, 2nd silver, 3rd bronze, otherwise none.</summary>
        public static Medal ByPosition(int position)
        {
            switch (position)
            {
                case 1: return Medal.Gold;
                case 2: return Medal.Silver;
                case 3: return Medal.Bronze;
                default: return Medal.None;
            }
        }

        /// <summary>race_01: medal is a pure function of (bank, finished). Not finished -> None. The "chain M &gt;= 4.0" is NOT a medal condition.</summary>
        public static Medal ByBank(float bank, bool finished, float bronze, float silver, float gold)
        {
            if (!finished) return Medal.None;
            return ByScore(bank, bronze, silver, gold);
        }

        /// <summary>race_02: sum of 3 round banks; needs roundsCompleted == 3; gold additionally needs max(round) &gt;= goldMinRound.</summary>
        public static Medal ByRounds(float[] roundScores, int roundsCompleted, float bronze, float silver, float gold, float goldMinRound)
        {
            if (roundScores == null || roundScores.Length != 3) throw new ArgumentException("roundScores must have 3 items", "roundScores");
            if (roundsCompleted != 3) return Medal.None;
            float sum = roundScores[0] + roundScores[1] + roundScores[2];
            float max = Math.Max(roundScores[0], Math.Max(roundScores[1], roundScores[2]));
            if (sum >= gold && max >= goldMinRound) return Medal.Gold;
            if (sum >= silver) return Medal.Silver;
            if (sum >= bronze) return Medal.Bronze;
            return Medal.None;
        }

        /// <summary>race_05 (diff = player - shiro): diff &lt;= -5 Loss | -4..4 SuddenDeath | 5..11 Bronze | 12..21 Silver | &gt;= 22 Gold.</summary>
        public static BossOutcome ByBossDiff(int diff)
        {
            if (diff <= -5) return BossOutcome.Loss;
            if (diff <= 4) return BossOutcome.SuddenDeath;
            if (diff <= 11) return BossOutcome.Bronze;
            if (diff <= 21) return BossOutcome.Silver;
            return BossOutcome.Gold;
        }

        /// <summary>Sudden Death (1.2 km): higher round score wins; a tie goes to Shiro. Win = Bronze, loss = Loss.</summary>
        public static BossOutcome ResolveSuddenDeath(float playerRoundScore, float shiroRoundScore)
        {
            return playerRoundScore > shiroRoundScore ? BossOutcome.Bronze : BossOutcome.Loss;
        }

        /// <summary>Medal for a resolved boss outcome (Loss / SuddenDeath have no medal yet).</summary>
        public static Medal ToMedal(BossOutcome o)
        {
            switch (o)
            {
                case BossOutcome.Bronze: return Medal.Bronze;
                case BossOutcome.Silver: return Medal.Silver;
                case BossOutcome.Gold: return Medal.Gold;
                default: return Medal.None;
            }
        }

        /// <summary>difficulty.md: score target * mul; time target / mul.</summary>
        public static float ScaleScoreThreshold(float threshold, float medalThresholdMul)
        {
            if (medalThresholdMul <= 0f) throw new ArgumentOutOfRangeException("medalThresholdMul");
            return threshold * medalThresholdMul;
        }

        public static float ScaleTimeThreshold(float threshold, float medalThresholdMul)
        {
            if (medalThresholdMul <= 0f) throw new ArgumentOutOfRangeException("medalThresholdMul");
            return threshold / medalThresholdMul;
        }
    }
}
