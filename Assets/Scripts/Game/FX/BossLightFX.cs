using UnityEngine;
using TougeDrift.Vehicle;

namespace TougeDrift.FX
{
    /// <summary>
    /// Shiro's single headlight (rival_boss_shiro.md: one round orange-white "eye", the rest dark): a glowing dot on the front-left
    /// corner and the headlight cone (Art/FX/headlight_cone_sheet, 32 rotations) shifted to that side, both drawn above the fog,
    /// so in the dawn fog you follow the light. intensity rises in his spirit phase 3.
    /// </summary>
    [RequireComponent(typeof(CarController2D))]
    public class BossLightFX : MonoBehaviour
    {
        public float intensity = 1f;
        public static readonly Color EyeColor = new Color(1f, 0.78f, 0.5f), ConeTint = new Color(1f, 0.74f, 0.45f);
        CarController2D car; SpriteRenderer eye, cone; Sprite[] coneFrames; static Sprite eyeSprite;

        void Start()
        {
            car = GetComponent<CarController2D>();
            eye = NewRenderer("ShiroEye", FogFX.Order + 11); eye.sprite = EyeSprite();
            coneFrames = FxAssets.I != null ? FxAssets.I.HeadlightFrames : null;
            if (coneFrames != null) { cone = NewRenderer("ShiroBeam", FogFX.Order + 10); }
        }

        SpriteRenderer NewRenderer(string n, int order) { var sr = new GameObject(name + "_" + n).AddComponent<SpriteRenderer>(); sr.sortingOrder = order; return sr; }

        void OnDestroy() { if (eye != null) Destroy(eye.gameObject); if (cone != null) Destroy(cone.gameObject); }

        /// <summary>7x7 round glow: white core, orange ring, soft edge.</summary>
        static Sprite EyeSprite()
        {
            if (eyeSprite != null) return eyeSprite;
            var t = new Texture2D(7, 7, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++)
            {
                float d = Mathf.Sqrt((x - 3) * (x - 3) + (y - 3) * (y - 3));
                t.SetPixel(x, y, d <= 1.1f ? Color.white : d <= 2.3f ? new Color(EyeColor.r, EyeColor.g, EyeColor.b, 0.95f) : d <= 3.2f ? new Color(EyeColor.r, EyeColor.g * 0.8f, EyeColor.b * 0.6f, 0.45f) : Color.clear);
            }
            t.Apply();
            return eyeSprite = Sprite.Create(t, new Rect(0, 0, 7, 7), new Vector2(0.5f, 0.5f), 16f);
        }

        void LateUpdate()
        {
            if (car == null || car.Body == null) return;
            Vector2 fwd = car.ForwardDir, left = new Vector2(-fwd.y, fwd.x), pos = car.Body.position;
            float flicker = 0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 6f, 3.7f);
            eye.transform.position = Snap(pos + fwd * 0.72f + left * 0.24f);
            eye.transform.localScale = Vector3.one * (1f + 0.3f * (intensity - 1f));
            eye.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.85f * flicker * intensity));
            if (cone != null)
            {
                cone.sprite = coneFrames[CarVisual.FrameFor(car.Body.rotation)];
                cone.transform.position = Snap(pos + left * 0.24f);
                cone.color = new Color(ConeTint.r, ConeTint.g, ConeTint.b, Mathf.Clamp01(0.7f * flicker * intensity));
            }
        }

        static Vector3 Snap(Vector2 p) { return new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, 0f); }
    }
}
