using System;

namespace TougeDrift.Core
{
    /// <summary>
    /// Rules of the "live" rivals of the drift events (PacerRival): Kenji drives the touge ahead of the player and a drift near him scores
    /// x1.2; Aiko laps the docks and sets a rule per round. Slip angle sign as CarController2D.SlipAngleDeg: negative = a left-hand drift
    /// (the nose points left of the travel direction).
    /// </summary>
    public static class PacerRules
    {
        public const float LeadGapMeters = 25f, NearMeters = 15f, NearBonus = 1.2f;

        /// <summary>Speed scale of a leader that shows the way: behind the player it catches up, ahead it keeps ~targetGap (waits down to 0.55, pushes up to 1.06).</summary>
        public static float LeadScale(float aheadM, float targetGapM)
        {
            if (aheadM < 0f) return 1.12f;
            return Math.Max(0.55f, Math.Min(1.06f, 1f - 0.03f * (aheadM - targetGapM)));
        }

        /// <summary>Kenji: drifting within 15 m of him scores x1.2.</summary>
        public static float ProximityMul(float distM, bool drifting) { return drifting && distM <= NearMeters ? NearBonus : 1f; }

        /// <summary>Aiko's rule for a round: 1 free; 2 left drifts only (right x0.5); 3 angle window 30-50 deg x1.4, outside x0.8.</summary>
        public static float AikoMul(int round, float slipDeg, bool drifting)
        {
            if (!drifting) return 1f;
            if (round == 2) return slipDeg < 0f ? 1f : 0.5f;
            if (round == 3) { float a = Math.Abs(slipDeg); return a >= 30f && a <= 50f ? 1.4f : 0.8f; }
            return 1f;
        }

        public static string AikoRule(int round)
        {
            return round == 2 ? "ЛИШЕ ЛІВІ ЗАНОСИ (ПРАВІ ×0.5)" : round == 3 ? "КУТ 30-50° ×1.4 (ІНШИЙ ×0.8)" : "ВІЛЬНИЙ РАУНД";
        }

        /// <summary>What Aiko says when a round starts.</summary>
        public static string AikoLine(int round)
        {
            return round == 2 ? "АЙКО: Раунд 2. Лише ліві заноси, праві рахую наполовину."
                 : round == 3 ? "АЙКО: Раунд 3. Кут 30-50 градусів. Точність, а не дим."
                 : "АЙКО: Раунд 1 вільний. Покажи базу.";
        }
    }
}
