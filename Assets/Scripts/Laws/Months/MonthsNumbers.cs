using System;
using System.Globalization;

namespace Why.Laws
{
    /// <summary>
    /// How the numbers of "Six months" are written: a value in its own unit, as fine as it is known, a factor with its range, a day, a
    /// chance. No number is made here; a forecast is written more coarsely than a count, because it is known less well.
    /// </summary>
    public static class MonthsNumbers
    {
        static readonly CultureInfo Plain = Signed();

        /// <summary>As everywhere, but with a true minus.</summary>
        static CultureInfo Signed()
        {
            CultureInfo c = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            c.NumberFormat.NegativeSign = "\u2212";
            return c;
        }

        static readonly string[] Steps = { "thousand", "million", "billion", "trillion" };

        /// <summary>The unit a line is written in: what its numbers are divided by, and the words behind them. "2,351 thousand people" are 2.35 million.</summary>
        public static (float by, string word) Unit(MonthsBook.Line l)
        {
            string unit = l.unit;
            float by = 1;
            for (int i = 0; i + 1 < Steps.Length; i++)
            {
                if (!unit.StartsWith(Steps[i], StringComparison.Ordinal) || Math.Abs(l.now) < 1000 * by) continue;
                // only a unit that begins with the step: "trillion won" is as large as words go
                unit = Steps[i + 1] + unit.Substring(Steps[i].Length);
                by *= 1000;
            }

            return (by, unit);
        }

        /// <summary>A number with so many digits that count: 0.175, 2.35, 90.8, 2,416, 9.4 × 10 to the 26.</summary>
        public static string Digits(double v, int digits)
        {
            if (v == 0 || double.IsNaN(v)) return "0";
            double size = Math.Floor(Math.Log10(Math.Abs(v)));
            if (size >= 12)
            {
                double head = Math.Round(v / Math.Pow(10, size), Math.Max(0, digits - 1));
                return head.ToString("0.###", Plain) + " \u00D7 10<sup><size=135%>" + size.ToString("0", Plain) + "</size></sup>";
            }

            int after = digits - 1 - (int)size;
            if (after >= 0) return Math.Round(v, Math.Min(after, 12)).ToString("#,0." + new string('#', Math.Min(after, 12)), Plain);
            double step = Math.Pow(10, -after);
            return (Math.Round(v / step) * step).ToString("#,0", Plain);
        }

        /// <summary>How finely a forecast is written: as many digits as tell its lowest from its highest.</summary>
        static string Coarse(MonthsBook.Line l, float value, float by)
        {
            float low = l.eighty.Length > 1 ? l.eighty[0] : value, high = l.eighty.Length > 1 ? l.eighty[1] : value;
            if (!l.Tens)
            {
                float wide = Math.Abs(high - low) / by;
                string form = wide >= 15 ? "#,0" : wide >= 1.5f ? "#,0.0" : "#,0.00";
                return Math.Round(value / by, wide >= 15 ? 0 : wide >= 1.5f ? 1 : 2).ToString(form, Plain);
            }

            float ratio = low > 0 ? high / low : 10;
            if (ratio >= 1.4f) return Digits(value / by, 2);
            // a narrow range: its ends and its middle all end on the same place
            int after = (ratio >= 1.06f ? 2 : 3) - (int)Math.Floor(Math.Log10(Math.Max(1e-12, l.middle / by)));
            return after > 0 && after < 10 ? Math.Round(value / by, after).ToString("#,0." + new string('0', after), Plain) : Digits(value / by, ratio >= 1.06f ? 3 : 4);
        }

        /// <summary>A value with its unit behind it: "2,416 minutes", "24.7 of 100".</summary>
        static string With(string number, string unit) => number + " " + unit;

        /// <summary>Where it stands today, as counted: "2,416 minutes".</summary>
        public static string Now(MonthsBook.Line l) => With(Count(l, l.now), Unit(l).word);

        /// <summary>A value that was counted, without its unit: three digits that count, four from a thousand on and where so little changes that three would not tell.</summary>
        public static string Count(MonthsBook.Line l, float value)
        {
            float v = value / Unit(l).by;
            bool still = l.Tens && l.eighty.Length > 1 && l.eighty[0] > 0 && l.eighty[1] / l.eighty[0] < 1.06f;
            return Digits(v, still || Math.Abs(v) >= 1000 && Math.Abs(v) < 1e12f ? 4 : 3);
        }

