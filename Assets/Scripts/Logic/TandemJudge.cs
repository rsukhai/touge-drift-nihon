using System;

namespace TougeDrift.Core
{
    /// <summary>
    /// race_05 tandem judging (docs/01_design/tracks/race_05_boss.md): every run gives each driver 0-100.
    /// Leader: drift quality 50 + line consistency 25 + gap keeping 15 + style 10.
    /// Chaser: proximity 40 + angle sync 35 + trajectory match 15 + error-free 10.
    /// Penalties: wall -8, contact -10 (chaser) / -5 (leader), spin -15, too far (&gt;20 m for 3 s) -10, reset -10.
    /// Pure logic (no UnityEngine); the runtime sampler is TougeDrift.Race.BossDuel.
    /// </summary>
    public static class TandemJudge
    {
        public const float WallPenalty = 8f, ContactChaserPenalty = 10f, ContactLeaderPenalty = 5f;
        public const float SpinPenalty = 15f, FarPenalty = 10f, ResetPenalty = 10f;
        public const float FarGapM = 20f, FarSeconds = 3f;

        // ---- per-sample factors, all 0..1 ----

        /// <summary>Drift angle/speed quality: 0 below 10 deg, 1 from 30 to 55 deg, falling to 0.4 at 85+ deg; scaled by speed (full at 90 km/h).</summary>
        public static float DriftQuality(float angleDeg, float speedKmh)
        {
            float a = Math.Abs(angleDeg);
            float qa;
            if (a < 10f) qa = 0f;
            else if (a < 30f) qa = (a - 10f) / 20f;
            else if (a <= 55f) qa = 1f;
            else if (a < 85f) qa = 1f - 0.6f * (a - 55f) / 30f;
            else qa = 0.4f;
            return qa * Clamp01(speedKmh / 90f);
        }

        /// <summary>Line consistency: 1 on the ideal line, 0 at 3.5 m away.</summary>
        public static float LineScore(float deviationM) { return Clamp01(1f - Math.Abs(deviationM) / 3.5f); }

        /// <summary>Leader gap keeping: 1 inside 3..10 m, linear falloff to 0 at 1 m and at 20 m.</summary>
        public static float GapKeeping(float gapM)
        {
            float g = Math.Abs(gapM);
            if (g >= 3f && g <= 10f) return 1f;
            if (g < 3f) return Clamp01((g - 1f) / 2f);
            return Clamp01(1f - (g - 10f) / 10f);
        }

        /// <summary>Chaser proximity: full inside 5 m, linear to 0 at 25 m.</summary>
        public static float Proximity(float gapM)
        {
            float g = Math.Abs(gapM);
            return g <= 5f ? 1f : Clamp01(1f - (g - 5f) / 20f);
        }

        /// <summary>Angle sync: full when the angles differ by up to 10 deg, 0 from 40 deg.</summary>
        public static float Sync(float leaderAngleDeg, float chaserAngleDeg)
        {
            float d = Math.Abs(leaderAngleDeg - chaserAngleDeg);
            return d <= 10f ? 1f : Clamp01(1f - (d - 10f) / 30f);
        }

        /// <summary>Trajectory match: lateral offsets (m) of both cars at the same path position; 0 at 4 m apart.</summary>
        public static float Match(float leaderLateralM, float chaserLateralM)
        {
            return Clamp01(1f - Math.Abs(leaderLateralM - chaserLateralM) / 4f);
        }

        // ---- accumulated run ----

        /// <summary>Time-weighted accumulators for one run (one instance per run, both roles are measured).</summary>
        public sealed class Run
        {
            public float cornerTime, driftQ;          // leader drift quality over corner time
            public float moveTime, line, gap;         // leader line + gap keeping over moving time
            public float prox;                        // chaser proximity over moving time
            public float syncTime, sync;              // chaser sync over time when anyone slides
            public float match;                       // chaser trajectory match over moving time
            public int leaderLinks;
            public int leaderWalls, chaserWalls, leaderContacts, chaserContacts, leaderSpins, chaserSpins;
            public int farEvents, leaderResets, chaserResets;
            float farTimer; bool farLatched;
            float lastSlipSign; float lastSlipTime = -99f; float clock;

