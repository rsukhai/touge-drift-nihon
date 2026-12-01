using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TougeDrift.Core;
using TougeDrift.Settings;
using TougeDrift.Vehicle;

namespace TougeDrift.UI
{
    /// <summary>
    /// "Лабораторія керування": live sliders for the handling model, per-car save / reset, presets (Аркада / Дрифт / Сім), input scheme and auto-throttle.
    /// F1 in a race (live metrics of the player car) and Settings tab. Edits the same HandlingTuning object the car reads every physics step.
    /// </summary>
    public class HandlingLab : MonoBehaviour
    {
        string carId; HandlingTuning tune; CarController2D live; GameObject root; PixelText metrics, status;
        readonly List<Action> refresh = new List<Action>();
        public bool IsOpen { get { return root != null && root.activeSelf; } }

        struct Def { public string label; public float min, max; public Func<HandlingTuning, float> get; public Action<HandlingTuning, float> set; }
        static readonly Def[] Defs =
        {
            D("ШВИДКІСТЬ КЕРМА", 0.5f, 3f, t => t.steerRateMul, (t, v) => t.steerRateMul = v), D("КУТ КЕРМА", 0.6f, 1.4f, t => t.steerLockMul, (t, v) => t.steerLockMul = v),
            D("СЦЕПЛ. ПЕРЕД", 0.6f, 1.6f, t => t.gripFrontMul, (t, v) => t.gripFrontMul = v), D("СЦЕПЛ. ЗАД", 0.6f, 1.6f, t => t.gripRearMul, (t, v) => t.gripRearMul = v),
            D("ЗАД У ЗАНОСІ", 0.6f, 1.4f, t => t.driftGripRearMul, (t, v) => t.driftGripRearMul = v), D("РУЧНИК", 0.3f, 1.5f, t => t.handbrakeGripMul, (t, v) => t.handbrakeGripMul = v),
            D("ДОПОМОГА", 0f, 2f, t => t.assistMul, (t, v) => t.assistMul = v), D("МАКС. ШВИДК.", 0.6f, 1.4f, t => t.maxSpeedMul, (t, v) => t.maxSpeedMul = v),
            D("ПРИСКОРЕННЯ", 0.5f, 2f, t => t.accelMul, (t, v) => t.accelMul = v), D("ДЕМПФ. ОБЕРТУ", 0.2f, 3f, t => t.yawDamping, (t, v) => t.yawDamping = v),
            D("МАКС. КУТ ЗАНОСУ", 30f, 90f, t => t.maxDriftAngleDeg, (t, v) => t.maxDriftAngleDeg = v), D("ВХІД У ПОВОРОТ", 0f, 10f, t => t.turnIn, (t, v) => t.turnIn = v),
            D("ГАЗ ЗРИВАЄ ЗАД", 0f, 1.5f, t => t.powerOversteer, (t, v) => t.powerOversteer = v), D("УТРИМ. ЗАНОСУ", 0f, 30f, t => t.driftHold, (t, v) => t.driftHold = v), D("УДАР РУЧНИКА", 0f, 12f, t => t.handbrakeKick, (t, v) => t.handbrakeKick = v),
            D("СКИД ГАЗУ", 0f, 12f, t => t.liftKick, (t, v) => t.liftKick = v), D("ОПІР У ПОВОРОТІ", 0f, 1f, t => t.cornerDrag, (t, v) => t.cornerDrag = v),
            D("ТЯГА У ЗАНОСІ", 0f, 4f, t => t.driftSpeedKeep, (t, v) => t.driftSpeedKeep = v), D("ТРИМАННЯ ДОРОГИ", 0f, 1f, t => t.roadAssist, (t, v) => t.roadAssist = v),
        };
        static Def D(string l, float mn, float mx, Func<HandlingTuning, float> g, Action<HandlingTuning, float> s) { return new Def { label = l, min = mn, max = mx, get = g, set = s }; }

        public static HandlingLab Create(Transform canvas, string car, HandlingTuning t, CarController2D liveCar)
        {
            var lab = new GameObject("HandlingLab").AddComponent<HandlingLab>(); lab.carId = car; lab.tune = t; lab.live = liveCar; lab.Build(canvas); return lab;
        }

