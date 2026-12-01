#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TougeDrift.AI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Race;
using TougeDrift.Story;
using TougeDrift.UI;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests
{
    /// <summary>
    /// The demo video for the project defence (graphics mode, never in the normal runs: -testCategory Demo).
    /// Output: $DEMO_DIR (default Game2D/Demo) / touge_demo.mp4 + PNG snapshots. Silent: no audio track, Unity audio disabled.
    /// </summary>
    [Category("Demo")]
    public class DemoTests
    {
        static string OutDir { get { string d = System.Environment.GetEnvironmentVariable("DEMO_DIR"); if (string.IsNullOrEmpty(d)) d = Path.Combine(Application.dataPath, "../Demo"); Directory.CreateDirectory(d); return d; } }

        RaceSession rs; DemoPilot pilot; DemoRecorder curRec;

        /// <summary>Starts a race with the drifting demo pilot at the wheel (boss-level line following).</summary>
        IEnumerator StartRace(string id, System.Action<GameManager> before = null)
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests();
            gm.Career.SetFlag("story_prologue"); gm.Career.SetFlag(StoryData.Flag(StoryData.KeyFor(id)));   // no story inserts over the race
            if (before != null) before(gm);
            var go = new GameObject("session"); rs = go.AddComponent<RaceSession>(); rs.forceTrackId = id; rs.autoDrive = true;
            yield return null; yield return null;
            Assert.IsNull(rs.Error, rs.Error);
            var car = rs.PlayerCar; var ai = car.GetComponent<RivalAI2D>();
            ai.Initialize(gm.Database.GetRival(GameIds.RivalBoss), ai.path);
            pilot = car.gameObject.AddComponent<DemoPilot>(); pilot.Init(ai, car);
        }

        IEnumerator EndRace()
        {
            if (rs != null) Object.Destroy(rs.gameObject);
            if (curRec != null) curRec.ClearCanvases();   // the results screen and HUD outlive the session object
            rs = null; pilot = null; Time.timeScale = 1f;
            yield return null; yield return null;
        }

        // ---------------- pilot check ----------------

        IEnumerator Measure(string id, bool drift, float maxSec, string tag = "")
        {
            yield return StartRace(id);
            pilot.drift = drift;
            int walls = 0; rs.PlayerCar.Crashed += (c, col) => { float kmh = CarController2D.NormalSpeedKmh(col); if (kmh > 15f) { walls++; if (DemoPilot.Trace != null) DemoPilot.Trace.AppendLine("WALL " + kmh.ToString("0") + " km/h"); } };
            Time.timeScale = 4f; Time.maximumDeltaTime = 0.2f;
            float t0 = Time.time;
            while (rs.Race.State != RaceState.Finish && Time.time - t0 < maxSec) yield return null;
            Time.timeScale = 1f;
            var r = rs.Race.Result;
            Debug.Log("DEMOPILOT " + tag + " " + id + " drift=" + drift + " state=" + rs.Race.State + " t=" + rs.Race.RaceTime.ToString("0.0")
                      + " score=" + (rs.Score != null ? rs.Score.FinalScore.ToString("0") : "-") + " walls=" + walls + " flicks=" + pilot.Flicks
                      + " slide=" + (pilot.DriveTime > 0f ? (pilot.SlideTime / pilot.DriveTime).ToString("P0") : "-")
                      + " medal=" + r.medal + " pos=" + r.position);
            yield return EndRace();
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator Demo_Pilot()
        {
            try
            {
                DemoPilot.Defaults();
                yield return Measure(GameIds.Race01, true, 100f, "v7");
                yield return Measure(GameIds.Race02, true, 80f, "v7");
                yield return Measure(GameIds.Race03, true, 70f, "v7");
                yield return Measure(GameIds.Race05, true, 60f, "v7");
                yield return Measure(GameIds.Race07, true, 60f, "v7");
                DemoPilot.Trace = new System.Text.StringBuilder();
                yield return Measure(GameIds.Race02, true, 35f, "trace");
                File.WriteAllText(Path.Combine(OutDir, "pilot_trace.txt"), DemoPilot.Trace.ToString());
            }
            finally { DemoPilot.Defaults(); }
        }

        // ---------------- video ----------------

        IEnumerator MenuSegment<T>(DemoRecorder rec, float seconds, string cap1, string cap2, System.Action<T> setup = null, System.Action<GameManager> before = null, string snap = null) where T : Component
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests(); gm.Career.Data.money = 60000; gm.Career.Data.rep = 400;
            if (typeof(T) != typeof(MainMenuUI)) gm.Career.SetFlag("story_prologue");
            if (before != null) before(gm);
            var camGo = new GameObject("cam") { tag = "MainCamera" }; var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = Color.black;
            var go = new GameObject("menu"); var c = go.AddComponent<T>();
            yield return null; yield return null;
            if (setup != null) setup(c);
            rec.Caption(cap1, cap2); rec.Music("");
            yield return rec.FadeIn(0.3f);
            yield return rec.Hold(seconds);
            if (snap != null) rec.Snapshot(snap);
            yield return rec.FadeOut(0.3f);
            Object.Destroy(go); Object.Destroy(camGo); rec.ClearCanvases();
            yield return null;
        }

        static void Click(string label) { foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) if (b.name == "btn_" + label) { b.onClick.Invoke(); return; } }

        /// <summary>
        /// A story scene on a dark screen: the chosen lines, each typed at the game's pace (40 chars/s on the UI clock) and then left
        /// up long enough to read (1 s + 20 chars/s). The caption sits in the empty middle, clear of the title and the text box.
        /// </summary>
        IEnumerator DialogueSegment(DemoRecorder rec, string id, int[] lines, string cap1, string cap2)
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests();   // fresh flags: ShowOnce shows only scenes not seen yet
            var camGo = new GameObject("cam") { tag = "MainCamera" }; var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = new Color32(0x14, 0x10, 0x24, 0xFF);
            Assert.IsTrue(DialogueScreen.ShowOnce(id, null), id);
            yield return null;
            var d = Object.FindFirstObjectByType<DialogueScreen>(); Assert.IsNotNull(d, id);
            var scene = StoryData.Get(id);
            rec.Caption(cap1, cap2, 112f); rec.Music("");
            for (int k = 0; k < lines.Length; k++)
            {
                int i = lines[k]; d.JumpTo(i);
                if (k == 0) yield return rec.FadeIn(0.3f);
                float typing = 0f; while (!d.LineDone && typing < 6f) { yield return rec.Hold(1f / DemoRecorder.Fps); typing += 1f / DemoRecorder.Fps; }
                Assert.IsTrue(d.LineDone, id + " line " + i + " typed in full");
                yield return rec.Hold(1f + scene.lines[i].text.Length / 20f);
                if (k == 1) rec.Snapshot("full_dlg_" + id);
            }
            yield return rec.FadeOut(0.3f);
            if (d != null) d.Skip();
            Object.Destroy(camGo); rec.ClearCanvases();
            yield return null;
        }

        /// <summary>A race with the pilot: recording starts `lead` s after the start (or at the countdown); captions change evenly.</summary>
        IEnumerator RaceSegment(DemoRecorder rec, string id, float seconds, string[] caps, float lead = 3f, bool fromCountdown = false, System.Action<GameManager> before = null, bool end = true, bool waitSlide = false)
        {
            yield return StartRace(id, before);
            if (fromCountdown) yield return rec.Skip(40f, () => rs.Race.State == RaceState.Countdown);
            else { yield return rec.Skip(40f, () => rs.Race.State == RaceState.Racing); yield return rec.Skip(lead); }
            if (waitSlide) yield return rec.Skip(30f, () => Mathf.Abs(rs.PlayerCar.SlipAngleDeg) > 14f && rs.PlayerCar.SpeedKmh > 25f);   // start on a drift
            int n = caps.Length / 2, shown = -1;
            System.Action<float> each = t =>
            {
                int k = Mathf.Min(n - 1, (int)(t / seconds * n));
                if (k != shown) { shown = k; rec.Caption(caps[2 * k], caps[2 * k + 1]); }
            };
            each(0f); rec.Music(id);
            yield return rec.FadeIn(0.3f);
            yield return rec.Hold(seconds * 0.5f, t => each(t));
            rec.Snapshot("full_" + id);
            yield return rec.Hold(seconds * 0.5f, t => each(seconds * 0.5f + t));
            Debug.Log("DEMOFULL " + id + " frames=" + rec.Frames + " score=" + (rs.Score != null ? rs.Score.FinalScore.ToString("0") : "-") + " flicks=" + pilot.Flicks
                      + " slide=" + (pilot.SlideTime / Mathf.Max(0.01f, pilot.DriveTime)).ToString("P0") + " pos=" + rs.Race.PlayerPosition);
            yield return rec.FadeOut(0.3f);
            if (end) yield return EndRace();
        }

        static void Progressed(GameManager gm)
        {
            gm.Career.Data.money = 60000; gm.Career.Data.rep = 400;
            string[] ids = { GameIds.Race01, GameIds.Race02, GameIds.Race03, GameIds.Race04, GameIds.Race05, GameIds.Race06, GameIds.Race07 };
            int[] medals = { 3, 2, 2, 1, 0, 0, 0 };
            for (int i = 0; i < ids.Length; i++)
            {
                if (!gm.Career.Data.unlockedRaces.Contains(ids[i])) gm.Career.Data.unlockedRaces.Add(ids[i]);
                if (medals[i] > 0) gm.Career.Data.records.Add(new RaceRecord { raceId = ids[i], medal = medals[i] });
            }
        }

        /// <summary>The whole demo, about 2.5 minutes: story, menus, garage and tuning, all seven events, results, endings.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator Demo_Full()
        {
            DemoPilot.Defaults();
            string mp4 = Path.Combine(OutDir, "touge_demo.mp4");
            using (var rec = new DemoRecorder(mp4))
            {
                curRec = rec;
                var camGo = new GameObject("cam") { tag = "MainCamera" }; var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = Color.black;
                rec.Music("");
                rec.Card("TOUGE DRIFT: NIHON", "2D ДРИФТ-ГОНКИ НА ЯПОНСЬКИХ ГОРАХ\n\nUNITY 6 · URP 2D · PIXEL ART 480×270");
                yield return rec.Hold(4f); rec.Snapshot("full_title");
                yield return rec.FadeOut(); rec.Card(null); Object.Destroy(camGo); yield return null;

                yield return DialogueSegment(rec, "prologue", new[] { 0, 1, 3 }, "СЮЖЕТ: ВІЗУАЛЬНА НОВЕЛА", "ГАРАЖ БАТЬКА І БОРГ 60 000 ¥");
                yield return MenuSegment<MainMenuUI>(rec, 4f, "КАР'ЄРА: 7 ПОДІЙ, 4 АКТИ", "ДРИФТ, СПРИНТ, НА ЧАС, ТАНДЕМ",
                    m => Click("ПРОДОВЖИТИ"), gm => { gm.Career.SetFlag("story_prologue"); Progressed(gm); }, "full_events");
                yield return MenuSegment<GarageUI>(rec, 3.5f, "ГАРАЖ: 5 ЯПОНСЬКИХ АВТО", "ВИБІР, ТЮНІНГ, ФАРБА, РЕМОНТ", null, Progressed, "full_garage");
                yield return MenuSegment<GarageUI>(rec, 5f, "ТЮНІНГ: 38 ДЕТАЛЕЙ", "КОЖНА ЗМІНЮЄ ФІЗИКУ АВТО", g => Click("ТЮНІНГ"), Progressed, "full_tuning");
                yield return MenuSegment<GarageUI>(rec, 3.5f, "ФАРБИ І ТРОФЕЇ", "КОЛІР СУПЕРНИКА ЗА ПЕРЕМОГУ", g => { Click("ТЮНІНГ"); Click("ФАРБА"); }, gm =>
                {
                    Progressed(gm);
                    gm.Career.Data.achievements.Add(CosmeticData.SpiritKey(GameIds.RivalKenji)); gm.Career.Data.achievements.Add(CosmeticData.SpiritKey(GameIds.RivalBoss));
                    gm.Tuning.BuyAndApplyPaint(gm.SelectedCarId ?? GameIds.CarAe86, "paint_r_kenji");
                }, "full_paint");
                yield return MenuSegment<GarageUI>(rec, 3.5f, "ПОШКОДЖЕННЯ: 4 ЗОНИ + МОТОР", "ГІРШЕ КЕРМО, РЕМОНТ ЗА ГРОШІ", null, gm =>
                {
                    Progressed(gm);
                    TougeDrift.Settings.SettingsManager.Current.damageMode = (int)DamageRules.Mode.Normal;
                    gm.Tuning.DamageOf(gm.SelectedCarId ?? GameIds.CarAe86).CopyFrom(new DamageState { front = 0.8f, left = 0.4f, rear = 0.2f, engine = 0.6f, pull = 0.3f });
                }, "full_damage");

                yield return RaceSegment(rec, GameIds.Race01, 8f, new[] { "ГОРА ХАРУКА, СУТІНКИ", "ДРИФТ НА БАЛИ: КУТ × ШВИДКІСТЬ" }, 0f, true, null, false);
                yield return rec.Skip(60f, () => rs.Race.RaceTime > 25f && Mathf.Abs(rs.PlayerCar.SlipAngleDeg) > 14f && rs.PlayerCar.SpeedKmh > 25f);
                {
                    float seg = 15f; int shown = -1;
                    string[] caps = { "КЕНДЗІ ЇДЕ ПОПЕРЕДУ", "ДРИФТ ПОРУЧ З НИМ: БАЛИ ×1.2", "ЛАНЦЮГ ЗАНОСІВ: МНОЖНИК РОСТЕ", "УДАР ОБ СТІНУ - ВТРАТА ЛАНЦЮГА", "ШКАЛА \"ДУХ\" СУПЕРНИКА", "ТАНЕ ВІД ТВОЇХ БАЛІВ" };
                    System.Action<float> each = t => { int k = Mathf.Min(2, (int)(t / seg * 3f)); if (k != shown) { shown = k; rec.Caption(caps[2 * k], caps[2 * k + 1]); } };
                    each(0f);
                    yield return rec.FadeIn(0.3f); yield return rec.Hold(seg * 0.5f, each); rec.Snapshot("full_race_01_drift"); yield return rec.Hold(seg * 0.5f, t => each(seg * 0.5f + t)); yield return rec.FadeOut(0.3f);
                    Debug.Log("DEMOFULL race_01 drift part score=" + rs.Score.FinalScore.ToString("0") + " slide=" + (pilot.SlideTime / Mathf.Max(0.01f, pilot.DriveTime)).ToString("P0"));
                }
                yield return rec.Skip(400f, () => rs.Race.State == RaceState.Finish);
                yield return rec.Skip(2.5f);
                rec.Caption("РЕЗУЛЬТАТИ: МЕДАЛЬ, ¥, REP", "КЕНДЗІ ПОБИТО: НОВА ПОДІЯ");
                yield return rec.FadeIn(0.3f); yield return rec.Hold(3f); rec.Snapshot("full_results"); yield return rec.Hold(3f); yield return rec.FadeOut(0.3f);
                yield return EndRace();

                yield return RaceSegment(rec, GameIds.Race02, 10f, new[] { "ПОРТ ДАЙКОКУ, НІЧ", "3 РАУНДИ ДРИФТУ ПО 75 С", "АЙКО ЗАДАЄ УМОВИ", "ЛИШЕ ЛІВІ ЗАНОСИ, КУТ 30-50°" }, 3f, false, null, true, true);
                yield return RaceSegment(rec, GameIds.Race03, 12f, new[] { "ШУТО-ХАЙВЕЙ, ДОЩ", "СПРИНТ ПРОТИ 3 СУПЕРНИКІВ", "AI: ТРАЄКТОРІЯ, ГАЛЬМУВАННЯ", "РЮ ОПИРАЄТЬСЯ: +3-6% ТЕМПУ" }, 2f);
                yield return RaceSegment(rec, GameIds.Race04, 9f, new[] { "СКЛАД ЕБІСУ, ДЕНЬ", "ЗАЇЗД НА ЧАС: 3 КОЛА", "ПРИВИД ГОРО НА ТРАСІ", "\"ТИША\": ХОВАЄ ПРИЛАДИ" }, 4f, false, null, true, true);
                yield return RaceSegment(rec, GameIds.Race05, 15f, new[] { "БОС: СІРО \"ПРИВИД\"", "ТАНДЕМ ВГОРУ І ВНИЗ", "ТУМАН НА СВІТАНКУ", "ВИДНО ЛИШЕ ЙОГО ФАРУ" }, 2f, false, null, true, true);
                yield return RaceSegment(rec, GameIds.Race06, 8f, new[] { "АКТ IV: ПЕРЕВАЛ АКЕНО", "ТАНДЕМ З ЮНОЮ: ТИ ВЕДЕШ" }, 3f, false, null, true, true);
                yield return RaceSegment(rec, GameIds.Race07, 12f, new[] { "ФІНАЛ: БУДМАЙДАНЧИК КУРОРТУ", "КАЙТО І БРИГАДА", "ВОНИ ТАРАНЯТЬ", "ПОШКОДЖЕННЯ ВИДНО НА АВТО" }, 3f);

                yield return DialogueSegment(rec, "ending_legacy", new[] { 0, 1 }, "3 КІНЦІВКИ ЗАЛЕЖАТЬ ВІД БОРГУ", "7 КАСЕТ ДАЙСУКЕ НА ТРАСАХ");

                camGo = new GameObject("cam") { tag = "MainCamera" }; cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = Color.black;
                rec.Caption(null); rec.Card("TOUGE DRIFT: NIHON", "ДЯКУЮ ЗА УВАГУ"); rec.Music("");
                yield return rec.FadeIn(0.4f); yield return rec.Hold(4f); rec.Snapshot("full_end"); yield return rec.FadeOut(0.6f);
                Object.Destroy(camGo);
                curRec = null;
                Debug.Log("DEMOFULL done frames=" + rec.Frames + " seconds=" + (rec.Frames / (float)DemoRecorder.Fps).ToString("0.0"));
            }
            Assert.IsTrue(File.Exists(mp4));
            Assert.IsTrue(File.Exists(Path.ChangeExtension(mp4, ".wav")), "soundtrack rendered");
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator Demo_Clip()
        {
            using (var rec = new DemoRecorder(Path.Combine(OutDir, "demo_clip.mp4")))
            {
                rec.Card("TOUGE DRIFT: NIHON", "2D ДРИФТ-ГОНКИ · UNITY 6");
                var camGo = new GameObject("cam") { tag = "MainCamera" }; var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = Color.black;
                yield return rec.Hold(2f); rec.Snapshot("clip_title");
                yield return rec.FadeOut(); rec.Card(null); Object.Destroy(camGo);
                yield return MenuSegment<GarageUI>(rec, 2f, "ГАРАЖ", "5 АВТО, ТЮНІНГ, РЕМОНТ", null, null, "clip_garage");
                yield return StartRace(GameIds.Race01);
                yield return rec.Skip(30f, () => rs.Race.State == RaceState.Racing);
                yield return rec.Skip(4f);
                rec.Caption("ГОРА ХАРУКА: ДРИФТ НА БАЛИ", "КЕНДЗІ ПОРУЧ: БАЛИ ×1.2");
                yield return rec.FadeIn(0.3f);
                yield return rec.Hold(1f); rec.Snapshot("clip_race_a");
                yield return rec.Hold(5f); rec.Snapshot("clip_race_b");
                Debug.Log("DEMOCLIP frames=" + rec.Frames + " score=" + rs.Score.FinalScore.ToString("0") + " slide=" + (pilot.SlideTime / Mathf.Max(0.01f, pilot.DriveTime)).ToString("P0"));
                yield return rec.FadeOut();
                yield return EndRace();
            }
            Assert.IsTrue(File.Exists(Path.Combine(OutDir, "demo_clip.mp4")));
        }
    }
}
#endif
