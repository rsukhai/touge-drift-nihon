using System;
using UnityEngine;

namespace TougeDrift.Tracks
{
    // Mirrors Art/Tracks/<id>/track_geometry.json written by art_src/bake_track.py. Metres, +X right, +Y up; world units = metres * 0.375.
    [Serializable] public class AgPoint { public float x, y; }
    [Serializable] public class AgSample { public float s, t, x, y, tx, ty, nx, ny, w; }
    [Serializable] public class AgWall { public string type, side; public float s0, s1, t0, t1, thicknessM; public AgPoint[] points; }
    [Serializable] public class AgLine { public float s, t, x, y, tx, ty, widthM, headingDeg; public int index; }
    [Serializable] public class AgDriftZone { public int index; public float t0, t1, s0, s1, mult = 1.5f; }
    [Serializable] public class AgSlot { public int slot, row, col; public float x, y, headingDeg, s, lateralM; public bool isPlayer; }
    [Serializable] public class AgSection { public string type; public float s0, s1, t0, t1; }
    [Serializable] public class AgZone { public string type; public AgPoint[] poly; }
    [Serializable] public class AgCollider { public string shape; public float radiusM, widthM, heightM; }
    [Serializable] public class AgProp { public string type, layer, side; public float x, y, rotDeg, s; public int variant; public AgCollider collider; }
    [Serializable] public class AgBackdrop { public string type; public float atFraction; }

    [Serializable]
    public class TrackGeometry
    {
        public string id;
        public float pxPerMeter = 6f, lengthM, runUpM, runOutM;
        public bool loop;
        public AgSample[] samples = new AgSample[0];
        public AgWall[] walls = new AgWall[0];
        public AgLine startLine, finishLine;
        public AgLine[] checkpoints = new AgLine[0];
        public AgDriftZone[] driftZones = new AgDriftZone[0];
        public AgSlot[] startGrid = new AgSlot[0], startGridReverse = new AgSlot[0];
        public AgSection[] sections = new AgSection[0];
        public AgZone[] zones = new AgZone[0];
        public AgProp[] props = new AgProp[0];
        public AgBackdrop[] backdrops = new AgBackdrop[0];

        public static TrackGeometry FromJson(string json) { return JsonUtility.FromJson<TrackGeometry>(json); }
    }

    [Serializable] public class MetaOrigin { public float x, y; }
    [Serializable] public class MetaChunk { public int x, y; public string file; }
    [Serializable] public class MetaAnim { public string type; public float x, y, rotDeg; public bool decor; public string[] frames; }

    /// <summary>meta.json of a baked track.</summary>
    [Serializable]
    public class TrackMeta
    {
        public string id, theme, timeOfDay, backgroundColor;
        public int chunkPx = 512, chunksX, chunksY;
        public float chunkMeters = 85.333f, ppu = 16f;
        public MetaOrigin origin = new MetaOrigin();
        public MetaChunk[] chunks = new MetaChunk[0];
        public MetaAnim[] animatedProps = new MetaAnim[0];
        public static TrackMeta FromJson(string json) { return JsonUtility.FromJson<TrackMeta>(json); }
    }
}
