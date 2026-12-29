using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// One kind of "What holds" in rows, the best tested first: at the left the name, as white as it is tested, then its tests as a road of cut
    /// plates in the order of their years, white where one speaks for the idea and dark where it speaks against it, then what it claims, and at
    /// the right how well it is tested. And in the same rows those who foretell, each with its record in one line.
    /// </summary>
    public sealed partial class WinsLayer
    {
        /// <summary>So many rows stand on one sheet.</summary>
        const int RowsWide = 14, RowsUpright = 9;

        /// <summary>Upright a row of an idea is so high, and one of somebody who foretells.</summary>
        const float LaneUpright = 60, VoiceUpright = 64;

        /// <summary>The light of a test that speaks for its idea, of a mixed one, and of one against it.</summary>
        const float Speaks = 2.0f, Mixed = 0.75f, Denies = 0.26f;

        void Rows(Rect room, bool tall)
        {
            string about = Book.Kinds[shownChosen - 1];
            List<Thing> all = new List<Thing>(Array.FindAll(things, t => t.Idea?.about == about));
            // as many as fit while no card is up: what a card then hides for a while is on this sheet, too
            int most = tall ? WinsSheets.Fit(Free(true).height, LaneUpright, RowsUpright) : RowsWide, sheets = WinsSheets.Count(all.Count, most);
            Turned(Mathf.Clamp(Kept(shownSheet, all.FindIndex(t => t.Pick == FrontierState.Picked), most, foremost), 0, sheets - 1));
            int begin = shownSheet * most, many = Mathf.Min(most, all.Count - begin);
            foremost = Held(foremost, begin, many);
            float lane = tall ? LaneUpright : (room.height - 8) / RowsWide;
            Show(ref begin, ref many, all, room, lane);
            int longest = 1;
            foreach (Thing t in things) longest = Mathf.Max(longest, t.Idea?.tests.Length ?? 0);
            float left = tall ? room.x : room.x + 336, words = tall ? room.xMax - 78 : room.xMax - 196, step = tall ? Mathf.Min((words - 24 - left) / longest, 30) : 44;
            // between the plates and the word of the grade; beside a card, which says it too, there is no room for it
            claimed = tall || carded > 0 ? default : new Rect(left + longest * step + 22, 0, words - 30 - left - longest * step - 22, 0);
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
                if (tall) Word(idea.name + " \u203A", 15, Inks[grade], new Vector2(room.x, high + 10), FromLeft, t.Index, 0, open);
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

                if (claimed.width > 0) Word(idea.claim, ClaimSize, FrontierUi.Quiet, new Vector2(claimed.x, middle), FromLeft, t.Index, 2, null, claimed.width);
                if (tall) Word(Book.grades[idea.grade], 14, Inks[grade], new Vector2(room.xMax, high + 10), FromRight, t.Index);
                else Word(Book.grades[idea.grade] + " \u203A", 16, Inks[grade], new Vector2(words, middle), FromLeft, t.Index, 0, open);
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
            bool last = shownSheet >= sheets - 1;
            string says = WinsSheets.Says(begin, many, of) + " \u00B7 " + (last ? "from the first \u203A" : "more \u203A");
            Word(says, tall ? 14 : 16, FrontierUi.Plain, new Vector2(tall ? room.xMax : room.x, y), tall ? FromRight : FromLeft, -1, 0, () => sheet = last ? 0 : sheet + 1);
        }

        const float ClaimSize = 15.5f;

        /// <summary>From where to where the claims stand in the rows; without a width where there is no room for them.</summary>
        Rect claimed;

        /// <summary>What an idea claims, in its own place but bright while the pointer is on its row.</summary>
        void Claim(Thing t) =>
            Tell(claimed.width > 0 ? Saying(t.Idea.claim, ClaimSize, FrontierUi.Bright, new Vector2(claimed.x, t.Row.y + 0.42f * t.Row.height), FromLeft, t.Index, 0, null, claimed.width) : default);

        // ------------------------------------------------------------------ who was right

        const int VoicesWide = 17, VoicesUpright = 8;

        /// <summary>So many of them stand on a sheet at most: as many as fit while no card is up.</summary>
        int MostVoices()
        {
            bool tall = ScreenLayout.IsPortrait;
            return tall ? WinsSheets.Fit(Free(true).height - 20, VoiceUpright, VoicesUpright) : VoicesWide;
        }

        /// <summary>The sheets of those who foretell: each record begins a new one and is spread evenly over its own, but small ones share theirs.</summary>
        List<List<Thing>> Sheets(int most)
        {
            List<List<Thing>> found = new List<List<Thing>>();
            foreach (string record in Book.Records)
            {
                List<Thing> all = new List<Thing>(Array.FindAll(things, t => t.Voice?.grade == record));
                if (all.Count == 0) continue;
                int i = 0;
                foreach (int many in WinsSheets.Even(all.Count, most))
                {
                    List<Thing> some = all.GetRange(i, many);
                    List<Thing> before = found.Count > 0 ? found[found.Count - 1] : null;
                    // a head stands in the room of one row
                    if (i == 0 && before != null && Book.Record(before[0].Voice) > 0 && before.Count + some.Count < most) before.AddRange(some);
                    else found.Add(some);
                    i += many;
                }
            }

            return found;
        }

        int SheetOf(Thing t) => Mathf.Max(0, Sheets(MostVoices()).FindIndex(s => s.Contains(t)));

        static readonly Color[] RecordInks = { Grey(1), Grey(0.80f), Grey(0.62f), Grey(0.62f) };
        static readonly float[] RecordLight = { 2.0f, 0.95f, 0.45f, 0.45f };

        void Voices(Rect room, bool tall)
        {
            List<List<Thing>> all = Sheets(MostVoices());
            if (all.Count == 0) return;
            // the first that was shown is on this sheet, now that others are as long
            int stood = foremost < 0 ? -1 : 0;
            for (int past = foremost; stood >= 0 && stood < all.Count - 1 && past >= all[stood].Count; stood++) past -= all[stood].Count;
            Turned(Mathf.Clamp(Kept(shownSheet, all.FindIndex(q => q.Exists(t => t.Pick == FrontierState.Picked)), 1, stood), 0, all.Count - 1));
            List<Thing> some = all[shownSheet];
            int begin = 0, many = some.Count, heads = 0, before = 0;
            for (int k = 0; k < shownSheet; k++) before += all[k].Count;
            foremost = Held(foremost, before, many);
            // upright the rows of a sheet that is not full stand wider apart
            int rows = many;
            for (int k = 1; k < many; k++) rows += some[k].Voice.grade != some[k - 1].Voice.grade ? 1 : 0;
            float lane = tall ? Mathf.Clamp((Free(true).height - 20) / rows, VoiceUpright, 82) : (room.height - 6) / VoicesWide, begins = room.y + (tall && carded <= 0 ? 20 : 0);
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
                Word(tall ? v.name + " \u203A" : v.name, tall ? 15 : 17, RecordInks[grade], new Vector2(room.x, middle), FromLeft, t.Index, 0, open);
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
                if (carded <= 0) Word(v.says.Length == 0 ? "\u203A" : v.says.Length + (v.says.Length == 1 ? " statement \u203A" : " statements \u203A"), 15, FrontierUi.Quiet, new Vector2(room.xMax, middle), FromRight, t.Index, 0, open);
            }

            if (carded > 0) return;
            if (!tall && says > 0) Word("up to the end of 2027", 16, FrontierUi.Quiet, new Vector2(room.xMax, room.y - 13), FromRight);
            if (all.Count < 2) return;
            Turns(room, before + begin, many, Book.voices.Length, tall, all.Count, room.yMax + (tall ? 8 : 20));
        }
    }
}
