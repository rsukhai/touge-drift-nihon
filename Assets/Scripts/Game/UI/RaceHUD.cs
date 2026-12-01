using UnityEngine;
using UnityEngine.UI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Drift;
using TougeDrift.Race;
using TougeDrift.Vehicle;

namespace TougeDrift.UI
{
    /// <summary>In-race HUD at 480x270 (docs/10_pivot2d/design/ui_pixel.md section 5): drift score, multiplier, timer, speed, rev bar, angle, position, banners.</summary>
    public class RaceHUD : MonoBehaviour
    {
        RaceManager race; CarController2D car; DriftScoreSystem score; DriftDetector detector;
        PixelText bank, pending, mult, time, lap, pos, info, speed, kmh, gear, angle, rival, center, banner;
        Image rev;
        float bannerUntil, centerUntil;
        CarDamage damage; RectTransform dmgRoot; readonly Image[] dmgBox = new Image[5]; bool engineWarned;
        RectTransform radioRoot; Image radioPortrait; PixelText radioWho, radioText; float radioUntil;
        public string RadioText { get { return radioText != null ? radioText.Text : ""; } }
        RivalSpiritDriver spirit; RectTransform spiritRoot; Image spiritFill, spiritPortrait; PixelText spiritName; MiniMap miniMap; float flashUntil;
        public float rivalTarget;
        public Canvas canvas;

        public void AddMiniMap(TougeDrift.Tracks.TrackRuntime rt) { miniMap = MiniMap.Create(canvas.transform, rt, race); }

        /// <summary>Rival spirit bar under the score: 24 px portrait, name, 148 px bar (red = fierce, orange, gold = nearly broken).</summary>
        public void AttachSpirit(RivalSpiritDriver d)
        {
            spirit = d; if (d == null || canvas == null) return;
            spiritRoot = UIFactory.Rect("spirit", canvas.transform); UIFactory.At(spiritRoot, 152, 44, 176, 26);
            spiritPortrait = UIFactory.Box(spiritRoot, Color.white, "portrait"); spiritPortrait.raycastTarget = false; UIFactory.At(spiritPortrait.rectTransform, 0, 0, 24, 24);
            var sp = UIAssets.Sprite("portrait_" + d.Portrait + "_24"); if (sp != null) spiritPortrait.sprite = sp; else spiritPortrait.color = UIFactory.Dim;
            spiritName = UIFactory.At(UIFactory.Label(spiritRoot, "ДУХ: " + d.Name, 1, TextAnchor.UpperLeft, UIFactory.White), 28, 2, 148, 10);
            var back = UIFactory.Box(spiritRoot, new Color(0, 0, 0, 0.6f), "back"); back.raycastTarget = false; UIFactory.At(back.rectTransform, 28, 14, 148, 7);
            spiritFill = UIFactory.Box(back.transform, UIFactory.Red, "fill"); spiritFill.raycastTarget = false; UIFactory.Stretch(spiritFill.rectTransform);
            spiritFill.type = Image.Type.Filled; spiritFill.fillMethod = Image.FillMethod.Horizontal;
            d.PhaseChanged += OnSpiritPhase;
        }

        /// <summary>Radio box bottom-left (Haruka FM / Daisuke's cassettes): 24 px portrait (none = dark), speaker, two lines of text.</summary>
        public void Radio(string who, string portrait, string text, float seconds)
        {
            if (canvas == null) return;
            if (radioRoot == null)
            {
                radioRoot = UIFactory.Rect("radio", canvas.transform); UIFactory.At(radioRoot, 8, 146, 244, 34);
                var back = UIFactory.Box(radioRoot, new Color(0.08f, 0.07f, 0.14f, 0.82f), "back"); back.raycastTarget = false; UIFactory.Stretch(back.rectTransform);
                radioPortrait = UIFactory.Box(radioRoot, Color.white, "portrait"); radioPortrait.raycastTarget = false; UIFactory.At(radioPortrait.rectTransform, 4, 5, 24, 24);
                radioWho = UIFactory.At(UIFactory.Label(radioRoot, "", 1, TextAnchor.UpperLeft, UIFactory.Pink), 32, 3, 208, 10); radioWho.wrap = false;
                radioText = UIFactory.At(UIFactory.Label(radioRoot, "", 1, TextAnchor.UpperLeft, UIFactory.White), 32, 13, 208, 20);
            }
            var sp = string.IsNullOrEmpty(portrait) ? null : UIAssets.Sprite("portrait_" + portrait + "_24");
            radioPortrait.sprite = sp; radioPortrait.color = sp != null ? Color.white : new Color(0.25f, 0.24f, 0.3f);
            radioWho.Text = who; radioText.Text = text.ToUpperInvariant(); radioUntil = UiClock.Now + seconds;
            radioRoot.gameObject.SetActive(true);
        }

