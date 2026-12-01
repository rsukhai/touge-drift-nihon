using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TougeDrift.Core;
using TougeDrift.Settings;

namespace TougeDrift.UI
{
    /// <summary>Settings: steering feel, assists (drift assist, ABS / TCS analogues), volumes, quality, key rebinding (keyboard), reset to defaults.</summary>
    public class SettingsScreen : MonoBehaviour
    {
        Canvas canvas; RectTransform list; GameSettings st; bool rebinding; PixelText hint;
        int page; readonly string[] pages = { "КЕРУВАННЯ", "ЗВУК І ГРАФІКА", "КЛАВІШІ", "ЛАБОРАТОРІЯ" };

        void Start()
        {
            GameManager.Ensure(); PlayerControls.Ensure(); st = SettingsManager.Current;
            canvas = UIFactory.CreateCanvas("Settings");
            var bg = UIFactory.Box(canvas.transform, UIFactory.Ink, "bg"); UIFactory.Stretch(bg.rectTransform);
            var bs = UIAssets.Sprite("bg_sakura"); if (bs != null) { bg.sprite = bs; bg.color = new Color(1, 1, 1, 0.45f); }
            var panel = UIFactory.Panel(canvas.transform); UIFactory.At(panel.rectTransform, 24, 16, 432, 238);
            UIFactory.At(UIFactory.Label(panel.transform, "НАЛАШТУВАННЯ", 1, TextAnchor.UpperLeft, UIFactory.Pink, true), 10, 9, 300, 16);
            var tabs = UIFactory.Rect("tabs", panel.transform); UIFactory.At(tabs, 10, 28, 412, 16); UIFactory.HList(tabs, 3f);
            for (int i = 0; i < pages.Length; i++) { int p = i; UIFactory.MakeButton(tabs, pages[i], () => { page = p; Rebuild(); }, 98, 14, i == 0); }
            list = UIFactory.Rect("list", panel.transform); UIFactory.At(list, 10, 48, 412, 164); UIFactory.VList(list, 2f);
            hint = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperLeft, UIFactory.Gold), 10, 218, 300, 10);
            var back = UIFactory.MakeButton(panel.transform, "НАЗАД", () => { SettingsManager.Save(); SceneLoader.Load(SceneLoader.MainMenu); }, 80, 14, true); UIFactory.At(back.GetComponent<RectTransform>(), 342, 216, 80, 14);
            Rebuild();
        }

        Slider SliderRow(string label, float min, float max, float v, System.Action<float> set)
        {
            var row = UIFactory.Rect("row", list); row.sizeDelta = new Vector2(412, 14); UIFactory.HList(row, 6f);
            var l = UIFactory.Label(row, label, 1, TextAnchor.MiddleLeft); l.rectTransform.sizeDelta = new Vector2(190, 14); l.gameObject.AddComponent<LayoutElement>().preferredWidth = 190; l.wrap = false;
            var val = UIFactory.Label(row, v.ToString("0.00"), 1, TextAnchor.MiddleRight, UIFactory.Gold); val.rectTransform.sizeDelta = new Vector2(40, 14); val.gameObject.AddComponent<LayoutElement>().preferredWidth = 40;
            var s = UIFactory.MakeSlider(row, min, max, v, 160, x => { set(x); val.Text = x.ToString("0.00"); SettingsManager.ApplyAudio(); });
            return s;
        }

        Button ToggleRow(string label, bool v, System.Action<bool> set)
        {
            Button b = null;
            b = UIFactory.MakeButton(list, label + ": " + (v ? "УВІМК" : "ВИМК"), () => { v = !v; set(v); UIFactory.SetButtonText(b, label + ": " + (v ? "УВІМК" : "ВИМК")); }, 412, 14);
            return b;
        }

        void Rebuild()
        {
            for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
            Selectable first = null;
            if (page == 0)
            {
                first = SliderRow("ЧУТЛИВІСТЬ КЕРМА", 0.5f, 1.5f, st.steerSensitivity, v => st.steerSensitivity = v);
                SliderRow("МЕРТВА ЗОНА СТІКА", 0f, 0.35f, st.steerDeadzone, v => st.steerDeadzone = v);
                SliderRow("ЗГЛАДЖУВАННЯ КЕРМА", 0f, 1f, st.steerSmoothing, v => st.steerSmoothing = v);
                SliderRow("ПОВЕРНЕННЯ КЕРМА", 0.5f, 2f, st.steerReturn, v => st.steerReturn = v);
                SliderRow("ДОПОМОГА ДРИФТУ", 0f, 1f, st.driftAssist, v => st.driftAssist = v);
                ToggleRow("ABS (АНАЛОГ)", st.abs, v => st.abs = v);
                ToggleRow("TCS (КОНТРОЛЬ ТЯГИ)", st.tcs, v => st.tcs = v);
                var lv = Difficulty.Names;
                Button lb = null; lb = UIFactory.MakeButton(list, "СКЛАДНІСТЬ: " + lv[Mathf.Clamp(st.difficulty, 0, 2)], () => { st.difficulty = (Mathf.Clamp(st.difficulty, 0, 2) + 1) % 3; UIFactory.SetButtonText(lb, "СКЛАДНІСТЬ: " + lv[st.difficulty]); }, 412, 14);
                var dn = DamageRules.ModeNames;
                Button db = null; db = UIFactory.MakeButton(list, "ПОШКОДЖЕННЯ: " + dn[Mathf.Clamp(st.damageMode, 0, 2)], () => { st.damageMode = (Mathf.Clamp(st.damageMode, 0, 2) + 1) % 3; UIFactory.SetButtonText(db, "ПОШКОДЖЕННЯ: " + dn[st.damageMode]); }, 412, 14);
                UIFactory.MakeButton(list, "СКИНУТИ ДО СТАНДАРТНИХ", () => { st.ApplyPreset(ControlPreset.Drift); Rebuild(); }, 412, 14);
            }
            else if (page == 1)
            {
                first = SliderRow("ЗАГАЛЬНА ГУЧНІСТЬ", 0f, 1f, st.masterVolume, v => st.masterVolume = v);
                SliderRow("ДВИГУН", 0f, 1f, st.engineVolume, v => st.engineVolume = v);
                SliderRow("ЕФЕКТИ (ШИНИ, УДАРИ)", 0f, 1f, st.sfxVolume, v => st.sfxVolume = v);
                SliderRow("МУЗИКА", 0f, 1f, st.musicVolume, v => st.musicVolume = v);
                string[] q = { "НИЗЬКА", "СЕРЕДНЯ", "ВИСОКА" };
                Button b = null; b = UIFactory.MakeButton(list, "ЯКІСТЬ: " + q[Mathf.Clamp(st.quality, 0, 2)], () => { st.quality = (st.quality + 1) % 3; SettingsManager.ApplyQuality(); UIFactory.SetButtonText(b, "ЯКІСТЬ: " + q[st.quality]); }, 412, 14);
            }
            else if (page == 3)
            {
                var gm = GameManager.Instance; string car = gm.SelectedCarId ?? "car_ae86";
                first = UIFactory.MakeButton(list, "ВІДКРИТИ ЛАБОРАТОРІЮ КЕРУВАННЯ ДЛЯ " + car.Replace("car_", "").ToUpperInvariant(), () => HandlingLab.Create(canvas.transform, car, TougeDrift.Vehicle.HandlingStore.Load(car), null).Open(), 412, 14, true);
                UIFactory.At(UIFactory.Label(list, "У ГОНЦІ НАТИСНИ F1: ПОВЗУНКИ ПРАЦЮЮТЬ НАЖИВО, МЕТРИКИ КУТА І ШВИДКОСТІ ВИДНО ЗВЕРХУ.", 1, TextAnchor.UpperLeft, UIFactory.Dim), 0, 0, 412, 24);
                ToggleRow("ГАЗ АВТО", st.autoThrottle, v => st.autoThrottle = v);
                ToggleRow("ТЮНІНГ БЕЗКОШТОВНИЙ (DEBUG)", st.freeTuning, v => st.freeTuning = v);
                string[] sch = { "КЛАВІАТУРА + ГЕЙМПАД", "ТІЛЬКИ КЛАВІАТУРА (WASD+SPACE)", "ТІЛЬКИ ГЕЙМПАД" };
                Button sb = null; sb = UIFactory.MakeButton(list, "СХЕМА ВВОДУ: " + sch[st.inputScheme], () => { st.inputScheme = (st.inputScheme + 1) % 3; UIFactory.SetButtonText(sb, "СХЕМА ВВОДУ: " + sch[st.inputScheme]); }, 412, 14);
            }
            else
            {
                foreach (var kv in PlayerControls.Rebindable)
                {
                    var act = kv.Value; Button b = null;
                    b = UIFactory.MakeButton(list, kv.Key.ToUpperInvariant() + "   [" + PlayerControls.KeyName(act).ToUpperInvariant() + "]", () =>
                    {
                        if (rebinding) return; rebinding = true; hint.Text = "НАТИСНИ КЛАВІШУ (ESC - СКАСУВАТИ)";
                        PlayerControls.Rebind(act, ok => { rebinding = false; hint.Text = ok ? "ЗБЕРЕЖЕНО" : "СКАСОВАНО"; Rebuild(); });
                    }, 412, 13);
                    if (first == null) first = b;
                }
                UIFactory.MakeButton(list, "СКИНУТИ КЛАВІШІ", () => { PlayerControls.ResetOverrides(); Rebuild(); }, 412, 13);
            }
            SettingsManager.Save();
            UIFactory.Select(first != null ? first : list.GetComponentInChildren<Selectable>());
        }
    }
}
