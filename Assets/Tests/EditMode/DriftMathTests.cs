// PROPOSAL (not compiled/run: Unity and dotnet are not installed). Target: UnityProject/Assets/Tests/EditMode.
// Source of numbers: docs/01_design/gdd/drift_model.md. Related manual cases: TC-DSC-04, 05, 10-16.
using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests.EditMode
{
    [TestFixture]
    public class DriftMathTests
    {
        private const float Eps = 1e-4f;

        // A(beta): <15 -> 0 | 15..30: 0.4..1.0 | 30..50: 1.0..1.3 | 50..65: 1.3..1.0 | >65 -> 0.5
        [TestCase(0f, 0f)]
        [TestCase(14.9f, 0f)]
        [TestCase(15f, 0.4f)]
        [TestCase(22.5f, 0.7f)]
        [TestCase(30f, 1.0f)]
        [TestCase(40f, 1.15f)]
        [TestCase(50f, 1.3f)]
        [TestCase(57.5f, 1.15f)]
        [TestCase(65f, 1.0f)]
        [TestCase(65.1f, 0.5f)]
        [TestCase(90f, 0.5f)]
        public void AngleFactor_MatchesGddCurve(float beta, float expected)
        {
            Assert.That(DriftMath.AngleFactor(beta), Is.EqualTo(expected).Within(Eps));
        }

        [Test]
        public void AngleFactor_IsSymmetricForNegativeAngles()
        {
            Assert.That(DriftMath.AngleFactor(-30f), Is.EqualTo(DriftMath.AngleFactor(30f)).Within(Eps));
            Assert.That(DriftMath.AngleFactor(-65.1f), Is.EqualTo(0.5f).Within(Eps));
        }

        [Test]
        public void AngleFactor_NaN_IsZero()
        {
            Assert.That(DriftMath.AngleFactor(float.NaN), Is.EqualTo(0f));
        }

        [Test]
        public void AngleFactor_PeaksInOptimumRange()
        {
            // GDD: optimum 35-50 deg; the peak must not be outside this window.
            float peak = DriftMath.AngleFactor(50f);
            for (float b = 15f; b <= 65f; b += 1f)
                Assert.LessOrEqual(DriftMath.AngleFactor(b), peak + Eps, "beta=" + b);
        }

        // S(v) = clamp(v / 80, 0.5, 2.0)
        [TestCase(0f, 0.5f)]
        [TestCase(40f, 0.5f)]
        [TestCase(60f, 0.75f)]
        [TestCase(80f, 1.0f)]
        [TestCase(120f, 1.5f)]
        [TestCase(160f, 2.0f)]
        [TestCase(250f, 2.0f)]
        public void SpeedFactor_IsClamped(float kmh, float expected)
        {
            Assert.That(DriftMath.SpeedFactor(kmh), Is.EqualTo(expected).Within(Eps));
        }

        [Test]
        public void PointsPerSecond_BaselineIs100()
        {
            // beta=30 (A=1.0), v=80 (S=1.0), zone=1, handicap=1, M=1 -> 100 pts/s
            Assert.That(DriftMath.PointsPerSecond(30f, 80f, 1f, 1f, 1f), Is.EqualTo(100f).Within(0.01f));
        }

        [Test]
        public void PointsPerSecond_CombinesAllFactors()
        {
            // 100 * 1.15 * 1.5 * 2.0 (dock zone) * 1.10 (AE86) * 3.0 = 1138.5
            float pts = DriftMath.PointsPerSecond(40f, 120f, 2.0f, 1.10f, 3.0f);
            Assert.That(pts, Is.EqualTo(1138.5f).Within(0.05f));
        }

        [Test]
        public void PointsPerSecond_BelowMinAngle_IsZero()
        {
            Assert.That(DriftMath.PointsPerSecond(10f, 120f, 1f, 1f, 6f), Is.EqualTo(0f));
        }

        // Thresholds are inclusive: beta >= 15 and speed >= 40.
        [TestCase(15f, 40f, true)]
        [TestCase(14.99f, 40f, false)]
        [TestCase(15f, 39.99f, false)]
        [TestCase(-20f, 60f, true)]
        [TestCase(45f, 0f, false)]
        public void IsDriftCondition_RespectsInclusiveThresholds(float beta, float kmh, bool expected)
        {
            Assert.AreEqual(expected, DriftMath.IsDriftCondition(beta, kmh));
        }

        [TestCase("car_ae86", 1.10f)]
        [TestCase("car_180sx", 1.05f)]
        [TestCase("car_s15", 1.00f)]
        [TestCase("car_fd3s", 0.95f)]
        [TestCase("car_a80", 0.92f)]
        public void CarHandicaps_MatchDesignTable(string id, float expected)
        {
            Assert.That(CarHandicaps.Get(id), Is.EqualTo(expected).Within(Eps));
        }

        [Test]
        public void CarHandicaps_UnknownId_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => CarHandicaps.Get("car_unknown"));
        }
    }
}
