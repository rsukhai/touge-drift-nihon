using System.Collections.Generic;

namespace TougeDrift.Story
{
    /// <summary>Daisuke's seven cassettes (one per event) and what each says; found ones are kept as achievements "cassette_&lt;trackId&gt;".</summary>
    public static class CassetteData
    {
        public static readonly string[] Tracks = { "race_01_touge_down", "race_02_docks", "race_03_shuto", "race_04_circuit", "race_05_boss", "race_06_akeno_pass", "race_07_resort" };
        static readonly string[] Lines =
        {
            "Гора не поспішає. Не поспішай і ти: газ - після апексу.",
            "У порту вітер з води. Він підкаже, де зірветься зад.",
            "Дощ чесний: він показує, хто керує, а хто тримається.",
            "Чисте коло - це тиша в руках. Слухай шини, не мотор.",
            "Сіро, якщо ти це чуєш: дякую, що їхав поруч.",
            "Веди так, щоб за тобою хотілося їхати.",
            "Дорогу не купиш. Її можна лише проїхати.",
        };

        public static string Key(string trackId) { return "cassette_" + trackId; }
        /// <summary>1-based number of the event's cassette, 0 if the event has none.</summary>
        public static int Number(string trackId) { return System.Array.IndexOf(Tracks, trackId) + 1; }
        public static string LineFor(string trackId) { int i = System.Array.IndexOf(Tracks, trackId); return i >= 0 ? Lines[i] : null; }
        public static int Found(List<string> achievements) { int n = 0; foreach (var t in Tracks) if (achievements.Contains(Key(t))) n++; return n; }
    }
}
