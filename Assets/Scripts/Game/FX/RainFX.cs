using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Tracks;

namespace TougeDrift.FX
{
    /// <summary>Rain overlay: 4x3 tiles of the 128 px rain sheet follow the camera, cycling 8 frames. Off inside tunnels.</summary>
    public class RainFX : MonoBehaviour
    {
        SpriteRenderer[] tiles = new SpriteRenderer[16]; Transform cam; float t; public bool on = true;
        public Camera cameraRef; public System.Func<bool> sheltered;

        public static RainFX Create(Camera cam)
        {
            var fx = FxAssets.I; if (fx == null || fx.rain == null || fx.rain.Length == 0) return null;
            var go = new GameObject("Rain"); var r = go.AddComponent<RainFX>(); r.cameraRef = cam; r.cam = cam.transform;
            for (int i = 0; i < r.tiles.Length; i++)
            {
                var tg = new GameObject("tile" + i); tg.transform.SetParent(go.transform, false);
                var sr = tg.AddComponent<SpriteRenderer>(); sr.sortingOrder = 60; sr.color = new Color(1, 1, 1, 0.55f); r.tiles[i] = sr;
            }
            return r;
        }

        void LateUpdate()
        {
            var fx = FxAssets.I; if (fx == null || cam == null) return;
            bool show = on && (sheltered == null || !sheltered());
            t += UiClock.Delta * 14f; int frame = (int)t % fx.rain.Length;
            float tile = 128f / 16f;    // units
            Vector2 c = cam.position; float ox = Mathf.Floor(c.x / tile) * tile, oy = Mathf.Floor(c.y / tile) * tile;
            for (int i = 0; i < tiles.Length; i++)
            {
                int cx = i % 4 - 2, cy = i / 4 - 2;
                tiles[i].enabled = show; tiles[i].sprite = fx.rain[(frame + i) % fx.rain.Length];
                tiles[i].transform.position = new Vector3(ox + cx * tile + tile * 0.5f, oy + cy * tile + tile * 0.5f, 0f);
            }
        }
    }
}
