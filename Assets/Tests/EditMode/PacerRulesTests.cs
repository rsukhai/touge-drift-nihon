using System;
using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Live Kenji / Aiko: the leader's pacing, Kenji's x1.2 nearby, Aiko's round rules and the slip-angle sign they rely on.</summary>
    public class PacerRulesTests
    {
        [Test]
        public void LeaderKeepsTheGapWaitsAndCatchesUp()
        {
            Assert.AreEqual(1.12f, PacerRules.LeadScale(-5f, 25f), 1e-5f, "behind the player: catch up");
            Assert.AreEqual(1f, PacerRules.LeadScale(25f, 25f), 1e-5f, "at the gap: own pace");
            Assert.AreEqual(1.06f, PacerRules.LeadScale(10f, 25f), 1e-5f, "player on the bumper: push (capped)");
            Assert.AreEqual(0.85f, PacerRules.LeadScale(30f, 25f), 1e-5f);
            Assert.AreEqual(0.55f, PacerRules.LeadScale(200f, 25f), 1e-5f, "far ahead: wait (floor)");
        }

        [Test]
        public void KenjiBonusAndAikoRules()
        {
            Assert.AreEqual(1.2f, PacerRules.ProximityMul(10f, true)); Assert.AreEqual(1f, PacerRules.ProximityMul(10f, false)); Assert.AreEqual(1f, PacerRules.ProximityMul(20f, true));
            Assert.AreEqual(1f, PacerRules.AikoMul(1, 35f, true), "round 1 free");
            Assert.AreEqual(1f, PacerRules.AikoMul(2, -30f, true), "left drift counts"); Assert.AreEqual(0.5f, PacerRules.AikoMul(2, 30f, true), "right drift half");
            Assert.AreEqual(1f, PacerRules.AikoMul(2, 30f, false), "no drift, no rule");
            Assert.AreEqual(1.4f, PacerRules.AikoMul(3, 40f, true)); Assert.AreEqual(1.4f, PacerRules.AikoMul(3, -45f, true)); Assert.AreEqual(0.8f, PacerRules.AikoMul(3, 20f, true)); Assert.AreEqual(0.8f, PacerRules.AikoMul(3, 60f, true));
            Assert.IsNotEmpty(PacerRules.AikoRule(2)); Assert.IsNotEmpty(PacerRules.AikoLine(3));
        }

        [Test]
        public void ALeftHandDriftHasANegativeSlipAngle()
        {   // Aiko's "left drifts only" relies on it: steer left (+) with the handbrake -> the rear steps out to the right -> velocity right of the nose
            var s = new VehicleSpec(); CarEngineData.Apply("car_ae86", s); s.torqueMul = 0.882f; s.CalibrateDrag();
            var m = new VehicleModel(s); var st = new BodyState { vx = 16f }; float minBeta = 0f, maxBeta = 0f;
            for (int i = 0; i < 60; i++)
            {
                st = m.Step(new VehicleInput { steer = 1f, throttle = 0.8f, handbrake = i < 20 ? 1f : 0f }, st, 0.02f);
                minBeta = Math.Min(minBeta, m.Beta); maxBeta = Math.Max(maxBeta, m.Beta);
            }
            Assert.Less(minBeta * 57.3f, -15f, "left-hand drift reached a clearly negative slip angle");
            Assert.Less(maxBeta * 57.3f, 5f, "and not a positive one");
        }
    }
}
