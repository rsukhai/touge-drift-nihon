using UnityEngine;
using TougeDrift.Tracks;

namespace TougeDrift.Race
{
    /// <summary>Non-physical ghost car that drives the racing line at a constant lap time (race_04 ghost lap, duel markers).</summary>
    public class GhostRunner : MonoBehaviour
    {
        public WaypointPath2D path;
        public float lapSeconds = 60f;
        public float startOffsetMeters = -6f;
        public bool running;
        public float Distance { get; private set; }
        float t0;
        SpriteRenderer sr;

        public void Begin(Sprite[] frames, Color tint)
        {
            sr = gameObject.AddComponent<SpriteRenderer>(); sr.sortingOrder = 8;
            tint.a = 0.5f; sr.color = tint; this.frames = frames;
            if (frames == null || frames.Length < 32) { sr.sprite = null; }
            running = true; t0 = Time.time; Distance = startOffsetMeters;
        }
        Sprite[] frames;

        void Update()
        {
            if (!running || path == null) return;
            Distance = startOffsetMeters + (Time.time - t0) * path.TotalLength / Mathf.Max(1f, lapSeconds);
            Vector2 p = path.PointAt(Distance), dir = path.Tangent(Distance);
            transform.position = new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, 0);
            float a = WaypointPath2D.AngleOf(dir);
            if (frames != null && frames.Length >= 32) sr.sprite = frames[Vehicle.CarVisual.FrameFor(a)];
        }
    }
}
