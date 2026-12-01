using System;
using UnityEngine;
using TougeDrift.Data;

namespace TougeDrift.Core
{
    /// <summary>Career state: money, unlocked cars/races, best results. Persists via SaveSystem.</summary>
    public class CareerProgress
    {
        const int StartMoney = 0; // design: EconomyConfig.startMoney
        readonly GameDatabase db;
        readonly SaveSystem saves;

        public SaveData Data { get; private set; }
        public event Action Changed;

        public CareerProgress(GameDatabase database, SaveSystem saveSystem)
        {
            db = database; saves = saveSystem;
            Data = saves.Load() ?? NewGame();
            Migrate();
        }

        public SaveData NewGame()
        {
            var d = new SaveData { money = StartMoney };
            foreach (var c in db.cars) if (c != null && c.unlockedByDefault) d.unlockedCars.Add(c.id);
            foreach (var t in db.tracks) if (t != null && t.unlockedByDefault) d.unlockedRaces.Add(t.id);
            if (d.unlockedCars.Count > 0) d.selectedCarId = d.unlockedCars[0];
            return d;
        }

        /// <summary>Save version 2: every playable car is free and unlocked. Older saves (cars locked behind price / REP) are opened and re-saved.</summary>
        void Migrate()
        {
            bool changed = false;
            foreach (var c in db.cars) if (c != null && c.playable && !Data.unlockedCars.Contains(c.id)) { Data.unlockedCars.Add(c.id); changed = true; }
            if (string.IsNullOrEmpty(Data.selectedCarId) && Data.unlockedCars.Count > 0) { Data.selectedCarId = Data.unlockedCars[0]; changed = true; }
            if (Data.version < 2) { Data.version = 2; changed = true; }
            if (changed) saves.Save(Data);
        }

        public void Reset() { Data = NewGame(); Commit(); }

        public int Money => Data.money;
        public int Rep => Data.rep;
        public bool CanEnterRace(TrackDataSO t) => t != null && (DebugUnlock.Enabled || (IsRaceUnlocked(t.id) && Data.rep >= t.repRequired));
        public bool CanBuyCar(CarDataSO c) => c != null && !IsCarUnlocked(c.id) && Data.rep >= c.repRequired && Data.money >= c.price;
        public bool IsCarUnlocked(string id) => Data.unlockedCars.Contains(id);
        public bool IsRaceUnlocked(string id) => DebugUnlock.Enabled || Data.unlockedRaces.Contains(id);
        /// <summary>Events unlocked by the last RecordResult call (empty when nothing new).</summary>
        public string LastUnlockedRaceId { get; private set; }
        public int LastRepGained { get; private set; }
        /// <summary>Trophy paint id won by the last RecordResult (null if none).</summary>
        public string LastTrophy { get; private set; }
        public const int SpiritTrophyRep = 10;
        /// <summary>What the last race did to the debt (a week end: paid / missed) and how much.</summary>
        public DebtOutcome LastDebt { get; private set; }
        public int LastDebtAmount { get; private set; }
        public DebtState Debt { get { if (Data.debt == null) Data.debt = new DebtState(); return Data.debt; } }

        /// <summary>Garage: pays one installment early; returns the yen paid (0 = nothing owed / not enough money).</summary>
        public int PayDebtEarly() { int paid = DebtRules.PayEarly(Debt, ref Data.money); if (paid > 0) Commit(); return paid; }

        public RaceRecord GetRecord(string raceId) => Data.records.Find(r => r.raceId == raceId);
        public Medal GetMedal(string raceId) { var r = GetRecord(raceId); return r != null ? (Medal)r.medal : Medal.None; }

        public bool TryBuyCar(CarDataSO car)
        {
            if (!CanBuyCar(car)) return false;
            Data.money -= car.price;
            Data.unlockedCars.Add(car.id);
            Commit();
            return true;
        }

        public void SelectCar(string id)
        {
            if (!IsCarUnlocked(id)) return;
            Data.selectedCarId = id;
            Commit();
        }