            /// <summary>One sample. gap = metres between the cars along the road (leader ahead = positive).</summary>
            public void Sample(float dt, float gapM, float leaderAngle, float chaserAngle, float leaderSpeedKmh,
                float chaserSpeedKmh, float leaderDevM, float leaderLateralM, float chaserLateralM, bool inCorner)
            {
                clock += dt;
                if (leaderSpeedKmh < 15f && chaserSpeedKmh < 15f) return;       // standing on the grid
                moveTime += dt;
                if (inCorner) { cornerTime += dt; driftQ += DriftQuality(leaderAngle, leaderSpeedKmh) * dt; }
                line += LineScore(leaderDevM) * dt;
                gap += GapKeeping(gapM) * dt;
                prox += Proximity(gapM) * dt;
                match += Match(leaderLateralM, chaserLateralM) * dt;
                if (Math.Abs(leaderAngle) >= 12f || Math.Abs(chaserAngle) >= 12f)
                { syncTime += dt; sync += Sync(leaderAngle, chaserAngle) * dt; }

                // style: a link = slide direction flips (both sides >= 15 deg) within 1.5 s
                if (Math.Abs(leaderAngle) >= 15f)
                {
                    float s = leaderAngle > 0f ? 1f : -1f;
                    if (lastSlipSign != 0f && s != lastSlipSign && clock - lastSlipTime <= 1.5f) leaderLinks++;
                    lastSlipSign = s; lastSlipTime = clock;
                }
                // "too far" event: more than 20 m for 3 s (re-arms once the gap is below 15 m)
                float g = Math.Abs(gapM);
                if (g > FarGapM) { farTimer += dt; if (farTimer >= FarSeconds && !farLatched) { farEvents++; farLatched = true; } }
                else { farTimer = 0f; if (g < 15f) farLatched = false; }
            }

            float Avg(float v, float t) { return t > 0.01f ? v / t : 0f; }
            public float DriftAvg => Avg(driftQ, cornerTime);
            public float LineAvg => Avg(line, moveTime);
            public float GapAvg => Avg(gap, moveTime);
            public float ProxAvg => Avg(prox, moveTime);
            public float SyncAvg => Avg(sync, syncTime);
            public float MatchAvg => Avg(match, moveTime);
            public float Style => 10f * Clamp01(leaderLinks / 10f);

            public float LeaderPenalty => leaderWalls * WallPenalty + leaderContacts * ContactLeaderPenalty + leaderSpins * SpinPenalty + leaderResets * ResetPenalty;
            public float ChaserPenalty => chaserWalls * WallPenalty + chaserContacts * ContactChaserPenalty + chaserSpins * SpinPenalty
                                          + farEvents * FarPenalty + chaserResets * ResetPenalty;

            public int LeaderScore()
            {
                float s = 50f * DriftAvg + 25f * LineAvg + 15f * GapAvg + Style - LeaderPenalty;
                return Round(s);
            }

            public int ChaserScore()
            {
                int errors = chaserWalls + chaserContacts + chaserSpins;
                float s = 40f * ProxAvg + 35f * SyncAvg + 15f * MatchAvg + 10f * (1f - Clamp01(errors / 3f)) - ChaserPenalty;
                return Round(s);
            }
        }

        // ---- Shiro: benchmark model (design reference: chaser about 82, leader about 84) ----

        /// <summary>The boss rarely makes mistakes: his errors cost at most this much per run (a leader that brakes hard in front of him must not zero him).</summary>
        public const float ShiroMaxPenalty = 25f;

        /// <summary>Boss as chaser: benchmark 82 scaled by how close he actually stayed; own errors are subtracted (capped).</summary>
        public static int ShiroChaser(Run run)
        {
            float s = 82f * (0.55f + 0.45f * run.ProxAvg) - Math.Min(ShiroMaxPenalty, run.ChaserPenalty);   // Shiro is the chaser: his own errors are the chaser ones
            return Round(s);
        }

        /// <summary>Boss as leader: benchmark 84 scaled by his gap keeping; own errors are subtracted.</summary>
        public static int ShiroLeader(Run run)
        {
            float s = 84f * (0.7f + 0.3f * run.GapAvg) - Math.Min(ShiroMaxPenalty, run.LeaderPenalty);
            return Round(s);
        }

        // ---- outcome ----

        /// <summary>diff = playerTotal - shiroTotal (totals are the sum of two runs, 0..200).</summary>
        public static BossOutcome Outcome(int playerTotal, int shiroTotal)
        {
            return MedalEvaluator.ByBossDiff(playerTotal - shiroTotal);
        }

        /// <summary>Medal for the final boss outcome (Sudden Death win gives Bronze through ResolveSuddenDeath).</summary>
        public static Medal FinalMedal(int playerTotal, int shiroTotal, float sdPlayer, float sdShiro, bool sdPlayed)
        {
            var o = Outcome(playerTotal, shiroTotal);
            if (o == BossOutcome.SuddenDeath && sdPlayed) o = MedalEvaluator.ResolveSuddenDeath(sdPlayer, sdShiro);
            return MedalEvaluator.ToMedal(o);
        }

        static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        static int Round(float v) { return (int)Math.Max(0f, Math.Min(100f, (float)Math.Round(v))); }
    }
}
