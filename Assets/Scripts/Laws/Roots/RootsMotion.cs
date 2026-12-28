using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// What each figure does, slowly and never all at once, as its law says: the star turns by a thirtieth and is the same again, the ball in the
    /// bowl is pushed and swings back, the chain is lifted and falls back into its curve, the two stones press and neither gives, plates hop up the
    /// steps and end up low, steel balls run down the triangle each by another way, plates of the ball flip out and in, the tree doubles, the plates
    /// climb and stop under the ceiling, plates walk up the hill, the rings chase each other, plates slide into the funnel, seep outward, a pulse
    /// runs along the bars through the choke point, and one light glides along the spiral. Everything is a place in time: nothing is remembered.
    /// </summary>
    public sealed partial class RootsLayer
    {
        readonly Vector3[] offset = new Vector3[RootsBuild.MostParts];
        readonly Quaternion[] turned_ = new Quaternion[RootsBuild.MostParts];
        readonly float[] size = new float[RootsBuild.MostParts], lit = new float[RootsBuild.MostParts], shown = new float[RootsBuild.MostParts], pulse = new float[RootsBuild.MostParts];

        /// <summary>For each bar of the net: how far along the pulse's way its two ends lie.</summary>
        float[] barFrom, barTo;

        float netLong = 1;

        /// <summary>How far each figure leans toward the eye (RootsBuild.Tilt), in radians.</summary>
        float[] tilt;

        /// <summary>How long each figure has stood still under the pointer: its clock waits while one of its laws is pointed at.</summary>
        float[] held;
        int chanceRows = 1;
        float motionTime;

        void BuildMotion()
        {
            tilt = new float[data.forms.Length];
            for (int i = 0; i < tilt.Length; i++) tilt[i] = RootsBuild.Tilt(data.forms[i].id) * Mathf.Deg2Rad;
            held = new float[data.forms.Length];

            int net = Array.FindIndex(data.forms, f => f.id == "network");
            if (net >= 0 && build.Pieces[net].TryGetValue("links", out List<RootPart> bars))
            {
                RootsData.Form form = data.forms[net];
                int n = form.plates.Length;
                barFrom = new float[bars.Count];
                barTo = new float[bars.Count];
                int[] a = new int[bars.Count], b = new int[bars.Count];
                Vector3[] mesh = form.bodies[0].V;
                for (int k = 0; k < bars.Count; k++)
                {
                    Vector3 one = (mesh[k * 6] + mesh[k * 6 + 1] + mesh[k * 6 + 2]) / 3, two = (mesh[k * 6 + 3] + mesh[k * 6 + 4] + mesh[k * 6 + 5]) / 3;
                    a[k] = Nearest(form, one);
                    b[k] = Nearest(form, two);
                }

                // the pulse comes in at the leftmost and goes from link to link
                int[] steps = new int[n];
                int first = 0;
                for (int i = 1; i < n; i++) if (form.plates[i].At.x < form.plates[first].At.x) first = i;
                for (int i = 0; i < n; i++) steps[i] = i == first ? 0 : 99;
                for (int round = 0; round < n; round++)
                {
                    for (int k = 0; k < bars.Count; k++)
                    {
                        if (steps[a[k]] + 1 < steps[b[k]]) steps[b[k]] = steps[a[k]] + 1;
                        if (steps[b[k]] + 1 < steps[a[k]]) steps[a[k]] = steps[b[k]] + 1;
                    }
                }

                netSteps = steps;
                for (int k = 0; k < bars.Count; k++)
                {
                    barFrom[k] = steps[a[k]];
                    barTo[k] = steps[b[k]];
                    netLong = Mathf.Max(netLong, Mathf.Max(barFrom[k], barTo[k]));
                }
            }

            int chance = Array.FindIndex(data.forms, f => f.id == "chance");
            if (chance >= 0)
            {
                int n = data.forms[chance].plates.Length;
                while (chanceRows * (chanceRows + 1) / 2 < n) chanceRows++;
            }
        }

        int[] netSteps;

        static int Nearest(RootsData.Form form, Vector3 at)
        {
            int best = 0;
            for (int i = 1; i < form.plates.Length; i++)
            {
                if ((form.plates[i].At - at).sqrMagnitude < (form.plates[best].At - at).sqrMagnitude) best = i;
            }

            return best;
        }

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3 - 2 * x);
        }

        /// <summary>0 outside (0, 1), a soft hump inside.</summary>
        static float Bump(float x) => x <= 0 || x >= 1 ? 0 : 0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * x);

        static float Frac(float x) => x - Mathf.Floor(x);

        /// <summary>A chance, 0 to 1, that is always the same for the same numbers.</summary>
        static float Chance(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663);
                h ^= h >> 13;
                h *= 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }

        void Move(float now, float dt)
        {
            motionTime = now;
            // the plate under the pointer does not glide away from under it: its figure waits
            if (over != null && over.Figure >= 0) held[over.Figure] += dt;
            int parts_ = Math.Min(build.Parts.Count, RootsBuild.MostParts);
            for (int i = 0; i < parts_; i++)
            {
                offset[i] = Vector3.zero;
                turned_[i] = Quaternion.identity;
                size[i] = 1;
                lit[i] = 0;
                shown[i] = 1;
                pulse[i] = -1;
            }

            for (int f = 0; f < data.forms.Length; f++)
            {
                RootsData.Form form = data.forms[f];
                RootPart[] p = build.Plates[f];
                float s = form.size, t = now - held[f];
                switch (form.id)
                {
                    case "symmetry": Turning(f, p, t); break;
                    case "balance": Swinging(f, p, t + 1.7f, s); break;
                    case "least": Hanging(p, t + 3.1f, s); break;
                    case "game": Pressing(f, p, t, s); break;
                    case "disorder": Hopping(f, p, t, s); break;
                    case "chance": Running(f, p, t, s); break;
                    case "information": Flipping(p, t, s); break;
                    case "growth": Doubling(p, t + 4.0f); break;
                    case "limit": Climbing(p, t, s); break;
                    case "selection": Walking(f, p, t, s); break;
                    case "chase": Chasing(f, p, t); break;
                    case "pull": Sliding(p, f, t, s); break;
                    case "spread": Seeping(f, p, t, s); break;
                    case "network": Pulsing(f, p, t); break;
                    case "scaling": Gliding(f, p, t + 2.2f, s); break;
                }

                // how surely it holds shows: a model sways a little, a guess hovers
                for (int i = 0; i < p.Length; i++)
                {
                    int k = p[i].Index;
                    string grade = p[i].Plate.grade;
                    if (grade == "model") turned_[k] = Quaternion.AngleAxis(9 * Mathf.Sin(t * 0.7f + i * 2.1f), new Vector3(0.7f, 0.7f, 0)) * turned_[k];
                    else if (grade == "conjecture") offset[k] += new Vector3(0, 0.07f * s * Mathf.Sin(t * 0.9f + i), -0.02f);
                    else if (grade == "fell")
                    {
                        // what fell lies where it fell: no part of what its figure does
                        offset[k] = Vector3.zero;
                        turned_[k] = Quaternion.identity;
                        size[k] = 1;
                        lit[k] = 0;
                        pulse[k] = -1;
                    }
                }
            }

            {
                float t = now;
            Law open = LawDesk.Shown, pointed = LawDesk.Pointed;
            for (int i = 0; i < parts_; i++)
            {
                RootPart p = build.Parts[i];
                // (the stone, the cone and the other universes are the whole view's: close to a root they are out of the picture)
                float here = p.Figure >= 0 ? near[p.Figure] * lay.Figures : lay.Above * (1 - nearer);
                shown[i] *= here;
                if (p.Law != null)
                {
                    // what the picture has put away stays as it is, its law open or pointed at or not: no lone lit stone
                    if (here < 0.01f) continue;
                    if (open != null && open.id == p.Law)
                    {
                        // it comes forward and stands out
                        offset[i] += new Vector3(0, 0, -0.28f);
                        size[i] *= 1.5f + 0.06f * Mathf.Sin(t * 3);
                        lit[i] = Mathf.Max(lit[i], 1.3f);
                        shown[i] = here;
                    }
                    else if (pointed != null && pointed.id == p.Law)
                    {
                        offset[i] += new Vector3(0, 0, -0.14f);
                        size[i] *= 1.3f;
                        lit[i] = Mathf.Max(lit[i], 0.9f);
                    }
                    else if (open != null) lit[i] -= 0.25f;
                }
                else if (p.Name == "cone")
                {
                    // loose: each plank drifts by itself
                    offset[i] = new Vector3(0, 0.028f * Mathf.Sin(t * 0.55f + i * 1.3f), 0);
                    lit[i] = 0.35f * Bump(Frac(t / 7 - p.Pivot.y * 0.35f) * 3);
                }
                else if (p.Name == "bang") lit[i] = 0.25f + 0.2f * Mathf.Sin(t * 1.1f);
                else if (p.Name.Length == 6 && p.Name.StartsWith("other", StringComparison.Ordinal))
                {
                    int o = p.Name[5] - '0';
                    // the one that is pointed at stands out, the other three step back
                    lit[i] = overOther == o ? 1.1f : overOther >= 0 && overOther != Ours ? -0.3f : 0.5f * Bump(Frac(t / 9 - p.Pivot.x * 0.12f + o * 0.23f) * 5);
                    if (overOther >= 0 && overOther != Ours && overOther != o) shown[i] *= 0.4f;
                }
            }
            }
        }

        // the star turns by a thirtieth and is the same again; a light goes round its laws
        void Turning(int f, RootPart[] p, float t)
        {
            float k = Mathf.Floor(t / 5), part = Smooth(Frac(t / 5) * 2.2f);
            if (build.Pieces[f].TryGetValue("star", out List<RootPart> star)) turned_[star[0].Index] = Quaternion.AngleAxis(-12 * ((k % 30) + part), Vector3.back);
            for (int i = 0; i < p.Length; i++) lit[p[i].Index] = 0.5f * Bump(Frac(t / 8 - i / (float)p.Length) * 6);
        }

        // the ball is pushed up the side of the bowl and swings back to the middle
        void Swinging(int f, RootPart[] p, float t, float s)
        {
            float round = Mathf.Floor(t / 7), tau = t - round * 7;
            float push = Smooth(tau / 0.5f), swing = 0.66f * push * Mathf.Exp(-0.55f * Mathf.Max(tau - 0.5f, 0)) * Mathf.Cos(2.9f * Mathf.Max(tau - 0.5f, 0));
            float way = round * 2.4f;
            Vector3 dir = new Vector3(Mathf.Cos(way), 0, Mathf.Sin(way));
            Vector3 ball = dir * swing;
            ball.y = 0.95f * swing * swing;
            if (build.Pieces[f].TryGetValue("ball", out List<RootPart> b))
            {
                offset[b[0].Index] = ball * s;
                lit[b[0].Index] = 0.3f;
            }

            for (int i = 0; i < p.Length; i++)
            {
                Vector3 rel = p[i].Pivot - data.forms[f].At;
                float near_ = Mathf.Exp(-(new Vector2(rel.x, rel.z) - new Vector2(ball.x, ball.z) * s).sqrMagnitude * 30 / (s * s));
                lit[p[i].Index] = near_ * 0.7f;
                offset[p[i].Index] = new Vector3(0, -0.05f * s * near_, 0);
            }
        }

        // the chain is lifted toward a straight line, let go, and falls back into its curve
        void Hanging(RootPart[] p, float t, float s)
        {
            float tau = Frac(t / 9) * 9, up;
            if (tau < 3) up = Smooth(tau / 3);
            else if (tau < 3.8f) up = 1;
            else
            {
                float fall = tau - 3.8f;
                up = fall < 0.45f ? 1 - (fall / 0.45f) * (fall / 0.45f) : 0.22f * Mathf.Exp(-2.2f * (fall - 0.45f)) * Mathf.Abs(Mathf.Sin(8 * (fall - 0.45f)));
            }

            for (int i = 0; i < p.Length; i++)
            {
                float low = 0.55f - p[i].Plate.At.y;
                offset[p[i].Index] = new Vector3(0, low * 0.62f * up * s, 0);
                if (up > 0) turned_[p[i].Index] = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, Along(p, i), up).normalized);
                lit[p[i].Index] = 0.5f * Bump(Frac(t / 9 * 3 - i / (float)p.Length) * 5);
            }
        }

        /// <summary>The way "up" of a link of the chain: straightened out, it lies level, so it turns back by its slope.</summary>
        static Vector3 Along(RootPart[] p, int i)
        {
            Vector3 d = p[Mathf.Min(i + 1, p.Length - 1)].Pivot - p[Mathf.Max(i - 1, 0)].Pivot;
            d.z = 0;
            d.Normalize();
            if (d.x < 0) d = -d;
            return new Vector3(d.y, d.x, 0);
        }

        // two stones on the saddle press against each other, shake, and neither gives
        void Pressing(int f, RootPart[] p, float t, float s)
        {
            float tau = Frac(t / 6) * 6, press = Smooth(tau / 1.2f) * (1 - Smooth((tau - 3.6f) / 1.2f));
            if (build.Pieces[f].TryGetValue("both", out List<RootPart> two))
            {
                for (int i = 0; i < two.Count; i++)
                {
                    // each comes from its own side, toward the other
                    Vector3 side = two[i].Pivot - data.forms[f].At;
                    side.y = 0;
                    side.Normalize();
                    float shake = 0.012f * Mathf.Sin(t * 31 + i * 2) * press;
                    offset[two[i].Index] = side * ((0.2f * (1 - press) + shake) * s) + new Vector3(0, 0.05f * (1 - press) * s, 0);
                    lit[two[i].Index] = 0.8f * press;
                }
            }

            // the ground under them gives and comes back
            for (int i = 0; i < p.Length; i++)
            {
                float far = p[i].Plate.At.magnitude, near_ = Mathf.Exp(-far * far * 4);
                offset[p[i].Index] = new Vector3(0, -0.11f * s * press * near_, 0);
                lit[p[i].Index] = 0.6f * Bump(Frac(t / 6 - far * 0.3f) * 3) * press;
            }
        }

        // plates hop up to a higher step, stay a while and fall back down: most are low
        void Hopping(int f, RootPart[] p, float t, float s)
        {
            int n = p.Length;
            for (int slot = 0; slot < 3; slot++)
            {
                float at = t / 3.6f + slot * 0.337f;
                int round = (int)Mathf.Floor(at);
                float tau = Frac(at) * 3.6f;
                // the lower steps come first in the figure: one of the lower laws goes up to the place of one of the upper
                int low = slot * (n / 2) / 3 + (int)(Chance(round, slot) * (n / 2) / 3);
                int high = n / 2 + slot * (n - n / 2) / 3 + (int)(Chance(round, slot + 7) * (n - n / 2) / 3);
                low = Mathf.Clamp(low, 0, n - 1);
                high = Mathf.Clamp(high, 0, n - 1);
                float go = Smooth(tau / 0.55f) - Smooth((tau - 2.1f) / 0.75f);
                Vector3 to = p[high].Pivot + new Vector3(0, 0.17f * s, 0) - p[low].Pivot;
                float arc = Bump(tau / 0.55f) + 0.5f * Bump((tau - 2.1f) / 0.75f);
                offset[p[low].Index] = to * go + new Vector3(0, 0.3f * s * arc, 0);
                lit[p[low].Index] = 0.9f * go;
            }
        }

        // one steel ball after another runs down the triangle, each by another way
        void Running(int f, RootPart[] p, float t, float s)
        {
            if (!build.Pieces[f].TryGetValue("runner", out List<RootPart> balls)) return;
            int rows = chanceRows;
            float h = 1.80f / rows;
            const float Takes = 6.3f;
            for (int b = 0; b < balls.Count; b++)
            {
                float at = t / Takes + b / (float)balls.Count;
                int round = (int)Mathf.Floor(at);
                float u = Frac(at) * Takes / 5.2f * rows;
                int row = Mathf.Min((int)u, rows - 1);
                float frac = Mathf.Clamp01(u - row);
                int across = 0;
                for (int r = 0; r < row; r++) across += Chance(round * 31 + b, r) < 0.55f ? 1 : 0;
                int next = across + (Chance(round * 31 + b, row) < 0.55f ? 1 : 0);
                float x = Mathf.Lerp((across - row / 2f) * h * 1.12f, (next - (row + 1) / 2f) * h * 1.12f, Smooth(frac));
                float y = 0.88f + h * 0.52f - (row + frac) * h + Bump(frac) * h * 0.22f;
                int k = balls[b].Index;
                offset[k] = new Vector3(x, y, -0.2f) * s;
                turned_[k] = Quaternion.Euler(t * 140, t * 90, 0);
                size[k] = u >= rows ? Mathf.Clamp01(1 - (u - rows) * 2) : Mathf.Clamp01(u * 3);
                lit[k] = 0.4f;
                // the plate it passes lights up
                if (u < rows)
                {
                    int hit = row * (row + 1) / 2 + Mathf.Min(across, row);
                    if (hit < p.Length) lit[p[hit].Index] = Mathf.Max(lit[p[hit].Index], 0.8f * (1 - frac));
                }
            }
        }

        // a yes stands out, a no lies close: now one, now another flips
        void Flipping(RootPart[] p, float t, float s)
        {
            int n = p.Length;
            for (int slot = 0; slot < 4; slot++)
            {
                float at = t / 4.4f + slot * 0.263f;
                int round = (int)Mathf.Floor(at);
                float tau = Frac(at) * 4.4f;
                int i = Mathf.Min(n - 1, slot * n / 4 + (int)(Chance(round, slot) * (n / 4)));
                float go = Smooth(tau / 0.7f) - Smooth((tau - 2.9f) / 0.7f);
                Vector3 rel = p[i].Plate.At;
                float far = rel.magnitude, to = far > 0.8f ? 0.70f : 0.96f;
                Vector3 dir = rel / Mathf.Max(far, 1e-3f);
                offset[p[i].Index] = dir * ((to - far) * go * s);
                Vector3 axis = Vector3.Cross(dir, Vector3.up);
                if (axis.sqrMagnitude < 1e-3f) axis = Vector3.right;
                turned_[p[i].Index] = Quaternion.AngleAxis(180 * go, axis.normalized);
                lit[p[i].Index] = 0.8f * Bump(tau / 0.9f) + 0.35f * go;
            }
        }

        // from the trunk outward, one becomes two: the tree doubles, then draws in and doubles again
        void Doubling(RootPart[] p, float t)
        {
            float tau = Frac(t / 13) * 13;
            for (int i = 0; i < p.Length; i++)
            {
                int gen = 0;
                for (int k = i + 1; k > 1; k >>= 1) gen++;
                if (gen == 0) continue;
                float grown = Smooth((tau - (gen - 1) * 0.75f) / 0.8f) * (1 - 0.8f * Smooth((tau - 11.6f) / 1.3f));
                if (tau < 0.3f) grown = Mathf.Max(grown, 0.2f * (1 - tau / 0.3f));
                int parent = (i - 1) / 2;
                float back = 1 - Mathf.Lerp(0.2f, 1, grown);
                offset[p[i].Index] = (p[parent].Pivot - p[i].Pivot) * (back * 0.6f);
                size[p[i].Index] = 1 - back * 0.75f;
                lit[p[i].Index] = 0.9f * Bump((tau - (gen - 1) * 0.75f) / 1.5f);
            }
        }

        // the plates climb the curve and stop under the ceiling
        void Climbing(RootPart[] p, float t, float s)
        {
            int n = p.Length;
            float wave = Frac(t / 6.5f) * 1.45f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n, b = Bump((wave - u) * 3.2f);
                Vector3 step = p[Mathf.Min(i + 1, n - 1)].Pivot - p[i].Pivot;
                // near the top there is hardly a step left to take: the plate pushes up, meets the ceiling and stays under it
                Vector3 up = i > n - 6 ? new Vector3(0, Mathf.Max(0, data.forms[p[i].Figure].At.y + 0.60f * s - p[i].Pivot.y - p[i].Half * 0.4f), 0) : step * 0.8f;
                offset[p[i].Index] = up * b;
                lit[p[i].Index] = 0.8f * b;
            }
        }

        // a walking wave goes up the stair to the top
        void Walking(int f, RootPart[] p, float t, float s)
        {
            int n = p.Length;
            float wave = Frac(t / 8) * 1.3f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n, b = Bump((wave - u) * 5);
                Vector3 step = p[Mathf.Min(i + 1, n - 1)].Pivot - p[i].Pivot;
                offset[p[i].Index] = step * (0.6f * b) + new Vector3(0, 0.14f * s * b, 0);
                lit[p[i].Index] = 0.8f * b;
            }

            if (build.Pieces[f].TryGetValue("top", out List<RootPart> top))
            {
                lit[top[0].Index] = 1.3f * Bump((wave - 0.95f) * 2.4f);
                turned_[top[0].Index] = Quaternion.Euler(0, t * 20, 0);
            }
        }

        // two packs on one ring of ground: the large run after the small, now gaining, now falling behind
        void Chasing(int f, RootPart[] p, float t)
        {
            Vector3 middle = data.forms[f].At;
            float w = 360f / 26, phase = t * 2 * Mathf.PI / 9;
            for (int i = 0; i < p.Length; i++)
            {
                bool hunted = i % 2 == 1;
                float angle = -((t * w) % 360 + 15 * Mathf.Sin(phase - (hunted ? Mathf.PI / 2 : 0)));
                Quaternion q = Quaternion.AngleAxis(angle, Vector3.forward);
                Vector3 rel = p[i].Pivot - middle;
                offset[p[i].Index] = q * rel - rel;
                turned_[p[i].Index] = q;
                lit[p[i].Index] = 0.45f * Mathf.Max(0, Mathf.Cos(phase - (hunted ? Mathf.PI / 2 : 0)));
            }
        }

        // plates slide down the funnel into the weight, slow far out and fast near, and are there again where they were
        void Sliding(RootPart[] p, int f, float t, float s)
        {
            Vector3 middle = data.forms[f].At;
            for (int i = 0; i < p.Length; i++)
            {
                float tau = Frac(t / 12 + i * 0.618f) * 12;
                if (tau > 4.4f) continue;
                Vector3 rel = (p[i].Pivot - middle) / s;
                float r0 = new Vector2(rel.x, rel.z).magnitude;
                if (tau < 3.4f)
                {
                    float u = tau / 3.4f, r = Mathf.Max(0.2f, r0 * (1 - 0.82f * u * u * u));
                    Vector3 to = new Vector3(rel.x / Mathf.Max(r0, 1e-3f) * r, rel.y - 0.30f / r + 0.30f / Mathf.Max(r0, 1e-3f), rel.z / Mathf.Max(r0, 1e-3f) * r);
                    to.y = Mathf.Max(to.y, -0.72f);
                    offset[p[i].Index] = (to - rel) * s;
                    size[p[i].Index] = 1 - 0.85f * Smooth((u - 0.7f) / 0.3f);
                    lit[p[i].Index] = u * u;
                }
                else size[p[i].Index] = Smooth((tau - 3.4f) / 1.0f);
            }

            if (build.Pieces[f].TryGetValue("weight", out List<RootPart> w))
            {
                turned_[w[0].Index] = Quaternion.Euler(0, t * 9, 0);
                lit[w[0].Index] = 0.2f + 0.2f * Mathf.Sin(t * 1.6f);
            }
        }

        // from the middle outward, ring after ring: thick in the middle, thin outside
        void Seeping(int f, RootPart[] p, float t, float s)
        {
            Vector3 middle = data.forms[f].At;
            for (int i = 0; i < p.Length; i++)
            {
                Vector3 rel = p[i].Pivot - middle;
                Vector3 out_ = new Vector3(rel.x, 0, rel.z);
                float r = out_.magnitude / s, b = Bump(Frac(t / 5.5f - r * 0.55f) * 2.2f);
                offset[p[i].Index] = out_.normalized * (0.17f * b * s) + new Vector3(0, -0.04f * b * s, 0);
                lit[p[i].Index] = 0.9f * b;
            }
        }

        // a pulse runs along the bars and must pass the one in the middle
        void Pulsing(int f, RootPart[] p, float t)
        {
            if (barFrom == null || !build.Pieces[f].TryGetValue("links", out List<RootPart> bars)) return;
            float front = Frac(t / 5) * (netLong + 2.2f) - 0.4f;
            for (int k = 0; k < bars.Count; k++)
            {
                float a = barFrom[k], b = barTo[k], lo = Mathf.Min(a, b);
                float along = Mathf.Abs(a - b) < 0.5f ? front - lo - 0.5f : front - lo;
                if (along < -0.3f || along > 1.3f) continue;
                pulse[bars[k].Index] = a <= b ? Mathf.Clamp(along, -0.3f, 1.3f) : 1 - Mathf.Clamp(along, -0.3f, 1.3f);
                // (below 0 the shader takes it for "no light here")
                pulse[bars[k].Index] = Mathf.Max(0, pulse[bars[k].Index]);
            }

            for (int i = 0; i < p.Length; i++)
            {
                float b = Mathf.Exp(-(front - netSteps[i]) * (front - netSteps[i]) * 6);
                lit[p[i].Index] = 0.9f * b;
                size[p[i].Index] = 1 + 0.12f * b;
            }
        }

        // one light glides out along the spiral; the further, the larger what it passes
        void Gliding(int f, RootPart[] p, float t, float s)
        {
            float u = Frac(t / 11);
            float a = 2 * Mathf.PI * 2.6f * u + 0.6f, r = 0.8f * Mathf.Exp(-2.55f * (1 - u)), z = 0.55f * Mathf.Pow(1 - u, 1.4f) - 0.15f;
            if (build.Pieces[f].TryGetValue("glider", out List<RootPart> g))
            {
                int k = g[0].Index;
                offset[k] = new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), -z - 0.14f) * s;
                size[k] = (0.35f + u) * Mathf.Clamp01(u * 8) * Mathf.Clamp01((1 - u) * 8);
                turned_[k] = Quaternion.Euler(t * 60, t * 90, 0);
                lit[k] = 0.8f;
            }

            for (int i = 0; i < p.Length; i++)
            {
                float behind = u - i / (float)Mathf.Max(p.Length - 1, 1);
                lit[p[i].Index] = behind > 0 ? 0.9f * Mathf.Exp(-behind * 22) : 0;
            }
        }

        /// <summary>A part's middle in the fan's units as it stands now (the shader's place of it).</summary>
        Vector3 Standing(RootPart p)
        {
            int f = p.Figure;
            Vector3 home = f >= 0 ? data.forms[f].At : Vector3.zero;
            Vector3 r = p.Pivot + offset[p.Index] - home;
            if (p.Figure >= 0)
            {
                float c = Mathf.Cos(tilt[p.Figure]), s = Mathf.Sin(tilt[p.Figure]);
                r = new Vector3(r.x, c * r.y + s * r.z, c * r.z - s * r.y);
            }

            return f >= 0 ? FigureAt(f) + r * swell[f] : Placed(home) + r;
        }

        void WriteParts()
        {
            NativeArray<Vector4> to = parts.GetRawTextureData<Vector4>();
            int n = Math.Min(build.Parts.Count, RootsBuild.MostParts), w = RootsBuild.MostParts;
            for (int i = 0; i < n; i++)
            {
                RootPart p = build.Parts[i];
                Vector3 o = offset[i];
                Quaternion q = turned_[i];
                to[i] = new Vector4(o.x, o.y, o.z, size[i]);
                to[w + i] = new Vector4(q.x, q.y, q.z, q.w);
                to[2 * w + i] = new Vector4(p.Pivot.x, p.Pivot.y, p.Pivot.z, p.Light);
                to[3 * w + i] = new Vector4(Mathf.Max(lit[i], -0.3f), shown[i], pulse[i], p.Figure >= 0 ? tilt[p.Figure] : 0);
                Vector3 by = p.Figure >= 0 ? shift[p.Figure] : Vector3.zero;
                to[4 * w + i] = new Vector4(by.x, by.y, by.z, p.Figure >= 0 ? swell[p.Figure] : 1);
            }

            parts.Apply(false);
        }
    }
}
