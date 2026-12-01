using NUnit.Framework;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Settings;
using TougeDrift.Story;
using TougeDrift.UI;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Nakamura's debt: a week = 4 races, 7 500 per week end (paid or missed), 8 weeks, early payments, three endings.</summary>
    public class DebtTests
    {
        [Test]
        public void WeekEndPaysTheInstallmentOrCountsAMissedWeek()
        {
            var s = new DebtState(); int money = 10000;
            for (int i = 0; i < 3; i++) Assert.AreEqual(DebtOutcome.None, DebtRules.AfterRace(s, ref money, out _));
            Assert.AreEqual(1, DebtRules.NightsToPayment(s));
            Assert.AreEqual(DebtOutcome.Paid, DebtRules.AfterRace(s, ref money, out int paid));
            Assert.AreEqual(7500, paid); Assert.AreEqual(2500, money); Assert.AreEqual(52500, DebtRules.Remaining(s)); Assert.AreEqual(2, DebtRules.Week(s));
            for (int i = 0; i < 3; i++) DebtRules.AfterRace(s, ref money, out _);
            Assert.AreEqual(DebtOutcome.Missed, DebtRules.AfterRace(s, ref money, out int due), "2 500 is not enough");
            Assert.AreEqual(7500, due); Assert.AreEqual(1, s.missed); Assert.AreEqual(2500, money, "nothing taken"); Assert.AreEqual(52500, DebtRules.Remaining(s));
        }

        [Test]
        public void EightWeeksThenNothingIsDue()
        {
            var s = new DebtState(); int money = 1000000;
            for (int i = 0; i < 32; i++) DebtRules.AfterRace(s, ref money, out _);
            Assert.AreEqual(0, DebtRules.Remaining(s)); Assert.AreEqual(60000, s.paid); Assert.IsFalse(DebtRules.Open(s));
            Assert.AreEqual(DebtOutcome.None, DebtRules.AfterRace(s, ref money, out _), "after the deadline");
            var late = new DebtState(); int poor = 0;
            for (int i = 0; i < 40; i++) DebtRules.AfterRace(late, ref poor, out _);
            Assert.AreEqual(8, late.missed, "at most 8 week ends"); Assert.AreEqual(9, DebtRules.Week(late), "past the deadline");
        }

        [Test]
        public void EarlyPaymentsAndTheLastSmallerInstallment()
        {
            var s = new DebtState { paid = 55000 }; int money = 100;
            Assert.AreEqual(0, DebtRules.PayEarly(s, ref money), "not enough money");
            money = 9000; Assert.AreEqual(5000, DebtRules.PayEarly(s, ref money), "only the 5 000 left");
            Assert.AreEqual(4000, money); Assert.AreEqual(0, DebtRules.Remaining(s)); Assert.AreEqual(0, DebtRules.PayEarly(s, ref money), "nothing owed");
        }

        [Test]
        public void EndingFollowsTheDebt()
        {
            Assert.AreEqual(Ending.Legacy, DebtRules.EndingFor(new DebtState { paid = 60000, missed = 4 }), "all paid wins even after missed weeks");
            Assert.AreEqual(Ending.Scene, DebtRules.EndingFor(new DebtState { paid = 30000, missed = 2 }));
            Assert.AreEqual(Ending.SoldSign, DebtRules.EndingFor(new DebtState { paid = 30000, missed = 3 }));
            foreach (var e in new[] { Ending.Legacy, Ending.Scene, Ending.SoldSign })
            {
                var scene = StoryData.Get(DebtRules.EndingScene(e)); Assert.IsNotNull(scene, e.ToString());
                foreach (var l in scene.lines) if (!string.IsNullOrEmpty(l.portrait)) Assert.IsNotNull(UIAssets.Sprite("portrait_" + l.portrait + "_48"), l.portrait);
            }
            bool savedLine = false; foreach (var l in StoryData.Get("race_05").lines) if (l.text.Contains("врятовано")) savedLine = true;
            Assert.IsFalse(savedLine, "the boss scene no longer decides the garage's fate");
            bool terms = false; foreach (var l in StoryData.Get("prologue").lines) if (l.text.Contains("7 500")) terms = true;
            Assert.IsTrue(terms, "the prologue states the terms");
        }

        [Test]
        public void CareerPaysAtTheWeekEndAndSavesIt()
        {
            var db = GameDatabase.Load(); var save = new SaveSystem("test_save_debt.json"); save.Delete();
            int diff = SettingsManager.Current.difficulty; SettingsManager.Current.difficulty = Difficulty.Normal;
            try
            {
                var career = new CareerProgress(db, save); var t = db.GetTrack(GameIds.Race01);
                for (int i = 0; i < 4; i++) career.RecordResult(new RaceResult { trackId = t.id, raceType = t.raceType, finished = true, driftScore = 6000, medal = Medal.Bronze }, t);
                Assert.AreEqual(DebtOutcome.Paid, career.LastDebt, "4th race = week end");
                Assert.AreEqual(5000 + 3 * 1500 - 7500, career.Money, "bronze, three 30% repeats, minus the installment");
                var again = new CareerProgress(db, save);
                Assert.AreEqual(7500, again.Debt.paid, "saved"); Assert.AreEqual(4, again.Debt.nights);
                again.Data.money = 8000; Assert.AreEqual(7500, again.PayDebtEarly()); Assert.AreEqual(500, again.Money);
            }
            finally { SettingsManager.Current.difficulty = diff; save.Delete(); }
        }
    }
}
