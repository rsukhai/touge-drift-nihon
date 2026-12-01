using System;

namespace TougeDrift.Core
{
    /// <summary>One difficulty level (docs/01_design/gdd/difficulty.md). Normal is the identity: every multiplier 1, every add 0.</summary>
    public struct DifficultyProfile
    {
        public float aiSkillMul, aiAggressionMul, rubberBandMul;   // rivals
        public float assistAdd; public bool tcs;                   // player aids (easy: TCS 0.5)
        public float medalMul;                                     // score targets x, time targets / (also the rivals' targets and Goro's ghost)
        public float payoutMul, repMul;                            // career rewards
    }

    /// <summary>Easy «Новачок» / Normal «Гонщик» / Hard «Легенда»; the level lives in GameSettings.difficulty (default Normal).</summary>
    public static class Difficulty
    {
        public const int Easy = 0, Normal = 1, Hard = 2;
        public static readonly string[] Names = { "НОВАЧОК", "ГОНЩИК", "ЛЕГЕНДА" };

        public static DifficultyProfile For(int level)
        {
            switch (level)
            {
                case Easy: return new DifficultyProfile { aiSkillMul = 0.85f, aiAggressionMul = 0.80f, rubberBandMul = 1.30f, assistAdd = 0.20f, tcs = true, medalMul = 0.80f, payoutMul = 0.80f, repMul = 1.00f };
                case Hard: return new DifficultyProfile { aiSkillMul = 1.10f, aiAggressionMul = 1.15f, rubberBandMul = 0.60f, assistAdd = -0.10f, tcs = false, medalMul = 1.20f, payoutMul = 1.25f, repMul = 1.20f };
                default: return new DifficultyProfile { aiSkillMul = 1f, aiAggressionMul = 1f, rubberBandMul = 1f, assistAdd = 0f, tcs = false, medalMul = 1f, payoutMul = 1f, repMul = 1f };
            }
        }

        /// <summary>Rival skill after the multiplier, clamped to [0.1, 1].</summary>
        public static float Skill(float skill, DifficultyProfile p) { return Math.Max(0.1f, Math.Min(1f, skill * p.aiSkillMul)); }
        public static float Aggression(float aggression, DifficultyProfile p) { return Math.Max(0f, Math.Min(1f, aggression * p.aiAggressionMul)); }
        /// <summary>Rubber-band strength; a boss never gives way more than normal and keeps at least half of it.</summary>
        public static float RubberBand(DifficultyProfile p, bool boss) { return boss ? Math.Max(0.5f, Math.Min(1f, p.rubberBandMul)) : p.rubberBandMul; }

        /// <summary>Medal thresholds: score / round sums x medalMul, times / medalMul; positions and the tandem difference unchanged.</summary>
        public static float[] Thresholds(float[] t, bool time, DifficultyProfile p)
        {
            if (t == null) return null;
            var r = new float[t.Length];
            for (int i = 0; i < t.Length; i++) r[i] = time ? MedalEvaluator.ScaleTimeThreshold(t[i], p.medalMul) : MedalEvaluator.ScaleScoreThreshold(t[i], p.medalMul);
            return r;
        }

        public static int Payout(int yen, DifficultyProfile p) { return (int)Math.Round(yen * p.payoutMul, MidpointRounding.AwayFromZero); }
        public static int Rep(int rep, DifficultyProfile p) { return (int)Math.Round(rep * p.repMul, MidpointRounding.AwayFromZero); }
    }
}
