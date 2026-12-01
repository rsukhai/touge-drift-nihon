using System.Collections.Generic;
using UnityEngine;
using TougeDrift.Core;

namespace TougeDrift.Tracks
{
    /// <summary>Surface under a world position: distance to the centreline decides road vs off-road; polygons add water / sand / grass / snow; puddles on the road.</summary>
    public class TrackSurfaceMap : ISurfaceQuery, IRoadGuide
    {
        const float Cell = 8f;
        readonly float[] px, py, pw;        // centreline in world units, pw = half width
        readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
        readonly List<Vector2[]> polys = new List<Vector2[]>();
        readonly List<string> polyKinds = new List<string>();
        readonly List<Vector3> puddles = new List<Vector3>();   // x,y,radius in units
        readonly SurfaceInfo offroad;
        readonly float roadGrip, puddleGrip;
        readonly bool loop;

        public TrackSurfaceMap(TrackGeometry g, float roadGripMul, float puddleGripMul, string offroadKind)
        {
            loop = g.loop; roadGrip = roadGripMul; puddleGrip = puddleGripMul > 0f ? puddleGripMul : 1f;
            var sm = new List<AgSample>(g.samples);
            if (!g.loop && sm.Count > 1)
            {
                var a = sm[0]; var b = sm[sm.Count - 1];
                sm.Insert(0, new AgSample { x = a.x - a.tx * Mathf.Max(8f, g.runUpM), y = a.y - a.ty * Mathf.Max(8f, g.runUpM), w = a.w });
                sm.Add(new AgSample { x = b.x + b.tx * Mathf.Max(8f, g.runOutM), y = b.y + b.ty * Mathf.Max(8f, g.runOutM), w = b.w });
            }
            int n = sm.Count;
            px = new float[n]; py = new float[n]; pw = new float[n];
            float k = WorldScale.MetersToUnits(1f);
            for (int i = 0; i < n; i++) { px[i] = sm[i].x * k; py[i] = sm[i].y * k; pw[i] = sm[i].w * k * 0.5f; }
            float maxW = 0f; foreach (float w in pw) maxW = Mathf.Max(maxW, w);
            float reach = maxW + 0.5f;
            int segs = loop ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % n;
                int x0 = Mathf.FloorToInt((Mathf.Min(px[i], px[j]) - reach) / Cell), x1 = Mathf.FloorToInt((Mathf.Max(px[i], px[j]) + reach) / Cell);
                int y0 = Mathf.FloorToInt((Mathf.Min(py[i], py[j]) - reach) / Cell), y1 = Mathf.FloorToInt((Mathf.Max(py[i], py[j]) + reach) / Cell);
                for (int cx = x0; cx <= x1; cx++) for (int cy = y0; cy <= y1; cy++)
                {
                    long key = Key(cx, cy); List<int> l;
                    if (!grid.TryGetValue(key, out l)) { l = new List<int>(); grid[key] = l; }
                    l.Add(i);
                }
            }
            foreach (var z in g.zones)
            {
                var poly = new Vector2[z.poly.Length];
                for (int i = 0; i < poly.Length; i++) poly[i] = new Vector2(z.poly[i].x, z.poly[i].y) * k;
                polys.Add(poly); polyKinds.Add(z.type);
            }
            foreach (var p in g.props) if (p.type == "puddle") puddles.Add(new Vector3(p.x * k, p.y * k, 1.6f * k));
            offroad = Offroad(offroadKind);
        }

        static SurfaceInfo Offroad(string kind)
        {
            if (kind == "grass") return new SurfaceInfo { kind = SurfaceKind.Grass, grip = 0.70f, drag = 0.10f };
            return new SurfaceInfo { kind = SurfaceKind.Concrete, grip = 0.95f, drag = 0.02f };
        }

        static long Key(int x, int y) { return ((long)x << 32) ^ (uint)y; }

        public bool Nearest(Vector2 p, out float dist, out float halfWidth)
        {
            dist = float.MaxValue; halfWidth = 0f;
            List<int> l;
            if (!grid.TryGetValue(Key(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell)), out l)) return false;
            int n = px.Length;
            for (int k = 0; k < l.Count; k++)
            {
                int i = l[k], j = (i + 1) % n;
                float abx = px[j] - px[i], aby = py[j] - py[i], l2 = abx * abx + aby * aby;
                float t = l2 > 1e-6f ? Mathf.Clamp01(((p.x - px[i]) * abx + (p.y - py[i]) * aby) / l2) : 0f;
                float qx = px[i] + abx * t - p.x, qy = py[i] + aby * t - p.y, d = Mathf.Sqrt(qx * qx + qy * qy);
                if (d < dist) { dist = d; halfWidth = Mathf.Lerp(pw[i], pw[j], t); }
            }
            return true;
        }

        public bool Pull(Vector2 p, out Vector2 dir, out float depth)
        {
            dir = Vector2.zero; depth = 0f; List<int> l;
            if (!grid.TryGetValue(Key(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell)), out l)) return false;
            int n = px.Length; float best = float.MaxValue, hwBest = 0f; Vector2 bestQ = p;
            for (int k = 0; k < l.Count; k++)
            {
                int i = l[k], j = (i + 1) % n;
                float abx = px[j] - px[i], aby = py[j] - py[i], l2 = abx * abx + aby * aby;
                float t = l2 > 1e-6f ? Mathf.Clamp01(((p.x - px[i]) * abx + (p.y - py[i]) * aby) / l2) : 0f;
                var q = new Vector2(px[i] + abx * t, py[i] + aby * t); float d = (q - p).magnitude;
                if (d < best) { best = d; hwBest = Mathf.Lerp(pw[i], pw[j], t); bestQ = q; }
            }
            depth = Mathf.Clamp01((best - 0.65f * hwBest) / Mathf.Max(0.01f, 0.45f * hwBest));
            dir = best > 1e-4f ? (bestQ - p) / best : Vector2.zero;
            return depth > 0f;
        }

        public SurfaceInfo At(Vector2 p)
        {
            float d, hw;
            bool near = Nearest(p, out d, out hw);
            if (near && d <= hw)
            {
                foreach (var pd in puddles) if ((p - new Vector2(pd.x, pd.y)).sqrMagnitude <= pd.z * pd.z)
                    return new SurfaceInfo { kind = SurfaceKind.Road, grip = Mathf.Min(roadGrip, puddleGrip), drag = 0f };
                return new SurfaceInfo { kind = SurfaceKind.Road, grip = roadGrip, drag = 0f };
            }
            for (int i = 0; i < polys.Count; i++)
            {
                if (!Inside(polys[i], p)) continue;
                switch (polyKinds[i])
                {
                    case "water": return new SurfaceInfo { kind = SurfaceKind.Water, grip = 0.4f, drag = 0.6f };
                    case "sand": return new SurfaceInfo { kind = SurfaceKind.Sand, grip = 0.55f, drag = 0.4f };
                    case "snow": return new SurfaceInfo { kind = SurfaceKind.Snow, grip = 0.5f, drag = 0.15f };
                    case "grass": return new SurfaceInfo { kind = SurfaceKind.Grass, grip = 0.70f, drag = 0.10f };
                }
            }
            return offroad;
        }

        public static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }
    }
}
