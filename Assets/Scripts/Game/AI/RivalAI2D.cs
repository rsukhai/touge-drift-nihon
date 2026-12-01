using UnityEngine;
using TougeDrift.Data;
using TougeDrift.Tracks;
using TougeDrift.Vehicle;

namespace TougeDrift.AI
{
    /// <summary>
    /// Waypoint follower feeding the same CarController2D as the player. Target speed comes from a braking-curve look-ahead over the
    /// path curvature; aggression / skill / rubber-band / tandem scale it. A bully (contactTendency >= 0.8, bullyTarget set) steers into
    /// the player when alongside or just ahead within 10 m, then backs off for 2.5 s after a contact.
    /// </summary>
    /// <summary>Pace constants of every RivalAI2D (balance: docs/10_pivot2d/dev/balance_speed.md). Static so the pace tests can sweep them.</summary>
    public static class AiTuning
    {
        public static float LatMin = 4.6f, LatMax = 6.6f;      // cornering lateral acceleration (m/s^2) from the worst to the best rival
        public static float TopMin = 0.8f, TopMax = 0.96f;     // share of the car's top speed by skill
        public static float BrakeMin = 6f, BrakeMax = 8.5f;    // braking (m/s^2) by aggression
        /// <summary>Pure-pursuit steering (2026-11-29): the steering angle from the arc to the aim point, scaled by the model's real lock at
        /// this speed. The old rule (angle / 30 deg) steered ~4x too much at 180 km/h, so the car weaved from wall to wall.</summary>
        public static bool PurePursuit = true;
        /// <summary>Lift the throttle in a slide (the drift model holds the slide angle on throttle) and use the handbrake only in slow hairpins.</summary>
        public static bool SlideLift = true;
        /// <summary>Rival cars get the TCS analogue (less power oversteer on the nervous FD3S / A80).</summary>
        public static bool AiTraction = true;
        public static float SteerGain = 1f;
        /// <summary>Optional pure-pursuit aim distance in seconds of travel, clamped to [6, 45] m; 0 = the default 6..40 m look-ahead by speed.
        /// (The 2026-11-29 measurement of 0.9 s had a unit bug — it aimed only 2..17 m ahead — so it says nothing about this option.)</summary>
        public static float SteerLookSec = 0f;
        /// <summary>Damage effect on rival handling (CarDamage.Strength): 0 = dents only. The AI still scrapes walls often, and handling damage
        /// made it slower and slower (measured 2026-11-29); the player's damage follows the settings.</summary>
        public static float AiDamageStrength = 0f;
        public static void Defaults() { LatMin = 4.6f; LatMax = 6.6f; TopMin = 0.8f; TopMax = 0.96f; BrakeMin = 6f; BrakeMax = 8.5f; PurePursuit = true; SlideLift = true; AiTraction = true; SteerGain = 1f; SteerLookSec = 0f; AiDamageStrength = 0f; }
    }

    [RequireComponent(typeof(CarController2D))]
    public class RivalAI2D : MonoBehaviour, ICarInput
    {
        public RivalDataSO data;
        public WaypointPath2D path;
        public TandemRole tandem = TandemRole.Off;
        public float tandemGapMeters = 25f;
        public float externalSpeedScale = 1f;
        public CarController2D bullyTarget;

        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Handbrake { get; private set; }
        public bool ClutchKick { get { return false; } }
        public float Progress { get; private set; }
        public float TargetSpeedKmh { get; private set; }

        CarController2D car;
        int hint = -1;
        float noiseSeed, handbrakeTimer, stuckTimer, gap, paceScale = 1f, bullyCool;
        public bool Bullying { get; private set; }

        public void Initialize(RivalDataSO rival, WaypointPath2D racingLine)
        {
            data = rival; path = racingLine; noiseSeed = Random.value * 100f; hint = -1;
            var dp = TougeDrift.Settings.SettingsManager.Profile;   // difficulty scales skill / aggression / rubber band once per race
            skill = TougeDrift.Core.Difficulty.Skill(rival.skill, dp); aggression = TougeDrift.Core.Difficulty.Aggression(rival.aggression, dp);
            rubber = TougeDrift.Core.Difficulty.RubberBand(dp, rival.isBoss);
        }

        float skill = 0.5f, aggression = 0.5f, rubber = 1f;
        public float Skill { get { return skill; } }

        /// <summary>Player progress minus our progress (metres).</summary>
        public void SetPacing(float gapToPlayer)
        {
            gap = gapToPlayer;
            float rb = data != null ? RivalPacing.RubberBand(gap, data.rubberBoostMax * rubber, data.rubberSlowMax * rubber, data.rubberDistStart) : 1f;
            paceScale = rb * RivalPacing.Tandem(tandem, gap, tandemGapMeters);
        }

        void Awake() { car = GetComponent<CarController2D>(); car.InputSource = this; }

