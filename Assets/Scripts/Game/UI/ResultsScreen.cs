using UnityEngine;
using UnityEngine.UI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Race;

namespace TougeDrift.UI
{
    /// <summary>Race results (ui_pixel.md section 6): medal, score / time, rewards, unlocks and the next-step buttons.</summary>
    public class ResultsScreen : MonoBehaviour
    {
        public void Show(RaceResult r, TrackDataSO track)
        {
            var gm = GameManager.Instance;
            var canvas = UIFactory.CreateCanvas("Results", 30);
            var dim = UIFactory.Box(canvas.transform, new Color(0, 0, 0, 0.6f), "dim"); UIFactory.Stretch(dim.rectTransform);
            var panel = UIFactory.Panel(canvas.transform); UIFactory.At(panel.rectTransform, 40, 14, 400, 242);
            string name = track != null ? track.nameUk : r.trackId;
            UIFactory.At(UIFactory.Label(panel.transform, name, 1, TextAnchor.UpperLeft, UIFactory.Pink), 16, 12, 360, 10);
            var medal = UIFactory.Box(panel.transform, Color.white, "medal"); var ms = UIAssets.Sprite("medal_" + MedalKey(r.medal) + "_32");
            if (ms != null) medal.sprite = ms; else medal.color = MedalColor(r.medal);
            UIFactory.At(medal.rectTransform, 16, 28, 32, 32);
            UIFactory.At(UIFactory.Label(panel.transform, MedalName(r.medal), 2, TextAnchor.UpperLeft, MedalColor(r.medal), true), 58, 30, 320, 32);
            var sb = new System.Text.StringBuilder();
            if (!r.finished) sb.AppendLine("ЗАЇЗД НЕ ЗАВЕРШЕНО");
            switch (r.raceType)
            {
                case RaceType.TimeAttack: sb.AppendLine("ЧАС: " + LapTimer.Format(r.totalTime) + "  НАЙКРАЩЕ КОЛО: " + LapTimer.Format(r.bestLap)); break;
                case RaceType.Sprint: sb.AppendLine("ПОЗИЦІЯ: " + r.position + "/" + r.racerCount + "  ЧАС " + LapTimer.Format(r.totalTime)); sb.AppendLine("БАНК ДРИФТУ: " + r.driftScore); break;
                case RaceType.Tandem: break;
                default: sb.AppendLine("БАЛИ: " + r.driftScore + "  МАКС. МНОЖНИК X" + r.maxMultiplier.ToString("0.0") + "  КОМБО " + r.maxCombo); break;
            }
            if (!string.IsNullOrEmpty(r.detail)) sb.AppendLine(r.detail);
            sb.AppendLine();
            sb.AppendLine("НАГОРОДА: " + r.reward + " ¥     REP +" + r.repGained);
            if (!string.IsNullOrEmpty(gm.Career.LastUnlockedRaceId)) sb.AppendLine("РОЗБЛОКОВАНО: " + gm.Career.LastUnlockedRaceId);
            UIFactory.At(UIFactory.Label(panel.transform, sb.ToString(), 1, TextAnchor.UpperLeft, UIFactory.White), 16, 72, 368, 130);
            var row = UIFactory.Rect("row", panel.transform); UIFactory.At(row, 16, 214, 368, 18); UIFactory.HList(row, 4f, TextAnchor.MiddleLeft);
            var first = UIFactory.MakeButton(row, "ЩЕ РАЗ", () => SceneLoader.ReloadCurrent(), 80, 16, true);
            string next = gm.NextRaceId(r.trackId);
            if (next != null) UIFactory.MakeButton(row, "ДАЛІ", () => gm.StartRace(next), 80, 16);
            UIFactory.MakeButton(row, "ГАРАЖ", () => SceneLoader.Load(SceneLoader.Garage), 80, 16);
            UIFactory.MakeButton(row, "МЕНЮ", () => SceneLoader.Load(SceneLoader.MainMenu), 80, 16);
            UIFactory.Select(first);
        }

        static string MedalKey(Medal m) { return m == Medal.Gold ? "gold" : m == Medal.Silver ? "silver" : m == Medal.Bronze ? "bronze" : "none"; }
        static string MedalName(Medal m) { return m == Medal.Gold ? "ЗОЛОТО" : m == Medal.Silver ? "СРІБЛО" : m == Medal.Bronze ? "БРОНЗА" : "БЕЗ МЕДАЛІ"; }
        static Color MedalColor(Medal m) { return m == Medal.Gold ? UIFactory.Gold : m == Medal.Silver ? new Color(0.8f, 0.85f, 0.95f) : m == Medal.Bronze ? new Color(0.8f, 0.5f, 0.25f) : UIFactory.Dim; }
    }
}
