using System.IO;
using UnityEngine;
using TougeDrift.Core;

namespace TougeDrift.Vehicle
{
    /// <summary>Per-car handling presets as JSON in persistentDataPath (handling_&lt;carId&gt;.json). Missing file = the arcade default.</summary>
    public static class HandlingStore
    {
        public static string PathFor(string carId) { return Path.Combine(Application.persistentDataPath, "handling_" + carId + ".json"); }

        public static HandlingTuning Load(string carId)
        {
            var t = HandlingTuning.Realism();
            try { string p = PathFor(carId); if (File.Exists(p)) { var saved = HandlingTuning.Realism(); saved.version = 0; JsonUtility.FromJsonOverwrite(File.ReadAllText(p), saved); if (saved.version == HandlingTuning.CurrentVersion) t = saved; } }
            catch (System.Exception e) { Debug.LogWarning("HandlingStore: " + e.Message); }
            return t;
        }

        public static void Save(string carId, HandlingTuning t)
        {
            try { File.WriteAllText(PathFor(carId), JsonUtility.ToJson(t, true)); }
            catch (System.Exception e) { Debug.LogWarning("HandlingStore: " + e.Message); }
        }

        public static void Reset(string carId) { try { string p = PathFor(carId); if (File.Exists(p)) File.Delete(p); } catch (System.Exception) { } }
    }
}
