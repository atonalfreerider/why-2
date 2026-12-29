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
            // with a card open there are no names: they go as soon as it is asked for, and come back when it is more than half gone.
            // The wall keeps its width, or another plate would come to lie under the pointer that has just pressed one
            bool names = !asked && carded < 0.5f;
            calendar = MonthsCalendar.Of(Book, canvas, tall, top, foot, names, 1 - carded);
            MonthsCalendar.Layout l = calendar;

            DateTime first = MonthsCalendar.First(Book);
            ClockMesh.Style line = ClockMesh.Style.Of(ClockMesh.Steel, 0.9f);
            line.Move = ClockMesh.Move.Glint;
            for (int w = 0; w < MonthsCalendar.Weeks; w++)
                mesh.Plank(new Vector2(l.Left + w * l.Column + 1, l.Ground), new Vector2(l.Left + (w + 1) * l.Column - 1, l.Ground), tall ? 2.4f : 5, line);
            float highest = Mathf.Max(l.Top, l.Ground - 13 * l.Pitch);
            Blade(l.Today, highest, l.Ground, tall ? 3 : 6);
            Blade(l.Last, highest, l.Ground, tall ? 1.4f : 2);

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
                // the first month may begin so soon after today that its word must step aside: then it has no tick, which would seem to be today's
                float clear = l.Today + (tall ? 50 : 56), at = Mathf.Max(x, clear);
                Word(word, size, FrontierUi.Quiet, new Vector2(at, under), FromLeft);
                if (x >= clear) Hair(new Vector2(x, l.Ground + 2), new Vector2(x, l.Ground + (tall ? 4 : 9)), 0.5f, -1, 0.2f, -2);
            }

            Word("today", size, FrontierUi.Bright, new Vector2(tall ? l.Today - 4 : l.Today, under), tall ? FromLeft : Centred);

            if (names) Names(l, tall, canvas);
            if (!tall) Lone(l, canvas);
        }

        /// <summary>
        /// The names at rest; each answers to a press. On a wide screen a hairline leads to the plate. While a date is pointed at the others
        /// grow dim and their hairlines go, so that none runs through the name that comes.
        /// </summary>
        void Names(MonthsCalendar.Layout l, bool tall, Vector2 canvas)
        {
            foreach (Due d in dues)
            {
                MonthsCalendar.Name name = l.Names[d.Index];
                if (name == null) continue;
                Action open = () => FrontierState.Picked = d.Pick;
                if (tall)
                {
                    Word(Quiet(MonthsNumbers.WhenFirst(d.Data)) + "\n" + d.Data.name, 14, FrontierUi.Bright, new Vector2(name.Box.x, name.Box.y), Hanging, d.Index, 0, open, name.Box.width - 18);
                    // the whole row is the target, not only its letters
                    Say row = Says[Says.Count - 1];
                    row.Room = name.Box.size;
                    Says[Says.Count - 1] = row;
                    continue;
                }

                Word(Quiet(MonthsNumbers.WhenFirst(d.Data)) + "  " + d.Data.name, MonthsCalendar.NameSize, FrontierUi.Bright, new Vector2(name.Box.center.x, name.Box.y), Under, d.Index, 0, open, MonthsCalendar.Wide);
                for (int i = 0; i + 1 < name.Lead.Length; i++) Hair(name.Lead[i], name.Lead[i + 1], 0.42f, ClockMesh.OnlyWith(d.Index), 0.7f, 8);
            }
        }

        /// <summary>
        /// On a wide screen the name of a date that is pointed at stands in a row of its own under the named ones. With a card open a plate under
        /// that card has its name lower, between the card and the piles.
        /// </summary>
        float TipFoot(Due d, Vector2 canvas) => FrontierState.Picked?.Data is Due && d.At.x + 0.5f * AskWide > canvas.x - card.Wide - 36
            ? UnderCard : calendar.Top + calendar.Rows * MonthsCalendar.RowHigh + 36;

        /// <summary>Under the longest card of a date and over the piles that stand under it.</summary>
        const float UnderCard = 548;

        /// <summary>A date without a name has a hairline from its place for one, which comes with the pointer.</summary>
        void Lone(MonthsCalendar.Layout l, Vector2 canvas)
        {
            foreach (Due d in dues)
            {
                if (l.Names[d.Index] != null || FrontierState.Picked?.Data == d) continue;
                float x = d.At.x - 0.5f * l.Column, from = TipFoot(d, canvas) + 4;
                Vector2 end = new Vector2(d.At.x - 0.3f * d.Size.x, d.At.y);
                if (from < end.y) Hair(new Vector2(x, from), new Vector2(x, end.y), 0.6f, ClockMesh.ComesWith(d.Index), 0, 8);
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

            string says = Quiet(MonthsNumbers.WhenFirst(d.Data)) + "  " + d.Data.name;
            Vector2 canvas = UiFactory.CanvasSize;
            bool asked = FrontierState.Picked?.Data is Due;
            float right = canvas.x - 24 - (asked && TipFoot(d, canvas) != UnderCard ? card.Wide + 12 : 0);
            float x = Mathf.Clamp(d.At.x - 0.5f * calendar.Column, 24 + 0.5f * AskWide, right - 0.5f * AskWide);
            // upright in the place of the grey words, which give way while it is there (INextView.Score); on the walk its buttons stand there, and the name comes
            // under them, right of the first week's pile, which reaches up to them
            Vector2 high = FrontierWalk.Reaches > 0 ? new Vector2(calendar.Left + calendar.Column + 6, FrontierWalk.Reaches + 4) : new Vector2(14, FrontierWalk.RowAt.y + 2);
            Tell(tall
                ? new Say { Text = says, Size = 15, Tone = FrontierUi.Bright, Id = -1, Wrap = canvas.x - 14 - high.x, At = high, Pivot = Hanging, Align = TextAlignmentOptions.TopLeft }
                : new Say { Text = says, Size = 17, Tone = FrontierUi.Bright, Id = -1, Wrap = AskWide, At = new Vector2(x, TipFoot(d, canvas)), Pivot = new Vector2(0.5f, 0), Align = TextAlignmentOptions.Top });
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
