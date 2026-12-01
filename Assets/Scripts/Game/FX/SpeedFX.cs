using UnityEngine;
using TougeDrift.Vehicle;

namespace TougeDrift.FX
{
    /// <summary>Sense of speed: streak lines along the travel direction above ~90 km/h and leaves / petals flying past the view edges above ~110 km/h.</summary>
    public class SpeedFX : MonoBehaviour
    {
        public CarController2D car; public Camera cam; public bool leaves = true;
        static Sprite[] streak;
        float acc, accLeaf;

        static Sprite[] Streak()
        {
            if (streak != null && streak[0] != null) return streak;
            var tex = new Texture2D(1, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int i = 0; i < 8; i++) tex.SetPixel(0, i, new Color(1, 1, 1, i < 2 || i > 5 ? 0.5f : 1f));
            tex.Apply(); streak = new[] { Sprite.Create(tex, new Rect(0, 0, 1, 8), new Vector2(0.5f, 0.5f), 16f) };
            return streak;
        }

        void LateUpdate()
        {
            if (car == null || cam == null) return;
            float kmh = car.SpeedKmh; if (kmh < 90f) return;
            Vector2 v = car.Body.linearVelocity; if (v.sqrMagnitude < 1f) return;
            Vector2 dir = v.normalized; float rot = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect; Vector2 c = cam.transform.position;
            float k = Mathf.Clamp01((kmh - 90f) / 120f);
            acc += Time.deltaTime * (6f + 34f * k);
            while (acc > 1f)
            {
                acc -= 1f; Vector2 p = c + new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH));
                SpritePool.I.Puff(Streak(), p, 0.25f, -v * 0.55f, 1f, 40, 0.28f * (0.4f + k), 0f, rot);
            }
            var fx = FxAssets.I;
            if (leaves && fx != null && fx.petals != null && fx.petals.Length > 0 && kmh > 110f)
            {
                accLeaf += Time.deltaTime * (2f + 10f * k);
                while (accLeaf > 1f)
                {
                    accLeaf -= 1f; Vector2 side = new Vector2(-dir.y, dir.x) * (Random.value < 0.5f ? -1f : 1f);
                    Vector2 p = c + side * Random.Range(halfH * 0.55f, halfH * 1.05f) + dir * Random.Range(-halfH, halfH);
                    SpritePool.I.Puff(fx.petals, p, 0.6f, -v * Random.Range(0.8f, 1.3f) + side * Random.Range(-1f, 1f), 1f, 55, 0.9f, 0f, Random.Range(0f, 360f));
                }
            }
        }
    }
}
