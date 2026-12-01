using System;
using TougeDrift.Core;

namespace TougeDrift.Data
{
    /// <summary>Plain result of one race; produced by RaceManager, consumed by Career/UI.</summary>
    [Serializable]
    public struct RaceResult
    {
        public string trackId;
        public RaceType raceType;
        public bool finished;
        public int position;      // 1-based
        public int racerCount;
        public float totalTime;   // seconds
        public float bestLap;     // seconds, 0 if none
        public int driftScore;
        public int maxCombo;
        public float maxMultiplier;
        public float[] roundScores;   // round-based drift trials
        public int roundsCompleted;
        public Medal medal;
        public int reward;        // filled by CareerProgress (medal payout + bonuses)
        public int repGained;     // filled by CareerProgress
        public bool rivalBeaten;  // duel rival (score / ghost / position / boss) beaten
        public int bonusMoney;    // style bonus, clean laps, rival and boss bonuses (set by the race rules)
        public int bonusRep;
        public float penaltySeconds;   // time attack contact penalties (already inside totalTime)
        public int cleanLaps;
        public int bossPlayerScore, bossShiroScore;   // race_05 sums of the two runs (0-200)
        public bool suddenDeath;
        public bool spiritBroken;  // the named rival's spirit was broken (RivalSpiritDriver) -> trophy colour the first time
        public string detail;     // extra result lines for the results screen
    }
}
