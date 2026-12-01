using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Vehicle;

namespace TougeDrift.UI
{
    /// <summary>Tuning overlay: 38 parts by group (price = fraction of the car's base price, REP / story gates), paint colours. Click buys + installs, click again removes.
    /// The right column shows the car's stats; highlighting a part previews them as "now→with the part" (or without it, if installed).</summary>
    public class TuningScreen : MonoBehaviour
    {
        GameManager gm; CarDataSO car; GameObject root; RectTransform list; PixelText info, statValues, statTitle; Action onClose; TuningGroup group; bool paintTab;
        const float ListW = 268f;

        public void Open(Transform canvas, CarDataSO c, Action close)
        {
            gm = GameManager.Instance; car = c; onClose = close;
            var panel = UIFactory.Panel(canvas, "panel_dark", "tuning"); root = panel.gameObject; UIFactory.At(panel.rectTransform, 24, 20, 432, 230);
            UIFactory.At(UIFactory.Label(panel.transform, "ТЮНІНГ: " + car.displayName, 1, TextAnchor.UpperLeft, UIFactory.Pink, true), 10, 9, 300, 16);
            var tabs = UIFactory.Rect("tabs", panel.transform); UIFactory.At(tabs, 10, 28, 412, 16); UIFactory.HList(tabs, 3f);
            string[] names = { "ПОТУЖНІСТЬ", "ШАСІ", "КУЗОВ", "ДРИФТ" };
            for (int i = 0; i < 4; i++) { var g = (TuningGroup)i; UIFactory.MakeButton(tabs, names[i], () => { group = g; paintTab = false; Rebuild(); }, 78, 14); }
            UIFactory.MakeButton(tabs, "ФАРБА", () => { paintTab = true; Rebuild(); }, 78, 14);
            list = UIFactory.Rect("list", panel.transform); UIFactory.At(list, 10, 48, ListW, 156); UIFactory.VList(list, 1f, TextAnchor.UpperLeft);
            statTitle = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperLeft, UIFactory.Pink), 286, 48, 136, 10);
            UIFactory.At(UIFactory.Label(panel.transform, TuningStats.LabelText(), 1, TextAnchor.UpperLeft, UIFactory.White, false, "stat_labels"), 286, 60, 70, 150).wrap = false;
            statValues = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperRight, UIFactory.Gold, false, "stat_values"), 322, 60, 100, 150); statValues.wrap = false;
            info = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperLeft, UIFactory.Gold), 10, 210, 300, 10);
            var back = UIFactory.MakeButton(panel.transform, "ЗАКРИТИ", Close, 80, 14, true); UIFactory.At(back.GetComponent<RectTransform>(), 342, 208, 80, 14);
            Rebuild();
        }

        void Close() { Destroy(root); if (onClose != null) onClose(); Destroy(gameObject); }

        void Rebuild()
        {
            for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
            Button first = null;
            if (paintTab)
            {
                // two columns: 8 shop colours, then 7 spirit trophies (closed until that rival's spirit is broken)
                var ids = new List<string>(CosmeticData.PaintIds); ids.AddRange(CosmeticData.TrophyIds);
                RectTransform row = null;
                for (int i = 0; i < ids.Count; i++)
                {
                    if (i % 2 == 0) { row = UIFactory.Rect("row", list); row.sizeDelta = new Vector2(ListW, 16); UIFactory.HList(row, 2f); }
                    string id = ids[i]; bool trophy = CosmeticData.IsTrophy(id), open = !trophy || gm.Tuning.TrophyUnlocked(id);
                    bool owned = trophy || gm.Tuning.OwnsPaint(car.id, id), on = gm.Tuning.PaintOf(car.id) == id;
                    var sw = UIFactory.Box(row, open ? CosmeticData.PaintColor(id) : UIFactory.Dark, "sw"); sw.rectTransform.sizeDelta = new Vector2(10, 10);
                    var le = sw.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 10; le.preferredHeight = 10;
                    string label = !open ? (id == CosmeticData.DaisukeTrophy ? "КАСЕТИ " + TougeDrift.Story.CassetteData.Found(gm.Career.Data.achievements) + "/" + CassetteRules.Total : "ДУХ: " + CosmeticData.OwnerOfTrophy(id)) : (on ? "▶" : "") + CosmeticData.NameOf(id).ToUpperInvariant() + (owned || on ? "" : " ¥" + gm.Tuning.PaintPrice);
                    var b = UIFactory.MakeButton(row, label, () => { if (!gm.Tuning.BuyAndApplyPaint(car.id, id)) info.Text = open ? "НЕ ВИСТАЧАЄ ГРОШЕЙ" : "ЗЛАМАЙ ДУХ СУПЕРНИКА, ЩОБ ВІДКРИТИ"; Rebuild(); }, 118, 15);
                    b.interactable = open; if (first == null && open) first = b;
                }
            }
            else
            {
                foreach (var p in gm.Database.parts)
                {
                    if (p == null || p.group != group) continue;
                    var part = p; string lockWhy = gm.Tuning.LockReason(car, part); bool owned = gm.Tuning.Owns(car.id, part), on = gm.Tuning.IsInstalled(car.id, part);
                    int price = gm.Tuning.PriceToPay(car, part);
                    string label = part.displayName.ToUpperInvariant() + "  " + (on ? "[УСТАНОВЛЕНО]" : owned ? "[Є] НАТИСНИ" : lockWhy.Length > 0 ? lockWhy.ToUpperInvariant() : "¥ " + price);
                    var b = UIFactory.MakeButton(list, label, () => Toggle(part), ListW, 12);
                    b.interactable = lockWhy.Length == 0 || owned; if (first == null) first = b;
                    b.gameObject.AddComponent<SelectHint>().OnHint = () => ShowStats(part);
                }
            }
            info.Text = "¥ " + gm.Career.Money + "   REP " + gm.Career.Rep;
            ShowStats(null);
            UIFactory.Select(first);
        }

        /// <summary>Stats column: current tuned values; with a part highlighted, "now→after" (installing it, or removing it if it is installed).</summary>
        void ShowStats(TuningPartSO part)
        {
            if (statValues == null) return;
            var stock = car.ToSpec(); var now = TuningApplier.ForPlayer(car, gm.Tuning); VehicleSpec preview = null;
            if (part != null)
            {
                bool installed = gm.Tuning.IsInstalled(car.id, part);
                preview = TuningApplier.Apply(car, gm.Tuning.ResultWith(car.id, part, installed));
                statTitle.Text = installed ? "БЕЗ ДЕТАЛІ:" : "З ДЕТАЛЛЮ:";
            }
            else statTitle.Text = "ХАРАКТЕРИСТИКИ";
            statValues.Text = TuningStats.ValueText(stock, now, preview);
        }

        void Toggle(TuningPartSO p)
        {
            if (gm.Tuning.IsInstalled(car.id, p)) gm.Tuning.RemoveExclusive(car.id, p.ExclusiveKey);
            else if (!gm.Tuning.BuyAndInstall(car, p)) info.Text = "НЕ ВИСТАЧАЄ ГРОШЕЙ";
            Rebuild();
        }
    }
}
