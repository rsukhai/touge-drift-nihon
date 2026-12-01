namespace TougeDrift.Core
{
    /// <summary>Engine / gearbox data of the real prototypes (archive docs/02_dev/systems/engine.md). torqueMul is a calibration so that 0-100 km/h hits the design target.</summary>
    public static class CarEngineData
    {
        public static void Apply(string carId, VehicleSpec s)
        {
            switch (carId)
            {
                case "car_ae86": Set(s, 149f, new[] { .50f, .64f, .78f, .92f, 1f, .96f, .90f, .84f }, new[] { 3.587f, 2.022f, 1.384f, 1.000f, 0.861f }, 4.300f, 0.285f, 0f, 0f, 1.00f); break;
                case "car_180sx": Set(s, 275f, new[] { .45f, .62f, .90f, 1f, .96f, .90f, .82f, .74f }, new[] { 3.321f, 1.902f, 1.308f, 1.000f, 0.759f }, 4.363f, 0.310f, 0.40f, 0.35f, 1.00f); break;
                case "car_s15": Set(s, 275f, new[] { .45f, .60f, .85f, .97f, 1f, .94f, .86f, .78f }, new[] { 3.626f, 2.200f, 1.541f, 1.213f, 1.000f, 0.767f }, 4.083f, 0.315f, 0.35f, 0.25f, 1.00f); break;
                case "car_fd3s": Set(s, 314f, new[] { .50f, .68f, .88f, .98f, 1f, .97f, .92f, .86f }, new[] { 3.483f, 2.015f, 1.391f, 1.000f, 0.806f }, 4.100f, 0.320f, 0.45f, 0.60f, 1.00f); break;
                case "car_a80": Set(s, 435f, new[] { .50f, .78f, .98f, 1f, .96f, .90f, .82f, .74f }, new[] { 3.827f, 2.360f, 1.685f, 1.312f, 1.000f, 0.793f }, 3.270f, 0.320f, 0.40f, 0.30f, 1.00f); break;
                case "car_boss_skyline": Set(s, 380f, new[] { .50f, .75f, .95f, 1f, .97f, .92f, .85f, .78f }, new[] { 3.626f, 2.200f, 1.541f, 1.213f, 1.000f, 0.767f }, 3.900f, 0.320f, 0.35f, 0.30f, 1.00f); break;
            }
            s.gears = s.gearRatios.Length; s.CalibrateDrag();
        }

        static void Set(VehicleSpec s, float peak, float[] curve, float[] gears, float fd, float r, float turbo, float lag, float mul)
        {
            s.peakTorqueNm = peak; s.torqueCurve = curve; s.gearRatios = gears; s.finalDrive = fd; s.wheelRadius = r; s.turboShare = turbo; s.turboLagSec = lag; s.torqueMul = mul;
        }
    }
}
