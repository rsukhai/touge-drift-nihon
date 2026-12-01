using UnityEngine;
using TougeDrift.AI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Drift;
using TougeDrift.Tracks;

namespace TougeDrift.Vehicle
{
    /// <summary>Spawns player and rival cars: rigidbody, collider, controller, visual and the input / AI / scoring components.</summary>
    public static class CarFactory
    {
        public static CarController2D Spawn(CarDataSO car, VehicleSpec spec, Vector2 pos, float rotDeg, Color paint, string name, ISurfaceQuery surfaces, Sprite[] paintedFrames = null)
        {
            var go = new GameObject(name);
            go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, 0, rotDeg);
            var rb = go.AddComponent<Rigidbody2D>();
            var col = go.AddComponent<BoxCollider2D>(); col.size = new Vector2(0.8f, 1.5f);
            col.sharedMaterial = new PhysicsMaterial2D("car") { friction = 0f, bounciness = 0.1f };
            var cc = go.AddComponent<CarController2D>();
            cc.surfaces = surfaces;
            var gm = GameManager.Instance;
            cc.Initialize(car, spec);
            rb.position = pos; rb.rotation = rotDeg;
            go.AddComponent<TougeDrift.FX.CarFX>();
            var vis = go.AddComponent<CarVisual>();
            vis.Setup(car, paint, rb, paintedFrames);
            go.AddComponent<CarDamage>();
            return cc;
        }

        public static PlayerInput2D MakePlayer(CarController2D car, out DriftDetector detector, out DriftScoreSystem score)
        {
            var input = car.gameObject.AddComponent<PlayerInput2D>();
            car.InputSource = input;
            car.Tune = HandlingStore.Load(car.data != null ? car.data.id : "car"); if (car.Model != null) car.Model.tune = car.Tune;
            var gm = GameManager.Instance;
            var st = Settings.SettingsManager.Current; var dp = Settings.SettingsManager.Profile;   // difficulty: easy +0.2 assist and TCS 0.5, hard -0.1
            car.assistLevel = Mathf.Max(0f, (gm != null ? gm.DriftAssistLevel : 1f) + dp.assistAdd);
            car.tractionControl = st.tcs ? 1f : dp.tcs ? 0.5f : 0f; car.abs = st.abs ? 1f : 0f;
            detector = car.gameObject.AddComponent<DriftDetector>(); detector.car = car;
            score = car.gameObject.AddComponent<DriftScoreSystem>(); score.detector = detector;
            score.handicap = car.data != null ? car.data.scoreHandicap : 1f;
            return input;
        }

        public static RivalAI2D MakeRival(CarController2D car, RivalDataSO rival, WaypointPath2D path)
        {
            var ai = car.gameObject.AddComponent<RivalAI2D>();
            ai.Initialize(rival, path); car.InputSource = ai;
            if (AiTuning.AiTraction) { car.tractionControl = 1f; car.abs = 1f; }
            var damage = car.GetComponent<CarDamage>(); if (damage != null) damage.Strength = AiTuning.AiDamageStrength;   // rivals: dents, no handling loss
            return ai;
        }
    }
}
