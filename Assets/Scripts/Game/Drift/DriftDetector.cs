using System;
using UnityEngine;
using TougeDrift.Vehicle;

namespace TougeDrift.Drift
{
    public struct DriftSample { public float angle; public float speedKmh; public float dt; }
    public struct DriftSummary { public float duration; public float maxAngle; public float avgSpeedKmh; public bool spinout; }

    /// <summary>Decides when the car is drifting from slip angle, speed and duration.</summary>
    public class DriftDetector : MonoBehaviour
    {
        public CarController2D car;
        // Defaults follow docs/01_design/gdd/drift_model.md
        public float minAngle = 15f;       // deg to start a drift
        public float exitAngle = 10f;      // deg below which a drift ends (hysteresis)
        public float maxAngle = 100f;      // deg beyond which it is a spin-out
        public float minSpeedKmh = 40f;
        public float startDelay = 0.4f;    // angle must hold this long
        public float endGrace = 0.6f;      // angle may drop this long without ending

        public bool IsDrifting { get; private set; }
        public float CurrentAngle { get; private set; }
        public float Duration { get; private set; }

        public event Action DriftStarted;
        public event Action<DriftSample> DriftTick;
        public event Action<DriftSummary> DriftEnded;

        float candidate, lost, peak, speedSum;
        int ticks;

        void Awake() { if (car == null) car = GetComponent<CarController2D>(); }

        void Update()
        {
            if (car == null) return;
            float dt = Time.deltaTime;
            float a = Mathf.Abs(car.SlipAngleDeg);
            CurrentAngle = a;
            float threshold = IsDrifting ? exitAngle : minAngle;
            bool valid = car.IsGrounded && !car.inputLocked && car.ScoreSpeedKmh >= minSpeedKmh && a >= threshold;
            bool spin = a > maxAngle;

            if (!IsDrifting)
            {
                if (valid && !spin) { candidate += dt; if (candidate >= startDelay) Begin(); }
                else candidate = 0f;
                return;
            }
            if (spin) { End(true); return; }
            Duration += dt;
            if (valid)
            {
                lost = 0f;
                peak = Mathf.Max(peak, a);
                speedSum += car.ScoreSpeedKmh; ticks++;
                DriftTick?.Invoke(new DriftSample { angle = a, speedKmh = car.ScoreSpeedKmh, dt = dt });
            }
            else
            {
                lost += dt;
                if (lost >= endGrace) End(false);
            }
        }

        void Begin()
        {
            IsDrifting = true;
            Duration = 0f; lost = 0f; peak = 0f; speedSum = 0f; ticks = 0; candidate = 0f;
            DriftStarted?.Invoke();
        }

        void End(bool spinout)
        {
            IsDrifting = false;
            candidate = 0f;
            DriftEnded?.Invoke(new DriftSummary
            {
                duration = Duration,
                maxAngle = peak,
                avgSpeedKmh = ticks > 0 ? speedSum / ticks : 0f,
                spinout = spinout
            });
        }
    }
}
