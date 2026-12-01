using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Drift;
using TougeDrift.Story;
using TougeDrift.UI;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>
    /// Mika on Haruka FM during a race: a short line in the HUD radio box (portrait + "HARUKA FM") at the start, after a big banked
    /// drift (1500+), a heavy hit, an overtake / being overtaken (races with rivals), the final stretch and a found cassette (then
    /// Daisuke's own line). At most one line per 8 s, except the cassette.
    /// </summary>
    public class RadioMika : MonoBehaviour
    {
        public const float Cooldown = 8f, BigDrift = 1500f;
        public string LastLine { get; private set; } = "";
        public int Lines { get; private set; }

        RaceManager race; RaceHUD hud; CarController2D player; DriftScoreSystem score; float cool; int lastPos; bool finalSaid; int lastPick = -1;

        public void Init(RaceManager rm, RaceHUD h, CarController2D p, DriftScoreSystem sc)
        {
            race = rm; hud = h; player = p; score = sc;
            rm.StateChanged += OnState; if (sc != null) sc.ChainBanked += OnBanked; p.Crashed += OnCrash;
        }

        void OnDestroy()
        {
            if (race != null) race.StateChanged -= OnState; if (score != null) score.ChainBanked -= OnBanked; if (player != null) player.Crashed -= OnCrash;
        }

        void OnState(RaceState s) { if (s == RaceState.Racing) { lastPos = race.PlayerPosition; Say(RadioLines.Start, true); } }
        void OnBanked(float points) { if (points >= BigDrift && race.State == RaceState.Racing) Say(RadioLines.BigDrift); }
        void OnCrash(CarController2D c, Collision2D col) { if (race.State == RaceState.Racing && CarController2D.NormalSpeedKmh(col) >= DamageRules.HeavyKmh) Say(RadioLines.Crash); }

        /// <summary>A cassette was found: Mika, then Daisuke's line (both shown, bypassing the cooldown).</summary>
        public void Cassette(int found, string quote)
        {
            if (hud == null) return;
            string head = "КАСЕТА " + found + "/" + CassetteRules.Total;
            hud.Radio("ДАЙСУКЕ (" + head + ")", "", quote, 6f);
            LastLine = quote; Lines++; cool = Cooldown;
        }

        void Update()
        {
            if (race == null || race.State != RaceState.Racing) return;
            cool -= Time.deltaTime;
            if (race.RacerCount > 1 && race.Track != null && race.Track.raceType == RaceType.Sprint)
            {
                int pos = race.PlayerPosition;
                if (pos < lastPos) Say(RadioLines.Overtake); else if (pos > lastPos) Say(RadioLines.FallBack);
                lastPos = pos;
            }
            if (!finalSaid && race.Path != null && !race.Path.loop && race.Player.TotalProgress >= 0.9f * race.Path.TotalLength * race.LapsToDrive)
            { finalSaid = true; Say(RadioLines.Final, true); }
        }

        public void Say(string[] pool, bool force = false)
        {
            if (hud == null || pool == null || pool.Length == 0 || (!force && cool > 0f)) return;
            int i = Random.Range(0, pool.Length); if (pool.Length > 1 && i == lastPick) i = (i + 1) % pool.Length; lastPick = i;
            hud.Radio("HARUKA FM", "mika", pool[i], 3.5f);
            LastLine = pool[i]; Lines++; cool = Cooldown;
        }
    }
}
