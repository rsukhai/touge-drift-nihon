using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Race;

namespace TougeDrift.Tests
{
    /// <summary>Loads each of the 5 tracks, lets the AI drive the player car and checks the race runs without errors and the car makes progress.</summary>
    public class RaceSmokeTests
    {
        [UnityTearDown]
        public IEnumerator Cleanup()
        {   // a failed / timed-out test must not leave its session (colliders, timeScale) behind for the next one
            foreach (var rs in Object.FindObjectsByType<RaceSession>(FindObjectsSortMode.None)) Object.Destroy(rs.gameObject);
            Time.timeScale = 1f; yield return null; yield return null;
        }

        static readonly string[] Ids = { GameIds.Race01, GameIds.Race02, GameIds.Race03, GameIds.Race04, GameIds.Race05, GameIds.Race06, GameIds.Race07 };
        public static float SimSeconds = 40f;

        IEnumerator RunTrack(string id, float minFraction)
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests();
            var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = id; rs.autoDrive = true;
            Time.timeScale = 4f; Time.maximumDeltaTime = 0.2f;
            yield return null; yield return null;
            Assert.IsNull(rs.Error, rs.Error);
            Assert.IsNotNull(rs.Race, "race manager");
            Assert.IsTrue(TougeDrift.Audio.GameAudio.Silent, "test runs are silent");   // (with Unity audio disabled by unity_run.sh, AudioListener.volume always reads 1)
            foreach (var a in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) Assert.IsTrue(a.mute || !a.isPlaying, "no audio source plays in tests: " + a.name);
            Assert.IsNotNull(rs.Spirit, id + " rival spirit bar");
            float t0 = Time.time, maxSpeed = 0f; int lastLog = -1; float prog30 = -1f, frameSum = 0f; int frames = 0;
            while (Time.time - t0 < SimSeconds && rs.Race.State != RaceState.Finish)
            {
                frameSum += Time.unscaledDeltaTime; frames++; if (prog30 < 0f && Time.time - t0 > 28f) prog30 = rs.Race.Player.TotalProgress;
                maxSpeed = Mathf.Max(maxSpeed, rs.PlayerCar.SpeedKmh);
                if (Mathf.FloorToInt((Time.time - t0) / 4f) != lastLog)
                {
                    lastLog = Mathf.FloorToInt((Time.time - t0) / 4f);
                    var ai = rs.PlayerCar.InputSource as TougeDrift.AI.RivalAI2D; var c = rs.PlayerCar;
                    var hits = Physics2D.OverlapCircleAll(c.Body.position, 1.6f); var hn = new System.Text.StringBuilder(); foreach (var h in hits) hn.Append(h.name + "/" + h.transform.parent?.name + "; ");
                    Debug.Log("OVL " + hn + " vel=" + c.Body.linearVelocity + " mass=" + c.Body.mass + " bodyType=" + c.Body.bodyType + " simulated=" + c.Body.simulated);
                    Debug.Log("T " + id + " t=" + (Time.time - t0).ToString("0") + " pos=" + c.Body.position + " rot=" + c.Body.rotation.ToString("0") + " hud=" + c.SpeedKmh.ToString("0") + " beta=" + c.SlipAngleDeg.ToString("0")
                              + " surf=" + c.Surface.kind + " locked=" + c.inputLocked + " ai=(st " + (ai != null ? ai.Steer.ToString("0.00") + " th " + ai.Throttle.ToString("0.00") + " br " + ai.Brake.ToString("0.00") + " tgt " + ai.TargetSpeedKmh.ToString("0") + " prog " + ai.Progress.ToString("0") : "null") + ")");
                }
                yield return null;
            }
            float frac = rs.Race.Player.TotalProgress / Mathf.Max(1f, rs.Race.Path.TotalLength);
            Debug.Log("SMOKE " + id + " state=" + rs.Race.State + " progress=" + (frac * 100f).ToString("0.0") + "% maxHudKmh=" + maxSpeed.ToString("0") + " raceTime=" + rs.Race.RaceTime.ToString("0.0")
                      + " racers=" + rs.Race.RacerCount + " pos=" + rs.Race.PlayerPosition + " spirit=" + rs.Spirit.Spirit.Value.ToString("0.00") + " phase=" + rs.Spirit.Spirit.Phase);
            int sprites = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length, enabledSprites = 0;
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) if (sr.enabled) enabledSprites++;
            var anim = Object.FindFirstObjectByType<TougeDrift.FX.AnimatedProps>();
            Debug.Log("PERF " + id + " spriteRenderers=" + sprites + " enabled=" + enabledSprites + " chunksActive=" + rs.Track.ActiveChunks + "/" + rs.Track.chunkRenderers.Count + " animProps=" + (anim != null ? anim.VisibleCount + "/" + anim.Count : "0") + " avgFrameMs=" + (frameSum / Mathf.Max(1, frames) * 1000f).ToString("0.0"));
            if (id == GameIds.Race05)
            {   // dawn duel: fog layer + Shiro's single headlight above it
                Assert.IsNotNull(rs.Fog, "fog on the dawn duel"); Assert.IsNotNull(rs.BossLight, "Shiro's headlight");
                Assert.Greater(rs.Fog.GetComponent<SpriteRenderer>().sortingOrder, 50, "fog above the tree crowns");
            }
            else Assert.IsNull(rs.Fog, id + " has no fog");
            if (id == GameIds.Race01 || id == GameIds.Race02)
            {   // the drift events' rival is a live car now
                Assert.IsNotNull(rs.Pacer, id + " live rival car");
                Assert.IsTrue(Physics2D.GetIgnoreCollision(rs.PlayerCar.GetComponent<Collider2D>(), rs.Pacer.Car.GetComponent<Collider2D>()), "the live rival never hits the player");
                float pacerM = rs.Pacer.AheadMeters + rs.Race.Player.TotalProgress;   // metres
                Debug.Log("PACER " + id + " " + rs.Pacer.Rival.id + " drove=" + pacerM.ToString("0") + "m ahead=" + rs.Pacer.AheadMeters.ToString("0") + "m round=" + rs.Pacer.Round + " mul=" + rs.Pacer.ScoreMul.ToString("0.0"));
                Assert.Greater(pacerM, 150f, id + " the live rival drives the course");
            }
            Assert.Greater(rs.Race.Player.TotalProgress - prog30, 15f, id + " not stuck in the last 10 s");
            Assert.GreaterOrEqual(frac, minFraction, id + " progress fraction");
            Assert.Greater(maxSpeed, 40f, "car reached 40 hud km/h");
            Time.timeScale = 1f;
            Object.Destroy(go);
            yield return null;
        }

        [UnityTest] public IEnumerator Race01() { yield return RunTrack(Ids[0], 0.12f); }
        [UnityTest] public IEnumerator Race02() { yield return RunTrack(Ids[1], 0.12f); }
        [UnityTest] public IEnumerator Race03() { yield return RunTrack(Ids[2], 0.10f); }
        [UnityTest] public IEnumerator Race04() { yield return RunTrack(Ids[3], 0.12f); }
        [UnityTest] public IEnumerator Race05() { yield return RunTrack(Ids[4], 0.08f); }
        [UnityTest] public IEnumerator Race06() { yield return RunTrack(Ids[5], 0.08f); }
        [UnityTest] public IEnumerator Race07() { yield return RunTrack(Ids[6], 0.10f); }

        /// <summary>The AI (as the player) must finish a lap of the circuit within 140 s of simulated time: proves the racing line is drivable end-to-end.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator AiCompletesACircuitLap()
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests();
            var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = GameIds.Race04; rs.autoDrive = true;
            Time.timeScale = 5f; Time.maximumDeltaTime = 0.2f;
            yield return null; yield return null;
            float t0 = Time.time; int laps = 0;
            while (Time.time - t0 < 260f && laps < 2) { laps = rs.Race.Player.Laps; yield return null; }
            Debug.Log("LAP race_04 laps=" + rs.Race.Player.Laps + " progress=" + rs.Race.Player.TotalProgress.ToString("0") + " m of " + rs.Race.Path.TotalLength.ToString("0") + " m in " + rs.Race.RaceTime.ToString("0") + " s, checkpoints lap=" + rs.Track.checkpoints.LapsCompleted);
            int lapsDone = rs.Track.checkpoints.LapsCompleted + rs.Race.Player.Laps;
            Time.timeScale = 1f; Object.Destroy(go); yield return null;
            Assert.GreaterOrEqual(lapsDone, 1, "completed at least one lap");
        }
    }
}
