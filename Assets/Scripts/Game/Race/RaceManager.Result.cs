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
    /// <summary>Race result: end of race, per-mode rules, medal and RaceResult assembly.</summary>
    public partial class RaceManager
    {
        // ---------------- result ----------------

        void EndRace(bool finished)
        {
            if (State == RaceState.Finish) return;
            Laps.Stop();
            if (checkpoints != null) checkpoints.Stop();
            if (score != null) score.Bank();
            PlayerPosition = RankOf(player);

            int driftScore = score != null ? Mathf.RoundToInt(score.TotalScore) : 0;
            if (Track.rounds > 1)
            {
                // rounds that did not finish (time out / quit) keep their cone penalties too
                if (roundIndex < Track.rounds && score != null)
                    roundScores[roundIndex] = RewardRules.RoundScore(score.TotalScore - roundPrevTotal, ConesThisRound);
                driftScore = 0; foreach (float s in roundScores) driftScore += Mathf.RoundToInt(s);
            }
            bool timeAttack = Track.raceType == RaceType.TimeAttack;
            var r = new RaceResult
            {
                trackId = Track.id, raceType = Track.raceType, finished = finished,
                position = PlayerPosition, racerCount = racers.Count,
                totalTime = timeAttack ? RewardRules.ScoredTime(Laps.LapTimes, WarmupLaps, PenaltySeconds) : RaceTime,
                bestLap = timeAttack ? RewardRules.BestScoredLap(Laps.LapTimes, WarmupLaps) : Laps.BestLap,
                driftScore = driftScore,
                maxCombo = score != null ? score.MaxCombo : 0,
                maxMultiplier = score != null ? score.MaxMultiplier : 1f,
                roundScores = Track.rounds > 1 ? roundScores : null,
                roundsCompleted = Track.rounds > 1 ? roundIndex : 0,
                penaltySeconds = PenaltySeconds, cleanLaps = CleanLaps
            };
            if (timeAttack && Laps.LapTimes.Count < LapsToDrive) r.finished = false;   // not all laps done = DNF
            ApplyModeRules(ref r);
            r.medal = RaceMedals.Evaluate(Track, r);
            CompleteWith(r);
        }

        /// <summary>Bonuses and the duel-rival check per event type (docs/01_design/tracks and rivals).</summary>
        void ApplyModeRules(ref RaceResult r)
        {
            var db = GameManager.Instance != null ? GameManager.Instance.Database : null;
            var rival = db != null && !string.IsNullOrEmpty(Track.duelRivalId) ? db.GetRival(Track.duelRivalId) : null;
            var sb = new StringBuilder(); var dp = TougeDrift.Settings.SettingsManager.Profile;
            switch (Track.raceType)
            {
                case RaceType.DriftScore:
                    if (Track.rounds > 1 && r.roundScores != null)
                    {
                        sb.AppendLine("Раунди: " + FormatRounds(r.roundScores) + "   конуси: " + ConesTotal + " (-" + 100 * ConesTotal + ")");
                        var mt = Difficulty.Thresholds(Track.medalThresholds, false, dp);
                        sb.AppendLine("Медаль: " + Mathf.RoundToInt(mt[0]) + " / " + Mathf.RoundToInt(mt[1]) + " / " + Mathf.RoundToInt(mt[2]) + " сума, золото ще й раунд >= " + Mathf.RoundToInt(Track.goldMinRound * dp.medalMul));
                    }
                    if (rival != null && rival.targetScore > 0f)
                    {
                        float target = rival.targetScore * dp.medalMul;
                        r.rivalBeaten = r.finished && r.driftScore >= target;
                        sb.AppendLine(rival.displayName + ": " + Mathf.RoundToInt(target) + (r.rivalBeaten ? "  - ПОБИТО" : "  - не побито"));
                    }
                    break;
                case RaceType.Sprint:
                    r.bonusMoney = r.finished ? RewardRules.StyleBonus(r.driftScore) : 0;
                    if (r.bonusMoney > 0) sb.AppendLine("Бонус за стиль: " + r.bonusMoney + " ¥ (банк дрифту " + r.driftScore + " x 5%)");
                    var rr = rival != null ? racers.Find(x => x.Id == rival.id) : null;
                    if (rr != null)
                    {
                        r.rivalBeaten = r.finished && RankOf(player) < RankOf(rr);
                        sb.AppendLine(rival.displayName + (r.rivalBeaten ? ": фінішував позаду" : ": фінішував попереду"));
                    }
                    break;
                case RaceType.TimeAttack:
                    r.bonusMoney = RewardRules.CleanLapBonus(r.cleanLaps);
                    sb.AppendLine("Чисті кола: " + r.cleanLaps + " (" + r.bonusMoney + " ¥)   штраф за контакти: " + r.penaltySeconds.ToString("0.0") + " s");
                    if (rival != null && rival.ghostLapSec > 0f)
                    {
                        float ghost = rival.ghostLapSec / dp.medalMul * TotalLaps;
                        r.rivalBeaten = r.finished && r.totalTime <= ghost;
                        sb.AppendLine(rival.displayName + " привид " + LapTimer.Format(ghost) + (r.rivalBeaten ? "  - ПОБИТО" : "  - не побито"));
                    }
                    break;
            }
            r.detail = sb.ToString().TrimEnd();
        }

        static string FormatRounds(float[] s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++) sb.Append(i > 0 ? " + " : "").Append(Mathf.RoundToInt(s[i]));
            return sb.ToString();
        }

        /// <summary>Boss duel (BossDuel builds the whole result itself, including medal and bonuses).</summary>
        public void CompleteWith(RaceResult r)
        {
            if (State == RaceState.Finish) return;
            Laps.Stop();
            if (checkpoints != null) checkpoints.Stop();
            Result = r;
            SetState(RaceState.Finish);
            RaceFinished?.Invoke(r);
        }

    }
}
