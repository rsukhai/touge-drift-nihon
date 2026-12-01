using System.Collections.Generic;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Tracks;

namespace TougeDrift.FX
{
    /// <summary>Flicker of neon signs and chochin lanterns: sprites at the meta.json animatedProps positions swap frames 6 times a second; only those inside the camera view are enabled.</summary>
    public class AnimatedProps : MonoBehaviour
    {
        class Item { public SpriteRenderer sr; public Sprite[] frames; public float seed; public Vector2 pos; }
        readonly List<Item> items = new List<Item>();
        public Camera cam; float t, acc;
        public int Count { get { return items.Count; } }
        public int VisibleCount { get; private set; }
        static readonly int[] Pat4 = { 0, 0, 0, 1, 0, 2, 0, 0, 3, 0, 0, 0 }, Pat2 = { 0, 0, 0, 1, 0, 0, 0, 0, 1, 1, 0, 0 };

        public static AnimatedProps Build(TrackRuntime rt, TrackPackSO pack, TrackMeta meta)
        {
            if (meta.animatedProps == null || meta.animatedProps.Length == 0 || pack.animSprites == null) return null;
            var lookup = new Dictionary<string, Sprite>(); foreach (var n in pack.animSprites) if (n.sprite != null) lookup[n.name] = n.sprite;
            var go = new GameObject("AnimatedProps"); go.transform.SetParent(rt.root.transform, false);
            var ap = go.AddComponent<AnimatedProps>(); int idx = 0;
            foreach (var a in meta.animatedProps)
            {
                var fr = new List<Sprite>(); foreach (var f in a.frames) { Sprite sp; if (lookup.TryGetValue(f, out sp)) fr.Add(sp); }
                if (fr.Count < 2) continue;
                var g = new GameObject(a.type); g.transform.SetParent(go.transform, false);
                Vector2 pos = new Vector2(WorldScale.MetersToUnits(a.x), WorldScale.MetersToUnits(a.y)); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, 0, a.rotDeg);
                var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = fr[0]; sr.sortingOrder = -98; sr.enabled = false;
                ap.items.Add(new Item { sr = sr, frames = fr.ToArray(), seed = (idx++ * 0.6180339f) % 1f, pos = pos });
            }
            return ap;
        }

        void Update()
        {
            t += UiClock.Delta; acc += UiClock.Delta; if (acc < 1f / 6f) return; acc = 0f;
            if (cam == null) cam = Camera.main; if (cam == null) return;
            var cf = cam.GetComponent<TougeDrift.CameraRig.CameraFollow>(); Vector2 half = cf != null ? cf.ViewHalf : new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize);
            float hy = half.y * 1.3f + 3f, hx = half.x * 1.3f + 3f; Vector2 c = cam.transform.position; int vis = 0; int step = (int)(t * 6f);
            foreach (var it in items)
            {
                bool inView = Mathf.Abs(it.pos.x - c.x) < hx && Mathf.Abs(it.pos.y - c.y) < hy;
                if (it.sr.enabled != inView) it.sr.enabled = inView;
                if (!inView) continue; vis++;
                int[] pat = it.frames.Length >= 4 ? Pat4 : Pat2; int k = pat[(step + (int)(it.seed * 12f)) % pat.Length];
                it.sr.sprite = it.frames[Mathf.Min(k, it.frames.Length - 1)];
            }
            VisibleCount = vis;
        }
    }
}