        void FixedUpdate()
        {
            if (path == null || path.Count < 2 || data == null || car.Model == null) return;
            if (car.inputLocked) { Steer = 0f; Throttle = 0f; Brake = 1f; Handbrake = 0f; return; }

            Progress = path.Progress(car.Body.position, ref hint);
            float speed = car.SpeedMps;

            float look = Mathf.Lerp(6f, 40f, Mathf.Clamp01(speed / 55f));
            if (AiTuning.PurePursuit && AiTuning.SteerLookSec > 0f) look = Mathf.Clamp(speed * AiTuning.SteerLookSec, 6f, 45f);   // metres, like the path
            Vector2 target = Bully(path.PointAt(Progress + look));
            Vector2 local = transform.InverseTransformPoint(target);
            float alpha = Mathf.Atan2(local.x, Mathf.Max(0.05f, local.y)), angle = alpha * Mathf.Rad2Deg;     // + = target to the right
            float noise = (Mathf.PerlinNoise(Time.time * 0.7f, noiseSeed) - 0.5f) * 2f * (1f - skill) * 0.12f;
            Steer = Mathf.Clamp((AiTuning.PurePursuit ? PursuitSteer(alpha, local.magnitude, speed) : angle / Mathf.Max(12f, car.Model.spec.steerMaxLowDeg * 0.8f)) + noise, -1f, 1f);

            float targetMs = TargetSpeed(speed) * paceScale * externalSpeedScale;
            TargetSpeedKmh = targetMs * 3.6f;
            float err = targetMs - speed;
            Throttle = Mathf.Clamp01(err * 0.4f + 0.12f);
            Brake = err < -1.5f ? Mathf.Clamp01(-err * 0.25f) : 0f;
            if (Brake > 0f) Throttle = 0f;
            if (AiTuning.SlideLift) { float slip = Mathf.Abs(car.SlipAngleDeg); if (slip > 10f) Throttle *= Mathf.Clamp01(1f - (slip - 10f) / 15f); }   // let the car straighten

            UpdateHandbrake(angle, speed);
            UpdateStuck(speed);
        }

        /// <summary>Leans the aim point toward the player when he is close beside / ahead (never from far behind, never in a slide).</summary>
        Vector2 Bully(Vector2 target)
        {
            bullyCool -= Time.fixedDeltaTime; Bullying = false;
            if (bullyTarget == null || bullyTarget.Body == null || data.contactTendency < 0.8f || bullyCool > 0f || car.SpeedMps < 8f) return target;
            Vector2 rel = bullyTarget.Body.position - car.Body.position; float distM = rel.magnitude * TougeDrift.Core.WorldScale.MetersPerUnit;
            Vector2 local = transform.InverseTransformDirection(rel);
            if (distM > 10f || local.y < -0.4f || Mathf.Abs(car.SlipAngleDeg) > 20f) return target;
            Bullying = true;
            Vector2 aim = bullyTarget.Body.position + bullyTarget.Body.linearVelocity * 0.2f;
            return Vector2.Lerp(target, aim, data.contactTendency * 0.55f * (1f - distM / 10f));
        }

        void OnCollisionEnter2D(Collision2D c) { if (bullyTarget != null && c.collider.GetComponentInParent<CarController2D>() == bullyTarget) bullyCool = 2.5f; }

        /// <summary>Pure pursuit: arc curvature 2 sin(alpha) / Ld to the aim point -> bicycle steering angle -> share of the lock the model allows now.</summary>
        float PursuitSteer(float alpha, float distUnits, float speed)
        {
            var sp = car.Model.spec; var tu = car.Tune;
            float ld = Mathf.Max(3f, distUnits * TougeDrift.Core.WorldScale.MetersPerUnit);
            float delta = Mathf.Atan(sp.wheelbase * 2f * Mathf.Sin(alpha) / ld) * AiTuning.SteerGain;
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(60f, 200f, speed * 3.6f));
            float dMax = Mathf.Lerp(sp.steerMaxLowDeg, sp.steerMaxHighDeg, fade) * Mathf.Deg2Rad * tu.steerLockMul;
            float lim = sp.wheelbase * sp.gripFront * tu.gripFrontMul * 9.81f / Mathf.Max(speed * speed, 1f) + 0.2548f;   // same cap as VehicleModel
            return delta / Mathf.Max(0.05f, Mathf.Min(dMax, lim));
        }

        float TargetSpeed(float speed)
        {
            float top = car.Model.spec.maxSpeedMps * Mathf.Lerp(AiTuning.TopMin, AiTuning.TopMax, skill) * data.speedScale;
            float latAccel = Mathf.Lerp(AiTuning.LatMin, AiTuning.LatMax, Mathf.Clamp01(0.4f * aggression + 0.6f * skill)) * Mathf.Min(1f, car.Surface.grip + 0.15f);
            float brakeDecel = Mathf.Lerp(AiTuning.BrakeMin, AiTuning.BrakeMax, aggression);
            float allowed = top;
            float horizon = 20f + speed * speed / (2f * brakeDecel) * 1.15f + speed * 0.8f;
            for (float d = 0f; d <= horizon; d += 5f)
            {
                float k = Mathf.Max(path.CurvatureAt(Progress + d), 0.002f);
                float vCorner = Mathf.Sqrt(latAccel / k);
                allowed = Mathf.Min(allowed, Mathf.Sqrt(vCorner * vCorner + 2f * brakeDecel * d));
            }
            return allowed;
        }

        void UpdateHandbrake(float steerAngle, float speed)
        {
            handbrakeTimer -= Time.fixedDeltaTime;
            bool sharp = AiTuning.SlideLift ? Mathf.Abs(steerAngle) > 35f && speed > 7f && speed < 16f : Mathf.Abs(steerAngle) > 25f && speed > 14f;
            if (handbrakeTimer <= -1.5f && sharp && Random.value < aggression * 0.04f) handbrakeTimer = 0.3f;
            Handbrake = handbrakeTimer > 0f ? 1f : 0f;
        }

        void UpdateStuck(float speed)
        {
            stuckTimer = (speed < 1.2f && Throttle > 0.3f) ? stuckTimer + Time.fixedDeltaTime : 0f;
            if (stuckTimer < 2.5f) return;
            stuckTimer = 0f;
            Vector2 p = path.PointAt(Progress), dir = path.PointAt(Progress + 5f) - p;
            car.Teleport(p, WaypointPath2D.AngleOf(dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.up));
            hint = -1;
        }
    }
}
