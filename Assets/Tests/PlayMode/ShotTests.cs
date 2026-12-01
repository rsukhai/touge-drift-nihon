using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Race;
using TougeDrift.UI;

namespace TougeDrift.Tests
{
    /// <summary>Screenshots of the 5 tracks in play (HUD included) and of the menus. Graphics mode only: -testCategory Shots.</summary>
    [Category("Shots")]
    public class ShotTests
    {
        static readonly string[] Ids = { GameIds.Race01, GameIds.Race02, GameIds.Race03, GameIds.Race04, GameIds.Race05 };

        IEnumerator Track(string id, System.Action<GameManager> before = null, string shot = null)
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests();
            if (before != null) before(gm);
            var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = id; rs.autoDrive = true;
            yield return null; yield return null;
            Assert.IsNull(rs.Error, rs.Error);
            Time.timeScale = 4f; Time.maximumDeltaTime = 0.2f;
            float t0 = Time.time;
            while (Time.time - t0 < 9f) yield return null;
            Time.timeScale = 1f;
            yield return null; yield return null;
            ShotUtil.Capture((shot ?? id) + "_play");
            Time.timeScale = 4f; t0 = Time.time; while (Time.time - t0 < 14f) yield return null; Time.timeScale = 1f;
            yield return null; yield return null;
            LogUi(rs, (shot ?? id) + "_play2");
            ShotUtil.Capture((shot ?? id) + "_play2");
            Object.Destroy(go); yield return null;
        }

