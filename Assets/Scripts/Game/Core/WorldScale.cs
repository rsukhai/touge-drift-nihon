namespace TougeDrift.Core
{
    /// <summary>World units are 1/16 of a screen-space tile (PPU 16). One unit = 2.667 m, i.e. 6 px per metre; a 4.3 m car is ~26 px.</summary>
    public static class WorldScale
    {
        public const float MetersPerUnit = 16f / 6f;   // pxPerMeter = 6, PPU = 16 (track_schema.md)
        public const float SpeedDisplayMul = 1f;       // HUD km/h = real km/h (was 2 in the first design)
        public const float ScoreSpeedMul = 2f;         // drift scoring keeps the original design thresholds: legacy HUD km/h = m/s * 3.6 * 2
        public const float PixelsPerUnit = 16f;
        public static float DisplayKmh(float mps) { return mps * 3.6f * SpeedDisplayMul; }
        public static float ScoreKmh(float mps) { return mps * 3.6f * ScoreSpeedMul; }
        public static float MetersToUnits(float m) { return m / MetersPerUnit; }
        public static float UnitsToMeters(float u) { return u * MetersPerUnit; }
    }
}
