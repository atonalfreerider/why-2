using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// "In times of change": what one would do. Three columns, for firms, for states and for persons, each with five of the ideas that hold also,
    /// or most, while things change: what one would do by it in one sentence, large, and over it the idea it comes from, with its plate, as white
    /// as it is tested. Upright the three stand one over the other, with two pieces of advice each, or one.
    /// </summary>
    public sealed partial class WinsLayer
    {
        const int DeedsWide = 5;

        /// <summary>In this order: firms, states, persons.</summary>
        static readonly int[] Columns = { 1, 0, 2 };

        void Change(Rect room, bool tall)
        {
            const float Between = 46;
            float wide = tall ? room.width : (room.width - 2 * Between) / 3, feet = tall ? 0 : 34, head = tall ? 33 : 40;
            // upright the quiet sentence stands within the picture, for the groups follow close under it
            float block = (room.height - (carded > 0 ? 0 : 27)) / 3;
            // two on a phone, one on a shorter window; how many stays as it is while a card is up
            int most = !tall ? DeedsWide : UiFactory.CanvasSize.y > 950 ? 2 : 1;
            for (int c = 0; c < 3; c++)
            {
                int kind = Columns[c];
                List<WinsBook.Idea> all = Book.Changing(Book.Kinds[kind]);
                int sheets = Mathf.Max(1, (all.Count + most - 1) / most), at = turned[kind] = Kept(turned[kind], all.FindIndex(i => (FrontierState.Picked?.Data as Thing)?.Idea == i), most) % sheets, begin = at * most, many = Mathf.Min(most, all.Count - begin);
                float x = tall ? room.x : room.x + c * (wide + Between), y = tall ? room.y + c * block : room.y;
                string more = sheets > 1 ? (begin + 1) + " to " + (begin + many) + " of " + all.Count + " \u00B7 " + (at == sheets - 1 ? "from the first \u203A" : "more \u203A") : null;
                // the floor of a column is a slab of the same steel as in the sieve, with its name on it
                Word(Book.kinds[Book.Kinds[kind]], tall ? 17 : 21, FrontierUi.Bright, new Vector2(x, y + (tall ? 8 : 0)), FromLeft);
                Solid(new Vector2(x, y + head - 12), new Vector2(x + wide, y + head - 12), new Vector2(x + wide - 4, y + head - (tall ? 9 : 6)), new Vector2(x + 4, y + head - (tall ? 9 : 6)),
                    tall ? new Vector2(-6, -3) : new Vector2(-12, -6), 8, 0, Steel(0.5f), 0.9f);
                Action next = () =>
                {
                    turned[kind] = (turned[kind] + 1) % sheets;
                    dirty = true;
                };
                if (more != null && carded <= 0) Word(more, tall ? 14 : 15.5f, FrontierUi.Plain, tall ? new Vector2(x + wide, y + 8) : new Vector2(x, room.yMax - 10), tall ? FromRight : FromLeft, -1, 0, next);
                float lane = ((tall ? block : room.height) - head - feet - 6) / most, inset = tall ? 22 : 40;
                for (int i = 0; i < many; i++)
                {
                    Thing t = Array.Find(things, q => q.Idea == all[begin + i]);
                    int grade = Book.Grade(t.Idea);
                    float high = y + head + 6 + i * lane;
                    if (tall && carded > 0 && high + lane > room.yMax) break;
                    t.Stands = true;
                    t.Row = new Rect(x - 10, high, wide + 20, lane - 4);
                    Action open = () => FrontierState.Picked = t.Pick;
                    ClockMesh.Style s = White(Light[grade], t.Index);
                    s.Move = ClockMesh.Move.Grow;
                    s.From = new Vector2(0, 24);
                    s.At = 0.05f + 0.06f * i + 0.10f * c;
                    float stone = tall ? 40 : 84;
                    const float Deep = 10;
                    Vector2 foot = new Vector2(x + (tall ? 11 : 22), high + (tall ? 6 : 12) + stone), own = tall ? new Vector2(-8, -4) : new Vector2(-17, -8);
                    // one looks at each of them as if it stood in the middle: all show the same broad side, wherever on the screen
                    own += (foot - 0.5f * UiFactory.CanvasSize) * (Deep * Unit / Distance);
                    Stand(foot, stone, tall ? 4 : 7, 0, own, Deep, 0, s);
                    Word(t.Idea.name, tall ? 14 : 16, Inks[Mathf.Max(1, grade)], new Vector2(x + inset, high + (tall ? 8 : 12)), FromLeft, t.Index, 0, open);
                    Word(t.Idea.deed, tall ? 14 : 20, FrontierUi.Bright, new Vector2(x + inset, high + (tall ? 17 : 25)), Hanging, t.Index, 0, null, wide - inset - 6);
                }
            }

            if (carded <= 0)
                Word("When an idea holds was judged \u2248 by a reading model; how well it is tested was counted.", tall ? 14 : 15, FrontierUi.Quiet,
                    new Vector2(room.x, room.yMax + (tall ? -5 : 20)), FromLeft, -1, 0, null, tall ? room.width : 0);
        }
    }
}
