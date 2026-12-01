using System.Collections.Generic;
using UnityEngine;

namespace TougeDrift.Race
{
    public class LapTimer
    {
        readonly List<float> laps = new List<float>();
        float lapStart;
        bool running;

        public IReadOnlyList<float> LapTimes => laps;
        public float BestLap { get; private set; }
        public int LapNumber => laps.Count + 1;
        public float TotalTime { get; private set; }

        /// <summary>Call every frame while racing with the race clock.</summary>
        public float CurrentLap(float raceTime) => running ? raceTime - lapStart : 0f;

        public void Start(float raceTime)
        {
            laps.Clear(); BestLap = 0f; TotalTime = 0f;
            lapStart = raceTime; running = true;
        }

        public float CompleteLap(float raceTime)
        {
            if (!running) return 0f;
            float t = raceTime - lapStart;
            laps.Add(t);
            if (BestLap <= 0f || t < BestLap) BestLap = t;
            lapStart = raceTime;
            TotalTime = raceTime;
            return t;
        }

        public void Stop() { running = false; }

        public static string Format(float seconds)
        {
            if (seconds <= 0f) return "--:--.---";
            int m = Mathf.FloorToInt(seconds / 60f);
            float s = seconds - m * 60f;
            return string.Format("{0}:{1:00.000}", m, s);
        }
    }
}
