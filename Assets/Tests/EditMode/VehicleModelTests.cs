using System;
using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests.EditMode
{
    public class VehicleModelTests
    {
        static VehicleSpec Ae86() { var s = new VehicleSpec(); CarEngineData.Apply("car_ae86", s); s.torqueMul = 0.882f; s.CalibrateDrag(); return s; }

        static BodyState Run(VehicleModel m, Func<float, VehicleInput> inp, float seconds, BodyState s, Action<float, BodyState> each = null)
        {
            for (float t = 0f; t < seconds; t += 0.02f) { s = m.Step(inp(t), s, 0.02f); if (each != null) each(t, s); }
            return s;
        }

        [Test]
        public void FullThrottleReachesTopSpeed()
        {
            var m = new VehicleModel(Ae86());
            var s = Run(m, t => new VehicleInput { throttle = 1f }, 90f, new BodyState());
            Assert.AreEqual(Ae86().maxSpeedMps, s.vx, Ae86().maxSpeedMps * 0.06f);
            Assert.AreEqual(0f, s.vy, 1e-3f);
        }

        [Test]
        public void ZeroToHundredKmhTakesAboutEightSecondsForAe86()
        {
            var m = new VehicleModel(Ae86()); var s = new BodyState(); float t100 = -1f;
            Run(m, t => new VehicleInput { throttle = 1f }, 15f, s, (t, st) => { if (t100 < 0f && st.vx * 3.6f >= 100f) t100 = t; });
            Assert.That(t100, Is.InRange(6.8f, 9.2f), "0-100 km/h seconds (target 8.0 +-15%)");
        }

        [Test]
        public void HandbrakeAndPowerInitiateADrift()
        {
            var m = new VehicleModel(Ae86()); float maxBeta = 0f;
            Run(m, t => new VehicleInput { throttle = 1f, steer = 1f, handbrake = t < 0.5f ? 1f : 0f }, 2.5f, new BodyState { vx = 14f },
                (t, st) => maxBeta = Math.Max(maxBeta, Math.Abs(m.Beta) * 57.3f));
            Assert.That(maxBeta, Is.GreaterThan(15f), "slip angle reached (deg)");
        }

        [Test]
        public void BrakingDeceleratesAtDesignRateAndStaysStraight()
        {
            var m = new VehicleModel(Ae86());
            var s = Run(m, t => new VehicleInput { brake = 1f }, 1f, new BodyState { vx = 20f });
            Assert.That(s.vx, Is.InRange(9.5f, 12f), "20 m/s minus ~9 m/s^2 for 1 s");
            Assert.Less(Math.Abs(s.vy), 0.01f);
        }

        [Test]
        public void HoldingBrakeAtStandstillReversesAfterDelay()
        {
            var m = new VehicleModel(Ae86());
            var s = Run(m, t => new VehicleInput { brake = 1f }, 4f, new BodyState());
            Assert.Less(s.vx, -2f);
            Assert.Greater(s.vx, -0.25f * Ae86().maxSpeedMps - 0.5f);
        }

        [Test]
        public void GripScaleOffRoadReducesCorneringForce()
        {
            float TurnRate(float grip)
            {
                var m = new VehicleModel(Ae86()) { gripScale = grip };
                var s = Run(m, t => new VehicleInput { throttle = 0.3f, steer = 0.4f }, 1.5f, new BodyState { vx = 12f });
                return Math.Abs(s.w);
            }
            Assert.Less(TurnRate(0.55f), TurnRate(1f) + 0.05f);
        }

        [Test]
        public void ModelNeverProducesNaNOrExplodes()
        {
            var m = new VehicleModel(new VehicleSpec { massKg = 1510, driftSustain = 0.85f }); var rnd = new Random(7); var s = new BodyState { vx = 20f };
            for (int i = 0; i < 5000; i++)
            {
                s = m.Step(new VehicleInput { steer = (float)rnd.NextDouble() * 2 - 1, throttle = (float)rnd.NextDouble(), brake = (float)rnd.NextDouble() * 0.3f, handbrake = rnd.Next(10) == 0 ? 1f : 0f }, s, 0.02f);
                Assert.IsFalse(float.IsNaN(s.vx) || float.IsNaN(s.vy) || float.IsNaN(s.w));
                Assert.Less(Math.Abs(s.vx) + Math.Abs(s.vy), 90f);
            }
        }

        [Test]
        public void TrackSplineHasRequestedLengthAndSmoothWidth()
        {
            var ctrl = new System.Collections.Generic.List<float[]> { new[] { 0f, 0f }, new[] { 100f, 0f }, new[] { 200f, 50f } };
            var ts = TrackSpline.Build(ctrl, false, 8f, new[] { new TrackSpline.WidthOverride { from = 0f, to = 0.3f, widthM = 12f } });
            Assert.That(ts.length, Is.InRange(210f, 240f));
            Assert.AreEqual(12f, ts.width[0], 0.8f); Assert.AreEqual(8f, ts.width[ts.width.Length - 1], 0.3f);
        }

        [Test]
        public void LockedBrakeNeverReversesTheCar()
        {
            var m = new VehicleModel(Ae86());
            var s = Run(m, t => new VehicleInput { brake = 1f, noReverse = true }, 8f, new BodyState());
            Assert.AreEqual(0f, s.vx, 0.05f);
        }

        [Test]
        public void ArcadePresetTurnsInFasterAndHoldsADriftWithoutSpinning()
        {
            var sp = Ae86();
            float Heading(HandlingTuning tu)
            {
                var m = new VehicleModel(sp) { tune = tu }; var s = new BodyState { vx = 11f }; float psi = 0f;
                for (int i = 0; i < 15; i++) { s = m.Step(new VehicleInput { steer = 1f, throttle = 0.25f }, s, 0.02f); psi += s.w * 0.02f; }
                return psi * 57.3f;
            }
            Assert.Greater(Heading(HandlingTuning.Realism()), Heading(HandlingTuning.Sim()) * 1.2f, "arcade heading at 0.3 s");
            var mm = new VehicleModel(sp) { tune = HandlingTuning.Realism() }; var st = new BodyState { vx = 22.2f }; float maxB = 0f; bool spin = false;
            for (int i = 0; i < 400; i++)
            {
                float t = i * 0.02f; float b = (float)Math.Atan2(st.vy, Math.Max(2f, Math.Abs(st.vx)));
                float steer = t < 0.8f ? 0.8f : Math.Max(-1f, Math.Min(1f, 2f * (b + 0.5f)));
                st = mm.Step(new VehicleInput { throttle = 0.7f, steer = steer, handbrake = t < 0.3f ? 1f : 0f }, st, 0.02f);
                maxB = Math.Max(maxB, Math.Abs(b) * 57.3f); if (Math.Abs(b) * 57.3f > 120f) spin = true;
            }
            Assert.IsFalse(spin); Assert.That(maxB, Is.InRange(20f, 70f));
        }
    }
}
