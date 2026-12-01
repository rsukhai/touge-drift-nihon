using System;
using UnityEngine;
using UnityEngine.UI;
using TougeDrift.Core;
using TougeDrift.Story;

namespace TougeDrift.UI
{
    /// <summary>Visual-novel insert: panel 448x72 at (16,186), 48x48 portrait, 40 chars/s typewriter. Enter / Space / click advance, Esc skips the scene.</summary>
    public class DialogueScreen : MonoBehaviour
    {
        bool prevAdv = true, prevSkip = true;
        Scene scene; int index; float shown; Action done; PixelText name, body, hint; Image portrait; Canvas canvas; bool finished;

        /// <summary>Shows the scene once (sets its flag). Returns false when already seen / unknown.</summary>
        public static bool ShowOnce(string id, Action onDone)
        {
            var gm = GameManager.Ensure(); var sc = StoryData.Get(id);
            if (sc == null || gm.Career.HasFlag(StoryData.Flag(id)) && gm.Career.Data.storyFlags.Contains(StoryData.Flag(id))) return false;
            var d = new GameObject("Dialogue_" + id).AddComponent<DialogueScreen>(); d.Begin(sc, onDone);
            gm.Career.SetFlag(StoryData.Flag(id));
            return true;
        }

        void Begin(Scene s, Action onDone)
        {
            scene = s; done = onDone; canvas = UIFactory.CreateCanvas("Dialogue", 40);
            var dim = UIFactory.Box(canvas.transform, new Color(0, 0, 0, 0.45f), "dim"); UIFactory.Stretch(dim.rectTransform);
            UIFactory.At(UIFactory.Label(canvas.transform, scene.title, 2, TextAnchor.UpperCenter, UIFactory.Pink, true), 0, 24, 480, 32);
            var panel = UIFactory.Panel(canvas.transform); UIFactory.At(panel.rectTransform, 16, 186, 448, 72);
            portrait = UIFactory.Box(panel.transform, Color.white, "portrait"); UIFactory.At(portrait.rectTransform, 10, 12, 48, 48);
            name = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperLeft, UIFactory.Gold, true), 66, 8, 200, 16);
            body = UIFactory.At(UIFactory.Label(panel.transform, "", 1, TextAnchor.UpperLeft, UIFactory.White), 66, 26, 370, 40);
            hint = UIFactory.At(UIFactory.Label(panel.transform, "ENTER - ДАЛІ   ESC - ПРОПУСТИТИ", 1, TextAnchor.UpperRight, UIFactory.Dim), 200, 62, 240, 8);
            Time.timeScale = 0f; Show(0);
        }

        void Show(int i)
        {
            index = i; shown = 0f; var l = scene.lines[i]; name.Text = l.who; body.Text = "";
            var sp = string.IsNullOrEmpty(l.portrait) ? null : UIAssets.Sprite("portrait_" + l.portrait + "_48");
            portrait.enabled = sp != null; portrait.sprite = sp;
        }

        void Update()
        {
            if (finished) return;
            var l = scene.lines[index]; shown += UiClock.Delta * 40f;
            int n = Mathf.Min(l.text.Length, (int)shown); body.Text = l.text.Substring(0, n);
            var kb = UnityEngine.InputSystem.Keyboard.current; var mouse = UnityEngine.InputSystem.Mouse.current; var pad = UnityEngine.InputSystem.Gamepad.current;
            bool advNow = kb != null && (kb.enterKey.isPressed || kb.spaceKey.isPressed || kb.numpadEnterKey.isPressed) || mouse != null && mouse.leftButton.isPressed || pad != null && pad.buttonSouth.isPressed;
            bool skipNow = kb != null && kb.escapeKey.isPressed || pad != null && pad.startButton.isPressed;
            bool adv = advNow && !prevAdv, skip = skipNow && !prevSkip; prevAdv = advNow; prevSkip = skipNow;   // own edge detection (robust to update-mode timing)
            if (skip) { Finish(); return; }
            if (!adv) return;
            if (n < l.text.Length) { shown = l.text.Length; return; }
            if (index + 1 >= scene.lines.Count) Finish(); else Show(index + 1);
        }

        /// <summary>Index of the line on screen.</summary>
        public int Line { get { return index; } }

        /// <summary>Like Enter: the whole line first, then the next one (the demo recorder drives scenes with it).</summary>
        public void Advance()
        {
            if (finished) return;
            if ((int)shown < scene.lines[index].text.Length) { shown = scene.lines[index].text.Length; return; }
            if (index + 1 >= scene.lines.Count) Finish(); else Show(index + 1);
        }

        /// <summary>The line on screen is fully typed.</summary>
        public bool LineDone { get { return !finished && (int)shown >= scene.lines[index].text.Length; } }

        /// <summary>Shows line i (typed from the start). For the demo recorder.</summary>
        public void JumpTo(int i) { if (!finished && i >= 0 && i < scene.lines.Count) Show(i); }

        /// <summary>Like Esc: closes the scene.</summary>
        public void Skip() { if (!finished) Finish(); }

        void Finish()
        {
            finished = true; Time.timeScale = 1f;
            if (canvas != null) Destroy(canvas.gameObject);
            if (done != null) done();
            Destroy(gameObject);
        }
    }
}
