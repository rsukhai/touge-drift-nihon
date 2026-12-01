using UnityEngine;
using TougeDrift.Data;

namespace TougeDrift.Vehicle
{
    /// <summary>Picks the rotation frame by the car angle (32 frames, nose clockwise by k*11.25 deg), draws the shadow, snaps to the pixel grid. Falls back to a coloured rectangle without art.</summary>
    public class CarVisual : MonoBehaviour
    {
        public const int FrameCount = 32;
        SpriteRenderer body, shadow;
        Sprite[] frames, shadowFrames;
        Rigidbody2D rb;
        Transform visualRoot;
        bool placeholder;
        public int SortingOrder = 10;
        /// <summary>Frames given at Setup (painted, undamaged); DamageSkin bakes from these.</summary>
        public Sprite[] BaseFrames { get; private set; }
        public bool HasArt { get { return !placeholder; } }
        /// <summary>Swaps the rotation frames (damaged skin); ignored for the placeholder rectangle.</summary>
        public void SetFrames(Sprite[] f) { if (!placeholder && f != null && f.Length >= FrameCount) frames = f; }

        public void Setup(CarDataSO car, Color paint, Rigidbody2D target, Sprite[] paintedFrames = null)
        {
            rb = target;
            visualRoot = new GameObject(name + "_visual").transform;
            frames = paintedFrames ?? (car != null ? car.bodyFrames : null);
            shadowFrames = car != null ? car.shadowFrames : null;
            placeholder = frames == null || frames.Length < FrameCount; BaseFrames = frames;
            body = NewRenderer("body", SortingOrder);
            if (shadowFrames != null && shadowFrames.Length >= FrameCount) shadow = NewRenderer("shadow", SortingOrder - 1);
            if (placeholder)
            {
                body.sprite = PlaceholderSprite(); body.color = paint;
                body.transform.localScale = new Vector3(0.875f, 1.625f, 1f);
            }
        }

        SpriteRenderer NewRenderer(string n, int order)
        {
            var go = new GameObject(n); go.transform.SetParent(visualRoot, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = order;
            return sr;
        }

        static Sprite whiteSprite;
        static Sprite PlaceholderSprite()
        {
            if (whiteSprite != null) return whiteSprite;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white); tex.Apply();
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return whiteSprite;
        }

        public static int FrameFor(float angleDegCcw)
        {
            int k = Mathf.RoundToInt(-angleDegCcw / (360f / FrameCount));
            return ((k % FrameCount) + FrameCount) % FrameCount;
        }

        void OnDestroy() { if (visualRoot != null) Destroy(visualRoot.gameObject); }

        void LateUpdate()
        {
            if (rb == null) return;
            Vector2 p = rb.position;
            visualRoot.position = new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, 0f);
            visualRoot.rotation = Quaternion.identity;
            float a = rb.rotation;
            if (placeholder) { body.transform.rotation = Quaternion.Euler(0, 0, a); return; }
            int k = FrameFor(a);
            body.sprite = frames[k];
            if (shadow != null) shadow.sprite = shadowFrames[k];
        }
    }
}
