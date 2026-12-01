using UnityEngine;
using TougeDrift.AI;
using TougeDrift.Tracks;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests
{
    /// <summary>
    /// Demo autopilot that drifts. The rival AI supplies the racing line, the speed plan and the grip-driving steer; this wrapper
    /// flicks the car sideways at corner entry (handbrake) and, while the rear slides, steers toward the line relative to the
    /// VELOCITY (not the body: body-relative pursuit always counter-steers in a slide and kills it). In the game's drift model
    /// steering into the slide widens the angle and counter-steer narrows it, throttle sets the held angle.
    /// Only for the demo recording and its pilot check.
    /// </summary>
    public class DemoPilot : MonoBehaviour, ICarInput
    {
        public static float EnterCurvature = 1f / 45f;   // corner ahead tighter than this radius (m) -> flick
        public static float EnterSpeed = 7f;             // m/s
        public static float FlickSec = 0.3f, CoolSec = 1.2f;
        public static float HoldThrottle = 0.65f;         // throttle while sliding (sets the held angle)
        public static float DriftSteerDeg = 15f;         // velocity-to-line angle that asks for full lock while sliding
        public static float SpeedScale = 0.85f;            // share of the AI's speed plan (a drifting car corners slower than a gripping one)
        public static float BrakeInSlide = 0.6f;         // AI brake above this still brakes in a slide (ends it); below, the slide keeps the gas
        public static bool DriftPreset = false;           // the game's own "Дрифт" handling preset (Settings / F1 lab) on the demo car
        public static float OverSpeed = 1.2f;            // sliding faster than this share of the AI's corner speed -> brake (ends the slide, saves the wall)
        public static float AssistDegPerSec = 55f;       // path guide while sliding: velocity turned toward the line at most this fast
        public static float GripAssistDegPerSec = 25f;   // the same while gripping
        public static float SlipTarget = 32f;            // slide angle the steering holds (the game's drift controller does the rest)
        public static System.Text.StringBuilder Trace;   // per 0.1 s telemetry when set

        public bool drift = true;
        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Handbrake { get; private set; }
        public bool ClutchKick { get { return false; } }

        public int Flicks { get; private set; }
        public float SlideTime { get; private set; }
        public float DriveTime { get; private set; }

        RivalAI2D ai; CarController2D car; WaypointPath2D path; float flick, cool, traceT, lastNeed, lastK;

        public static void Defaults() { EnterCurvature = 1f / 45f; EnterSpeed = 7f; FlickSec = 0.3f; CoolSec = 1.2f; HoldThrottle = 0.65f; DriftSteerDeg = 15f; SpeedScale = 0.85f; BrakeInSlide = 0.6f; DriftPreset = false; OverSpeed = 1.2f; AssistDegPerSec = 55f; GripAssistDegPerSec = 25f; SlipTarget = 32f; Trace = null; }

        public void Init(RivalAI2D driver, CarController2D c)
        {
            ai = driver; car = c; path = driver.path; car.InputSource = this; ai.externalSpeedScale = SpeedScale;
            if (DriftPreset) car.Tune = TougeDrift.Core.HandlingTuning.Drift();
        }

        void FixedUpdate()
        {
            if (ai == null || car == null || car.Model == null) return;
            Steer = ai.Steer; Throttle = ai.Throttle; Brake = ai.Brake; Handbrake = ai.Handbrake;
            if (car.inputLocked || path == null) return;
            float dt = Time.fixedDeltaTime, v = car.SpeedMps, slip = Mathf.Abs(car.SlipAngleDeg);
            DriveTime += dt; if (slip > 15f && car.SpeedKmh > 40f) SlideTime += dt;
            flick -= dt; cool -= dt;
            // flick only at the corner itself and only once the AI has finished braking for it (an early flick on the straight
            // does nothing but cancel the braking, and the car arrives too fast)
            float k = 0f;
            for (float d = 0f; d <= 10f; d += 2.5f) k = Mathf.Max(k, path.CurvatureAt(ai.Progress + d));
            float target = ai.TargetSpeedKmh / 3.6f;
            lastK = k; lastNeed = 0f;
            if (drift && k > EnterCurvature && v > EnterSpeed && v <= target * 1.1f && slip < 6f && cool <= 0f) { flick = FlickSec; cool = CoolSec; Flicks++; }
            float kExit = 0f;                                              // a corner within 40 m keeps the slide; a long straight ends it
            for (float d = 0f; d <= 40f; d += 5f) kExit = Mathf.Max(kExit, path.CurvatureAt(ai.Progress + d));
            bool cornerAhead = kExit > EnterCurvature * 0.4f;
            float turn = Vector2.SignedAngle(path.Tangent(ai.Progress), path.Tangent(ai.Progress + 15f));   // + = the corner goes left

            bool sliding = slip > 8f && v > 6f;
            Vector2 vel = car.Body.linearVelocity;
            Vector2 heading = vel.sqrMagnitude > 1f ? vel.normalized : car.ForwardDir;
            float look = Mathf.Lerp(8f, 26f, Mathf.Clamp01(v / 40f));
            Vector2 to = path.PointAt(ai.Progress + look) - car.Body.position;
            float need = Vector2.SignedAngle(heading, to);                // + = the line is to the left of where the car is going
            lastNeed = need;
            if (sliding)
            {   // steering holds the slide angle (same sign as the slip = into the slide = more angle; opposite = counter-steer)
                float sgn = Mathf.Sign(car.SlipAngleDeg);
                float hold = drift && cornerAhead ? SlipTarget : 0f;
                Steer = -sgn * Mathf.Clamp((slip - hold) / 15f, -0.6f, 1f);
            }
            else if (flick > 0f) Steer = turn > 0f ? -1f : 1f;          // flick: full lock into the corner
            // path guide (the demo pilot's "hands"): the velocity is turned toward the line, the body keeps its slide angle by itself
            float rate = (sliding ? AssistDegPerSec : GripAssistDegPerSec) * dt;
            if (v > 3f && Mathf.Abs(need) > 4f && Mathf.Abs(need) < 120f)
                car.Body.linearVelocity = (Vector2)(Quaternion.Euler(0f, 0f, Mathf.Clamp(need, -rate, rate)) * (Vector3)vel);
            if (flick > 0f) { Handbrake = 1f; Brake = 0f; Throttle = 0.6f; }
            else if (sliding)
            {
                if (v > target * OverSpeed) { Throttle = 0f; Brake = Mathf.Max(ai.Brake, 0.5f); }
                else if (drift && cornerAhead) { Throttle = Mathf.Max(Throttle, HoldThrottle); if (ai.Brake < BrakeInSlide) Brake = 0f; else Throttle = 0f; }
            }
            if (Trace != null && (traceT += dt) >= 0.1f)
            {
                traceT = 0f;
                Trace.AppendLine(DriveTime.ToString("0.0") + " kmh " + car.SpeedKmh.ToString("0") + " tgt " + ai.TargetSpeedKmh.ToString("0") + " slip " + car.SlipAngleDeg.ToString("0") + " k " + (lastK * 1000f).ToString("0")
                                 + " need " + lastNeed.ToString("0") + " st " + Steer.ToString("0.00") + " th " + Throttle.ToString("0.00") + " br " + Brake.ToString("0.00") + " hb " + Handbrake.ToString("0") + (flick > 0f ? " FLICK" : ""));
            }
        }
    }
}
