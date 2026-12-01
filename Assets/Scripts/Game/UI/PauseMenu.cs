using UnityEngine;
using UnityEngine.UI;
using TougeDrift.Core;

namespace TougeDrift.UI
{
    /// <summary>Esc / Start pause: resume, restart, settings, to the menu (ui_pixel.md section 7).</summary>
    public class PauseMenu : MonoBehaviour
    {
        GameObject root; Button first;
        public bool IsOpen { get { return root != null && root.activeSelf; } }

        void Build()
        {
            var canvas = UIFactory.CreateCanvas("Pause", 20); root = canvas.gameObject;
            var dim = UIFactory.Box(root.transform, new Color(0, 0, 0, 0.55f), "dim"); UIFactory.Stretch(dim.rectTransform);
            var panel = UIFactory.Panel(root.transform); UIFactory.At(panel.rectTransform, 176, 83, 128, 104);
            UIFactory.At(UIFactory.Label(panel.transform, "ПАУЗА", 1, TextAnchor.UpperCenter, UIFactory.Gold, true), 0, 8, 128, 16);
            var list = UIFactory.Rect("list", panel.transform); UIFactory.At(list, 8, 28, 112, 70); UIFactory.VList(list, 3f);
            first = UIFactory.MakeButton(list, "ПРОДОВЖИТИ", Toggle, 112, 14, true);
            UIFactory.MakeButton(list, "РЕСТАРТ", () => { Time.timeScale = 1f; SceneLoader.ReloadCurrent(); }, 112, 14);
            UIFactory.MakeButton(list, "НАЛАШТУВАННЯ", () => { Time.timeScale = 1f; SceneLoader.Load(SceneLoader.Settings); }, 112, 14);
            UIFactory.MakeButton(list, "ДО ГАРАЖУ", () => { Time.timeScale = 1f; SceneLoader.Load(SceneLoader.Garage); }, 112, 14);
            root.SetActive(false);
        }

        public void Toggle()
        {
            if (root == null) Build();
            bool open = !root.activeSelf; root.SetActive(open);
            Time.timeScale = open ? 0f : 1f;
            if (open) UIFactory.Select(first);
        }
    }
}
