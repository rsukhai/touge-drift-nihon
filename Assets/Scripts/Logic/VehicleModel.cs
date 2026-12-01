using System;

namespace TougeDrift.Core
{
    /// <summary>Global handling constants (car_params_2d.json "global"). SI, simulation metres.</summary>
    public static class VG
    {
        public const float Gravity = 9.81f, TyreB = 9f, TyreCFront = 1.4f, PowerOversteerK = 2.2f, MinSlipSpeed = 2f;
        public const float LowSpeedLatDamp = 8f, LowSpeedBlend = 9f, RollResist = 0.25f, YawDamping = 0.8f;
        public const float SteerFadeFromKmh = 60f, SteerFadeToKmh = 200f, SteerReturnMul = 1.5f, CounterSteerGain = 2f, SpinGuardK = 30f;
        public const float YawInertiaScale = 1.6f, AssistMinSpeed = 4f, ClutchKickGrip = 0.65f, ClutchKickSec = 0.35f, ClutchKickAccel = 1.5f;
        public const float HandbrakeDecel = 3.5f, ReverseMaxFrac = 0.25f, ReverseAccelMul = 0.6f, SpeedDisplayMul = 1f, ScoreSpeedMul = 2f;
        public const float ShiftDownFrac = 0.62f;
        public static readonly float[] Breaks5 = { 0.22f, 0.4f, 0.58f, 0.78f, 1f }, Breaks6 = { 0.17f, 0.31f, 0.45f, 0.6f, 0.78f, 1f };
    }

    /// <summary>Plain-data car parameters (one entry of car_params_2d.json).</summary>
    [Serializable]
    public class VehicleSpec
    {
        public float massKg = 940f, wheelbase = 2.4f, weightFront = 0.53f, yawInertiaK = 0.95f, weightTransferK = 0.1f;
        public float maxSpeedMps = 51.4f, accelMps2 = 1.85f, brakeMps2 = 9.1f, dragK = 0.0028f;   // maxSpeedMps is REAL m/s; dragK = air drag accel per (m/s)^2 (CalibrateDrag)
        // engine + gearbox (real units; archive docs/02_dev/systems/engine.md)
        public float peakTorqueNm = 149f, torqueMul = 1f, turboShare, drivetrainEff = 0.88f, wheelRadius = 0.285f, finalDrive = 4.3f, shiftTime = 0.22f;
        public float[] torqueCurve = { 0.50f, 0.64f, 0.78f, 0.92f, 1.00f, 0.96f, 0.90f, 0.84f };   // 8 points, rpm 0..redline
        public float[] gearRatios = { 3.587f, 2.022f, 1.384f, 1.000f, 0.861f };
        public float redlineRpm = 7600f, idleRpm = 900f; public int gears = 5; public float turboLagSec;
        public float steerMaxLowDeg = 38f, steerMaxHighDeg = 20.9f, steerRateLowDegPerS = 260f, steerRateHighDegPerS = 130f;
        public float gripFront = 1.05f, gripRear = 0.96f, driftGripRearMul = 0.852f, rearTailRatio = 0.738f, handbrakeGripMul = 0.45f;
        public float driftAssist = 0.4f, maxDriftAngleDeg = 55f, driftSustain = 0.45f, snapRisk = 0.35f;
        // tuning-only fields (tuning.md section 5); the stock values below are neutral, so an untuned car drives exactly as before
        public const float StockDiffLock = 0.40f;
        public float diffLock = StockDiffLock;      // rear LSD lock 0..0.85: more = holds a slide on throttle, but pushes on entry while gripping
        public float springK = 1f, damperK = 1f;    // stiffness multipliers: faster load transfer / steering response, more yaw damping
        public float rideHeightMm;                  // <= 0: lower centre of gravity = smaller weight shift; scrapes on kerbs below -10 mm
        public float downforce = 1f;                // aero: extra grip growing with speed^2 (the drag cost is already in dragK)
        public float roughGrip = 1f;                // grip multiplier on grass / sand / snow (stiff suspension skips over bumps)
        public float backfire, blowOff;             // FX only, 0..1: exhaust flames on lift-off / turbo blow-off flash

