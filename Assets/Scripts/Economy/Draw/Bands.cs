using System.Collections.Generic;
using UnityEngine;
using Why.Economy.Land;

namespace Why.Economy.Draw
{
    /// <summary>
    /// Many flows over the land as a few broad roads of cut plates (Docs/handoff/orders/S30-economy-solid.md): flows of one kind
    /// between the same two places are added up, the largest are drawn, each as wide as what it carries, and the rest is counted
    /// but not drawn (<see cref="Drawn"/>). A road rises out of the ground, keeps clear of the hills under it and comes down
    /// where it ends; it is dark where it begins and its last plate is a point, and light runs along it the way the thing flows.
    /// Filled again and again it allocates nothing once it has grown.
    /// </summary>
    public sealed class Bands
    {
        /// <summary>How the roads of one picture look, in units of the land (a hill is some 7 units high, the wave some 190 wide).</summary>
        public struct Look
        {
            /// <summary>How many are drawn at most, the widest first.</summary>
            public int Most;

            /// <summary>Breadth of the largest, and the least one is drawn at.</summary>
            public float Widest, Narrowest;

            /// <summary>How high a road stands over the straight way, at least and for each unit of its length.</summary>
            public float Rise, Arch;

            /// <summary>Pulses of light a second, and how bright they are.</summary>
            public float Speed, Light;

            /// <summary>Whether it leads somewhere: dark where it begins, a point where it ends.</summary>
            public bool Points;

            /// <summary>The amount that takes the breadth of the widest (0: the largest of this picture's). Pictures of roads that are filled apart and stand
            /// side by side give the same here, so that a road is as broad as what it carries in all of them.</summary>
            public double Of;

            /// <summary>For a picture seen from the front instead of over a land: which way a road bows out, and which way its
            /// flat side looks (both zero: it arches up and looks up).</summary>
            public Vector3 Bow, Face;

            /// <summary>Units left between two plates (0: hardly any).</summary>
            public float Gap;

            /// <summary>What most pictures take: at most 30 roads, the largest 4 units broad.</summary>
            public static Look Usual => new Look { Most = 30, Widest = 4, Narrowest = .35f, Rise = 1.2f, Arch = .1f, Speed = .25f, Light = .8f, Points = true };
        }

        sealed class Road
        {
            public int Pair, Kind;
            public Vector3 From, To, Colour;
            public double Amount;
            public float Width, Offset;
            /// <summary>The middle line as it was last cut, for pointing at it (<see cref="Nearest"/>).</summary>
            public readonly Vector3[] Line = new Vector3[42];
            public int Plates;
        }

        /// <summary>Length of a plate of the broadest road and of a narrow one, the gap between two, and how far a road stays over the ground.</summary>
        const float Plate = 5, LongPlate = 11, Gap = .22f, Over = .7f;

        readonly Dictionary<(int, int), Road> roads = new Dictionary<(int, int), Road>();
        readonly List<Road> sorted = new List<Road>(), spare = new List<Road>();
        readonly Vector3[] at = new Vector3[42], side = new Vector3[42];
        double all;

        /// <summary>How much of all that was added is drawn, 0 to 1, and in how many roads (after <see cref="Fill"/>).</summary>
        public float Drawn { get; private set; }

        public int Count { get; private set; }

        public void Clear()
        {
            spare.AddRange(sorted);
            sorted.Clear();
            roads.Clear();
            all = 0;
        }

        /// <summary>
        /// Adds a flow. <paramref name="pair"/>: the two places it joins, one number for each two (<see cref="Pair"/>);
        /// <paramref name="kind"/>: what flows, each kind a road of its own, side by side with the others between the same places.
        /// </summary>
        public void Add(int pair, int kind, Vector3 from, Vector3 to, double amount, Color colour)
        {
            if (!(amount > 0)) return;
            if (!roads.TryGetValue((pair, kind), out Road r))
            {
                if (spare.Count > 0)
                {
                    r = spare[spare.Count - 1];
                    spare.RemoveAt(spare.Count - 1);
                }
                else r = new Road();
                r.Pair = pair;
                r.Kind = kind;
                r.From = r.To = r.Colour = Vector3.zero;
                r.Amount = 0;
                r.Plates = 0;
                roads[(pair, kind)] = r;
                sorted.Add(r);
            }

            float a = (float)amount;
            r.From += from * a;
            r.To += to * a;
            r.Colour += new Vector3(colour.r, colour.g, colour.b) * a;
            r.Amount += amount;
            all += amount;
        }

