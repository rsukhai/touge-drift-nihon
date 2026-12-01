using System.Text;
using UnityEngine;
using TougeDrift.AI;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Tracks;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>
    /// race_05 tandem duel on Mt. Haruka: Run A up (player leads), Run B down (Shiro leads), each driver gets 0-100
    /// per run from TandemJudge; diff = player - shiro decides Loss / Sudden Death / Bronze / Silver / Gold.
    /// Sudden Death = 1.2 km on the last section of the way down, player leads, a tie goes to Shiro.
    /// Put one in the scene (the generator does), assign the paths; RaceManager/TrackLoader drive it.
    /// </summary>
    public partial class BossDuel : MonoBehaviour
    {
        public enum Phase { Idle, RunA, BetweenAB, RunB, BetweenSD, SuddenDeath, Done }

        [Header("Scene wiring (set by the generator)")]
        public WaypointPath2D upPath;
        public WaypointPath2D downPath;
        public CheckpointSystem upCheckpoints, downCheckpoints;
        [Tooltip("Sudden Death stretch on the down path (metres from its start).")]
        public float suddenDeathFrom = -1f, suddenDeathTo = -1f;

        [Header("Rules")]
        public float rollingGapMeters = 8f;     // chaser starts this far behind the leader
        public float betweenSeconds = 3.5f;     // result banner before the next run
        public float countdownSeconds = 3f;
        public float endMargin = 12f;           // a run ends when the leader is this close to the path end
        [Tooltip("Tests: end every run after this many metres (0 = full length).")]
        public float runLengthLimit;
        [Tooltip("Tests: force a draw after run B so Sudden Death is played.")]
        public bool testForceDraw;

        public Phase Current { get; private set; } = Phase.Idle;
        public int PlayerTotal { get; private set; }
        public int ShiroTotal { get; private set; }
        public int SuddenDeathPlayer { get; private set; }
        public int SuddenDeathShiro { get; private set; }
        public int[] PlayerRunScores { get; } = new int[2];
        public int[] ShiroRunScores { get; } = new int[2];
        public bool PlayerLeads { get; private set; }
        public TandemJudge.Run CurrentRun => run;
        public float RunProgress => runStart >= 0f ? Mathf.Max(0f, leaderProg - runStart) : 0f;

        /// <summary>Short name of the tandem rival for banners and results ("Сіро «Привид Харуки»" -> "Сіро", "Юна «Сова»" -> "Юна").</summary>
        string RivalName { get { return shiro != null && !string.IsNullOrEmpty(shiro.Name) ? shiro.Name.Split(' ')[0] : "суперник"; } }

        RaceManager race;
        RacerState player, shiro;
        WaypointPath2D path;
        TandemJudge.Run run;
        float timer, runTime, runStart = -1f, runEnd, leaderProg, chaserProg;
        int hintP = -1, hintS = -1;
        bool counting; int lastCount = -1;
        float playerSpinCool, shiroSpinCool;
        bool sdPlayed;

        public void Attach(RaceManager rm)
        {
            race = rm;
            DuelSensor.Duel = this;
        }

        /// <summary>Called by RaceManager when the first countdown ends.</summary>
        public void BeginRun(int index)
        {
            if (race == null) return;
            player = race.Player;
            shiro = race.Racers.Count > 1 ? race.Racers[1] : null;
            if (shiro == null) { Debug.LogError("BossDuel: no Shiro racer in the scene"); return; }
            if (suddenDeathFrom < 0f) { suddenDeathTo = downPath.TotalLength - endMargin; suddenDeathFrom = Mathf.Max(0f, suddenDeathTo - race.Track.suddenDeathMeters); }
            foreach (var r in race.Racers) if (r.Car.GetComponent<DuelSensor>() == null) r.Car.gameObject.AddComponent<DuelSensor>().Racer = r;
            player.Car.ResetRequested -= OnPlayerReset;
            player.Car.ResetRequested += OnPlayerReset;
            StartRun(Phase.RunA, false);
        }

        void OnDestroy()
        {
            if (player != null && player.Car != null) player.Car.ResetRequested -= OnPlayerReset;
            if (DuelSensor.Duel == this) DuelSensor.Duel = null;
        }

        // ---------------- run setup ----------------

        void StartRun(Phase phase, bool withCountdown)
        {
            Current = phase;
            bool sd = phase == Phase.SuddenDeath;
            bool down = phase != Phase.RunA;
            path = down ? downPath : upPath;
            PlayerLeads = phase != Phase.RunB;
            runStart = sd ? suddenDeathFrom : 0f;
            runEnd = sd ? suddenDeathTo : path.TotalLength - endMargin;
            if (runLengthLimit > 0f) runEnd = Mathf.Min(runEnd, runStart + runLengthLimit);
            run = new TandemJudge.Run();
            runTime = 0f; hintP = hintS = -1; playerSpinCool = shiroSpinCool = 0f;

            race.SetRacingLine(path);
            var ai = shiro.Ai;
            ai.path = path;
            ai.tandem = TandemRole.Off;                       // the duel holds Shiro's gap itself (ControlShiro) instead of RivalPacing.Tandem
            ai.tandemGapMeters = race.Track.tandemGapMeters;
            ai.externalSpeedScale = 1f;

            float leadD = runStart + rollingGapMeters + 4f, chaseD = runStart + 4f;
            Place(player.Car, path, PlayerLeads ? leadD : chaseD);
            Place(shiro.Car, path, PlayerLeads ? chaseD : leadD);
            race.SetCheckpoints(down ? downCheckpoints : upCheckpoints);   // after placing: respawn point = the grid
            foreach (var r in race.Racers) r.Refresh(path);

            string title = phase == Phase.RunA ? "ЗАЇЗД A - ВГОРУ: ти лідер" : phase == Phase.RunB ? "ЗАЇЗД B - ВНИЗ: " + RivalName + " лідер" : "РАПТОВА СМЕРТЬ: ти лідер";
            race.Announce(title, 2.5f);
            if (withCountdown) { race.LockAll(true); counting = true; timer = 0f; lastCount = -1; }
            else { race.LockAll(false); counting = false; }
        }

        static void Place(CarController2D car, WaypointPath2D p, float dist)
        {
            Vector2 a = p.PointAt(dist), b = p.PointAt(dist + 5f);
            Vector2 dir = b - a;
            car.Teleport(a, WaypointPath2D.AngleOf(dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.up));
        }

        // ---------------- per-frame ----------------

        public void Tick(float dt)
        {
            if (race == null || player == null || shiro == null) return;
            switch (Current)
            {
                case Phase.BetweenAB: if (BetweenDone(dt)) StartRun(Phase.RunB, true); break;
                case Phase.BetweenSD: if (BetweenDone(dt)) StartRun(Phase.SuddenDeath, true); break;
                case Phase.RunA:
                case Phase.RunB:
                case Phase.SuddenDeath:
                    if (counting) { RunCountdown(dt); break; }
                    Sample(dt);
                    break;
            }
        }

        bool BetweenDone(float dt) { timer += dt; return timer >= betweenSeconds; }

        void RunCountdown(float dt)
        {
            timer += dt;
            int v = Mathf.CeilToInt(countdownSeconds - timer);
            if (v != lastCount && v > 0) { lastCount = v; race.Announce(v.ToString(), 0.9f); }
            if (timer >= countdownSeconds) { counting = false; race.LockAll(false); race.Announce("СТАРТ!", 0.8f); }
        }

        void Sample(float dt)
        {
            runTime += dt;
            CarController2D lead = PlayerLeads ? player.Car : shiro.Car, chase = PlayerLeads ? shiro.Car : player.Car;
            float pP = path.Progress(player.Car.Body.position, ref hintP);
            float pS = path.Progress(shiro.Car.Body.position, ref hintS);
            leaderProg = PlayerLeads ? pP : pS; chaserProg = PlayerLeads ? pS : pP;
            float gap = leaderProg - chaserProg;
            float latL = Lateral(path, lead.Body.position, leaderProg), latC = Lateral(path, chase.Body.position, chaserProg);
            bool corner = path.CurvatureAt(leaderProg) >= 1f / 70f;
            run.Sample(dt, gap, lead.SlipAngleDeg, chase.SlipAngleDeg, lead.ScoreSpeedKmh, chase.ScoreSpeedKmh,
                Mathf.Abs(latL), latL, latC, corner);
            DetectSpin(dt);
            ControlShiro(gap);

            race.ModeInfo = BuildInfo(gap);
            bool done = leaderProg >= runEnd || runTime > path.TotalLength / 4f + 40f;
            if (done) FinishRun();
        }

        static float Lateral(WaypointPath2D p, Vector2 pos, float prog)
        {
            Vector2 a = p.PointAt(prog), t = p.Tangent(prog + 1.5f);
            Vector2 right = new Vector2(t.y, -t.x);
            return Vector2.Dot(pos - a, right);
        }

        void DetectSpin(float dt)
        {
            playerSpinCool -= dt; shiroSpinCool -= dt;
            if (playerSpinCool <= 0f && Mathf.Abs(player.Car.SlipAngleDeg) > 100f && player.Car.ScoreSpeedKmh > 20f)
            { playerSpinCool = 4f; AddSpin(true); }
            if (shiroSpinCool <= 0f && Mathf.Abs(shiro.Car.SlipAngleDeg) > 100f && shiro.Car.ScoreSpeedKmh > 20f)
            { shiroSpinCool = 4f; AddSpin(false); }
        }

        /// <summary>
        /// Keeps Shiro at the design gap: as the chaser he backs off when he is closer than the target (no rear-ending the leader)
        /// and closes up when he is behind; as the leader he waits for a player who falls back and eases away from one on his bumper.
        /// </summary>
        void ControlShiro(float gap)
        {
            float f;
            if (PlayerLeads)
            {
                // Shiro chases with a speed dependent headway (never ~5 m at 100 km/h: the leader brakes harder than he does)
                float target = Mathf.Max(race.Track.tandemGapMeters, 3f + 0.3f * shiro.Car.SpeedMps);
                float tooClose = target * 0.7f;
                f = gap < tooClose ? 0.4f : gap < target ? Mathf.Lerp(0.4f, 1f, (gap - tooClose) / (target - tooClose)) : Mathf.Min(1.1f, 1f + 0.05f * (gap - target));
            }
            else                                               // Shiro leads: wait for a player who falls back, ease away from one on his bumper
                f = Mathf.Clamp(1f - 0.045f * (gap - Mathf.Max(6.5f, race.Track.tandemGapMeters)), 0.55f, 1.04f);
            shiro.Ai.externalSpeedScale = f;
        }

        string BuildInfo(float gap)
        {
            string title = Current == Phase.RunA ? "ЗАЇЗД A (вгору)" : Current == Phase.RunB ? "ЗАЇЗД B (вниз)" : "РАПТОВА СМЕРТЬ";
            int pNow = PlayerLeads ? run.LeaderScore() : run.ChaserScore();
            return title + (PlayerLeads ? "  ти лідер" : "  ти переслідуєш") + "  відстань " + Mathf.RoundToInt(Mathf.Abs(gap)) + " м   заїзд " + pNow
                   + "   сума " + PlayerTotal + " : " + ShiroTotal;
        }

        // ---------------- events from the sensors ----------------

        internal void OnWall(RacerState who)
        {
            if (!IsRunning) return;
            bool leader = (who == player) == PlayerLeads;
            if (leader) run.leaderWalls++; else run.chaserWalls++;
        }

        internal void OnContact()
        {
            if (!IsRunning) return;
            run.leaderContacts++; run.chaserContacts++;
        }

        void AddSpin(bool isPlayer)
        {
            bool leader = isPlayer == PlayerLeads;
            if (leader) run.leaderSpins++; else run.chaserSpins++;
        }

        void OnPlayerReset(CarController2D car)
        {
            if (!IsRunning) return;
            if (PlayerLeads) run.leaderResets++; else run.chaserResets++;   // design: a reset costs 10 points
            race.Announce("СКИДАННЯ  -10", 1.2f);
        }

        bool IsRunning => run != null && !counting && (Current == Phase.RunA || Current == Phase.RunB || Current == Phase.SuddenDeath);
    }

}
