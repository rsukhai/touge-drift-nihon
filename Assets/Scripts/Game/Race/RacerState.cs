using UnityEngine;
using TougeDrift.AI;
using TougeDrift.Tracks;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>Per-racer progress along the racing line (used for ranking and AI pacing). Progress is in metres.</summary>
    public class RacerState
    {
        public string Name;
        public string Id;                 // rival_* id (null for the player)
        public bool IsPlayer;
        public CarController2D Car;
        public RivalAI2D Ai;
        public int Laps;                  // completed laps (-1 while still on the grid behind the line)
        public float TotalProgress;
        public bool Finished;
        public float FinishTime;

        int hint = -1;
        float lastLocal;
        bool first = true;

        public void ResetProgress() { hint = -1; first = true; Laps = 0; lastLocal = 0f; TotalProgress = 0f; }

        public void Refresh(WaypointPath2D path)
        {
            float len = path.TotalLength;
            float p = path.Progress(Car.Body.position, ref hint);
            if (path.loop && len > 0f)
            {
                if (first && p > len * 0.5f) Laps = -1;   // grid is behind the start line
                else if (!first && lastLocal > len * 0.75f && p < len * 0.25f) Laps++;
                else if (!first && lastLocal < len * 0.25f && p > len * 0.75f) Laps--;
            }
            first = false;
            lastLocal = p;
            TotalProgress = Laps * len + p;
        }
    }
}
