using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Personal
{
    /// <summary>"Ways ahead" in the scene: the roads, the lines of height, the light that goes with the hundred, and the hundred themselves.</summary>
    public sealed partial class WayLayer
    {
        /// <summary>Plates from the brow down to where the roads begin, on an upright screen.</summary>
        const int Trunk = 7;

        /// <summary>The broad side of a road is turned a little toward the eye (degrees), so that its breadth is seen.</summary>
        const float Bank = 8;

        static readonly Color Gold = new Color(1, 0.68f, 0.22f), Mind = new Color(0.10f, 0.30f, 1f), Paying = new Color(0.22f, 0.50f, 1f);

        float BeamLow => map.Upright ? map.Y(-60000) : -10.5f;

        float BeamHigh => highest + 1.8f;

        /// <summary>Where the light stands: at the date it tells. The hundred follow it.</summary>
        float LightX => map.X(date);

        static double Middle(AheadBook.Way way, float date)
        {
            int a = Mathf.Clamp((int)date, 0, way.money.Length - 1), b = Mathf.Min(a + 1, way.money.Length - 1);
            return Mathf.Lerp(way.money[a][2], way.money[b][2], date - a);
        }

        static float Share(AheadBook.Way way, float date)
        {
            int a = Mathf.Clamp((int)date, 0, way.feet.Length - 1), b = Mathf.Min(a + 1, way.feet.Length - 1);
            return Mathf.Lerp(way.feet[a], way.feet[b], date - a);
        }

        /// <summary>The middle of a way's road at a date, on top of its plates.</summary>
        Vector3 RoadAt(int w, float day, float flat = WayMap.Flat) =>
            map.Back(new Vector3(map.X(day), map.Y(Middle(book.ways[w], day)), 0), depth[w] * map.Fan(day), flat);

        void LayRoads()
        {
            int end = book.dates.Length - 1;
            // while the ways change places the depth is let be seen
            float flat = mix < 1 ? WayMap.Flat * (1 - 0.85f * Mathf.Sin(Mathf.PI * LifeBits.Smooth(mix))) : WayMap.Flat;
            float cos = Mathf.Cos(Bank * Mathf.Deg2Rad), sin = Mathf.Sin(Bank * Mathf.Deg2Rad);
            var side = new Vector3(0, sin, cos);
            float gap = 0.34f / (map.X(1) - map.X(0));
            for (int w = 0; w < book.ways.Length; w++)
            {
                AheadBook.Way way = book.ways[w];
                float much = glow[w], run = 0.04f + Mathf.InverseLerp(0.6f, 1.4f, much);
                for (int k = 0; k < end; k++)
                {
                    int plate = w * end + k;
                    // they open from the brow, one plate after the other
                    float there = LifeBits.Smooth(reveal * (end + 3) - k - (w == chosen ? 0 : 2));
                    if (there <= 0.01f)
                    {
                        roads.Hide(plate);
                        continue;
                    }

                    float d0 = k + gap, d1 = Mathf.Lerp(d0, k + 1 - gap, there);
                    Vector3 a = RoadAt(w, d0, flat), b = RoadAt(w, d1, flat);
                    Color colour = Middle(way, k + 1) >= 1e6 ? Gold : Mind;
                    colour.a = much;
                    Vector3 up = Vector3.Cross(side, (b - a).normalized).normalized;
                    float thick = Mathf.Lerp(0.3f, 0.52f, Mathf.InverseLerp(0.2f, 1.4f, much));
                    roads.Lay(plate, a, b, map.Half(Share(way, d0)) * there, map.Half(Share(way, d1)) * there, side, up, thick, 0.2f, colour,
                        new Vector4(k, LifeBits.Chance(plate, 3), 0.03f + 0.11f * k / end, run));
                }
            }

            int first = book.ways.Length * end;
            for (int i = 0; i < Trunk; i++)
            {
                if (!map.Upright)
                {
                    roads.Hide(first + i);
                    continue;
                }

                // on an upright screen the ways begin below the head: from the brow a chain of plates leads down to them
                Vector3 to = RoadAt(chosen, 0);
                Vector3 a = TrunkAt(brow, to, (i + 0.04f) / Trunk), b = TrunkAt(brow, to, (i + 0.94f) / Trunk);
                Color colour = Mind;
                colour.a = 1.3f;
                // one broad way, not a chain of sticks
                float broad = Mathf.Lerp(0.5f, 1.25f, (i + 0.5f) / Trunk) * LifeBits.Smooth(reveal * 6 - 0.5f * i);
                Vector3 way = (b - a).normalized, across = Vector3.Cross(way, Vector3.forward).normalized;
                if (across.sqrMagnitude < 0.5f) across = Vector3.up;
                roads.Lay(first + i, a, b, broad, broad, across, Vector3.back, 0.3f, 0.15f, colour, new Vector4(i * 0.4f - 3, LifeBits.Chance(i, 9), 0.05f, 0.8f));
            }

            roads.Apply();
        }

        static Vector3 TrunkAt(Vector3 from, Vector3 to, float t)
        {
            // out of the brow forward and down before the face to where the roads begin
            Vector3 a = from, b = from + new Vector3(5, -2, 0), c = new Vector3(to.x + 0.5f, to.y + 9, 0), d = to;
            float u = 1 - t;
            return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
        }

        void Lines()
        {
            int n = book.heights.Length;
            var v = new Vector3[n * 8];
            var soft = new Vector2[n * 8];
            var order = new int[n * 12];
            float from = map.Upright ? map.X0 + 2 : 9, to = map.X1 + 1.5f;
            for (int i = 0, o = 0; i < n; i++)
            {
                float y = map.Y(book.heights[i].money), wide = 0.075f;
                for (int part = 0; part < 2; part++)
                {
                    int k = i * 8 + part * 4;
                    float a = part == 0 ? from : from + 4, b = part == 0 ? from + 4 : to;
                    v[k] = new Vector3(a, y - wide, 0);
                    v[k + 1] = new Vector3(a, y + wide, 0);
                    v[k + 2] = new Vector3(b, y - wide, 0);
                    v[k + 3] = new Vector3(b, y + wide, 0);
                    soft[k] = new Vector2(-1, part == 0 ? 0 : 1);
                    soft[k + 1] = new Vector2(1, part == 0 ? 0 : 1);
                    soft[k + 2] = new Vector2(-1, part == 0 ? 1 : 0.5f);
                    soft[k + 3] = new Vector2(1, part == 0 ? 1 : 0.5f);
                    // soft across the line: only the middle row of a thin quad counts
                    soft[k].x = soft[k + 2].x = -0.5f;
                    soft[k + 1].x = soft[k + 3].x = 0.5f;
                    order[o++] = k;
                    order[o++] = k + 1;
                    order[o++] = k + 2;
                    order[o++] = k + 2;
                    order[o++] = k + 1;
                    order[o++] = k + 3;
                }
            }

            linesMesh.Clear();
            linesMesh.SetVertices(v);
            linesMesh.SetUVs(0, soft);
            linesMesh.SetTriangles(order, 0);
        }

        /// <summary>The light: a mesh one unit high and one wide, set where the hundred are and stretched to reach over them.</summary>
        void Beam()
        {
            if (beamMesh.vertexCount > 0) return;
            float[] up = { 0, 0.2f, 0.85f, 1 }, there = { 0, 1, 1, 0 };
            var v = new Vector3[4 * 3];
            var soft = new Vector2[4 * 3];
            var order = new int[3 * 2 * 6];
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    v[r * 3 + c] = new Vector3((c - 1) * 0.45f, up[r], 0);
                    soft[r * 3 + c] = new Vector2(c - 1, there[r]);
                }
            }

            for (int r = 0, o = 0; r < 3; r++)
            {
                for (int c = 0; c < 2; c++)
                {
                    int k = r * 3 + c;
                    order[o++] = k;
                    order[o++] = k + 3;
                    order[o++] = k + 1;
                    order[o++] = k + 1;
                    order[o++] = k + 3;
                    order[o++] = k + 4;
                }
            }

            beamMesh.SetVertices(v);
            beamMesh.SetUVs(0, soft);
            beamMesh.SetTriangles(order, 0);
        }

        /// <summary>A hundred splinters in one mesh: cut stones drawn out to a point, with fewer faces on a phone.</summary>
        static Mesh Splinters()
        {
            Vector3 nose = new Vector3(0.66f, 0, 0), tail = new Vector3(-0.50f, 0.03f, 0), top = new Vector3(-0.04f, 0.36f, 0.03f),
                foot = new Vector3(-0.14f, -0.27f, -0.02f), near = new Vector3(0.02f, 0.02f, -0.30f), far = new Vector3(-0.10f, -0.02f, 0.27f);
            Vector3[] faces = SystemInfo.deviceType == DeviceType.Handheld
                ? new[] { nose, top, near, nose, far, top, nose, near, far, top, far, near }
                : new[] { nose, top, near, nose, near, foot, nose, foot, far, nose, far, top, tail, near, top, tail, foot, near, tail, far, foot, tail, top, far };
            int n = faces.Length;
            var v = new Vector3[n * Hundred];
            var corner = new Vector3[n * Hundred];
            var who = new Vector2[n * Hundred];
            var order = new int[n * Hundred];
            for (int i = 0; i < Hundred; i++)
            {
                for (int k = 0; k < n; k++)
                {
                    int at = i * n + k;
                    v[at] = faces[k];
                    corner[at] = k % 3 == 0 ? Vector3.right : k % 3 == 1 ? Vector3.up : Vector3.forward;
                    who[at] = new Vector2(i, LifeBits.Chance(i * 8 + k / 3, 5));
                    order[at] = at;
                }
            }

            var mesh = new Mesh { name = "splinters", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, who);
            mesh.SetIndices(order, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 600);
            return mesh;
        }

        /// <summary>Where each of the hundred is this frame.</summary>
        void Place(float dt)
        {
            int end = book.dates.Length - 1, lives = Mathf.Min(Hundred, book.ways[chosen].lives.Length);
            AheadBook.Way way = book.ways[chosen];
            float time = FlowClock.Wrapped, together = Mathf.Min(1, date), high = map.Y(0) + 4;
            for (int i = 0; i < Hundred; i++)
            {
                if (i >= lives)
                {
                    at[i] = Vector4.zero;
                    continue;
                }

                AheadBook.Life life = way.lives[i];
                float c1 = LifeBits.Chance(i, 1), c2 = LifeBits.Chance(i, 2), c3 = LifeBits.Chance(i, 3), c4 = LifeBits.Chance(i, 4), c5 = LifeBits.Chance(i, 5);
                // each a little behind the light, none by more than one step of time, and with the money of that very day: no one stands
                // where the money was another
                float day = Mathf.Clamp(date - c1 * together, 0, end);
                int a = Mathf.Min((int)day, life.m.Length - 1), b = Mathf.Min(a + 1, life.m.Length - 1);
                float money = Mathf.Lerp(life.m[a], life.m[b], day - a);
                // before they have gone anywhere they are a cloud before the brow
                float setOut = Mathf.Min(1, date);
                float y = map.Y(money) + (c3 - 0.5f) * Mathf.Lerp(3.6f, 1.1f, setOut) + 0.16f * Mathf.Sin(time * (0.5f + c4) + 6.283f * c1);
                // a hair's breadth of play, to the left alone: at the end the names begin to the right of the light
                float x = map.X(day) + Mathf.Lerp((c2 - 0.15f) * 3.6f, (c2 - 1.1f) * 0.9f, setOut) + 0.14f * Mathf.Sin(time * (0.4f + 0.5f * c5) + 6.283f * c2);
                // in front of their road, never inside it
                float z = depth[chosen] * map.Fan(day) - map.Half(Share(way, day)) - 0.3f - 2.4f * c5;
                Vector3 p = map.Back(new Vector3(x, y, 0), z);

                // they leave the mind together: out through the brow and each to its place
                float out_ = Mathf.Clamp01(emerge * 1.45f - c4 * 0.45f);
                if (out_ < 1) p = out_ < 0.4f ? Vector3.Lerp(mind, brow, LifeBits.Smooth(out_ / 0.4f)) : Vector3.Lerp(brow, p, LifeBits.Smooth((out_ - 0.4f) / 0.6f));
                float away = going ? LifeBits.Smooth(gone * 1.6f - c2 * 0.6f) : 0;
                p += new Vector3((c1 - 0.5f) * 1.6f, (c3 - 0.3f) * 1.8f, 0) * away;

                // bright or dark as at the date the light tells, like the count above it
                bool paying = life.Feet(Mathf.Clamp(Mathf.RoundToInt(date), 0, end));
                pays[i] = Mathf.MoveTowards(pays[i], paying ? 1 : 0, dt * 3);
                float size = (0.78f + 0.2f * c3) * Mathf.Lerp(0.86f, 1, pays[i]) * Mathf.Min(1, out_ * 3) * (1 - away);
                if (map.Upright) size *= 1.05f;
                at[i] = new Vector4(p.x, p.y, p.z, size);
                Color colour = money >= 1e6 ? Gold : Color.Lerp(Mind, Paying, pays[i]);
                look[i] = new Vector4(colour.r, colour.g, colour.b, Mathf.Lerp(0.66f, 1, pays[i]));
                high = Mathf.Max(high, y);
            }

            highest = highest == float.MinValue ? high : Mathf.Lerp(highest, high, 1 - Mathf.Exp(-4 * dt));
            block.SetVectorArray(AtId, at);
            block.SetVectorArray(LookId, look);
            shardsR.SetPropertyBlock(block);

            Transform light = beamR.transform;
            light.localPosition = new Vector3(LightX, BeamLow, 0);
            light.localScale = new Vector3(1, Mathf.Max(1, BeamHigh - BeamLow), 1);
        }
    }
}
