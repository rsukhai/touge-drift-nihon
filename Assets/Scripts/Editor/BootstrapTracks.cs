using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TougeDrift.Data;

namespace TougeDrift.EditorTools
{
    // Track rules come from docs/10_pivot2d/design/tracks/<id>.json ("rules", grid, weather); rivals from DEV_HANDOFF.md (legacy RivalSpec).
    public static partial class ProjectBootstrap
    {
        static readonly string[] TrackIds = { GameIds.Race01, GameIds.Race02, GameIds.Race03, GameIds.Race04, GameIds.Race05, GameIds.Race06, GameIds.Race07 };

        static List<TrackDataSO> BuildTracks(bool ow)
        {
            var list = new List<TrackDataSO>();
            for (int i = 0; i < TrackIds.Length; i++)
            {
                var so = GetOrCreate<TrackDataSO>(TracksDir, TrackIds[i], ow, out bool fill);
                if (fill) { FillTrack(so, TrackIds[i], i); EditorUtility.SetDirty(so); }
                list.Add(so);
            }
            return list;
        }

        static void FillTrack(TrackDataSO t, string id, int idx)
        {
            var j = MiniJson.Parse(File.ReadAllText(DesignPath("tracks/" + id + ".json")));
            var rules = MiniJson.Obj(j, "rules"); var med = MiniJson.Obj(rules, "medals"); var pay = MiniJson.Obj(rules, "payout"); var wx = MiniJson.Obj(j, "weather");
            t.id = id; t.nameUk = MiniJson.S(j, "nameUk"); t.displayName = t.nameUk; t.theme = MiniJson.S(j, "theme"); t.sceneName = SceneLoaderRace;
            string type = MiniJson.S(j, "type");
            t.raceType = type == "Sprint" ? RaceType.Sprint : type == "TimeAttack" ? RaceType.TimeAttack : type == "Tandem" ? RaceType.Tandem : RaceType.DriftScore;
            string tod = MiniJson.S(j, "timeOfDay");
            t.timeOfDay = tod == "dawn" ? TimeOfDay.Dawn : tod == "day" ? TimeOfDay.Day : tod == "dusk" ? TimeOfDay.Dusk : TimeOfDay.Night;
            t.rain = MiniJson.B(wx, "rain"); t.weather = t.rain ? Weather.Rain : Weather.Clear; t.fog = MiniJson.F(wx, "fog");
            t.gripMultiplier = MiniJson.F(wx, "gripMul", 1f); t.puddleGripMultiplier = MiniJson.F(wx, "puddleGripMul", 1f);
            if (t.puddleGripMultiplier <= 0f) t.puddleGripMultiplier = 1f;
            t.offroad = MiniJson.S(MiniJson.Obj(j, "offroad"), "default", "grass");
            t.timeLimitSeconds = MiniJson.F(rules, "timeLimitSec"); t.requireFinish = MiniJson.B(rules, "requireFinish");
            t.checkpointBonusSeconds = MiniJson.F(rules, "checkpointBonusSec");
            t.maxTimeLimitSeconds = id == GameIds.Race01 ? 250f : 0f;
            t.rounds = MiniJson.I(rules, "rounds", 1); t.roundTimeSeconds = MiniJson.F(rules, "roundTimeSec"); t.goldMinRound = MiniJson.F(med, "goldMinRound");
            t.laps = id == GameIds.Race04 ? MiniJson.I(rules, "scoredLaps", 3) : 1; t.warmupLaps = MiniJson.I(rules, "warmupLaps");
            t.conePenaltyPoints = MiniJson.F(rules, "conePenalty", 100f); t.coneTimePenaltySeconds = MiniJson.F(rules, "coneTimePenaltySec", 0.3f);
            t.contactPenaltyPoints = MiniJson.F(rules, "contactPenalty");
            float b = MiniJson.F(med, "bronze"), s = MiniJson.F(med, "silver"), g = MiniJson.F(med, "gold");
            t.medalThresholds = new[] { b, s, g };
            if (t.raceType == RaceType.Tandem) t.medalThresholds = new[] { 5f, 12f, 22f };
            t.rewardMoney = new[] { MiniJson.I(pay, "bronze"), MiniJson.I(pay, "silver"), MiniJson.I(pay, "gold") };
            t.rewardRep = new[] { 30, 50, 80 };
            t.unlockedByDefault = idx == 0; t.unlocksRaceId = idx < TrackIds.Length - 1 ? TrackIds[idx + 1] : null;
            t.repRequired = id == GameIds.Race05 ? 250 : 0;
            t.tandemGapMeters = 7f; t.suddenDeathMeters = 0.35f * MiniJson.F(j, "lengthM", 1500f);
            t.driftZonesOnly = false;
            var grid = MiniJson.Obj(j, "startGrid"); t.playerSlot = MiniJson.I(grid, "playerSlot");
            var slots = new List<RivalSlot>(); var ids = new List<string>(); string duel = null;
            foreach (var o in MiniJson.Arr(j, "rival_grid") ?? new List<object>())
            {
                var rs = new RivalSlot { rivalId = MiniJson.S(o, "rivalId"), carId = MiniJson.S(o, "carId"), slot = MiniJson.I(o, "slot"), mode = MiniJson.S(o, "mode") };
                slots.Add(rs);
                if (rs.mode == "ghost") duel = rs.rivalId; else if (rs.mode == "tandem") { ids.Add(rs.rivalId); duel = rs.rivalId; }
                else { ids.Add(rs.rivalId); if (duel == null && !rs.rivalId.Contains("filler") && !rs.rivalId.Contains("crew")) duel = rs.rivalId; }   // the named racer (Ryu, Kaito)
            }
            t.grid = slots.ToArray(); t.rivalIds = ids.ToArray(); t.duelRivalId = duel;
            BalanceSpeed(t, id);
        }

