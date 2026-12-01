using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests
{
    /// <summary>race_05 judge: per-sample factors, run scores, penalties, Shiro benchmark, outcome and Sudden Death.</summary>
    public class TandemJudgeTests
    {
        [TestCase(40f, 100f, 1f)] [TestCase(5f, 100f, 0f)] [TestCase(40f, 45f, 0.5f)] [TestCase(20f, 90f, 0.5f)]
        [TestCase(-40f, 90f, 1f)] [TestCase(70f, 90f, 0.7f)] [TestCase(120f, 90f, 0.4f)]
        public void DriftQuality(float angle, float kmh, float expected)
        {
            Assert.AreEqual(expected, TandemJudge.DriftQuality(angle, kmh), 0.01f);
        }

        [TestCase(5f, 1f)] [TestCase(10f, 1f)] [TestCase(15f, 0.5f)] [TestCase(20f, 0f)] [TestCase(2f, 0.5f)] [TestCase(1f, 0f)] [TestCase(-6f, 1f)]
        public void GapKeeping(float gap, float expected) { Assert.AreEqual(expected, TandemJudge.GapKeeping(gap), 0.01f); }

        [TestCase(0f, 1f)] [TestCase(5f, 1f)] [TestCase(15f, 0.5f)] [TestCase(25f, 0f)] [TestCase(60f, 0f)]
        public void Proximity(float gap, float expected) { Assert.AreEqual(expected, TandemJudge.Proximity(gap), 0.01f); }

        [TestCase(40f, 35f, 1f)] [TestCase(40f, 30f, 1f)] [TestCase(40f, 15f, 0.5f)] [TestCase(40f, -10f, 0f)] [TestCase(-30f, 30f, 0f)]
        public void Sync(float a, float b, float expected) { Assert.AreEqual(expected, TandemJudge.Sync(a, b), 0.01f); }

        [TestCase(0f, 0f, 1f)] [TestCase(1f, -1f, 0.5f)] [TestCase(0f, 4f, 0f)]
        public void Match(float a, float b, float expected) { Assert.AreEqual(expected, TandemJudge.Match(a, b), 0.01f); }

        /// <summary>A perfect run: 60 s at 90 km/h, 40 deg slides that flip direction every second, gap 5 m, no mistakes.</summary>
        static TandemJudge.Run Perfect(float seconds = 60f)
        {
            var run = new TandemJudge.Run();
            float sign = 1f, t = 0f;
            for (float x = 0f; x < seconds; x += 0.05f)
            {
                t += 0.05f; if (t >= 1f) { t = 0f; sign = -sign; }
                run.Sample(0.05f, 5f, 40f * sign, 40f * sign, 90f, 90f, 0f, 0f, 0f, true);
            }
            return run;
        }

        [Test]
        public void PerfectRunScoresFullMarks()
        {
            var run = Perfect();
            Assert.AreEqual(100, run.LeaderScore());
            Assert.AreEqual(100, run.ChaserScore());
            Assert.GreaterOrEqual(run.leaderLinks, 10);
        }

        [Test]
        public void PenaltiesAreSubtracted()
        {
            var run = Perfect();
            run.leaderWalls = 2; run.chaserContacts = 1; run.leaderContacts = 1; run.chaserSpins = 1;
            Assert.AreEqual(100 - 16 - 5, run.LeaderScore());                // 2 walls (-8 each) + 1 contact (-5)
            // chaser: contact -10, spin -15, error-free part: 2 errors of 3 -> 10 * (1 - 2/3) = 3.3 (+35+40+15)
            Assert.AreEqual(System.Math.Round(40 + 35 + 15 + 10 * (1f - 2f / 3f) - 10 - 15), run.ChaserScore());
        }

        [Test]
        public void ChaserFarBehindScoresLow()
        {
            var run = new TandemJudge.Run();
            for (float x = 0f; x < 30f; x += 0.05f) run.Sample(0.05f, 40f, 40f, 0f, 90f, 90f, 0f, 0f, 3f, true);
            Assert.Less(run.ChaserScore(), 40);
            Assert.GreaterOrEqual(run.farEvents, 1);
        }

        [Test]
        public void FarPenaltyOnlyOncePerExcursion()
        {
            var run = new TandemJudge.Run();
            for (float x = 0f; x < 12f; x += 0.05f) run.Sample(0.05f, 30f, 0f, 0f, 90f, 90f, 0f, 0f, 0f, false);
            Assert.AreEqual(1, run.farEvents);
            for (float x = 0f; x < 3f; x += 0.05f) run.Sample(0.05f, 8f, 0f, 0f, 90f, 90f, 0f, 0f, 0f, false);    // closed up again
            for (float x = 0f; x < 5f; x += 0.05f) run.Sample(0.05f, 30f, 0f, 0f, 90f, 90f, 0f, 0f, 0f, false);
            Assert.AreEqual(2, run.farEvents);
        }

        [Test]
        public void StandingOnTheGridIsNotJudged()
        {
            var run = new TandemJudge.Run();
            for (float x = 0f; x < 20f; x += 0.05f) run.Sample(0.05f, 8f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, true);
            Assert.AreEqual(0f, run.moveTime, 0.001f);
            Assert.AreEqual(0, run.LeaderScore());
        }

        [Test]
        public void ShiroBenchmarkMatchesTheDesignReference()
        {
            var run = Perfect();
            Assert.AreEqual(82, TandemJudge.ShiroChaser(run), 1);       // design: about 82 as the chaser
            Assert.AreEqual(84, TandemJudge.ShiroLeader(run), 1);       // design: about 84 as the leader
            run.chaserWalls = 1;
            Assert.AreEqual(74, TandemJudge.ShiroChaser(run), 1);       // an error costs him 8
            run.chaserContacts = 10; run.chaserSpins = 3;
            Assert.AreEqual(82 - 25, TandemJudge.ShiroChaser(run), 1, "his penalties are capped at 25 per run");
        }

        [TestCase(190, 166, BossOutcome.Gold)] [TestCase(188, 166, BossOutcome.Gold)] [TestCase(187, 166, BossOutcome.Silver)]
        [TestCase(178, 166, BossOutcome.Silver)] [TestCase(177, 166, BossOutcome.Bronze)] [TestCase(171, 166, BossOutcome.Bronze)]
        [TestCase(170, 166, BossOutcome.SuddenDeath)] [TestCase(162, 166, BossOutcome.SuddenDeath)] [TestCase(161, 166, BossOutcome.Loss)]
        public void OutcomeFromTotals(int player, int shiro, BossOutcome expected)
        {
            Assert.AreEqual(expected, TandemJudge.Outcome(player, shiro));
        }

        [Test]
        public void SuddenDeathWinIsBronzeLossIsNothingAndATieGoesToShiro()
        {
            Assert.AreEqual(Medal.Bronze, TandemJudge.FinalMedal(166, 166, 80f, 70f, true));
            Assert.AreEqual(Medal.None, TandemJudge.FinalMedal(166, 166, 70f, 80f, true));
            Assert.AreEqual(Medal.None, TandemJudge.FinalMedal(166, 166, 75f, 75f, true));
            Assert.AreEqual(Medal.None, TandemJudge.FinalMedal(166, 166, 90f, 10f, false), "an unplayed Sudden Death gives no medal");
            Assert.AreEqual(Medal.Gold, TandemJudge.FinalMedal(200, 150, 0f, 0f, false));
        }
    }
}
