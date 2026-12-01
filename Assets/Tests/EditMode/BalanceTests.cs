using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Tracks;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Reference ("ideal driver") times per track from a forward/backward speed-profile solver with the real engine model; used to set time limits and medals (docs/10_pivot2d/dev/balance_speed.md).</summary>
    public class BalanceTests
    {
        static readonly string[] Ids = { "race_01_touge_down", "race_02_docks", "race_03_shuto", "race_04_circuit", "race_05_boss", "race_06_akeno_pass", "race_07_resort" };

        static List<float[]> AccelTable(VehicleSpec sp)
        {
            var m = new VehicleModel(sp) { tune = HandlingTuning.Realism() }; var s = new BodyState(); var t = new List<float[]>(); float prev = 0f;
            for (int i = 0; i < 4500; i++) { s = m.Step(new VehicleInput { throttle = 1f }, s, 0.02f); float a = (s.vx - prev) / 0.02f; prev = s.vx; if (i % 5 == 0) t.Add(new[] { s.vx, Math.Max(0.3f, a) }); }
            return t;
        }

        static float A(List<float[]> tab, float v) { float best = 0.3f; for (int i = 0; i < tab.Count; i++) if (tab[i][0] >= v) { best = tab[i][1]; break; } return best; }

        /// <summary>Returns (laptime for the first pass from standstill, steady lap time for loops, average speed).</summary>
        public static float[] Solve(string id, VehicleSpec sp, float aLat, float brake)
        {
            var g = TrackGeometry.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Art/Tracks", id, "track_geometry.json")));
            var pts = new Vector2[g.samples.Length]; float k = WorldScale.MetersToUnits(1f);
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(g.samples[i].x, g.samples[i].y) * k;
            var path = new WaypointPath2D(pts, g.loop); int n = pts.Length; float ds = path.TotalLength / (g.loop ? n : n - 1);
            var tab = AccelTable(sp); var vmax = new float[n];
            for (int i = 0; i < n; i++) { float kap = Math.Max(path.CurvatureAt(i * ds), 1e-4f); vmax[i] = Math.Min(sp.maxSpeedMps, (float)Math.Sqrt(aLat / kap)); }
            var v = (float[])vmax.Clone();
            for (int pass = 0; pass < 3; pass++) for (int i = n - 1; i >= 0; i--) { int j = (i + 1) % n; if (!g.loop && i == n - 1) continue; v[i] = Math.Min(v[i], (float)Math.Sqrt(v[j] * v[j] + 2f * brake * ds)); }
            float[] T = new float[3]; float v0 = 0.5f;
            for (int lap = 0; lap < (g.loop ? 3 : 1); lap++)
            {
                var f = new float[n]; f[0] = Math.Min(v[0], v0); float time = 0f;
                for (int i = 0; i < n - (g.loop ? 0 : 1); i++)
                {
                    int j = (i + 1) % n; float a = A(tab, f[i]); float vn = (float)Math.Sqrt(f[i] * f[i] + 2f * a * ds); f[j] = Math.Min(v[j], vn);
                    time += ds / Math.Max(0.5f, 0.5f * (f[i] + f[j]));
                }
                T[lap] = time; v0 = f[g.loop ? 0 : n - 1];
            }
            return new[] { T[0], g.loop ? T[2] : T[0], path.TotalLength / (g.loop ? T[2] : T[0]) * 3.6f };
        }

        [Test]
        public void ReferenceTimesPerTrackAndCar()
        {
            var db = GameDatabase.Load();
            foreach (var cid in new[] { "car_ae86", "car_s15" })
            {
                var sp = db.GetCar(cid).ToSpec();
                foreach (var id in Ids)
                {
                    var r = Solve(id, sp, 7.5f, 8.5f);
                    Debug.Log("REF " + cid + " " + id + " first=" + r[0].ToString("0.0") + "s steadyLap=" + r[1].ToString("0.0") + "s avg=" + r[2].ToString("0") + "km/h");
                    Assert.Greater(r[1], 20f);
                }
            }
        }
    }
}
