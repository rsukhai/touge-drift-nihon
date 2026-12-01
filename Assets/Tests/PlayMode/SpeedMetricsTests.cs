using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Race;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests
{
    /// <summary>Measurements for handling_report / balance_speed: 0-100 and top speed per car (Rigidbody2D rig), 0-100 on the real race_03 straight, 100-0 braking, AI race times per track.</summary>
    [Category("Metrics")]
    public class SpeedMetricsTests
    {
        [UnityTearDown]
        public IEnumerator Cleanup()
        {   // a failed / timed-out test must not leave its session (colliders, timeScale) behind for the next one
            foreach (var rs in Object.FindObjectsByType<RaceSession>(FindObjectsSortMode.None)) Object.Destroy(rs.gameObject);
            Time.timeScale = 1f; yield return null; yield return null;
        }

        static readonly string[] Cars = { "car_ae86", "car_180sx", "car_s15", "car_fd3s", "car_a80" };
        static readonly string[] Tracks = { GameIds.Race01, GameIds.Race02, GameIds.Race03, GameIds.Race04, GameIds.Race05 };

        static IEnumerator Clean()
        {
            foreach (var rs in Object.FindObjectsByType<RaceSession>(FindObjectsSortMode.None)) Object.Destroy(rs.gameObject);
            Time.timeScale = 1f; yield return null; yield return null;
        }

        static string Out(string line) { Debug.Log("METRIC " + line); return line; }

        [UnityTest]
        public IEnumerator RigAccelTopSpeedBraking()
        {
            yield return Clean();
            var gm = GameManager.Ensure(); Time.timeScale = 8f; Time.maximumDeltaTime = 0.2f;
            foreach (var id in Cars)
            {
                var data = gm.Database.GetCar(id); var inp = new ScriptedInput { Throttle = 1f };
                var c = CarFactory.Spawn(data, data.ToSpec(), Vector2.zero, 0f, Color.white, "rig", null); c.InputSource = inp;
                float t100 = -1, t0 = Time.time, topKmh = 0, tTop = 0; float lastGear = 0; int shifts = 0;
                while (Time.time - t0 < 70f)
                {
                    float v = c.SpeedMps * 3.6f; if (t100 < 0 && v >= 100f) t100 = Time.time - t0;
                    if (v > topKmh + 0.05f) { topKmh = v; tTop = Time.time - t0; }
                    if (c.Gear != lastGear) { shifts++; lastGear = c.Gear; }
                    if (Time.time - t0 > tTop + 6f) break; yield return null;
                }
                // braking from 100 km/h
                inp.Throttle = 0f; c.Body.linearVelocity = c.ForwardDir * (100f / 3.6f / WorldScale.MetersPerUnit); Vector2 p0 = c.Body.position; yield return null;
                float tb = Time.time; inp.Brake = 1f; while (c.SpeedMps > 0.5f && Time.time - tb < 10f) yield return null;
                float dist = (c.Body.position - p0).magnitude * WorldScale.MetersPerUnit;
                Out(id + " 0-100=" + t100.ToString("0.0") + "s top=" + topKmh.ToString("0") + "km/h at " + tTop.ToString("0") + "s gearChanges=" + shifts + " brake100-0=" + dist.ToString("0.0") + "m/" + (Time.time - tb).ToString("0.0") + "s");
                Object.Destroy(c.gameObject); yield return null;
            }
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator InRaceSceneZeroTo100OnShutoStraight()
        {
            yield return Clean();
            var gm = GameManager.Ensure(); gm.ResetSaveForTests(); gm.Career.SetFlag("story_prologue");
            foreach (var id in Cars)
            {
                gm.Career.Data.selectedCarId = id; gm.Career.Data.unlockedCars.Add(id);
                var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = GameIds.Race03; rs.autoDrive = true;
                yield return null; yield return null;
                rs.Race.introDuration = 0.1f; var scripted = new ScriptedInput { Throttle = 1f }; rs.PlayerCar.InputSource = scripted;
                Time.timeScale = 6f; Time.maximumDeltaTime = 0.2f;
                float t0 = -1, t100 = -1, v0 = 0; float guard = Time.time;
                while (Time.time - guard < 40f && t100 < 0)
                {
                    if (rs.Race.State == RaceState.Racing) { if (t0 < 0) t0 = Time.time; if (rs.PlayerCar.SpeedMps * 3.6f >= 100f) t100 = Time.time - t0; }
                    yield return null;
                }
                Out(id + " in-race(race_03 straight) 0-100=" + t100.ToString("0.0") + "s");
                Time.timeScale = 1f; Object.Destroy(go); yield return null; yield return null;
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator AiFullRaceTimes()
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests(); gm.Career.SetFlag("story_prologue");
            foreach (var id in Tracks)
            {
                var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = id; rs.autoDrive = true;
                yield return null; yield return null;
                Time.timeScale = 8f; Time.maximumDeltaTime = 0.2f; float g = Time.time; float lap1 = -1;
                while (Time.time - g < 520f && rs.Race.State != RaceState.Finish)
                {
                    if (lap1 < 0 && rs.Race.Player.Laps >= 1) lap1 = rs.Race.RaceTime;
                    yield return null;
                }
                Out(id + " AI state=" + rs.Race.State + " raceTime=" + rs.Race.RaceTime.ToString("0.0") + "s progress=" + (rs.Race.Player.TotalProgress / rs.Race.Path.TotalLength * 100f).ToString("0") + "% lap1=" + lap1.ToString("0.0") + " len=" + rs.Race.Path.TotalLength.ToString("0") + "m");
                Time.timeScale = 1f; Object.Destroy(go); yield return null; yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AiTrace()
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests(); gm.Career.SetFlag("story_prologue");
            foreach (var id in new[] { GameIds.Race02, GameIds.Race03, GameIds.Race05 })
            {
                var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = id; rs.autoDrive = true;
                yield return null; yield return null; Time.timeScale = 8f; Time.maximumDeltaTime = 0.2f; float g = Time.time; int last = -1;
                while (Time.time - g < 40f)
                {
                    int sec = (int)((Time.time - g) / 2f);
                    if (sec != last) { last = sec; var c = rs.PlayerCar; var ai = c.InputSource as TougeDrift.AI.RivalAI2D;
                        var hits = Physics2D.OverlapCircleAll(c.Body.position, 1.5f); var hn = new System.Text.StringBuilder(); foreach (var h in hits) if (h.attachedRigidbody != c.Body) hn.Append(h.name + "/" + h.transform.parent?.name + ";");
                        Debug.Log("TR " + id + " pos=" + c.Body.position + " hits=" + hn + " t=" + (sec * 2) + " prog=" + ai.Progress.ToString("0") + " v=" + c.SpeedKmh.ToString("0") + " tgt=" + ai.TargetSpeedKmh.ToString("0") + " beta=" + c.SlipAngleDeg.ToString("0") + " st=" + ai.Steer.ToString("0.0") + " th=" + ai.Throttle.ToString("0.0") + " br=" + ai.Brake.ToString("0.0") + " gear=" + c.Gear + " surf=" + c.Surface.kind); }
                    yield return null;
                }
                Time.timeScale = 1f; Object.Destroy(go); yield return null; yield return null;
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator RivalPaceOnShuto()
        {   // the player stands still (brake); the three rivals race alone: how long would Ryu / fillers need for the 3418 m?
            var gm = GameManager.Ensure(); gm.ResetSaveForTests(); gm.Career.SetFlag("story_prologue");
            var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = GameIds.Race03; rs.autoDrive = true;
            yield return null; yield return null; rs.PlayerCar.InputSource = new ScriptedInput { Brake = 1f };
            Time.timeScale = 8f; Time.maximumDeltaTime = 0.2f; float g = Time.time;
            while (Time.time - g < 200f && rs.Race.State != RaceState.Finish) yield return null;
            foreach (var r in rs.Race.Racers) if (!r.IsPlayer) Out("race_03 rival " + r.Id + " progress=" + r.TotalProgress.ToString("0") + "m finished=" + r.Finished + " t=" + (r.Finished ? r.FinishTime : rs.Race.RaceTime).ToString("0") + "s avg=" + (r.TotalProgress / Mathf.Max(1f, rs.Race.RaceTime) * 3.6f).ToString("0") + "km/h");
            Time.timeScale = 1f; Object.Destroy(go); yield return null;
        }
    }
}
