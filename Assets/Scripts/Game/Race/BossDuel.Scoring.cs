using System.Text;
using UnityEngine;
using TougeDrift.AI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Tracks;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>Boss duel scoring: run results, sudden death, final medal and RaceResult.</summary>
    public partial class BossDuel
    {
        // ---------------- scoring ----------------

        void FinishRun()
        {
            int pScore = PlayerLeads ? run.LeaderScore() : run.ChaserScore();
            int sScore = PlayerLeads ? TandemJudge.ShiroChaser(run) : TandemJudge.ShiroLeader(run);
            Debug.Log("BossDuel: " + Current + " player " + pScore + " (" + (PlayerLeads ? "lead" : "chase") + ") shiro " + sScore
                      + " | drift " + run.DriftAvg.ToString("0.00") + " line " + run.LineAvg.ToString("0.00") + " gapK " + run.GapAvg.ToString("0.00")
                      + " prox " + run.ProxAvg.ToString("0.00") + " sync " + run.SyncAvg.ToString("0.00") + " match " + run.MatchAvg.ToString("0.00")
                      + " links " + run.leaderLinks + " lWalls " + run.leaderWalls + " cWalls " + run.chaserWalls + " far " + run.farEvents
                      + " contacts " + run.leaderContacts + " spins L/C " + run.leaderSpins + "/" + run.chaserSpins + " resets " + run.leaderResets + "/" + run.chaserResets);
            race.LockAll(true);
            timer = 0f;
            switch (Current)
            {
                case Phase.RunA:
                    PlayerRunScores[0] = pScore; ShiroRunScores[0] = sScore;
                    PlayerTotal = pScore; ShiroTotal = sScore;
                    race.Announce("ЗАЇЗД A: ти " + pScore + "  " + RivalName + " " + sScore, betweenSeconds);
                    Current = Phase.BetweenAB;
                    break;
                case Phase.RunB:
                    PlayerRunScores[1] = pScore; ShiroRunScores[1] = sScore;
                    PlayerTotal += pScore; ShiroTotal += sScore;
                    if (testForceDraw) { PlayerTotal = 150; ShiroTotal = 152; }
                    int diff = PlayerTotal - ShiroTotal;
                    if (MedalEvaluator.ByBossDiff(diff) == BossOutcome.SuddenDeath)
                    {
                        race.Announce("НІЧИЯ (" + PlayerTotal + " : " + ShiroTotal + ") - РАПТОВА СМЕРТЬ", betweenSeconds);
                        Current = Phase.BetweenSD;
                    }
                    else Conclude();
                    break;
                case Phase.SuddenDeath:
                    sdPlayed = true; SuddenDeathPlayer = pScore; SuddenDeathShiro = sScore;
                    Conclude();
                    break;
            }
        }

        void Conclude()
        {
            Current = Phase.Done;
            var medal = TandemJudge.FinalMedal(PlayerTotal, ShiroTotal, SuddenDeathPlayer, SuddenDeathShiro, sdPlayed);
            bool win = medal != Medal.None;
            var sb = new StringBuilder();
            sb.AppendLine("Заїзд A (вгору, ти лідер): ти " + PlayerRunScores[0] + " / " + RivalName + " " + ShiroRunScores[0]);
            sb.AppendLine("Заїзд B (вниз, лідер " + RivalName + "): ти " + PlayerRunScores[1] + " / " + RivalName + " " + ShiroRunScores[1]);
            sb.AppendLine("Сума: ти " + PlayerTotal + " / " + RivalName + " " + ShiroTotal + "   різниця " + (PlayerTotal - ShiroTotal).ToString("+0;-0;0"));
            if (sdPlayed) sb.AppendLine("Раптова смерть: ти " + SuddenDeathPlayer + " / " + RivalName + " " + SuddenDeathShiro + (win ? "  - ПЕРЕМОГА" : "  - ПОРАЗКА"));
            sb.Append(win ? "Різниця >= 5 (срібло 12, золото 22): ти переміг " + RivalName + "!" : "Поразка: різниця <= -5 або програно раптову смерть. Спробуй ще.");
            var r = new RaceResult
            {
                trackId = race.Track.id, raceType = RaceType.Tandem, finished = true,
                position = win ? 1 : 2, racerCount = 2, totalTime = race.RaceTime,
                bossPlayerScore = PlayerTotal, bossShiroScore = ShiroTotal, suddenDeath = sdPlayed,
                medal = medal, rivalBeaten = win, detail = sb.ToString(),
                maxMultiplier = race.Score != null ? race.Score.MaxMultiplier : 1f, maxCombo = race.Score != null ? race.Score.MaxCombo : 0,
                driftScore = race.Score != null ? Mathf.RoundToInt(race.Score.TotalScore) : 0
            };
            race.ModeInfo = "";
            race.CompleteWith(r);
        }
    }
}
