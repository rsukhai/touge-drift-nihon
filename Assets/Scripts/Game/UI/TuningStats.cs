using System.Globalization;
using System.Text;
using TougeDrift.Core;

namespace TougeDrift.UI
{
    /// <summary>
    /// Text of the stats column on the tuning screen: one row per tuned value, "now" or "now→preview" when a part is highlighted.
    /// Percentages are relative to the stock car. Pure formatting, no Unity objects (EditMode-testable).
    /// </summary>
    public static class TuningStats
    {
        public const int RowCount = 15;

        delegate string Fmt(VehicleSpec stock, VehicleSpec s);

        static readonly string[] Labels =
        {
            "ПОТУЖНІСТЬ", "МАСА", "ЗЧЕП. П/З", "ГАЛЬМА", "ПЕРЕДАЧІ", "ПРИТИСК", "ДИФЕРЕНЦІАЛ", "ТУРБО-ЛАГ",
            "ЖОРСТКІСТЬ", "КЛІРЕНС", "КУТ КЕРМА", "МАКС. КУТ", "УТРИМ. ЗАНОСУ", "РИЗИК ЗРИВУ", "БЕЗДОРІЖЖЯ"
        };

        static readonly Fmt[] Values =
        {
            (b, s) => Pct(s.torqueMul / b.torqueMul),
            (b, s) => Int(s.massKg) + " КГ",
            (b, s) => Pct(s.gripFront / b.gripFront) + "/" + Pct(s.gripRear / b.gripRear),
            (b, s) => Pct(s.brakeMps2 / b.brakeMps2),
            (b, s) => Pct(s.finalDrive / b.finalDrive),
            (b, s) => Pct(s.downforce),
            (b, s) => Int(s.diffLock * 100f) + "%",
            (b, s) => s.turboShare > 0f ? s.turboLagSec.ToString("0.00", CultureInfo.InvariantCulture) + " С" : "АТМО",
            (b, s) => Pct(s.springK),
            (b, s) => Int(s.rideHeightMm) + " ММ",
            (b, s) => Int(s.steerMaxLowDeg) + "°",
            (b, s) => Int(s.maxDriftAngleDeg) + "°",
            (b, s) => Int(s.driftSustain * 100f) + "%",
            (b, s) => Int(s.snapRisk * 100f) + "%",
            (b, s) => Pct(s.roughGrip),
        };

        static string Int(float v) { return ((int)System.Math.Round(v, System.MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture); }

        /// <summary>Multiplier as a signed percent: 1.06 -> "+6%", 1 -> "0%", 0.975 -> "-3%" (rounded half away from zero).</summary>
        public static string Pct(float mul)
        {
            double d = System.Math.Round(((double)mul - 1.0) * 100.0, 3);   // 0.975f is -2.49999..: snap float noise first, then round half away from zero
            int p = (int)System.Math.Round(d, System.MidpointRounding.AwayFromZero);
            return (p > 0 ? "+" : "") + p.ToString(CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>Row labels, newline-separated.</summary>
        public static string LabelText() { return string.Join("\n", Labels); }

        /// <summary>Row values, newline-separated. preview == null: only the current value.</summary>
        public static string ValueText(VehicleSpec stock, VehicleSpec now, VehicleSpec preview)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < Values.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                string a = Values[i](stock, now);
                sb.Append(a);
                if (preview != null) { string b = Values[i](stock, preview); if (b != a) sb.Append('→').Append(b); }
            }
            return sb.ToString();
        }

        /// <summary>Number of rows whose text changes with the preview.</summary>
        public static int ChangedRows(VehicleSpec stock, VehicleSpec now, VehicleSpec preview)
        {
            int n = 0;
            for (int i = 0; i < Values.Length; i++) if (Values[i](stock, now) != Values[i](stock, preview)) n++;
            return n;
        }
    }
}