        /// <summary>The middle of what may come, with its unit or without.</summary>
        public static string Middle(MonthsBook.Line l, bool unit = true)
        {
            (float by, string word) = Unit(l);
            string number = Coarse(l, l.middle, by);
            return unit ? With(number, word) : number;
        }

        /// <summary>The middle with as much of its unit as finds room in so many letters.</summary>
        public static string Middle(MonthsBook.Line l, int room)
        {
            string text = Middle(l), number = Middle(l, false);
            while (Letters(text) > room && text.Length > number.Length) text = Shorter(text);
            return text.Length < number.Length ? number : text;
        }

        /// <summary>Where it stands today with as much of its unit as finds room in so many letters.</summary>
        public static string Now(MonthsBook.Line l, int room)
        {
            string text = Now(l), number = Count(l, l.now);
            while (Letters(text) > room && text.Length > number.Length) text = Shorter(text);
            return text.Length < number.Length ? number : text;
        }

        /// <summary>How many letters are seen: what stands between &lt; and &gt; only says how they look.</summary>
        static int Letters(string text)
        {
            int many = 0;
            bool seen = true;
            foreach (char c in text)
            {
                if (c == '<') seen = false;
                if (seen) many++;
                if (c == '>') seen = true;
            }

            return many;
        }

        /// <summary>One word less at the end, and none of those that wait for another.</summary>
        static string Shorter(string text)
        {
            do
            {
                int last = text.LastIndexOf(' ');
                if (last < 0) return "";
                text = text.Substring(0, last);
            }
            while (text.EndsWith(" a", StringComparison.Ordinal) || text.EndsWith(" of", StringComparison.Ordinal) || text.EndsWith(" for", StringComparison.Ordinal) || text.EndsWith(" in", StringComparison.Ordinal));
            return text;
        }

        /// <summary>From where to where eight times of ten: the two numbers without their unit.</summary>
        public static (string low, string high) Range(MonthsBook.Line l)
        {
            float by = Unit(l).by;
            return l.eighty.Length < 2 ? ("", "") : (Coarse(l, l.eighty[0], by), Coarse(l, l.eighty[1], by));
        }

        /// <summary>How many times as high as today the middle is, and the ends of the range: "× 1.9", "(1.2 to 3.0)".</summary>
        public static (string middle, string range) Factor(MonthsBook.Line l)
        {
            if (l.now == 0 || l.eighty.Length < 2) return ("", "");
            float a = l.eighty[0] / l.now, m = l.middle / l.now, b = l.eighty[1] / l.now;
            // near one a tenth says nothing
            bool fine = a > 0 && b / a < 1.35f;
            return ("\u00D7 " + Times(m, fine), "(" + Times(a, fine) + " to " + Times(b, fine) + ")");
        }

        static string Times(float f, bool fine) =>
            f >= 10 ? f.ToString("0", Plain) : fine || f < 0.95f ? f.ToString("0.00", Plain) : f.ToString("0.0", Plain);

        /// <summary>A chance of a hundred, never quite none and never quite all.</summary>
        public static string Chance(float p) => p < 0.01f ? "less than 1 of 100" : p > 0.99f ? "more than 99 of 100" : Math.Round(100 * p).ToString("0", Plain) + " of 100";

        /// <summary>A year with its fraction as a day.</summary>
        public static DateTime Date(float year)
        {
            int whole = (int)Math.Floor(year);
            return new DateTime(whole, 1, 1).AddDays(Math.Max(0, Math.Round((year - (double)whole) * 365.25 - 0.5)));
        }

        public static string Day(DateTime d) => d.ToString("d MMMM yyyy", Plain);

        public static string Day(float year) => Day(Date(year));

        /// <summary>A day of the file ("2027-06-30") as it is said: "30 June 2027".</summary>
        public static string Day(string iso) => DateTime.TryParseExact(iso, "yyyy-MM-dd", Plain, DateTimeStyles.None, out DateTime d) ? Day(d) : iso;

        public static string Month(float year) => Date(year).ToString("MMMM yyyy", Plain);
    }
}
