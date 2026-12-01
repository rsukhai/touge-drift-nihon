using System;

namespace TougeDrift.Core
{
    /// <summary>
    /// Pixel fog of the dawn duel (FogFX): world-anchored value noise drifting with the wind, a clear circle around the player
    /// (fog grows from clearM to fullM away from him) and 4x4 Bayer dithering into a few alpha steps, like the rest of the pixel art.
    /// </summary>
    public static class FogMath
    {
        public const float ClearMeters = 7f, FullMeters = 26f;
        static readonly float[] Bayer = { 0f, 8f, 2f, 10f, 12f, 4f, 14f, 6f, 3f, 11f, 1f, 9f, 15f, 7f, 13f, 5f };
        static readonly float[] Steps = { 0f, 0.3f, 0.55f, 0.75f, 0.9f };

        static float Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; } }
        static float Smooth(float t) { return t * t * (3f - 2f * t); }

        /// <summary>Value noise 0..1, continuous in x / y.</summary>
        public static float Noise(float x, float y)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = Smooth(x - ix), fy = Smooth(y - iy);
            float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        /// <summary>Fog opacity 0..1 at a world point (metres) with the player at (px, py), time t (s), density 0..1.</summary>
        public static float Alpha(float x, float y, float px, float py, float t, float density, float clearM = ClearMeters, float fullM = FullMeters)
        {
            float d = (float)Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
            float m = d <= clearM ? 0f : d >= fullM ? 1f : Smooth((d - clearM) / (fullM - clearM));
            if (m <= 0f || density <= 0f) return 0f;
            float n = 0.6f * Noise(x / 18f + t * 0.06f, y / 18f) + 0.4f * Noise(x / 7f - t * 0.1f, y / 7f + 3.1f);
            return Math.Min(1f, density * m * (0.55f + 0.45f * n));
        }

        /// <summary>Dithers an opacity to one of the fog steps (0, 0.3, 0.55, 0.75, 0.9) by the texel's place in the 4x4 Bayer matrix.</summary>
        public static float Dither(float a, int x, int y)
        {
            if (a <= 0f) return 0f;
            float s = a * (Steps.Length - 1); int lo = Math.Min(Steps.Length - 2, (int)s); float frac = s - lo;
            float thr = (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
            return Steps[frac > thr ? lo + 1 : lo];
        }
    }
}
