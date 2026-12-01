using System;

namespace TougeDrift.Core
{
    /// <summary>
    /// Daisuke's cassettes: one per event, lying on the risky line — the OUTSIDE edge of the tightest corner between 25% and 90% of
    /// the course, at 75% of the half width (you get it with a wide drift, not on the racing line). +5 REP each; all 7 open a trophy colour.
    /// </summary>
    public static class CassetteRules
    {
        public const int Total = 7, RepEach = 5;
        public const float PickupRadiusM = 2.4f, EdgeShare = 0.75f, FromFrac = 0.25f, ToFrac = 0.9f;

        /// <summary>Signed curvature (1/m, + = left turn) around sample i from the tangent change over +-span samples.</summary>
        public static float Curvature(float[] s, float[] tx, float[] ty, int i, int span = 5)
        {
            int n = s.Length, a = Math.Max(0, i - span), b = Math.Min(n - 1, i + span);
            float ds = s[b] - s[a]; if (ds <= 0f) return 0f;
            float cross = Math.Max(-1f, Math.Min(1f, tx[a] * ty[b] - ty[a] * tx[b]));
            return (float)Math.Asin(cross) / ds;
        }

        /// <summary>Index of the tightest corner in [from, to] of the length; side = -1 right / +1 left of the travel, the outside of that corner.</summary>
        public static int ChooseSpot(float[] s, float[] tx, float[] ty, out float side, float fromFrac = FromFrac, float toFrac = ToFrac)
        {
            int n = s.Length, best = n / 2; float bestK = 0f, len = n > 0 ? s[n - 1] : 0f;
            for (int i = 0; i < n; i++)
            {
                if (s[i] < len * fromFrac || s[i] > len * toFrac) continue;
                float k = Curvature(s, tx, ty, i);
                if (Math.Abs(k) > Math.Abs(bestK)) { bestK = k; best = i; }
            }
            side = bestK > 0f ? -1f : 1f;   // left turn -> outside is on the right
            return best;
        }
    }
}