        void OnSpiritPhase(int phase, string line)
        {
            flashUntil = UiClock.Now + 1.2f;
            if (!string.IsNullOrEmpty(line)) Say(spirit.Name + ": " + line, 2.6f);
            else if (phase >= 4) Say("ДУХ ЗЛАМАНО", 2f);
        }

        void UpdateSpirit()
        {
            if (spirit == null || spiritFill == null) return;
            var s = spirit.Spirit; spiritFill.fillAmount = s.Value;
            spiritFill.color = s.Broken ? UIFactory.Dim : s.Phase <= 1 ? UIFactory.Red : s.Phase == 2 ? UIFactory.Orange : UIFactory.Gold;
            spiritName.Text = s.Broken ? "ДУХ: " + spirit.Name + " - ЗЛАМАНО" : "ДУХ: " + spirit.Name;
            spiritPortrait.color = UiClock.Now < flashUntil && (Mathf.FloorToInt(UiClock.Now * 8f) & 1) == 0 ? UIFactory.Pink : Color.white;
            int q = spirit.Silence;   // Goro: the HUD goes quiet
            foreach (var g in new Graphic[] { speed, kmh, gear }) if (g != null) g.enabled = q < 1;
            if (rev != null && rev.transform.parent != null) rev.transform.parent.gameObject.SetActive(q < 1);
            if (miniMap != null) miniMap.SetVisible(q < 2);
        }