        /// <summary>One number for two places, the same from both sides unless the direction counts.</summary>
        public static int Pair(int a, int b, bool directed = true) => directed || a <= b ? a * 4096 + b : b * 4096 + a;

        /// <summary>Cuts the largest roads into a builder.</summary>
        public void Fill(Cut cut, HillLandscape land, in Look look)
        {
            sorted.Sort((x, y) => y.Amount.CompareTo(x.Amount));
            Count = Mathf.Min(look.Most, sorted.Count);
            double most = look.Of > 0 ? look.Of : Count > 0 ? sorted[0].Amount : 1, shown = 0;
            for (int i = 0; i < Count; i++)
            {
                Road r = sorted[i];
                shown += r.Amount;
                r.Width = Mathf.Max(look.Narrowest, look.Widest * (float)(r.Amount / most));
            }

            Drawn = all > 0 ? (float)(shown / all) : 0;
            // kinds between the same two places lie side by side, in the order of their numbers
            for (int i = 0; i < Count; i++)
            {
                float before = 0, whole = 0;
                for (int k = 0; k < Count; k++)
                {
                    if (sorted[k].Pair != sorted[i].Pair) continue;
                    whole += sorted[k].Width;
                    if (sorted[k].Kind < sorted[i].Kind) before += sorted[k].Width;
                }

                sorted[i].Offset = before + .5f * sorted[i].Width - .5f * whole;
            }

            for (int i = 0; i < Count; i++) Lay(cut, land, sorted[i], look);
        }

