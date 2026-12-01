using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TougeDrift.Data;

namespace TougeDrift.EditorTools
{
    /// <summary>
    /// One-click generation of all ScriptableObject data: 6 cars (from design/car_params_2d.json), 38 tuning parts, 7 rivals, 5 tracks
    /// (rules from design/tracks/*.json), the GameDatabase and the track packs. IDs from docs/10_pivot2d/BRIEF_2D.md.
    /// </summary>
    public static partial class ProjectBootstrap
    {
        const string CarsDir = "Assets/ScriptableObjects/Cars";
        const string TracksDir = "Assets/ScriptableObjects/Tracks";
        const string RivalsDir = "Assets/ScriptableObjects/Rivals";
        const string ResourcesDir = "Assets/Resources";
        public const string DesignDir = "../docs/10_pivot2d/design";

        [MenuItem("TougeDrift/Create All Data (overwrite)")]
        public static void CreateAllBatch() { Run(true); }

        /// <summary>Creates only the assets that do not exist yet (new tracks / rivals), keeps every existing one, rebuilds the database,
        /// the unlock chain and the packs. Batch: -executeMethod TougeDrift.EditorTools.ProjectBootstrap.AddNewBatch (TOUGE_DESIGN_DIR = docs/10_pivot2d/design).</summary>
        [MenuItem("TougeDrift/Add New Data (keep existing)")]
        public static void AddNewBatch() { Run(false); }

        static void Run(bool overwrite)
        {
            foreach (var d in new[] { CarsDir, TracksDir, RivalsDir, PartsDir, ResourcesDir }) EnsureFolder(d);
            var cars = BuildCars(overwrite);
            var rivals = BuildRivals(overwrite);
            foreach (var r in rivals)   // live Kenji / Aiko (2026-11-29): own colours also on existing assets, so they never look like the player's car
                if (r.paint.a <= 0f && (r.id == GameIds.RivalKenji || r.id == GameIds.RivalAiko)) { r.paint = Hex(r.id == GameIds.RivalKenji ? "E8620C" : "1F4FA3"); EditorUtility.SetDirty(r); }
            var tracks = BuildTracks(overwrite);
            for (int i = 0; i < tracks.Count; i++)   // linear career: each event unlocks the next one (race_05 -> Act IV)
            {
                string next = i + 1 < tracks.Count ? tracks[i + 1].id : null;
                if (tracks[i].unlocksRaceId != next) { tracks[i].unlocksRaceId = next; EditorUtility.SetDirty(tracks[i]); }
                BalanceSpeed(tracks[i], tracks[i].id); EditorUtility.SetDirty(tracks[i]);   // time limits / time medals also on existing assets
            }
            var parts = BuildParts(overwrite);
            var db = GetOrCreate<GameDatabase>(ResourcesDir, GameDatabase.ResourceName, true, out _);
            db.cars = cars; db.tracks = tracks; db.rivals = rivals; db.parts = parts;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            TrackPackBuilder.BuildAll();
            UIAssetsBuilder.Build();
            FxAssetsBuilder.Build();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("TougeDrift: created " + cars.Count + " cars, " + tracks.Count + " tracks, " + rivals.Count + " rivals, " + parts.Count + " parts, GameDatabase");
        }

        public static T GetOrCreate<T>(string dir, string name, bool overwrite, out bool fill) where T : ScriptableObject
        {
            string path = dir + "/" + name + ".asset";
            var so = AssetDatabase.LoadAssetAtPath<T>(path);
            if (so == null) { so = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(so, path); fill = true; }
            else fill = overwrite;
            return so;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }

        static List<T> Make<T>(string dir, bool overwrite, params (string id, Action<T> fill)[] items) where T : ScriptableObject
        {
            var list = new List<T>();
            foreach (var (id, fill) in items)
            {
                var so = GetOrCreate<T>(dir, id, overwrite, out bool doFill);
                if (doFill) { fill(so); EditorUtility.SetDirty(so); }
                list.Add(so);
            }
            return list;
        }

        public static string ProjectRoot { get { return System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..")); } }
        /// <summary>Design docs folder: TOUGE_DESIGN_DIR if set (the project lives in ~/UnityProjects, the docs stayed in the repo), else ../docs next to the project.</summary>
        public static string DesignPath(string rel)
        {
            string env = Environment.GetEnvironmentVariable("TOUGE_DESIGN_DIR");
            string dir = !string.IsNullOrEmpty(env) ? env : System.IO.Path.Combine(ProjectRoot, DesignDir);
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(dir, rel));
        }
    }
}
