using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TougeDrift.Data;

namespace TougeDrift.EditorTools
{
    public static partial class ProjectBootstrap
    {
        static readonly string[] CarIds = { GameIds.CarAe86, GameIds.Car180sx, GameIds.CarS15, GameIds.CarFd3s, GameIds.CarA80, GameIds.CarBossSkyline };
        static readonly string[] CarNick = { "Тофу", "Баланс", "Скальпель", "Коромисло", "Молот", "Привид" };
        static readonly string[] CarPaint = { "F2F2EE", "C8102E", "1F4FA3", "E8C21E", "3B1E5A", "101114" };

        static List<CarDataSO> BuildCars(bool ow)
        {
            var root = MiniJson.Parse(File.ReadAllText(DesignPath("car_params_2d.json")));
            var cars = MiniJson.Obj(root, "cars");
            var list = new List<CarDataSO>();
            for (int i = 0; i < CarIds.Length; i++)
            {
                string id = CarIds[i]; var so = GetOrCreate<CarDataSO>(CarsDir, id, ow, out bool fill);
                if (fill) { Fill(so, id, cars[id], i); EditorUtility.SetDirty(so); }
                LinkArt(so);
                list.Add(so);
            }
            return list;
        }

        /// <summary>Per-car torque calibration (set from the measured 0-100 km/h; see docs/10_pivot2d/dev/handling_report.md).</summary>
        static float TorqueCal(string id) { switch (id) { case "car_ae86": return 0.882f; case "car_180sx": return 1.027f; case "car_s15": return 1.049f; case "car_fd3s": return 1.066f; case "car_a80": return 1.043f; default: return 1.0f; } }

        static void Fill(CarDataSO c, string id, object j, int idx)
        {
            var body = MiniJson.Obj(j, "body"); var eng = MiniJson.Obj(j, "engine"); var st = MiniJson.Obj(j, "steer");
            var ty = MiniJson.Obj(j, "tyres"); var dr = MiniJson.Obj(j, "drift"); var ec = MiniJson.Obj(j, "econ");
            c.id = id; c.displayName = MiniJson.S(j, "displayName"); c.role = MiniJson.S(j, "role");
            c.massKg = MiniJson.F(body, "massKg"); c.wheelbaseM = MiniJson.F(body, "wheelbaseM"); c.weightFront = MiniJson.F(body, "weightFront");
            c.yawInertiaK = MiniJson.F(body, "yawInertiaK"); c.weightTransferK = MiniJson.F(body, "weightTransferK");
            var cm = MiniJson.Arr(body, "colliderM"); if (cm != null) c.colliderM = new Vector2((float)(double)cm[0], (float)(double)cm[1]);
            c.maxSpeedMps = MiniJson.F(eng, "maxSpeedMps") * 2f;   // design JSON is in sim m/s (HUD x2) -> real m/s
            c.accelMps2 = MiniJson.F(eng, "accelMps2"); c.brakeMps2 = Mathf.Min(MiniJson.F(eng, "brakeMps2") * 1.3f, 9.9f);   // 100->0 km/h in ~39-42 m c.torqueMul = TorqueCal(id);
            c.dragK = MiniJson.F(eng, "dragK"); c.redlineRpm = MiniJson.F(eng, "redlineRpm"); c.gears = MiniJson.I(eng, "gears", 5); c.turboLagSec = MiniJson.F(eng, "turboLagSec");
            c.steerMaxLowDeg = MiniJson.F(st, "steerMaxLowDeg"); c.steerMaxHighDeg = MiniJson.F(st, "steerMaxHighDeg");
            c.steerRateLowDegPerS = MiniJson.F(st, "steerRateLowDegPerS"); c.steerRateHighDegPerS = MiniJson.F(st, "steerRateHighDegPerS");
            c.lateralGripFront = MiniJson.F(ty, "lateralGripFront"); c.lateralGripRear = MiniJson.F(ty, "lateralGripRear");
            c.driftGripRearMul = MiniJson.F(ty, "driftGripRearMul"); c.rearTailRatio = MiniJson.F(ty, "rearTailRatio"); c.handbrakeGripMul = MiniJson.F(ty, "handbrakeGripMul");
            c.driftAngleAssist = MiniJson.F(dr, "driftAngleAssist"); c.maxDriftAngleDeg = MiniJson.F(dr, "maxDriftAngleDeg");
            c.driftSustain = MiniJson.F(dr, "driftSustain"); c.snapOversteerRisk = MiniJson.F(dr, "snapOversteerRisk"); c.scoreHandicap = MiniJson.F(dr, "scoreHandicap", 1f);
            c.price = MiniJson.I(ec, "price"); c.repRequired = MiniJson.I(ec, "repRequired"); c.tuningBasePrice = MiniJson.I(ec, "tuningBasePrice");
            c.playable = id != GameIds.CarBossSkyline; c.unlockedByDefault = c.playable;
            if (c.playable) { c.price = 0; c.repRequired = 0; }   // all 5 cars are free and available from the start (tuning stays)
            c.nickname = CarNick[idx];
            ColorUtility.TryParseHtmlString("#" + CarPaint[idx], out c.paintColor);
        }

        /// <summary>Links the 32-frame body / mask / shadow sprites imported from Art/Cars.</summary>
        static void LinkArt(CarDataSO c)
        {
            c.bodyFrames = Frames("Assets/Art/Cars/" + c.id + ".png");
            c.maskFrames = Frames("Assets/Art/Cars/" + c.id + "_mask.png");
            c.shadowFrames = Frames("Assets/Art/Cars/" + c.id + "_shadow.png");
            EditorUtility.SetDirty(c);
        }

        static Sprite[] Frames(string path)
        {
            var arr = new Sprite[32];
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                var sp = o as Sprite; if (sp == null) continue;
                int us = sp.name.LastIndexOf('_');
                if (us >= 0 && int.TryParse(sp.name.Substring(us + 1), out int k) && k >= 0 && k < 32) arr[k] = sp;
            }
            foreach (var a in arr) if (a == null) return null;
            return arr;
        }
    }
}
