using System.Collections.Generic;
using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;

namespace TougeDrift.EditorTools
{
    // 38 tuning parts from docs/01_design/gdd/tuning_parts_table.md (prices, REP gates, story flags, modifier fields).
    public static partial class ProjectBootstrap
    {
        const string PartsDir = "Assets/ScriptableObjects/Parts";

        // id suffix | category | tier | priceFrac | requiresRep | flag | mods ("key=value,...")
        static readonly string[] PartRows =
        {
            "engine_street|Engine|1|0.035|30||power=1.03,torque=1.03,mass=0.002,snap=0.01",
            "engine_sport|Engine|2|0.060|120||power=1.06,torque=1.07,mass=0.004,snap=0.02",
            "engine_pro|Engine|3|0.110|250||power=1.10,torque=1.11,mass=0.006,snap=0.03",
            "intake_street|Intake|1|0.025|30||power=1.02,torque=1.03,mass=0.001,snap=0.005,lag=1.00",
            "intake_sport|Intake|2|0.040|120||power=1.04,torque=1.05,mass=0.002,snap=0.01,lag=1.05",
            "intake_pro|Intake|3|0.070|250|ryu_defeated|power=1.06,torque=1.08,mass=0.004,snap=0.02,lag=1.15",
            "exhaust_street|Exhaust|1|0.020|30||power=1.01,torque=1.01,mass=-0.001",
            "exhaust_sport|Exhaust|2|0.030|120||power=1.015,torque=1.015,mass=-0.002",
            "exhaust_pro|Exhaust|3|0.055|250||power=1.03,torque=1.02,mass=-0.003",
            "tires_street|Tires|1|0.025|30||gf=1.02,gr=1.02",
            "tires_sport|Tires|2|0.040|120||gf=1.04,gr=1.04",
            "tires_pro|Tires|3|0.070|250||gf=1.06,gr=1.06",
            "tires_drift_sport|Tires|2|0.040|120||gf=1.05,gr=0.99,snap=0.02,angle=1",
            "tires_drift_pro|Tires|3|0.070|300||gf=1.07,gr=1.00,sustain=0.02,snap=0.03,angle=2",
            "weight_street|Weight|1|0.015|30||mass=-0.015",
            "weight_sport|Weight|2|0.035|120||mass=-0.030,snap=0.01",
            "weight_pro|Weight|3|0.055|250||mass=-0.050,snap=0.02",
            "susp_street|Suspension|1|0.030|30||gf=1.005,spring=1.10,damper=1.10,ride=-10,rough=0.99",
            "susp_sport|Suspension|2|0.060|120||gf=1.015,gr=1.005,spring=1.25,damper=1.25,ride=-20,snap=0.01,rough=0.975",
            "susp_pro|Suspension|3|0.100|250||gf=1.025,gr=1.010,spring=1.45,damper=1.40,ride=-30,snap=0.02,rough=0.96",
            "stab_street|Stabilizers|1|0.015|30||gf=1.010,gr=0.990,spring=1.02,snap=0.01,angle=1",
            "stab_sport|Stabilizers|2|0.030|120||gf=1.015,gr=0.980,spring=1.04,snap=0.02,angle=1.5",
            "stab_pro|Stabilizers|3|0.050|250||gf=1.020,gr=0.970,spring=1.06,snap=0.03,angle=2",
            "diff_street|Differential|1|0.030|30||mass=0.001,diff=1.25,sustain=0.04,snap=0.01",
            "diff_sport|Differential|2|0.060|120||mass=0.002,diff=1.60,sustain=0.08,snap=0.03",
            "diff_pro|Differential|3|0.100|300|aiko_defeated|mass=0.003,diff=1.90,sustain=0.12,snap=0.05",
            "brakes_street|Brakes|1|0.020|30||mass=0.002,brake=1.08",
            "brakes_sport|Brakes|2|0.040|120||mass=0.004,brake=1.18",
            "brakes_pro|Brakes|3|0.070|250||mass=0.006,brake=1.30",
            "gears_street|Gears|1|0.020|30||gear=1.03",
            "gears_sport|Gears|2|0.040|120||gear=1.06",
            "gears_pro|Gears|3|0.070|300|goro_defeated|gear=1.10",
            "aero_street|Aero|1|0.015|30||mass=0.003,down=1.15,snap=-0.01",
            "aero_sport|Aero|2|0.035|120||mass=0.007,down=1.35,snap=-0.03",
            "aero_pro|Aero|3|0.060|250||mass=0.012,down=1.60,snap=-0.05",
            "angle_street|AngleKit|1|0.030|30||mass=0.001,steer=2,snap=0.01,angle=1",
            "angle_sport|AngleKit|2|0.060|120||mass=0.002,steer=4,snap=0.03,angle=2",
            "angle_pro|AngleKit|3|0.100|300|ryu_defeated|mass=0.004,steer=6,snap=0.05,angle=3",
        };