        void Lay(Cut cut, HillLandscape land, Road r, in Look look)
        {
            float a = 1 / (float)r.Amount;
            Vector3 from = r.From * a, to = r.To * a;
            float length = Vector3.Distance(from, to);
            if (length < .5f) return;
            int plates = Mathf.Clamp(Mathf.RoundToInt(length * 1.1f / Mathf.Lerp(LongPlate, Plate, r.Width / look.Widest)), 3, at.Length - 1);
            // an arch just high enough to clear the ground under it
            float high = look.Rise + look.Arch * length;
            for (int i = 1; i < plates; i++)
            {
                float t = i / (float)plates, arch = 4 * t * (1 - t);
                Vector3 p = Vector3.Lerp(from, to, t);
                if (arch > .3f && land != null) high = Mathf.Max(high, (land.Ground(p.x, Mathf.Min(p.z, land.CrestZ)) + Over - p.y) / arch);
            }

            Vector3 bow = look.Bow == Vector3.zero ? Vector3.up : look.Bow;
            for (int i = 0; i <= plates; i++)
            {
                float t = i / (float)plates;
                at[i] = Vector3.Lerp(from, to, t) + bow * (4 * t * (1 - t) * high);
            }

            // its flat side looks up and toward those who stand before the crest
            Vector3 face = look.Face == Vector3.zero ? new Vector3(0, 1, .75f).normalized : look.Face;
            for (int i = 0; i <= plates; i++)
            {
                Vector3 along = at[Mathf.Min(i + 1, plates)] - at[Mathf.Max(i - 1, 0)];
                side[i] = Vector3.Cross(face, along).normalized;
                if (side[i].sqrMagnitude < .1f) side[i] = Vector3.right;
            }

            Color tier = new Color(r.Colour.x * a, r.Colour.y * a, r.Colour.z * a, 1);
            float gap = look.Gap > 0 ? Mathf.Min(.3f, .5f * look.Gap * plates / length) : Mathf.Min(.12f, .5f * Gap * plates / length), pulses = length / 26f;
            for (int i = 0; i < plates; i++)
            {
                bool last = look.Points && i == plates - 1;
                float s0 = i + gap, s1 = i + 1 - (last ? 0 : gap);
                Vector3 p0 = Vector3.Lerp(at[i], at[i + 1], s0 - i), p1 = Vector3.Lerp(at[i], at[i + 1], s1 - i);
                Vector3 e0 = Vector3.Lerp(side[i], side[i + 1], s0 - i), e1 = Vector3.Lerp(side[i], side[i + 1], s1 - i);
                Vector3 across = (e0 + e1) * .5f, up = Vector3.Cross(p1 - p0, across).normalized;
                if (Vector3.Dot(up, face) < 0) up = -up;
                float half = .5f * r.Width, t = (i + .5f) / plates;
                p0 += e0 * r.Offset;
                p1 += e1 * r.Offset;
                Color c = tier * (look.Points ? Mathf.Lerp(.45f, 1.1f, t) : 1);
                c.a = 1;
                float r0 = s0 / plates * pulses, r1 = s1 / plates * pulses, rm = .5f * (r0 + r1);
                Vector3 m = (p0 + p1) * .5f + up * Mathf.Min(.22f * r.Width, .5f);
                Vector3 a0 = p0 - e0 * half, b0 = p0 + e0 * half;
                Vector3 edge = new Vector3(0, 0, .9f), end = new Vector3(0, 0, .25f);
                cut.Tri(a0, b0, m, c, end, new Vector3(r0, r0, rm), look.Speed, look.Light);
                if (last)
                {
                    cut.Tri(b0, p1, m, c, edge, new Vector3(r0, r1, rm), look.Speed, look.Light);
                    cut.Tri(p1, a0, m, c, edge, new Vector3(r1, r0, rm), look.Speed, look.Light);
                    continue;
                }

                Vector3 b1 = p1 + e1 * half, a1 = p1 - e1 * half;
                cut.Tri(b0, b1, m, c, edge, new Vector3(r0, r1, rm), look.Speed, look.Light);
                cut.Tri(b1, a1, m, c, end, new Vector3(r1, r1, rm), look.Speed, look.Light);
                cut.Tri(a1, a0, m, c, edge, new Vector3(r1, r0, rm), look.Speed, look.Light);
            }

            System.Array.Copy(at, r.Line, plates + 1);
            r.Plates = plates;
        }

        /// <summary>A drawn pair's middle (land-local, on its widest kind) and all it carries; false where it is not drawn.</summary>
        public bool Told(int pair, out Vector3 middle, out double amount)
        {
            middle = default; amount = 0;
            for (int i = 0; i < Count && i < sorted.Count; i++)
            {
                Road r = sorted[i];
                if (r.Pair != pair || r.Plates == 0) continue;
                if (amount == 0) middle = r.Line[r.Plates / 2];
                amount += r.Amount;
            }

            return amount > 0;
        }

        /// <summary>The drawn road under a point of the screen, as its pair: the one whose middle line passes nearest, within
        /// <paramref name="within"/> pixels of it; -1 where none does.</summary>
        public int Nearest(Camera camera, in Why.Economy.Land.LandFrame frame, Vector2 pointer, float within)
        {
            int found = -1;
            for (int i = 0; i < Count && i < sorted.Count; i++)
            {
                Road r = sorted[i];
                Vector3 before = default;
                for (int k = 0; k <= r.Plates && r.Plates > 0; k++)
                {
                    Vector3 here = camera.WorldToScreenPoint(frame.World(r.Line[k]));
                    if (k > 0 && here.z > 0 && before.z > 0)
                    {
                        Vector2 along = (Vector2)here - (Vector2)before;
                        float t = along.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(pointer - (Vector2)before, along) / along.sqrMagnitude) : 0;
                        float d = Vector2.Distance(pointer, (Vector2)before + along * t);
                        if (d < within)
                        {
                            within = d;
                            found = r.Pair;
                        }
                    }

                    before = here;
                }
            }

            return found;
        }
    }
}
