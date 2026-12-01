using System;
using System.Collections.Generic;

namespace TougeDrift.Core
{
    [Serializable]
    public class RaceRecord
    {
        public string raceId;
        public int medal;          // Data.Medal as int
        public int bestScore;      // drift events
        public float bestTime;     // time events (0 = none)
        public int bestPosition;   // 0 = none
    }

    /// <summary>Per-car tuning state: bought parts, installed parts (one per exclusive group) and paint.</summary>
    [Serializable]
    public class CarTuningSave
    {
        public string carId;
        public List<string> ownedParts = new List<string>();
        public List<string> installedParts = new List<string>();
        public List<string> ownedPaints = new List<string>();
        public string paintId;
        public DamageState damage = new DamageState();   // kept between races (DamageRules.Persists), repaired in the garage
    }

    [Serializable]
    public class SaveData
    {
        public int version = 2;   // 2: all playable cars are free and unlocked (migrated on load)
        public int money;
        public int rep;
        public string selectedCarId;
        public List<string> unlockedCars = new List<string>();
        public List<string> unlockedRaces = new List<string>();
        public List<string> achievements = new List<string>();
        public List<string> storyFlags = new List<string>();      // e.g. ryu_defeated
        public List<CarTuningSave> tuning = new List<CarTuningSave>();
        public List<RaceRecord> records = new List<RaceRecord>();
        public DebtState debt = new DebtState();   // garage debt to Nakamura (DebtRules); old saves: a fresh debt
    }
}
