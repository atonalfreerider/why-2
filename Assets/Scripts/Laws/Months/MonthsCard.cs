using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// What stands on the card of a line or of a question of "Six months", under its name: where it stands and what may come, or the chance,
    /// with a rail in the manner of "What we said" (<see cref="SaidRail"/>); what hangs on what; and behind "more" the small print. Made once,
    /// laid out for the one that is shown.
    /// </summary>
    internal sealed class MonthsCard : CardSheet
    {
        const int Grains = 40;
        const float RailHigh = 34, Large = 20, Usual = 15.5f, Small = 14;

        MonthsBook book;
        MonthsLayer.Road road;
        MonthsLayer.Plate plate;
        MonthsLayer.Due due;

        /// <summary>The small print is asked for.</summary>
        bool more;

        /// <summary>On a phone the picture needs the room: there the card has two sides, and "more" turns it over instead of making it longer.</summary>
        bool Turned => more && ScreenLayout.IsPortrait;

        /// <summary>The one white line over the stones.</summary>
        Image line;

        public Card Line(MonthsBook of, MonthsLayer.Road r)
        {
            if (r != road) more = false;
            (book, road, plate, due) = (of, r, null, null);
            return new Card { Title = r.Data.name, Subtitle = r.Data.group + (of.trial ? " \u00B7 trial numbers" : ""), Text = Turned ? "" : r.Data.say, Accent = Ink(r.Tier), Whole = true, Part = this };
        }

        public Card Question(MonthsBook of, MonthsLayer.Plate p)
        {
            if (p != plate) more = false;
            (book, road, plate, due) = (of, null, p, null);
            return new Card { Title = MonthsNumbers.Raised(p.Data.text), Subtitle = p.Data.group + (of.trial ? " \u00B7 trial numbers" : ""), Accent = Ink(p.Tier), Whole = true, Part = this };
        }

        public Card Date(MonthsBook of, MonthsLayer.Due d)
        {
            if (d != due) more = false;
            (book, road, plate, due) = (of, null, null, d);
            return new Card { Title = d.Data.name, Subtitle = "Dates" + (of.trial ? " \u00B7 trial numbers" : ""), Accent = Ink(d.Tier), Whole = true, Part = this };
        }

        /// <summary>The colour of what a thing is made of, as it can be read on the dark; money is grey.</summary>
        static Color Ink(int tier) => tier == ClockMesh.White ? new Color(0.74f, 0.77f, 0.83f) : SaidRail.Ink(tier);

        // ------------------------------------------------------------------ its pieces

        /// <summary>The one upright white line over a rail: where it stands now, or what all voices say together.</summary>
        void Stroke(float x, float mid)
        {
            line.gameObject.SetActive(true);
            HudKit.PlaceTopLeft(line.rectTransform, x - 1, mid - 15, new Vector2(2, 30));
        }

        static readonly Color RailColor = new Color(0.62f, 0.64f, 0.70f, 0.35f);

        // ------------------------------------------------------------------ laid out

        public override float Build(RectTransform card, float x, float y, float width)
        {
            Begin(card, "Six months");
            if (line == null) line = SaidRail.Block(box, "Line", Color.white);
            line.gameObject.SetActive(false);
            float high = road != null ? road.Data.counted ? OfCounted(width) : OfLine(width) : plate != null ? OfQuestion(width) : due != null ? OfDate(width) : 0;
            HudKit.PlaceTopLeft(box, x, y, new Vector2(width, high));
            return high;
        }

        float OfLine(float width)
        {
            MonthsBook.Line l = road.Data;
            float h = 0;
            if (!Turned)
            {
                (string low, string high) = MonthsNumbers.Range(l);
                h = Put(MonthsNumbers.Today(l), Large, FrontierUi.Bright, h, width) + 3;
                h = Put(MonthsNumbers.Middle(l, false) + " by " + MonthsNumbers.DayAlone(book.until), Large, FrontierUi.Bright, h, width) + 5;
                h = Put("Eight times of ten between " + low + " and " + high + ".", Usual, FrontierUi.Plain, h, width) + 12;
                h = Rail(l, low, high, h, width) + 14;
                if (ScreenLayout.IsPortrait) return More("more \u203A", h);
            }

            string step = Step(l);
            if (book.laws.TryGetValue(l.law, out string law)) h = Put(law, Usual, FrontierUi.Plain, h, width) + (step.Length > 0 ? 4 : 12);
            if (step.Length > 0) h = Put(step, Usual, FrontierUi.Plain, h, width) + 12;
            if (l.beside.Length > 0) h = Put("Others: " + l.beside, Usual, FrontierUi.Quiet, h, width) + 12;
            int asks = 0;
            foreach (string id in l.asks)
            {
                MonthsLayer.Plate p = MonthsLayer.Now.PlateOf(id);
                if (p == null || asks++ >= 3) continue;
                h = Link("<color=#FFFFFF>" + MonthsNumbers.Chance(p.Data.said) + "</color>  " + MonthsNumbers.Raised(p.Data.text) + " \u203A", Usual, FrontierUi.Plain, h, width, () => MonthsLayer.Now.Lead(p.Pick)) + 9;
            }

            h = SetFor(l.id, h, width);
            if (!more) return More("more \u203A", h);
            h = Put(l.full, Small, FrontierUi.Quiet, h + 2, width) + 6;
            h = Put("Last counted on " + MonthsNumbers.Day(l.of) + ".", Small, FrontierUi.Quiet, h, width) + 6;
            h = Source(l.source, l.url, h, width) + 4;
            return More(Less, h);
        }

        /// <summary>A line that is only counted: where it stands, how many times as much that is as a year before, and where it was read.</summary>
        float OfCounted(float width)
        {
            MonthsBook.Line l = road.Data;
            float h = Put(MonthsNumbers.Now(l), Large, FrontierUi.Bright, 0, width) + 3;
            string yearly = MonthsNumbers.Yearly(l);
            if (yearly != null) h = Put(yearly, Large, FrontierUi.Bright, h, width) + 3;
            h = Put("Only counted: nothing was foretold here.", Usual, FrontierUi.Plain, h + 4, width) + 10;
            h = SetFor(l.id, h, width);
            h = Put("Last counted on " + MonthsNumbers.Day(l.of) + ".", Small, FrontierUi.Quiet, h, width) + 6;
            return Source(l.source, l.url, h, width);
        }

        /// <summary>The dates that are set for a line or a question, the next first, at most two.</summary>
        float SetFor(string id, float h, float width)
        {
            foreach (MonthsBook.Date d in book.SetFor(id, 2))
            {
                MonthsLayer.Due of = MonthsLayer.Now.DueOf(d.id);
                if (of == null) continue;
                h = Link("Set for it: <color=#FFFFFF>" + MonthsNumbers.When(d) + ", " + d.name + "</color> \u203A", Usual, FrontierUi.Plain, h, width, () => MonthsLayer.Now.Lead(of.Pick)) + 9;
            }

            return h;
        }

        /// <summary>A day that is set: the day in full and how sure it is, what it is, what of ours hangs on it, where it was read, and the dates on both sides.</summary>
        float OfDate(float width)
        {
            MonthsBook.Date d = due.Data;
            // on a wide screen the arrows stand at the top, where they stay from card to card; upright the card grows upward and they stay at its foot
            float h = 0;
            if (!ScreenLayout.IsPortrait) h = Arrows(StaysAt(width - 24), width) + 8;
            h = Put(MonthsNumbers.WhenFull(d), Large, FrontierUi.Bright, h, width) + 3;
            if (book.sure.TryGetValue(d.sure, out string sure)) h = Put(sure, Usual, FrontierUi.Quiet, h, width) + 10;
            h = Put(d.say, Usual, FrontierUi.Plain, h, width) + (d.say.Length > 0 ? 12 : 0);
            MonthsLayer.Plate asked = MonthsLayer.Now.PlateOf(d.hangs);
            MonthsLayer.Road line = MonthsLayer.Now.RoadOf(d.hangs);
            if (asked != null || line != null) h = Put("What hangs on it", Small, FrontierUi.Quiet, h, width) + 4;
            if (asked != null)
                h = Link("<color=#FFFFFF>" + MonthsNumbers.Chance(asked.Data.said) + "</color>  " + MonthsNumbers.Raised(asked.Data.text) + " \u203A", Usual, FrontierUi.Plain, h, width, () => MonthsLayer.Now.Lead(asked.Pick)) + 12;
            else if (line != null)
            {
                MonthsBook.Line l = line.Data;
                string what = l.counted ? MonthsNumbers.Now(l) : MonthsNumbers.Today(l) + ", " + MonthsNumbers.Middle(l, false) + " by " + MonthsNumbers.DayAlone(book.until);
                h = Link("<color=#FFFFFF>" + l.name + "</color>: " + what + " \u203A", Usual, FrontierUi.Plain, h, width, () => MonthsLayer.Now.Lead(line.Pick)) + 12;
            }

            h = Source(d.source, d.url, h, width);
            return ScreenLayout.IsPortrait ? Arrows(h + 14, width) : h;
        }

        /// <summary>How far down in its sheet the arrows stand: as low as under a name of two lines, whatever the name takes.</summary>
        float StaysAt(float wide)
        {
            TextMeshProUGUI probe = Text("Ag", 22, Color.clear);
            float line = HudKit.Measure(probe, "Ag").y;
            probe.text = due.Data.name;
            float name = HudKit.Measure(probe, due.Data.name, wide).y;
            probe.gameObject.SetActive(false);
            return name < 1.5f * line ? line : 0;
        }

        /// <summary>The date before and the date after.</summary>
        float Arrows(float h, float width)
        {
            MonthsBook.Date d = due.Data;
            MonthsLayer.Due before = MonthsLayer.Now.Beside(due, -1), after = MonthsLayer.Now.Beside(due, 1);
            float foot = h;
            // of one day with this one it says so, or both would say the same
            string own = MonthsNumbers.When(d);
            string Says(MonthsLayer.Due to) => MonthsNumbers.When(to.Data) is string when && when != own ? when : d.when.Length > 0 ? "same time" : "same day";
            if (before != due) foot = Link("\u2039 " + Says(before), Usual, FrontierUi.Plain, h, 0.5f * width - 6, () => MonthsLayer.Now.Lead(before.Pick));
            if (after != due) foot = Mathf.Max(foot, Link(Says(after) + " \u203A", Usual, FrontierUi.Plain, h, width, () => MonthsLayer.Now.Lead(after.Pick), 0.5f * width + 6));
            return foot;
        }

        /// <summary>What became of a step as large as its law makes it, and the other number that goes with that.</summary>
        static string Step(MonthsBook.Line l) =>
            l.whole.HasValue ? "That alone gives " + MonthsNumbers.Told(l, l.whole.Value) + ". Of steps as large as this about half came before, so half is said" + (l.Ceiling ? "; in tests like this one nearly all came, so it may be more." : ".")
            : l.halved.HasValue ? "Of steps a little larger than this about half came before; that would be " + MonthsNumbers.Told(l, l.halved.Value) + "." : "";

        float OfQuestion(float width)
        {
            MonthsBook.Ask a = plate.Data;
            float h = Turned ? 0 : Voices(a, width);
            bool tells = !ScreenLayout.IsPortrait || more;
            if (tells)
            {
                if (a.by.Length > 0) h = Put("Answered by " + MonthsNumbers.Day(a.by) + ".", Usual, FrontierUi.Plain, h, width) + 3;
                if (a.settles.Length > 0) h = Put("Who tells: " + a.settles + Stop(a.settles), Usual, FrontierUi.Plain, h, width);
                h += 10;
            }

            MonthsLayer.Road of = a.from != null ? MonthsLayer.Now.RoadOf(a.from) : null;
            string other = a.whole.HasValue ? "Half of that line's step is counted in; with the whole of it " + MonthsNumbers.Chance(a.whole.Value) + "."
                : a.halved.HasValue ? "With half of that line's step " + MonthsNumbers.Chance(a.halved.Value) + "." : "";
            if (of != null) h = Link("It hangs on: <color=#FFFFFF>" + of.Data.name + "</color> \u203A", Usual, FrontierUi.Plain, h, width, () => MonthsLayer.Now.Lead(of.Pick)) + (tells && other.Length > 0 ? 3 : 9);
            if (of != null && tells) h = Put(other, Usual, FrontierUi.Plain, h, width) + (other.Length > 0 ? 9 : 0);
            if (!Turned) h = SetFor(a.id, h, width);
            if (tells && !Turned && a.odd.Length == 0 && a.who.Length == 0) return h - 6;
            if (!more) return More("more \u203A", h);
            h = Put(a.odd, Small, FrontierUi.Quiet, h + 2, width) + 8;
            foreach (MonthsBook.Voice v in a.who)
                h = Source(v.who + ": " + MonthsNumbers.Chance(v.p) + (v.said.Length > 0 ? ". " + v.said : ""), v.url, h, width) + 6;
            return More(Less, h);
        }

        /// <summary>The chance, large, and the rail from no to yes: what all say together as the white line, each voice alone as a stone, named under it.</summary>
        float Voices(MonthsBook.Ask a, float width)
        {
            TextMeshProUGUI chance = Text(MonthsNumbers.Chance(a.said), 32, FrontierUi.Bright, true), all = Text("all voices together", Usual, FrontierUi.Quiet);
            Vector2 size = HudKit.Measure(chance, chance.text), beside = HudKit.Measure(all, all.text);
            HudKit.PlaceTopLeft(chance.rectTransform, 0, 0, size);
            // on one line with the number, or under it
            bool one = size.x + 12 + beside.x <= width;
            HudKit.PlaceTopLeft(all.rectTransform, one ? size.x + 12 : 0, one ? size.y - beside.y - 5 : size.y, beside);
            float h = size.y + (one ? 8 : beside.y + 6);

            // the rail from no to yes, with a mark for each voice
            const float Inset = 9;
            float run = width - 2 * Inset, mid = h + 0.5f * RailHigh;
            Bar(Inset, mid - 1, run, 2, RailColor);
            Bar(Inset - 1, mid - 7, 2, 14, RailColor);
            Bar(Inset + run - 1, mid - 7, 2, 14, RailColor);
            Color ours = new Color(0.95f, 0.96f, 1f), market = new Color(0.58f, 0.62f, 0.69f), others = SaidRail.Ink(ClockMesh.Mind);
            List<(float p, string says, Color color, bool hollow)> voices = new List<(float, string, Color, bool)>();
            if (a.reader.HasValue) voices.Add((a.reader.Value, "The machine that read everything, not counted in", ours, true));
            if (a.others.HasValue) voices.Add((a.others.Value, "Those with a counted record", others, false));
            if (a.market.HasValue) voices.Add((a.market.Value, "The market", market, false));
            if (a.ours.HasValue) voices.Add((a.ours.Value, "Our rule alone", ours, false));
            // of two that say as good as the same each stays to be seen: they step off the rail, one up and one down
            float last = float.NegativeInfinity, off = 0;
            List<(float p, string says, Color color, bool hollow)> row = new List<(float, string, Color, bool)>(voices);
            row.Sort((a, b) => a.p.CompareTo(b.p));
            for (int i = 0; i < row.Count; i++)
            {
                float at = Inset + row[i].p * run;
                bool near = at - last < 13, next = i + 1 < row.Count && Inset + row[i + 1].p * run - at < 13;
                off = near ? off < 0 ? 8 : off > 0 ? -8 : 8 : next ? -8 : 0;
                last = at;
                Stone(at, mid + off, row[i].hollow ? 13 : 12, row[i].color, 45, row[i].hollow);
            }

            Stroke(Inset + a.said * run, mid);
            h += RailHigh;
            float line = Put("no", Small, FrontierUi.Quiet, h, width);
            TextMeshProUGUI yes = Text("yes", Small, FrontierUi.Quiet);
            Vector2 wide = HudKit.Measure(yes, "yes");
            HudKit.PlaceTopLeft(yes.rectTransform, width - wide.x, h, wide);
            h = line + 9;
            for (int i = voices.Count - 1; i >= 0; i--)
            {
                (float p, string says, Color color, bool hollow) = voices[i];
                float to = Put(says + ": " + MonthsNumbers.Chance(p), Usual, FrontierUi.Plain, h, width, 22);
                Stone(7, h + 10, hollow ? 11 : 10, color, 45, hollow);
                h = to + 4;
            }

            return h + 8;
        }

        string Less => Turned ? "\u2039 back" : "less";

        static string Stop(string s) => s.EndsWith(".", StringComparison.Ordinal) ? "" : ".";

        /// <summary>Where it comes from; with a page behind it a click opens that.</summary>
        float Source(string says, string url, float h, float width) => string.IsNullOrEmpty(says) ? h
            : string.IsNullOrEmpty(url) ? Put(says, Small, FrontierUi.Quiet, h, width)
            : Link(says + " \u203A", Small, FrontierUi.Quiet, h, width, () => Application.OpenURL(url));

        float More(string says, float h) => Link(says, Small + 0.5f, FrontierUi.Quiet, h, 200, () =>
        {
            more = !more;
            FrontierCards.AskAgain();
        });

        /// <summary>The range as loose grain, thicker where half of it lies, and today as a thin line.</summary>
        float Rail(MonthsBook.Line l, string low, string high, float top, float width)
        {
            if (l.eighty.Length < 2 || l.half.Length < 2) return top;
            const float Inset = 8;
            float Of(float v) => MonthsLayer.Scale.Of(l.Tens, v);
            float a = Of(l.eighty[0]), d = Of(l.eighty[1]), now = Of(l.now), from = Mathf.Min(a, now), to = Mathf.Max(d, now), run = width - 2 * Inset, mid = top + 0.5f * RailHigh;
            if (to - from < 1e-6f) to = from + 1e-6f;
            float At(float v) => Inset + (v - from) / (to - from) * run;
            Bar(Inset, mid - 1, run, 2, RailColor);
            Color ink = Ink(road.Tier);
            float b = Of(l.half[0]), m = Of(l.middle), c = Of(l.half[1]);
            for (int i = 0; i < Grains; i++)
            {
                float share = (i + 0.5f) / Grains, jump = Mathf.Repeat(i * 0.6180339f, 1) - 0.5f, turn = Mathf.Repeat(i * 0.4142135f, 1);
                bool inner = share > 0.2f && share < 0.8f;
                float v = share < 0.2f ? Mathf.Lerp(a, b, share / 0.2f) : share < 0.5f ? Mathf.Lerp(b, m, (share - 0.2f) / 0.3f) : share < 0.8f ? Mathf.Lerp(m, c, (share - 0.5f) / 0.3f) : Mathf.Lerp(c, d, (share - 0.8f) / 0.2f);
                Color grain = Color.Lerp(ink, Color.white, 0.25f * turn);
                if (!inner) grain.a = 0.7f;
                Stone(At(v), mid + (inner ? 15 : 9) * jump, inner ? 5.8f : 3.8f, grain, 20 + 50 * turn);
            }

            Stroke(At(now), mid);

            // the ends of the range, and today where there is room between them
            float h = top + RailHigh;
            TextMeshProUGUI left = Text(low, Small, FrontierUi.Quiet), right = Text(high, Small, FrontierUi.Quiet), here = Text("now", Small, FrontierUi.Bright);
            Vector2 la = HudKit.Measure(left, low), ra = HudKit.Measure(right, high), na = HudKit.Measure(here, "now");
            float nx = Mathf.Clamp(At(now) - 0.5f * na.x, 0, width - na.x), lx = Mathf.Clamp(At(a) - 0.5f * la.x, 0, width - la.x), rx = Mathf.Clamp(At(d) - 0.5f * ra.x, 0, width - ra.x);
            const float Room = 9;
            // whichever would touch now steps away from it; one that finds no room is not said again
            if (lx < nx + na.x + Room && nx < lx + la.x + Room) lx = lx > nx || nx - Room - la.x < 0 ? nx + na.x + Room : nx - Room - la.x;
            if (rx < nx + na.x + Room && nx < rx + ra.x + Room) rx = rx < nx || nx + na.x + Room + ra.x > width ? nx - Room - ra.x : nx + na.x + Room;
            bool both = lx + la.x + Room <= rx && lx + la.x <= width && rx >= 0;
            HudKit.PlaceTopLeft(left.rectTransform, lx, h, la);
            HudKit.PlaceTopLeft(right.rectTransform, rx, h, ra);
            HudKit.PlaceTopLeft(here.rectTransform, nx, h, na);
            left.gameObject.SetActive(both);
            right.gameObject.SetActive(both);
            return h + na.y;
        }
    }
}
