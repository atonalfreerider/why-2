using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The body under the leaves of a thing: a dome cut into a few large flat faces, as far out as its lobes reach, nearly flat below.
    /// Each face is of one tier, what works on matter lowest and on knowledge at the top, as the leaves on it are. Why/ChHull draws it.
    /// It lies in the room of the pad, within 1 of its middle. Any thread.
    /// </summary>
    internal sealed class ChainHull
    {
        readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>();
        readonly List<Vector4> of = new List<Vector4>(), side0 = new List<Vector4>(), side1 = new List<Vector4>(), side2 = new List<Vector4>();

        /// <summary>A dome lies this far within its lobes, so that the leaves stand on it.</summary>
        const float Within = 0.72f;

        public void Add(int node, ChainPad pad, bool root)
        {
            System.Random chance = new System.Random(900 + node);
            float Off() => 2 * (float)chance.NextDouble() - 1;
            int m = pad.Lobe.Length;
            (int upper, int middle, int rim) = m <= 2 ? (5, 8, 10) : m <= 8 ? (6, 11, 14) : (8, 14, 20);
            Vector3 centre = Vector3.zero;
            float weight = 0;
            for (int k = 0; k < m; k++)
            {
                centre += pad.Share[k] * pad.Lobe[k];
                weight += pad.Share[k];
            }

            centre /= Mathf.Max(weight, 1e-4f);

            // rings of places from the top down, each where the lobes reach furthest that way; an underside
            float[] high = root ? new[] { 56f, 18f, -20f, -55f } : new[] { 52f, 20f, -7f };
            int[] round = root ? new[] { upper, middle, rim, upper } : new[] { upper, middle, rim };
            List<Vector3> points = new List<Vector3>();
            List<int[]> rings = new List<int[]>();
            List<float[]> turns = new List<float[]>();
            int Point(Vector3 way)
            {
                Vector3 best = centre;
                float most = float.MinValue;
                for (int k = 0; k < m; k++)
                {
                    float w = Within * pad.Wide[k];
                    Vector3 half = new Vector3(ChainPad.Broad * w, (!root && way.y < 0 ? 0.34f : ChainPad.Flat) * w, ChainPad.Broad * w), slope = Vector3.Scale(half, way);
                    float reach = Vector3.Dot(pad.Lobe[k], way) + slope.magnitude;
                    if (reach > most) (most, best) = (reach, pad.Lobe[k] + Vector3.Scale(half, slope) / Mathf.Max(slope.magnitude, 1e-5f));
                }

                points.Add(centre + (best - centre) * (1 + 0.06f * Off()));
                return points.Count - 1;
            }

            int top = Point(Vector3.up);
            for (int r = 0; r < high.Length; r++)
            {
                int n = round[r];
                int[] ring = new int[n];
                float[] turn = new float[n];
                for (int i = 0; i < n; i++)
                {
                    turn[i] = (i + (r % 2 == 1 ? 0.5f : 0) + 0.22f * Off()) / n;
                    float a = 2 * Mathf.PI * turn[i], el = Mathf.Deg2Rad * (high[r] + 6 * Off());
                    ring[i] = Point(new Vector3(Mathf.Cos(el) * Mathf.Cos(a), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(a)));
                }

                rings.Add(ring);
                turns.Add(turn);
            }

            float lowest = 0;
            foreach (int i in rings[rings.Count - 1]) lowest += points[i].y;
            lowest /= rings[rings.Count - 1].Length;
            points.Add(new Vector3(centre.x, lowest - (root ? 0.22f : 0.07f), centre.z));
            int bottom = points.Count - 1;

            List<int> face = new List<int>();
            List<bool> under = new List<bool>();
            void Face(int a, int b, int c, bool below)
            {
                Vector3 n = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                if (Vector3.Dot(n, (points[a] + points[b] + points[c]) / 3 - centre) < 0) (b, c) = (c, b);
                face.Add(a);
                face.Add(b);
                face.Add(c);
                under.Add(below);
            }

            int[] first = rings[0], last = rings[rings.Count - 1];
            for (int i = 0; i < first.Length; i++) Face(top, first[i], first[(i + 1) % first.Length], false);
            for (int r = 0; r + 1 < rings.Count; r++)
            {
                // two rings of unlike number, stitched by the turn of their places
                int[] a = rings[r], b = rings[r + 1];
                float[] ta = turns[r], tb = turns[r + 1];
                int i = 0, j = 0;
                while (i < a.Length || j < b.Length)
                {
                    float nextA = i < a.Length ? ta[(i + 1) % a.Length] + (i + 1) / a.Length : float.MaxValue;
                    float nextB = j < b.Length ? tb[(j + 1) % b.Length] + (j + 1) / b.Length : float.MaxValue;
                    if (nextA <= nextB)
                    {
                        Face(a[i % a.Length], a[(i + 1) % a.Length], b[j % b.Length], false);
                        i++;
                    }
                    else
                    {
                        Face(a[i % a.Length], b[(j + 1) % b.Length], b[j % b.Length], false);
                        j++;
                    }
                }
            }

            for (int i = 0; i < last.Length; i++) Face(last[i], bottom, last[(i + 1) % last.Length], true);

            // whose a face is: what hangs lower comes first, by how large the faces are, so that the true share is seen
            int faces = face.Count / 3;
            Vector3[] looks = new Vector3[faces];
            float[] height = new float[faces], size = new float[faces], rank = new float[faces];
            int[] order = new int[faces];
            float all = 0;
            for (int f = 0; f < faces; f++)
            {
                Vector3 a = points[face[3 * f]], b = points[face[3 * f + 1]], c = points[face[3 * f + 2]], n = Vector3.Cross(b - a, c - a);
                looks[f] = n.normalized;
                size[f] = under[f] ? 0 : n.magnitude;
                height[f] = under[f] ? -10 : (a.y + b.y + c.y) / 3 + 0.05f * Off();
                order[f] = f;
                all += size[f];
            }

            Array.Sort(height, order);
            float before = 0;
            foreach (int f in order)
            {
                rank[f] = Mathf.Min(0.999f, (before + 0.5f * size[f]) / Mathf.Max(all, 1e-5f));
                before += size[f];
            }

            Dictionary<(int, int), int> other = new Dictionary<(int, int), int>();
            for (int f = 0; f < faces; f++)
            {
                for (int k = 0; k < 3; k++) other[(face[3 * f + k], face[3 * f + (k + 1) % 3])] = f;
            }

            for (int f = 0; f < faces; f++)
            {
                // the side opposite each corner: which way the face beyond it looks, and whether the edge is the rim
                Vector4[] beyond = new Vector4[3];
                for (int k = 0; k < 3; k++)
                {
                    int a = face[3 * f + (k + 1) % 3], b = face[3 * f + (k + 2) % 3];
                    bool found = other.TryGetValue((b, a), out int g);
                    Vector3 n = found ? looks[g] : looks[f];
                    beyond[k] = new Vector4(n.x, n.y, n.z, found && under[f] != under[g] ? 1 : 0);
                }

                float own = (float)chance.NextDouble();
                for (int k = 0; k < 3; k++)
                {
                    at.Add(points[face[3 * f + k]]);
                    normal.Add(looks[f]);
                    of.Add(new Vector4(node, rank[f], own, k));
                    side0.Add(beyond[0]);
                    side1.Add(beyond[1]);
                    side2.Add(beyond[2]);
                }
            }
        }

        /// <summary>Main thread.</summary>
        public Mesh Mesh()
        {
            Mesh mesh = new Mesh { name = "Chain hulls", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetNormals(normal);
            mesh.SetUVs(0, of);
            mesh.SetUVs(1, side0);
            mesh.SetUVs(2, side1);
            mesh.SetUVs(3, side2);
            int[] index = new int[at.Count];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