        public float TorqueAt(float rpm)
        {
            float x = Math.Max(0f, Math.Min(1f, rpm / redlineRpm)) * (torqueCurve.Length - 1); int i = Math.Min(torqueCurve.Length - 2, (int)x); float f = x - i;
            return (torqueCurve[i] + (torqueCurve[i + 1] - torqueCurve[i]) * f) * peakTorqueNm * torqueMul;
        }

        /// <summary>Sets dragK so that full throttle in the top gear balances drag at maxSpeedMps (rev limiter caps it if the gearing is shorter).</summary>
        public void CalibrateDrag()
        {
            float G = gearRatios[gearRatios.Length - 1] * finalDrive, rpm = Math.Min(maxSpeedMps / wheelRadius * 9.549f * G, redlineRpm * 0.98f);
            float a = TorqueAt(rpm) * (1f + turboShare * 0f) * G * drivetrainEff / wheelRadius / (massKg * 1.08f);
            float vTop = rpm / (9.549f * G) * wheelRadius; dragK = Math.Max(1e-5f, (a - 0.15f) / (vTop * vTop));
        }

        public static float TailRatioFromSnap(float snap) { return Math.Max(0.45f, Math.Min(0.9f, 0.86f - 0.35f * snap)); }

        /// <summary>Lock above the stock LSD, 0..0.45.</summary>
        public float DiffExtra { get { return Math.Max(0f, diffLock - StockDiffLock); } }
        /// <summary>How fast the load shifts between axles relative to stock (stiff springs + dampers = sharper reactions).</summary>
        public float LoadTransferRate { get { return (float)Math.Sqrt(Math.Max(0.25f, springK * damperK)); } }
        /// <summary>Weight transfer scale from the ride height: -30 mm = 0.8.</summary>
        public float LowCgK { get { return Math.Max(0.75f, Math.Min(1f, 1f + rideHeightMm / 150f)); } }
        /// <summary>Aero grip bonus at a speed (m/s): (downforce-1) * 5% at 200 km/h, growing with speed^2, capped at +5%.</summary>
        public float AeroGrip(float speedMps) { float v = speedMps / 55.6f; return 1f + Math.Min(0.05f, Math.Max(0f, downforce - 1f) * 0.05f * v * v); }
        public VehicleSpec Clone() { return (VehicleSpec)MemberwiseClone(); }
    }

    public struct VehicleInput { public float steer, throttle, brake, handbrake; public bool clutchKick, noReverse; }
    public struct BodyState { public float vx, vy, w; }

    /// <summary>
    /// car_handling_2d.md implemented literally: bicycle model, Pacejka-lite tyres, friction circle, load transfer, handbrake,
    /// clutch kick, counter-steer assist and spin guard. Body frame: x forward, y left, + yaw = counter-clockwise. No UnityEngine.
    /// </summary>
    public class VehicleModel
    {
        public readonly VehicleSpec spec;
        public float gripScale = 1f;        // surface x weather multiplier on both axles
        public float assistScale = 1f;      // inputDeviceMul x difficulty
        public float tractionControl, abs;
        public DamageEffects damage = DamageEffects.None;   // set by CarDamage (Game); None = undamaged

        public float Delta { get; private set; }           // steering angle, rad
        public float Rpm { get; private set; }
        public int Gear { get; private set; }
        public float AlphaF { get; private set; }
        public float AlphaR { get; private set; }
        public float Beta { get; private set; }
        public float Ax { get; private set; }
        public bool RearSliding { get; private set; }
        public float Throttle { get; private set; }

        float kickT, reverseT, ax, shiftT, boost, limiterT; int pendingGear = 1;
        public bool Shifting { get { return shiftT > 0f; } }
        public float Boost { get { return boost; } }
        bool prevKick;

        public VehicleModel(VehicleSpec s) { spec = s; Gear = 1; Rpm = s.idleRpm; }

