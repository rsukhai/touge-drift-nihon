using NUnit.Framework;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Data assets + career / tuning services against the real GameDatabase (Resources).</summary>
    public class CareerTuningTests
    {
        GameDatabase db; CareerProgress career; TuningService tuning; SaveSystem save;

        [SetUp]
        public void Setup()
        {
            db = GameDatabase.Load(); Assert.IsNotNull(db, "GameDatabase asset (run TougeDrift > Create All Data)");
            save = new SaveSystem("test_save_editmode.json"); save.Delete();
            career = new CareerProgress(db, save); tuning = new TuningService(career, db);
        }

        [TearDown] public void Teardown() { save.Delete(); }

        [Test]
        public void DatabaseHasSixCarsFiveTracksSevenRivalsThirtyEightParts()
        {
            Assert.AreEqual(6, db.cars.Count); Assert.AreEqual(7, db.tracks.Count); Assert.AreEqual(11, db.rivals.Count); Assert.AreEqual(38, db.parts.Count);
            foreach (var c in db.cars) { Assert.IsNotNull(c.bodyFrames, c.id + " frames"); Assert.AreEqual(32, c.bodyFrames.Length, c.id); }
        }

        [Test]
        public void NewGameHasAllFivePlayableCarsFreeAndRace01Only()
        {
            foreach (var id in new[] { GameIds.CarAe86, GameIds.Car180sx, GameIds.CarS15, GameIds.CarFd3s, GameIds.CarA80 })
            {
                Assert.IsTrue(career.IsCarUnlocked(id), id); var c = db.GetCar(id); Assert.AreEqual(0, c.price, id + " price"); Assert.AreEqual(0, c.repRequired, id + " rep");
            }
            Assert.IsFalse(career.IsCarUnlocked(GameIds.CarBossSkyline), "boss car is not selectable");
            Assert.IsTrue(career.CanEnterRace(db.GetTrack(GameIds.Race01))); Assert.IsFalse(career.CanEnterRace(db.GetTrack(GameIds.Race02)));
            career.SelectCar(GameIds.CarA80); Assert.AreEqual(GameIds.CarA80, career.Data.selectedCarId);
        }

        [Test]
        public void OldSaveWithLockedCarsIsMigratedToVersion2()
        {
            var old = new SaveData { version = 1, money = 1234, rep = 60, selectedCarId = GameIds.CarAe86 };
            old.unlockedCars.Add(GameIds.CarAe86); old.unlockedRaces.Add(GameIds.Race01); old.storyFlags.Add("story_prologue");
            save.Save(old);
            var loaded = new CareerProgress(db, new SaveSystem("test_save_editmode.json"));
            Assert.AreEqual(2, loaded.Data.version); Assert.AreEqual(1234, loaded.Money); Assert.AreEqual(60, loaded.Rep);
            foreach (var id in new[] { GameIds.Car180sx, GameIds.CarS15, GameIds.CarFd3s, GameIds.CarA80 }) Assert.IsTrue(loaded.IsCarUnlocked(id), id);
            Assert.IsFalse(loaded.IsCarUnlocked(GameIds.CarBossSkyline)); Assert.Contains("story_prologue", loaded.Data.storyFlags);
            Assert.AreEqual(2, new CareerProgress(db, new SaveSystem("test_save_editmode.json")).Data.version, "migration was saved");
        }

        [Test]
        public void TuningWorksOnEveryCarAndFreeTuningSwitchIsOffByDefault()
        {
            var st = TougeDrift.Settings.SettingsManager.Current; bool before = st.freeTuning; Assert.IsFalse(new TougeDrift.Settings.GameSettings().freeTuning, "default OFF");
            try
            {
                career.Data.rep = 400; career.Data.money = 100000; var part = db.GetPart("part_engine_street");
                foreach (var id in new[] { GameIds.Car180sx, GameIds.CarS15, GameIds.CarFd3s, GameIds.CarA80 })
                { var car = db.GetCar(id); st.freeTuning = false; Assert.Greater(tuning.PriceToPay(car, part), 0, id); Assert.IsTrue(tuning.BuyAndInstall(car, part), id); Assert.IsTrue(tuning.IsInstalled(id, part)); }
                career.Data.money = 0; var s15 = db.GetCar(GameIds.CarS15); var other = db.GetPart("part_brakes_street");
                st.freeTuning = false; Assert.IsFalse(tuning.BuyAndInstall(s15, other), "no money, not free");
                st.freeTuning = true; Assert.AreEqual(0, tuning.PriceToPay(s15, other)); Assert.IsTrue(tuning.BuyAndInstall(s15, other)); Assert.AreEqual(0, career.Money);
                Assert.IsTrue(tuning.BuyAndApplyPaint(GameIds.CarS15, "paint_05")); Assert.AreEqual(0, career.Money);
            }
            finally { st.freeTuning = before; }
        }

        [Test]
        public void MedalPaysAndUnlocksNextEventAndPersists()
        {
            var t = db.GetTrack(GameIds.Race01);
            var r = new RaceResult { trackId = t.id, raceType = t.raceType, finished = true, driftScore = 13000, medal = Medal.Silver, position = 1, racerCount = 1 };
            int reward = career.RecordResult(r, t);
            Assert.AreEqual(9000, reward); Assert.AreEqual(9000, career.Money); Assert.IsTrue(career.IsRaceUnlocked(GameIds.Race02));
            var again = new CareerProgress(db, new SaveSystem("test_save_editmode.json"));
            Assert.AreEqual(9000, again.Money); Assert.AreEqual(Medal.Silver, again.GetMedal(t.id));
        }

        [Test]
        public void TuningPartCostsMoneyChangesSpecAndRespectsGates()
        {
            var car = db.GetCar(GameIds.CarAe86); var part = db.GetPart("part_engine_street");
            career.Data.rep = 100; career.Data.money = 100000;
            var before = TuningApplier.ForPlayer(car, tuning);
            Assert.IsTrue(tuning.BuyAndInstall(car, part)); Assert.Less(career.Money, 100000);
            var after = TuningApplier.ForPlayer(car, tuning);
            Assert.Greater(after.torqueMul, before.torqueMul);
            var locked = db.GetPart("part_intake_pro");
            Assert.IsFalse(tuning.BuyAndInstall(car, locked), "pro intake needs ryu_defeated");
        }

        [Test]
        public void PaintIsBoughtOnce()
        {
            career.Data.money = 5000; Assert.IsTrue(tuning.BuyAndApplyPaint(GameIds.CarAe86, "paint_03")); Assert.AreEqual(3500, career.Money);
            Assert.IsTrue(tuning.BuyAndApplyPaint(GameIds.CarAe86, "paint_03")); Assert.AreEqual(3500, career.Money);
        }

        [Test]
        public void AllCarSpecsAreSane()
        {
            foreach (var c in db.cars)
            {
                var s = c.ToSpec();
                Assert.That(s.maxSpeedMps * 3.6f, Is.InRange(180f, 280f), c.id + " real top speed km/h"); Assert.That(s.dragK, Is.InRange(0.0002f, 0.0012f), c.id + " drag");
            }
        }

        [Test]
        public void BuildSettingsContainTheFourScenes()
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var sc in UnityEditor.EditorBuildSettings.scenes) if (sc.enabled) names.Add(System.IO.Path.GetFileNameWithoutExtension(sc.path));
            foreach (var n in new[] { "MainMenu", "Garage", "Race", "Settings" }) CollectionAssert.Contains(names, n);
        }

        [Test]
        public void EveryTrackHasAPackAndRivalsReferenceKnownCars()
        {
            foreach (var t in db.tracks)
            {
                Assert.IsNotNull(TougeDrift.Tracks.TrackPackSO.Load(t.id), t.id + " pack");
                foreach (var g in t.grid) { Assert.IsNotNull(db.GetRival(g.rivalId), g.rivalId); Assert.IsNotNull(db.GetCar(g.carId), g.carId); }
            }
            foreach (var r in db.rivals) Assert.IsNotNull(db.GetCar(r.carId), r.id);
        }
    }
}
