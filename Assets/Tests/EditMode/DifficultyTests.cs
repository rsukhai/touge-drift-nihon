using NUnit.Framework;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Race;
using TougeDrift.Settings;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Difficulty (difficulty.md): normal changes nothing, easy / hard scale rivals, medal targets, rewards and aids.</summary>
    public class DifficultyTests
    {
        [Test]
        public void NormalIsTheIdentityAndTheDefault()
        {
            Assert.AreEqual(Difficulty.Normal, new GameSettings().difficulty);
            var gs = new GameSettings(); JsonUtility.FromJsonOverwrite("{\"version\":1}", gs); Assert.AreEqual(Difficulty.Normal, gs.difficulty, "old settings");
            var n = Difficulty.For(Difficulty.Normal);
            Assert.AreEqual(1f, n.aiSkillMul); Assert.AreEqual(1f, n.medalMul); Assert.AreEqual(1f, n.payoutMul); Assert.AreEqual(0f, n.assistAdd); Assert.IsFalse(n.tcs);
            CollectionAssert.AreEqual(new[] { 5000f, 12000f, 21000f }, Difficulty.Thresholds(new[] { 5000f, 12000f, 21000f }, false, n));
            Assert.AreEqual(9000, Difficulty.Payout(9000, n)); Assert.AreEqual(50, Difficulty.Rep(50, n));
        }

        [Test]
        public void EasyAndHardScaleTargetsRewardsAndRivals()
        {
            var e = Difficulty.For(Difficulty.Easy); var h = Difficulty.For(Difficulty.Hard);
            CollectionAssert.AreEqual(new[] { 4000f, 9600f, 16800f }, Difficulty.Thresholds(new[] { 5000f, 12000f, 21000f }, false, e), "easy: lower scores");
            var ht = Difficulty.Thresholds(new[] { 360f, 300f, 240f }, true, h);   // float: 300 / 1.2 = 249.99998
            Assert.AreEqual(300f, ht[0], 1e-3f, "hard: faster times"); Assert.AreEqual(250f, ht[1], 1e-3f); Assert.AreEqual(200f, ht[2], 1e-3f);
            Assert.AreEqual(450f, Difficulty.Thresholds(new[] { 360f }, true, e)[0], 1e-3f, "easy: slower times allowed");
            Assert.AreEqual(7200, Difficulty.Payout(9000, e)); Assert.AreEqual(11250, Difficulty.Payout(9000, h)); Assert.AreEqual(60, Difficulty.Rep(50, h));
            Assert.AreEqual(1f, Difficulty.Skill(0.95f, h), "skill clamped to 1"); Assert.AreEqual(0.765f, Difficulty.Skill(0.9f, e), 1e-4f);
            Assert.AreEqual(1f, Difficulty.RubberBand(e, true), "a boss never gives way more than normal"); Assert.AreEqual(0.6f, Difficulty.RubberBand(h, false), 1e-5f);
            Assert.AreEqual(0.6f, Difficulty.RubberBand(Difficulty.For(Difficulty.Hard), true), 1e-5f);
            Assert.IsTrue(e.tcs); Assert.Greater(e.assistAdd, 0f); Assert.Less(h.assistAdd, 0f);
        }

        [Test]
        public void MedalsUseTheScaledThresholds()
        {
            var t = ScriptableObject.CreateInstance<TrackDataSO>(); t.raceType = RaceType.TimeAttack; t.medalThresholds = new[] { 330f, 300f, 270f };
            var r = new RaceResult { finished = true, totalTime = 310f };
            Assert.AreEqual(Medal.Bronze, RaceMedals.Evaluate(t, r, Difficulty.For(Difficulty.Normal)));
            Assert.AreEqual(Medal.Gold, RaceMedals.Evaluate(t, r, Difficulty.For(Difficulty.Easy)), "easy: gold at 270 / 0.8 = 337.5 s");
            Assert.AreEqual(Medal.None, RaceMedals.Evaluate(t, r, Difficulty.For(Difficulty.Hard)), "hard: bronze needs 275 s");
            Object.DestroyImmediate(t);
        }
    }
}
