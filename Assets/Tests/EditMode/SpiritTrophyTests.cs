using NUnit.Framework;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Settings;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Spirit trophies: breaking a rival's spirit the first time unlocks their colour for every car (free) and +10 REP, once.</summary>
    public class SpiritTrophyTests
    {
        GameDatabase db; SaveSystem save; CareerProgress career; TuningService tuning; int difficulty;

        [SetUp]
        public void Setup()
        {
            db = GameDatabase.Load(); save = new SaveSystem("test_save_trophy.json"); save.Delete();
            career = new CareerProgress(db, save); tuning = new TuningService(career, db);
            difficulty = SettingsManager.Current.difficulty; SettingsManager.Current.difficulty = Difficulty.Normal;
        }

        [TearDown] public void Teardown() { SettingsManager.Current.difficulty = difficulty; save.Delete(); }

        [Test]
        public void EveryNamedRivalHasATrophyColour()
        {
            Assert.AreEqual(8, CosmeticData.TrophyIds.Length, "7 rivals + Daisuke's cassettes");
            foreach (var t in db.tracks)
            {
                string paint = CosmeticData.TrophyFor(t.duelRivalId); Assert.IsNotNull(paint, t.duelRivalId);
                Assert.AreNotEqual(Color.white, CosmeticData.PaintColor(paint), paint); Assert.IsNotEmpty(CosmeticData.NameOf(paint));
                Assert.IsTrue(CosmeticData.IsTrophy(paint)); Assert.AreEqual(t.duelRivalId, CosmeticData.RivalOfTrophy(paint));
            }
            Assert.IsNull(CosmeticData.TrophyFor("rival_filler_01")); Assert.IsFalse(CosmeticData.IsTrophy(CosmeticData.PaintIds[0]));
        }

        [Test]
        public void FirstBrokenSpiritGivesTheTrophyAndRepOnce()
        {
            var t = db.GetTrack(GameIds.Race01);
            var r = new RaceResult { trackId = t.id, raceType = t.raceType, finished = true, driftScore = 6000, medal = Medal.Bronze, spiritBroken = true };
            career.RecordResult(r, t);
            Assert.AreEqual("paint_r_kenji", career.LastTrophy);
            Assert.AreEqual(t.GetRep(Medal.Bronze) + CareerProgress.SpiritTrophyRep, career.LastRepGained, "bronze + trophy");
            Assert.IsTrue(tuning.TrophyUnlocked("paint_r_kenji"));
            career.RecordResult(new RaceResult { trackId = t.id, raceType = t.raceType, finished = true, driftScore = 6000, medal = Medal.Bronze, spiritBroken = true }, t);
            Assert.IsNull(career.LastTrophy, "once"); Assert.AreEqual(0, career.LastRepGained, "a repeat bronze with the trophy already won");
            career.RecordResult(new RaceResult { trackId = GameIds.Race03, raceType = RaceType.Sprint, finished = true, position = 3, medal = Medal.Bronze, spiritBroken = false }, db.GetTrack(GameIds.Race03));
            Assert.IsNull(career.LastTrophy, "no broken spirit, no trophy");
        }

        [Test]
        public void TrophyColoursAreClosedThenFree()
        {
            var car = db.GetCar(GameIds.CarS15); career.Data.money = 0;
            Assert.IsFalse(tuning.BuyAndApplyPaint(car.id, "paint_r_shiro"), "closed before Shiro's spirit is broken");
            career.Data.achievements.Add(CosmeticData.SpiritKey(GameIds.RivalBoss));
            Assert.IsTrue(tuning.BuyAndApplyPaint(car.id, "paint_r_shiro")); Assert.AreEqual("paint_r_shiro", tuning.PaintOf(car.id));
            Assert.AreEqual(0, career.Money, "trophies cost nothing");
        }
    }
}
