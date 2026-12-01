using UnityEngine;
using TougeDrift.Core;

namespace TougeDrift.Data
{
    /// <summary>One car (design/car_params_2d.json; created by ProjectBootstrap). SI units, simulation metres; HUD km/h = m/s * 3.6 * 2.</summary>
    [CreateAssetMenu(menuName = "TougeDrift/Car Data", fileName = "car_new")]
    public class CarDataSO : ScriptableObject
    {
        [Header("Identity")]
        public string id = "car_new";
        public string displayName, role, nickname;
        public bool playable = true, unlockedByDefault;
        public int price, repRequired, tuningBasePrice;
        public Color paintColor = Color.white;
        [Tooltip("32 rotation frames: nose rotated clockwise by k*11.25 deg (frame 0 = nose up). Assigned by ProjectBootstrap from Art/Cars.")]
        public Sprite[] bodyFrames, maskFrames, shadowFrames;

        [Header("Body")]
        public float massKg = 940f, wheelbaseM = 2.4f, weightFront = 0.53f, yawInertiaK = 0.95f, weightTransferK = 0.1f;
        public Vector2 colliderM = new Vector2(2.17f, 4f);

        [Header("Engine")]
        public float maxSpeedMps = 25.69f, accelMps2 = 1.85f, brakeMps2 = 7f, dragK = 0.0028f, redlineRpm = 7600f, idleRpm = 900f, turboLagSec;
        public int gears = 5;

        [Header("Steer")]
        public float steerMaxLowDeg = 38f, steerMaxHighDeg = 20.9f, steerRateLowDegPerS = 260f, steerRateHighDegPerS = 130f;

        [Header("Tyres")]
        public float lateralGripFront = 1.05f, lateralGripRear = 0.96f, driftGripRearMul = 0.852f, rearTailRatio = 0.738f, handbrakeGripMul = 0.45f;

        [Header("Drift")]
        [Range(0f, 1f)] public float driftAngleAssist = 0.4f;
        public float maxDriftAngleDeg = 55f;
        [Range(0f, 1f)] public float driftSustain = 0.45f, snapOversteerRisk = 0.35f;
        public float scoreHandicap = 1f;

        public float DisplayTopSpeedKmh { get { return maxSpeedMps * 3.6f * WorldScale.SpeedDisplayMul; } }

        /// <summary>Calibration of the engine torque (design 0-100 km/h); applied on top of CarEngineData.</summary>
        public float torqueMul = 1f;

        public VehicleSpec ToSpec()
        {
            var sp = new VehicleSpec
            {
                massKg = massKg, wheelbase = wheelbaseM, weightFront = weightFront, yawInertiaK = yawInertiaK, weightTransferK = weightTransferK,
                maxSpeedMps = maxSpeedMps, accelMps2 = accelMps2, brakeMps2 = brakeMps2, dragK = dragK, redlineRpm = redlineRpm, idleRpm = idleRpm,
                gears = gears, turboLagSec = turboLagSec,
                steerMaxLowDeg = steerMaxLowDeg, steerMaxHighDeg = steerMaxHighDeg, steerRateLowDegPerS = steerRateLowDegPerS, steerRateHighDegPerS = steerRateHighDegPerS,
                gripFront = lateralGripFront, gripRear = lateralGripRear, driftGripRearMul = driftGripRearMul, rearTailRatio = rearTailRatio, handbrakeGripMul = handbrakeGripMul,
                driftAssist = driftAngleAssist, maxDriftAngleDeg = maxDriftAngleDeg, driftSustain = driftSustain, snapRisk = snapOversteerRisk
            };
            CarEngineData.Apply(id, sp); sp.torqueMul = torqueMul > 0f ? torqueMul : 1f; sp.CalibrateDrag();
            return sp;
        }
    }
}
