using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using TougeDrift.AI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Drift;
using TougeDrift.Tracks;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>
    /// Race state machine: Intro -> Countdown -> Racing -> Finish. Tracks racers, positions,
    /// AI pacing (rubber-band / tandem roles), the per-mode rules (rounds + cones, warm-up lap + contact
    /// penalties, sprint bonuses, boss duel) and builds the RaceResult.
    /// </summary>
    public partial class RaceManager : MonoBehaviour
    {
        public float introDuration = 3f;
        public float countdownSeconds = 3f;

        public RaceState State { get; private set; } = RaceState.Idle;
        public TrackDataSO Track { get; private set; }
        public float RaceTime { get; private set; }
        public int CountdownValue { get; private set; }
        public int PlayerPosition { get; private set; } = 1;
        public int RacerCount => racers.Count;
        public int TotalLaps => Track != null ? Mathf.Max(1, Track.laps) : 1;
        public int WarmupLaps => Track != null && Track.raceType == RaceType.TimeAttack ? Mathf.Max(0, Track.warmupLaps) : 0;
        /// <summary>Laps the player has to drive: scored laps plus the warm-up lap (race_04).</summary>
        public int LapsToDrive => TotalLaps + WarmupLaps;
        public int CurrentLap => checkpoints != null ? Mathf.Min(checkpoints.LapsCompleted + 1, LapsToDrive) : 1;
        public string LapLabel
        {
            get
            {
                if (Track == null || LapsToDrive <= 1 || Track.rounds > 1) return "";
                if (CurrentLap <= WarmupLaps) return "РОЗІГРІВ";
                return "Коло " + (CurrentLap - WarmupLaps) + "/" + TotalLaps;
            }
        }
        public LapTimer Laps { get; } = new LapTimer();
        public RaceResult Result { get; private set; }
        public int CurrentRound => Mathf.Min(roundIndex + 1, Mathf.Max(1, Track != null ? Track.rounds : 1));
        public float RoundTimeLeft => Track != null && Track.rounds > 1 ? Mathf.Max(0f, Track.roundTimeSeconds - (RaceTime - roundStart)) : 0f;
        public float PenaltySeconds { get; private set; }
        public float TimeLimit { get { return Track == null ? 0f : Track.timeLimitSeconds + timeBonus; } }
        float timeBonus;
        public int ConesThisRound { get; private set; }
        public int ConesTotal { get; private set; }
        public int CleanLaps { get; private set; }
        /// <summary>Free text under the position line (boss duel scores, ghost split ...); set by the mode scripts.</summary>
        public string ModeInfo { get; set; } = "";
        public BossDuel Duel { get; private set; }
        public RacerState Player => player;
        public IReadOnlyList<RacerState> Racers => racers;
        public WaypointPath2D Path => path;
        public CheckpointSystem Checkpoints => checkpoints;
        public DriftScoreSystem Score => score;

        public event Action<RaceState> StateChanged;
        public event Action<int> CountdownTick;       // 3,2,1,0 (0 = GO)
        public event Action<RaceResult> RaceFinished;
        public event Action<int> RoundStarted;        // 1-based round number
        public event Action<string, float> Announcement;   // text, seconds (HUD banner)
        public event Action<int> ConeHit;             // total cones knocked down in the current round

        readonly List<RacerState> racers = new List<RacerState>();
        RacerState player;
        WaypointPath2D path;
        CheckpointSystem checkpoints;
        DriftScoreSystem score;
        float stateTimer;
        bool playerFinished, lapPenalized;
        float[] roundScores;
        int roundIndex;
        float roundStart, roundPrevTotal;

        public void Begin(TrackDataSO track, WaypointPath2D racingLine, RacerState playerRacer,
            List<RacerState> rivals, CheckpointSystem cps, DriftScoreSystem driftScore)
        {
            Track = track; path = racingLine; player = playerRacer;
            checkpoints = cps; score = driftScore;
            racers.Clear(); racers.Add(player); racers.AddRange(rivals);
            Duel = FindFirstObjectByType<BossDuel>();
            if (Duel != null) Duel.Attach(this);
            if (checkpoints != null && checkpoints.Count > 0)
            {
                // drift trials never end on a lap line; the boss duel handles its own finish
                int laps = Track.rounds > 1 || Duel != null ? 999 : LapsToDrive;
                checkpoints.Begin(player.Car, laps);
                checkpoints.CheckpointPassed += OnCheckpoint;
                checkpoints.LapCompleted += OnPlayerLap;
                checkpoints.RaceCompleted += OnPlayerFinished;
            }
            foreach (var r in racers) r.Refresh(path);
            LockAll(true);
            SetState(RaceState.Intro);
        }

        /// <summary>Boss duel: switch the racing line used for ranking (run up / run down / sudden death).</summary>
        public void SetRacingLine(WaypointPath2D p)
        {
            path = p;
            foreach (var r in racers) r.ResetProgress();
        }

        public void SetCheckpoints(CheckpointSystem cps)
        {
            if (checkpoints != null) checkpoints.Stop();
            checkpoints = cps;
            if (checkpoints != null && checkpoints.Count > 0) checkpoints.Begin(player.Car, 999);
        }

        void Update()
        {
            stateTimer += Time.deltaTime;
            switch (State)
            {
                case RaceState.Intro:
                    if (stateTimer >= introDuration) SetState(RaceState.Countdown);
                    break;
                case RaceState.Countdown:
                    int v = Mathf.CeilToInt(countdownSeconds - stateTimer);
                    if (v != CountdownValue) { CountdownValue = v; CountdownTick?.Invoke(v); }
                    if (stateTimer >= countdownSeconds) StartRacing();
                    break;
                case RaceState.Racing:
                    RaceTime += Time.deltaTime;
                    UpdateRacers();
                    if (Duel != null) { Duel.Tick(Time.deltaTime); break; }
                    UpdateRounds();
                    if (State == RaceState.Racing && TimeLimit > 0f && RaceTime >= TimeLimit)
                        EndRace(Track.raceType == RaceType.DriftScore && !Track.requireFinish);
                    break;
            }
        }

        void StartRacing()
        {
            CountdownValue = 0;
            CountdownTick?.Invoke(0);
            LockAll(false);
            RaceTime = 0f;
            roundIndex = 0; roundStart = 0f; roundPrevTotal = 0f; timeBonus = 0f;
            ConesThisRound = 0; ConesTotal = 0; PenaltySeconds = 0f; CleanLaps = 0; lapPenalized = false;
            roundScores = new float[Mathf.Max(1, Track.rounds)];
            if (Track.rounds > 1) { Announce("РАУНД 1", 2f); RoundStarted?.Invoke(1); }
            Laps.Start(0f);
            SetState(RaceState.Racing);
            if (Duel != null) Duel.BeginRun(0);
            else if (WarmupLaps > 0) Announce("РОЗІГРІВАЛЬНЕ КОЛО", 2.5f);
        }

        // ---------------- mode hooks used by the track scripts ----------------

        /// <summary>race_04: contact with tyres / blocks costs time (0.3 s per contact).</summary>
        public void AddPenalty(float seconds)
        {
            if (State != RaceState.Racing) return;
            PenaltySeconds += seconds;
            lapPenalized = true;
            Announce("+" + seconds.ToString("0.0") + " s", 1f);
        }

        /// <summary>race_02: a knocked-down cone costs 100 points of the current round.</summary>
        public void AddCone()
        {
            if (State != RaceState.Racing) return;
            ConesThisRound++; ConesTotal++;
            ConeHit?.Invoke(ConesThisRound);
            Announce("КОНУС  -100", 1f);
        }

        public void Announce(string text, float seconds) { Announcement?.Invoke(text, seconds); }

        // ---------------- rounds (race_02) ----------------

        /// <summary>Round-based drift trial: bank and store the score each roundTimeSeconds.</summary>
        void UpdateRounds()
        {
            if (Track.rounds <= 1 || RaceTime - roundStart < Track.roundTimeSeconds) return;
            if (score != null) score.Bank();
            float total = score != null ? score.TotalScore : 0f;
            roundScores[roundIndex] = RewardRules.RoundScore(total - roundPrevTotal, ConesThisRound);
            roundPrevTotal = total;
            ConesThisRound = 0;
            roundIndex++;
            roundStart = RaceTime;
            if (roundIndex >= Track.rounds) EndRace(true);
            else { Announce("РАУНД " + (roundIndex + 1), 2f); RoundStarted?.Invoke(roundIndex + 1); }
        }

        void UpdateRacers()
        {
            float lineLen = path.TotalLength * LapsToDrive;
            foreach (var r in racers)
            {
                r.Refresh(path);
                if (r.IsPlayer || r.Finished) continue;
                if (Duel == null && r.TotalProgress >= lineLen) { r.Finished = true; r.FinishTime = RaceTime; }
                if (r.Ai != null)
                {
                    r.Ai.SetPacing(player.TotalProgress - r.TotalProgress);
                    if (Duel == null && Track.raceType == RaceType.Tandem)
                        r.Ai.tandem = player.TotalProgress / lineLen >= Track.tandemSwapAt ? TandemRole.Chase : TandemRole.Lead;
                }
            }
            PlayerPosition = RankOf(player);
            // No checkpoints in the scene: fall back to path progress for the player's finish.
            if (Duel == null && (checkpoints == null || checkpoints.Count == 0))
                if (player.TotalProgress >= lineLen) OnPlayerFinished();
        }

        int RankOf(RacerState p)
        {
            int rank = 1;
            foreach (var r in racers)
            {
                if (r == p) continue;
                bool ahead = r.Finished && p.Finished ? r.FinishTime < p.FinishTime
                           : r.Finished ? true : p.Finished ? false : r.TotalProgress > p.TotalProgress;
                if (ahead) rank++;
            }
            return rank;
        }

        void OnCheckpoint(int index)
        {
            if (State != RaceState.Racing || Track.checkpointBonusSeconds <= 0f) return;
            float cap = Track.maxTimeLimitSeconds > 0f ? Track.maxTimeLimitSeconds - Track.timeLimitSeconds : float.MaxValue;
            float add = Mathf.Min(Track.checkpointBonusSeconds, cap - timeBonus);
            if (add <= 0f) return;
            timeBonus += add;
            Announce("+" + Mathf.RoundToInt(add) + " с", 1.2f);
        }

        void OnPlayerLap(int lap)
        {
            if (State != RaceState.Racing) return;
            Laps.CompleteLap(RaceTime);
            if (lap > WarmupLaps && !lapPenalized) CleanLaps++;
            lapPenalized = false;
            if (Track.raceType == RaceType.TimeAttack && lap < LapsToDrive)
                Announce(lap <= WarmupLaps ? "КОЛО 1" : "КОЛО " + (lap - WarmupLaps + 1), 1.5f);
        }

        void OnPlayerFinished()
        {
            if (State != RaceState.Racing || playerFinished) return;
            playerFinished = true;
            player.Finished = true; player.FinishTime = RaceTime;
            EndRace(true);
        }

        public void LockAll(bool locked)
        {
            foreach (var r in racers) if (r.Car != null) r.Car.inputLocked = locked;
        }

        void SetState(RaceState s)
        {
            State = s; stateTimer = 0f;
            StateChanged?.Invoke(s);
        }
    }
}
