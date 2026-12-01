using UnityEngine;
using TougeDrift.Core;

namespace TougeDrift.FX
{
    /// <summary>
    /// Dawn fog over the track (TrackDataSO.fog; race_05): a texel layer (1 texel = 4 screen px at 480x270) about 1.7x the camera view
    /// (camera shake / zoom steps / off-screen captures never show its edge),
    /// anchored to the world grid so it does not swim, refreshed 12 times a second from FogMath (clear circle around the player car,
    /// drifting noise, Bayer dither). Drawn above the cars and tree crowns (order 70); Shiro's headlight is drawn above it (BossLightFX).
    /// </summary>
    public class FogFX : MonoBehaviour
    {
        public const int W = 208, H = 118, Order = 70;
        const float TexelsAcrossView = 116f, TexelsUpView = 64f;   // texel size: 1/116 of the view width (4 px at 480 px)
        public float density = 0.8f;
        /// <summary>Spirit phases: thicker in phase 2 / 3, lifts when the rival is broken.</summary>
        public float densityMul = 1f;
        public Transform follow;
        public Color tint = new Color(0.86f, 0.82f, 0.88f);

        Camera cam; SpriteRenderer sr; Texture2D tex; Color32[] px; float timer, shown;

        public static FogFX Create(Camera cam, Transform player, float density)
        {
            var go = new GameObject("Fog"); var f = go.AddComponent<FogFX>(); f.cam = cam; f.follow = player; f.density = density;
            f.tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "fog" };
            f.px = new Color32[W * H];
            f.sr = go.AddComponent<SpriteRenderer>(); f.sr.sortingOrder = Order;
            f.sr.sprite = Sprite.Create(f.tex, new Rect(0, 0, W, H), new Vector2(0f, 0f), 1f);
            f.shown = density;
            return f;
        }

        void OnDestroy() { if (tex != null) Destroy(tex); }

        void LateUpdate()
        {
            if (cam == null) return;
            float viewH = 2f * cam.orthographicSize, viewW = viewH * cam.aspect;
            float texel = Mathf.Max(viewW / TexelsAcrossView, viewH / TexelsUpView);
            Vector2 c = cam.transform.position;
            Vector2 origin = new Vector2(Mathf.Floor((c.x - texel * W * 0.5f) / texel) * texel, Mathf.Floor((c.y - texel * H * 0.5f) / texel) * texel);
            transform.position = new Vector3(origin.x, origin.y, 0f);
            transform.localScale = new Vector3(texel, texel, 1f);
            shown = Mathf.MoveTowards(shown, Mathf.Clamp01(density * densityMul), Time.deltaTime * 0.15f);   // thickens / lifts over a few seconds
            if ((timer -= Time.deltaTime) > 0f) return;
            timer = 1f / 12f;
            Refresh(origin, texel);
        }

        void Refresh(Vector2 origin, float texel)
        {
            float k = WorldScale.MetersPerUnit, t = Time.time;
            Vector2 p = follow != null ? (Vector2)follow.position : (Vector2)cam.transform.position;
            byte r = (byte)(tint.r * 255f), g = (byte)(tint.g * 255f), b = (byte)(tint.b * 255f);
            int gx0 = Mathf.RoundToInt(origin.x / texel), gy0 = Mathf.RoundToInt(origin.y / texel);   // world texel index: the dither stays put
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float wx = (origin.x + (x + 0.5f) * texel) * k, wy = (origin.y + (y + 0.5f) * texel) * k;
                    float a = FogMath.Dither(FogMath.Alpha(wx, wy, p.x * k, p.y * k, t, shown), gx0 + x, gy0 + y);
                    px[y * W + x] = new Color32(r, g, b, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, false);
        }
    }
}
