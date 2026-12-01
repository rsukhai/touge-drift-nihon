using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Vehicle;

namespace TougeDrift.UI
{
    /// <summary>Garage: pick / buy a car, preview with live paint and stats, open tuning and paint.</summary>
    public class GarageUI : MonoBehaviour
    {
        GameManager gm; Canvas canvas; CarDataSO current; Image preview; PixelText stats, status, money, debt; Sprite[] frames; Button payButton;
        readonly List<Button> carButtons = new List<Button>(); Button actionButton, repairButton;
        TuningScreen tuning; float spin; Texture2D damagedTex;

        void OnDestroy() { if (damagedTex != null) Destroy(damagedTex); }

        void Start()
        {
            gm = GameManager.Ensure();
            canvas = UIFactory.CreateCanvas("Garage");
            var bg = UIFactory.Box(canvas.transform, UIFactory.Ink, "bg"); UIFactory.Stretch(bg.rectTransform);
            var bs = UIAssets.Sprite("bg_neon_city"); if (bs != null) { bg.sprite = bs; bg.color = new Color(1, 1, 1, 0.5f); }
            UIFactory.At(UIFactory.Label(canvas.transform, "ГАРАЖ", 2, TextAnchor.UpperLeft, UIFactory.Pink, true), 8, 6, 200, 32);
            money = UIFactory.At(UIFactory.Label(canvas.transform, "", 1, TextAnchor.UpperRight, UIFactory.Gold), 232, 10, 240, 10);
            debt = UIFactory.At(UIFactory.Label(canvas.transform, "", 1, TextAnchor.UpperRight, UIFactory.Pink), 172, 22, 300, 10); debt.wrap = false;
            payButton = UIFactory.MakeButton(canvas.transform, "СПЛАТИТИ", OnPayDebt, 128, 16); UIFactory.At(payButton.GetComponent<RectTransform>(), 8, 178, 128, 16);
            var list = UIFactory.Rect("cars", canvas.transform); UIFactory.At(list, 8, 44, 128, 150); UIFactory.VList(list, 3f);
            foreach (var c in gm.Database.cars)
            {
                if (c == null || !c.playable) continue;
                var car = c; carButtons.Add(UIFactory.MakeButton(list, "", () => Show(car), 128, 16));
            }
            var panel = UIFactory.Panel(canvas.transform); UIFactory.At(panel.rectTransform, 144, 44, 328, 150);
            preview = UIFactory.Box(panel.transform, Color.white, "preview"); UIFactory.At(preview.rectTransform, 24, 22, 96, 96); preview.preserveAspect = true;
            stats = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperLeft, UIFactory.White), 136, 10, 184, 120);
            status = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperLeft, UIFactory.Gold), 12, 128, 190, 10);
            repairButton = UIFactory.MakeButton(panel.transform, "РЕМОНТ", OnRepair, 112, 14); UIFactory.At(repairButton.GetComponent<RectTransform>(), 206, 124, 112, 14);
            var row = UIFactory.Rect("actions", canvas.transform); UIFactory.At(row, 8, 204, 464, 18); UIFactory.HList(row, 4f);
            actionButton = UIFactory.MakeButton(row, "ОБРАТИ", OnAction, 112, 16, true);
            UIFactory.MakeButton(row, "ТЮНІНГ", () => { tuning = new GameObject("tuning").AddComponent<TuningScreen>(); tuning.Open(canvas.transform, current, () => Show(current)); }, 112, 16);
            UIFactory.MakeButton(row, "ГОНКИ", () => SceneLoader.Load(SceneLoader.MainMenu), 112, 16);
            UIFactory.MakeButton(row, "НАЗАД", () => SceneLoader.Load(SceneLoader.MainMenu), 112, 16);
            Show(gm.Database.GetCar(gm.SelectedCarId) ?? gm.Database.GetCar(GameIds.CarAe86));
            UIFactory.Select(carButtons.Count > 0 ? carButtons[0] : actionButton);
        }

        void Show(CarDataSO c)
        {
            current = c; var cc = gm.Career; var tr = gm.Tuning;
            string paintId = tr.PaintOf(c.id); Color paint = string.IsNullOrEmpty(paintId) ? c.paintColor : CosmeticData.PaintColor(paintId);
            frames = CarPaint.Bake(c, paint) ?? c.bodyFrames; spin = 0f;
            var dmg = tr.DamageOf(c.id);
            if (!dmg.IsClean) { var df = DamageSkin.Bake(frames, dmg, ref damagedTex); if (df != null) frames = df; }   // the preview shows the dents
            int i = 0;
            foreach (var cb in gm.Database.cars)
            {
                if (cb == null || !cb.playable) continue;
                string tag = cc.IsCarUnlocked(cb.id) ? (cb.id == gm.SelectedCarId ? "> " : "  ") : "[¥] ";
                UIFactory.SetButtonText(carButtons[i++], tag + ShortName(cb));
            }
            var res = tr.Result(c.id);
            stats.Text = c.displayName + "\n«" + c.nickname + "»\n\nМАКС. ШВИДКІСТЬ  " + Mathf.RoundToInt(c.DisplayTopSpeedKmh * res.topSpeedMul) + " КМ/ГОД\nПРИСКОРЕННЯ  " + (c.accelMps2 * res.accelMul).ToString("0.00")
                + "\nСЦЕПЛЕННЯ  " + c.lateralGripFront.ToString("0.00") + " / " + c.lateralGripRear.ToString("0.00") + "\nМАКС. КУТ  " + c.maxDriftAngleDeg + "°\nДОПОМОГА  " + Mathf.RoundToInt(c.driftAngleAssist * 100) + "%\nДЕТАЛЕЙ УСТАНОВЛЕНО  " + res.partCount;
            int dmgPct = Mathf.RoundToInt(dmg.Severity * 100f);
            if (!dmg.IsClean) stats.Text += "\nПОШКОДЖЕННЯ  " + Mathf.Max(1, dmgPct) + "%";
            repairButton.gameObject.SetActive(!dmg.IsClean);
            if (!dmg.IsClean) { int price = tr.RepairPrice(c); UIFactory.SetButtonText(repairButton, price > 0 ? "РЕМОНТ ¥ " + price : "РЕМОНТ"); }
            money.Text = "¥ " + cc.Money + "   REP " + cc.Rep;
            var d = cc.Debt; int left = DebtRules.Remaining(d);   // Nakamura's debt: 8 weeks of 4 races
            debt.Text = left <= 0 ? "БОРГ СПЛАЧЕНО" : DebtRules.Open(d) ? "БОРГ ¥" + left + " · ТИЖДЕНЬ " + DebtRules.Week(d) + "/" + DebtRules.Weeks + " · ПЛАТІЖ ЧЕРЕЗ " + DebtRules.NightsToPayment(d) + " НОЧ." + (d.missed > 0 ? " · ПРОСТРОЧКИ " + d.missed : "")
                      : "БОРГ ¥" + left + " · ТЕРМІН МИНУВ · ПРОСТРОЧКИ " + d.missed;
            payButton.gameObject.SetActive(left > 0); if (left > 0) UIFactory.SetButtonText(payButton, "СПЛАТИТИ ¥" + DebtRules.Due(d));
            bool owned = cc.IsCarUnlocked(c.id);
            if (owned) { status.Text = c.id == gm.SelectedCarId ? "ОБРАНО" : ""; UIFactory.SetButtonText(actionButton, c.id == gm.SelectedCarId ? "ОБРАНО" : "ОБРАТИ"); }
            else { status.Text = "ЦІНА ¥ " + c.price + "   ПОТРІБНО REP " + c.repRequired; UIFactory.SetButtonText(actionButton, "КУПИТИ"); }
        }

        static string ShortName(CarDataSO c) { string n = c.displayName; foreach (var pre in new[] { "Toyota ", "Nissan ", "Mazda ", "Sprinter Trueno ", "Silvia ", "Supra " }) n = n.Replace(pre, ""); return n.Length > 17 ? n.Substring(0, 17) : n; }

        void OnPayDebt()
        {
            int paid = gm.Career.PayDebtEarly();
            Show(current);
            status.Text = paid > 0 ? "СПЛАЧЕНО ¥" + paid + " НАКАМУРІ" : "НЕ ВИСТАЧАЄ ГРОШЕЙ";
        }

        void OnRepair()
        {
            bool ok = gm.Tuning.Repair(current);
            Show(current);
            status.Text = ok ? "ОКІ ВСЕ ПОЛАГОДИВ" : "НЕ ВИСТАЧАЄ ГРОШЕЙ";
            if (ok) UIFactory.Select(actionButton);
        }

        void OnAction()
        {
            if (gm.Career.IsCarUnlocked(current.id)) gm.Career.SelectCar(current.id);
            else if (!gm.Career.TryBuyCar(current)) status.Text = "НЕ ВИСТАЧАЄ ГРОШЕЙ АБО REP";
            Show(current);
        }

        void Update()
        {
            if (frames == null || frames.Length < 32 || preview == null) return;
            spin += UiClock.Delta * 8f; preview.sprite = frames[(int)spin % 32];
        }
    }
}
