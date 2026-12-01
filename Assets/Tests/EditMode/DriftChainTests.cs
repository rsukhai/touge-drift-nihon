// PROPOSAL (not compiled/run). Source: docs/01_design/gdd/drift_model.md "Pending і банк", "Штрафи".
// Related manual cases: TC-DSC-02, 15, 24, 30, 35.
// Wall-impact intervals are half-open [a,b) per updated drift_model.md / DEV_HANDOFF.md
// (hitIgnoreBelowKmh 5, lightHit [5,15), wallHit [15,50), heavyHit >= 50); v = wall-normal speed component.
using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests.EditMode
{
    [TestFixture]
    public class DriftChainTests
    {
        private const float Eps = 0.01f;
        private DriftChain _c;

        [SetUp]
        public void SetUp() { _c = new DriftChain(); }

        [Test]
        public void New_IsEmpty()
        {
            Assert.AreEqual(0f, _c.Pending);
            Assert.AreEqual(0f, _c.Bank);
            Assert.That(_c.Combo.Value, Is.EqualTo(1f).Within(Eps));
        }

        [Test]
        public void AddPending_IgnoresNonPositive()
        {
            _c.AddPending(-50f);
            _c.AddPending(0f);
            Assert.AreEqual(0f, _c.Pending);
        }

        [Test]
        public void Complete_Clean_AddsFivePercentBonus()
        {
            _c.AddPending(1000f);
            _c.Complete(true);
            Assert.That(_c.Bank, Is.EqualTo(1050f).Within(Eps));
            Assert.AreEqual(0f, _c.Pending);
        }

        [Test]
        public void Complete_NotClean_NoBonus()
        {
            _c.AddPending(1000f);
            _c.Complete(false);
            Assert.That(_c.Bank, Is.EqualTo(1000f).Within(Eps));
        }

        [Test]
        public void Complete_ResetsCombo()
        {
            _c.Combo.Link();
            _c.AddPending(100f);
            _c.Complete(false);
            Assert.That(_c.Combo.Value, Is.EqualTo(1f).Within(Eps));
        }

        [Test]
        public void Bank_AccumulatesAcrossChains()
        {
            _c.AddPending(500f); _c.Complete(false);
            _c.AddPending(700f); _c.Complete(false);
            Assert.That(_c.Bank, Is.EqualTo(1200f).Within(Eps));
        }

        [Test]
        public void WallImpact_Light_ReducesComboKeepsPending()
        {
            _c.Combo.Link(); _c.Combo.Link(); // 3.0
            _c.AddPending(1000f);
            _c.WallImpact(10f);
            Assert.That(_c.Combo.Value, Is.EqualTo(2f).Within(Eps));
            Assert.That(_c.Pending, Is.EqualTo(1000f).Within(Eps));
        }

        [Test]
        public void WallImpact_Medium_HalvesPendingAndResetsCombo()
        {
            _c.Combo.Link(); _c.Combo.Link();
            _c.AddPending(1000f);
            _c.WallImpact(30f);
            Assert.That(_c.Pending, Is.EqualTo(500f).Within(Eps));
            Assert.That(_c.Combo.Value, Is.EqualTo(1f).Within(Eps));
        }

        [Test]
        public void WallImpact_Heavy_ZeroesPendingAndResetsCombo()
        {
            _c.Combo.Link();
            _c.AddPending(1000f);
            _c.WallImpact(60f);
            Assert.AreEqual(0f, _c.Pending);
            Assert.That(_c.Combo.Value, Is.EqualTo(1f).Within(Eps));
        }

        [Test]
        public void WallImpact_NeverTouchesBank()
        {
            _c.AddPending(800f); _c.Complete(false);
            _c.AddPending(1000f);
            _c.WallImpact(80f);
            Assert.That(_c.Bank, Is.EqualTo(800f).Within(Eps));
        }

        [TestCase(5f)]
        [TestCase(14.99f)]
        public void WallImpact_LightRange_IncludesFiveExcludesFifteen(float v)
        {
            _c.Combo.Link(); // 2.0
            _c.AddPending(1000f);
            _c.WallImpact(v);
            Assert.That(_c.Combo.Value, Is.EqualTo(1f).Within(Eps));
            Assert.That(_c.Pending, Is.EqualTo(1000f).Within(Eps));
        }

        [TestCase(15f)]
        [TestCase(49.99f)]
        public void WallImpact_WallRange_IncludesFifteenExcludesFifty(float v)
        {
            _c.Combo.Link(); _c.Combo.Link(); // 3.0
            _c.AddPending(1000f);
            _c.WallImpact(v);
            Assert.That(_c.Pending, Is.EqualTo(500f).Within(Eps));
            Assert.That(_c.Combo.Value, Is.EqualTo(1f).Within(Eps));
        }

        [TestCase(50f)]
        [TestCase(120f)]
        public void WallImpact_Heavy_StartsExactlyAtFifty(float v)
        {
            _c.AddPending(1000f);
            _c.WallImpact(v);
            Assert.AreEqual(0f, _c.Pending);
        }

        [TestCase(0f)]
        [TestCase(-10f)]
        [TestCase(float.NaN)]
        public void WallImpact_NonPositiveOrNaN_IsIgnored(float v)
        {
            _c.Combo.Link();
            _c.AddPending(1000f);
            _c.WallImpact(v);
            Assert.That(_c.Pending, Is.EqualTo(1000f).Within(Eps));
            Assert.That(_c.Combo.Value, Is.EqualTo(2f).Within(Eps));
        }

        [Test]
        public void WallImpact_BelowFiveKmh_IsIgnored()
        {
            _c.Combo.Link();
            _c.AddPending(1000f);
            _c.WallImpact(4.9f);
            Assert.That(_c.Pending, Is.EqualTo(1000f).Within(Eps));
            Assert.That(_c.Combo.Value, Is.EqualTo(2f).Within(Eps));
        }

        [Test]
        public void ResetToTrack_LosesPending_KeepsBank()
        {
            _c.AddPending(300f); _c.Complete(false);
            _c.AddPending(900f);
            _c.ResetToTrack();
            Assert.AreEqual(0f, _c.Pending);
            Assert.That(_c.Bank, Is.EqualTo(300f).Within(Eps));
        }

        [Test]
        public void Integration_TwoSecondsOfDrift_AtBaselineAngle()
        {
            // beta=35 -> A = 1.0 + (5/20)*0.3 = 1.075; v=80 -> S=1; zone=1; handicap=1; M=1 -> 107.5 pts/s.
            // 4 steps of 0.5 s: points are added with the multiplier valid BEFORE the time bonus tick.
            for (int i = 0; i < 4; i++)
            {
                float pts = DriftMath.PointsPerSecond(35f, 80f, 1f, 1f, _c.Combo.Value) * 0.5f;
                _c.AddPending(pts);
                _c.Combo.AddDriftTime(0.5f);
            }
            Assert.That(_c.Pending, Is.EqualTo(215f).Within(0.1f));
            Assert.That(_c.Combo.Value, Is.EqualTo(1.2f).Within(1e-4f));
        }
    }
}
