using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using TougeDrift.AI;
using TougeDrift.CameraRig;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Drift;
using TougeDrift.Settings;
using TougeDrift.Story;
using TougeDrift.Tracks;
using TougeDrift.UI;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>
    /// The one parameterised race scene: reads the selected track id, loads the track pack, spawns the player and rivals,
    /// wires camera / HUD / RaceManager and handles pause, reset, water respawn, results.
    /// </summary>
    public class RaceSession : MonoBehaviour
    {
        public static RaceSession Current { get; private set; }
        internal static void ResetStatics() { Current = null; }
        public string forceTrackId;
        public bool autoDrive;          // tests: the player car follows the racing line
        public TrackRuntime Track { get; private set; }
        public TrackDataSO Data { get; private set; }
        public RaceManager Race { get; private set; }
        public CarController2D PlayerCar { get; private set; }
        public CameraFollow Cam { get; private set; }
        public DriftScoreSystem Score { get; private set; }
        public string Error { get; private set; }
        public bool Paused { get; private set; }

        PlayerInput2D input; RaceHUD hud; PauseMenu pause; float waterTime;
        readonly List<GhostRunner> ghosts = new List<GhostRunner>();

        void Awake() { Current = this; }
        readonly List<GameObject> spawned = new List<GameObject>();

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Time.timeScale = 1f; TrackCone2D.Hit -= OnConeHit;
            foreach (var g in spawned) if (g != null) Destroy(g);
            if (Track != null && Track.root != null) Destroy(Track.root);
            if (hud != null) { if (hud.canvas != null) Destroy(hud.canvas.gameObject); Destroy(hud.gameObject); }
        }

        void Start()
        {
            Time.timeScale = 1f;
            var gm = GameManager.Ensure();
            string id = !string.IsNullOrEmpty(forceTrackId) ? forceTrackId : (!string.IsNullOrEmpty(gm.SelectedTrackId) ? gm.SelectedTrackId : GameIds.Race01);
            Data = gm.Database.GetTrack(id);
            var pack = TrackPackSO.Load(id);
            if (Data == null || pack == null) { Error = "Track data/pack missing for " + id; Debug.LogError("RaceSession: " + Error); return; }
            Track = TrackLoader.Build(Data, pack);
            gm.SelectedTrackId = id;
            SetupCamera();
            Cam.mapRect = new Rect(Track.bounds.min.x, Track.bounds.min.y, Track.bounds.size.x, Track.bounds.size.y); Camera.main.backgroundColor = Track.backgroundColor;
            SpawnCars(gm);
            if (Data.rain) { var rain = TougeDrift.FX.RainFX.Create(Camera.main); if (rain != null) { spawned.Add(rain.gameObject); rain.sheltered = () => Race != null && Track.InSection("tunnel", Race.Player.TotalProgress); } }
            SetupRace(gm);
            TrackCone2D.Hit += OnConeHit;
        }

        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null) { var go = new GameObject("Main Camera") { tag = "MainCamera" }; cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            cam.orthographic = true; cam.backgroundColor = new Color32(0x14, 0x12, 0x24, 255); cam.clearFlags = CameraClearFlags.SolidColor;
            var ppc = cam.GetComponent<PixelPerfectCamera>() ?? cam.gameObject.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16; ppc.refResolutionX = 480; ppc.refResolutionY = 270; ppc.cropFrame = PixelPerfectCamera.CropFrame.None; ppc.gridSnapping = PixelPerfectCamera.GridSnapping.None;
            Cam = cam.GetComponent<CameraFollow>() ?? cam.gameObject.AddComponent<CameraFollow>();
        }

        void SpawnCars(GameManager gm)
        {
            var db = gm.Database;
            string carId = gm.SelectedCarId; var car = db.GetCar(carId) ?? db.GetCar(GameIds.CarAe86);
            string paintId = gm.Tuning.PaintOf(car.id);
            Color paint = string.IsNullOrEmpty(paintId) ? car.paintColor : CosmeticData.PaintColor(paintId);
            var spec = TuningApplier.ForPlayer(car, gm.Tuning);
            int slot = Mathf.Clamp(Data.playerSlot, 0, Track.gridPos.Count - 1);
            PlayerCar = CarFactory.Spawn(car, spec, Track.gridPos[slot], Track.gridRot[slot], paint, "Player", Track.surfaces, CarPaint.Bake(car, paint));
            spawned.Add(PlayerCar.gameObject);
            var damage = PlayerCar.GetComponent<CarDamage>();   // damage is kept between races unless the mode is "looks only"
            if (damage != null && DamageRules.Persists(TougeDrift.Settings.SettingsManager.Current.damageMode)) damage.Load(gm.Tuning.DamageOf(car.id));
            input = CarFactory.MakePlayer(PlayerCar, out var det, out var score);
            Score = score; score.zonesOnly = Data.driftZonesOnly;
            Cam.target = PlayerCar; Cam.Snap(); Track.UpdateVisibility(Cam.transform.position, Cam.ViewHalf, 0f, true);
            var sfx = Cam.gameObject.GetComponent<TougeDrift.FX.SpeedFX>() ?? Cam.gameObject.AddComponent<TougeDrift.FX.SpeedFX>(); sfx.car = PlayerCar; sfx.cam = Cam.GetComponent<Camera>(); sfx.leaves = Data.theme != "port_night" && Data.theme != "shuto_rain_night" && Data.theme != "circuit_day";
            PlayerCar.inputLocked = true;
            if (autoDrive) { PlayerCar.InputSource = null; var ai = PlayerCar.gameObject.AddComponent<RivalAI2D>(); ai.Initialize(db.GetRival(GameIds.RivalKenji), Track.path); PlayerCar.InputSource = ai; }
            Detector = det;
        }

        public DriftDetector Detector { get; private set; }
        public RivalSpiritDriver Spirit { get; private set; }
        /// <summary>Kenji / Aiko as a car on the track in the drift events (null elsewhere).</summary>
        public PacerRival Pacer { get; private set; }
        public TougeDrift.FX.FogFX Fog { get; private set; }
        public RadioMika Radio { get; private set; }
        /// <summary>Daisuke's cassette on this track (null when already found).</summary>
        public CassettePickup Cassette { get; private set; }
        public TougeDrift.FX.BossLightFX BossLight { get; private set; }

        /// <summary>Shiro's phases: "the fog thickens" (x1.15, x1.25), his eye burns brighter in phase 3; broken = the fog lifts.</summary>
        void OnSpiritFog(int phase, string line)
        {
            if (Fog != null) Fog.densityMul = phase == 2 ? 1.15f : phase == 3 ? 1.25f : phase >= 4 ? 0.5f : 1f;
            if (BossLight != null) BossLight.intensity = phase == 3 ? 1.4f : 1f;
        }
        RivalDataSO pacerRival; CarDataSO pacerCar; int pacerSlot;

        void SpawnPacer(RivalDataSO rival, CarDataSO car, int slot)
        {
            int s = Mathf.Clamp(slot, 0, Track.gridPos.Count - 1); Color paint = rival.PaintFor(car);
            var pc = CarFactory.Spawn(car, car.ToSpec(), Track.gridPos[s], Track.gridRot[s], paint, "Pacer_" + rival.id, Track.surfaces, CarPaint.Bake(car, paint));
            spawned.Add(pc.gameObject);
            var ai = CarFactory.MakeRival(pc, rival, Track.path);
            Pacer = gameObject.AddComponent<PacerRival>();
            Pacer.Init(Race, rival, pc, ai, Detector, Spirit, Data.rounds <= 1, Data.rounds > 1);   // one run: Kenji's x1.2 nearby; rounds: Aiko's rules
        }
        public TougeDrift.UI.HandlingLab Lab { get; private set; }
        static Canvas UIFactory_Canvas() { return TougeDrift.UI.UIFactory.CreateCanvas("HandlingLab", 25); }

        void SetupRace(GameManager gm)
        {
            var db = gm.Database;
            var racers = new List<RacerState>(); var rivals = new List<RacerState>();
            var player = new RacerState { Name = "Ти", IsPlayer = true, Car = PlayerCar };
            float rivalTarget = 0f;
            foreach (var g in Data.grid)
            {
                var rival = db.GetRival(g.rivalId); var rcar = db.GetCar(!string.IsNullOrEmpty(g.carId) ? g.carId : (rival != null ? rival.carId : null));
                if (rival == null || rcar == null) continue;
                if (g.mode == "ghost")
                {
                    if (Data.raceType == RaceType.TimeAttack && rival.ghostLapSec > 0f)
                    {
                        var gh = new GameObject("Ghost_" + rival.id).AddComponent<GhostRunner>();
                        spawned.Add(gh.gameObject); gh.path = Track.path; gh.lapSeconds = rival.ghostLapSec / SettingsManager.Profile.medalMul; gh.Begin(rcar.bodyFrames, Color.white); gh.running = false; ghosts.Add(gh);
                    }
                    else { rivalTarget = rival.targetScore * SettingsManager.Profile.medalMul; pacerRival = rival; pacerCar = rcar; pacerSlot = g.slot; }   // drift events: also a live car
                    continue;
                }
                int s = Mathf.Clamp(g.slot, 0, Track.gridPos.Count - 1);
                Color rp = rival.PaintFor(rcar);
                var rc = CarFactory.Spawn(rcar, rcar.ToSpec(), Track.gridPos[s], Track.gridRot[s], rp, "Rival_" + rival.id, Track.surfaces, CarPaint.Bake(rcar, rp));
                spawned.Add(rc.gameObject);
                var ai = CarFactory.MakeRival(rc, rival, Track.path);
                ai.tandemGapMeters = Data.tandemGapMeters;
                if (rival.contactTendency >= 0.8f) ai.bullyTarget = PlayerCar;   // Kaito and his crew lean into the player
                if (rival.isBoss) BossLight = rc.gameObject.AddComponent<TougeDrift.FX.BossLightFX>();   // Shiro: one headlight, above the fog
                rc.inputLocked = true;
                rivals.Add(new RacerState { Name = rival.displayName, Id = rival.id, Car = rc, Ai = ai });
            }
            Race = gameObject.AddComponent<RaceManager>();
            Race.introDuration = autoDrive ? 0.3f : 3f; Race.countdownSeconds = autoDrive ? 1f : 3f;
            if (Data.raceType == RaceType.Tandem) SetupDuel();
            hud = new GameObject("HUDRoot").AddComponent<RaceHUD>();
            Race.Begin(Data, Track.path, player, rivals, Track.checkpoints, Score);
            hud.Init(Race, PlayerCar, Score, Detector); hud.rivalTarget = rivalTarget; hud.AddMiniMap(Track);
            var duelRival = !string.IsNullOrEmpty(Data.duelRivalId) ? db.GetRival(Data.duelRivalId) : null;   // the boss bar of the event's named rival
            if (duelRival != null) { Spirit = gameObject.AddComponent<RivalSpiritDriver>(); Spirit.Init(Race, duelRival, ghosts.Count > 0 ? ghosts[0] : null); hud.AttachSpirit(Spirit); }
            if (pacerRival != null) SpawnPacer(pacerRival, pacerCar, pacerSlot);
            Radio = gameObject.AddComponent<RadioMika>(); Radio.Init(Race, hud, PlayerCar, Score);
            Cassette = CassettePickup.Create(Race, Track, Data.id, gm.Career);
            if (Cassette != null)
            {
                spawned.Add(Cassette.gameObject);
                Cassette.Collected += (found, quote) => { Radio.Cassette(found, quote); Race.Announce("КАСЕТА ДАЙСУКЕ " + found + "/" + CassetteRules.Total, 2f); Cam.Shake(0.05f); };
            }
            if (Data.fog > 0.01f && Camera.main != null)
            {
                Fog = TougeDrift.FX.FogFX.Create(Camera.main, PlayerCar.transform, Data.fog); spawned.Add(Fog.gameObject);
                if (Spirit != null) Spirit.PhaseChanged += OnSpiritFog;
            }
            var eng = PlayerCar.gameObject.AddComponent<TougeDrift.Audio.EngineAudio>(); eng.car = PlayerCar; eng.turbo = PlayerCar.data != null && PlayerCar.data.turboLagSec > 0f;
            var mus = new GameObject("Music").AddComponent<TougeDrift.Audio.ChiptuneMusic>(); mus.SetTheme(Data.id); spawned.Add(mus.gameObject);
            Race.CountdownTick += TougeDrift.Audio.Sfx.Countdown; PlayerCar.GetComponent<TougeDrift.FX.CarFX>().OnImpact = k => { if (k > 8f) { TougeDrift.Audio.Sfx.Impact(k); Cam.Shake(Mathf.Clamp(k / 300f, 0.03f, 0.25f)); } };
            if (Track.checkpoints != null) Track.checkpoints.CheckpointPassed += i => TougeDrift.Audio.Sfx.Checkpoint();
            Race.RaceFinished += OnFinished;
            Race.StateChanged += OnState;
            pause = gameObject.AddComponent<PauseMenu>();
            var labCanvas = UIFactory_Canvas(); spawned.Add(labCanvas.gameObject);
            Lab = TougeDrift.UI.HandlingLab.Create(labCanvas.transform, PlayerCar.data != null ? PlayerCar.data.id : "car", PlayerCar.Tune, PlayerCar); spawned.Add(Lab.gameObject);
            if (Application.isEditor || Debug.isDebugBuild) gameObject.AddComponent<TougeDrift.UI.InputDebugOverlay>().session = this;
            if (!autoDrive) TougeDrift.UI.DialogueScreen.ShowOnce(StoryData.KeyFor(Data.id) + "_pre", null);   // pre-race scene if the event has one (race_05..07)
        }

        void SetupDuel()
        {
            var duel = gameObject.AddComponent<BossDuel>();
            duel.upPath = Track.path; duel.downPath = Track.ReversePath; duel.upCheckpoints = Track.checkpoints; duel.downCheckpoints = Track.reverseCheckpoints;
        }

        void OnState(RaceState s) { if (s == RaceState.Racing) foreach (var g in ghosts) g.running = true; }
        void OnConeHit(TrackCone2D cone, CarController2D car)
        {
            if (Race == null || car != PlayerCar) return;
            if (Data.raceType == RaceType.TimeAttack) Race.AddPenalty(Data.coneTimePenaltySeconds); else Race.AddCone();
            Cam.Shake(0.1f);
        }

        void OnFinished(RaceResult r)
        {
            var gm = GameManager.Instance;
            if (Spirit != null) Spirit.Finish(r);
            if (Cassette != null && Cassette.Taken)
            {
                int found = CassetteData.Found(gm.Career.Data.achievements);
                string line = "Касета Дайсуке знайдена: " + found + "/" + CassetteRules.Total + " (+" + CassetteRules.RepEach + " REP)" + (found >= CassetteRules.Total ? " - усі! Фарба «Пам'ять Дайсуке» відкрита" : "");
                r.detail = string.IsNullOrEmpty(r.detail) ? line : r.detail + "\n" + line;
            }
            gm.SubmitResult(r, Data); TougeDrift.Audio.Sfx.Finish(r.medal != Medal.None);
            PlayerCar.inputLocked = true;
            foreach (var g in ghosts) g.running = false;
            var result = gm.LastResult;
            System.Action showResults = () => { var rs = new GameObject("Results").AddComponent<ResultsScreen>(); rs.Show(result, Data); };
            string story = result.medal != Medal.None ? StoryData.KeyFor(Data.id) : null;   // scenes are keyed race_01..race_07
            if (Data.id == GameIds.Race05 && story != null)   // after the boss: the cassette scene, then the ending chosen by the debt
            {
                string ending = DebtRules.EndingScene(DebtRules.EndingFor(gm.Career.Debt));
                bool endingSeen = false;   // one ending per career, even if the duel is replayed with another debt state
                foreach (Ending e in System.Enum.GetValues(typeof(Ending))) if (gm.Career.Data.storyFlags.Contains(StoryData.Flag(DebtRules.EndingScene(e)))) endingSeen = true;
                System.Action endingThenResults = () => { if (endingSeen || !TougeDrift.UI.DialogueScreen.ShowOnce(ending, showResults)) showResults(); };
                if (!TougeDrift.UI.DialogueScreen.ShowOnce(story, endingThenResults)) endingThenResults();
                return;
            }
            if (story == null || !TougeDrift.UI.DialogueScreen.ShowOnce(story, showResults)) showResults();
        }

        void Update()
        {
            if (Race == null || PlayerCar == null) return;
            Track.UpdateVisibility(Cam.transform.position, Cam.ViewHalf, UiClock.Delta);
            float rd, rhw;   // rumble strips: light shake while running on the road edge at speed
            PlayerCar.OnKerb = Race.State == RaceState.Racing && PlayerCar.SpeedKmh > 70f && PlayerCar.Surface.kind == SurfaceKind.Road && Track.surfaces.Nearest(PlayerCar.Body.position, out rd, out rhw) && rd > rhw * 0.82f;
            if (PlayerCar.OnKerb) Cam.Shake(PlayerCar.Scraping ? 0.02f : 0.012f);
            float prog = Race.Player.TotalProgress;
            Score.zoneMul = Track.ZoneMultAt(Race.Path.loop ? Mathf.Repeat(prog, Race.Path.TotalLength) : prog);
            Score.ruleMul = Pacer != null ? Pacer.ScoreMul : 1f;
            bool racing = Race.State == RaceState.Racing;
            if (racing && PlayerCar.Surface.kind == SurfaceKind.Water)
            {
                waterTime += Time.deltaTime;
                if (waterTime > 0.35f) { waterTime = 0f; Race.Announce("ВОДА!", 1.2f); PlayerCar.RequestReset(); }
            }
            else waterTime = 0f;
            if (racing && input != null && input.ResetHoldTime >= 1f) { input.ResetHoldTime0(); PlayerCar.RequestReset(); }
            if (PlayerControls.Pause.WasPressedThisFrame() && Race.State != RaceState.Finish) pause.Toggle();
        }
    }
}
