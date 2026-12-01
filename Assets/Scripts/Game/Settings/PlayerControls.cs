using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace TougeDrift.Settings
{
    /// <summary>The single shared input map (keyboard + gamepad). Keyboard bindings can be rebound; overrides are stored as JSON in GameSettings.</summary>
    public static class PlayerControls
    {
        public static InputAction Throttle, Brake, SteerLeft, SteerRight, SteerAxis, Handbrake, ClutchKick, Reset, Pause, Confirm, Back;
        static InputActionMap map;
        public static readonly List<KeyValuePair<string, InputAction>> Rebindable = new List<KeyValuePair<string, InputAction>>();

        public static InputActionMap Map { get { return map; } }

        /// <summary>Domain reload may be disabled (Enter Play Mode Options): drop the old map so the next Ensure() rebuilds and enables it.</summary>
        internal static void ResetStatics()
        {
            if (map != null) { try { map.Disable(); map.Dispose(); } catch (System.Exception) { } }
            map = null; Rebindable.Clear();
        }

        public static void Ensure()
        {
            if (map != null) { if (!map.enabled) map.Enable(); return; }
            map = new InputActionMap("Drive");
            Throttle = Axis("Газ", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/rightTrigger");
            Brake = Axis("Гальмо / задній", "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/leftTrigger");
            SteerLeft = Btn("Вліво", "<Keyboard>/a", "<Keyboard>/leftArrow");
            SteerRight = Btn("Вправо", "<Keyboard>/d", "<Keyboard>/rightArrow");
            SteerAxis = map.AddAction("SteerAxis", InputActionType.Value, "<Gamepad>/leftStick/x"); SteerAxis.expectedControlType = "Axis";
            Handbrake = Axis("Ручник", "<Keyboard>/space", "<Gamepad>/buttonSouth", "<Gamepad>/buttonEast");
            ClutchKick = Btn("Clutch kick", "<Keyboard>/leftShift", "<Gamepad>/buttonWest");
            Reset = Btn("Скидання (утримувати)", "<Keyboard>/r", "<Gamepad>/select");
            Pause = Btn("Пауза", "<Keyboard>/escape", "<Gamepad>/start");
            Confirm = map.AddAction("Confirm", InputActionType.Button, "<Keyboard>/enter"); Confirm.AddBinding("<Gamepad>/buttonSouth");
            Back = map.AddAction("Back", InputActionType.Button, "<Keyboard>/escape"); Back.AddBinding("<Gamepad>/buttonEast");
            LoadOverrides();
            map.Enable();
        }

        static InputAction Axis(string label, params string[] paths)
        {
            var a = map.AddAction(label, InputActionType.Value); a.expectedControlType = "Axis";
            foreach (var p in paths) a.AddBinding(p);
            Rebindable.Add(new KeyValuePair<string, InputAction>(label, a));
            return a;
        }

        static InputAction Btn(string label, params string[] paths)
        {
            var a = map.AddAction(label, InputActionType.Button);
            foreach (var p in paths) a.AddBinding(p);
            Rebindable.Add(new KeyValuePair<string, InputAction>(label, a));
            return a;
        }

        public static int KeyboardBindingIndex(InputAction a)
        {
            for (int i = 0; i < a.bindings.Count; i++) if (a.bindings[i].path.StartsWith("<Keyboard>")) return i;
            return 0;
        }

        public static string KeyName(InputAction a) { return a.GetBindingDisplayString(KeyboardBindingIndex(a)); }

        public static void SaveOverrides()
        {
            if (map == null) return;
            SettingsManager.Current.bindingsJson = map.SaveBindingOverridesAsJson();
            SettingsManager.Save();
        }

        static void LoadOverrides()
        {
            string json = SettingsManager.Current.bindingsJson;
            if (!string.IsNullOrEmpty(json)) { try { map.LoadBindingOverridesFromJson(json); } catch (System.Exception) { } }
        }

        public static void ResetOverrides() { if (map == null) return; map.RemoveAllBindingOverrides(); SaveOverrides(); }

        public static void Rebind(InputAction a, System.Action<bool> done)
        {
            map.Disable();
            a.PerformInteractiveRebinding(KeyboardBindingIndex(a))
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(op => { op.Dispose(); map.Enable(); SaveOverrides(); done(true); })
                .OnCancel(op => { op.Dispose(); map.Enable(); done(false); })
                .Start();
        }
    }
}
