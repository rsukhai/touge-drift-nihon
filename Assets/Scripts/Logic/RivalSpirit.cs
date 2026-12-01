using System;

namespace TougeDrift.Core
{
    /// <summary>
    /// "Rival spirit" — a boss bar for racing: 1 = full fight left, 0 = broken. The player's good driving drains it, mistakes
    /// give some of it back for a while. Phases (1 above 2/3, 2 above 1/3, 3 below) only ever advance, like boss phases.
    /// The medal rules do not use it: it is feedback and the trigger for the rival's phase lines and effects.
    /// Modes feed it through the static helpers: drift events by score vs the rival's target, races by the gap over time,
    /// tandems by the judge's running score difference.
    /// </summary>
    public class RivalSpirit
    {
        public const float Phase2At = 2f / 3f, Phase3At = 1f / 3f, MistakeCap = 0.3f, MistakeDecayPerSec = 0.04f;

        float drained;      // permanent part taken by the player (0..1)
        float mistakes;     // temporary refill from the player's mistakes, decays
        public float Value { get { return Clamp01(1f - drained + mistakes); } }
        public int Phase { get; private set; } = 1;
        public bool Broken { get { return drained >= 1f - 1e-4f; } }

        /// <summary>Drift modes: the drained part follows the score directly (score / target, never decreasing).</summary>
        public int SetDrained(float d, float dt) { drained = Math.Max(drained, Clamp01(d)); return Tick(dt); }

        /// <summary>Gap / tandem modes: drains at ratePerSec x advantage (advantage -1..1; negative = the rival leads and gets back half as fast).</summary>
        public int Push(float advantage, float ratePerSec, float dt)
        {
            float a = Math.Max(-1f, Math.Min(1f, advantage));
            drained = Clamp01(drained + (a > 0f ? a : 0.5f * a) * ratePerSec * dt);
            return Tick(dt);
        }

        /// <summary>One-off change in spirit units: amount &gt; 0 drains (an overtake), &lt; 0 gives back (being overtaken).</summary>
        public int Jolt(float amount) { drained = Clamp01(drained + amount); return Tick(0f); }

        /// <summary>A player mistake (wall, lost chain, reset): the rival gets this much back, fading at 4% a second.</summary>
        public void Mistake(float amount) { mistakes = Math.Min(MistakeCap, mistakes + amount); }

        /// <summary>The player won the duel outright (finished ahead / beat the target / won the tandem).</summary>
        public int Break() { drained = 1f; mistakes = 0f; return Tick(0f); }

        /// <summary>Returns the new phase when it advanced this step, else 0.</summary>
        int Tick(float dt)
        {
            mistakes = Math.Max(0f, mistakes - MistakeDecayPerSec * dt);
            float v = Value; int p = v > Phase2At ? 1 : v > Phase3At ? 2 : 3;
            if (Broken) p = 4;
            if (p <= Phase) return 0;
            Phase = p; return p;
        }

        // ---- per-mode inputs ----
        /// <summary>DriftScore / DriftTrial: share of the rival's target score already reached.</summary>
        public static float DriftDrained(float score, float rivalTarget) { return rivalTarget > 0f ? Clamp01(score / rivalTarget) : 0f; }
        /// <summary>Sprint / time attack: gap in metres (player ahead +) as advantage; 60 m ahead = full drain rate.</summary>
        public static float GapAdvantage(float gapMeters) { return Math.Max(-1f, Math.Min(1f, gapMeters / 60f)); }
        /// <summary>Tandem: judge points (0-100 per run) of player and rival; 10 points ahead = full drain rate.</summary>
        public static float TandemAdvantage(float playerPoints, float rivalPoints) { return Math.Max(-1f, Math.Min(1f, (playerPoints - rivalPoints) / 10f)); }
        /// <summary>Drain rate so that a full advantage breaks the rival in about 45% of the expected event time (at least 25 s).</summary>
        public static float RateFor(float expectedSeconds) { return 1f / Math.Max(25f, 0.45f * expectedSeconds); }

        static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
