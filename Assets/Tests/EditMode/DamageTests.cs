using System;
using NUnit.Framework;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Settings;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Damage: zones, impact amounts, handling effects per mode, damaged sprites, repair and saving.</summary>
    public class DamageTests
    {
        static DamageState Wreck() { return new DamageState { front = 1f, rear = 1f, left = 1f, right = 1f, engine = 1f }; }
        static VehicleSpec Ae86() { var s = new VehicleSpec(); CarEngineData.Apply("car_ae86", s); s.torqueMul = 0.882f; s.CalibrateDrag(); return s; }

        [Test]
        public void ContactPointsMapToZones()
        {
            Assert.AreEqual(DamageZone.Front, DamageRules.ZoneOf(0f, 1f));
            Assert.AreEqual(DamageZone.Front, DamageRules.ZoneOf(-1f, 0.9f), "front-left corner counts as front");
            Assert.AreEqual(DamageZone.Rear, DamageRules.ZoneOf(0.2f, -1f));
            Assert.AreEqual(DamageZone.Left, DamageRules.ZoneOf(-1f, 0f));
            Assert.AreEqual(DamageZone.Right, DamageRules.ZoneOf(1f, 0.3f));
        }

        [Test]
        public void ImpactAmountsUseTheDriftChainThresholds()
        {
            Assert.AreEqual(0f, DamageRules.Amount(14.9f), "a touch is free");
            Assert.AreEqual(0.03f, DamageRules.Amount(15f), 1e-5f);
            Assert.Less(DamageRules.Amount(49.9f), 0.12f + 1e-4f);
            Assert.AreEqual(0.12f, DamageRules.Amount(50f), 1e-5f);
            Assert.AreEqual(0.4f, DamageRules.Amount(200f), 1e-5f);
            Assert.AreEqual(0.4f, DamageRules.Amount(900f), 1e-5f, "cap per hit");
        }

        [Test]
        public void FrontHitsHurtTheEngineAndPullToTheHitSide()
        {
            var s = new DamageState();
            float a = DamageRules.Hit(s, DamageZone.Front, -1f, 80f);
            Assert.Greater(a, 0.12f); Assert.AreEqual(a, s.front, 1e-5f);
            Assert.AreEqual(a * 0.8f, s.engine, 1e-5f, "heavy front hit");
            Assert.Greater(s.pull, 0f, "left corner -> pulls left (+)");
            float eng = s.engine;
            DamageRules.Hit(s, DamageZone.Left, -1f, 120f);
            Assert.AreEqual(eng, s.engine, "side hits do not hurt the engine"); Assert.Greater(s.left, 0f);
            for (int i = 0; i < 20; i++) DamageRules.Hit(s, DamageZone.Front, 1f, 300f);
            Assert.AreEqual(1f, s.front); Assert.LessOrEqual(s.engine, 1f); Assert.GreaterOrEqual(s.pull, -1f);
        }

        [Test]
        public void EffectsDependOnTheMode()
        {
            var none = DamageRules.Effects(new DamageState(), 1f);
            Assert.AreEqual(1f, none.steerLockMul); Assert.AreEqual(1f, none.powerMul); Assert.AreEqual(0f, none.steerPull);
            var visual = DamageRules.Effects(Wreck(), DamageRules.Strength((int)DamageRules.Mode.Visual));
            Assert.AreEqual(1f, visual.powerMul); Assert.AreEqual(1f, visual.driftHoldMul);
            var normal = DamageRules.Effects(Wreck(), DamageRules.Strength((int)DamageRules.Mode.Normal));
            Assert.AreEqual(0.8f, normal.steerLockMul, 1e-5f); Assert.AreEqual(0.9f, normal.frontGripMul, 1e-5f); Assert.AreEqual(0.65f, normal.powerMul, 1e-5f);
            Assert.AreEqual(0.7f, normal.driftHoldMul, 1e-5f); Assert.AreEqual(0.94f, normal.rearGripMul, 1e-5f);
            var real = DamageRules.Effects(Wreck(), DamageRules.Strength((int)DamageRules.Mode.Realistic));
            Assert.Less(real.powerMul, normal.powerMul); Assert.GreaterOrEqual(real.powerMul, 0.3f); Assert.GreaterOrEqual(real.steerLockMul, 0.6f);
            Assert.IsFalse(DamageRules.Persists((int)DamageRules.Mode.Visual)); Assert.IsTrue(DamageRules.Persists((int)DamageRules.Mode.Normal));
        }

        [Test]
        public void DamagedCarIsSlowerTurnsLessAndPulls()
        {
            float T100(float power)
            {
                var m = new VehicleModel(Ae86()); m.damage = DamageEffects.None; m.damage.powerMul = power; var s = new BodyState();
                for (float t = 0f; t < 20f; t += 0.02f) { s = m.Step(new VehicleInput { throttle = 1f }, s, 0.02f); if (s.vx * 3.6f >= 100f) return t; }
                return 99f;
            }
            Assert.Greater(T100(0.65f), T100(1f) + 1f, "0-100 km/h slower with a hurt engine");
            float Heading(DamageEffects e, float steer, float v = 15f)
            {
                var m = new VehicleModel(Ae86()) { damage = e }; var s = new BodyState { vx = v }; float psi = 0f;
                for (int i = 0; i < 100; i++) { s = m.Step(new VehicleInput { steer = steer, throttle = 0.4f }, s, 0.02f); psi += s.w * 0.02f; }
                return psi * 57.3f;
            }
            var bent = DamageEffects.None; bent.steerPull = 0.1f;
            Assert.AreEqual(0f, Heading(DamageEffects.None, 0f), 0.01f, "straight when clean");
            Assert.Greater(Heading(bent, 0f), 2f, "pulls left with hands off");
            var lockLoss = DamageEffects.None; lockLoss.steerLockMul = 0.8f;
            Assert.Less(Math.Abs(Heading(lockLoss, 1f, 4f)), Math.Abs(Heading(DamageEffects.None, 1f, 4f)), "hairpin at 14 km/h: less steering lock");
            var front = DamageRules.Effects(new DamageState { front = 1f }, 1f);
            Assert.Less(Math.Abs(Heading(front, 1f)), Math.Abs(Heading(DamageEffects.None, 1f)) * 0.97f, "54 km/h: a smashed front turns less");
        }

        [Test]
        public void SkinPixelsMapToCarZonesInEveryFrame()
        {
            Assert.AreEqual(DamageZone.Front, DamageSkin.ZoneAt(0, 0f, 12f)); Assert.AreEqual(DamageZone.Rear, DamageSkin.ZoneAt(0, 0f, -12f));
            Assert.AreEqual(DamageZone.Left, DamageSkin.ZoneAt(0, -6f, 0f));
            Assert.AreEqual(DamageZone.Front, DamageSkin.ZoneAt(8, 12f, 0f), "frame 8: nose points right");
            Assert.AreEqual(DamageZone.Left, DamageSkin.ZoneAt(8, 0f, 6f), "frame 8: the left side faces up");
            Assert.AreEqual(DamageZone.Front, DamageSkin.ZoneAt(16, 0f, -12f), "frame 16: nose points down");
        }

        [Test]
        public void SmashedFrontDarkensOnlyTheFrontOfTheSprite()
        {
            var car = GameDatabase.Load().GetCar(GameIds.CarAe86); var src = CarPaint.Bake(car, car.paintColor);
            Assume.That(src != null && src[0].texture.isReadable, "car sheet readable");
            Texture2D owned = null;
            var dmg = DamageSkin.Bake(src, new DamageState { front = 1f }, ref owned);
            Assert.IsNotNull(dmg);
            var a = src[0].texture.GetPixels32(); var b = owned.GetPixels32(); int W = owned.width; var r = src[0].rect;
            int front = 0, rear = 0;
            for (int y = 0; y < (int)r.height; y++) for (int x = 0; x < (int)r.width; x++)
            {
                int i = ((int)r.y + y) * W + (int)r.x + x; if (a[i].Equals(b[i])) continue;
                if (y >= 16) front++; else rear++;
            }
            Assert.Greater(front, 10, "front pixels changed (frame 0, nose up)"); Assert.AreEqual(0, rear, "rear untouched");
            UnityEngine.Object.DestroyImmediate(owned);
        }

        [Test]
        public void RepairCostsMoneyAndCleansTheCar()
        {
            Assert.AreEqual(0, DamageRules.RepairCost(new DamageState(), 12000));
            Assert.AreEqual(3000, DamageRules.RepairCost(Wreck(), 12000), "full wreck = 25% of the tuning base price");
            Assert.AreEqual(100, DamageRules.RepairCost(new DamageState { left = 0.01f }, 12000), "minimum 100");
            var db = GameDatabase.Load(); var save = new SaveSystem("test_save_damage.json"); save.Delete();
            var st = SettingsManager.Current; bool free = st.freeTuning;
            try
            {
                st.freeTuning = false;
                var career = new CareerProgress(db, save); var tuning = new TuningService(career, db); var car = db.GetCar(GameIds.CarAe86);
                tuning.DamageOf(car.id).CopyFrom(new DamageState { front = 0.5f, engine = 0.4f });
                int price = tuning.RepairPrice(car); Assert.Greater(price, 0);
                career.Data.money = price - 1; Assert.IsFalse(tuning.Repair(car), "not enough money");
                career.Data.money = price + 50; Assert.IsTrue(tuning.Repair(car));
                Assert.AreEqual(50, career.Money); Assert.IsTrue(tuning.DamageOf(car.id).IsClean);
                tuning.DamageOf(car.id).front = 0.3f; st.freeTuning = true; Assert.AreEqual(0, tuning.RepairPrice(car));
            }
            finally { st.freeTuning = free; save.Delete(); }
        }

        [Test]
        public void DamageIsSavedAndOldSettingsDefaultToNormal()
        {
            var slot = new CarTuningSave { carId = "car_ae86" }; slot.damage.front = 0.25f; slot.damage.pull = -0.5f;
            var back = JsonUtility.FromJson<CarTuningSave>(JsonUtility.ToJson(slot));
            Assert.AreEqual(0.25f, back.damage.front, 1e-5f); Assert.AreEqual(-0.5f, back.damage.pull, 1e-5f);
            var old = JsonUtility.FromJson<CarTuningSave>("{\"carId\":\"car_s15\"}");
            Assert.IsTrue(old.damage == null || old.damage.IsClean, "old save without damage");
            var gs = new GameSettings(); JsonUtility.FromJsonOverwrite("{\"version\":1,\"abs\":true}", gs);
            Assert.AreEqual((int)DamageRules.Mode.Normal, gs.damageMode);
        }
    }
}
