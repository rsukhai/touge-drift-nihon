using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TougeDrift.AI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Race;
using TougeDrift.Story;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests
{
    /// <summary>
    /// Balance measurement (not a pass/fail gate): the player stays on the grid, the sprint rivals race alone; logs each rival's finish
    /// time, wall hits and top speed for several AiTuning sets, against the ideal-driver reference (BalanceTests). Run on demand:
    /// -testCategory Balance. Output lines start with "PACE".
    /// </summary>
    [Category("Balance")]
    public class RivalPaceTests
    {
        static readonly (string id, float refAe86)[] Sprints = { (GameIds.Race03, 123.6f), (GameIds.Race07, 101.6f) };

        static readonly float[][] Sets =
        {   // LatMin, LatMax, TopMin, TopMax, BrakeMin, BrakeMax, new driving (pure pursuit + slide lift + AI traction: 1 / 0), steer look (s; 0 = old)
            new[] { 4.6f, 6.6f, 0.80f, 0.96f, 6.0f, 8.5f, 0f, 0f },   // old driving (before 2026-11-29)
            new[] { 4.6f, 6.6f, 0.80f, 0.96f, 6.0f, 8.5f, 1f, 0f },   // current defaults
            new[] { 5.6f, 7.8f, 0.86f, 1.00f, 6.5f, 9.0f, 1f, 0f },   // faster cornering, for comparison
        };

        [UnityTearDown] public IEnumerator Restore() { AiTuning.Defaults(); Time.timeScale = 1f; yield return null; }

        [UnityTest, Timeout(2400000)]
        public IEnumerator SprintRivalsAlone()
        {
            var gm = GameManager.Ensure();
            for (int si = 0; si < Sets.Length; si++)
            {
                var s = Sets[si];
                AiTuning.LatMin = s[0]; AiTuning.LatMax = s[1]; AiTuning.TopMin = s[2]; AiTuning.TopMax = s[3]; AiTuning.BrakeMin = s[4]; AiTuning.BrakeMax = s[5];
                AiTuning.PurePursuit = AiTuning.SlideLift = AiTuning.AiTraction = s[6] > 0.5f; AiTuning.SteerLookSec = s[7];
                foreach (var (id, refT) in Sprints)
                {
                    gm.ResetSaveForTests(); gm.Career.SetFlag("story_prologue"); gm.Career.SetFlag(StoryData.Flag(StoryData.KeyFor(id) + "_pre"));
                    var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = id;
                    yield return null; yield return null;
                    Assert.IsNull(rs.Error, rs.Error);
                    var hits = new Dictionary<string, int>(); var top = new Dictionary<string, float>();
                    foreach (var r in rs.Race.Racers)
                    {
                        if (r.IsPlayer) continue; string rid = r.Id; hits[rid] = 0; top[rid] = 0f;
                        r.Car.Crashed += (c, col) => { if (CarController2D.NormalSpeedKmh(col) >= DamageRules.TouchKmh && col.collider.GetComponentInParent<CarController2D>() == null) hits[rid]++; };
                    }
                    Time.timeScale = 8f; Time.maximumDeltaTime = 0.2f; float g = Time.time;
                    while (Time.time - g < 400f && rs.Race.State != RaceState.Finish)
                    {
                        bool all = rs.Race.State == RaceState.Racing;
                        foreach (var r in rs.Race.Racers) if (!r.IsPlayer) { top[r.Id] = Mathf.Max(top[r.Id], r.Car.SpeedKmh); if (!r.Finished) all = false; }
                        if (all) break;
                        yield return null;
                    }
                    foreach (var r in rs.Race.Racers)
                    {
                        if (r.IsPlayer) continue;
                        float len = rs.Race.Path.TotalLength, prog = r.TotalProgress / Mathf.Max(1f, len) * 100f;
                        Debug.Log("PACE set" + si + " " + id + " " + r.Id + " car=" + r.Car.data.id + (r.Finished ? " finish=" + r.FinishTime.ToString("0.0") + "s ratio=" + (r.FinishTime / refT).ToString("0.00") : " DNF progress=" + prog.ToString("0") + "% at " + rs.Race.RaceTime.ToString("0"))
                                  + " wallHits=" + hits[r.Id] + " topKmh=" + top[r.Id].ToString("0"));
                    }
                    Time.timeScale = 1f; Object.Destroy(go); yield return null; yield return null;
                }
            }
        }
    }
}
