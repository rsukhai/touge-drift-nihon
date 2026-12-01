using UnityEngine;
using TougeDrift.AI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Drift;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>
    /// A drift event's rival as a real car on the track (race_01 Kenji, race_02 Aiko) instead of only a number on the HUD. It drives the
    /// course ahead of the player as a pacing leader (PacerRules.LeadScale, ~25 m), never collides with the player and is not part of the
    /// race standings. Kenji: drifting near him scores x1.2 (phase 3 of his spirit: he speeds up 5%). Aiko: one rule per round.
    /// RaceSession multiplies the drift score by ScoreMul each frame (DriftScoreSystem.ruleMul).
    /// </summary>
    public class PacerRival : MonoBehaviour
    {
        public RivalDataSO Rival { get; private set; }
        public CarController2D Car { get; private set; }
        public RivalAI2D Ai { get; private set; }
        public float ScoreMul { get; private set; } = 1f;
        public bool Near { get; private set; }
        public int Round { get; private set; } = 1;
        public float AheadMeters { get; private set; }
        public bool ProximityBonus { get; private set; }
        public bool RoundRules { get; private set; }

        RaceManager race; RacerState state; CarController2D player; DriftDetector detector; RivalSpiritDriver spirit; string shortName;

        public void Init(RaceManager rm, RivalDataSO rival, CarController2D car, RivalAI2D ai, DriftDetector det, RivalSpiritDriver sp, bool proximity, bool rounds)
        {
            race = rm; Rival = rival; Car = car; Ai = ai; detector = det; spirit = sp; ProximityBonus = proximity; RoundRules = rounds;
            player = rm.Player.Car; state = new RacerState { Name = rival.displayName, Id = rival.id, Car = car, Ai = ai };
            shortName = rival.displayName.Split(' ')[0].ToUpperInvariant();
            foreach (var a in car.GetComponents<Collider2D>()) foreach (var b in player.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(a, b, true);   // a guide, not an obstacle
            car.inputLocked = true; ai.tandem = TandemRole.Off;
            if (rounds) rm.RoundStarted += OnRound;
        }

        void OnDestroy() { if (race != null) race.RoundStarted -= OnRound; }

        void OnRound(int n) { Round = n; race.Announce(PacerRules.AikoLine(n), 3f); }

        void Update()
        {
            if (race == null || Car == null || player == null) return;
            if (race.State != RaceState.Racing) { Car.inputLocked = true; ScoreMul = 1f; Near = false; return; }
            state.Refresh(race.Path);
            AheadMeters = state.TotalProgress - race.Player.TotalProgress;   // WaypointPath2D works in metres
            bool atEnd = !race.Path.loop && state.TotalProgress >= race.Path.TotalLength - 25f;
            Car.inputLocked = atEnd;   // parks before the finish of a point-to-point course
            float scale = PacerRules.LeadScale(AheadMeters, PacerRules.LeadGapMeters);
            if (ProximityBonus && spirit != null && spirit.Spirit.Phase >= 3 && !spirit.Spirit.Broken) scale *= 1.05f;   // Kenji pushes in the last third
            Ai.externalSpeedScale = scale;

            bool drifting = detector != null && detector.IsDrifting;
            float dist = (player.Body.position - Car.Body.position).magnitude * WorldScale.MetersPerUnit;
            float mul = 1f; Near = false;
            if (ProximityBonus) { mul *= PacerRules.ProximityMul(dist, drifting); Near = dist <= PacerRules.NearMeters; }
            if (RoundRules) mul *= PacerRules.AikoMul(Round, player.SlipAngleDeg, drifting);
            ScoreMul = mul;
            race.ModeInfo = RoundRules ? "УМОВА АЙКО: " + PacerRules.AikoRule(Round) + (drifting && mul != 1f ? "  ×" + mul.ToString("0.0") : "")
                          : Near ? "ПОРУЧ З " + shortName + (drifting ? ": ×" + PacerRules.NearBonus.ToString("0.0") : "") : "";
        }
    }
}
