using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TougeDrift.Core;
using TougeDrift.Race;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests
{
    /// <summary>The REAL user path: MainMenu scene -> prologue dialogue -> start event -> Race scene, then injected keyboard / gamepad input must move and turn the car.</summary>
    public class RealPathInputTests
    {
        readonly System.Collections.Generic.List<InputDevice> devices = new System.Collections.Generic.List<InputDevice>();
        T Device<T>() where T : InputDevice { var d = InputSystem.AddDevice<T>(); devices.Add(d); return d; }

        /// <summary>These tests load MainMenu -> Race with LoadSceneMode.Single, which replaces the test runner's scene; without this the
        /// Race scene (HUD, pause menu, cars) stayed loaded and the next tests ran inside it (UiTests counted its buttons).</summary>
        [UnityTearDown]
        public IEnumerator LeaveNoScenesOrDevices()
        {
            Time.timeScale = 1f;
            foreach (var d in devices) if (d != null && d.added) InputSystem.RemoveDevice(d);
            devices.Clear();
            var empty = SceneManager.CreateScene("AfterRealPath_" + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s != empty && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
            }
            yield return null;
        }

        static void Log(string stage, RaceSession rs)
        {
            var c = rs != null ? rs.PlayerCar : null; var pi = c != null ? c.GetComponent<PlayerInput2D>() : null;
            Debug.Log("PATH " + stage + " | session=" + (rs != null) + " car=" + (c != null) + " isPlayerInput=" + (pi != null) + " source=" + (c != null && c.InputSource != null ? c.InputSource.GetType().Name : "null")
                + " bodyType=" + (c != null ? c.Body.bodyType.ToString() : "-") + " simulated=" + (c != null && c.Body.simulated) + " locked=" + (c != null && c.inputLocked)
                + " state=" + (rs != null && rs.Race != null ? rs.Race.State.ToString() : "-") + " in(th/st/hb)=" + (pi != null ? pi.Throttle.ToString("0.0") + "/" + pi.Steer.ToString("0.00") + "/" + pi.Handbrake.ToString("0.0") : "-")
                + " spd=" + (c != null ? c.SpeedKmh.ToString("0") : "-") + " rot=" + (c != null ? c.Body.rotation.ToString("0") : "-") + " timeScale=" + Time.timeScale);
        }

        [SetUp]
        public void Focus()
        {   // batch runs have no focused Game view: let all devices deliver input anyway
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        IEnumerator ToRace(Keyboard kb)
        {
            var gm = GameManager.Ensure(); gm.ResetSaveForTests();           // fresh profile: prologue will show
            yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null; yield return null;
            Debug.Log("PATH menu loaded, timeScale=" + Time.timeScale + " dialogue=" + (Object.FindFirstObjectByType<TougeDrift.UI.DialogueScreen>() != null));
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Escape)); yield return null; yield return null; yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
            Debug.Log("PATH focus=" + Application.isFocused + " kbEnabled=" + kb.enabled + " esc=" + kb.escapeKey.isPressed); Debug.Log("PATH after skip, timeScale=" + Time.timeScale + " dialogue=" + (Object.FindFirstObjectByType<TougeDrift.UI.DialogueScreen>() != null));
            Assert.AreEqual(1f, Time.timeScale, "dialogue must release the game");
            gm.StartRace("race_01_touge_down");
            yield return null; yield return null; yield return null;
            Time.timeScale = 4f; Time.maximumDeltaTime = 0.2f;
            var rs = Object.FindFirstObjectByType<RaceSession>(); Log("race scene loaded", rs);
            Assert.IsNotNull(rs); Assert.IsNull(rs.Error, rs.Error);
            float t0 = Time.time; while (rs.Race.State != RaceState.Racing && Time.time - t0 < 20f) yield return null;
            Log("racing", rs);
            Assert.AreEqual(RaceState.Racing, rs.Race.State);
        }

        /// <summary>Simulates Play #2 with domain reload disabled: actions disabled by the Input System on exit, statics still set.</summary>
        [UnityTest]
        public IEnumerator SecondPlaySessionKeepsInputAlive()
        {
            var kb = Device<Keyboard>();
            TougeDrift.Settings.PlayerControls.Ensure();
            Assert.IsTrue(TougeDrift.Settings.PlayerControls.Map.enabled, "play 1: actions enabled");
            TougeDrift.Settings.PlayerControls.Map.Disable();                       // what leaving Play Mode does to the static map
            Assert.IsFalse(TougeDrift.Settings.PlayerControls.Throttle.enabled);
            TougeDrift.Settings.PlayerControls.Ensure();                           // old behaviour: early return -> dead input
            Assert.IsTrue(TougeDrift.Settings.PlayerControls.Throttle.enabled, "Ensure() re-enables a disabled static map");
            StaticReset.RunForTests();                                              // play 2 start: all statics reset
            Assert.IsNull(TougeDrift.Settings.PlayerControls.Map);
            yield return ToRace(kb);
            var rs = Object.FindFirstObjectByType<RaceSession>(); var c = rs.PlayerCar;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W)); InputSystem.Update();
            float t0 = Time.time; while (Time.time - t0 < 4f) yield return null;
            Log("play #2: W held 4s", rs); Assert.Greater(c.SpeedKmh, 20f, "input alive in the 2nd play session");
            InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update();
            Time.timeScale = 1f; InputSystem.RemoveDevice(kb);
        }

        [UnityTest]
        public IEnumerator KeyboardDrivesTheCar()
        {
            var kb = Device<Keyboard>();
            yield return ToRace(kb);
            var rs = Object.FindFirstObjectByType<RaceSession>(); var c = rs.PlayerCar;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W)); InputSystem.Update();
            float t0 = Time.time; while (Time.time - t0 < 4f) yield return null;
            Log("W held 4s", rs); Assert.Greater(c.SpeedKmh, 20f, "W accelerates");
            float rot0 = c.Body.rotation;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W, Key.A)); InputSystem.Update();
            t0 = Time.time; while (Time.time - t0 < 1.5f) yield return null;
            Log("W+A 1.5s", rs); Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(rot0, c.Body.rotation)), 8f, "A turns");
            float v = c.SpeedKmh;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W, Key.D, Key.Space)); InputSystem.Update();
            t0 = Time.time; while (Time.time - t0 < 1f) yield return null;
            Log("W+D+Space 1s", rs); Assert.Greater(c.Handbrake, 0.5f, "Space = handbrake");
            InputSystem.QueueStateEvent(kb, new KeyboardState()); InputSystem.Update();
            Time.timeScale = 1f; InputSystem.RemoveDevice(kb);
        }

        [UnityTest]
        public IEnumerator GamepadDrivesTheCar()
        {
            var kb = Device<Keyboard>(); var pad = Device<Gamepad>();
            yield return ToRace(kb);
            var rs = Object.FindFirstObjectByType<RaceSession>(); var c = rs.PlayerCar;
            InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1f, leftStick = new Vector2(0f, 0f) }); InputSystem.Update();
            float t0 = Time.time; while (Time.time - t0 < 4f) yield return null;
            Log("RT 4s", rs); Assert.Greater(c.SpeedKmh, 20f, "RT accelerates");
            float rot0 = c.Body.rotation;
            InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1f, leftStick = new Vector2(-1f, 0f) }); InputSystem.Update();
            t0 = Time.time; while (Time.time - t0 < 1.5f) yield return null;
            Log("RT+stick left", rs); Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(rot0, c.Body.rotation)), 8f, "stick turns");
            InputSystem.QueueStateEvent(pad, new GamepadState()); InputSystem.Update();
            Time.timeScale = 1f; InputSystem.RemoveDevice(pad); InputSystem.RemoveDevice(kb);
        }
    }
}
