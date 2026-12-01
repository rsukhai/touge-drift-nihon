using TougeDrift.Core;
using UnityEngine;

namespace TougeDrift.Data
{
    [System.Serializable]
    public class RivalSlot { public string rivalId, carId, mode; public int slot; }

    [CreateAssetMenu(menuName = "TougeDrift/Track Data", fileName = "race_new")]
    public class TrackDataSO : ScriptableObject
    {
        [Header("Identity")]
        public string id = "race_new";
        public string displayName;
        [TextArea] public string description;
        public string nameUk, theme;
        [Tooltip("Unity scene name that contains a TrackLoader.")]
        public string sceneName;

        [Header("Setup")]
        public RaceType raceType;
        public TimeOfDay timeOfDay;
        public Weather weather;
        public int laps = 1;
        [Tooltip("Time attack: laps driven before the scored ones (race_04: 1 warm-up lap, not counted).")]
        public int warmupLaps;
        [Tooltip("0 = no limit. Drift events end at the limit; other events DNF.")]
        public float timeLimitSeconds;
        [Tooltip("DriftScore: medal needs reaching the finish (race_01). If false the time limit is a normal end.")]
        public bool requireFinish;
        [Tooltip("Round-based drift trial (race_02: 3 rounds x 75 s). 1 = a single run.")]
        public int rounds = 1;
        public float roundTimeSeconds;
        [Tooltip("Gold also needs one round with at least this score (race_02: 22000).")]
        public float goldMinRound;
        [Tooltip("Score drift points only inside DriftZone volumes.")]
        public bool driftZonesOnly;
        public string[] rivalIds = new string[0];
        [Tooltip("Start grid from the design JSON: who stands in which slot, and how (ghost / race / tandem).")]
        public RivalSlot[] grid = new RivalSlot[0];
        public int playerSlot;
        [Tooltip("Seconds added to the time limit at each checkpoint (race_01: 15, capped by maxTimeLimitSeconds).")]
        public float checkpointBonusSeconds, maxTimeLimitSeconds;
        public float conePenaltyPoints = 100f, coneTimePenaltySeconds = 0.3f;
        public float contactPenaltyPoints;
        [Tooltip("Score/ghost duel rival (data only, not simulated yet; see BACKLOG).")]
        public string duelRivalId;
        [Tooltip("1 = dry. Rain: design wetGripMul (race_03: 0.80).")]
        public float gripMultiplier = 1f, puddleGripMultiplier = 1f;
        public bool rain; public float fog;
        public string offroad = "grass";   // grass | concrete_yard | concrete_wall
        public int repRequired;

        [Header("Tandem (boss duel)")]
        [Tooltip("Sudden Death length in metres (race_05: 1200 on the last section).")]
        public float suddenDeathMeters = 1200f;
        [Range(0.1f, 0.9f)] public float tandemSwapAt = 0.5f; // normalized progress where lead/chase swap
        public float tandemGapMeters = 25f;

        [Header("Medals: [bronze, silver, gold]")]
        [Tooltip("DriftScore: min points. TimeAttack: max total seconds. Sprint/Tandem: worst allowed position (1 = win).")]
        public float[] medalThresholds = { 0f, 0f, 0f };

        [Header("Rewards")]
        public int[] rewardMoney = { 5000, 9000, 14000 };    // yen: bronze, silver, gold
        public int[] rewardRep = { 30, 50, 80 };
        public string unlocksRaceId;
        public string rewardCarId;
        public bool unlockedByDefault;

        public int GetRep(Medal medal)
        {
            int i = (int)medal - 1;
            return i >= 0 && rewardRep != null && i < rewardRep.Length ? rewardRep[i] : 0;
        }

        public int GetReward(Medal medal)
        {
            int i = (int)medal - 1;
            return i >= 0 && rewardMoney != null && i < rewardMoney.Length ? rewardMoney[i] : 0;
        }
    }
}
