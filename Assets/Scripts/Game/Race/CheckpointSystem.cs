using System;
using System.Collections.Generic;
using UnityEngine;
using TougeDrift.Drift;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>Ordered gates. The LAST one is the finish line; the grid sits just before gate 0. Remembers the last gate for respawn.</summary>
    public class CheckpointSystem : MonoBehaviour
    {
        public List<Checkpoint> checkpoints = new List<Checkpoint>();
        public int totalLaps = 1;

        public int NextIndex { get; private set; }
        public int LapsCompleted { get; private set; }
        public int Count { get { return checkpoints.Count; } }

        public event Action<int> CheckpointPassed;
        public event Action<int> LapCompleted;
        public event Action RaceCompleted;

        Vector2 respawnPos; float respawnRot;
        bool hasRespawn, active;
        CarController2D player;

        public void Register(List<Checkpoint> list)
        {
            checkpoints = list;
            for (int i = 0; i < checkpoints.Count; i++) { checkpoints[i].Index = i; checkpoints[i].system = this; }
        }

        public void Begin(CarController2D playerCar, int laps)
        {
            if (player != null) player.ResetRequested -= Respawn;
            player = playerCar; totalLaps = Mathf.Max(1, laps);
            respawnPos = player.Body.position; respawnRot = player.Body.rotation;
            hasRespawn = true; NextIndex = 0; LapsCompleted = 0; active = true;
            player.ResetRequested += Respawn;
        }

        void OnDestroy() { if (player != null) player.ResetRequested -= Respawn; }

        public void Stop() { active = false; }

        public void OnCheckpointHit(Checkpoint cp, CarController2D car)
        {
            if (!active || car != player || cp.Index != NextIndex) return;
            respawnPos = cp.transform.position; respawnRot = cp.transform.eulerAngles.z;
            if (CheckpointPassed != null) CheckpointPassed(cp.Index);
            NextIndex++;
            if (NextIndex < checkpoints.Count) return;
            NextIndex = 0; LapsCompleted++;
            if (LapCompleted != null) LapCompleted(LapsCompleted);
            if (LapsCompleted >= totalLaps) { active = false; if (RaceCompleted != null) RaceCompleted(); }
        }

        void Respawn(CarController2D car)
        {
            if (!active || !hasRespawn) return;
            car.Teleport(respawnPos, respawnRot);
            var s = car.GetComponent<DriftScoreSystem>();
            if (s != null) s.Lose();   // design: a reset loses pending drift points
        }
    }
}
