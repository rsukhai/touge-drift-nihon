// PROPOSAL (not compiled/run). Source: docs/01_design/gdd/drift_model.md "Множник комбо M".
// Related manual cases: TC-DSC-20..24.
using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests.EditMode
{
    [TestFixture]
    public class ComboMultiplierTests
    {
        private const float Eps = 1e-4f;
        private ComboMultiplier _m;

        [SetUp]
        public void SetUp() { _m = new ComboMultiplier(); }

        [Test]
        public void Initial_IsOne()
        {
            Assert.That(_m.Value, Is.EqualTo(1.0f).Within(Eps));
        }

        [Test]
        public void DriftTime_BelowStep_DoesNotIncrease()
        {
            _m.AddDriftTime(1.9f);
            Assert.That(_m.Value, Is.EqualTo(1.0f).Within(Eps));
        }

        [Test]
        public void DriftTime_ExactlyOneStep_AddsPointTwo()
        {
            _m.AddDriftTime(2.0f);
            Assert.That(_m.Value, Is.EqualTo(1.2f).Within(Eps));
        }

        [Test]
        public void DriftTime_AccumulatesAcrossCalls()
        {
            _m.AddDriftTime(1.0f);
            _m.AddDriftTime(1.0f);
            Assert.That(_m.Value, Is.EqualTo(1.2f).Within(Eps));
        }

        [Test]
        public void DriftTime_TwoSteps()
        {
            _m.AddDriftTime(4.0f);
            Assert.That(_m.Value, Is.EqualTo(1.4f).Within(Eps));
        }

        [Test]
        public void DriftTime_TimePartIsCappedAtPlusTwo()
        {
            _m.AddDriftTime(20f);
            Assert.That(_m.Value, Is.EqualTo(3.0f).Within(Eps));
            _m.AddDriftTime(1000f);
            Assert.That(_m.Value, Is.EqualTo(3.0f).Within(Eps));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void DriftTime_NonPositiveDt_IsIgnored(float dt)
        {
            _m.AddDriftTime(dt);
            Assert.That(_m.Value, Is.EqualTo(1.0f).Within(Eps));
        }

        [Test]
        public void Link_AddsOne()
        {
            _m.Link();
            Assert.That(_m.Value, Is.EqualTo(2.0f).Within(Eps));
        }

        [Test]
        public void Links_AreCappedAtSix()
        {
            for (int i = 0; i < 5; i++) _m.Link();
            Assert.That(_m.Value, Is.EqualTo(6.0f).Within(Eps));
            _m.Link();
            Assert.That(_m.Value, Is.EqualTo(6.0f).Within(Eps));
        }

        [Test]
        public void TimeAndLinks_TogetherAreCappedAtSix()
        {
            _m.AddDriftTime(20f); // 3.0
            for (int i = 0; i < 4; i++) _m.Link(); // would be 7.0
            Assert.That(_m.Value, Is.EqualTo(ComboMultiplier.Max).Within(Eps));
        }

        [Test]
        public void LightHit_SubtractsOne()
        {
            _m.Link(); _m.Link(); // 3.0
            _m.LightHit();
            Assert.That(_m.Value, Is.EqualTo(2.0f).Within(Eps));
        }

        [Test]
        public void LightHit_NeverGoesBelowOne()
        {
            _m.LightHit();
            Assert.That(_m.Value, Is.EqualTo(1.0f).Within(Eps));
            _m.AddDriftTime(2f); // 1.2
            _m.LightHit();
            Assert.That(_m.Value, Is.EqualTo(1.0f).Within(Eps));
        }

        [Test]
        public void Reset_RestoresOne_AndClearsTimeProgress()
        {
            _m.AddDriftTime(1.5f);
            _m.Link();
            _m.Reset();
            Assert.That(_m.Value, Is.EqualTo(1.0f).Within(Eps));
            _m.AddDriftTime(1.5f); // must not combine with the 1.5 s from before the reset
            Assert.That(_m.Value, Is.EqualTo(1.0f).Within(Eps));
        }
    }
}
