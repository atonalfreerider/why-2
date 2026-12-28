using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The sieve on a screen that stands upright: the rooms lie one over the other, the well tested on top beside the head, the fallen at the
    /// foot, and in each room three short rows, states, firms and persons. The gates are stone sills with a door, the narrower the higher.
    /// </summary>
    public sealed partial class WinsLayer
    {
        void GlanceUpright(Rect room, float e)
        {
            // the names of the well tested and of the fallen need their height; the plates of the rooms between them share what is left
            const float Word0 = 18, Sill = 6, Named = 37, Four = 70, Fell = 36;
            // beside the card only the plates are left, each room without its word
            bool words = e < 0.5f;
            float need = 2 * Named + Four + 3 * Fell + 3 * Sill + (words ? 4 * Word0 : 0), plain = Mathf.Clamp((room.height - need) / 6, 17, 34);
            float scale = room.height / (need + 6 * plain), y = room.y, left = room.x + 67;
            for (int grade = 0; grade < 4; grade++)
            {
                if (words)
                {
                    Word(Book.grades[Book.Grades[grade]] + " \u00B7 " + Many(grade), 14, grade == 0 ? FrontierUi.Bright : FrontierUi.Quiet, new Vector2(left, y + 0.5f * Word0 * scale), FromLeft);
                    y += Word0 * scale;
                }

                float first = y;
                for (int k = 0; k < 3; k++)
                {
                    float lane = (grade == 0 ? k == 2 ? Four : Named : grade == 3 ? Fell : plain) * scale;
                    float ground = y + lane - 5;
                    List<Thing> some = In(k, grade);
                    if (words) Word(Book.kinds[Book.Kinds[k]], 14, FrontierUi.Quiet, new Vector2(room.x, ground - 7), FromLeft);
                    Solid(new Vector2(left - 3, ground), new Vector2(grade == 0 && k < 2 ? room.xMax - 96 : room.xMax, ground), new Vector2(grade == 0 && k < 2 ? room.xMax - 98 : room.xMax - 2, ground + 2.4f), new Vector2(left - 1, ground + 2.4f),
                        new Vector2(-9, -4.5f), 5, -6, Steel(0.45f), 0.9f);
                    RowUpright(some, grade, new Rect(left, y, room.xMax - left, lane), ground, scale, words);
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
        }

        void RowUpright(List<Thing> all, int grade, Rect lane, float ground, float scale, bool words)
        {
            if (grade == 0)
            {
                // those with a name stand at the end, next to it
                List<Thing> named = all.FindAll(t => t.Idea.first);
                all.RemoveAll(t => t.Idea.first);
                all.AddRange(named);
            }

            float most = grade == 0 ? 31 * scale : grade == 3 ? 24 * scale : 0.80f * lane.height, pitch = grade == 0 ? 9 : grade == 1 ? 10.6f : 11.5f, lean = grade == 2 ? 6 : 0;
            pitch = Mathf.Min(pitch, (lane.width - lean - 8) / Mathf.Max(1, all.Count));
            for (int i = 0; i < all.Count; i++)
            {
                Thing t = all[i];
                t.Stands = true;
                ClockMesh.Style s = White(Light[grade], t.Index);
                s.Lasts = 0.45f;
                s.At = 0.05f + 0.20f * (3 - grade) + 0.012f * i;
                if (grade == 3)
                {
                    float third = lane.width / 3;
                    BrokenUpright(t, i, new Vector2(lane.x + (i + 0.5f) * third, ground - 1), 40 * Mathf.Min(1, scale), s);
                    if (!words || !t.Idea.first) continue;
                    Action open = () => FrontierState.Picked = t.Pick;
                    Word(t.Name, 14, FrontierUi.Plain, new Vector2(Mathf.Clamp(lane.x + (i + 0.5f) * third, lane.x + 0.5f * Wide(t.Name, 14), lane.xMax - 0.5f * Wide(t.Name, 14)), lane.y + 5.5f), Centred, t.Index, 4, open);
                    continue;
                }

                float high = most * Height(t.Idea), x = lane.x + 7 + i * pitch, turned = grade == 2 ? 9 + 7 * Own(t.Index, 0.618034f) : 0;
                s.Move = ClockMesh.Move.Grow;
                s.From = new Vector2(0, 12);
                Stand(new Vector2(x, ground - 1), high, 2.6f, turned, new Vector2(-5.6f, -2.8f), 4, 0, s);
                float r = turned * Mathf.Deg2Rad;
                t.A = new Vector2(x - 2, ground - 1);
                t.B = t.A + high * new Vector2(Mathf.Sin(r), -Mathf.Cos(r));
                t.Reach = Mathf.Max(7, 0.7f * pitch);
            }

            if (grade != 0 || !words) return;
            List<Thing> called = all.FindAll(t => t.Idea.first);
            float at = lane.x + 7 + all.Count * pitch + 10, step = Mathf.Min(17, (lane.height + 4) / Mathf.Max(1, called.Count));
            for (int j = 0; j < called.Count; j++)
            {
                Thing t = called[j];
                Action open = () => FrontierState.Picked = t.Pick;
                float line = ground - 6 - (called.Count - 1 - j) * step;
                Hair(t.B + new Vector2(0, -2), new Vector2(at - 3, line), 0.6f, ClockMesh.OnlyWith(t.Index), 0.9f, 8);
                Word(t.Name, 14, Inks[0], new Vector2(at, line), FromLeft, t.Index, 4, open);
            }
        }

        void BrokenUpright(Thing t, int way, Vector2 at, float long_, ClockMesh.Style s)
        {
            float own = Own(t.Index, 0.754878f) - 0.5f;
            Vector2 deep = new Vector2(-11, -5.5f), left = at + new Vector2(-0.45f * long_, 0);
            s.Move = ClockMesh.Move.Fall;
            s.From = new Vector2(0, -60);
            s.Hidden = true;
            if (way % 2 == 0)
            {
                float turned = (27 + 10 * own) * Mathf.Deg2Rad, half = 0.52f * long_;
                Lie(left, half, 2.6f, 27 + 10 * own, 0, -4, deep, 6, 2, s);
                Lie(left + half * new Vector2(Mathf.Cos(turned), -Mathf.Sin(turned)) + new Vector2(1, 1), 0.58f * long_, 2.6f, -22 - 8 * own, 4, 0, deep, 6, 4, s);
            }
            else
            {
                Lie(left, 0.5f * long_, 2.6f, 2, 0, 5, deep, 6, 2, s);
                Lie(left + new Vector2(0.53f * long_, 2), 0.55f * long_, 2.6f, 12 + 10 * own, -5, 1, deep, 6, 4, s);
            }

            Lie(left + new Vector2(1.05f * long_, 2), 6, 2, 14, 2, -2, 0.4f * deep, 3, 6, s);
            t.A = left + new Vector2(0, -5);
            t.B = left + new Vector2(long_, -5);
            t.Reach = 14;
        }
    }
}
