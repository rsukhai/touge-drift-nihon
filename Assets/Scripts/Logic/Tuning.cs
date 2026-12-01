using System;
using System.Collections.Generic;

namespace TougeDrift.Core
{
    /// <summary>Modifier fields of one tuning part (docs/01_design/gdd/tuning_parts_table.md). Neutral = mul 1, delta 0.</summary>
    [Serializable]
    public struct PartMods
    {
        public float powerMul, torqueMul, massDelta, gripFrontMul, gripRearMul, springMul, damperMul, rideHeightDelta,
                     diffLockMul, maxSteerAngleDelta, downforceMul, brakeMul, gearRatioMul;
        public float driftSustainAdd, snapRiskAdd, maxDriftAngleAdd, roughGripMul, turboSpoolLagMul;

        public static PartMods Neutral
        {
            get
            {
                return new PartMods
                {
                    powerMul = 1f, torqueMul = 1f, gripFrontMul = 1f, gripRearMul = 1f, springMul = 1f, damperMul = 1f,
                    diffLockMul = 1f, downforceMul = 1f, brakeMul = 1f, gearRatioMul = 1f, roughGripMul = 1f, turboSpoolLagMul = 1f
                };
            }
        }
    }

    /// <summary>Global clamps (DEV_HANDOFF TuningConfig). tuningScoreMul is OFF by default (1.0).</summary>
    [Serializable]
    public class TuningConfig
    {
        public float powerMulMax = 1.35f, gripMulMax = 1.15f, gripMulMin = 0.9f;
        public float massDeltaMin = -0.08f, massDeltaMax = 0.05f;
        public float brakeMulMax = 1.35f, downforceMulMax = 1.8f;
        public float baseDiffLockPct = 0.40f, diffLockPctMax = 0.85f;
        public float snapRiskAddMax = 0.12f, snapRiskAddMin = -0.10f;
        public float steerAddMax = 8f, driftAngleAddMax = 6f, rideHeightDeltaMin = -35f;
        public float aeroSpeedBonusK = 0.05f, dragPerDownforce = 0.06f, gearTopSpeedK = 0.6f, gearAccelK = 0.5f;
        
        public float tuningScoreMul = 1f;
    }

    /// <summary>Summed and clamped result of all installed parts.</summary>
    public struct TuningResult
    {
        public float powerMul, torqueMul, massMul, gripFrontMul, gripRearMul, springMul, damperMul, rideHeightDelta,
                     diffLockMul, diffLockPct, steerAdd, downforceMul, brakeMul, gearRatioMul,
                     driftSustainAdd, snapRiskAdd, maxDriftAngleAdd, roughGripMul, turboSpoolLagMul, topSpeedMul, accelMul, scoreMul;
        public int partCount, proCount;
    }

    public static class TuningCalc
    {
        const float Eps = 1e-5f;

        public static TuningResult Combine(IEnumerable<PartMods> parts, IEnumerable<int> tiers, TuningConfig cfg)
        {
            float power = 1f, torque = 1f, gf = 1f, gr = 1f, spring = 1f, damper = 1f, diff = 1f, down = 1f, brake = 1f, gear = 1f, rough = 1f, lag = 1f;
            float mass = 0f, ride = 0f, steer = 0f, sustain = 0f, snap = 0f, angle = 0f;
            int n = 0, pro = 0;
            foreach (var p in parts)
            {
                power *= p.powerMul; torque *= p.torqueMul; gf *= p.gripFrontMul; gr *= p.gripRearMul;
                spring *= p.springMul; damper *= p.damperMul; diff *= p.diffLockMul; down *= p.downforceMul;
                brake *= p.brakeMul; gear *= p.gearRatioMul; rough *= p.roughGripMul; lag *= p.turboSpoolLagMul;
                mass += p.massDelta; ride += p.rideHeightDelta; steer += p.maxSteerAngleDelta;
                sustain += p.driftSustainAdd; snap += p.snapRiskAdd; angle += p.maxDriftAngleAdd;
                n++;
            }
            if (tiers != null) foreach (int t in tiers) if (t >= 3) pro++;

            var r = new TuningResult
            {
                powerMul = Clamp(power, 1f, cfg.powerMulMax),
                torqueMul = Math.Max(1f, torque),
                massMul = 1f + Clamp(mass, cfg.massDeltaMin, cfg.massDeltaMax),
                gripFrontMul = Clamp(gf, cfg.gripMulMin, cfg.gripMulMax),
                gripRearMul = Clamp(gr, cfg.gripMulMin, cfg.gripMulMax),
                springMul = spring, damperMul = damper,
                rideHeightDelta = Clamp(ride, cfg.rideHeightDeltaMin, 0f),
                diffLockMul = diff,
                diffLockPct = Clamp(cfg.baseDiffLockPct * diff, 0f, cfg.diffLockPctMax),
                steerAdd = Clamp(steer, 0f, cfg.steerAddMax),
                downforceMul = Clamp(down, 1f, cfg.downforceMulMax),
                brakeMul = Clamp(brake, 1f, cfg.brakeMulMax),
                gearRatioMul = gear,
                driftSustainAdd = sustain,
                snapRiskAdd = Clamp(snap, cfg.snapRiskAddMin, cfg.snapRiskAddMax),
                maxDriftAngleAdd = Clamp(angle, 0f, cfg.driftAngleAddMax),
                roughGripMul = rough, turboSpoolLagMul = lag,
                partCount = n, proCount = pro, scoreMul = 1f
            };
            // topSpeed = base * powerMul^(1/3) / (1 + (gear-1)*0.6) * (1 - (down-1)*0.06);  0-100 ~ (mass/power)^0.85 / (1+(gear-1)*0.5)
            r.topSpeedMul = (float)Math.Pow(r.powerMul, 1.0 / 3.0) / (1f + (r.gearRatioMul - 1f) * cfg.gearTopSpeedK) * (1f - (r.downforceMul - 1f) * cfg.dragPerDownforce);
            r.accelMul = (float)Math.Pow(r.powerMul / r.massMul, 0.85) * (1f + (r.gearRatioMul - 1f) * cfg.gearAccelK);
            if (cfg.tuningScoreMul < 1f - Eps && n > 0 && pro >= 9) r.scoreMul = cfg.tuningScoreMul;
            return r;
        }

        /// <summary>Price of a part for a car: round100(priceFrac * tuningBasePrice).</summary>
        public static int PriceYen(float priceFrac, int tuningBasePrice)
        {
            return (int)Math.Round(priceFrac * tuningBasePrice / 100.0, MidpointRounding.AwayFromZero) * 100;
        }

        /// <summary>Buying a higher tier while owning a lower one in the same category pays only the difference.</summary>
        public static int UpgradePrice(int fullPrice, int ownedLowerTierPrice)
        {
            return Math.Max(0, fullPrice - Math.Max(0, ownedLowerTierPrice));
        }

        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
    }
}
