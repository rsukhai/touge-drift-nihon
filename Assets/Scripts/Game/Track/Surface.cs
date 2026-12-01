using UnityEngine;

namespace TougeDrift.Tracks
{
    public enum SurfaceKind { Road, Concrete, Grass, Sand, Snow, Water }

    public struct SurfaceInfo
    {
        public SurfaceKind kind;
        public float grip;     // multiplier on tyre mu
        public float drag;     // extra deceleration, 1/s (speed-proportional)
        public static SurfaceInfo Default { get { return new SurfaceInfo { kind = SurfaceKind.Road, grip = 1f, drag = 0f }; } }
    }

    public interface ISurfaceQuery { SurfaceInfo At(Vector2 worldPos); }

    /// <summary>Optional: soft road-keeping help. depth01 0 = well inside the road, 1 = at / past the edge; dirToRoad = unit vector toward the centreline.</summary>
    public interface IRoadGuide { bool Pull(Vector2 pos, out Vector2 dirToRoad, out float depth01); }
}
