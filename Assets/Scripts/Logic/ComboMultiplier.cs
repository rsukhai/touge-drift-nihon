using System;

namespace TougeDrift.Core
{
    // Pure logic (no UnityEngine): adopted from docs/03_qa/cases/unit_tests_proposed/QaReference.cs.
    /// <summary>Combo multiplier M: start 1.0, max 6.0; +0.2 per 2.0 s continuous drift (time part max +2.0); link +1.0.</summary>
    public sealed class ComboMultiplier
    {
        public const float Start = 1.0f;
        public const float Max = 6.0f;
        public const float TimeStepSeconds = 2.0f;
        public const float TimeStepValue = 0.2f;
        public const int MaxTimeSteps = 10; // 10 * 0.2 = +2.0
        public const float LinkValue = 1.0f;

        private float _value = Start;
        private float _timeAccum;
        private int _timeSteps;

        public float Value { get { return _value; } }

        public void AddDriftTime(float dt)
        {
            if (dt <= 0f) return;
            _timeAccum += dt;
            while (_timeAccum >= TimeStepSeconds && _timeSteps < MaxTimeSteps)
            {
                _timeAccum -= TimeStepSeconds;
                _timeSteps++;
                _value = Math.Min(Max, _value + TimeStepValue);
            }
            if (_timeSteps >= MaxTimeSteps) _timeAccum = 0f;
        }

        public void Link() { _value = Math.Min(Max, _value + LinkValue); }

        /// <summary>Light wall touch: M -1.0, but never below 1.0.</summary>
        public void LightHit() { _value = Math.Max(Start, _value - 1.0f); }

        /// <summary>Hard wall hit / spin / chain end: M back to 1.0 and time progress cleared.</summary>
        public void Reset() { _value = Start; _timeAccum = 0f; _timeSteps = 0; }
    }
}
