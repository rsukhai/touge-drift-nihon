using UnityEngine;
using TougeDrift.Data;

namespace TougeDrift.Vehicle
{
    /// <summary>Runtime paint: where the mask sheet is white, the body pixels are re-tinted keeping their light/dark shading. Needs Read/Write on the sheets (AssetPostprocessor sets it).</summary>
    public static class CarPaint
    {
        static readonly System.Collections.Generic.Dictionary<string, Sprite[]> cache = new System.Collections.Generic.Dictionary<string, Sprite[]>();

        public static Sprite[] Bake(CarDataSO car, Color paint)
        {
            if (car == null || car.bodyFrames == null || car.bodyFrames.Length < CarVisual.FrameCount) return null;
            if (car.maskFrames == null || car.maskFrames.Length < CarVisual.FrameCount) return car.bodyFrames;
            string key = car.id + "#" + ColorUtility.ToHtmlStringRGB(paint);
            Sprite[] hit; if (cache.TryGetValue(key, out hit) && hit[0] != null) return hit;
            var src = car.bodyFrames[0].texture; var mask = car.maskFrames[0].texture;
            if (!src.isReadable || !mask.isReadable) return car.bodyFrames;
            var sp = src.GetPixels32(); var mp = mask.GetPixels32();
            if (sp.Length != mp.Length) return car.bodyFrames;
            double lumSum = 0; int cnt = 0;
            for (int i = 0; i < sp.Length; i++) if (mp[i].a > 128 && mp[i].r > 128 && sp[i].a > 0) { lumSum += Lum(sp[i]); cnt++; }
            float avg = cnt > 0 ? (float)(lumSum / cnt) : 0.5f;
            var outPx = new Color32[sp.Length];
            for (int i = 0; i < sp.Length; i++)
            {
                outPx[i] = sp[i];
                if (mp[i].a > 128 && mp[i].r > 128 && sp[i].a > 0)
                {
                    float k = Mathf.Clamp(Lum(sp[i]) / Mathf.Max(0.05f, avg), 0.35f, 1.6f);
                    outPx[i] = new Color32((byte)Mathf.Clamp(paint.r * k * 255f, 0, 255), (byte)Mathf.Clamp(paint.g * k * 255f, 0, 255), (byte)Mathf.Clamp(paint.b * k * 255f, 0, 255), sp[i].a);
                }
            }
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = key };
            tex.SetPixels32(outPx); tex.Apply(false, false);
            var res = new Sprite[car.bodyFrames.Length];
            for (int i = 0; i < res.Length; i++)
                res[i] = Sprite.Create(tex, car.bodyFrames[i].rect, car.bodyFrames[i].pivot / car.bodyFrames[i].rect.size, car.bodyFrames[i].pixelsPerUnit);
            cache[key] = res;
            return res;
        }

        static float Lum(Color32 c) { return (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f; }
    }
}
