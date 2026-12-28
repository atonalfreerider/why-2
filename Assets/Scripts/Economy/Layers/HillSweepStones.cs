using System.Collections.Generic;
using UnityEngine;
using Why.Economy.Draw;

namespace Why.Economy.Layers
{
    /// <summary>
    /// What the sweep through time (<see cref="HillSweepLayer"/>) cuts from facets: a stone for an industry, a company or
    /// the households, a thin plate for one year of a layer, the ring round what is looked at. In the sweep's own frame:
    /// x to the screen's right, y up, z into the screen.
    /// </summary>
    static class SweepStones
    {
        /// <summary>How deep a stone is against its breadth: flatter than round, so that what stands close around it shows.</summary>
        const float Flat = .65f;

        /// <summary>Toward the viewer at the view's pose, from a little above: where a stone turns away from there it is lit.</summary>
        static readonly Vector3 Eye = new Vector3(0, .14f, -.99f);

        static readonly float Phi = (1 + Mathf.Sqrt(5)) * .5f;

        static readonly Vector3[] Twelve =
        {
            new Vector3(-1, Phi, 0), new Vector3(1, Phi, 0), new Vector3(-1, -Phi, 0), new Vector3(1, -Phi, 0), new Vector3(0, -1, Phi), new Vector3(0, 1, Phi),
            new Vector3(0, -1, -Phi), new Vector3(0, 1, -Phi), new Vector3(Phi, 0, -1), new Vector3(Phi, 0, 1), new Vector3(-Phi, 0, -1), new Vector3(-Phi, 0, 1),
        };

        static readonly int[][] Twenty =
        {
            new[] { 0, 11, 5 }, new[] { 0, 5, 1 }, new[] { 0, 1, 7 }, new[] { 0, 7, 10 }, new[] { 0, 10, 11 }, new[] { 1, 5, 9 }, new[] { 5, 11, 4 },
            new[] { 11, 10, 2 }, new[] { 10, 7, 6 }, new[] { 7, 1, 8 }, new[] { 3, 9, 4 }, new[] { 3, 4, 2 }, new[] { 3, 2, 6 }, new[] { 3, 6, 8 },
            new[] { 3, 8, 9 }, new[] { 4, 9, 5 }, new[] { 2, 4, 11 }, new[] { 6, 2, 10 }, new[] { 8, 6, 7 }, new[] { 9, 8, 1 },
        };

        static readonly Vector3[] Six = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        static readonly int[][] Eight =
        {
            new[] { 0, 2, 4 }, new[] { 4, 2, 1 }, new[] { 1, 2, 5 }, new[] { 5, 2, 0 }, new[] { 0, 4, 3 }, new[] { 4, 1, 3 }, new[] { 1, 5, 3 }, new[] { 5, 0, 3 },
        };

        /// <summary>
        /// A cut stone that looks about 1 in radius: twenty facets, or eight for a small one, each stone turned and uneven in its
        /// own way (<paramref name="seed"/>). <paramref name="lit"/>: light on the sides where it turns away; what is only
        /// estimated has none.
        /// </summary>
        public static void Stone(Cut cut, Vector3 middle, float r, int seed, Color colour, bool large, bool lit)
        {
            var points = large ? Twelve : Six;
            var faces = large ? Twenty : Eight;
            var chance = new System.Random(seed);
            float Next() => (float)chance.NextDouble();
            // the eight-faced one turns only a little, so that it stays a gem seen from the front
            var turn = large ? Quaternion.Euler(360 * Next(), 360 * Next(), 360 * Next()) : Quaternion.Euler(24 * Next() - 12, 30 + 30 * Next(), 40 * Next() - 20);
            float reach = large ? 1.07f : 1.2f;
            var at = new Vector3[points.Length];
            for (int i = 0; i < at.Length; i++)
            {
                Vector3 p = turn * points[i].normalized * (reach * (.9f + .2f * Next()));
                p.z *= Flat;
                at[i] = p;
            }

            var seen = new bool[faces.Length];
            var sharing = new Dictionary<int, int>();
            for (int f = 0; f < faces.Length; f++)
            {
                Vector3 a = at[faces[f][0]], b = at[faces[f][1]], c = at[faces[f][2]], n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, a + b + c) < 0) n = -n;
                seen[f] = Vector3.Dot(n, Eye) > 0;
                for (int k = 0; k < 3; k++)
                {
                    int key = Side(faces[f], k);
                    sharing[key] = (sharing.TryGetValue(key, out int was) ? was : 0) + (seen[f] ? 1 : 0);
                }
            }

            float quiet = cut.Quiet, fill = cut.Fill;
            cut.Quiet = lit ? .05f : 0;
            cut.Fill = lit ? .22f : .12f;
            for (int f = 0; f < faces.Length; f++)
            {
                Vector3 sides = Vector3.zero;
                for (int k = 0; lit && k < 3; k++) sides[k] = sharing[Side(faces[f], k)] == 1 ? 1 : 0;
                cut.Tri(middle + at[faces[f][0]] * r, middle + at[faces[f][1]] * r, middle + at[faces[f][2]] * r, colour, sides);
            }

            cut.Quiet = quiet;
            cut.Fill = fill;
        }

        /// <summary>One number for the side of a face that lies opposite to its corner k.</summary>
        static int Side(int[] face, int k)
        {
            int a = face[(k + 1) % 3], b = face[(k + 2) % 3];
            return Mathf.Min(a, b) * 64 + Mathf.Max(a, b);
        }

        /// <summary>A thin plate facing the viewer, <paramref name="half"/> broad to each side and <paramref name="high"/> up and
        /// down, its middle raised toward the viewer so that its facets take their own tones.</summary>
        public static void Plate(Cut cut, Vector3 at, float half, float high, int corners, Color colour, float rim)
        {
            Vector3 m = at + new Vector3(0, 0, -.45f * half);
            Vector3 Corner(int i)
            {
                float a = Mathf.PI * (.5f + 2f * i / corners);
                return at + new Vector3(Mathf.Cos(a) * half * 1.1f, Mathf.Sin(a) * high, 0);
            }

            for (int i = 0; i < corners; i++) cut.Tri(Corner(i), Corner(i + 1), m, colour, new Vector3(0, 0, rim));
        }

        /// <summary>A ring of cut plates facing the viewer.</summary>
        public static void Ring(Cut cut, Vector3 middle, float inner, float thick, int plates, Color colour, float rim)
        {
            Vector3 On(float a, float r) => middle + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
            for (int i = 0; i < plates; i++)
            {
                float a = 2 * Mathf.PI * (i + .12f) / plates, b = 2 * Mathf.PI * (i + .88f) / plates;
                cut.Quad(On(a, inner), On(a, inner + thick), On(b, inner + thick), On(b, inner), colour, rim);
            }
        }
    }
}
