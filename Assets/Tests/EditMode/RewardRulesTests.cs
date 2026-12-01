using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests
{
    public class RewardRulesTests
    {
        [TestCase(0f, 0)] [TestCase(-5f, 0)] [TestCase(1000f, 50)] [TestCase(12345f, 617)]
        public void StyleBonusIsFivePercent(float bank, int expected) { Assert.AreEqual(expected, RewardRules.StyleBonus(bank)); }

        [Test] public void CleanLapBonus() { Assert.AreEqual(6000, RewardRules.CleanLapBonus(3)); Assert.AreEqual(0, RewardRules.CleanLapBonus(-1)); }

        [Test]
        public void ScoredTimeSkipsTheWarmupLapAndAddsPenalties()
        {
            var laps = new[] { 70f, 60f, 59f, 58f };
            Assert.AreEqual(177f, RewardRules.ScoredTime(laps, 1, 0f), 0.001f);
            Assert.AreEqual(177.9f, RewardRules.ScoredTime(laps, 1, 0.9f), 0.001f);
            Assert.AreEqual(247f, RewardRules.ScoredTime(laps, 0, 0f), 0.001f);
            Assert.AreEqual(58f, RewardRules.BestScoredLap(laps, 1), 0.001f);
            Assert.AreEqual(0f, RewardRules.BestScoredLap(new float[0], 1));
        }

        [Test]
        public void TimeAttackMedalsFromScoredTime()
        {
            float t = RewardRules.ScoredTime(new[] { 80f, 62f, 59f, 55f }, 1, 0f);            // 176 s
            Assert.AreEqual(Medal.Silver, MedalEvaluator.ByTime(t, 195f, 178f, 168f));
            t = RewardRules.ScoredTime(new[] { 80f, 56f, 56f, 55.9f }, 1, 0f);                // 167.9 s
            Assert.AreEqual(Medal.Gold, MedalEvaluator.ByTime(t, 195f, 178f, 168f));
            t = RewardRules.ScoredTime(new[] { 80f, 56f, 56f, 55.9f }, 1, 0.3f);              // one contact pushes it over gold
            Assert.AreEqual(Medal.Silver, MedalEvaluator.ByTime(t, 195f, 178f, 168f));
        }

        [Test]
        public void ConePenaltyIsHundredPerConeAndNeverNegative()
        {
            Assert.AreEqual(19700f, RewardRules.RoundScore(20000f, 3));
            Assert.AreEqual(0f, RewardRules.RoundScore(150f, 5));
            Assert.AreEqual(500f, RewardRules.RoundScore(500f, 0));
        }

        [Test]
        public void RoundScoresWithConesDecideTheDockMedal()
        {
            var rounds = new[] { RewardRules.RoundScore(22200f, 2), 18000f, 17000f };         // 22000 + 18000 + 17000 = 57000
            Assert.AreEqual(Medal.Gold, MedalEvaluator.ByRounds(rounds, 3, 15000f, 32000f, 55000f, 22000f));
            rounds[0] = RewardRules.RoundScore(22200f, 3);                                   // 21900: gold needs one round >= 22000
            Assert.AreEqual(Medal.Silver, MedalEvaluator.ByRounds(rounds, 3, 15000f, 32000f, 55000f, 22000f));
        }

        [Test]
        public void GhostDelta()
        {
            Assert.AreEqual(1.5f, RewardRules.GhostDelta(31.5f, 0.5f, 60f), 0.001f);
            Assert.AreEqual(-3f, RewardRules.GhostDelta(27f, 0.5f, 60f), 0.001f);
        }

        [Test]
        public void ConstantsFollowTheDesign()
        {
            Assert.AreEqual(20000, RewardRules.BossFirstWinMoney); Assert.AreEqual(200, RewardRules.BossFirstWinRep);
            Assert.AreEqual(5000, RewardRules.RivalFirstWinMoney); Assert.AreEqual(40, RewardRules.RivalFirstWinRep);
            Assert.AreEqual(2000, RewardRules.CleanLapMoney);
        }
    }
}
