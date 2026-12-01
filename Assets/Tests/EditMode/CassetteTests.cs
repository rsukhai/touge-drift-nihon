using System.Collections.Generic;
using NUnit.Framework;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Story;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Daisuke's cassettes (one per event, outside of the tightest corner), the "Пам'ять Дайсуке" trophy, Mika's radio lines.</summary>
    public class CassetteTests
    {
        /// <summary>Straight 0-100 m, a turn of radius 20 m (90 deg, 31 m), straight again; turn sign: +1 left, -1 right.</summary>
        static void Course(float turn, out float[] s, out float[] tx, out float[] ty)
        {
            var S = new List<float>(); var TX = new List<float>(); var TY = new List<float>(); float h = 0f;
            for (int i = 0; i <= 230; i++)
            {
                float d = i; if (d > 100f && d <= 131.4f) h = turn * (d - 100f) / 20f;
                S.Add(d); TX.Add((float)System.Math.Cos(h)); TY.Add((float)System.Math.Sin(h));
            }
            s = S.ToArray(); tx = TX.ToArray(); ty = TY.ToArray();
        }

        [Test]
        public void CassetteLiesOnTheOutsideOfTheTightestCorner()
        {
            Course(1f, out var s, out var tx, out var ty);
            int i = CassetteRules.ChooseSpot(s, tx, ty, out float side);
            Assert.That(s[i], Is.InRange(95f, 136f), "in the corner"); Assert.AreEqual(-1f, side, "left turn -> outside is on the right");
            Assert.AreEqual(1f / 20f, CassetteRules.Curvature(s, tx, ty, 115), 0.005f, "curvature of R 20 m");
            Course(-1f, out s, out tx, out ty);
            CassetteRules.ChooseSpot(s, tx, ty, out side); Assert.AreEqual(1f, side, "right turn -> left side");
        }

        [Test]
        public void SevenCassettesOnePerEventAndTheTrophy()
        {
            var db = GameDatabase.Load();
            Assert.AreEqual(CassetteRules.Total, CassetteData.Tracks.Length);
            foreach (var t in db.tracks) { Assert.Greater(CassetteData.Number(t.id), 0, t.id); Assert.IsNotEmpty(CassetteData.LineFor(t.id), t.id); }
            var save = new SaveSystem("test_save_cassettes.json"); save.Delete();
            try
            {
                var career = new CareerProgress(db, save); var tuning = new TuningService(career, db);
                for (int i = 0; i < 6; i++) career.Data.achievements.Add(CassetteData.Key(CassetteData.Tracks[i]));
                Assert.AreEqual(6, CassetteData.Found(career.Data.achievements));
                Assert.IsFalse(tuning.TrophyUnlocked(CosmeticData.DaisukeTrophy), "6 of 7");
                career.Data.achievements.Add(CassetteData.Key(CassetteData.Tracks[6]));
                Assert.IsTrue(tuning.TrophyUnlocked(CosmeticData.DaisukeTrophy), "all 7");
            }
            finally { save.Delete(); }
        }

        [Test]
        public void RadioLinesFitTheHudBox()
        {
            foreach (var pool in new[] { RadioLines.Start, RadioLines.BigDrift, RadioLines.Crash, RadioLines.Overtake, RadioLines.FallBack, RadioLines.Final, RadioLines.Cassette })
            {
                Assert.Greater(pool.Length, 0);
                foreach (var l in pool) Assert.LessOrEqual(l.Length, 74, l);
            }
            foreach (var t in CassetteData.Tracks) Assert.LessOrEqual(CassetteData.LineFor(t).Length, 74, t);
        }
    }
}
