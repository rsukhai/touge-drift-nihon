using UnityEngine;
using TougeDrift.Core;

namespace TougeDrift.Tracks
{
    /// <summary>Racing line in world units; thin wrapper over PathMath (metres are converted with WorldScale for AI and ranking).</summary>
    public class WaypointPath2D
    {
        public readonly PathMath math;
        public bool loop { get { return math.loop; } }
        /// <summary>Total length in metres.</summary>
        public float TotalLength { get { return WorldScale.UnitsToMeters(math.total); } }
        public int Count { get { return math.Count; } }

        public WaypointPath2D(Vector2[] pts, bool isLoop)
        {
            var x = new float[pts.Length]; var y = new float[pts.Length];
            for (int i = 0; i < pts.Length; i++) { x[i] = pts[i].x; y[i] = pts[i].y; }
            math = new PathMath(x, y, isLoop);
        }

        /// <summary>Position at a distance along the path in metres.</summary>
        public Vector2 PointAt(float meters)
        {
            float x, y; math.PointAt(WorldScale.MetersToUnits(meters), out x, out y); return new Vector2(x, y);
        }

        public Vector2 Tangent(float meters)
        {
            Vector2 a = PointAt(meters - 1f), b = PointAt(meters + 1f);
            Vector2 d = b - a; return d.sqrMagnitude < 1e-6f ? Vector2.up : d.normalized;
        }

        /// <summary>Distance along the path in metres of the nearest point.</summary>
        public float Progress(Vector2 pos, ref int hint) { return WorldScale.UnitsToMeters(math.Progress(pos.x, pos.y, ref hint)); }

        /// <summary>Curvature in 1/m.</summary>
        public float CurvatureAt(float meters) { return math.CurvatureAt(WorldScale.MetersToUnits(meters), 1.5f) / WorldScale.MetersPerUnit; }

        public static float AngleOf(Vector2 dir) { return Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f; }
    }
}