        static List<TuningPartSO> BuildParts(bool overwrite)
        {
            var list = new List<TuningPartSO>();
            foreach (var row in PartRows)
            {
                var f = row.Split('|');
                string id = "part_" + f[0];
                var so = GetOrCreate<TuningPartSO>(PartsDir, id, overwrite, out bool fill);
                if (fill)
                {
                    var cat = (TuningCategory)System.Enum.Parse(typeof(TuningCategory), f[1]);
                    so.id = id; so.category = cat; so.tier = int.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture);
                    so.priceFrac = float.Parse(f[3], System.Globalization.CultureInfo.InvariantCulture);
                    so.requiresRep = int.Parse(f[4]); so.requiresFlag = f[5];
                    so.group = GroupOf(cat);
                    so.exclusiveGroup = cat == TuningCategory.Tires ? "tires" : "";
                    string[] tier = { "", "Стріт", "Спорт", "Про" };
                    var catUk = new System.Collections.Generic.Dictionary<TuningCategory, string> { { TuningCategory.Engine, "двигун" }, { TuningCategory.Intake, "впуск" }, { TuningCategory.Exhaust, "вихлоп" }, { TuningCategory.Gears, "трансмісія" },
                        { TuningCategory.Suspension, "підвіска" }, { TuningCategory.Stabilizers, "стабілізатори" }, { TuningCategory.Tires, "шини" }, { TuningCategory.Brakes, "гальма" }, { TuningCategory.Weight, "полегшення" },
                        { TuningCategory.Aero, "аеро" }, { TuningCategory.Differential, "диференціал" }, { TuningCategory.AngleKit, "кіт кута" } };
                    so.displayName = tier[so.tier] + " " + (f[0].Contains("drift") ? "дрифт-" : "") + catUk[cat];
                    so.description = "Рівень " + so.tier + ": " + catUk[cat] + " (gdd/tuning_parts_table.md).";
                    so.mods = ParseMods(f[6]);
                    UnityEditor.EditorUtility.SetDirty(so);
                }
                list.Add(so);
            }
            return list;
        }

        static TuningGroup GroupOf(TuningCategory c)
        {
            switch (c)
            {
                case TuningCategory.Engine: case TuningCategory.Intake: case TuningCategory.Exhaust: case TuningCategory.Gears: return TuningGroup.Power;
                case TuningCategory.Suspension: case TuningCategory.Stabilizers: case TuningCategory.Tires: case TuningCategory.Brakes: return TuningGroup.Chassis;
                case TuningCategory.Weight: case TuningCategory.Aero: return TuningGroup.Body;
                default: return TuningGroup.Drift;
            }
        }

        static PartMods ParseMods(string spec)
        {
            var m = PartMods.Neutral;
            foreach (var kv in spec.Split(','))
            {
                var p = kv.Split('=');
                float v = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
                switch (p[0])
                {
                    case "power": m.powerMul = v; break; case "torque": m.torqueMul = v; break; case "mass": m.massDelta = v; break;
                    case "gf": m.gripFrontMul = v; break; case "gr": m.gripRearMul = v; break;
                    case "spring": m.springMul = v; break; case "damper": m.damperMul = v; break; case "ride": m.rideHeightDelta = v; break;
                    case "diff": m.diffLockMul = v; break; case "steer": m.maxSteerAngleDelta = v; break; case "down": m.downforceMul = v; break;
                    case "brake": m.brakeMul = v; break; case "gear": m.gearRatioMul = v; break;
                    case "sustain": m.driftSustainAdd = v; break; case "snap": m.snapRiskAdd = v; break; case "angle": m.maxDriftAngleAdd = v; break;
                    case "rough": m.roughGripMul = v; break; case "lag": m.turboSpoolLagMul = v; break;
                    default: Debug.LogError("TougeDrift: unknown tuning key " + p[0]); break;
                }
            }
            return m;
        }
    }
}
