using UnityEngine;
using UnityEngine.InputSystem;
using TougeDrift.Race;
using TougeDrift.Settings;
using TougeDrift.Vehicle;

namespace TougeDrift.UI
{
    /// <summary>Small always-on (Editor / development builds) status line: is input reaching the car? Toggle with F3.</summary>
    public class InputDebugOverlay : MonoBehaviour
    {
        public RaceSession session; public bool visible = true; GUIStyle style;

        void Update() { var kb = Keyboard.current; if (kb != null && kb.f3Key.wasPressedThisFrame) visible = !visible; }

        void OnGUI()
        {
            if (!visible || session == null || session.PlayerCar == null) return;
            if (style == null) { style = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = Color.yellow } }; }
            var c = session.PlayerCar; var pi = c.GetComponent<PlayerInput2D>();
            string src = c.InputSource != null ? c.InputSource.GetType().Name : "NONE";
            var map = PlayerControls.Map;
            string t = "ВВІД gas/steer/hb = " + (pi != null ? pi.Throttle.ToString("0.0") + "/" + pi.Steer.ToString("0.00") + "/" + pi.Handbrake.ToString("0.0") : "-")
                + " | керує: " + src + " | locked=" + c.inputLocked + " | race=" + (session.Race != null ? session.Race.State.ToString() : "-")
                + " | actions=" + (map != null && map.enabled ? "ON" : "OFF") + " | focus=" + Application.isFocused + " | kb=" + (Keyboard.current != null) + " pad=" + (Gamepad.current != null)
                + " | v=" + Mathf.RoundToInt(c.SpeedKmh) + " кут=" + Mathf.RoundToInt(c.SlipAngleDeg) + " | timeScale=" + Time.timeScale;
            GUI.Label(new Rect(6, Screen.height - 20, Screen.width, 20), t, style);
        }
    }
}
