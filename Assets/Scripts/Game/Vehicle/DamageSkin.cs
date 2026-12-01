using UnityEngine;
using TougeDrift.Core;

namespace TougeDrift.Vehicle
{
    /// <summary>
    /// Bakes damaged rotation frames from the (painted) car sheet: each body pixel is mapped back to car space, gets the zone it belongs to,
    /// and by a stable per-pixel hash becomes a dent (darker) or a scratch (grey) depending on that zone's stage. The pattern is keyed to
    /// car-space pixels, so it stays in place while the car rotates through the 32 frames.
    /// </summary>
    public static class DamageSkin
    {
        const float Step = 360f / CarVisual.FrameCount;
        static readonly float[] DentShare = { 0f, 0.10f, 0.24f, 0.42f }, ScratchShare = { 0f, 0.10f, 0.16f, 0.20f };

        /// <summary>Car-space position (x right, y to the nose, pixels from the centre) of a pixel of frame k (frame k = nose turned clockwise by k*11.25 deg).</summary>
        public static Vector2 ToCarSpace(int frame, float px, float py)
        {
            float a = frame * Step * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(px * c - py * s, px * s + py * c);
        }

        /// <summary>Damage zone of a frame pixel (px, py measured from the frame centre, y up). Body is ~14 x 26 px.</summary>
        public static DamageZone ZoneAt(int frame, float px, float py)
        {
            var q = ToCarSpace(frame, px, py);
            return DamageRules.ZoneOf(q.x / 7f, q.y / 13f);
        }

        static float Hash(int x, int y) { float h = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f; return h - Mathf.Floor(h); }

        /// <summary>New frames for the damage state, or null if the source is not readable. owned = the texture of the previous bake (destroyed here).</summary>
        public static Sprite[] Bake(Sprite[] src, DamageState d, ref Texture2D owned)
        {
            if (src == null || src.Length < CarVisual.FrameCount || src[0] == null || !src[0].texture.isReadable) return null;
            var tex = src[0].texture; int W = tex.width;
            var px = tex.GetPixels32();
            var stage = new int[4];
            for (int z = 0; z < 4; z++) stage[z] = DamageRules.Stage(d[(DamageZone)z]);
            for (int f = 0; f < CarVisual.FrameCount; f++)
            {
                var r = src[f].rect; int x0 = (int)r.x, y0 = (int)r.y, w = (int)r.width, h = (int)r.height;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = (y0 + y) * W + x0 + x; var c = px[i];
                        if (c.a < 128) continue;
                        var q = ToCarSpace(f, x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                        int st = stage[(int)DamageRules.ZoneOf(q.x / 7f, q.y / 13f)];
                        if (st == 0) continue;
                        float k = Hash(Mathf.RoundToInt(q.x), Mathf.RoundToInt(q.y));
                        if (k < DentShare[st]) px[i] = new Color32((byte)(c.r * 0.45f), (byte)(c.g * 0.45f), (byte)(c.b * 0.5f), c.a);
                        else if (k < DentShare[st] + ScratchShare[st]) px[i] = Color32.Lerp(c, new Color32(196, 196, 204, c.a), 0.6f);
                    }
            }
            var outTex = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = tex.name + "#damaged" };
            outTex.SetPixels32(px); outTex.Apply(false, false);
            if (owned != null) { if (Application.isPlaying) Object.Destroy(owned); else Object.DestroyImmediate(owned); }
            owned = outTex;
            var res = new Sprite[src.Length];
            for (int i = 0; i < res.Length; i++) res[i] = Sprite.Create(outTex, src[i].rect, src[i].pivot / src[i].rect.size, src[i].pixelsPerUnit);
            return res;
        }
    }
}
