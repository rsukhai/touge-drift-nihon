using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TougeDrift.Core;
using TougeDrift.Race;
using TougeDrift.Tracks;

namespace TougeDrift.UI
{
    /// <summary>64x64 minimap (ui_pixel.md section 5) at (8,8): the racing line drawn once into a texture, drift zones in orange, player / rival dots updated every frame.</summary>
    public class MiniMap : MonoBehaviour
    {
        const int S = 64;
        RectTransform root, frame; readonly List<RectTransform> dots = new List<RectTransform>(); RaceManager race; Vector2 origin; float scale;

        /// <summary>Shows / hides the map and its frame (Goro's "Silence").</summary>
        public void SetVisible(bool v) { if (root != null) root.gameObject.SetActive(v); if (frame != null) frame.gameObject.SetActive(v); }

        public static MiniMap Create(Transform canvas, TrackRuntime rt, RaceManager race)
        {
            var mm = new GameObject("MiniMap").AddComponent<MiniMap>(); mm.Build(canvas, rt, race); return mm;
        }

        void Build(Transform canvas, TrackRuntime rt, RaceManager rm)
        {
            race = rm; var g = rt.geometry; var b = rt.bounds;
            scale = Mathf.Min((S - 6f) / b.size.x, (S - 6f) / b.size.y); origin = new Vector2(S * 0.5f, S * 0.5f) - new Vector2(b.center.x, b.center.y) * scale;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(0x14, 0x12, 0x24, 255);
            int n = g.samples.Length; float k = WorldScale.MetersToUnits(1f);
            for (int i = 0; i < n; i++)
            {
                var s0 = g.samples[i]; var s1 = g.samples[(i + 1) % n]; if (!g.loop && i == n - 1) break;
                float t = s0.t; Color32 col = new Color32(0xC8, 0xC8, 0xD8, 255);
                foreach (var z in g.driftZones) if (t >= z.t0 && t <= z.t1) col = new Color32(0xF2, 0x8A, 0x2E, 255);
                Line(px, ToMap(s0.x * k, s0.y * k), ToMap(s1.x * k, s1.y * k), col);
            }
            tex.SetPixels32(px); tex.Apply();
            var img = new GameObject("map", typeof(RectTransform)); img.transform.SetParent(canvas, false);
            var raw = img.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false; root = (RectTransform)img.transform; UIFactory.At(root, 8, 8, S, S);
            var cyan = UIFactory.Box(canvas, UIFactory.Cyan, "frame"); cyan.raycastTarget = false; frame = cyan.rectTransform; UIFactory.At(cyan.rectTransform, 7, 7, S + 2, S + 2); cyan.transform.SetSiblingIndex(img.transform.GetSiblingIndex());   // 1 px cyan frame behind the map
            for (int i = 0; i < 1 + rm.RacerCount; i++)
            {
                var d = UIFactory.Box(root, i == 0 ? UIFactory.Gold : UIFactory.Pink, "dot"); d.raycastTarget = false; d.rectTransform.sizeDelta = new Vector2(3, 3); dots.Add(d.rectTransform);
            }
        }

        Vector2 ToMap(float ux, float uy) { return origin + new Vector2(ux, uy) * scale; }

        static void Line(Color32[] px, Vector2 a, Vector2 b, Color32 c)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y))));
            for (int i = 0; i <= steps; i++) { var p = Vector2.Lerp(a, b, i / (float)steps); int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y); if (x >= 0 && x < S && y >= 0 && y < S) px[y * S + x] = c; }
        }

        void Update()
        {
            if (race == null || race.Player == null || race.Player.Car == null) return;
            int di = 0; for (int i = 0; i < dots.Count; i++) dots[i].gameObject.SetActive(i < race.Racers.Count);
            foreach (var r in race.Racers) { if (di >= dots.Count || r.Car == null) break; Place(dots[di++], r.Car.Body.position, r.IsPlayer); }
        }

        void Place(RectTransform d, Vector2 world, bool player)
        {
            Vector2 m = ToMap(world.x, world.y); d.anchorMin = d.anchorMax = Vector2.zero; d.pivot = new Vector2(0.5f, 0.5f); d.anchoredPosition = new Vector2(Mathf.Round(m.x), Mathf.Round(m.y));
            d.GetComponent<Image>().color = player ? UIFactory.Gold : UIFactory.Pink; d.SetAsLastSibling();
        }
    }
}
