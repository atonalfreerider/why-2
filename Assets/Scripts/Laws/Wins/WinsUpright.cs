using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The sieve on a screen that stands upright: the rooms lie one over the other, the well tested on top beside the head, the fallen at the
    /// foot, and in each room three short rows, states, firms and persons. The gates are stone sills with a door, the narrower the higher. With the
    /// card of an idea up there is room for one of the rooms only, the one it stands in.
    /// </summary>
    public sealed partial class WinsLayer
    {
        void GlanceUpright(Rect room)
        {
            // the names of the well tested and of the fallen need their height; the plates of the rooms between them share what is left
            const float Word0 = 18, Sill = 6;
            float[] named = { 38, 43, 74 }, fell = { 36, 36, 48 };
            float need = Sum(named) + Sum(fell) + 3 * Sill + 4 * Word0, plain = Mathf.Clamp((room.height - need) / 6, 17, 34);
            float scale = room.height / (need + 6 * plain), y = room.y, left = room.x + Named0;
            for (int grade = 0; grade < 4; grade++)
            {
                RoomWord(grade, new Vector2(left, y + 0.36f * Word0 * scale), 14);
                y += Word0 * scale;
                float first = y;
                for (int k = 0; k < 3; k++)
                {
                    float lane = (grade == 0 ? named[k] : grade == 3 ? fell[k] : plain) * scale, most = grade == 0 ? 28 * scale : 0.76f * lane;
                    FloorUpright(k, room.x, left, grade == 0 && k < 2 ? room.xMax - 96 : room.xMax, y + lane - 5);
                    RowUpright(In(k, grade), grade, new Rect(left, y, room.xMax - left, lane), y + lane - 5, most, 1, true);
                    y += lane;
                }

                if (grade == 0) PlaceHead(new Vector2(room.xMax - 30, first + 10 * scale), 74 * scale);
                if (grade == 3) break;
                // the sill under the room, and its door
                float door = 0.5f * (left + room.xMax), half = 26 + 20 * grade, at = y + 0.55f * Sill * scale;
                mesh.Plank(new Vector2(room.x, at), new Vector2(door - half, at), 4.4f, Steel(0.75f));
                mesh.Plank(new Vector2(door + half, at), new Vector2(room.xMax, at), 4.4f, Steel(0.75f));
                y += Sill * scale;
            }

            static float Sum(float[] of) => of[0] + of[1] + of[2];
        }

        /// <summary>So wide is the place of the names of the three floors.</summary>
        const float Named0 = 67;

        /// <summary>With the card up: only the room in which the idea stands that is asked about, its three floors and its word, as large as the card leaves it.</summary>
        void RoomUpright(Rect room, int grade)
        {
            const float Word0 = 24, Largest = 92;
            float lane = Mathf.Min(Largest, (room.height - Word0) / 3), left = room.x + Named0, y = room.y + 0.5f * Mathf.Max(0, room.height - Word0 - 3 * lane);
            RoomWord(grade, new Vector2(left, y + 9), 15);
            y += Word0;
            for (int k = 0; k < 3; k++, y += lane)
            {
                FloorUpright(k, room.x, left, room.xMax, y + lane - 7);
                RowUpright(In(k, grade), grade, new Rect(left, y, room.xMax - left, lane), y + lane - 7, Mathf.Min(62, 0.78f * lane), 1.8f, false);
            }
        }

        /// <summary>Where the word of each room stands, upright, and which of the words it is: a plate that is pointed at has its name there meanwhile.</summary>
        readonly Vector2[] roomAt = new Vector2[4];

        readonly int[] roomSay = { -1, -1, -1, -1 };

        void RoomWord(int grade, Vector2 at, float size)
        {
            (roomAt[grade], roomSay[grade]) = (at, says.Count);
            Word(Book.grades[Book.Grades[grade]] + " \u00B7 " + Many(grade), size, grade == 0 ? FrontierUi.Bright : FrontierUi.Quiet, at, FromLeft);
        }

        void FloorUpright(int kind, float x, float left, float right, float ground)
        {
            Word(Book.kinds[Book.Kinds[kind]], 14, FrontierUi.Quiet, new Vector2(x, ground - 7), FromLeft);
            Solid(new Vector2(left - 3, ground), new Vector2(right, ground), new Vector2(right - 2, ground + 2.4f), new Vector2(left - 1, ground + 2.4f), new Vector2(-9, -4.5f), 5, -6, Steel(0.45f), 0.9f);
        }

        /// <summary>The plates of one kind and one grade in a row on their floor.</summary>
        /// <param name="most">How high the one with the most tests is.</param>
        /// <param name="large">How many times as large as in the sieve they are, where they have room for it.</param>
        /// <param name="words">With the names that stand there at first.</param>
        void RowUpright(List<Thing> all, int grade, Rect lane, float ground, float most, float large, bool words)
        {
            List<Thing> called = all.FindAll(t => t.Idea.first);
            if (grade == 0)
            {
                // those with a name stand at the end, next to it, the tallest of them first: so the line to a name passes over the plates after it
                called.Sort((a, b) => b.Idea.tests.Length.CompareTo(a.Idea.tests.Length));
                all.RemoveAll(t => t.Idea.first);
                all.AddRange(called);
            }
            else if (grade == 3)
            {
                FellUpright(all, called.Count, lane, ground, large, words);
                return;
            }

            float usual = grade == 0 ? 9 : grade == 1 ? 10.6f : 11.5f, lean = grade == 2 ? 6 * large : 0, pitch = Mathf.Min(usual * large, (lane.width - lean - 8) / Mathf.Max(1, all.Count));
            large = pitch / usual;
            Vector2 deep = new Vector2(-5.6f, -2.8f) * large;
            for (int i = 0; i < all.Count; i++)
            {
                Thing t = all[i];
                t.Stands = true;
                ClockMesh.Style s = White(Light[grade], t.Index);
                s.Lasts = 0.45f;
                s.At = 0.05f + 0.20f * (3 - grade) + 0.012f * i;
                float high = most * Height(t.Idea), x = lane.x + 7 * large + i * pitch, turned = grade == 2 ? 9 + 7 * Own(t.Index, 0.618034f) : 0;
                s.Move = ClockMesh.Move.Grow;
                s.From = new Vector2(0, 12);
                Stand(new Vector2(x, ground - 1), high, 2.6f * large, turned, deep, 4, 0, s);
                if (grade == 2) Forward(t, new Vector2(x, ground - 1), high, 2.6f * large, turned, deep, 4, 0);
                float r = turned * Mathf.Deg2Rad;
                t.A = new Vector2(x - 2, ground - 1);
                t.B = t.A + high * new Vector2(Mathf.Sin(r), -Mathf.Cos(r));
                t.Reach = Mathf.Max(7, 0.7f * pitch);
            }

            if (grade != 0 || !words || called.Count == 0) return;
            // the names one under the other at the end of the row, clear of the edge of the floor and, on the uppermost floor, of the word of the room;
            // a line runs up from its plate and across to its name, over all plates after it
            const float Size = 14, Line = 16;
            float at = lane.x + 7 + all.Count * pitch - 2, line = ground - 14, top = ground;
            bool upper = Mathf.Abs(lane.y - roomAt[0].y) < 20;
            if (upper) at = Mathf.Max(at, roomAt[0].x + Wide(Book.grades[Book.Grades[0]] + " \u00B7 " + Many(0), Size) + 14);
            for (int j = called.Count - 1; j >= 0; j--)
            {
                Thing t = called[j];
                Action open = () => FrontierState.Picked = t.Pick;
                bool last = j == called.Count - 1;
                if (!last) line = Mathf.Min(line - Line, top - 4);
                top = Mathf.Min(top, t.B.y);
                // where the word of the room gives way to the name of a plate this line would run under it
                int id = upper && !last ? ClockMesh.OnlyWith(t.Index) : t.Index;
                Vector2 bend = new Vector2(last ? t.B.x + 3 : t.B.x, line);
                if (!last && line < t.B.y - 3) Hair(t.B + new Vector2(0, -1.5f), bend, 0.8f, id, 0.9f, 8);
                Hair(bend, new Vector2(at - 3, line), 0.8f, id, 0.9f, 8);
                First(t, Size, Inks[0], new Vector2(at, line), FromLeft, open);
            }
        }

        /// <summary>The fallen of one kind: three places, the pieces of one in each, and over them the names; of three names the middle one stands a line higher.</summary>
        void FellUpright(List<Thing> all, int names, Rect lane, float ground, float large, bool words)
        {
            const float Size = 14;
            float third = lane.width / Mathf.Max(3, all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                Thing t = all[i];
                t.Stands = true;
                ClockMesh.Style s = White(Light[3], t.Index);
                s.Lasts = 0.45f;
                s.At = 0.05f + 0.012f * i;
                float x = lane.x + (i + 0.5f) * third;
                BrokenUpright(t, i, new Vector2(x, ground - 1), 40 * large, s);
                if (!words || !t.Idea.first) continue;
                Action open = () => FrontierState.Picked = t.Pick;
                bool higher = names == 3 && i == 1;
                float half = 0.5f * Wide(t.Name, Size), line = ground - (higher ? 37 : 25);
                if (higher) Hair(new Vector2(x, line + 8), new Vector2(x, ground - 14), 0.8f, t.Index, 0.9f, 8);
                First(t, Size, FrontierUi.Bright, new Vector2(Mathf.Clamp(x, lane.x + half, lane.xMax - half - 4), line), Centred, open);
            }
        }

        void BrokenUpright(Thing t, int way, Vector2 at, float long_, ClockMesh.Style s)
        {
            float own = Own(t.Index, 0.754878f) - 0.5f;
            float large = long_ / 40, thick = 2.6f * large;
            Vector2 deep = new Vector2(-11, -5.5f) * large, left = at + new Vector2(-0.45f * long_, 0);
            s.Move = ClockMesh.Move.Fall;
            s.From = new Vector2(0, -60);
            s.Hidden = true;
            if (way % 2 == 0)
            {
                float turned = (27 + 10 * own) * Mathf.Deg2Rad, half = 0.52f * long_;
                Lie(left, half, thick, 27 + 10 * own, 0, -4, deep, 6, 2, s);
                Lie(left + half * new Vector2(Mathf.Cos(turned), -Mathf.Sin(turned)) + new Vector2(1, 1), 0.58f * long_, thick, -22 - 8 * own, 4, 0, deep, 6, 4, s);
            }
            else
            {
                Lie(left, 0.5f * long_, thick, 2, 0, 5, deep, 6, 2, s);
                Lie(left + new Vector2(0.53f * long_, 2), 0.55f * long_, thick, 12 + 10 * own, -5, 1, deep, 6, 4, s);
            }

            Lie(left + new Vector2(1.05f * long_, 2), 6 * large, 2 * large, 14, 2, -2, 0.4f * deep, 3, 6, s);
            t.A = left + new Vector2(0, -5);
            t.B = left + new Vector2(long_, -5);
            t.Reach = 14 * large;
        }
    }
}
