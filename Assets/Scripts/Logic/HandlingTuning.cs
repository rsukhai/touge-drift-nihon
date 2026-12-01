using System;

namespace TougeDrift.Core
{
    /// <summary>
    /// Live-tunable handling layer on top of a car's VehicleSpec (multipliers = 1 keep the design values). Defaults = the "Реалізм" preset (real power / speeds, arcade drift helpers).
    /// Edited by the F1 handling lab, saved per car as JSON.
    /// </summary>
    [Serializable]
    public class HandlingTuning
    {
        public const int CurrentVersion = 2;   // bump when defaults change meaning; older saved JSON is ignored
        public int version = CurrentVersion;
        public string preset = "Реалізм";
        // multipliers on the car spec
        public float steerRateMul = 1.5f, steerLockMul = 1f, gripFrontMul = 1f, gripRearMul = 1f, driftGripRearMul = 1f, handbrakeGripMul = 0.7f;
        public float assistMul = 1f, maxSpeedMul = 1f, accelMul = 1f;
        // absolute values
        public float yawDamping = 1.4f;         // 1/s (design 0.8)
        public float maxDriftAngleDeg = 65f;    // upper cap on the car's own max drift angle; soft return beyond it
        // arcade helpers (0 = off, i.e. literal car_handling_2d.md)
        public float powerOversteer = 0.7f;    // x design PowerOversteerK (throttle loosens the rear); 1 = literal
        public float turnIn = 5f;               // 1/s: pulls yaw rate to the kinematic target while the rear grips
        public float driftHold = 14f;           // rad/s^2 per rad: strength of the drift controller (0 = off, literal physics)
        public float driftAngleLiftDeg = 6f, driftAngleGasDeg = 28f;   // slide angle the controller holds at 0 / full throttle
        public float driftTorqueMax = 7f;       // rad/s^2 cap of the controller (so it cannot flip the car)
        public float handbrakeKick = 6f;      // rad/s^2 yaw kick while the handbrake is held and steering
        public float liftKick = 9f;           // rad/s^2 lift-off oversteer kick
        public float cornerDrag = 0.35f;        // share of the front-tyre induced drag kept (1 = literal)
        public float driftSpeedKeep = 2f;     // m/s^2 thrust that offsets slide scrub on throttle
        public float roadAssist = 0.5f;         // 0..1 soft pull back to the road near its edge (CarController)
        public float driftMinSpeed = 3f;      // m/s: below this the drift helpers are off

        public HandlingTuning Clone() { return (HandlingTuning)MemberwiseClone(); }

        public static HandlingTuning Realism() { return new HandlingTuning(); }

        /// <summary>Realism + more punch: acceleration x1.3, top speed x1.1.</summary>
        public static HandlingTuning Arcade() { var t = new HandlingTuning { preset = "Аркада", accelMul = 1.3f, maxSpeedMul = 1.1f, powerOversteer = 0.5f }; return t; }

        public static HandlingTuning Drift()
        {
            return new HandlingTuning { preset = "Дрифт", powerOversteer = 0.75f, driftAngleLiftDeg = 10f, driftAngleGasDeg = 36f, maxDriftAngleDeg = 70f, driftHold = 20f, handbrakeGripMul = 0.85f, driftSpeedKeep = 2.5f };
        }

        public static HandlingTuning Sim()
        {
            return new HandlingTuning { preset = "Сім", powerOversteer = 1f, steerRateMul = 1f, handbrakeGripMul = 1f, yawDamping = 0.8f, maxDriftAngleDeg = 90f, turnIn = 0f, driftHold = 0f,
                handbrakeKick = 0f, liftKick = 0f, cornerDrag = 1f, driftSpeedKeep = 0f, roadAssist = 0f };
        }

        public static HandlingTuning ByName(string n) { return n == "Дрифт" ? Drift() : n == "Сім" ? Sim() : n == "Аркада" ? Arcade() : Realism(); }
    }
}
