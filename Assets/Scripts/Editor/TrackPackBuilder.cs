using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TougeDrift.Tracks;

namespace TougeDrift.EditorTools
{
    /// <summary>Gathers Art/Tracks/&lt;id&gt; (geometry, meta, chunk sprites) into Resources/TrackPacks/&lt;id&gt;.asset. Re-run after the artist re-bakes.</summary>
    public static class TrackPackBuilder
    {
        const string ArtDir = "Assets/Art/Tracks", PackDir = "Assets/Resources/TrackPacks";

        [MenuItem("TougeDrift/Build Track Packs")]
        public static void BuildAll()
        {
            ProjectBootstrap.EnsureFolder(PackDir);
            AssetDatabase.Refresh();
            foreach (var d in Directory.GetDirectories(ProjectBootstrap.ProjectRoot + "/" + ArtDir))
            {
                string id = Path.GetFileName(d);
                if (File.Exists(d + "/track_geometry.json") && File.Exists(d + "/meta.json")) Build(id);
            }
        }

        public static TrackPackSO Build(string id)
        {
            string dir = ArtDir + "/" + id;
            var meta = TrackMeta.FromJson(File.ReadAllText(ProjectBootstrap.ProjectRoot + "/" + dir + "/meta.json"));
            string path = PackDir + "/" + id + ".asset";
            var pack = AssetDatabase.LoadAssetAtPath<TrackPackSO>(path);
            if (pack == null) { pack = ScriptableObject.CreateInstance<TrackPackSO>(); AssetDatabase.CreateAsset(pack, path); }
            pack.trackId = id;
            pack.geometry = AssetDatabase.LoadAssetAtPath<TextAsset>(dir + "/track_geometry.json");
            pack.meta = AssetDatabase.LoadAssetAtPath<TextAsset>(dir + "/meta.json");
            var cs = new List<Sprite>(); var cc = new List<Vector2Int>(); var os = new List<Sprite>(); var oc = new List<Vector2Int>();
            foreach (var c in meta.chunks)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(dir + "/" + c.file);
                if (sp != null) { cs.Add(sp); cc.Add(new Vector2Int(c.x, c.y)); }
                string over = dir + "/chunk_" + c.x + "_" + c.y + "_over.png";
                var osp = AssetDatabase.LoadAssetAtPath<Sprite>(over);
                if (osp != null) { os.Add(osp); oc.Add(new Vector2Int(c.x, c.y)); }
            }
            pack.chunkSprites = cs.ToArray(); pack.chunkCoords = cc.ToArray(); pack.overSprites = os.ToArray(); pack.overCoords = oc.ToArray();
            var anim = new List<TrackPackSO.NamedSprite>(); var seen = new HashSet<string>();
            foreach (var a in meta.animatedProps) foreach (var f in a.frames)
                if (seen.Add(f)) { var sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/" + f); if (sp != null) anim.Add(new TrackPackSO.NamedSprite { name = f, sprite = sp }); }
            pack.animSprites = anim.ToArray();
            pack.coneSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/cone.png");
            pack.fujiBackdrop = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/fuji_backdrop.png");
            EditorUtility.SetDirty(pack);
            Debug.Log("TrackPack " + id + ": " + cs.Count + " chunks, " + os.Count + " overlays, " + anim.Count + " anim frames");
            return pack;
        }
    }
}
