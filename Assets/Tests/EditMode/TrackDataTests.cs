using System.IO;
using NUnit.Framework;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Tracks;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Checks on the baked track geometry (Art/Tracks): lengths, curvature, checkpoints, start grid.</summary>
    public class TrackDataTests
    {
        static readonly string[] Ids = { "race_01_touge_down", "race_02_docks", "race_03_shuto", "race_04_circuit", "race_05_boss", "race_06_akeno_pass", "race_07_resort" };

        static TrackGeometry Load(string id) { return TrackGeometry.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Art/Tracks", id, "track_geometry.json"))); }

        [Test]
        public void AllTracksHaveSamplesCheckpointsAndGrid()
        {
            foreach (var id in Ids)
            {
                var g = Load(id);
                Assert.Greater(g.samples.Length, 500, id); Assert.GreaterOrEqual(g.checkpoints.Length, 3, id);
                Assert.AreEqual(6, g.startGrid.Length, id); Assert.Greater(g.walls.Length, 0, id);
                Assert.AreEqual(id == "race_05_boss" || id == "race_06_akeno_pass", g.startGridReverse.Length > 0, id + " (tandem tracks have a reverse grid)");
            }
        }

        [Test]
        public void PathLengthMatchesDeclared()
        {
            foreach (var id in Ids)
            {
                var g = Load(id); var pts = new Vector2[g.samples.Length];
                for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(g.samples[i].x, g.samples[i].y) * WorldScale.MetersToUnits(1f);
                var path = new WaypointPath2D(pts, g.loop);
                Assert.AreEqual(g.lengthM, path.TotalLength, g.lengthM * 0.02f, id);
            }
        }

        [Test]
        public void ReportMinimumRadiusPerTrack()
        {
            foreach (var id in Ids)
            {
                var g = Load(id); var pts = new Vector2[g.samples.Length];
                for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(g.samples[i].x, g.samples[i].y) * WorldScale.MetersToUnits(1f);
                var path = new WaypointPath2D(pts, g.loop); float maxK = 0f, at = 0f;
                for (float d = 0; d < path.TotalLength; d += 2f) { float k = path.CurvatureAt(d); if (k > maxK) { maxK = k; at = d; } }
                Debug.Log("RADIUS " + id + " minRadius=" + (1f / maxK).ToString("0.0") + " m at " + at.ToString("0") + " m, length " + path.TotalLength.ToString("0"));
                Assert.Greater(1f / maxK, 5f, id + " min radius");
            }
        }
    }
}
