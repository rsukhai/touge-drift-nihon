using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;

namespace TougeDrift.Vehicle
{
    /// <summary>Applies the summed tuning result to a runtime VehicleSpec copy (car_handling_2d.md section 10); the CarDataSO asset is never changed.</summary>
    public static class TuningApplier
    {
        public static VehicleSpec Apply(CarDataSO car, TuningResult r)
        {
            var s = car.ToSpec();
            s.massKg *= r.massMul;
            s.torqueMul *= r.powerMul * Mathf.Sqrt(Mathf.Max(1f, r.torqueMul));     // more power = more torque on the same curve
            s.finalDrive *= r.gearRatioMul;                                         // shorter gearing (top speed follows from drag)
            s.dragK *= 1f + (r.downforceMul - 1f) * 0.18f;                          // wings cost top speed
            s.gripFront *= r.gripFrontMul; s.gripRear *= r.gripRearMul;
            s.brakeMps2 *= r.brakeMul;
            s.steerMaxLowDeg += r.steerAdd; s.steerMaxHighDeg += r.steerAdd * 0.55f;
            s.maxDriftAngleDeg += r.maxDriftAngleAdd;
            s.driftSustain = Mathf.Clamp(s.driftSustain + r.driftSustainAdd, 0f, 0.95f);
            s.driftGripRearMul = 0.78f + 0.16f * s.driftSustain;
            s.snapRisk = Mathf.Clamp(s.snapRisk + r.snapRiskAdd, 0.05f, 0.95f);
            s.rearTailRatio = VehicleSpec.TailRatioFromSnap(s.snapRisk);
            // parts that used to be ignored in 2D (VehicleModel applies them; stock values are neutral)
            s.diffLock = r.diffLockPct;
            s.springK = r.springMul; s.damperK = r.damperMul; s.rideHeightMm = r.rideHeightDelta;
            s.downforce = r.downforceMul;
            s.roughGrip = Mathf.Clamp(r.roughGripMul, 0.8f, 1f);
            s.turboLagSec *= r.turboSpoolLagMul;
            return s;
        }

        public static VehicleSpec ForPlayer(CarDataSO car, TuningService tuning)
        {
            if (tuning == null || tuning.Installed(car.id).Count == 0) return car.ToSpec();
            var s = Apply(car, tuning.Result(car.id));
            var exhaust = tuning.InstalledIn(car.id, TuningCategory.Exhaust.ToString());
            var intake = tuning.InstalledIn(car.id, TuningCategory.Intake.ToString());
            s.backfire = exhaust != null ? exhaust.tier / 3f : 0f;
            s.blowOff = intake != null && s.turboShare > 0f ? intake.tier / 3f : 0f;
            return s;
        }
    }
}