        /// <summary>
        /// Stores the result, pays the medal reward (30% on repeats of an equal/lower medal) plus the rule bonuses
        /// (style, clean laps, first rival win, boss) and unlocks the next event / reward car.
        /// </summary>
        public int RecordResult(RaceResult r, TrackDataSO track)
        {
            LastUnlockedRaceId = null; LastRepGained = 0;
            var rec = GetRecord(r.trackId);
            if (rec == null) { rec = new RaceRecord { raceId = r.trackId }; Data.records.Add(rec); }

            int reward = track != null ? track.GetReward(r.medal) : 0;
            bool repeat = (int)r.medal <= rec.medal;
            if (repeat) reward = Mathf.RoundToInt(reward * 0.3f);   // design: replayPayoutFrac 0.30
            int rep = (!repeat && track != null) ? track.GetRep(r.medal) : 0;
            reward += r.bonusMoney;                                  // style / clean-lap bonuses are paid every time

            // first win over the duel rival (or the boss): one-time money + REP
            string beatKey = "beat_" + r.trackId;
            if (r.rivalBeaten && !Data.achievements.Contains(beatKey))
            {
                Data.achievements.Add(beatKey);
                bool boss = track != null && track.raceType == RaceType.Tandem;
                reward += boss ? RewardRules.BossFirstWinMoney : RewardRules.RivalFirstWinMoney;
                rep += boss ? RewardRules.BossFirstWinRep : RewardRules.RivalFirstWinRep;
            }
            // first broken spirit of the event's rival: their colour as a trophy + a little REP
            LastTrophy = null;
            if (r.spiritBroken && r.finished && track != null && !string.IsNullOrEmpty(track.duelRivalId))
            {
                string key = CosmeticData.SpiritKey(track.duelRivalId);
                if (!Data.achievements.Contains(key)) { Data.achievements.Add(key); rep += SpiritTrophyRep; LastTrophy = CosmeticData.TrophyFor(track.duelRivalId); }
            }
            var dp = TougeDrift.Settings.SettingsManager.Profile;   // difficulty: easy pays 80%, hard 125% money and 120% REP
            reward = Difficulty.Payout(reward, dp); rep = Difficulty.Rep(rep, dp);
            Data.money += reward;
            Data.rep += rep;
            if (Data.debt == null) Data.debt = new DebtState();
            LastDebt = DebtRules.AfterRace(Data.debt, ref Data.money, out int debtAmount); LastDebtAmount = debtAmount;   // each race = one night
            LastRepGained = rep;

            rec.medal = Math.Max(rec.medal, (int)r.medal);
            rec.bestScore = Math.Max(rec.bestScore, r.driftScore);
            if (r.finished && (rec.bestTime <= 0f || r.totalTime < rec.bestTime)) rec.bestTime = r.totalTime;
            if (r.finished && (rec.bestPosition == 0 || r.position < rec.bestPosition)) rec.bestPosition = r.position;

            // race_01: a chain with M >= 4.0 is a one-time achievement (REP +20), independent of the medal.
            if (r.finished && r.trackId == GameIds.Race01 && Achievements.ChainMultiplier(r.maxMultiplier)
                && !Data.achievements.Contains("chain_m4"))
            {
                Data.achievements.Add("chain_m4");
                Data.rep += Achievements.ChainMultiplierRep;
                LastRepGained += Achievements.ChainMultiplierRep;
            }

            if (track != null && r.medal != Medal.None)
            {
                if (!string.IsNullOrEmpty(track.unlocksRaceId) && !Data.unlockedRaces.Contains(track.unlocksRaceId))
                {
                    Data.unlockedRaces.Add(track.unlocksRaceId);
                    LastUnlockedRaceId = track.unlocksRaceId;
                }
                if (!string.IsNullOrEmpty(track.rewardCarId) && !IsCarUnlocked(track.rewardCarId))
                    Data.unlockedCars.Add(track.rewardCarId);
            }
            Commit();
            return reward;
        }

        public void Save() { Commit(); }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || Data.money < amount) return false;
            Data.money -= amount;
            return true;
        }

        public bool HasFlag(string flag) { return string.IsNullOrEmpty(flag) || Data.storyFlags.Contains(flag); }
        public void SetFlag(string flag) { if (!Data.storyFlags.Contains(flag)) { Data.storyFlags.Add(flag); Commit(); } }

        void Commit()
        {
            saves.Save(Data);
            Changed?.Invoke();
        }
    }
}