        /// <summary>What the HUD looks like at capture time (the shot converts overlay canvases, so a missing HUD in a PNG needs this to tell why).</summary>
        static void LogUi(RaceSession rs, string name)
        {
            var sb = new System.Text.StringBuilder("SHOTUI " + name + " state=" + rs.Race.State + " cam=" + (Camera.main != null ? Camera.main.orthographicSize.ToString("0.00") + "/near " + Camera.main.nearClipPlane + "/z " + Camera.main.transform.position.z : "null"));
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) sb.Append(" | " + c.name + " on=" + c.enabled + "/" + c.gameObject.activeInHierarchy + " mode=" + c.renderMode + " order=" + c.sortingOrder);
            Debug.Log(sb.ToString());
        }

        [UnityTest] public IEnumerator Shot_Race01() { yield return Track(Ids[0]); }
        [UnityTest] public IEnumerator Shot_Race02() { yield return Track(Ids[1]); }
        [UnityTest] public IEnumerator Shot_Race03() { yield return Track(Ids[2]); }
        [UnityTest] public IEnumerator Shot_Race04() { yield return Track(Ids[3]); }
        [UnityTest] public IEnumerator Shot_Race05() { yield return Track(Ids[4]); }
        [UnityTest] public IEnumerator Shot_Race06() { yield return Track(GameIds.Race06); }
        [UnityTest] public IEnumerator Shot_Race07() { yield return Track(GameIds.Race07); }

        [UnityTest]
        public IEnumerator Shot_Text()
        {
            GameManager.Ensure();
            var camGo = new GameObject("cam") { tag = "MainCamera" }; var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = new Color(0.2f, 0.2f, 0.4f);
            var canvas = UIFactory.CreateCanvas("t");
            var l = UIFactory.At(UIFactory.Label(canvas.transform, "ПРОДОВЖИТИ 123 HELLO", 2), 20, 20, 300, 40);
            var l2 = UIFactory.At(UIFactory.Label(canvas.transform, "0123456789", 1, TextAnchor.UpperLeft, UIFactory.White, true), 20, 80, 300, 20);
            yield return null; yield return null;
            ShotUtil.Capture("text_test");
            var cr = l.GetComponent<CanvasRenderer>();
            Debug.Log("TEXTDBG quads=" + l.DebugQuadCount + " mat=" + (cr.GetMaterial() != null ? cr.GetMaterial().name + "/" + cr.GetMaterial().shader.name : "null") + " cull=" + cr.cull + " meshVerts=" + (cr.GetMesh() != null ? cr.GetMesh().vertexCount : -1) + " depth=" + cr.absoluteDepth + " tex=" + (cr.GetMaterial() != null ? cr.GetMaterial().mainTexture : null) + " enabled=" + l.enabled + " go=" + l.gameObject.activeInHierarchy);
            Object.Destroy(canvas.gameObject); Object.Destroy(camGo);
            yield return null;
        }

        [UnityTest] public IEnumerator Shot_Dialogue() { yield return Menu<MainMenuUI>("dialogue_prologue", m => { }); }

        [UnityTest]
        public IEnumerator Shot_MainMenu()
        {
            var gm0 = GameManager.Ensure(); gm0.ResetSaveForTests(); gm0.Career.SetFlag("story_prologue");
            var camGo = new GameObject("cam") { tag = "MainCamera" }; var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = Color.black;
            var go = new GameObject("menu"); go.AddComponent<MainMenuUI>();
            yield return null; yield return null; yield return null;
            ShotUtil.Capture("menu_main");
            Object.Destroy(go); Object.Destroy(camGo);
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            yield return null;
        }

        IEnumerator Menu<T>(string name, System.Action<T> setup = null, System.Action<GameManager> before = null) where T : Component
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests(); gm.Career.Data.money = 60000; gm.Career.Data.rep = 400;
            if (before != null) before(gm);
            var camGo = new GameObject("cam") { tag = "MainCamera" }; var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = Color.black;
            var go = new GameObject("menu"); var c = go.AddComponent<T>();
            if (typeof(T) != typeof(MainMenuUI)) gm.Career.SetFlag("story_prologue");
            yield return null; yield return null;
            if (setup != null) setup(c);
            yield return null; yield return null;
            ShotUtil.Capture(name);
            Object.Destroy(go); Object.Destroy(camGo);
            foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) Object.Destroy(cv.gameObject);
            yield return null;
        }

        [UnityTest] public IEnumerator Shot_Garage() { yield return Menu<GarageUI>("garage"); }
        static void Damage(GameManager gm)
        {
            TougeDrift.Settings.SettingsManager.Current.damageMode = (int)DamageRules.Mode.Normal;
            gm.Tuning.DamageOf(gm.SelectedCarId ?? GameIds.CarAe86).CopyFrom(new DamageState { front = 0.8f, left = 0.4f, rear = 0.2f, engine = 0.6f, pull = 0.3f });
        }
        [UnityTest]
        public IEnumerator Shot_TuningPaint()
        {   // paint tab with two spirit trophies won (Kenji, Shiro) and Kenji's colour on the car
            yield return Menu<GarageUI>("tuning_paint", g =>
            {
                foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) if (b.name == "btn_ТЮНІНГ") b.onClick.Invoke();
                foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) if (b.name == "btn_ФАРБА") b.onClick.Invoke();
            }, gm =>
            {
                gm.Career.Data.achievements.Add(CosmeticData.SpiritKey(GameIds.RivalKenji)); gm.Career.Data.achievements.Add(CosmeticData.SpiritKey(GameIds.RivalBoss));
                gm.Tuning.BuyAndApplyPaint(gm.SelectedCarId ?? GameIds.CarAe86, "paint_r_kenji");
            });
        }
        [UnityTest]
        public IEnumerator Shot_Cassette()
        {   // race_01: the car on the centre line beside Daisuke's cassette, then on it (radio box with his line)
            var gm = GameManager.Ensure(); gm.ResetSaveForTests(); gm.Career.SetFlag("story_prologue");
            var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = Ids[0]; rs.autoDrive = true;
            yield return null; yield return null;
            Time.timeScale = 4f; float t0 = Time.time; while (rs.Race.State != RaceState.Racing && Time.time - t0 < 20f) yield return null; Time.timeScale = 1f;
            Assert.IsNotNull(rs.Cassette);
            int hint = -1; Vector2 c = rs.Cassette.Position, centre = rs.Race.Path.PointAt(rs.Race.Path.Progress(c, ref hint));
            rs.PlayerCar.inputLocked = true; rs.PlayerCar.Teleport(centre, rs.PlayerCar.Body.rotation); rs.Cam.Snap();
            t0 = Time.time; while (Time.time - t0 < 1.5f) yield return null;   // camera + track chunks catch up with the teleport
            ShotUtil.Capture("cassette_beside");
            rs.PlayerCar.Teleport(c, rs.PlayerCar.Body.rotation); rs.Cam.Snap();
            t0 = Time.time; while (Time.time - t0 < 1f) yield return null;
            ShotUtil.Capture("cassette_radio");
            Object.Destroy(go); yield return null;
        }
        [UnityTest] public IEnumerator Shot_GarageDamaged() { yield return Menu<GarageUI>("garage_damaged", null, Damage); }
        [UnityTest] public IEnumerator Shot_RaceDamaged() { yield return Track(Ids[0], Damage, "race01_damaged"); }
        [UnityTest] public IEnumerator Shot_Settings() { yield return Menu<SettingsScreen>("settings"); }
        [UnityTest] public IEnumerator Shot_Tuning() { yield return Menu<GarageUI>("tuning", g => { foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) if (b.name == "btn_ТЮНІНГ") b.onClick.Invoke(); }); }

        [UnityTest]
        public IEnumerator Shot_Lab()
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests(); gm.Career.SetFlag("story_prologue");
            var go = new GameObject("session"); var rs = go.AddComponent<RaceSession>(); rs.forceTrackId = GameIds.Race01; rs.autoDrive = true;
            yield return null; yield return null;
            Time.timeScale = 4f; float t0 = Time.time; while (Time.time - t0 < 8f) yield return null; Time.timeScale = 1f;
            rs.Lab.Open(); yield return null; yield return null;
            ShotUtil.Capture("lab");
            Object.Destroy(go); yield return null;
        }
    }
}
