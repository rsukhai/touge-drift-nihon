using UnityEngine;
using UnityEngine.Rendering.Universal;
using TougeDrift.Core;
using TougeDrift.Vehicle;

namespace TougeDrift.CameraRig
{
    /// <summary>Orthographic follow camera: look-ahead along the velocity, extra lead on slides, light shake, snapped to the pixel grid (1/16 unit).</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public CarController2D target;
        public float lookAheadSeconds = 0.55f, maxLookAhead = 7f, smoothing = 5f;
        public bool snapToPixel = true;
        public float shakeAmount;       // units, decays
        public Rect? mapRect;           // world rect (units) the camera must not leave; smaller maps are centred

        Vector2 pos, lookOffset; PixelPerfectCamera ppc; int zoomLevel; float zoomCooldown;
        static readonly Vector2Int[] Levels = { new Vector2Int(480, 270), new Vector2Int(640, 360), new Vector2Int(800, 450) };   // integer-scale steps: wider view at speed
        public int ZoomLevel { get { return zoomLevel; } }

        /// <summary>Half size (world units) the camera shows with the current integer pixel-perfect zoom; does not depend on the ortho size PixelPerfectCamera updates later in the frame.</summary>
        public Vector2 ViewHalf
        {
            get
            {
                var cam = GetComponent<Camera>(); var lv = Levels[Mathf.Clamp(zoomLevel, 0, Levels.Length - 1)];
                int zoom = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(cam.pixelWidth / (float)lv.x, cam.pixelHeight / (float)lv.y)));
                return new Vector2(cam.pixelWidth, cam.pixelHeight) / (2f * zoom * 16f);
            }
        }
        float shakeT;

        public void Snap()
        {
            if (target == null) return;
            pos = target.Body.position; lookOffset = Vector2.zero; zoomLevel = 0; zoomCooldown = 0f;
            Apply();
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            UpdateZoom(dt);
            Vector2 v = target.Body.linearVelocity;
            float cap = Mathf.Max(maxLookAhead, 0.6f * ViewHalf.y);
            Vector2 wantLook = Vector2.ClampMagnitude(v * lookAheadSeconds, cap);
            wantLook += target.ForwardDir * Mathf.Clamp(Mathf.Abs(target.SlipAngleDeg) / 45f, 0f, 1f) * 1.2f;
            lookOffset = Vector2.Lerp(lookOffset, wantLook, 1f - Mathf.Exp(-2.5f * dt));
            Vector2 want = target.Body.position + lookOffset;
            pos = Vector2.Lerp(pos, want, 1f - Mathf.Exp(-smoothing * dt));
            shakeAmount = Mathf.Max(0f, shakeAmount - dt * 2.5f);
            if (target.SpeedKmh > 150f) shakeAmount = Mathf.Max(shakeAmount, 0.012f * Mathf.Clamp01((target.SpeedKmh - 150f) / 100f) + 0.006f);
            Apply();
        }

        void UpdateZoom(float dt)
        {
            if (ppc == null) ppc = GetComponent<PixelPerfectCamera>();
            if (ppc == null) return;
            zoomCooldown -= dt; float kmh = target.SpeedKmh;
            int want = zoomLevel;
            if (zoomLevel == 0 && kmh > 95f) want = 1; else if (zoomLevel == 1 && kmh < 80f) want = 0; else if (zoomLevel == 1 && kmh > 175f) want = 2; else if (zoomLevel == 2 && kmh < 160f) want = 1;
            if (want != zoomLevel && zoomCooldown <= 0f) { zoomLevel = want; zoomCooldown = 1.2f; ppc.refResolutionX = Levels[want].x; ppc.refResolutionY = Levels[want].y; }
        }

        public void Shake(float amount) { shakeAmount = Mathf.Max(shakeAmount, amount); }

        void Apply()
        {
            Vector2 p = pos;
            if (shakeAmount > 0.001f)
            {
                shakeT += Time.deltaTime * 40f;
                p += new Vector2(Mathf.PerlinNoise(shakeT, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, shakeT) - 0.5f) * 2f * shakeAmount;
            }
            if (mapRect.HasValue)
            {
                var vh = ViewHalf; float hx = vh.x, hy = vh.y; var r = mapRect.Value;
                p.x = r.width <= 2f * hx ? r.center.x : Mathf.Clamp(p.x, r.xMin + hx, r.xMax - hx);
                p.y = r.height <= 2f * hy ? r.center.y : Mathf.Clamp(p.y, r.yMin + hy, r.yMax - hy);
            }
            if (snapToPixel) p = new Vector2(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f);
            transform.position = new Vector3(p.x, p.y, -10f);
        }
    }
}
