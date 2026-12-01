using UnityEngine;
using TougeDrift.Core;

namespace TougeDrift.Data
{
    public enum TuningCategory { Engine, Intake, Exhaust, Gears, Suspension, Stabilizers, Tires, Brakes, Weight, Aero, Differential, AngleKit }
    public enum TuningGroup { Power, Chassis, Body, Drift }

    /// <summary>One tuning part (docs/01_design/gdd/tuning_parts_table.md). Runtime modifiers on top of CarDataSO; the car asset is never changed.</summary>
    [CreateAssetMenu(menuName = "TougeDrift/Tuning Part", fileName = "part_new")]
    public class TuningPartSO : ScriptableObject
    {
        public string id = "part_new";
        public TuningCategory category;
        public TuningGroup group;
        [Range(1, 3)] public int tier = 1;                 // 1 Street, 2 Sport, 3 Pro
        public string displayName;
        [TextArea] public string description;
        public float priceFrac = 0.03f;                    // of CarDataSO.tuningBasePrice
        public int requiresRep = 30;
        public string requiresFlag;                        // story flag, e.g. ryu_defeated
        [Tooltip("Parts in one exclusive group replace each other (default = category; drift and grip tyres share 'tires').")]
        public string exclusiveGroup;
        public PartMods mods = PartMods.Neutral;

        public string ExclusiveKey => string.IsNullOrEmpty(exclusiveGroup) ? category.ToString() : exclusiveGroup;
    }

    /// <summary>8 body colours from docs/01_design/ui/tuning_screen.md section 5.</summary>
    public static class CosmeticData
    {
        public const int PaintPrice = 1500;
        public static readonly string[] PaintIds = { "paint_01", "paint_02", "paint_03", "paint_04", "paint_05", "paint_06", "paint_07", "paint_08" };
        public static readonly string[] PaintNames = { "Pearl White", "Jet Black", "Racing Red", "Midnight Purple", "Bay Blue", "Sunset Orange", "Mint Green", "Gunmetal" };
        static readonly string[] Hex = { "F2F2EE", "101114", "C8102E", "3B1E5A", "1F4FA3", "E8620C", "3FB68B", "5A6068" };

        // ---- spirit trophies (2026-11-29): breaking a rival's spirit the first time unlocks their colour, free, for every car ----
        // the last one is not a rival's: all 7 of Daisuke's cassettes (CassetteData) open "Пам'ять Дайсуке"
        public const string DaisukeTrophy = "paint_r_daisuke", CassettesKey = "cassettes";
        public static readonly string[] TrophyIds = { "paint_r_kenji", "paint_r_aiko", "paint_r_ryu", "paint_r_goro", "paint_r_shiro", "paint_r_yuna", "paint_r_kaito", DaisukeTrophy };
        public static readonly string[] TrophyRivals = { "rival_01_kenji", "rival_02_aiko", "rival_03_ryu", "rival_04_goro", "rival_boss_shiro", "rival_05_yuna", "rival_06_kaito", CassettesKey };
        public static readonly string[] TrophyNames = { "Тофу Кендзі", "Небо Айко", "Полум'я Рю", "Тиша Горо", "Привид Сіро", "Сова Юни", "Золото Кайто", "Пам'ять Дайсуке" };
        public static readonly string[] TrophyOwners = { "КЕНДЗІ", "АЙКО", "РЮ", "ГОРО", "СІРО", "ЮНА", "КАЙТО", "КАСЕТИ" };
        static readonly string[] TrophyHex = { "F2D6A0", "45B8E6", "D94E1F", "3A4A3F", "9A9CA8", "6A3FB0", "D4AF37", "E9E2CF" };

        public static bool IsTrophy(string paintId) { return System.Array.IndexOf(TrophyIds, paintId) >= 0; }
        /// <summary>Achievement key set when the rival's spirit is broken for the first time.</summary>
        public static string SpiritKey(string rivalId) { return "spirit_" + rivalId; }
        public static string TrophyFor(string rivalId) { int i = System.Array.IndexOf(TrophyRivals, rivalId); return i >= 0 ? TrophyIds[i] : null; }
        public static string RivalOfTrophy(string paintId) { int i = System.Array.IndexOf(TrophyIds, paintId); return i >= 0 ? TrophyRivals[i] : null; }
        public static string OwnerOfTrophy(string paintId) { int i = System.Array.IndexOf(TrophyIds, paintId); return i >= 0 ? TrophyOwners[i] : ""; }

        /// <summary>Display name of any paint (shop colour or trophy).</summary>
        public static string NameOf(string paintId)
        {
            int i = System.Array.IndexOf(PaintIds, paintId); if (i >= 0) return PaintNames[i];
            i = System.Array.IndexOf(TrophyIds, paintId); return i >= 0 ? TrophyNames[i] : paintId;
        }

        public static Color PaintColor(string paintId)
        {
            int i = System.Array.IndexOf(PaintIds, paintId); string hex = i >= 0 ? Hex[i] : null;
            if (hex == null) { i = System.Array.IndexOf(TrophyIds, paintId); if (i >= 0) hex = TrophyHex[i]; }
            if (hex == null) return Color.white;
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }
    }
}
