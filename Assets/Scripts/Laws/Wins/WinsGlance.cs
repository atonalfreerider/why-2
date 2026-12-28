using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The first glance: a sieve. Three floors, states above, firms, persons; four rooms from the fallen at the left to the well tested at the
    /// right, parted by three gates of cut stone with a door on every floor, each narrower than the one before. An idea is a thin plate, the
    /// whiter the better it was tested and the taller the more often. The fallen lie broken before the first gate, the hardly tested lean, the
    /// well tested stand. Beyond the last gate a head looks at them, and now and then a light runs from one of them to its eye.
    /// </summary>
    public sealed partial class WinsLayer
    {
        /// <summary>Tests a plate must have to stand as high as any.</summary>
        const float Often = 10;

        static float Height(WinsBook.Idea i) => Mathf.Lerp(0.42f, 1, Mathf.Clamp01((i.tests.Length - 1) / (Often - 1)));

        /// <summary>How many ideas are tested so well.</summary>
        int Many(int grade)
        {
            int n = 0;
            foreach (Thing t in things) n += t.Idea != null && Book.Grade(t.Idea) == grade ? 1 : 0;
            return n;
        }

        /// <summary>The ideas of a kind and a grade; those with a name at first are spread over the row, the longest name foremost.</summary>
        List<Thing> In(int kind, int grade)
        {
            List<Thing> all = new List<Thing>(), named = new List<Thing>();
            foreach (Thing t in things)
            {
                if (t.Idea == null || Book.Kind(t.Idea) != kind || Book.Grade(t.Idea) != grade) continue;
                (t.Idea.first ? named : all).Add(t);
            }

            named.Sort((a, b) => b.Name.Length.CompareTo(a.Name.Length));
            int n = all.Count + named.Count;
            // three fallen: the longest name over the one in the middle, the others beside it
            if (grade == 3 && named.Count > 1) (named[0], named[1]) = (named[1], named[0]);
            for (int j = 0; j < named.Count; j++) all.Insert(Mathf.Min(all.Count, grade == 3 && named.Count == 2 ? 2 * j : Mathf.RoundToInt(j * n / (float)named.Count)), named[j]);
            return all;
        }

        void Glance(Rect room, bool tall, float e)
        {
            if (tall)
            {
                GlanceUpright(room, e);
                return;
            }

            const float Front = 9, Gate = 74, Thick = 20;
            Vector2 deep = new Vector2(-70, -34), half = 0.5f * deep;
            const float Far = 42;
            float storey = room.height / 3, zone = Mathf.Lerp(212, 12, e), start = room.x + 124, right = room.xMax - zone, run = right - start - 3 * Gate;
            float[] share = { 0.180f, 0.232f, 0.363f, 0.225f }, from = new float[4], to = new float[4], floors = new float[3], day = { 0.16f, 0.20f, 0.26f, 0.42f };
            float at = start;
            for (int r = 0; r < 4; r++)
            {
                from[r] = at;
                at = to[r] = at + run * share[r];
                at += Gate;
            }

            for (int k = 0; k < 3; k++) floors[k] = room.y + (k + 1) * storey - Front;
            float most = 0.50f * storey;

            // the floors, a slab for each room, and their names
            for (int k = 0; k < 3; k++)
            {
                for (int r = 0; r < 4; r++)
                {
                    float a = from[r] - half.x - (r == 0 ? 14 : 0.5f * Gate - 2), b = to[r] - half.x + (r == 3 ? 16 : 0.5f * Gate - 2);
                    Solid(new Vector2(a, floors[k]), new Vector2(b, floors[k]), new Vector2(b - 5, floors[k] + Front), new Vector2(a + 5, floors[k] + Front), deep, Far, 0, Steel(day[r]), 1.6f);
                }

                Word(Book.kinds[Book.Kinds[k]], 17, FrontierUi.Bright, new Vector2(room.x, floors[k] + half.y - 0.25f * storey), FromLeft);
            }

            float[] through = { 0.76f, 0.68f, 0.59f }, wide = { 0.80f, 0.70f, 0.58f };
            for (int r = 0; r < 3; r++) Gateway(to[r] + 14 - half.x, room.y - deep.y, floors, Front, deep, Far, Thick, 0.5f - 0.5f * wide[r], 0.5f + 0.5f * wide[r], through[r] * storey, 0.5f * (day[r] + day[r + 1]) + 0.04f);

            for (int r = 0; r < 4; r++)
            {
                Word(Book.grades[Book.Grades[3 - r]] + " \u00B7 " + Many(3 - r), 16.5f, r == 3 ? FrontierUi.Bright : FrontierUi.Quiet, new Vector2(0.5f * (from[r] + to[r]), room.y - 13), Centred);
            }

            for (int k = 0; k < 3; k++)
            {
                float ground = floors[k] + half.y;
                for (int r = 0; r < 4; r++)
                {
                    int grade = 3 - r;
                    List<Thing> all = In(k, grade);
                    float lean = grade == 2 ? 26 : 0, a = from[r] + 6, b = to[r] - lean;
                    float pitch = all.Count > 1 ? Mathf.Min((b - a) / (all.Count - 1), grade == 0 ? 25 : grade == 1 ? 21 : 24) : 0, thick = 5;
                    // a short row stands close to its next gate: it has come so far
                    float first = grade == 3 ? a : b - pitch * (all.Count - 1);
                    for (int i = 0; i < all.Count; i++)
                    {
                        Thing t = all[i];
                        t.Stands = true;
                        float high = most * Height(t.Idea), x = first + i * pitch, came = 0.05f + 0.75f * (x - start) / run;
                        ClockMesh.Style s = White(Light[grade], t.Index);
                        s.Lasts = 0.45f;
                        s.At = came;
                        if (grade == 3)
                        {
                            Broken(t, i + k, new Vector2(Mathf.Lerp(from[r] + 10, to[r] - 62, all.Count > 1 ? i / (all.Count - 1f) : 0.55f), ground), high, s);
                            continue;
                        }

                        s.Move = ClockMesh.Move.Grow;
                        s.From = new Vector2(0, 30);
                        float turned = grade == 2 ? 9 + 7 * Own(t.Index, 0.618034f) : grade == 1 ? 3 * (Own(t.Index, 0.618034f) - 0.5f) : 0;
                        Vector2 own = new Vector2(-15, -7.2f);
                        Stand(new Vector2(x, ground) - 0.5f * own, high, thick, turned, own, 8, -0.5f * Far + 4, s);
                        float r0 = turned * Mathf.Deg2Rad;
                        t.A = new Vector2(x - 4, ground - 2);
                        t.B = t.A + high * new Vector2(Mathf.Sin(r0), -Mathf.Cos(r0));
                        t.Reach = Mathf.Max(8, 0.62f * pitch);
                    }

                    if (e < 0.5f) Flags(all, grade, ground, most, from[r], to[r]);
                }
            }

            // the head stands on the height of the middle floor and looks at what has come through
            PlaceHead(new Vector2(right + 0.58f * zone, floors[1] + half.y - 0.80f * most), 0.94f * storey);
        }

        /// <summary>The names that stand there at first: over the fallen in the middle, over the others as flags, the longest at the left and highest.</summary>
        void Flags(List<Thing> all, int grade, float ground, float most, float from, float to)
        {
            List<Thing> named = all.FindAll(t => t.Idea.first);
            const float Size = 16.5f, Line = 22;
            for (int j = 0; j < named.Count; j++)
            {
                Thing t = named[j];
                Action open = () => FrontierState.Picked = t.Pick;
                if (grade == 3)
                {
                    // over its pieces, but between the names of the floors and the gate; one line higher than the next, so that none meets another
                    float half = 0.5f * Wide(t.Name, Size), own = 0.5f * (t.A.x + t.B.x), x = Mathf.Clamp(own, from - 34 + half, to + 2 - half), y = ground - 80 - (named.Count < 3 ? named.Count - 1 - j : j == 1 ? 2 : j == 0 ? 1 : 0) * Line;
                    Hair(new Vector2(own, y + 11), new Vector2(own, Mathf.Min(t.A.y, t.B.y) - 28), 0.55f, ClockMesh.OnlyWith(t.Index));
                    Word(t.Name, Size, Inks[0], new Vector2(x, y), Centred, t.Index, 4, open);
                    continue;
                }

                float at = t.B.x + 1, line = ground - most - 16 - (named.Count - 1 - j) * Line;
                Hair(new Vector2(at, line + 9), new Vector2(at, t.B.y - 6), 0.55f, ClockMesh.OnlyWith(t.Index));
                Word(t.Name, Size, Inks[grade], new Vector2(Mathf.Max(from - 6, at - 30), line), FromLeft, t.Index, 4, open);
            }
        }

        /// <summary>An idea that fell: its plate lies there broken, in one of three ways: over its own stump, fallen in on itself, or flat and torn through.</summary>
        void Broken(Thing t, int way, Vector2 at, float long_, ClockMesh.Style s)
        {
            float own = Own(t.Index, 0.754878f) - 0.5f, length = 40 + 0.34f * long_, thick = 5;
            Vector2 deep = new Vector2(-24, -11.5f);
            s.Move = ClockMesh.Move.Fall;
            s.From = new Vector2(-10, -140);
            s.Hidden = true;
            s.Lasts = 0.5f;
            float high = 12;
            if (way % 3 == 0)
            {
                high = 36 + 12 * own;
                ClockMesh.Style stays = s;
                (stays.Move, stays.From) = (ClockMesh.Move.Grow, new Vector2(0, 24));
                Stand(at + new Vector2(0.80f * length, 3), high, thick, 6, 0.8f * deep, 13, -16, stays);
                Lie(at + new Vector2(4, 7), 0.78f * length, thick, 28 + 8 * own, 0, -7, deep, 14, -12, s);
            }
            else if (way % 3 == 1)
            {
                float turned = 27 + 10 * own, half = 0.56f * length;
                Vector2 middle = at + new Vector2(2, 5) + half * new Vector2(Mathf.Cos(turned * Mathf.Deg2Rad), -Mathf.Sin(turned * Mathf.Deg2Rad));
                high = at.y - middle.y + 8;
                Lie(at + new Vector2(2, 5), half, thick, turned, 0, -8, deep, 14, -14, s);
                s.At += 0.10f;
                Lie(middle + new Vector2(3, 2), 0.62f * length, thick, -13 - 6 * own, 8, 0, deep, 14, -10, s);
            }
            else
            {
                Lie(at + new Vector2(2, 2), 0.50f * length, thick, 2, 0, 10, deep, 14, -14, s);
                s.At += 0.10f;
                Lie(at + new Vector2(0.52f * length, 9), 0.56f * length, thick, 11 + 8 * own, -9, 2, deep, 14, -8, s);
                high = 18;
            }

            // splinters
            s.At += 0.10f;
            Lie(at + new Vector2(0.95f * length, 13), 11, 4, 14 + 20 * own, 3, -4, 0.4f * deep, 6, -4, s);
            Lie(at + new Vector2(0.24f * length, 15), 8, 3.4f, -12 - 20 * own, 2, -4, 0.35f * deep, 6, -2, s);
            t.A = at + new Vector2(0, -0.5f * high);
            t.B = at + new Vector2(length, -0.5f * high - 4);
            t.Reach = 24;
        }

        /// <summary>
        /// A gate of cut stone across the way: a wall that runs from the front of the floors to their back, with a door on every floor. One
        /// sees the side that turns toward those who come, and how thick it is.
        /// </summary>
        /// <param name="x">Where its front edge stands on the front of the floors.</param>
        void Gateway(float x, float top, float[] floors, float front, Vector2 deep, float far, float thick, float door0, float door1, float high, float light)
        {
            Vector2 P(float u, float y) => new Vector2(x + deep.x * u, y + deep.y * u);
            ClockMesh.Style s = Steel(1.25f * light);
            void Side(float u, float v, float upper, float lower) =>
                mesh.Quad(P(u, upper), -far * u, P(u, lower), -far * u, P(v, lower), -far * v, P(v, upper), -far * v, true, true, true, true, s);
            // how thick it is: two facets that meet in a ridge
            void Edge(float u, float upper, float lower)
            {
                Vector2 a = P(u, upper), b = P(u, lower), w = new Vector2(0.55f * thick, 0), v = new Vector2(thick, 0);
                float z = -far * u;
                mesh.Quad(a, z, a + w, z + 5, b + w, z + 5, b, z, true, true, true, true, Steel(light * 1.1f));
                mesh.Quad(a + w, z + 5, a + v, z - 2, b + v, z - 2, b + w, z + 5, true, true, true, true, Steel(light));
            }

            for (int k = 0; k < floors.Length; k++)
            {
                float roof = k == 0 ? top : floors[k - 1] + front, foot = floors[k];
                Side(0, door0, roof, foot);
                Side(door0, door1, roof, foot - high);
                Side(door1, 1, roof, foot);
                Edge(0, roof, foot);
                Edge(door1, foot - high, foot);
            }
        }

        /// <summary>The name of what the pointer is on, over it, and how its tests came out; those that have their name there need none.</summary>
        void Named(Thing t)
        {
            bool tall = ScreenLayout.IsPortrait;
            if (t == null || !t.Stands || page != Page.Glance || t.Idea.first && carded <= 0)
            {
                if (page != Page.Rows || t == null || !t.Stands) Tell(default);
                else Claim(t);
                return;
            }

            string says = t.Name + (tall ? "  " : "\n<size=86%>") + Quietly(Tally(t.Idea)) + (tall ? "" : "</size>");
            float size = tall ? 14 : 18, half = 0.5f * (tall ? Wide(t.Name, size) + Wide(Tally(t.Idea), size) : Wide(t.Name, size)) + 8, wide = UiFactory.CanvasSize.x;
            float x = Mathf.Clamp(0.5f * (t.A.x + t.B.x), half + HudKit.Margin, wide - half - HudKit.Margin), y = Mathf.Min(t.A.y, t.B.y);
            // over whatever stands beside it on its floor, too: letters on plates could not be read
            foreach (Thing u in things)
            {
                if (u.Stands && Book.Kind(u.Idea) == Book.Kind(t.Idea) && Mathf.Abs(u.A.y - t.A.y) < 30 && Mathf.Abs(u.B.x - x) < half + 8) y = Mathf.Min(y, u.B.y);
            }

            Tell(Saying(says, size, FrontierUi.Bright, new Vector2(x, y - (tall ? 5 : 12)), Standing));
        }

        /// <summary>How the tests of an idea came out.</summary>
        internal static string Tally(WinsBook.Idea i) => i.For + " for, " + i.Against + " against";

        // ------------------------------------------------------------------ the head, and the light that runs to it

        const float HeadTurn = 11;

        Head head;
        Vector2 headAt;
        float headHigh;

        void MakeHead()
        {
            head = new Head(picture, "sapiens", PeoplesData.Blue, 3100, "What holds head") { Bright = 1.1f, Lives = false };
            MakeSpark();
        }

        /// <summary>Puts the head so that its eyes stand at this place, so high from the neck to the crown, looking to the left.</summary>
        void PlaceHead(Vector2 eyes, float high)
        {
            (headAt, headHigh) = (eyes, high);
            if (head?.Shape == null) return;
            float a = HeadTurn * Mathf.Deg2Rad, size = high / (head.Shape.Crown.y - head.Shape.Neck.y) * Unit;
            Quaternion looks = Quaternion.LookRotation(new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a)), Vector3.up);
            head.Place(mesh.Place(eyes.x, eyes.y) - looks * (new Vector3(0, head.Shape.EyeL.y, 0) * size), looks, size);
        }

        void DrawHead(bool on, float shown)
        {
            if (head?.Shape == null) return;
            // beside a card there is no room for it
            float much = on ? shown * Mathf.Clamp01(1 - 2.2f * carded) : 0;
            bool there = much > 0.002f;
            if (head.Shown != there) head.Shown = there;
            Spark(there && much > 0.95f);
            if (!there) return;
            head.Alpha = much;
            head.Tick();
        }

        /// <summary>Seconds from one light to the next, and how long one is on its way.</summary>
        const float SparkEvery = 4.2f, SparkRuns = 1.15f;

        GameObject spark;
        Mesh sparkCut;
        Material sparkLook;
        MeshRenderer sparkBody;
        float sparkAt;
        int sparkOf = -1, sparks;

        void MakeSpark()
        {
            sparkCut = new Mesh { name = "Light to the eye" };
            sparkLook = new Material(look) { name = "Light to the eye", renderQueue = 2111 };
            sparkLook.SetFloat(TimeId, 1000);
            sparkLook.SetFloat(ShowId, 1);
            sparkLook.SetFloat(HotId, -1);
            // three splinters, one behind the other, about the zero of their own place
            ClockMesh m = new ClockMesh();
            m.Begin(new Vector2(2, 1080), StageHigh);
            m.Shard(new Vector2(1, 540), new Vector2(1, 0), 34, 9, White(14));
            m.Shard(new Vector2(-27, 540), new Vector2(1, 0), 18, 6, White(8));
            m.Shard(new Vector2(-45, 540), new Vector2(1, 0), 11, 4, White(4));
            m.Write(sparkCut);
            sparkBody = AddMesh("Light", sparkCut, sparkLook);
            spark = sparkBody.gameObject;
            spark.transform.SetParent(picture, false);
            sparkBody.enabled = false;
        }

        void Unspark()
        {
            if (sparkCut != null) Destroy(sparkCut);
            if (sparkLook != null) Destroy(sparkLook);
        }

        /// <summary>A light on its way from one of the well tested to the eye; the head looks at that one, and where the light arrives a shard of the mind lights.</summary>
        void Spark(bool on)
        {
            if (spark == null) return;
            if (!on || time < 2)
            {
                if (sparkBody.enabled) sparkBody.enabled = false;
                sparkOf = -1;
                sparkAt = 0;
                return;
            }

            sparkAt += GraphTime.Delta;
            if (sparkOf < 0)
            {
                sparkOf = Next();
                sparkAt = 0;
                head.Glance(World(things[sparkOf].B), SparkRuns + 1.2f);
            }

            float t = (sparkAt - 0.35f) / SparkRuns;
            bool runs = t > 0 && t < 1;
            if (sparkBody.enabled != runs)
            {
                sparkBody.enabled = runs;
                if (!runs) head.Light(World(headAt) - head.Mind, new Color(0.80f, 0.90f, 1), 1);
            }

            if (runs)
            {
                float s = t * t * (3 - 2 * t);
                Vector2 a = things[sparkOf].B, b = headAt + new Vector2(-0.30f * headHigh, 0), c = new Vector2(0.5f * (a.x + b.x), Mathf.Min(a.y, b.y) - (ScreenLayout.IsPortrait ? 30 : 64));
                Vector2 At(float q) => (1 - q) * (1 - q) * a + 2 * q * (1 - q) * c + q * q * b;
                Vector2 now = At(s), way = At(Mathf.Min(1, s + 0.02f)) - At(Mathf.Max(0, s - 0.02f));
                float size = Mathf.Min(1, 6 * Mathf.Min(t, 1 - t)) * (UiFactory.CanvasSize.y > 0 ? 1080 / UiFactory.CanvasSize.y : 1) * (ScreenLayout.IsPortrait ? 0.45f : 1);
                spark.transform.localPosition = mesh.Place(now.x, now.y, 30);
                spark.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                spark.transform.localScale = new Vector3(size, size, size);
            }

            if (sparkAt < SparkEvery) return;
            sparkOf = -1;
        }

        /// <summary>The next of the well tested that sends its light: not two neighbours after one another.</summary>
        int Next()
        {
            int n = 0;
            foreach (Thing t in things) n += t.Idea != null && Book.Grade(t.Idea) == 0 ? 1 : 0;
            int k = n > 0 ? sparks++ * 7 % n : 0;
            foreach (Thing t in things)
            {
                if (t.Idea != null && Book.Grade(t.Idea) == 0 && k-- == 0) return t.Index;
            }

            return 0;
        }
    }
}
