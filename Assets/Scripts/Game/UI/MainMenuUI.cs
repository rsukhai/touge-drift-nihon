using UnityEngine;
using UnityEngine.UI;
using TougeDrift.Core;
using TougeDrift.Data;

namespace TougeDrift.UI
{
    /// <summary>Title screen (ui_pixel.md section 3) and the event list with lock state and medals.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        GameManager gm; Canvas canvas; RectTransform menuRoot, eventsRoot; Button firstMenu, firstEvent;

        void Start()
        {
            gm = GameManager.Ensure();
            canvas = UIFactory.CreateCanvas("MainMenu");
            var bg = UIFactory.Box(canvas.transform, UIFactory.Ink, "bg"); UIFactory.Stretch(bg.rectTransform);
            var bs = UIAssets.Sprite("bg_title_fuji"); if (bs != null) { bg.sprite = bs; bg.color = Color.white; }
            var logo = UIFactory.Box(canvas.transform, Color.white, "logo"); var ls = UIAssets.Sprite("logo");
            if (ls != null) { logo.sprite = ls; UIFactory.At(logo.rectTransform, 100, 14, 280, 50); }
            else UIFactory.At(UIFactory.Label(canvas.transform, "TOUGE DRIFT : NIHON", 2, TextAnchor.MiddleCenter, UIFactory.White, true), 40, 24, 400, 32);
            BuildMenu(); BuildEvents(); ShowMenu();
            if (Application.isPlaying) DialogueScreen.ShowOnce("prologue", null);
            var car = gm.Database.GetCar(gm.SelectedCarId);
            UIFactory.At(UIFactory.Label(canvas.transform, "¥ " + gm.Career.Money + "  REP " + gm.Career.Rep + "  АВТО: " + (car != null ? car.displayName : "-"), 1, TextAnchor.UpperLeft, UIFactory.Gold), 8, 256, 400, 10);
            UIFactory.At(UIFactory.Label(canvas.transform, "V0.1", 1, TextAnchor.UpperRight, UIFactory.Dim), 400, 256, 72, 10);
        }

        void BuildMenu()
        {
            menuRoot = UIFactory.Rect("menu", canvas.transform); UIFactory.At(menuRoot, 184, 120, 112, 120); UIFactory.VList(menuRoot, 4f);
            firstMenu = UIFactory.MakeButton(menuRoot, "ПРОДОВЖИТИ", ShowEvents, 112, 16, true);
            UIFactory.MakeButton(menuRoot, "ГАРАЖ", () => SceneLoader.Load(SceneLoader.Garage), 112, 16);
            UIFactory.MakeButton(menuRoot, "НАЛАШТУВАННЯ", () => SceneLoader.Load(SceneLoader.Settings), 112, 16);
            UIFactory.MakeButton(menuRoot, "НОВА ГРА", () => { gm.Career.Reset(); SceneLoader.Load(SceneLoader.MainMenu); }, 112, 16);
            UIFactory.MakeButton(menuRoot, "ВИХІД", Quit, 112, 16);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void BuildEvents()
        {
            var panel = UIFactory.Panel(canvas.transform, "panel_dark", "eventsPanel"); eventsRoot = panel.rectTransform; UIFactory.At(eventsRoot, 24, 70, 432, 188);
            UIFactory.At(UIFactory.Label(panel.transform, "ОБЕРИ ПОДІЮ", 1, TextAnchor.UpperLeft, UIFactory.Pink, true), 12, 8, 300, 16);
            var list = UIFactory.Rect("list", panel.transform); UIFactory.At(list, 12, 28, 408, 150); UIFactory.VList(list, 2f);
            foreach (var t in gm.Database.tracks)
            {
                if (t == null) continue;
                bool open = gm.Career.CanEnterRace(t); var m = gm.Career.GetMedal(t.id);
                var row = UIFactory.Rect("row", list); row.sizeDelta = new Vector2(408, 16); UIFactory.HList(row, 4f);   // 7 events + back fit in 150 px
                var b = UIFactory.MakeButton(row, (open ? "" : "[ЗАМОК] ") + t.nameUk, open ? (UnityEngine.Events.UnityAction)(() => gm.StartRace(t.id)) : null, 300, 15, open);
                b.interactable = open; if (firstEvent == null && open) firstEvent = b;
                var ms = UIFactory.Box(row, Color.white, "medal"); var sp = UIAssets.Sprite("medal_" + (m == Medal.Gold ? "gold" : m == Medal.Silver ? "silver" : m == Medal.Bronze ? "bronze" : "none") + "_12");
                if (sp != null) ms.sprite = sp; else ms.color = UIFactory.Dim; ms.rectTransform.sizeDelta = new Vector2(12, 12);
                var le = ms.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 12; le.preferredHeight = 12;
                var lab = UIFactory.Label(row, open ? t.raceType.ToString().ToUpperInvariant() : "REP " + t.repRequired, 1, TextAnchor.MiddleLeft, open ? UIFactory.Dim : UIFactory.Red);
                lab.rectTransform.sizeDelta = new Vector2(80, 15); var le2 = lab.gameObject.AddComponent<LayoutElement>(); le2.preferredWidth = 80; le2.preferredHeight = 15;
            }
            UIFactory.MakeButton(list, "НАЗАД", ShowMenu, 100, 16);
        }

        void ShowMenu() { menuRoot.gameObject.SetActive(true); eventsRoot.gameObject.SetActive(false); UIFactory.Select(firstMenu); }
        void ShowEvents() { menuRoot.gameObject.SetActive(false); eventsRoot.gameObject.SetActive(true); UIFactory.Select(firstEvent != null ? firstEvent : eventsRoot.GetComponentInChildren<Button>()); }
    }
}
