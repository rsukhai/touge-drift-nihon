using System.Collections.Generic;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Race;

namespace TougeDrift.Tracks
{
    /// <summary>Builds a track in the scene from a TrackPackSO: chunk sprites, wall / prop colliders, cones, gates, surfaces, racing line and the start grid.</summary>
    public static class TrackLoader
    {
        static float U(float m) { return WorldScale.MetersToUnits(m); }
        static Vector2 U(float x, float y) { return new Vector2(U(x), U(y)); }

        public static TrackRuntime Build(TrackDataSO data, TrackPackSO pack)
        {
            var g = TrackGeometry.FromJson(pack.geometry.text);
            var meta = TrackMeta.FromJson(pack.meta.text);
            var rt = new TrackRuntime { geometry = g, meta = meta, root = new GameObject("Track_" + g.id) };
            var pts = new Vector2[g.samples.Length];
            for (int i = 0; i < pts.Length; i++) pts[i] = U(g.samples[i].x, g.samples[i].y);
            rt.path = new WaypointPath2D(pts, g.loop);
            rt.surfaces = new TrackSurfaceMap(g, data != null ? data.gripMultiplier : 1f, data != null ? data.puddleGripMultiplier : 1f, data != null ? data.offroad : "grass");
            float wm = meta.chunksX * meta.chunkMeters, hm = meta.chunksY * meta.chunkMeters;
            rt.bounds = new Bounds(U(meta.origin.x + wm * 0.5f, meta.origin.y + hm * 0.5f), new Vector3(U(wm), U(hm), 1));
            BuildChunks(rt, pack);
            Color bg; if (ColorUtility.TryParseHtmlString(meta.backgroundColor, out bg)) rt.backgroundColor = bg;
            TougeDrift.FX.AnimatedProps.Build(rt, pack, meta);
            BuildColliders(rt, g, pack);
            rt.checkpoints = BuildGates(rt, g, false);
            if (data != null && data.raceType == RaceType.Tandem)
            {
                var rev = new Vector2[pts.Length]; for (int i = 0; i < pts.Length; i++) rev[i] = pts[pts.Length - 1 - i];
                rt.ReversePath = new WaypointPath2D(rev, false);
                rt.reverseCheckpoints = BuildGates(rt, g, true);
            }
            FillGrid(g.startGrid, rt.gridPos, rt.gridRot);
            FillGrid(g.startGridReverse, rt.reverseGridPos, rt.reverseGridRot);
            return rt;
        }

        static void FillGrid(AgSlot[] slots, List<Vector2> pos, List<float> rot)
        {
            var sorted = new List<AgSlot>(slots); sorted.Sort((a, b) => a.slot.CompareTo(b.slot));
            foreach (var s in sorted) { pos.Add(U(s.x, s.y)); rot.Add(s.headingDeg - 90f); }
        }

        static void BuildChunks(TrackRuntime rt, TrackPackSO pack)
        {
            var meta = rt.meta;
            var parent = new GameObject("Chunks").transform; parent.SetParent(rt.root.transform, false);
            float chunkUnits = U(meta.chunkMeters);
            for (int i = 0; pack.chunkSprites != null && i < pack.chunkSprites.Length; i++)
                MakeChunk(rt, parent, pack.chunkSprites[i], pack.chunkCoords[i], meta, chunkUnits, -100, "chunk");
            for (int i = 0; pack.overSprites != null && i < pack.overSprites.Length; i++)
                MakeChunk(rt, parent, pack.overSprites[i], pack.overCoords[i], meta, chunkUnits, 50, "over");
        }

        static void MakeChunk(TrackRuntime rt, Transform parent, Sprite sp, Vector2Int c, TrackMeta meta, float chunkUnits, int order, string prefix)
        {
            if (sp == null) return;
            var go = new GameObject(prefix + "_" + c.x + "_" + c.y); go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(U(meta.origin.x) + c.x * chunkUnits, U(meta.origin.y) + c.y * chunkUnits, 0);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingOrder = order;
            rt.chunkRenderers.Add(sr); rt.chunkBounds.Add(new Bounds(go.transform.position + new Vector3(chunkUnits, chunkUnits, 0) * 0.5f, new Vector3(chunkUnits, chunkUnits, 1)));
        }

