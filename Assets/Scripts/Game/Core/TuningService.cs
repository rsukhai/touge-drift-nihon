using System.Collections.Generic;
using TougeDrift.Data;

namespace TougeDrift.Core
{
    /// <summary>Buying / installing tuning parts and paint, persisted through CareerProgress. Pure rules live in TuningCalc.</summary>
    public class TuningService
    {
        readonly CareerProgress career;
        readonly GameDatabase db;
        public readonly TuningConfig config = new TuningConfig();

        public TuningService(CareerProgress careerProgress, GameDatabase database) { career = careerProgress; db = database; }

        CarTuningSave Slot(string carId)
        {
            var s = career.Data.tuning.Find(t => t.carId == carId);
            if (s == null) { s = new CarTuningSave { carId = carId }; career.Data.tuning.Add(s); }
            return s;
        }

        public bool Owns(string carId, TuningPartSO p) { return Slot(carId).ownedParts.Contains(p.id); }
        public bool IsInstalled(string carId, TuningPartSO p) { return Slot(carId).installedParts.Contains(p.id); }

        public TuningPartSO InstalledIn(string carId, string exclusiveKey)
        {
            foreach (var id in Slot(carId).installedParts)
            {
                var p = db.GetPart(id);
                if (p != null && p.ExclusiveKey == exclusiveKey) return p;
            }
            return null;
        }

        public List<TuningPartSO> Installed(string carId)
        {
            var list = new List<TuningPartSO>();
            foreach (var id in Slot(carId).installedParts) { var p = db.GetPart(id); if (p != null) list.Add(p); }
            return list;
        }

        public int FullPrice(CarDataSO car, TuningPartSO p) { return TuningCalc.PriceYen(p.priceFrac, car.tuningBasePrice); }

        /// <summary>Price to pay now: the full price minus the best lower tier of the same category already owned for this car.</summary>
        public bool Free { get { return TougeDrift.Settings.SettingsManager.Current.freeTuning; } }
        public int PaintPrice { get { return Free ? 0 : CosmeticData.PaintPrice; } }

        public int PriceToPay(CarDataSO car, TuningPartSO p)
        {
            if (Owns(car.id, p) || Free) return 0;
            int lower = 0;
            foreach (var id in Slot(car.id).ownedParts)
            {
                var o = db.GetPart(id);
                if (o != null && o.category == p.category && o.tier < p.tier) lower = System.Math.Max(lower, FullPrice(car, o));
            }
            return TuningCalc.UpgradePrice(FullPrice(car, p), lower);
        }

        /// <summary>Empty string = can buy/install; otherwise the reason (REP, story flag, money).</summary>
        public string LockReason(CarDataSO car, TuningPartSO p)
        {
            if (career.Rep < p.requiresRep) return "REP " + p.requiresRep + " (є " + career.Rep + ")";
            if (!career.HasFlag(p.requiresFlag)) return "СЮЖЕТ: переможи " + p.requiresFlag.Replace("_defeated", "");
            return "";
        }

        public bool BuyAndInstall(CarDataSO car, TuningPartSO p)
        {
            if (LockReason(car, p).Length > 0) return false;
            if (!Owns(car.id, p))
            {
                if (!career.TrySpend(PriceToPay(car, p))) return false;
                Slot(car.id).ownedParts.Add(p.id);
            }
            Install(car, p);
            return true;
        }

        public void Install(CarDataSO car, TuningPartSO p)
        {
            var s = Slot(car.id);
            if (!s.ownedParts.Contains(p.id)) return;
            s.installedParts.RemoveAll(id => { var o = db.GetPart(id); return o != null && o.ExclusiveKey == p.ExclusiveKey; });
            s.installedParts.Add(p.id);
            career.Save();
        }

        public void RemoveExclusive(string carId, string exclusiveKey)
        {
            Slot(carId).installedParts.RemoveAll(id => { var o = db.GetPart(id); return o != null && o.ExclusiveKey == exclusiveKey; });
            career.Save();
        }

        public void ResetToStock(string carId) { Slot(carId).installedParts.Clear(); career.Save(); }

        // ---- damage / repair (garage, Oki) ----
        /// <summary>Saved damage of a car; the same object is updated live in the race.</summary>
        public DamageState DamageOf(string carId) { var s = Slot(carId); if (s.damage == null) s.damage = new DamageState(); return s.damage; }
        public int RepairPrice(CarDataSO car) { return Free ? 0 : DamageRules.RepairCost(DamageOf(car.id), car.tuningBasePrice); }

        public bool Repair(CarDataSO car)
        {
            var d = DamageOf(car.id);
            if (d.IsClean || !career.TrySpend(RepairPrice(car))) return false;
            d.Clear(); career.Save();
            return true;
        }

        // ---- paint ----
        public string PaintOf(string carId) { return Slot(carId).paintId; }
        public bool OwnsPaint(string carId, string paintId) { return Slot(carId).ownedPaints.Contains(paintId); }

        /// <summary>A spirit trophy colour is open once its rival's spirit was broken (CareerProgress achievements).</summary>
        public bool TrophyUnlocked(string paintId)
        {
            string r = CosmeticData.RivalOfTrophy(paintId); if (r == null) return false;
            if (r == CosmeticData.CassettesKey) return TougeDrift.Story.CassetteData.Found(career.Data.achievements) >= CassetteRules.Total;
            return career.Data.achievements.Contains(CosmeticData.SpiritKey(r));
        }

        public bool BuyAndApplyPaint(string carId, string paintId)
        {
            var s = Slot(carId);
            if (CosmeticData.IsTrophy(paintId))   // trophies are never bought: free once won, closed before
            {
                if (!TrophyUnlocked(paintId)) return false;
                s.paintId = paintId; career.Save(); return true;
            }
            if (!s.ownedPaints.Contains(paintId))
            {
                if (!career.TrySpend(PaintPrice)) return false;
                s.ownedPaints.Add(paintId);
            }
            s.paintId = paintId;
            career.Save();
            return true;
        }

        public TuningResult Result(string carId)
        {
            var mods = new List<PartMods>(); var tiers = new List<int>();
            foreach (var p in Installed(carId)) { mods.Add(p.mods); tiers.Add(p.tier); }
            return TuningCalc.Combine(mods, tiers, config);
        }

        /// <summary>Result with the candidate installed in place of its exclusive slot; remove = with that slot emptied instead.</summary>
        public TuningResult ResultWith(string carId, TuningPartSO candidate, bool remove = false)
        {
            var mods = new List<PartMods>(); var tiers = new List<int>();
            foreach (var p in Installed(carId))
            {
                if (candidate != null && p.ExclusiveKey == candidate.ExclusiveKey) continue;
                mods.Add(p.mods); tiers.Add(p.tier);
            }
            if (candidate != null && !remove) { mods.Add(candidate.mods); tiers.Add(candidate.tier); }
            return TuningCalc.Combine(mods, tiers, config);
        }
    }
}
