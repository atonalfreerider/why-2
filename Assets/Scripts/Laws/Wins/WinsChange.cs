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

        /// <summary>Upright a piece of advice needs so much height: the name of its idea and three lines.</summary>
        const float DeedUpright = 66;

        /// <summary>In this order: firms, states, persons.</summary>
        static readonly int[] Columns = { 1, 0, 2 };

        void Change(Rect room, bool tall)
        {
            const float Between = 46;
            float wide = tall ? room.width : (room.width - 2 * Between) / 3, feet = tall ? 0 : 34, head = tall ? 33 : 40;
            // upright the quiet sentence stands within the picture, for the groups follow close under it
            float block = (room.height - (carded > 0 ? 0 : 27)) / 3;
            // upright two, or one where the window is too short for that; how many stays as it is while a card is up
            int most = !tall ? DeedsWide : WinsSheets.Fit((Free(true).height - 27) / 3 - head - 6, DeedUpright, 2);
            // where one stands alone it has the room to itself, and larger letters
            bool one = tall && most == 1;
            for (int c = 0; c < 3; c++)
            {
                int kind = Columns[c];
                List<WinsBook.Idea> all = Book.Changing(Book.Kinds[kind]);
                int sheets = WinsSheets.Count(all.Count, most), at = turned[kind] = Kept(turned[kind], all.FindIndex(i => (FrontierState.Picked?.Data as Thing)?.Idea == i), most, foremostOf[kind]) % sheets;
                int begin = at * most, many = Mathf.Min(most, all.Count - begin);
                foremostOf[kind] = Held(foremostOf[kind], begin, many);
                float x = tall ? room.x : room.x + c * (wide + Between), y = tall ? room.y + c * block : room.y;
                string more = sheets > 1 ? WinsSheets.Says(begin, many, all.Count) + " \u00B7 " + (at == sheets - 1 ? "from the first \u203A" : "more \u203A") : null;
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
                float lane = ((tall ? block : room.height) - head - feet - 6) / most, inset = one ? 32 : tall ? 22 : 40;
                for (int i = 0; i < many; i++)
                {
                    Thing t = Array.Find(things, q => q.Idea == all[begin + i]);
                    int grade = Book.Grade(t.Idea);
                    float high = y + head + 6 + i * lane;
                    if (tall && carded > 0 && high + lane > room.yMax) break;
                    t.Stands = true;
                    t.Row = new Rect(x - 10, high, wide + 20, lane - 4);
                    Action open = () => FrontierState.Picked = t.Pick;
                    // white is the measure here: the plates of one grade are equally light, at the rim of the screen too, and no light runs from one to the next
                    ClockMesh.Style s = White(Light[grade] / Mathf.Max(0.3f, Rim(new Vector2(x + 0.5f * inset, high + 0.5f * lane))), t.Index);
                    s.Same = 0.5f;
                    s.Move = ClockMesh.Move.Appear;
                    s.At = 0.05f + 0.06f * i + 0.10f * c;
                    float stone = one ? 62 : tall ? 40 : 84;
                    const float Deep = 10;
                    Vector2 foot = new Vector2(x + (one ? 15 : tall ? 11 : 22), high + (tall ? 6 : 12) + stone), own = one ? new Vector2(-11, -5.5f) : tall ? new Vector2(-8, -4) : new Vector2(-17, -8);
                    // one looks at each of them as if it stood in the middle: all show the same broad side, wherever on the screen
                    own += (foot - 0.5f * UiFactory.CanvasSize) * (Deep * Unit / Distance);
                    Stand(foot, stone, one ? 5 : tall ? 4 : 7, 0, own, Deep, 0, s);
                    Word(t.Idea.name + " \u203A", one ? 15 : tall ? 14 : 16, Inks[Mathf.Max(1, grade)], new Vector2(x + inset, high + (tall ? 8 : 12)), FromLeft, t.Index, 0, open);
                    Word(t.Idea.deed, one ? 17 : tall ? 14 : 20, FrontierUi.Bright, new Vector2(x + inset, high + (one ? 19 : tall ? 17 : 25)), Hanging, t.Index, 0, null, wide - inset - 6);
                }
            }

            if (carded <= 0)
                Word("When an idea holds was judged \u2248 by a reading model. Its tests were counted; how well it is tested was judged from them.", tall ? 14 : 15, FrontierUi.Quiet,
                    new Vector2(room.x, room.yMax + (tall ? -5 : 20)), FromLeft, -1, 0, null, tall ? room.width : 0);
        }
    }
}
