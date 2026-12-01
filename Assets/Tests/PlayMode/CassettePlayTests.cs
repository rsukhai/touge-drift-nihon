using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Race;
using TougeDrift.Story;

namespace TougeDrift.Tests
{
    /// <summary>A real race: Mika speaks at the start; driving over Daisuke's cassette saves it (+5 REP), shows his line, and it is gone next time.</summary>
    public class CassettePlayTests
    {
        static IEnumerator ToRacing(RaceSession rs)
        {
            yield return null; yield return null;
            Assert.IsNull(rs.Error, rs.Error);
            Time.timeScale = 4f; float t0 = Time.time;
            while (rs.Race.State != RaceState.Racing && Time.time - t0 < 20f) yield return null;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator DrivingOverTheCassetteSavesItOnce()
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests(); gm.Career.SetFlag("story_prologue");
            StringAssert.Contains("tests", gm.Save.FilePath, "tests never write the player's save");
            var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = GameIds.Race01; rs.autoDrive = true;
            yield return ToRacing(rs);
            Assert.GreaterOrEqual(rs.Radio.Lines, 1, "Mika on air at the start"); Assert.IsNotEmpty(rs.Radio.LastLine);
            Assert.IsNotNull(rs.Cassette, "a cassette on the touge"); int rep = gm.Career.Rep;
            rs.PlayerCar.Teleport(rs.Cassette.Position, rs.PlayerCar.Body.rotation);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(rs.Cassette.Taken, "picked up");
            Assert.IsTrue(gm.Career.Data.achievements.Contains(CassetteData.Key(GameIds.Race01)));
            Assert.AreEqual(rep + CassetteRules.RepEach, gm.Career.Rep);
            Assert.AreEqual(CassetteData.LineFor(GameIds.Race01), rs.Radio.LastLine, "Daisuke's line on the radio");
            Object.Destroy(go); yield return null; yield return null;
            var go2 = new GameObject("session2"); var rs2 = go2.AddComponent<RaceSession>(); rs2.forceTrackId = GameIds.Race01; rs2.autoDrive = true;
            yield return null; yield return null;
            Assert.IsNull(rs2.Cassette, "already found: not on the track again");
            Object.Destroy(go2); yield return null;
        }
    }
}
