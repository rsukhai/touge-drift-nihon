using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Story;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>
    /// Feeds the RivalSpirit bar of the event's named rival (TrackDataSO.duelRivalId) from the race, reports phase changes with the
    /// rival's line, and applies the phase effects: in sprints the rival fights back (+3% / +6% pace), against Goro the HUD goes quiet
    /// ("Silence": phase 2 hides speed and revs, phase 3 the minimap too). Player mistakes give the rival some spirit back.
    /// </summary>
    public class RivalSpiritDriver : MonoBehaviour
    {
        public RivalSpirit Spirit { get; } = new RivalSpirit();
        public RivalDataSO Rival { get; private set; }
        public string Name { get; private set; }
        public string Portrait { get; private set; }
        /// <summary>HUD quietness for Goro's "Silence" (0 normal, 1 no speed / revs, 2 also no minimap).</summary>
        public int Silence { get; private set; }
        /// <summary>phase (2, 3, 4 = broken), the rival's line.</summary>
        public event System.Action<int, string> PhaseChanged;

        RaceManager race; RacerState rivalRacer; GhostRunner ghost; CarController2D player;
        float rate, lastGap; bool silenceMode;

        public void Init(RaceManager rm, RivalDataSO rival, GhostRunner ghostRunner)
        {
            race = rm; Rival = rival; ghost = ghostRunner; player = rm.Player.Car;
            var lines = RivalLines.For(rival.id);
            Name = lines != null ? lines.name : rival.displayName.ToUpperInvariant(); Portrait = lines != null ? lines.portrait : "";
            foreach (var r in rm.Racers) if (r.Id == rival.id) rivalRacer = r;
            var t = rm.Track;
            silenceMode = t.raceType == RaceType.TimeAttack;
            float expected = t.raceType == RaceType.TimeAttack ? rm.LapsToDrive * Mathf.Max(30f, rival.ghostLapSec)
                           : t.raceType == RaceType.Tandem ? 2f * (t.suddenDeathMeters / 0.35f) / 20f
                           : t.timeLimitSeconds > 0f ? 0.5f * t.timeLimitSeconds : 120f;
            rate = RivalSpirit.RateFor(expected);
            player.Crashed += OnCrash; player.ResetRequested += OnReset;
            if (rm.Score != null) rm.Score.ChainLost += OnChainLost;
        }

        void OnDestroy()
        {
            if (player != null) { player.Crashed -= OnCrash; player.ResetRequested -= OnReset; }
            if (race != null && race.Score != null) race.Score.ChainLost -= OnChainLost;
        }

        bool Live { get { return race != null && race.State == RaceState.Racing && !Spirit.Broken; } }
        void OnCrash(CarController2D c, Collision2D col) { if (!Live) return; float k = CarController2D.NormalSpeedKmh(col); if (k >= DamageRules.TouchKmh) Spirit.Mistake(DamageRules.IsHeavy(k) ? 0.1f : 0.05f); }
        void OnReset(CarController2D c) { if (Live) Spirit.Mistake(0.1f); }
        void OnChainLost() { if (Live) Spirit.Mistake(0.05f); }

        void Update()
        {
            if (!Live) return;
            float dt = Time.deltaTime; int ph = 0; var t = race.Track;
            switch (t.raceType)
            {
                case RaceType.DriftScore:
                    if (race.Score != null) ph = Spirit.SetDrained(RivalSpirit.DriftDrained(race.Score.TotalScore, Rival.targetScore * TougeDrift.Settings.SettingsManager.Profile.medalMul), dt);
                    break;
                case RaceType.Sprint:
                    if (rivalRacer != null) ph = Gap(race.Player.TotalProgress - rivalRacer.TotalProgress, dt);   // path progress is in metres
                    break;
                case RaceType.TimeAttack:
                    if (ghost != null && ghost.running) ph = Gap(race.Player.TotalProgress - ghost.Distance, dt);
                    break;
                case RaceType.Tandem:
                    var d = race.Duel;
                    if (d != null && d.CurrentRun != null && (d.Current == BossDuel.Phase.RunA || d.Current == BossDuel.Phase.RunB || d.Current == BossDuel.Phase.SuddenDeath))
                    {
                        int lead = d.CurrentRun.LeaderScore(), chase = d.CurrentRun.ChaserScore();
                        ph = Spirit.Push(RivalSpirit.TandemAdvantage(d.PlayerLeads ? lead : chase, d.PlayerLeads ? chase : lead), rate, dt);
                    }
                    break;
            }
            if (ph > 0) Raise(ph);
        }

        /// <summary>Race / ghost gap (m, player ahead +): drains over time, an overtake takes 8% at once, being overtaken gives 4% back.</summary>
        int Gap(float gap, float dt)
        {
            int ph = Spirit.Push(RivalSpirit.GapAdvantage(gap), rate, dt);
            if (lastGap < -3f && gap > 3f) ph = Mathf.Max(ph, Spirit.Jolt(0.08f));
            else if (lastGap > 3f && gap < -3f) Spirit.Jolt(-0.04f);
            if (Mathf.Abs(gap) > 3f) lastGap = gap;
            return ph;
        }

        void Raise(int phase)
        {
            if (rivalRacer != null && rivalRacer.Ai != null && race.Track.raceType == RaceType.Sprint)
                rivalRacer.Ai.externalSpeedScale = phase == 2 ? 1.03f : phase == 3 ? 1.06f : 1f;   // the rival fights back, then gives up
            if (silenceMode) Silence = phase == 2 ? 1 : phase == 3 ? 2 : 0;
            if (PhaseChanged != null) PhaseChanged(phase, RivalLines.Line(Rival.id, phase));
        }

        /// <summary>Called by RaceSession before the results: a beaten rival is broken; adds the spirit line to the result text.</summary>
        public void Finish(RaceResult r)
        {
            if (r.rivalBeaten) { int ph = Spirit.Break(); if (ph > 0) Raise(ph); }
            r.spiritBroken = Spirit.Broken && r.finished;
            Silence = 0;
            string line = "Дух суперника (" + Name + "): " + (Spirit.Broken ? "ЗЛАМАНО" : "лишилось " + Mathf.RoundToInt(Spirit.Value * 100f) + "%");
            r.detail = string.IsNullOrEmpty(r.detail) ? line : r.detail + "\n" + line;
        }
    }
}
