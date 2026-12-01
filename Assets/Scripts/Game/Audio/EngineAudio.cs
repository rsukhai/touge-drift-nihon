using UnityEngine;
using TougeDrift.Vehicle;

namespace TougeDrift.Audio
{
    /// <summary>Engine note from RPM and throttle (harmonic sum + noise + turbo whistle) and tyre squeal / wind from slip and speed.</summary>
    public class EngineAudio : SynthSource
    {
        public CarController2D car; public bool turbo;
        volatile float rpm = 900, throttle, slip, speed, lastRpm = 900;
        double ph1, ph2, ph3, phSq, phT; float lp, sq, vol = 0.5f;

        void Update()
        {
            if (car == null) return;
            rpm = Mathf.Lerp(rpm, car.Rpm, 1f - Mathf.Exp(-12f * Time.deltaTime)); throttle = Mathf.Lerp(throttle, car.Throttle, 1f - Mathf.Exp(-10f * Time.deltaTime));
            slip = Mathf.Abs(car.Model != null ? car.Model.AlphaR : 0f) * Mathf.Rad2Deg; speed = car.SpeedMps;
            vol = GameAudio.Master * GameAudio.Engine; src.volume = 1f;
        }

        protected override float NextSample()
        {
            float f = rpm / 60f * 2f;               // 4-stroke, 4 cylinders: 2 firing pulses per revolution
            double dt = 1.0 / sampleRate;
            ph1 += f * dt; ph2 += f * 2 * dt; ph3 += f * 3 * dt; phSq += f * 0.5f * dt; phT += (2000 + rpm * 0.6f) * dt;
            if (ph1 > 1) ph1 -= 1; if (ph2 > 1) ph2 -= 1; if (ph3 > 1) ph3 -= 1; if (phSq > 1) phSq -= 1; if (phT > 1) phT -= 1;
            float saw = (float)(ph1 * 2 - 1), h2 = Mathf.Sin((float)ph2 * 6.2832f), h3 = Mathf.Sin((float)ph3 * 6.2832f);
            sq = phSq < 0.5 ? 1f : -1f;
            float load = 0.35f + 0.65f * throttle;
            float eng = (saw * 0.45f + h2 * 0.3f + h3 * 0.15f + sq * 0.2f * load) * (0.45f + 0.55f * load);
            lp += (eng + Noise() * 0.08f * load - lp) * 0.35f;
            float squeal = Mathf.Clamp01((slip - 8f) / 25f) * Mathf.Clamp01(speed / 8f);
            float tyre = squeal > 0f ? (Mathf.Sin((float)phT * 6.2832f) * 0.5f + Noise() * 0.5f) * squeal * 0.35f * GameAudio.Sfx / Mathf.Max(0.1f, GameAudio.Engine) : 0f;
            float wind = Noise() * Mathf.Clamp01(speed / 40f) * 0.04f;
            float turboW = turbo ? Mathf.Sin((float)phT * 1.7f * 6.2832f) * 0.04f * throttle * Mathf.Clamp01((rpm - 3500f) / 3000f) : 0f;
            return Mathf.Clamp((lp * 0.55f + tyre + wind + turboW) * vol * 1.2f, -1f, 1f);
        }
    }
}