        const string SceneLoaderRace = "Race";

        /// <summary>Time limits / medals rescaled for real speeds (docs/10_pivot2d/dev/balance_speed.md): reference times from BalanceTests (AE86 ideal driver) x the original driver/limit ratios.</summary>
        public static void BalanceSpeed(TrackDataSO t, string id)
        {   // reference (ideal AE86) times from BalanceTests: 151.9 / 82.9 per lap / 123.6 / 82.7 per lap / 128.3 / 91.6 / 101.6 s
            if (id == GameIds.Race01) { t.timeLimitSeconds = 180f; t.checkpointBonusSeconds = 10f; t.maxTimeLimitSeconds = 235f; }
            else if (id == GameIds.Race03) { t.timeLimitSeconds = 220f; }
            // race_04: 3 scored laps = 248 s ideal; gold 1.10x, silver 1.20x, bronze 1.35x (was 250 / 265 / 290: gold at 1.01x ideal was out of reach for the AE86)
            else if (id == GameIds.Race04) { t.timeLimitSeconds = 530f; t.medalThresholds = new[] { 335f, 298f, 273f }; }
            else if (id == GameIds.Race07) { t.timeLimitSeconds = 180f; }   // 1.77x the 101.6 s reference, like race_03
        }

        static List<RivalDataSO> BuildRivals(bool ow)
        {
            return Make<RivalDataSO>(RivalsDir, ow,
                (GameIds.RivalKenji, r => { Rival(r, GameIds.RivalKenji, "Кендзі «Тофу»", GameIds.CarAe86, RivalStyle.Cautious, .25f, .45f, .08f, .06f, 40f, 3.0f, .40f, .45f, "Тихіше їдеш, далі будеш."); r.targetScore = 10000f; r.paint = Hex("E8620C"); }),
                (GameIds.RivalAiko, r => { Rival(r, GameIds.RivalAiko, "Айко", GameIds.CarS15, RivalStyle.Technical, .40f, .70f, .05f, .05f, 30f, 1.5f, .30f, .30f, "У кожного повороту є ідеальна лінія."); r.targetScore = 30000f; r.paint = Hex("1F4FA3"); }),
                (GameIds.RivalRyu, r => { Rival(r, GameIds.RivalRyu, "Рю", GameIds.CarFd3s, RivalStyle.Aggressive, .90f, .65f, .10f, .04f, 50f, 2.5f, .80f, .35f, "Гальмо? Не чув."); r.contactTendency = .70f; }),
                (GameIds.RivalGoro, r => { Rival(r, GameIds.RivalGoro, "Горо", GameIds.CarA80, RivalStyle.Power, .60f, .75f, .04f, .03f, 25f, 1.0f, .50f, .28f, "Потужність вирішує все."); r.ghostLapSec = 88.5f; }),
                (GameIds.RivalBoss, r => { Rival(r, GameIds.RivalBoss, "Сіро «Привид Харуки»", GameIds.CarBossSkyline, RivalStyle.Boss, .55f, .95f, .02f, 0f, 20f, .3f, .20f, .15f, "Його задніх вогнів ще ніхто не бачив."); r.isBoss = true; }),
                (GameIds.RivalFiller1, r => Rival(r, GameIds.RivalFiller1, "Гонщик А", GameIds.Car180sx, RivalStyle.Cautious, .30f, .40f, .05f, .05f, 40f, 3.0f, .40f, .45f, "")),
                (GameIds.RivalFiller2, r => Rival(r, GameIds.RivalFiller2, "Гонщик Б", GameIds.CarAe86, RivalStyle.Cautious, .30f, .40f, .05f, .05f, 40f, 3.0f, .40f, .45f, "")),
                // Act IV (2026-11-29): docs/10_pivot2d/design/story_act4.md
                (GameIds.RivalYuna, r => { Rival(r, GameIds.RivalYuna, "Юна «Сова»", GameIds.Car180sx, RivalStyle.Technical, .45f, .88f, .02f, 0f, 20f, .6f, .25f, .18f, "Не відставай. І не обганяй."); r.paint = Hex("3FB68B"); }),
                (GameIds.RivalKaito, r => { Rival(r, GameIds.RivalKaito, "Кайто Накамура", GameIds.CarA80, RivalStyle.Aggressive, .95f, .82f, .06f, .03f, 40f, 1.0f, .35f, .20f, "Я не гальмую перед бідними."); r.contactTendency = .90f; r.paint = Hex("F2F2EE"); }),
                (GameIds.RivalCrew1, r => { Rival(r, GameIds.RivalCrew1, "Бригадир Тоцука", GameIds.CarFd3s, RivalStyle.Aggressive, .85f, .60f, .06f, .04f, 40f, 2.0f, .40f, .30f, ""); r.contactTendency = .85f; r.paint = Hex("5A6068"); }),
                (GameIds.RivalCrew2, r => { Rival(r, GameIds.RivalCrew2, "Охоронець Мурата", GameIds.CarS15, RivalStyle.Aggressive, .80f, .55f, .06f, .04f, 40f, 2.5f, .45f, .30f, ""); r.contactTendency = .80f; r.paint = Hex("101114"); })
            );
        }

        static Color Hex(string rgb) { Color c; ColorUtility.TryParseHtmlString("#" + rgb, out c); return c; }

        static void Rival(RivalDataSO r, string id, string name, string carId, RivalStyle style, float aggression, float skill, float boost, float slow,
            float distStart, float mistakesPerMin, float severity, float reaction, string line)
        {
            r.id = id; r.displayName = name; r.carId = carId; r.style = style; r.aggression = aggression; r.skill = skill;
            r.rubberBoostMax = boost; r.rubberSlowMax = slow; r.rubberDistStart = distStart;
            r.mistakesPerMin = mistakesPerMin; r.mistakeSeverity = severity; r.reactionTime = reaction; r.introLine = line;
        }
    }
}
