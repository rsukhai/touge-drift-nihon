using NUnit.Framework;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Story;
using TougeDrift.UI;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Rival spirit bar: phases at 2/3 and 1/3 that only advance, drift / gap / tandem inputs, mistakes, lines for every named rival.</summary>
    public class RivalSpiritTests
    {
        [Test]
        public void DriftScoreDrainsThroughThePhases()
        {
            var s = new RivalSpirit();
            Assert.AreEqual(0, s.SetDrained(RivalSpirit.DriftDrained(3000f, 10000f), 0.1f), "70% left: still phase 1");
            Assert.AreEqual(2, s.SetDrained(RivalSpirit.DriftDrained(4000f, 10000f), 0.1f));
            Assert.AreEqual(0, s.SetDrained(0.5f, 0.1f), "no repeat");
            Assert.AreEqual(3, s.SetDrained(0.7f, 0.1f));
            Assert.AreEqual(4, s.SetDrained(RivalSpirit.DriftDrained(10500f, 10000f), 0.1f), "target beaten = broken");
            Assert.IsTrue(s.Broken); Assert.AreEqual(0f, s.Value, 1e-5f);
            Assert.AreEqual(0, s.Break(), "broken once");
        }

        [Test]
        public void MistakesGiveSomeSpiritBackForAWhileButPhasesNeverReturn()
        {
            var s = new RivalSpirit(); s.SetDrained(0.4f, 0f); Assert.AreEqual(2, s.Phase);
            s.SetDrained(0.2f, 0f); Assert.AreEqual(0.6f, s.Value, 1e-5f, "the drained part never shrinks");
            s.Mistake(0.1f); Assert.AreEqual(0.7f, s.Value, 1e-5f);
            s.Mistake(0.5f); Assert.AreEqual(0.6f + RivalSpirit.MistakeCap, s.Value, 1e-5f, "capped");
            Assert.AreEqual(2, s.Phase, "phase stays 2 although the bar went up");
            s.Push(0f, 0.02f, 10f); Assert.AreEqual(0.6f, s.Value, 1e-4f, "refill gone after 0.3 / 0.04 s");
        }

        [Test]
        public void GapAndTandemAdvantageDrainOverTime()
        {
            Assert.AreEqual(0.5f, RivalSpirit.GapAdvantage(30f), 1e-5f); Assert.AreEqual(-1f, RivalSpirit.GapAdvantage(-500f), 1e-5f);
            Assert.AreEqual(0.5f, RivalSpirit.TandemAdvantage(55f, 50f), 1e-5f);
            Assert.AreEqual(1f / 25f, RivalSpirit.RateFor(10f), 1e-6f); Assert.AreEqual(1f / 99f, RivalSpirit.RateFor(220f), 1e-6f);
            var s = new RivalSpirit(); float rate = 1f / 50f;
            for (int i = 0; i < 250; i++) s.Push(1f, rate, 0.1f);   // 25 s fully ahead
            Assert.AreEqual(0.5f, s.Value, 1e-3f); Assert.AreEqual(2, s.Phase);
            for (int i = 0; i < 100; i++) s.Push(-1f, rate, 0.1f);  // 10 s fully behind: back at half the rate
            Assert.AreEqual(0.6f, s.Value, 1e-3f);
            s.Jolt(0.08f); Assert.AreEqual(0.52f, s.Value, 1e-3f, "an overtake");
        }

        [Test]
        public void EveryNamedRivalHasLinesAndAPortrait()
        {
            var db = GameDatabase.Load();
            foreach (var t in db.tracks)
            {
                Assert.IsFalse(string.IsNullOrEmpty(t.duelRivalId), t.id + " has a named rival");
                var set = RivalLines.For(t.duelRivalId); Assert.IsNotNull(set, t.duelRivalId);
                Assert.AreEqual(3, set.lines.Length, t.duelRivalId);
                for (int p = 2; p <= 4; p++) Assert.IsNotEmpty(RivalLines.Line(t.duelRivalId, p), t.duelRivalId + " phase " + p);
                Assert.IsNotNull(UIAssets.Sprite("portrait_" + set.portrait + "_24"), t.duelRivalId + " portrait");
            }
            Assert.AreEqual("", RivalLines.Line("rival_filler_01", 2), "fillers say nothing");
        }
    }
}
