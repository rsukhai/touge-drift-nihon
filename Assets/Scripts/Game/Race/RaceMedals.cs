using TougeDrift.Core;
using TougeDrift.Data;

namespace TougeDrift.Race
{
    /// <summary>Maps a RaceResult onto the pure rules in TougeDrift.Core.MedalEvaluator.</summary>
    public static class RaceMedals
    {
        public static Medal Evaluate(TrackDataSO track, RaceResult r) { return Evaluate(track, r, TougeDrift.Settings.SettingsManager.Profile); }

        /// <summary>Thresholds scaled by the difficulty (scores x medalMul, times / medalMul).</summary>
        public static Medal Evaluate(TrackDataSO track, RaceResult r, DifficultyProfile p)
        {
            if (track == null || !r.finished || track.medalThresholds == null || track.medalThresholds.Length < 3)
                return Medal.None;
            var t = Difficulty.Thresholds(track.medalThresholds, track.raceType == RaceType.TimeAttack, p);
            switch (track.raceType)
            {
                case RaceType.DriftScore:
                    if (track.rounds > 1)
                        return MedalEvaluator.ByRounds(r.roundScores ?? new float[3], r.roundsCompleted,
                            t[0], t[1], t[2], track.goldMinRound * p.medalMul);
                    return MedalEvaluator.ByBank(r.driftScore, r.finished, t[0], t[1], t[2]);
                case RaceType.TimeAttack:
                    return MedalEvaluator.ByTime(r.totalTime, t[0], t[1], t[2]);
                case RaceType.Sprint:
                    return MedalEvaluator.ByPosition(r.position);
                default:
                    // Tandem without a BossDuel in the scene (fallback only): a win by position = Bronze. The real duel sets the medal itself (BossDuel + TandemJudge).
                    return r.position == 1 ? Medal.Bronze : Medal.None;
            }
        }
    }
}
