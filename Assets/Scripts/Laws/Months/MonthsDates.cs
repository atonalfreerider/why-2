using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// "Dates" of "Six months": what is set for which day until the end of June. Time runs from left to right, a column for each week, and every
    /// date is one cut plate over its week. A fixed day lies tight, an announced one hangs a little loose, an expected one is loose and turned.
    /// </summary>
    public sealed partial class MonthsLayer
    {
        /// <summary>A date and its plate.</summary>
        internal sealed class Due
        {
            public MonthsBook.Date Data;
            public int Index, Tier;
            public Pick Pick, Found;
            public Vector2 At, Size;
            public bool Stands;
        }

        Due[] dues;
        MonthsCalendar.Layout calendar;

        internal Due DueOf(string id) => Array.Find(dues, d => d.Data.id == id);

        /// <summary>The date before this one, or after it, by one; itself at the ends.</summary>
        internal Due Beside(Due d, int by) => dues[Mathf.Clamp(d.Index + by, 0, dues.Length - 1)];

        /// <summary>A word of a list of pictures that names a date of this picture opens it; false where it names none.</summary>
        internal static bool TakeDate(string word)
        {
            Due d = Now?.DueOf(word);
            if (d == null && word != "none") return false;
            FrontierState.Picked = d?.Pick;
            return true;
        }

        static string Quiet(string text) => "<color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">" + text + "</color>";

        void Dates(Vector2 canvas, bool tall, float top, float foot)
        {
            bool asked = FrontierState.Picked?.Data is Due;
            float e = tall ? 0 : carded * carded * (3 - 2 * carded);
            // with a card open the wall is narrower and the card tells of the one: no names
            bool names = tall ? !asked : e <= 0.5f;
            calendar = MonthsCalendar.Of(Book, new Vector2(canvas.x - (card.Wide + 12) * e, canvas.y), tall, top, foot, names);
            MonthsCalendar.Layout l = calendar;

            DateTime first = MonthsCalendar.First(Book);
            ClockMesh.Style line = ClockMesh.Style.Of(ClockMesh.Steel, 0.9f);
            line.Move = ClockMesh.Move.Glint;
            for (int w = 0; w < MonthsCalendar.Weeks; w++)
                mesh.Plank(new Vector2(l.Left + w * l.Column + 1, l.Ground), new Vector2(l.Left + (w + 1) * l.Column - 1, l.Ground), tall ? 2.4f : 5, line);
            float highest = l.Ground - 13 * l.Pitch;
            Blade(l.Left, highest, l.Ground, tall ? 3 : 6);
            Blade(l.Right, highest, l.Ground, tall ? 1.4f : 2);

            foreach (Due d in dues)
            {
                string sure = d.Data.sure;
                float loose = sure == "fixed" ? 0 : sure == "announced" ? 0.4f : 1;
                float own = Mathf.Repeat(d.Index * 0.618034f, 1) - 0.5f, other = Mathf.Repeat(d.Index * 0.754878f + 0.3f, 1) - 0.5f;
                bool shown = FrontierState.Picked?.Data == d;
                d.Size = l.Size;
                d.At = l.At[d.Index] + new Vector2(own * loose * 0.14f * l.Column, -0.08f * l.Pitch * loose);
                d.Stands = true;
                ClockMesh.Style s = ClockMesh.Style.Of(d.Tier, (d.Tier == ClockMesh.White ? 0.62f : d.Tier == ClockMesh.Mind ? 1.15f : 1.05f) * (d.Data.named ? 1.25f : 1));
                s.Id = d.Index;
                s.Move = loose > 0 ? ClockMesh.Move.Loose : ClockMesh.Move.Grow;
                s.Sway = 4 * loose * l.Pitch / 40;
                s.At = 0.05f + 0.012f * d.Index;
                s.From = new Vector2(0, 26);
                if (shown)
                {
                    s.Edge = 1;
                    s.Near = 12;
                }

                // turned: its ends do not lie level
                float turned = loose * (0.3f + 0.5f * Mathf.Abs(other)) * Mathf.Sign(other == 0 ? 1 : other);
                Vector2 half = new Vector2(0.5f * l.Size.x * (1 - 0.12f * loose), turned * 0.55f * l.Size.y);
                mesh.Plank(d.At - half, d.At + half, l.Size.y * (shown ? 1.15f : 1), s);
            }

            // the months under the ground, each where it begins
            float size = tall ? 14 : 16, under = l.Ground + (tall ? 13 : 22);
            for (DateTime m = new DateTime(first.Year, first.Month, 1).AddMonths(1); m.Year < Book.dates[Book.dates.Length - 1].At.Year + 1 && m.Month <= 6; m = m.AddMonths(1))
            {
                float x = l.Left + (m - first).Days / 7f * l.Column;
                string word = m.ToString(tall ? "MMM" : "MMMM", CultureInfo.InvariantCulture);
                // upright the first month begins so soon after today that its word must step aside
                Word(word, size, FrontierUi.Quiet, new Vector2(tall ? Mathf.Max(x, l.Left + 44) : x, under), FromLeft);
                Hair(new Vector2(x, l.Ground + 3), new Vector2(x, l.Ground + 9), 0.5f, -1, 0.2f, -2);
            }

            Word("today", size, FrontierUi.Bright, new Vector2(l.Left, under), tall ? FromLeft : Centred);

            if (names) Names(l, tall, canvas);
            if (!tall) Lone(l, canvas);
        }

        /// <summary>The names at rest; each answers to a press. On a wide screen a hairline leads to the plate.</summary>
        void Names(MonthsCalendar.Layout l, bool tall, Vector2 canvas)
        {
            foreach (Due d in dues)
            {
                MonthsCalendar.Name name = l.Names[d.Index];
                if (name == null) continue;
                Action open = () => FrontierState.Picked = d.Pick;
                if (tall)
                {
                    Word(Quiet(MonthsNumbers.DayAlone(d.Data.day)) + "\n" + d.Data.name, 14, FrontierUi.Bright, new Vector2(name.Box.x, name.Box.y), Hanging, d.Index, 0, open, name.Box.width);
                    continue;
                }

                string says = Quiet(MonthsNumbers.DayAlone(d.Data.day)) + "  " + d.Data.name;
                Vector2 at = new Vector2(name.Box.center.x, name.Box.y);
                Word(says, MonthsCalendar.NameSize, FrontierUi.Bright, at, Under, d.Index, 3, open, MonthsCalendar.Wide);
                Word(says, MonthsCalendar.NameSize, FrontierUi.Bright, at, Under, d.Index, 1, open, MonthsCalendar.Wide);
                for (int i = 0; i + 1 < name.Lead.Length; i++) Hair(name.Lead[i], name.Lead[i + 1], 0.42f, ClockMesh.OnlyWith(d.Index), 0.7f, 8);
            }
        }

        /// <summary>A date without a name has its place for one over its column, and a hairline that comes with the pointer.</summary>
        void Lone(MonthsCalendar.Layout l, Vector2 canvas)
        {
            foreach (Due d in dues)
            {
                if (l.Names[d.Index] != null || FrontierState.Picked?.Data == d) continue;
                float x = d.At.x - 0.5f * l.Column;
                Vector2 end = new Vector2(x + 0.5f * l.Column - 0.5f * d.Size.x - 2, d.At.y);
                Hair(new Vector2(x, l.Top + 3 * MonthsCalendar.RowHigh - 2), new Vector2(x, end.y), 0.6f, ClockMesh.ComesWith(d.Index), 0, 8);
                Hair(new Vector2(x, end.y), end, 0.6f, ClockMesh.ComesWith(d.Index), 0, 8);
            }
        }

        /// <summary>The name of the date the pointer is on, where it has none in the picture.</summary>
        void PointDate(int of)
        {
            Due d = of >= 0 && of < dues.Length ? dues[of] : null;
            bool tall = ScreenLayout.IsPortrait;
            if (d == null || !d.Stands || calendar == null || FrontierState.Picked?.Data == d || calendar.Names[of] != null && !tall)
            {
                Tell(default);
                return;
            }

            string says = Quiet(MonthsNumbers.DayAlone(d.Data.day)) + "  " + d.Data.name;
            float column = calendar.Column, x = Mathf.Clamp(d.At.x - 0.5f * column, 24 + 0.5f * AskWide, UiFactory.CanvasSize.x - 24 - 0.5f * AskWide);
            // upright under the heading; on a wide screen where the named ones stand, at the foot of their band
            Tell(tall
                ? new Say { Text = says, Size = 14, Tone = FrontierUi.Bright, Id = -1, Wrap = UiFactory.CanvasSize.x - 28, At = new Vector2(14, calendar.Top), Pivot = Hanging, Align = TextAlignmentOptions.TopLeft }
                : new Say { Text = says, Size = 17, Tone = FrontierUi.Bright, Id = -1, Wrap = AskWide, At = new Vector2(x, calendar.Top + 3 * MonthsCalendar.RowHigh - 8), Pivot = new Vector2(0.5f, 0), Align = TextAlignmentOptions.Top });
        }

        /// <summary>Where the pointer is while it is on the plate; else the plate's nearest edge.</summary>
        Vector2 Inside(Due d)
        {
            Vector2 at = Pointer(), half = 0.5f * d.Size;
            return new Vector2(Mathf.Clamp(at.x, d.At.x - half.x, d.At.x + half.x), Mathf.Clamp(at.y, d.At.y - half.y, d.At.y + half.y));
        }

        /// <summary>Opens this picture and one date in it.</summary>
        void Go(Due d)
        {
            Arrive();
            Chosen = Groups.Length - 2;
            sheet = 0;
            FrontierState.Picked = d.Pick;
        }
    }
}