        static void BuildColliders(TrackRuntime rt, TrackGeometry g, TrackPackSO pack)
        {
            var parent = new GameObject("Colliders").transform; parent.SetParent(rt.root.transform, false);
            var wallMat = new PhysicsMaterial2D("wall") { friction = 0f, bounciness = 0.12f };
            foreach (var w in g.walls)
            {
                if (w.points == null || w.points.Length < 2) continue;
                var go = new GameObject("wall_" + w.type + "_" + w.side); go.transform.SetParent(parent, false);
                var ec = go.AddComponent<EdgeCollider2D>();
                var list = new List<Vector2>(w.points.Length);
                foreach (var p in w.points) list.Add(U(p.x, p.y));
                ec.points = list.ToArray(); ec.sharedMaterial = wallMat;
            }
            var solids = new GameObject("Solids"); solids.transform.SetParent(parent, false);
            var body = solids.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Static;
            foreach (var p in g.props)
            {
                if (p.layer == "dynamic") { BuildCone(parent, U(p.x, p.y), pack.coneSprite); continue; }
                if (p.collider == null || string.IsNullOrEmpty(p.collider.shape)) continue;
                if (p.collider.shape == "circle")
                {
                    var c = solids.AddComponent<CircleCollider2D>(); c.offset = U(p.x, p.y); c.radius = Mathf.Max(0.12f, U(p.collider.radiusM)); c.sharedMaterial = wallMat;
                }
                else
                {
                    var rgo = new GameObject("solid_" + p.type); rgo.transform.SetParent(solids.transform, false);
                    rgo.transform.position = U(p.x, p.y); rgo.transform.rotation = Quaternion.Euler(0, 0, p.rotDeg);
                    var bc = rgo.AddComponent<BoxCollider2D>(); bc.size = U(p.collider.widthM, p.collider.heightM); bc.sharedMaterial = wallMat;
                }
            }
        }

        static void BuildCone(Transform parent, Vector2 pos, Sprite sprite)
        {
            var go = new GameObject("cone"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var rb = go.AddComponent<Rigidbody2D>(); rb.mass = 4f; rb.gravityScale = 0f; rb.linearDamping = 3.5f; rb.angularDamping = 3f;
            var cc = go.AddComponent<CircleCollider2D>(); cc.radius = 0.28f;
            go.AddComponent<TrackCone2D>();
            var sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = 5;
            if (sprite != null) sr.sprite = sprite; else { sr.sprite = null; }
        }

        static CheckpointSystem BuildGates(TrackRuntime rt, TrackGeometry g, bool reverse)
        {
            var sys = new GameObject(reverse ? "CheckpointsReverse" : "Checkpoints").AddComponent<CheckpointSystem>();
            sys.transform.SetParent(rt.root.transform, false);
            var gates = new List<AgLine>(g.checkpoints); gates.Sort((a, b) => a.s.CompareTo(b.s));
            var list = new List<Checkpoint>();
            var seq = new List<AgLine>();
            if (reverse) { for (int i = gates.Count - 1; i >= 0; i--) seq.Add(gates[i]); seq.Add(g.startLine); }
            else { seq.AddRange(gates); seq.Add(g.finishLine); }
            foreach (var c in seq)
            {
                Vector2 dir = new Vector2(c.tx, c.ty).normalized * (reverse ? -1f : 1f);
                var go = new GameObject("cp_" + list.Count); go.transform.SetParent(sys.transform, false);
                go.transform.position = U(c.x, c.y); go.transform.rotation = Quaternion.Euler(0, 0, WaypointPath2D.AngleOf(dir));
                var bc = go.AddComponent<BoxCollider2D>(); bc.isTrigger = true;
                bc.size = new Vector2(U(c.widthM + 4f), 0.8f);
                list.Add(go.AddComponent<Checkpoint>());
            }
            sys.Register(list);
            return sys;
        }
    }
}
