using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// One kind of "What holds" in rows, the best tested first: at the left the name, as white as it is tested, then its tests as a road of cut
    /// plates in the order of their years, white where one speaks for the idea and dark where it speaks against it, at the right how well it is
    /// tested. And in the same rows those who foretell, each with its record in one line.
    /// </summary>
    public sealed partial class WinsLayer
    {
        /// <summary>So many rows stand on one sheet.</summary>
        const int RowsWide = 14, RowsUpright = 9;

        /// <summary>The light of a test that speaks for its idea, of a mixed one, and of one against it.</summary>
        const float Speaks = 2.0f, Mixed = 0.75f, Denies = 0.26f;

        void Rows(Rect room, bool tall)
        {
            string about = Book.Kinds[shownChosen - 1];
            List<Thing> all = new List<Thing>(Array.FindAll(things, t => t.Idea?.about == about));
            int most = tall ? RowsUpright : RowsWide, sheets = Mathf.Max(1, (all.Count + most - 1) / most);
            sheet = shownSheet = Mathf.Clamp(Kept(sheet, all.FindIndex(t => t.Pick == FrontierState.Picked), most), 0, sheets - 1);
            int begin = sheet * most, many = Mathf.Min(most, all.Count - begin);
            float lane = tall ? 60 : (room.height - 8) / RowsWide;
            Show(ref begin, ref many, all, room, lane);
            int longest = 1;
            foreach (Thing t in things) longest = Mathf.Max(longest, t.Idea?.tests.Length ?? 0);
            float left = tall ? room.x : room.x + 336, words = tall ? room.xMax - 78 : room.xMax - 196, step = Mathf.Min((words - 24 - left) / longest, tall ? 30 : 104);
            float thick = tall ? 9 : 14, gap = tall ? 3 : 5;
            for (int i = 0; i < many; i++)
            {
                Thing t = all[begin + i];
                WinsBook.Idea idea = t.Idea;
                int grade = Book.Grade(idea);
                float high = room.y + i * lane, middle = high + (tall ? 0.49f : 0.42f) * lane;
                t.Stands = true;
                t.Row = new Rect(room.x - 6, high, room.width + 12, lane);
                Action open = () => FrontierState.Picked = t.Pick;
                if (tall) Word(idea.name, 15, Inks[grade], new Vector2(room.x, high + 10), FromLeft, t.Index, 0, open);
                else Word(idea.name, 17, Inks[grade], new Vector2(room.x, middle), FromLeft, t.Index, 0, open);
                for (int k = 0; k < idea.tests.Length; k++)
                {
                    int speaks = idea.tests[k].speaks;
                    ClockMesh.Style s = White(speaks > 0 ? Speaks : speaks < 0 ? Denies : Mixed, t.Index);
                    s.Move = ClockMesh.Move.Grow;
                    s.From = new Vector2(-24, 0);
                    s.At = 0.05f + 0.04f * k + 0.02f * i;
                    mesh.Plank(new Vector2(left + k * step, middle), new Vector2(left + (k + 1) * step - gap, middle), thick, s);
                }

                Word(Book.grades[idea.grade], tall ? 14 : 16, Inks[grade], new Vector2(tall ? room.xMax : words, tall ? high + 10 : middle), tall ? FromRight : FromLeft, t.Index);
                if (tall) Word(Tally(idea), 14, FrontierUi.Quiet, new Vector2(room.xMax, middle), FromRight, t.Index);
            }

            if (carded <= 0) Turns(room, begin, many, all.Count, tall, sheets, room.y + (tall ? many * lane + 14 : room.height + 20));
        }

        /// <summary>Upright, with the card up, so many rows stay as there is room for, the one that is asked about among them.</summary>
        void Show(ref int begin, ref int many, List<Thing> all, Rect room, float lane)
        {
            int fit = Mathf.Max(1, Mathf.FloorToInt((room.height + 0.3f * lane) / lane));
            if (many <= fit) return;
            int asked = all.FindIndex(t => t.Pick == FrontierState.Picked), end = begin + many;
            begin = asked < begin + fit || asked >= end ? begin : asked - fit + 1;
            many = fit;
        }

        /// <summary>How many of all stand here, and the way to the next.</summary>
        void Turns(Rect room, int begin, int many, int of, bool tall, int sheets, float y)
        {
            if (sheets < 2) return;
            bool last = sheet >= sheets - 1;
            string says = (begin + 1) + " to " + (begin + many) + " of " + of + " \u00B7 " + (last ? "from the first \u203A" : "more \u203A");
            Word(says, tall ? 14 : 16, FrontierUi.Plain, new Vector2(tall ? room.xMax : room.x, y), tall ? FromRight : FromLeft, -1, 0, () => sheet = last ? 0 : sheet + 1);
        }

        /// <summary>What an idea claims, under its row while the pointer is on it.</summary>
        void Claim(Thing t)
        {
            bool tall = ScreenLayout.IsPortrait;
            if (tall)
            {
                Tell(default);
                return;
            }

            Tell(Saying(t.Idea.claim, 15.5f, FrontierUi.Bright, new Vector2(t.Row.x + 6, t.Row.y + 0.80f * t.Row.height), FromLeft));
        }

        // ------------------------------------------------------------------ who was right

        const int VoicesWide = 17, VoicesUpright = 8;

        /// <summary>The sheets of those who foretell: each record begins a new one, but small ones share theirs.</summary>
        List<List<Thing>> Sheets(int most)
        {
            List<List<Thing>> found = new List<List<Thing>>();
            foreach (string record in Book.Records)
            {
                List<Thing> all = new List<Thing>(Array.FindAll(things, t => t.Voice?.grade == record));
                for (int i = 0; i < all.Count; i += most)
                {
                    List<Thing> some = all.GetRange(i, Mathf.Min(most, all.Count - i));
                    List<Thing> before = found.Count > 0 ? found[found.Count - 1] : null;
                    // a head stands in the room of one row
                    if (i == 0 && before != null && Book.Record(before[0].Voice) > 0 && before.Count + some.Count < most) before.AddRange(some);
                    else found.Add(some);
                }
            }

            return found;
        }

        int SheetOf(Thing t) => Mathf.Max(0, Sheets(ScreenLayout.IsPortrait ? VoicesUpright : VoicesWide).FindIndex(s => s.Contains(t)));

        static readonly Color[] RecordInks = { Grey(1), Grey(0.80f), Grey(0.62f), Grey(0.62f) };
        static readonly float[] RecordLight = { 2.0f, 0.95f, 0.45f, 0.45f };

        void Voices(Rect room, bool tall)
        {
            int most = tall ? VoicesUpright : VoicesWide;
            List<List<Thing>> all = Sheets(most);
            if (all.Count == 0) return;
            sheet = shownSheet = Mathf.Clamp(Kept(sheet, all.FindIndex(q => q.Exists(t => t.Pick == FrontierState.Picked)), 1), 0, all.Count - 1);
            List<Thing> some = all[sheet];
            int begin = 0, many = some.Count, heads = 0;
            float lane = tall ? 64 : (room.height - 6) / VoicesWide, begins = room.y + (tall && carded <= 0 ? 20 : 0);
            Show(ref begin, ref many, some, room, lane);
            float plates = room.x + 312, line = room.x + 560, thick = tall ? 8 : 12;
            string record = null;
            int says = 0;
            for (int i = 0; i < many; i++)
            {
                Thing t = some[begin + i];
                WinsBook.Voice v = t.Voice;
                int grade = Book.Record(v);
                float high = begins + (i + heads) * lane;
                if (v.grade != record)
                {
                    record = v.grade;
                    // the first head stands over the rows, another in the room of one
                    float y = i == 0 ? begins - 13 : high + 0.62f * lane;
                    if (i > 0) high = begins + (i + ++heads) * lane;
                    if (i > 0 || !tall || carded <= 0) Word(Book.records[record], tall ? 14 : 16, FrontierUi.Quiet, new Vector2(room.x, y), FromLeft);
                }

                t.Stands = true;
                t.Row = new Rect(room.x - 6, high, room.width + 12, lane);
                Action open = () => FrontierState.Picked = t.Pick;
                float middle = high + (tall ? 11 : 0.5f * lane), at = tall ? room.xMax - 20 * v.counts.Length : plates;
                Word(v.name, tall ? 15 : 17, RecordInks[grade], new Vector2(room.x, middle), FromLeft, t.Index, 0, open);
                for (int k = 0; k < v.counts.Length; k++)
                {
                    ClockMesh.Style s = White(RecordLight[grade], t.Index);
                    s.Move = ClockMesh.Move.Grow;
                    s.From = new Vector2(-20, 0);
                    s.At = 0.05f + 0.04f * k + 0.02f * i;
                    float wide = tall ? 20 : 38;
                    if (v.counts[k].home) mesh.Frame(new Vector2(at + (k + 0.5f) * wide - 2, middle), wide - 5, thick, tall ? 1.6f : 2.4f, s);
                    else mesh.Plank(new Vector2(at + k * wide, middle), new Vector2(at + (k + 1) * wide - (tall ? 4 : 7), middle), thick, s);
                }

                if (tall)
                {
                    Word(v.line, 14, FrontierUi.Quiet, new Vector2(room.x, high + 21), Hanging, t.Index, 0, null, room.width);
                    continue;
                }

                Word(v.line, 16, FrontierUi.Plain, new Vector2(line, middle), FromLeft, t.Index);
                says += v.says.Length;
                if (v.says.Length > 0 && carded <= 0) Word(v.says.Length + (v.says.Length == 1 ? " statement \u203A" : " statements \u203A"), 15, FrontierUi.Quiet, new Vector2(room.xMax, middle), FromRight, t.Index, 0, open);
            }

            if (carded > 0) return;
            if (!tall && says > 0) Word("the next half-year", 16, FrontierUi.Quiet, new Vector2(room.xMax, room.y - 13), FromRight);
            if (all.Count < 2) return;
            int first = 0;
            for (int k = 0; k < sheet; k++) first += all[k].Count;
            Turns(room, first + begin, many, Book.voices.Length, tall, all.Count, room.yMax + (tall ? 8 : 20));
        }
    }
}
