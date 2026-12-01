using NUnit.Framework;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Story;
using TougeDrift.UI;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Act IV content: two new events after the boss, Yuna and Kaito (+ crew), the unlock chain, dialogue scenes and portraits.</summary>
    public class ActFourTests
    {
        GameDatabase db;
        [SetUp] public void Setup() { db = GameDatabase.Load(); Assert.IsNotNull(db); }

        [Test]
        public void NewEventsFollowTheBossInTheCareerChain()
        {
            var r5 = db.GetTrack(GameIds.Race05); var r6 = db.GetTrack(GameIds.Race06); var r7 = db.GetTrack(GameIds.Race07);
            Assert.IsNotNull(r6, "race_06 asset"); Assert.IsNotNull(r7, "race_07 asset");
            Assert.AreEqual(GameIds.Race06, r5.unlocksRaceId); Assert.AreEqual(GameIds.Race07, r6.unlocksRaceId); Assert.IsTrue(string.IsNullOrEmpty(r7.unlocksRaceId), "last event");
            Assert.IsFalse(r6.unlockedByDefault); Assert.IsFalse(r7.unlockedByDefault);
            Assert.AreEqual(RaceType.Tandem, r6.raceType); Assert.AreEqual(GameIds.RivalYuna, r6.duelRivalId);
            Assert.AreEqual(RaceType.Sprint, r7.raceType); Assert.AreEqual(GameIds.RivalKaito, r7.duelRivalId, "the named racer, not the crew");
            Assert.AreEqual(3, r7.rivalIds.Length); Assert.Greater(r7.timeLimitSeconds, 60f);
            Assert.AreEqual(GameIds.RivalRyu, db.GetTrack(GameIds.Race03).duelRivalId, "race_03 unchanged");
            Assert.IsNotNull(TougeDrift.Tracks.TrackPackSO.Load(GameIds.Race06), "pack 06"); Assert.IsNotNull(TougeDrift.Tracks.TrackPackSO.Load(GameIds.Race07), "pack 07");
        }

        [Test]
        public void RivalsHaveCarsPaintAndTemper()
        {
            var yuna = db.GetRival(GameIds.RivalYuna); var kaito = db.GetRival(GameIds.RivalKaito);
            Assert.IsNotNull(yuna); Assert.IsNotNull(kaito);
            Assert.IsNotNull(db.GetCar(yuna.carId)); Assert.IsNotNull(db.GetCar(kaito.carId));
            Assert.Greater(yuna.paint.a, 0f); Assert.AreNotEqual(db.GetCar(kaito.carId).paintColor, kaito.PaintFor(db.GetCar(kaito.carId)), "Kaito's A80 is not Goro's colour");
            Assert.GreaterOrEqual(kaito.contactTendency, 0.8f, "Kaito bullies"); Assert.Less(yuna.contactTendency, 0.8f, "Yuna does not");
            Assert.Less(db.GetRival(GameIds.RivalRyu).contactTendency, 0.8f, "Ryu's race unchanged");
            foreach (var id in new[] { GameIds.RivalCrew1, GameIds.RivalCrew2 }) Assert.GreaterOrEqual(db.GetRival(id).contactTendency, 0.8f, id);
        }

        [Test]
        public void ScenesAreFoundByTrackIdAndHavePortraits()
        {
            Assert.AreEqual("race_01", StoryData.KeyFor(GameIds.Race01)); Assert.AreEqual("race_07", StoryData.KeyFor(GameIds.Race07)); Assert.AreEqual("prologue", StoryData.KeyFor("prologue"));
            Assert.IsNotNull(StoryData.Get(StoryData.KeyFor(GameIds.Race01)), "post-race scene of a track (the full id used to be passed and missed)");
            foreach (var id in new[] { "race_06_pre", "race_06", "race_07_pre", "race_07" })
            {
                var s = StoryData.Get(id); Assert.IsNotNull(s, id);
                foreach (var l in s.lines) if (!string.IsNullOrEmpty(l.portrait)) Assert.IsNotNull(UIAssets.Sprite("portrait_" + l.portrait + "_48"), id + ": portrait " + l.portrait);
            }
            Assert.IsNull(StoryData.Get(StoryData.KeyFor(GameIds.Race01) + "_pre"), "race_01 has no pre-race scene (must not fall back to the post-race one)");
            Assert.IsNotNull(StoryData.Get(StoryData.KeyFor(GameIds.Race05) + "_pre"));
        }

        [Test]
        public void BeatingTheNamedRivalSetsTheirStoryFlag()
        {
            foreach (var (track, flag) in new[] { (GameIds.Race06, "yuna_defeated"), (GameIds.Race07, "kaito_defeated") })
            {
                string id = db.GetTrack(track).duelRivalId; int us = id.LastIndexOf('_');
                Assert.AreEqual(flag, id.Substring(us + 1) + "_defeated", "same rule as GameManager.SubmitResult");
            }
        }
    }
}
