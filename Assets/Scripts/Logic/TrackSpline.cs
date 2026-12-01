using System;
using System.Collections.Generic;

namespace TougeDrift.Core
{
    /// <summary>
    /// Centripetal Catmull-Rom spline through the design control points (track_schema.md section 3), resampled every
    /// stepM metres, with road width overrides smoothed over 10 m. Pure maths, units = metres.
    /// </summary>
    public sealed class TrackSpline
    {
        public struct WidthOverride { public float from, to, widthM; }

        public float[] x, y, s, width;      // samples: position, cumulative arc length, full road width
        public float length;
        public bool loop;
        public int Count { get { return x.Length; } }

        public static TrackSpline Build(IList<float[]> ctrl, bool loop, float baseWidth, IList<WidthOverride> overrides, float stepM = 0.5f)
        {
            var pts = new List<float[]>(ctrl);
            int n = pts.Count;
            var dense = new List<float[]>();
            int segs = loop ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                float[] p0 = loop ? pts[(i - 1 + n) % n] : (i == 0 ? Reflect(pts[0], pts[1]) : pts[i - 1]);
                float[] p1 = pts[i], p2 = pts[(i + 1) % n];
                float[] p3 = loop ? pts[(i + 2) % n] : (i + 2 < n ? pts[i + 2] : Reflect(pts[n - 1], pts[n - 2]));
                int steps = Math.Max(8, (int)(Dist(p1, p2) / 0.5f));
                for (int k = 0; k < steps; k++) dense.Add(CentripetalPoint(p0, p1, p2, p3, k / (float)steps));
            }
            if (!loop) dense.Add(pts[n - 1]);

            var ts = new TrackSpline { loop = loop };
            int dn = dense.Count;
            var cum = new float[dn + (loop ? 1 : 0)];
            for (int i = 1; i < cum.Length; i++) cum[i] = cum[i - 1] + Dist(dense[i - 1], dense[i % dn]);
            ts.length = cum[cum.Length - 1];
            int m = Math.Max(2, (int)Math.Floor(ts.length / stepM) + (loop ? 0 : 1));
            ts.x = new float[m]; ts.y = new float[m]; ts.s = new float[m]; ts.width = new float[m];
            int j = 0;
            for (int i = 0; i < m; i++)
            {
                float d = loop ? ts.length * i / m : Math.Min(ts.length, i * stepM);
                while (j < cum.Length - 2 && cum[j + 1] < d) j++;
                float seg = Math.Max(1e-6f, cum[j + 1] - cum[j]), t = (d - cum[j]) / seg;
                float[] a = dense[j % dn], b = dense[(j + 1) % dn];
                ts.x[i] = a[0] + (b[0] - a[0]) * t; ts.y[i] = a[1] + (b[1] - a[1]) * t; ts.s[i] = d;
            }
            // widths: raw piecewise values, then smoothed with a +-10 m window (twice)
            var raw = new float[m];
            for (int i = 0; i < m; i++)
            {
                float tt = ts.s[i] / Math.Max(1f, ts.length), w = baseWidth;
                if (overrides != null) foreach (var o in overrides) if (tt >= o.from && tt < o.to) w = o.widthM;
                raw[i] = w;
            }
            int win = Math.Max(1, (int)(10f / Math.Max(0.1f, ts.length / m)));
            ts.width = Smooth(Smooth(raw, win, loop), win, loop);
            return ts;
        }

        static float[] Smooth(float[] a, int win, bool loop)
        {
            int n = a.Length; var r = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sum = 0; int cnt = 0;
                for (int k = -win; k <= win; k++)
                {
                    int idx = i + k;
                    if (loop) idx = ((idx % n) + n) % n; else if (idx < 0 || idx >= n) continue;
                    sum += a[idx]; cnt++;
                }
                r[i] = sum / cnt;
            }
            return r;
        }


        public void PointAtDist(float d, out float px, out float py, out float tx, out float ty)
        {
            int n = x.Length;
            if (loop) d = ((d % length) + length) % length; else d = Math.Max(0f, Math.Min(length, d));
            float step = length / (loop ? n : n - 1);
            int i = Math.Min(n - 1, (int)(d / step)); int k = loop ? (i + 1) % n : Math.Min(n - 1, i + 1);
            float t = (d - i * step) / step;
            px = x[i] + (x[k] - x[i]) * t; py = y[i] + (y[k] - y[i]) * t;
            tx = x[k] - x[i]; ty = y[k] - y[i];
            float l = (float)Math.Sqrt(tx * tx + ty * ty);
            if (l < 1e-6f) { tx = 1; ty = 0; } else { tx /= l; ty /= l; }
        }

        public float WidthAtDist(float d)
        {
            int n = width.Length; float step = length / (loop ? n : n - 1);
            int i = Math.Max(0, Math.Min(n - 1, (int)(((loop ? ((d % length) + length) % length : d)) / step)));
            return width[i];
        }

        static float[] Reflect(float[] a, float[] b) { return new[] { 2 * a[0] - b[0], 2 * a[1] - b[1] }; }
        static float Dist(float[] a, float[] b) { float dx = b[0] - a[0], dy = b[1] - a[1]; return (float)Math.Sqrt(dx * dx + dy * dy); }

        static float[] CentripetalPoint(float[] p0, float[] p1, float[] p2, float[] p3, float u)
        {
            float t0 = 0f, t1 = t0 + (float)Math.Sqrt(Math.Max(1e-6f, Dist(p0, p1)));
            float t2 = t1 + (float)Math.Sqrt(Math.Max(1e-6f, Dist(p1, p2))), t3 = t2 + (float)Math.Sqrt(Math.Max(1e-6f, Dist(p2, p3)));
            float t = t1 + (t2 - t1) * u;
            var a1 = Lerp(p0, p1, (t - t0) / (t1 - t0)); var a2 = Lerp(p1, p2, (t - t1) / (t2 - t1)); var a3 = Lerp(p2, p3, (t - t2) / (t3 - t2));
            var b1 = Lerp(a1, a2, (t - t0) / (t2 - t0)); var b2 = Lerp(a2, a3, (t - t1) / (t3 - t1));
            return Lerp(b1, b2, (t - t1) / (t2 - t1));
        }

        static float[] Lerp(float[] a, float[] b, float t) { return new[] { a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t }; }
    }
}
