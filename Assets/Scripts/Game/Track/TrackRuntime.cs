using System.Collections.Generic;
using UnityEngine;
using TougeDrift.Race;

namespace TougeDrift.Tracks
{
    /// <summary>Everything the race needs from a loaded track.</summary>
    public class TrackRuntime
    {
        public GameObject root;
        public TrackGeometry geometry;
        public TrackMeta meta;
        public WaypointPath2D path, ReversePath;
        public TrackSurfaceMap surfaces;
        public CheckpointSystem checkpoints, reverseCheckpoints;
        public Bounds bounds;
        public readonly List<Vector2> gridPos = new List<Vector2>(), reverseGridPos = new List<Vector2>();
        public readonly List<float> gridRot = new List<float>(), reverseGridRot = new List<float>();
        public readonly List<SpriteRenderer> chunkRenderers = new List<SpriteRenderer>();
        public readonly List<Bounds> chunkBounds = new List<Bounds>();
        public Color backgroundColor = new Color32(0x14, 0x12, 0x24, 255);
        public int ActiveChunks { get; private set; }
        float visT;

        /// <summary>Shows only chunks near the camera (cheap culling; refreshed ~4x/s).</summary>
        public void UpdateVisibility(Vector2 center, Vector2 half, float dt, bool force = false)
        {
            visT -= dt; if (visT > 0f && !force) return; visT = 0.25f;
            var view = new Bounds(new Vector3(center.x, center.y, 0), new Vector3(2f * half.x * 1.3f + 10f, 2f * half.y * 1.3f + 10f, 10f)); int n = 0;   // 30% margin covers a zoom step

            for (int i = 0; i < chunkRenderers.Count; i++) { bool vis = chunkBounds[i].Intersects(view); if (chunkRenderers[i].enabled != vis) chunkRenderers[i].enabled = vis; if (vis) n++; }
            ActiveChunks = n;
        }

        public float LengthMeters { get { return path.TotalLength; } }

        /// <summary>Drift score multiplier of the zone covering a position along the path (1 = none).</summary>
        public float ZoneMultAt(float progressMeters)
        {
            float t = progressMeters / Mathf.Max(1f, LengthMeters);
            if (geometry.loop) t = Mathf.Repeat(t, 1f);
            foreach (var z in geometry.driftZones) if (t >= z.t0 && t <= z.t1) return z.mult;
            return 1f;
        }

        public bool InSection(string type, float progressMeters)
        {
            float t = progressMeters / Mathf.Max(1f, LengthMeters);
            foreach (var s in geometry.sections) if (s.type == type && t >= s.t0 && t <= s.t1) return true;
            return false;
        }
    }
}