        public void Init(RaceManager rm, CarController2D playerCar, DriftScoreSystem sc, DriftDetector det)
        {
            race = rm; car = playerCar; score = sc; detector = det;
            canvas = UIFactory.CreateCanvas("HUD", 5);
            var r = canvas.transform;
            bank = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.UpperCenter, UIFactory.White, true), 160, 8, 160, 16);
            pending = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.UpperRight, UIFactory.Gold), 120, 26, 116, 10);
            mult = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.UpperLeft, UIFactory.White, true), 244, 24, 80, 16);
            time = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.UpperRight, UIFactory.White), 328, 8, 144, 10);
            lap = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.UpperRight, UIFactory.Cyan), 232, 20, 240, 10);
            pos = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.UpperRight, UIFactory.Gold, true), 368, 32, 104, 16);
            info = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.UpperLeft, UIFactory.Dim), 8, 78, 150, 60);
            rival = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.UpperLeft, UIFactory.Gold), 8, 196, 200, 10);
            angle = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.UpperLeft, UIFactory.Dim), 8, 230, 120, 16);
            gear = UIFactory.At(UIFactory.Label(r, "1", 1, TextAnchor.UpperLeft, UIFactory.Gold, true), 368, 240, 20, 16);
            speed = UIFactory.At(UIFactory.Label(r, "0", 1, TextAnchor.UpperRight, UIFactory.White, true), 392, 234, 80, 16);
            kmh = UIFactory.At(UIFactory.Label(r, "КМ/ГОД", 1, TextAnchor.UpperRight, UIFactory.Dim), 392, 252, 80, 10);
            var back = UIFactory.Box(r, new Color(0, 0, 0, 0.6f), "revback"); UIFactory.At(back.rectTransform, 392, 226, 80, 4);
            rev = UIFactory.Box(back.transform, UIFactory.Green, "rev"); UIFactory.Stretch(rev.rectTransform);
            rev.type = Image.Type.Filled; rev.fillMethod = Image.FillMethod.Horizontal; var bs = UIAssets.Sprite("revbar_fill"); if (bs != null) { rev.sprite = bs; rev.color = Color.white; }
            center = UIFactory.At(UIFactory.Label(r, "", 3, TextAnchor.MiddleCenter, UIFactory.White, true), 80, 70, 320, 60);
            banner = UIFactory.At(UIFactory.Label(r, "", 1, TextAnchor.MiddleCenter, UIFactory.Gold, true), 40, 118, 400, 20);
            BuildDamage(r);
            race.CountdownTick += OnCountdown; race.Announcement += Say;
            if (score != null) { score.ChainBanked += OnBanked; score.ChainLost += OnLost; }
        }

        /// <summary>Damage indicator left of the gear: a cross of 6 px cells (front / left, engine, right / rear), green -> red. Hidden while clean.</summary>
        void BuildDamage(Transform r)
        {
            damage = car.GetComponent<CarDamage>(); if (damage == null) return;
            dmgRoot = UIFactory.Rect("damage", r); UIFactory.At(dmgRoot, 342, 238, 20, 20);
            int[,] cell = { { 7, 0 }, { 7, 14 }, { 0, 7 }, { 14, 7 }, { 7, 7 } };   // front, rear, left, right (DamageZone order), engine
            for (int i = 0; i < 5; i++) { var b = UIFactory.Box(dmgRoot, UIFactory.Green, "dmg" + i); b.raycastTarget = false; UIFactory.At(b.rectTransform, cell[i, 0], cell[i, 1], 6, 6); dmgBox[i] = b; }
            dmgRoot.gameObject.SetActive(false);
        }

        static Color DamageColor(float d) { return d < 0.1f ? UIFactory.Green : d < 0.35f ? UIFactory.Gold : d < 0.7f ? UIFactory.Orange : UIFactory.Red; }

        void UpdateDamage()
        {
            if (damage == null || dmgRoot == null) return;
            var s = damage.State; bool show = !s.IsClean; if (dmgRoot.gameObject.activeSelf != show) dmgRoot.gameObject.SetActive(show);
            if (!show) return;
            for (int z = 0; z < 4; z++) dmgBox[z].color = DamageColor(s[(DamageZone)z]);
            dmgBox[4].color = DamageColor(s.engine);
            if (!engineWarned && s.engine >= 0.5f) { engineWarned = true; Say("ДВИГУН ПОШКОДЖЕНО", 1.5f); }
        }

        void OnBanked(float p) { Say("+" + Mathf.RoundToInt(p), 1.2f); }
        void OnLost() { Say("ВТРАЧЕНО", 1.2f); }

        void OnDestroy() { if (spirit != null) spirit.PhaseChanged -= OnSpiritPhase; if (race != null) { race.CountdownTick -= OnCountdown; race.Announcement -= Say; } if (score != null) { score.ChainBanked -= OnBanked; score.ChainLost -= OnLost; } }

        void OnCountdown(int v) { if (center == null) return; center.Text = v > 0 ? v.ToString() : "СТАРТ"; centerUntil = UiClock.Now + 0.9f; }
        void Say(string text, float sec) { if (banner == null) return; banner.Text = text.ToUpperInvariant(); bannerUntil = UiClock.Now + sec; }

        static Color AngleColor(float a) { return a < 15f ? UIFactory.Dim : a < 30f ? UIFactory.Gold : a < 50f ? UIFactory.Green : a < 65f ? UIFactory.Orange : UIFactory.Red; }

        void Update()
        {
            if (race == null || car == null || bank == null) return;
            bool racing = race.State == RaceState.Racing || race.State == RaceState.Finish;
            time.Text = "ЧАС " + LapTimer.Format(racing ? race.RaceTime : 0f);
            string lt = race.LapLabel;
            if (race.Track != null && race.Track.rounds > 1) lt = "РАУНД " + race.CurrentRound + "/" + race.Track.rounds + "  " + Mathf.CeilToInt(race.RoundTimeLeft) + " С";
            else if (race.TimeLimit > 0f && racing) lt += (lt.Length > 0 ? "  " : "") + "ЛІМІТ " + Mathf.CeilToInt(Mathf.Max(0f, race.TimeLimit - race.RaceTime)) + " С";
            lap.Text = lt;
            pos.Text = race.RacerCount > 1 && race.Track != null && race.Track.raceType != RaceType.Tandem ? "П " + race.PlayerPosition + "/" + race.RacerCount : "";
            info.Text = race.ModeInfo;
            speed.Text = Mathf.RoundToInt(car.SpeedKmh).ToString("000"); gear.Text = car.Gear.ToString();
            float rf = Mathf.InverseLerp(car.Model.spec.idleRpm, car.Model.spec.redlineRpm, car.Rpm);
            rev.fillAmount = Mathf.Clamp01(rf); if (UIAssets.Sprite("revbar_fill") == null) rev.color = rf > 0.85f ? UIFactory.Red : UIFactory.Green;
            if (score != null)
            {
                bank.Text = Mathf.RoundToInt(score.TotalScore).ToString();
                pending.Text = score.PendingScore > 1f ? "+" + Mathf.RoundToInt(score.PendingScore) : "";
                mult.Text = score.ChainActive ? "X" + score.Multiplier.ToString("0.0") : "";
                mult.color = score.Multiplier >= 4f ? UIFactory.Gold : UIFactory.White;
            }
            if (detector != null && detector.IsDrifting) { angle.Text = "КУТ " + Mathf.RoundToInt(detector.CurrentAngle) + "°"; angle.color = AngleColor(detector.CurrentAngle); }
            else angle.Text = "";
            if (UiClock.Now > bannerUntil) banner.Text = "";
            if (UiClock.Now > centerUntil) center.Text = "";
            rival.Text = rivalTarget > 0f ? "СУПЕРНИК " + Mathf.RoundToInt(rivalTarget) : "";
            UpdateDamage(); UpdateSpirit();
            if (radioRoot != null && radioRoot.gameObject.activeSelf && UiClock.Now > radioUntil) radioRoot.gameObject.SetActive(false);
        }
    }
}
