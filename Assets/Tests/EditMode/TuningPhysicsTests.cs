using System;
using System.Collections.Generic;
using NUnit.Framework;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Tracks;
using TougeDrift.UI;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Tuning parameters that used to be ignored in 2D (diff, suspension, ride height, aero grip, rough grip, turbo lag) and the tuning feedback.</summary>
    public class TuningPhysicsTests
    {
        GameDatabase db;
        static readonly string[] Playable = { GameIds.CarAe86, GameIds.Car180sx, GameIds.CarS15, GameIds.CarFd3s, GameIds.CarA80 };

        [SetUp] public void Setup() { db = GameDatabase.Load(); Assert.IsNotNull(db, "GameDatabase asset"); }

        TuningResult With(params string[] partIds)
        {
            var mods = new List<PartMods>(); var tiers = new List<int>();
            foreach (var id in partIds) { var p = db.GetPart(id); Assert.IsNotNull(p, id); mods.Add(p.mods); tiers.Add(p.tier); }
            return TuningCalc.Combine(mods, tiers, new TuningConfig());
        }

        static VehicleSpec Ae86() { var s = new VehicleSpec(); CarEngineData.Apply("car_ae86", s); s.torqueMul = 0.882f; s.CalibrateDrag(); return s; }

        static BodyState Run(VehicleModel m, Func<float, VehicleInput> inp, float seconds, BodyState s)
        {
            for (float t = 0f; t < seconds; t += 0.02f) s = m.Step(inp(t), s, 0.02f);
            return s;
        }

        [Test]
        public void StockCarsKeepNeutralValuesSoUntunedHandlingIsUnchanged()
        {
            foreach (var car in db.cars)
            {
                var stock = car.ToSpec(); var tuned = TuningApplier.Apply(car, With());
                Assert.AreEqual(VehicleSpec.StockDiffLock, stock.diffLock, car.id); Assert.AreEqual(stock.diffLock, tuned.diffLock, 1e-5f, car.id);
                Assert.AreEqual(1f, tuned.springK, 1e-5f, car.id); Assert.AreEqual(1f, tuned.damperK, 1e-5f, car.id);
                Assert.AreEqual(0f, tuned.rideHeightMm, 1e-5f, car.id); Assert.AreEqual(1f, tuned.downforce, 1e-5f, car.id);
                Assert.AreEqual(1f, tuned.roughGrip, 1e-5f, car.id); Assert.AreEqual(stock.turboLagSec, tuned.turboLagSec, 1e-5f, car.id);
                Assert.AreEqual(0f, tuned.backfire); Assert.AreEqual(0f, tuned.blowOff);
                Assert.AreEqual(1f, stock.LoadTransferRate, 1e-5f); Assert.AreEqual(1f, stock.LowCgK, 1e-5f); Assert.AreEqual(1f, stock.AeroGrip(70f), 1e-5f); Assert.AreEqual(0f, stock.DiffExtra);
            }
        }

        [Test]
        public void ProPartsReachTheFieldsThatWereIgnored()
        {
            var s15 = db.GetCar(GameIds.CarS15);
            var s = TuningApplier.Apply(s15, With("part_diff_pro", "part_susp_pro", "part_aero_pro"));
            Assert.AreEqual(0.76f, s.diffLock, 1e-3f, "diff lock 40% -> 76%");
            Assert.AreEqual(1.45f, s.springK, 1e-3f); Assert.AreEqual(1.40f, s.damperK, 1e-3f);
            Assert.AreEqual(-30f, s.rideHeightMm, 1e-3f); Assert.AreEqual(0.96f, s.roughGrip, 1e-3f);
            Assert.AreEqual(1.60f, s.downforce, 1e-3f);
            var sx = db.GetCar(GameIds.Car180sx);
            Assert.AreEqual(sx.ToSpec().turboLagSec * 1.15f, TuningApplier.Apply(sx, With("part_intake_pro")).turboLagSec, 1e-4f, "bigger turbo = more lag");
        }

        [Test]
        public void LockedDiffPushesOnEntryWhileTheRearGrips()
        {
            float Heading(float lockPct)
            {
                var sp = Ae86(); sp.diffLock = lockPct; var m = new VehicleModel(sp); var s = new BodyState { vx = 11f }; float psi = 0f;
                for (int i = 0; i < 15; i++) { s = m.Step(new VehicleInput { steer = 1f, throttle = 0.25f }, s, 0.02f); psi += s.w * 0.02f; }
                return psi * 57.3f;
            }
            Assert.Less(Heading(0.76f), Heading(VehicleSpec.StockDiffLock), "heading after 0.3 s (deg)");
        }

        [Test]
        public void DownforceAddsGripOnlyAtSpeed()
        {
            var sp = Ae86(); sp.downforce = 1.6f;
            Assert.AreEqual(1f, sp.AeroGrip(10f), 0.002f, "36 km/h: no aero");
            Assert.AreEqual(1.03f, sp.AeroGrip(55.6f), 0.001f, "200 km/h: +3% (tuning.md)");
            Assert.AreEqual(1.05f, sp.AeroGrip(90f), 1e-4f, "cap +5%");
            float Heading(float down)
            {
                var p = Ae86(); p.downforce = down; var m = new VehicleModel(p); var s = new BodyState { vx = 45f }; float psi = 0f;
                for (int i = 0; i < 25; i++) { s = m.Step(new VehicleInput { steer = 1f, throttle = 1f }, s, 0.02f); psi += s.w * 0.02f; }
                return psi;
            }
            Assert.Greater(Heading(1.6f), Heading(1f), "turns harder at 160 km/h with aero");
        }

        [Test]
        public void StiffSuspensionShiftsTheLoadFaster()
        {
            float AxAfterBraking(float spring, float damper)
            {
                var sp = Ae86(); sp.springK = spring; sp.damperK = damper; var m = new VehicleModel(sp);
                Run(m, t => new VehicleInput { brake = 1f }, 0.1f, new BodyState { vx = 20f });
                return Math.Abs(m.Ax);
            }
            Assert.Greater(AxAfterBraking(1.45f * 1.06f, 1.40f), AxAfterBraking(1f, 1f) * 1.1f);
            var low = Ae86(); low.rideHeightMm = -30f; Assert.AreEqual(0.8f, low.LowCgK, 1e-4f);
        }

        [Test]
        public void MoreTurboLagBuildsBoostSlower()
        {
            float TimeToHalfBoost(float lagMul)   // first gear, before the first upshift
            {
                var sp = new VehicleSpec(); CarEngineData.Apply("car_180sx", sp); sp.CalibrateDrag(); sp.turboLagSec *= lagMul;
                var m = new VehicleModel(sp); var s = new BodyState { vx = 12f };
                for (float t = 0f; t < 1.5f; t += 0.02f) { s = m.Step(new VehicleInput { throttle = 1f }, s, 0.02f); if (m.Boost >= 0.5f) return t; }
                return 99f;
            }
            float stock = TimeToHalfBoost(1f), big = TimeToHalfBoost(1.15f);
            Assert.Less(stock, 1f, "stock 180SX spools");
            Assert.Greater(big, stock, "bigger turbo reaches half boost later");
        }

        [Test]
        public void FullProDriftBuildOnEveryCarStaysDrivable()
        {
            var build = With("part_engine_pro", "part_exhaust_pro", "part_susp_pro", "part_stab_pro", "part_tires_drift_pro", "part_weight_pro",
                             "part_aero_pro", "part_diff_pro", "part_angle_pro", "part_gears_pro", "part_brakes_pro");
            foreach (var id in Playable)
            {
                var m = new VehicleModel(TuningApplier.Apply(db.GetCar(id), build)); var st = new BodyState { vx = 22.2f }; float maxB = 0f;
                for (int i = 0; i < 400; i++)
                {
                    float t = i * 0.02f, b = (float)Math.Atan2(st.vy, Math.Max(2f, Math.Abs(st.vx)));
                    float steer = t < 0.8f ? 0.8f : Math.Max(-1f, Math.Min(1f, 2f * (b + 0.5f)));
                    st = m.Step(new VehicleInput { throttle = 0.7f, steer = steer, handbrake = t < 0.3f ? 1f : 0f }, st, 0.02f);
                    Assert.IsFalse(float.IsNaN(st.vx) || float.IsNaN(st.vy) || float.IsNaN(st.w), id + " NaN");
                    maxB = Math.Max(maxB, Math.Abs(b) * 57.3f);
                }
                Assert.That(maxB, Is.InRange(15f, 110f), id + " max slip angle (deg), no spin");
            }
        }

        [Test]
        public void RoughGripAndKerbScrapeFollowTheSuspension()
        {
            var sp = new VehicleSpec { roughGrip = 0.96f };
            var grass = new SurfaceInfo { kind = SurfaceKind.Grass, grip = 0.6f }; var road = SurfaceInfo.Default;
            Assert.AreEqual(0.576f, CarController2D.SurfaceGrip(grass, sp), 1e-4f);
            Assert.AreEqual(1f, CarController2D.SurfaceGrip(road, sp), 1e-5f, "tarmac unaffected");
            Assert.AreEqual(0.6f, CarController2D.SurfaceGrip(grass, new VehicleSpec()), 1e-5f, "stock");
            Assert.AreEqual(0f, CarController2D.KerbScrapeDrag(new VehicleSpec { rideHeightMm = -10f }, true), "street suspension does not scrape");
            Assert.AreEqual(0.04f, CarController2D.KerbScrapeDrag(new VehicleSpec { rideHeightMm = -30f }, true), 1e-5f);
            Assert.AreEqual(0f, CarController2D.KerbScrapeDrag(new VehicleSpec { rideHeightMm = -30f }, false));
        }

        [Test]
        public void StatsColumnShowsNowAndPreview()
        {
            Assert.AreEqual("+6%", TuningStats.Pct(1.06f)); Assert.AreEqual("0%", TuningStats.Pct(1f)); Assert.AreEqual("-3%", TuningStats.Pct(0.975f));
            var ae = db.GetCar(GameIds.CarAe86); var stock = ae.ToSpec();
            Assert.AreEqual(TuningStats.RowCount, TuningStats.LabelText().Split('\n').Length);
            string now = TuningStats.ValueText(stock, stock, null);
            Assert.AreEqual(TuningStats.RowCount, now.Split('\n').Length); StringAssert.DoesNotContain("→", now);
            var withDiff = TuningApplier.Apply(ae, With("part_diff_pro"));
            string pv = TuningStats.ValueText(stock, stock, withDiff);
            StringAssert.Contains("40%→76%", pv); StringAssert.Contains("АТМО", pv);
            Assert.GreaterOrEqual(TuningStats.ChangedRows(stock, stock, withDiff), 3, "lock, drift hold, snap risk");
        }

        [Test]
        public void TunedExhaustAndIntakeTurnOnTheirEffects()
        {
            var save = new SaveSystem("test_save_tuningfx.json"); save.Delete();
            var st = TougeDrift.Settings.SettingsManager.Current; bool free = st.freeTuning;
            try
            {
                st.freeTuning = true;
                var career = new CareerProgress(db, save); var tuning = new TuningService(career, db); career.Data.rep = 400;
                var ae = db.GetCar(GameIds.CarAe86); var sx = db.GetCar(GameIds.Car180sx);
                Assert.IsTrue(tuning.BuyAndInstall(ae, db.GetPart("part_exhaust_pro")));
                Assert.IsTrue(tuning.BuyAndInstall(ae, db.GetPart("part_intake_street")));
                var a = TuningApplier.ForPlayer(ae, tuning);
                Assert.AreEqual(1f, a.backfire, 1e-5f); Assert.AreEqual(0f, a.blowOff, "AE86 has no turbo");
                Assert.IsTrue(tuning.BuyAndInstall(sx, db.GetPart("part_intake_street")));
                var b = TuningApplier.ForPlayer(sx, tuning);
                Assert.AreEqual(0f, b.backfire); Assert.AreEqual(1f / 3f, b.blowOff, 1e-5f);
            }
            finally { st.freeTuning = free; save.Delete(); }
        }
    }
}