        void Build(Transform canvas)
        {
            var panel = UIFactory.Panel(canvas, "panel_dark", "lab"); root = panel.gameObject; UIFactory.At(panel.rectTransform, 8, 8, 464, 254);
            UIFactory.At(UIFactory.Label(panel.transform, "ЛАБОРАТОРІЯ КЕРУВАННЯ  (F1 - ЗАКРИТИ)", 1, TextAnchor.UpperLeft, UIFactory.Pink, true), 10, 8, 440, 16);
            metrics = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperLeft, UIFactory.Green), 10, 26, 444, 10);
            for (int i = 0; i < Defs.Length; i++)
            {
                var d = Defs[i]; int col = i / 10, row = i % 10; float x = 10 + col * 226, y = 40 + row * 13;
                UIFactory.At(UIFactory.Label(panel.transform, d.label, 1, TextAnchor.UpperLeft, UIFactory.White), x, y + 2, 92, 10);
                var val = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperRight, UIFactory.Gold), x + 92, y + 2, 28, 10);
                var sl = UIFactory.MakeSlider(panel.transform, d.min, d.max, d.get(tune), 90, null); UIFactory.At((RectTransform)sl.transform, x + 124, y + 1, 90, 10);
                var dd = d; sl.onValueChanged.AddListener(v => { dd.set(tune, v); tune.preset = "Своє"; val.Text = v.ToString("0.0#"); });
                refresh.Add(() => { sl.SetValueWithoutNotify(dd.get(tune)); val.Text = dd.get(tune).ToString("0.0#"); });
            }
            float by = 40 + 10 * 13 + 4;
            var row1 = UIFactory.Rect("presets", panel.transform); UIFactory.At(row1, 10, by, 444, 14); UIFactory.HList(row1, 3f);
            foreach (var n in new[] { "Реалізм", "Аркада", "Дрифт", "Сім" }) { var nm = n; UIFactory.MakeButton(row1, nm.ToUpperInvariant(), () => Apply(HandlingTuning.ByName(nm)), 70, 13); }
            UIFactory.MakeButton(row1, "ЗБЕРЕГТИ АВТО", () => { HandlingStore.Save(carId, tune); status.Text = "ЗБЕРЕЖЕНО: " + System.IO.Path.GetFileName(HandlingStore.PathFor(carId)); }, 86, 13, true);
            UIFactory.MakeButton(row1, "СКИНУТИ", () => { HandlingStore.Reset(carId); Apply(HandlingTuning.Realism()); status.Text = "СКИНУТО ДО АРКАДИ"; }, 62, 13);
            var row2 = UIFactory.Rect("input", panel.transform); UIFactory.At(row2, 10, by + 17, 444, 14); UIFactory.HList(row2, 3f);
            Button scheme = null; scheme = UIFactory.MakeButton(row2, SchemeName(), () => { var s = SettingsManager.Current; s.inputScheme = (s.inputScheme + 1) % 3; SettingsManager.Save(); UIFactory.SetButtonText(scheme, SchemeName()); }, 200, 13);
            Button auto = null; auto = UIFactory.MakeButton(row2, AutoName(), () => { var s = SettingsManager.Current; s.autoThrottle = !s.autoThrottle; SettingsManager.Save(); UIFactory.SetButtonText(auto, AutoName()); }, 150, 13);
            UIFactory.MakeButton(row2, "ЗАКРИТИ", Toggle, 60, 13, true);
            status = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperLeft, UIFactory.Gold), 10, by + 34, 444, 10);
            foreach (var r in refresh) r();
            root.SetActive(false);
        }

        static string SchemeName() { int s = SettingsManager.Current.inputScheme; return "ВВІД: " + (s == 0 ? "КЛАВІАТУРА + ГЕЙМПАД" : s == 1 ? "ТІЛЬКИ КЛАВІАТУРА (WASD+SPACE)" : "ТІЛЬКИ ГЕЙМПАД"); }
        static string AutoName() { return "ГАЗ АВТО: " + (SettingsManager.Current.autoThrottle ? "УВІМК" : "ВИМК"); }

        void Apply(HandlingTuning t)
        {
            // copy field by field into the live object (the car holds a reference to it)
            string json = JsonUtility.ToJson(t); JsonUtility.FromJsonOverwrite(json, tune);
            foreach (var r in refresh) r(); status.Text = "ПРЕСЕТ: " + t.preset.ToUpperInvariant();
        }

        public void Open() { root.SetActive(true); }

        public void Toggle() { root.SetActive(!root.activeSelf); if (!root.activeSelf) HandlingStore.Save(carId, tune); }

        void Update()
        {
            var kb = Keyboard.current; if (kb != null && kb.f1Key.wasPressedThisFrame && live != null) Toggle();
            if (!IsOpen || live == null || live.Model == null) return;
            metrics.Text = "КУТ " + Mathf.RoundToInt(live.SlipAngleDeg) + "°  ШВИДК. " + Mathf.RoundToInt(live.SpeedKmh) + "  ЗАД-СКОВЗ. " + Mathf.RoundToInt(live.Model.AlphaR * Mathf.Rad2Deg)
                + "°  ОБЕРТ " + Mathf.RoundToInt(live.YawRateDeg) + "°/С  КЕРМО " + Mathf.RoundToInt(live.SteerAngleDeg) + "°  ПЕРЕДАЧА " + live.Gear;
        }

        void OnDestroy() { if (root != null) Destroy(root); }
    }
}
