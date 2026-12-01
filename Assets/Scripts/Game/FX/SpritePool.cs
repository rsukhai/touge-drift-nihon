using System.Collections.Generic;
using UnityEngine;

namespace TougeDrift.FX
{
    /// <summary>Pool of short-lived animated sprites (smoke, dust, sparks) and fading decals (skid marks). One Update drives all of them.</summary>
    public class SpritePool : MonoBehaviour
    {
        class Item { public SpriteRenderer sr; public Sprite[] frames; public float t, life, grow; public Vector2 vel; public bool decal; public float alpha0; }
        readonly List<Item> active = new List<Item>(), free = new List<Item>();
        static SpritePool inst;
        public static SpritePool I { get { if (inst == null) { inst = new GameObject("FxPool").AddComponent<SpritePool>(); } return inst; } }
        internal static void ResetStatics() { inst = null; }
        public int ActiveCount { get { return active.Count; } }
        public int maxActive = 600;

        public void Puff(Sprite[] frames, Vector2 pos, float life, Vector2 vel, float scale = 1f, int order = 9, float alpha = 0.85f, float grow = 0f, float rotDeg = 0f)
        {
            if (frames == null || frames.Length == 0 || active.Count >= maxActive) return;
            var it = Get(); it.frames = frames; it.life = life; it.t = 0; it.vel = vel; it.decal = false; it.alpha0 = alpha; it.grow = grow;
            it.sr.sprite = frames[0]; it.sr.sortingOrder = order; it.sr.transform.position = pos; it.sr.transform.localScale = Vector3.one * scale; it.sr.transform.rotation = Quaternion.Euler(0, 0, rotDeg);
            it.sr.color = new Color(1, 1, 1, alpha); it.sr.enabled = true;
        }

        public void Decal(Sprite sprite, Vector2 pos, float rotDeg, float life, float scale, int order = -90, float alpha = 0.5f)
        {
            if (sprite == null || active.Count >= maxActive) return;
            var it = Get(); it.frames = null; it.life = life; it.t = 0; it.vel = Vector2.zero; it.decal = true; it.alpha0 = alpha; it.grow = 0;
            it.sr.sprite = sprite; it.sr.sortingOrder = order; it.sr.transform.position = pos; it.sr.transform.rotation = Quaternion.Euler(0, 0, rotDeg); it.sr.transform.localScale = Vector3.one * scale;
            it.sr.color = new Color(1, 1, 1, alpha); it.sr.enabled = true;
        }

        Item Get()
        {
            Item it;
            if (free.Count > 0) { it = free[free.Count - 1]; free.RemoveAt(free.Count - 1); }
            else { var go = new GameObject("fx"); go.transform.SetParent(transform, false); it = new Item { sr = go.AddComponent<SpriteRenderer>() }; }
            active.Add(it); return it;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var it = active[i]; it.t += dt;
                if (it.t >= it.life) { it.sr.enabled = false; active.RemoveAt(i); free.Add(it); continue; }
                float k = it.t / it.life;
                if (!it.decal)
                {
                    it.sr.sprite = it.frames[Mathf.Min(it.frames.Length - 1, (int)(k * it.frames.Length))];
                    it.sr.transform.position += (Vector3)(it.vel * dt);
                    if (it.grow != 0f) it.sr.transform.localScale += Vector3.one * it.grow * dt;
                    it.sr.color = new Color(1, 1, 1, it.alpha0 * (1f - k * k));
                }
                else it.sr.color = new Color(1, 1, 1, it.alpha0 * Mathf.Clamp01((1f - k) * 3f));
            }
        }

        void OnDestroy() { if (inst == this) inst = null; }
    }
}
