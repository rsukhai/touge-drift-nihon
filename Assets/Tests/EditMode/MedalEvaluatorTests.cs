// PROPOSAL (not compiled/run). Thresholds come from docs/01_design/tracks/race_0N_*.md and gdd/difficulty.md.
// Related manual cases: TC-RACE-30..38.
// Updated rules: race_01 medal = f(bank, finished) only (chain M>=4.0 is a separate achievement, REP +20);
// race_02 medal = f(roundScores[3], roundsCompleted), gold = sum>=55000 AND max(round)>=22000;
// race_05: diff = player - shiro, Sudden Death for |diff|<=4 (tie goes to Shiro; win = Bronze).
using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests.EditMode
{
    [TestFixture]
    public class MedalEvaluatorTests
    {
        // ---- Score events: race_01 (10000 / 24000 / 42000) ----
        [TestCase(0f, Medal.None)]
        [TestCase(9999f, Medal.None)]
        [TestCase(10000f, Medal.Bronze)]
        [TestCase(23999f, Medal.Bronze)]
        [TestCase(24000f, Medal.Silver)]
        [TestCase(41999f, Medal.Silver)]
        [TestCase(42000f, Medal.Gold)]
        [TestCase(1000000f, Medal.Gold)]
        [TestCase(-5f, Medal.None)]
        public void ByScore_Race01(float score, Medal expected)
        {
            Assert.AreEqual(expected, MedalEvaluator.ByScore(score, 10000f, 24000f, 42000f));
        }

        // ---- Score events: race_02 (15000 / 32000 / 55000) ----
        [Test]
        public void ByRounds_SumThresholds()
        {
            Assert.AreEqual(Medal.None, MedalEvaluator.ByRounds(new[] { 5000f, 5000f, 4999f }, 3, 15000f, 32000f, 55000f, 22000f));
            Assert.AreEqual(Medal.Bronze, MedalEvaluator.ByRounds(new[] { 5000f, 5000f, 5000f }, 3, 15000f, 32000f, 55000f, 22000f));
            Assert.AreEqual(Medal.Bronze, MedalEvaluator.ByRounds(new[] { 10000f, 10000f, 11999f }, 3, 15000f, 32000f, 55000f, 22000f));
            Assert.AreEqual(Medal.Silver, MedalEvaluator.ByRounds(new[] { 10000f, 10000f, 12000f }, 3, 15000f, 32000f, 55000f, 22000f));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void ByRounds_NotAllRoundsCompleted_IsNone(int completed)
        {
            Assert.AreEqual(Medal.None, MedalEvaluator.ByRounds(new[] { 30000f, 30000f, 0f }, completed, 15000f, 32000f, 55000f, 22000f));
        }

        [Test]
        public void ByRounds_InvalidInput_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => MedalEvaluator.ByRounds(null, 3, 1f, 2f, 3f, 1f));
            Assert.Throws<System.ArgumentException>(() => MedalEvaluator.ByRounds(new[] { 1f, 2f }, 3, 1f, 2f, 3f, 1f));
        }

        // ---- race_05: diff = player - shiro ----
        [TestCase(-100, BossOutcome.Loss)]
        [TestCase(-5, BossOutcome.Loss)]
        [TestCase(-4, BossOutcome.SuddenDeath)]
        [TestCase(0, BossOutcome.SuddenDeath)]
        [TestCase(4, BossOutcome.SuddenDeath)]
        [TestCase(5, BossOutcome.Bronze)]
        [TestCase(11, BossOutcome.Bronze)]
        [TestCase(12, BossOutcome.Silver)]
        [TestCase(21, BossOutcome.Silver)]
        [TestCase(22, BossOutcome.Gold)]
        [TestCase(100, BossOutcome.Gold)]
        public void ByBossDiff_Race05(int diff, BossOutcome expected)
        {
            Assert.AreEqual(expected, MedalEvaluator.ByBossDiff(diff));
        }

        [TestCase(61f, 60f, BossOutcome.Bronze)]   // sudden-death win = bronze
        [TestCase(60f, 60f, BossOutcome.Loss)]     // tie goes to Shiro
        [TestCase(59.9f, 60f, BossOutcome.Loss)]
        public void SuddenDeath_TieGoesToShiro(float player, float shiro, BossOutcome expected)
        {
            Assert.AreEqual(expected, MedalEvaluator.ResolveSuddenDeath(player, shiro));
        }

        [TestCase(BossOutcome.Loss, Medal.None)]
        [TestCase(BossOutcome.SuddenDeath, Medal.None)]
        [TestCase(BossOutcome.Bronze, Medal.Bronze)]
        [TestCase(BossOutcome.Silver, Medal.Silver)]
        [TestCase(BossOutcome.Gold, Medal.Gold)]
        public void ToMedal_Mapping(BossOutcome o, Medal expected)
        {
            Assert.AreEqual(expected, MedalEvaluator.ToMedal(o));
        }

        // ---- Difficulty scaling (medalThresholdMul: easy 0.8, normal 1.0, hard 1.2) ----
        [TestCase(42000f, 0.8f, 33600f)]
        [TestCase(42000f, 1.0f, 42000f)]
        [TestCase(42000f, 1.2f, 50400f)]
        public void ScaleScoreThreshold_MultipliesTarget(float t, float mul, float expected)
        {
            Assert.That(MedalEvaluator.ScaleScoreThreshold(t, mul), Is.EqualTo(expected).Within(0.5f));
        }

        [TestCase(168f, 0.8f, 210f)]
        [TestCase(168f, 1.0f, 168f)]
        [TestCase(168f, 1.2f, 140f)]
        public void ScaleTimeThreshold_DividesTarget(float t, float mul, float expected)
        {
            Assert.That(MedalEvaluator.ScaleTimeThreshold(t, mul), Is.EqualTo(expected).Within(0.01f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void Scale_NonPositiveMultiplier_Throws(float mul)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => MedalEvaluator.ScaleScoreThreshold(1000f, mul));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => MedalEvaluator.ScaleTimeThreshold(100f, mul));
        }

        [Test]
        public void Hard_MakesSameScoreWorse_Easy_MakesItBetter()
        {
            const float score = 45000f; // Gold on normal (>= 42000)
            float hardGold = MedalEvaluator.ScaleScoreThreshold(42000f, 1.2f); // 50400
            float hardSilver = MedalEvaluator.ScaleScoreThreshold(24000f, 1.2f); // 28800
            float hardBronze = MedalEvaluator.ScaleScoreThreshold(10000f, 1.2f); // 12000
            Assert.AreEqual(Medal.Gold, MedalEvaluator.ByScore(score, 10000f, 24000f, 42000f));
            Assert.AreEqual(Medal.Silver, MedalEvaluator.ByScore(score, hardBronze, hardSilver, hardGold));
        }

        [Test]
        public void Hard_TimeTarget_IsStricter()
        {
            const float seconds = 165f; // Gold on normal (<= 168)
            float g = MedalEvaluator.ScaleTimeThreshold(168f, 1.2f); // 140
            float s = MedalEvaluator.ScaleTimeThreshold(178f, 1.2f); // ~148.3
            float b = MedalEvaluator.ScaleTimeThreshold(195f, 1.2f); // 162.5
            Assert.AreEqual(Medal.Gold, MedalEvaluator.ByTime(seconds, 195f, 178f, 168f));
            Assert.AreEqual(Medal.None, MedalEvaluator.ByTime(seconds, b, s, g)); // 165 > 162.5 -> no medal on hard
        }

        [Test]
        public void MedalOrdering_IsAscending()
        {
            Assert.Less((int)Medal.None, (int)Medal.Bronze);
            Assert.Less((int)Medal.Bronze, (int)Medal.Silver);
            Assert.Less((int)Medal.Silver, (int)Medal.Gold);
        }
    }
}
