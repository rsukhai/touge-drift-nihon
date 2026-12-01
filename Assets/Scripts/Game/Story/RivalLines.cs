using System.Collections.Generic;

namespace TougeDrift.Story
{
    /// <summary>What each named rival says when their spirit enters phase 2, phase 3 and breaks (RivalSpiritDriver). Voices: story/characters.md.</summary>
    public static class RivalLines
    {
        public class Set { public string name, portrait; public string[] lines; }   // lines: phase 2, phase 3, broken

        static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>
        {
            { "rival_01_kenji", S("КЕНДЗІ", "kenji", "Непогано. Але гора довга.", "Ти їдеш, як... ні, не може бути.", "Добре. Сьогодні гора твоя.") },
            { "rival_02_aiko", S("АЙКО", "aiko", "Кут 38, швидкість 72. Прийнятно.", "Твої цифри... кращі за мої.", "Перерахувала тричі. Ти виграв.") },
            { "rival_03_ryu", S("РЮ", "ryu", "Гей! Не смій мене обганяти!", "Тиск на максимум! ЗАРАЗ!", "...Чорт. Добре їдеш, малий.") },
            { "rival_04_goro", S("ГОРО", "goro", "Тихіше.", "Тепер слухай двигун.", "Чисто.") },
            { "rival_boss_shiro", S("СІРО", "shiro", "Туман густішає. Ти ще бачиш дорогу?", "Так він їхав. Саме так.", "Гора почула тебе.") },
            { "rival_05_yuna", S("ЮНА", "yuna", "Не поспішай. Веди.", "Ого. Ти справді не озираєшся.", "Добре. Тепер я за тобою.") },
            { "rival_06_kaito", S("КАЙТО", "kaito", "Бригадо, затисніть його!", "Я купив цю дорогу! Геть з неї!", "Неможливо... я ж заплатив за цю трасу.") },
        };

        static Set S(string name, string portrait, params string[] lines) { return new Set { name = name, portrait = portrait, lines = lines }; }

        public static Set For(string rivalId) { Set s; return rivalId != null && sets.TryGetValue(rivalId, out s) ? s : null; }

        /// <summary>Line for a spirit phase (2, 3, 4 = broken); empty when unknown.</summary>
        public static string Line(string rivalId, int phase)
        {
            var s = For(rivalId); int i = phase - 2;
            return s != null && i >= 0 && i < s.lines.Length ? s.lines[i] : "";
        }
    }
}
