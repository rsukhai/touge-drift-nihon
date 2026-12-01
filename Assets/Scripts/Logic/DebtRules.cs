using System;

namespace TougeDrift.Core
{
    /// <summary>The garage's debt to Nakamura (saved in SaveData.debt).</summary>
    [Serializable]
    public class DebtState
    {
        public int nights;   // races driven since the prologue (each race = one night)
        public int paid;     // yen paid so far
        public int missed;   // week ends with an installment due and not enough money
    }

    public enum DebtOutcome { None, Paid, Missed }
    public enum Ending { Legacy, Scene, SoldSign }

    /// <summary>
    /// Debt as a mechanic (story: 8 weeks to save Tachibana Tofu & Motors). 60 000 yen, 8 weekly installments of 7 500; a week = 4 races.
    /// At each week end the installment is paid automatically if the money is there, else it is a missed week (no game over).
    /// Paying early in the garage is allowed. After the 8th week nothing is due any more. The ending after beating Shiro:
    /// all paid = Legacy; 3+ missed weeks = SoldSign; otherwise the scene chips in = Scene.
    /// </summary>
    public static class DebtRules
    {
        public const int Total = 60000, Installment = 7500, NightsPerWeek = 4, Weeks = 8, SoldAfterMissed = 3;

        public static int Remaining(DebtState s) { return Math.Max(0, Total - (s != null ? s.paid : 0)); }
        /// <summary>Current week, 1..8 (9 = the deadline has passed).</summary>
        public static int Week(DebtState s) { return Math.Min(Weeks + 1, s.nights / NightsPerWeek + 1); }
        public static bool Open(DebtState s) { return Remaining(s) > 0 && s.nights < NightsPerWeek * Weeks; }
        /// <summary>Races left until the next installment (0 when nothing is due any more).</summary>
        public static int NightsToPayment(DebtState s) { return Open(s) ? NightsPerWeek - s.nights % NightsPerWeek : 0; }
        public static int Due(DebtState s) { return Math.Min(Installment, Remaining(s)); }

        /// <summary>Called once per race: advances the night; at a week end pays the installment from money or counts a missed week.</summary>
        public static DebtOutcome AfterRace(DebtState s, ref int money, out int amount)
        {
            amount = 0;
            if (s == null) return DebtOutcome.None;
            bool wasOpen = Open(s);
            s.nights++;
            if (!wasOpen || s.nights % NightsPerWeek != 0) return DebtOutcome.None;
            amount = Due(s);
            if (money >= amount) { money -= amount; s.paid += amount; return DebtOutcome.Paid; }
            s.missed++; return DebtOutcome.Missed;
        }

        /// <summary>Pays one installment early (garage). Returns the amount paid, 0 if nothing is owed or the money is short.</summary>
        public static int PayEarly(DebtState s, ref int money)
        {
            int due = Due(s);
            if (due <= 0 || money < due) return 0;
            money -= due; s.paid += due; return due;
        }

        public static Ending EndingFor(DebtState s)
        {
            if (Remaining(s) == 0) return Ending.Legacy;
            return s.missed >= SoldAfterMissed ? Ending.SoldSign : Ending.Scene;
        }

        public static string EndingScene(Ending e) { return e == Ending.Legacy ? "ending_legacy" : e == Ending.SoldSign ? "ending_sold" : "ending_scene"; }
    }
}
