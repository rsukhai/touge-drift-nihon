using System.Collections.Generic;
using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests.EditMode
{
    [TestFixture]
    public class TuningTests
    {
        static PartMods M(float power = 1f, float torque = 1f, float mass = 0f, float gf = 1f, float gr = 1f, float snap = 0f,
                          float steer = 0f, float ride = 0f, float diff = 1f, float down = 1f, float gear = 1f)
        {
            var m = PartMods.Neutral;
            m.powerMul = power; m.torqueMul = torque; m.massDelta = mass; m.gripFrontMul = gf; m.gripRearMul = gr;
            m.snapRiskAdd = snap; m.maxSteerAngleDelta = steer; m.rideHeightDelta = ride; m.diffLockMul = diff;
            m.downforceMul = down; m.gearRatioMul = gear;
            return m;
        }

        static TuningResult Combine(TuningConfig cfg, params PartMods[] mods) { return TuningCalc.Combine(mods, new int[0], cfg); }

        [Test]
        public void FullProBuild_Matches_The_Design_Table()
        {
            var r = Combine(new TuningConfig(),
                M(power: 1.10f, torque: 1.11f), M(power: 1.06f, torque: 1.08f), M(power: 1.03f, torque: 1.02f),   // engine, intake, exhaust
                M(gf: 1.06f, gr: 1.06f), M(gf: 1.025f, gr: 1.010f), M(gf: 1.020f, gr: 0.970f));                   // tires, suspension, stabilizers
            Assert.AreEqual(1.201f, r.powerMul, 0.002f);
            Assert.AreEqual(1.108f, r.gripFrontMul, 0.002f);
        }

        [Test] public void Power_Is_Clamped_At_1_35() { Assert.AreEqual(1.35f, Combine(new TuningConfig(), M(power: 1.5f), M(power: 1.2f)).powerMul, 1e-4f); }
        [Test] public void Grip_Is_Clamped_To_Plus_15_Percent() { Assert.AreEqual(1.15f, Combine(new TuningConfig(), M(gf: 1.2f), M(gf: 1.1f)).gripFrontMul, 1e-4f); }
        [Test] public void Grip_Cannot_Fall_Below_90_Percent() { Assert.AreEqual(0.90f, Combine(new TuningConfig(), M(gr: 0.8f)).gripRearMul, 1e-4f); }
        [Test] public void Mass_Is_Clamped_Both_Ways()
        {
            Assert.AreEqual(0.92f, Combine(new TuningConfig(), M(mass: -0.2f)).massMul, 1e-4f);
            Assert.AreEqual(1.05f, Combine(new TuningConfig(), M(mass: 0.2f)).massMul, 1e-4f);
        }
        [Test] public void SnapRisk_Add_Is_Clamped()
        {
            Assert.AreEqual(0.12f, Combine(new TuningConfig(), M(snap: 0.5f)).snapRiskAdd, 1e-4f);
            Assert.AreEqual(-0.10f, Combine(new TuningConfig(), M(snap: -0.5f)).snapRiskAdd, 1e-4f);
        }
        [Test] public void Steer_And_RideHeight_Are_Clamped()
        {
            var r = Combine(new TuningConfig(), M(steer: 6f), M(steer: 6f), M(ride: -30f), M(ride: -30f));
            Assert.AreEqual(8f, r.steerAdd, 1e-4f);
            Assert.AreEqual(-35f, r.rideHeightDelta, 1e-4f);
        }
        [Test] public void DiffLock_Pro_Gives_76_Percent_And_Is_Capped_At_85()
        {
            Assert.AreEqual(0.76f, Combine(new TuningConfig(), M(diff: 1.9f)).diffLockPct, 1e-4f);
            Assert.AreEqual(0.85f, Combine(new TuningConfig(), M(diff: 1.9f), M(diff: 1.9f)).diffLockPct, 1e-4f);
        }
        [Test] public void Pro_Aero_Costs_Top_Speed() { Assert.AreEqual(0.964f, Combine(new TuningConfig(), M(down: 1.6f)).topSpeedMul, 0.001f); }
        [Test] public void Empty_Build_Is_Neutral()
        {
            var r = Combine(new TuningConfig());
            Assert.AreEqual(1f, r.powerMul); Assert.AreEqual(1f, r.massMul); Assert.AreEqual(1f, r.gripFrontMul); Assert.AreEqual(1f, r.scoreMul);
        }

        [Test]
        public void ScoreMul_Is_Off_By_Default_And_Only_Applies_To_A_Full_Pro_Build()
        {
            var mods = new List<PartMods>(); var tiers = new List<int>();
            for (int i = 0; i < 9; i++) { mods.Add(M()); tiers.Add(3); }
            Assert.AreEqual(1f, TuningCalc.Combine(mods, tiers, new TuningConfig()).scoreMul, "default must not change scores");
            Assert.AreEqual(0.96f, TuningCalc.Combine(mods, tiers, new TuningConfig { tuningScoreMul = 0.96f }).scoreMul, 1e-4f);
            tiers[0] = 2;      // only 8 Pro parts: not a full Pro build
            Assert.AreEqual(1f, TuningCalc.Combine(mods, tiers, new TuningConfig { tuningScoreMul = 0.96f }).scoreMul, 1e-4f);
        }

        [TestCase(0.035f, 12000, 400)]      // AE86 street engine
        [TestCase(0.110f, 28000, 3100)]     // S15 pro engine
        [TestCase(0.110f, 70000, 7700)]     // A80 pro engine
        [TestCase(0.020f, 28000, 600)]      // S15 street exhaust
        public void Part_Prices_Match_The_Table(float frac, int basePrice, int expected) { Assert.AreEqual(expected, TuningCalc.PriceYen(frac, basePrice)); }

        [Test] public void Upgrading_Pays_Only_The_Difference() { Assert.AreEqual(1300, TuningCalc.UpgradePrice(2000, 700)); }
        [Test] public void Upgrade_Price_Never_Goes_Negative() { Assert.AreEqual(0, TuningCalc.UpgradePrice(500, 900)); }
    }
}
