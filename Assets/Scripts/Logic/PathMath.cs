using System;

namespace TougeDrift.Core
{
    /// <summary>Pure polyline helpers: arc length, nearest progress, point at distance, curvature (all in metres).</summary>
    public class PathMath
    {
        public readonly float[] x, y, cum;
        public readonly bool loop;
        public readonly float total;
        public int Count { get { return x.Length; } }

        public PathMath(float[] px, float[] py, bool isLoop)
        {
            x = px; y = py; loop = isLoop;
            int n = px.Length, segs = loop ? n : n - 1;
            cum = new float[n + 1];
            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % n;
                cum[i + 1] = cum[i] + Dist(px[i], py[i], px[j], py[j]);
            }
            for (int i = Math.Max(segs, 0) + 1; i <= n; i++) cum[i] = cum[Math.Max(segs, 0)];
            total = segs > 0 ? cum[segs] : 0f;
        }

        static float Dist(float ax, float ay, float bx, float by) { float dx = bx - ax, dy = by - ay; return (float)Math.Sqrt(dx * dx + dy * dy); }
        int Idx(int i) { int n = x.Length; return loop ? ((i % n) + n) % n : Math.Max(0, Math.Min(n - 1, i)); }

        public void PointAt(float d, out float px, out float py)
        {
            if (x.Length < 2 || total <= 0f) { px = x[0]; py = y[0]; return; }
            d = loop ? ((d % total) + total) % total : Math.Max(0f, Math.Min(total, d));
            int segs = loop ? x.Length : x.Length - 1, lo = 0, hi = segs;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (cum[mid] <= d) lo = mid; else hi = mid; }
            float len = cum[lo + 1] - cum[lo], t = len > 1e-4f ? (d - cum[lo]) / len : 0f;
            int a = Idx(lo), b = Idx(lo + 1);
            px = x[a] + (x[b] - x[a]) * t; py = y[a] + (y[b] - y[a]) * t;
        }

        /// <summary>Distance along the path of the nearest point; hint = last segment (-1 = full search). Also returns lateral distance.</summary>
        public float Project(float px, float py, ref int hint, out float lateral)
        {
            int segs = loop ? x.Length : x.Length - 1;
            int from = 0, to = segs - 1;
            if (hint >= 0 && segs > 24) { from = hint - 6; to = hint + 18; }
            float best = float.MaxValue, bestD = 0f; int bestSeg = 0;
            for (int s = from; s <= to; s++)
            {
                int i = loop ? ((s % segs) + segs) % segs : Math.Max(0, Math.Min(segs - 1, s));
                int j = Idx(i + 1);
                float abx = x[j] - x[i], aby = y[j] - y[i], l2 = abx * abx + aby * aby;
                float t = l2 > 1e-6f ? Clamp01(((px - x[i]) * abx + (py - y[i]) * aby) / l2) : 0f;
                float qx = x[i] + abx * t - px, qy = y[i] + aby * t - py, d2 = qx * qx + qy * qy;
                if (d2 < best) { best = d2; bestSeg = i; bestD = cum[i] + t * (float)Math.Sqrt(l2); }
            }
            if (hint >= 0 && segs > 24 && best > 900f) { hint = -1; return Project(px, py, ref hint, out lateral); }
            hint = bestSeg; lateral = (float)Math.Sqrt(best);
            return bestD;
        }

        public float Progress(float px, float py, ref int hint) { float l; return Project(px, py, ref hint, out l); }

        /// <summary>Unsigned curvature (1/m) from heading change over +-delta metres.</summary>
        public float CurvatureAt(float d, float delta = 4f)
        {
            float x0, y0, x1, y1, x2, y2;
            PointAt(d - delta, out x0, out y0); PointAt(d, out x1, out y1); PointAt(d + delta, out x2, out y2);
            float ax = x1 - x0, ay = y1 - y0, bx = x2 - x1, by = y2 - y1;
            float la = (float)Math.Sqrt(ax * ax + ay * ay), lb = (float)Math.Sqrt(bx * bx + by * by);
            if (la < 1e-4f || lb < 1e-4f) return 0f;
            float c = (ax * bx + ay * by) / (la * lb);
            return (float)Math.Acos(Math.Max(-1f, Math.Min(1f, c))) / delta;
        }

        static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
