using System;
using System.Globalization;
using System.Text.RegularExpressions;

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

        const string Minutes = "minutes", Dollars = "dollars";

        /// <summary>
        /// The unit a line is written in: what its numbers are divided by, and the words behind them. "2,351 thousand people" are 2.35 million,
        /// 2,416 minutes are 40 hours, and what costs less than a dollar is said in cents.
        /// </summary>
        public static (float by, string word) Unit(MonthsBook.Line l)
        {
            string unit = l.unit;
            if (unit == Minutes && l.now >= 120) return (60, "hours");
            if (Cheap(l)) return (0.01f, "cents" + unit.Substring(Dollars.Length));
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

        static bool Cheap(MonthsBook.Line l) => l.now > 0 && l.now < 1 && (l.unit == Dollars || l.unit.StartsWith(Dollars + " ", StringComparison.Ordinal));

        /// <summary>A number that lies just between two is rounded up from its own digits, though the machine keeps it a hair lower: 45.55 is 45.6, here as on the page of results.</summary>
        static double Own(double v) => v * (1 + 3e-7);

        /// <summary>A number with so many digits that count: 0.175, 2.35, 90.8, 2,416, 9.4 × 10 to the 26.</summary>
        public static string Digits(double v, int digits)
        {
            if (v == 0 || double.IsNaN(v)) return "0";
            v = Own(v);
            double size = Math.Floor(Math.Log10(Math.Abs(v)));
            // a hair under the next ten it is written as that
            if (Math.Round(Math.Abs(v) / Math.Pow(10, size), Math.Max(0, Math.Min(digits - 1, 12))) >= 10) size++;
            if (size >= 12)
            {
                double head = Math.Round(v / Math.Pow(10, size), Math.Max(0, digits - 1));
                return head.ToString("0.###", Plain) + " \u00D7 " + Ten(size.ToString("0", Plain));
            }

            int after = digits - 1 - (int)size;
            if (after >= 0) return Math.Round(v, Math.Min(after, 12)).ToString("#,0." + new string('#', Math.Min(after, 12)), Plain);
            double step = Math.Pow(10, -after);
            return (Math.Round(v / step) * step).ToString("#,0", Plain);
        }

        /// <summary>Ten to a power, its power raised.</summary>
        static string Ten(string power) => "10<sup><size=135%>" + power + "</size></sup>";

        /// <summary>The words of a question as they are shown: powers of ten raised, for the file writes 10^27, and a name with its number, ARC-AGI-3, never on two lines.</summary>
        public static string Raised(string text)
        {
            if (text.IndexOf("10^", StringComparison.Ordinal) >= 0) text = Regex.Replace(text, @"10\^(\d+)", m => Ten(m.Groups[1].Value));
            return text.IndexOf('-') < 0 ? text : Regex.Replace(text, @"\b[A-Z][\w-]*-\d+\b", "<nobr>$0</nobr>");
        }

        /// <summary>
        /// How finely a forecast is written: as many digits as tell its lowest from its highest. An end that is where the line stands today is
        /// written as that is, or a record would seem to fall; and nobody forecasts all of a hundred.
        /// </summary>
        static string Coarse(MonthsBook.Line l, float value, float by)
        {
            if (value == l.now) return Count(l, value);
            string text = Rounded(l, value, by);
            return l.scale == "share" && text.StartsWith("100", StringComparison.Ordinal) ? "nearly 100" : text;
        }

        static string Rounded(MonthsBook.Line l, float value, float by)
        {
            float low = l.eighty.Length > 1 ? l.eighty[0] : value, high = l.eighty.Length > 1 ? l.eighty[1] : value;
            if (!l.Tens)
            {
                float wide = Math.Abs(high - low) / by;
                string form = wide >= 15 ? "#,0" : wide >= 1.5f ? "#,0.0" : "#,0.00";
                return Math.Round(Own(value / by), wide >= 15 ? 0 : wide >= 1.5f ? 1 : 2).ToString(form, Plain);
            }

            float ratio = low > 0 ? high / low : 10;
            if (ratio >= 1.4f) return Digits(value / by, 2);
            // a narrow range: its ends and its middle all end on the same place
            int after = (ratio >= 1.06f ? 2 : 3) - (int)Math.Floor(Math.Log10(Math.Max(1e-12, l.middle / by)));
            return after > 0 && after < 10 ? Math.Round(Own(value / by), after).ToString("#,0." + new string('0', after), Plain) : Digits(value / by, ratio >= 1.06f ? 3 : 4);
        }

        /// <summary>A value with its unit behind it: "40.3 hours", "24.7 of 100", "82, where February 2020 was 100".</summary>
        static string With(string number, string unit) => unit.Length == 0 || unit[0] == ',' ? number + unit : number + " " + unit;

        /// <summary>Where it stands today, as counted: "40.3 hours".</summary>
        public static string Now(MonthsBook.Line l) => With(Count(l, l.now), Unit(l).word);

        /// <summary>The same with the word: "40.3 hours now", "82 now, where February 2020 was 100".</summary>
        public static string Today(MonthsBook.Line l)
        {
            string word = Unit(l).word;
            return word.Length > 0 && word[0] == ',' ? Count(l, l.now) + " now" + word : Now(l) + " now";
        }

        /// <summary>The unit alone, as it stands over a scale; where the numbers of the scale carry a part of it themselves (<see cref="Told"/>) only the rest.</summary>
        public static string Over(MonthsBook.Line l) => l.unit == Minutes ? "" : (Cheap(l) ? l.unit.Substring(Dollars.Length) : Unit(l).word).TrimStart(',', ' ');

        /// <summary>A value of the past or of the scale, without its unit, for that stands beside it. Times and small sums change theirs on the way: "7.1 minutes", "40.3 hours"; "3.2 dollars", "17.5 cents".</summary>
        public static string Told(MonthsBook.Line l, float value)
        {
            if (l.unit == Minutes) return value < 59.95f ? Several(Digits(value, 2), Minutes) : Several(Digits(value / 60, 3), "hours");
            if (Cheap(l)) return value < 0.9995f ? Several(Digits(value * 100, 3), "cents") : Several(Digits(value, 3), Dollars);
            return Count(l, value);
        }

        static string Several(string number, string unit) => number + " " + (number == "1" ? unit.Substring(0, unit.Length - 1) : unit);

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

        /// <summary>The middle with its unit where that finds room in so many letters, else the number alone: half a unit is another unit.</summary>
        public static string Middle(MonthsBook.Line l, int room)
        {
            string text = Middle(l);
            return Letters(text) > room ? Middle(l, false) : text;
        }

        /// <summary>How many letters are seen: what stands between &lt; and &gt; only says how they look.</summary>
        public static int Letters(string text)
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
            // near one a tenth says nothing, and the names stand in the order of their middles: one must see it
            bool fine = a > 0 && b / a < 1.35f;
            return ("\u00D7 " + Times(m, fine || m < 1.095f), "(" + Times(a, fine) + " to " + Times(b, fine) + ")");
        }

        /// <summary>
        /// How many times as much it is as a year before, "\u00D7 1.09 in a year": the last count by what stood a year earlier, between two
        /// counts on its own scale. Null where no count is that old.
        /// </summary>
        public static string Yearly(MonthsBook.Line l)
        {
            float[][] p = l.points;
            if (p.Length < 2) return null;
            float then = p[p.Length - 1][0] - 1;
            // the file rounds its years to a thousandth: two counts a year apart may miss one by a hair
            if (p[0][0] > then + 0.004f) return null;
            float before = MonthsBook.At(l, Math.Max(then, p[0][0]));
            if (!(before > 0)) return null;
            float f = p[p.Length - 1][1] / before;
            return "\u00D7 " + Times(f, f < 1.35f) + " in a year";
        }

        static string Times(float f, bool fine) =>
            f >= 10 ? f.ToString("0", Plain) : fine || f < 0.95f ? f.ToString("0.00", Plain) : f.ToString("0.0", Plain);

        /// <summary>A chance of a hundred, never quite none and never quite all. It is rounded as the pages of the forecast round it: 0.485 is 48 there and here.</summary>
        public static string Chance(float p) => p < 0.01f ? "less than 1 of 100" : p > 0.99f ? "more than 99 of 100" : Math.Round(100 * Math.Round(p, 4)).ToString("0", Plain) + " of 100";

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

        /// <summary>When a date is, within a sentence: its day, or what was said of the time where nobody has named one: "about 24 February".</summary>
        public static string When(MonthsBook.Date d) => d.when.Length > 0 ? d.when : DayAlone(d.day);

        /// <summary>The same at the head of a line: "About 24 February".</summary>
        public static string WhenFirst(MonthsBook.Date d)
        {
            string when = When(d);
            return char.ToUpperInvariant(when[0]) + when.Substring(1);
        }

        /// <summary>And with its year, as it stands on its card.</summary>
        public static string WhenFull(MonthsBook.Date d) => WhenFirst(d) + d.At.ToString(" yyyy", Plain);

        /// <summary>The same without its year: "30 June".</summary>
        public static string DayAlone(string iso)
        {
            string day = Day(iso);
            return day.Substring(0, Math.Max(0, day.LastIndexOf(' ')));
        }

        public static string Month(float year) => Date(year).ToString("MMMM yyyy", Plain);
    }
}
