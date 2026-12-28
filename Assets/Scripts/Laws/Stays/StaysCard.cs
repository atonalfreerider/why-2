using System.Globalization;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The card of a head: seat and name, office, since when; the chances for the dates; why, and what became of such cases;
    /// what the count does not know; and, small and grey, the word of the reading model beside it. All sentences are those of
    /// today.json.
    /// </summary>
    internal static class StaysCard
    {
        public static Card Write(TodayBook book, StaysLayer.Kin kin, StaysLayer.Seat seat)
        {
            TodayBook.Person p = seat.Who;
            TodayBook.Date[] dates = kin.Data.dates;
            int last = dates.Length - 1;
            Card card = new Card { Title = p.name, Subtitle = p.seat, Accent = kin.Tier, Whole = true };

            string such = p.such.Length >= last ? p.such[last - 1] : "";
            string office = Capital(p.office);
            // upright the card stands under the head it speaks of and is kept low: what such a seat did, which the last bar says too, waits
            // behind "more"
            bool tall = ScreenLayout.IsPortrait;
            card.Text = Paragraphs(Join((office.Length > 0 ? office + "." : ""), p.since), p.why, tall ? "" : such);

            for (int d = 1; d <= last && d - 1 < p.chance.Length; d++)
                card.Row(Capital(dates[d].name), seat.Says[d], p.chance[d - 1], kin.Tier);

            string reads = p.reader.Length >= last
                ? $"A reading model that knows the names says \u2248 {UnityEngine.Mathf.RoundToInt(100 * p.reader[last - 1]).ToString(CultureInfo.InvariantCulture)} in 100 for {(dates[last].name.StartsWith("end of", System.StringComparison.Ordinal) ? "the " : "")}{dates[last].name}."
                : "";
            // what the reader is begins with what was just said of it: that sentence is not said twice
            string is_ = book.readerIs;
            const string Said = "A reading model that knows the names";
            int stop = is_.StartsWith(Said, System.StringComparison.Ordinal) ? is_.IndexOf(". ", System.StringComparison.Ordinal) : -1;
            if (reads.Length > 0 && stop > 0) is_ = is_.Substring(stop + 2);
            card.Source = book.never + "\n\n" + Paragraphs(tall ? such : "", Join(reads, is_));
            return card;
        }

        /// <summary>One under the other, what there is of them.</summary>
        static string Paragraphs(params string[] all) => string.Join("\n\n", System.Array.FindAll(all, s => !string.IsNullOrEmpty(s)));

        static string Join(string a, string b) => a.Length == 0 ? b : b.Length == 0 ? a : a + " " + b;

        static string Capital(string s) => string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
