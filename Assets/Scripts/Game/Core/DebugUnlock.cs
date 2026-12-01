using System;
using UnityEngine;

namespace TougeDrift.Core
{
    /// <summary>
    /// Test switch "Unlock all events" for Settings/Debug. Static API so any UI can call it:
    /// <c>DebugUnlock.Toggle()</c>, <c>DebugUnlock.Set(true)</c>, <c>DebugUnlock.Enabled</c>.
    /// While on, CareerProgress treats every event as unlocked and ignores the REP requirement.
    /// The flag lives in PlayerPrefs (not in the career save), so it never changes real progress.
    /// </summary>
    public static class DebugUnlock
    {
        const string Key = "td_debug_unlock_all";
        static int state = -1;                       // -1 = not read yet

        public static event Action<bool> Changed;
        internal static void ResetStatics() { state = -1; Changed = null; }

        public static bool Enabled
        {
            get
            {
                if (state < 0) state = PlayerPrefs.GetInt(Key, 0) == 1 ? 1 : 0;
                return state == 1;
            }
        }

        public static void Set(bool on)
        {
            state = on ? 1 : 0;
            PlayerPrefs.SetInt(Key, state);
            PlayerPrefs.Save();
            Changed?.Invoke(on);
        }

        public static bool Toggle() { Set(!Enabled); return Enabled; }

        /// <summary>For tests: forget the cached value and the stored flag.</summary>
        public static void ResetForTests()
        {
            state = -1;
            PlayerPrefs.DeleteKey(Key);
        }
    }
}