        static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / Math.Max(1e-6f, b - a)); return t * t * (3f - 2f * t); }
        static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        static float Pace(float alpha, float c) { return (float)Math.Sin(c * Math.Atan(VG.TyreB * alpha)); }

        public HandlingTuning tune = HandlingTuning.Realism();
        float prevThrottle, sinceLift = 9f;
        public float YawRate { get; private set; }

        /// <summary>Advances the body state by dt (semi-implicit Euler) and returns it.</summary>
        public BodyState Step(VehicleInput inp, BodyState s, float dt)
        {
            var p = spec; var tu = tune; float m = p.massKg, g = VG.Gravity; var dm = damage;
            inp.steer = Clamp(inp.steer + dm.steerPull, -1f, 1f);   // bent front suspension pulls to one side
            float a = p.wheelbase * (1f - p.weightFront), b = p.wheelbase * p.weightFront;
            float I = m * a * b * p.yawInertiaK * VG.YawInertiaScale;
            float maxSpeed = p.maxSpeedMps * tu.maxSpeedMul, dragK = p.dragK / (tu.maxSpeedMul * tu.maxSpeedMul);
            float speed = (float)Math.Sqrt(s.vx * s.vx + s.vy * s.vy);
            float displayKmh = speed * 3.6f * VG.SpeedDisplayMul;
            float sgn = s.vx >= 0f ? 1f : -1f, vden = Math.Max(Math.Abs(s.vx), VG.MinSlipSpeed);
            float beta = (float)Math.Atan2(s.vy, vden); Beta = beta;
            float assist = p.driftAssist * assistScale * tu.assistMul;

            // ---- steering (3) ----
            float fade = Smooth(VG.SteerFadeFromKmh, VG.SteerFadeToKmh, displayKmh);
            float dMax = Lerp(p.steerMaxLowDeg, p.steerMaxHighDeg, fade) * 0.0174533f * tu.steerLockMul * dm.steerLockMul;
            float rate = Lerp(p.steerRateLowDegPerS, p.steerRateHighDegPerS, fade) * 0.0174533f * tu.steerRateMul * (1f + Clamp(0.3f * (p.springK - 1f), 0f, 0.2f));
            // understeer protection: do not steer far beyond the front tyre peak (keyboard users hold full lock); not in the design doc
            float lim = p.wheelbase * p.gripFront * tu.gripFrontMul * gripScale * g / Math.Max(speed * speed, 1f) + 1.15f * 0.2216f;
            float dIn = inp.steer * Math.Min(dMax, lim * dm.steerLockMul);   // a bent front also turns in less at speed
            float wA = Smooth(0f, VG.AssistMinSpeed, speed);
            float dAs = assist * Clamp(VG.CounterSteerGain * beta, -dMax, dMax) * wA * (1f - 0.5f * Math.Abs(inp.steer));
            float dTgt = Clamp(dIn + dAs, -dMax, dMax);
            float k = Math.Abs(dTgt) < Math.Abs(Delta) ? VG.SteerReturnMul : 1f;
            Delta += Clamp(dTgt - Delta, -rate * dt * k, rate * dt * k);

            // ---- slip angles (4) ----
            float alphaF = ((float)Math.Atan2(s.vy + a * s.w, vden) - Delta) * sgn;
            float alphaR = (float)Math.Atan2(s.vy - b * s.w, vden);
            AlphaF = alphaF; AlphaR = alphaR;

            // ---- longitudinal (6) ----
            float t = Clamp01(inp.throttle), brake = Clamp01(inp.brake);
            if (inp.clutchKick && !prevKick) kickT = VG.ClutchKickSec; prevKick = inp.clutchKick; kickT = Math.Max(0f, kickT - dt);
            Throttle = t;
            if (prevThrottle > 0.5f && t < 0.15f) sinceLift = 0f; else sinceLift += dt; prevThrottle = t;
            bool wantReverse = !inp.noReverse && brake > 0.05f && t < 0.05f && s.vx < 0.8f;
            reverseT = wantReverse ? reverseT + dt : 0f;
            bool reversing = wantReverse && reverseT > 0.3f || !inp.noReverse && s.vx < -0.5f && brake > 0.05f && t < 0.05f;
            float muLong = 1.2f * p.gripRear * tu.gripRearMul * gripScale;
            float tractionCap = muLong * g * (1f - p.weightFront) / Math.Max(0.35f, 1f - muLong * 0.2f);   // rear traction incl. load transfer
            float aDrive = Math.Min(Engine(t, s.vx, dt, reverseT > 0.3f || s.vx < -0.5f) , tractionCap) * (kickT > 0f ? VG.ClutchKickAccel : 1f);
            float brakeA = 0f;
            if (reversing) { aDrive = s.vx > -9f ? -3.2f * brake : 0f; }
            else brakeA = Math.Min(p.brakeMps2 * brake, gripScale * Math.Max(p.gripFront, 0.5f) * g * (1f - 0.1f * abs));
            brakeA *= Smooth(0f, 0.8f, Math.Abs(s.vx));   // brake force fades to zero at standstill (no push backwards)
            float axNow = aDrive - dragK * s.vx * Math.Abs(s.vx) - (t < 0.05f && !reversing ? VG.RollResist * sgn : 0f) - brakeA * sgn
                          - (inp.handbrake > 0.5f ? VG.HandbrakeDecel * sgn : 0f);
            float Fx = m * axNow;
            ax += (axNow - ax) * Math.Min(1f, dt * 6f * p.LoadTransferRate); Ax = ax;   // stiffer suspension = the load shifts faster

            // ---- tyres (5) ----
            float Cr = 2f - (2f / (float)Math.PI) * (float)Math.Asin(Clamp(p.rearTailRatio, 0.3f, 0.95f));
            float FzF = Clamp(m * g * (p.weightFront - p.weightTransferK * p.LowCgK * ax / g), 0.3f * m * g, 0.7f * m * g), FzR = m * g - FzF;
            float alphaPk = (float)Math.Tan(Math.PI / (2f * Cr)) / VG.TyreB;
            float hbMul = inp.handbrake > 0.5f ? p.handbrakeGripMul * tu.handbrakeGripMul : 1f, kickMul = kickT > 0f ? VG.ClutchKickGrip : 1f;
            float slideMul = Lerp(1f, Clamp(p.driftGripRearMul * tu.driftGripRearMul, 0.3f, 1.1f), Smooth(alphaPk, 2f * alphaPk, Math.Abs(alphaR)));
            float steerAbs = dMax > 1e-4f ? Math.Min(1f, Math.Abs(Delta) / dMax) : 0f;
            float liftMul = (sinceLift < 1f && t < 0.2f) ? 1f - Clamp(0.09f * tu.liftKick * steerAbs * (float)Math.Exp(-sinceLift * 2f) * Smooth(7f, 14f, s.vx), 0f, 0.6f) : 1f;
            float slide = Smooth(alphaPk * 0.6f, alphaPk * 1.4f, Math.Abs(alphaR)), dl = p.DiffExtra, aero = p.AeroGrip(speed);
            float muR = p.gripRear * tu.gripRearMul * gripScale * hbMul * kickMul * slideMul * liftMul * aero * dm.rearGripMul;
            float muF = p.gripFront * tu.gripFrontMul * gripScale * aero * (1f - 0.15f * dl * (1f - slide)) * dm.frontGripMul;   // a locked diff pushes on entry while the rear grips
            float FyF = -muF * FzF * Pace(alphaF, VG.TyreCFront);
            float FyR = -muR * FzR * Pace(alphaR, Cr);
            float ratio = Math.Min(0.95f, VG.PowerOversteerK * tu.powerOversteer * (1f + 0.8f * dl) * Math.Abs(m * Math.Min(Math.Max(0f, aDrive), 0.6f * muR * g * (1f - p.weightFront)) * (1f - 0.5f * tractionControl)) / Math.Max(1f, muR * FzR));
            FyR *= (float)Math.Sqrt(1f - ratio * ratio);
            RearSliding = Math.Abs(alphaR) > alphaPk;
            float lowBlend = (1f - Smooth(0f, VG.LowSpeedBlend, Math.Abs(s.vx))) * (inp.handbrake > 0.5f || kickT > 0f ? 0f : 1f) * (1f - Smooth(alphaPk * 0.8f, alphaPk * 1.6f, Math.Abs(alphaR)));
            float FyLow = -m * VG.LowSpeedLatDamp * (s.vy - b * s.w) * lowBlend;   // low speed: damp the REAR-AXLE sideways speed (not the CG's) so the car pivots about its rear axle like a real one

            // ---- integrate (7) ----
            float cosD = (float)Math.Cos(Delta), sinD = (float)Math.Sin(Delta);
            float dvx = (Fx - FyF * sinD * tu.cornerDrag) / m + s.w * s.vy;
            float dvy = (FyF * cosD + FyR + FyLow) / m - s.w * s.vx;
            float dw = (a * FyF * cosD - b * (FyR + FyLow)) / I - tu.yawDamping * (1f + 0.35f * (p.damperK - 1f)) * s.w;
            float steerN = dMax > 1e-4f ? Clamp(Delta / dMax, -1f, 1f) : 0f;
            float fastEnough = Smooth(tu.driftMinSpeed * 0.5f, tu.driftMinSpeed * 2f, s.vx);
            if (tu.turnIn > 0f && s.vx > 1f)
            {   // arcade: quick, predictable turn-in while the rear grips
                float wMax = muF * g * 1.0f / Math.Max(s.vx, 3f);
                float wTgt = Clamp(s.vx / p.wheelbase * (float)Math.Tan(Delta), -wMax, wMax);
                dw += tu.turnIn * (wTgt - s.w) * (1f - slide) * (inp.handbrake > 0.5f ? 0f : 1f) * (t < 0.2f ? Smooth(0f, 0.7f, sinceLift) : 1f) * Smooth(1f, 4f, s.vx);
            }
            if (inp.handbrake > 0.5f) dw += tu.handbrakeKick * steerN * fastEnough * (1f - 0.35f * p.snapRisk) * Clamp(s.vx / 22f, 0.4f, 1.3f);
            if (sinceLift < 1f && t < 0.2f) dw += tu.liftKick * steerN * (float)Math.Exp(-sinceLift * 3f) * Smooth(7f, 14f, s.vx);
            float maxB = Math.Min(p.maxDriftAngleDeg, tu.maxDriftAngleDeg) * 0.0174533f;
            float bAbs = Math.Abs(beta), bSign = beta >= 0f ? 1f : -1f;
            // ---- drift controller (arcade drift model): the slide angle is steered with throttle + steering, not left to chance ----
            //  throttle        = how wide the slide is (lift = the car straightens, gas = angle grows)
            //  steer INTO slide = more angle;  steer AGAINST (counter-steer) = less angle / exit;  hands off = hold the throttle angle
            //  handbrake / clutch kick start the slide; brake ends it. Strength follows the car's driftAssist and the difficulty (assistScale).
            float dState = Smooth(0.17f, 0.3f, bAbs) * Smooth(tu.driftMinSpeed * 0.6f, tu.driftMinSpeed * 1.5f, s.vx);
            if (tu.driftHold > 0f && dState > 0f)
            {
                float uCounter = inp.steer * bSign;   // +1 counter-steer (exit), -1 steer into the slide (more angle)
                float target = Lerp(tu.driftAngleLiftDeg, tu.driftAngleGasDeg, t) * 0.0174533f;
                if (inp.handbrake > 0.5f || kickT > 0f) target = Math.Max(target, 0.7f * maxB);
                if (uCounter < 0f) target += (0.9f * maxB - target) * (-uCounter) * 0.35f; else target *= 1f - 0.85f * uCounter;
                target *= 1f - 0.9f * brake;
                target = Math.Min(target, 0.9f * maxB);
                float dAbsDt = bSign * (dvy / vden);                       // rate of change of |beta| (without the controller)
                float kp = tu.driftHold, kd = 1.4f * (float)Math.Sqrt(kp);
                float torque = Clamp(kp * (target - bAbs) - kd * dAbsDt, -tu.driftTorqueMax, tu.driftTorqueMax);
                float strength = Clamp(assist * 2.5f, 0f, 1.5f) * (1f + 0.8f * dl) * dm.driftHoldMul;   // a locked diff holds the slide angle on throttle
                dw += -bSign * torque * dState * strength;
                dvx += tu.driftSpeedKeep * t * Smooth(0.15f, 0.4f, bAbs);
            }
            float soft = maxB - 0.17f;
            if (bAbs > soft)   // soft return from the maximum drift angle (spin guard); capped so it cannot flip the car
                dw += -bSign * Math.Min(7f, 2f * VG.SpinGuardK * (0.4f + assist) * (bAbs > maxB ? 1f : 1f - 0.25f * p.snapRisk) * (bAbs - soft) * (bAbs > maxB ? 2f : 0.8f)) - (bAbs > maxB ? 0.6f * s.w * bSign * bSign : 0f);
            s.vx += dvx * dt; s.vy += dvy * dt; s.w += dw * dt;
            YawRate = s.w;
            return s;
        }

        /// <summary>Engine + automatic gearbox: returns the driving acceleration (m/s^2). rpm follows the wheels through the current gear; shifts cut the torque and show as an rpm dip.</summary>
        float Engine(float t, float vx, float dt, bool reversing)
        {
            var p = spec; int n = p.gearRatios.Length; float v = Math.Abs(vx), wheelRpm = v / p.wheelRadius * 9.549f;
            float fd = p.finalDrive / tune.maxSpeedMul;
            float G = p.gearRatios[Math.Max(0, Gear - 1)] * fd, rpmWheels = wheelRpm * G;
            limiterT = Math.Max(0f, limiterT - dt);
            if (shiftT > 0f) { shiftT -= dt; if (shiftT <= 0f) Gear = pendingGear; }
            else if (!reversing)
            {
                float upRpm = p.redlineRpm * Lerp(0.55f, 0.94f, t), downRpm = p.redlineRpm * 0.36f;
                if (Gear < n && rpmWheels > upRpm) { pendingGear = Gear + 1; shiftT = p.shiftTime; }
                else if (Gear > 1 && (rpmWheels < downRpm || (t > 0.9f && rpmWheels < p.redlineRpm * 0.5f)) && wheelRpm * p.gearRatios[Gear - 2] * fd < p.redlineRpm * 0.93f) { pendingGear = Gear - 1; shiftT = p.shiftTime * 0.8f; }
            }
            G = p.gearRatios[Math.Max(0, (shiftT > 0f ? pendingGear : Gear) - 1)] * fd;
            float launch = Lerp(p.idleRpm, p.redlineRpm * 0.45f, t);
            float target = shiftT > 0f ? Math.Max(p.idleRpm, wheelRpm * G * 0.9f) : Math.Max(wheelRpm * G, launch);
            target = Clamp(target, p.idleRpm, p.redlineRpm * 1.01f);
            Rpm += (target - Rpm) * Math.Min(1f, dt * (target > Rpm ? 14f : 7f));
            if (Rpm >= p.redlineRpm * 0.995f && t > 0.1f && limiterT <= 0f) limiterT = 0.06f;
            if (p.turboShare > 0f)
            {
                float spool = Clamp01((Rpm - p.redlineRpm * 0.4f) / 1800f), bt = t * spool * spool * (3f - 2f * spool), lag = Math.Max(0.05f, p.turboLagSec);
                boost += (bt - boost) * (1f - (float)Math.Exp(-dt / (bt > boost ? lag : lag * 0.35f)));
            }
            if (shiftT > 0f || limiterT > 0f || t <= 0.001f) return 0f;
            float tq = p.TorqueAt(Rpm) * (1f - p.turboShare + p.turboShare * boost) * t * tune.accelMul * tune.maxSpeedMul * damage.powerMul;
            return tq * G * p.drivetrainEff / p.wheelRadius / (p.massKg * 1.08f);
        }

    }
}
