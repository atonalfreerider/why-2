using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Matter
{
    /// <summary>
    /// The sign everybody knows for "this small spot, enlarged": between the body on a blade and the body on the next smaller one a
    /// wedge of dark red glass with two bright edges opens from a tiny cut diamond on the larger body to the rim of the smaller. It
    /// lies in the gap between the blades and bends as they do. Across it stand ribs, one for each ten times between the two sizes,
    /// each larger than the one before in the same proportion, so that three ribs are three zeros; the count stands in words beside
    /// the middle one. The ribs light one after the other from the spot to the large picture (Why/SpaceWedge).
    ///
    /// The wedge is laid out on the screen, between what the eye sees of the two bodies, and set into the world there, so it holds
    /// while bodies, blades and camera move. Nothing is allocated once it is built.
    /// </summary>
    public sealed class SpaceWedges
    {
        /// <summary>One end of a wedge: a body as it stands now.</summary>
        public sealed class End
        {
            public bool Here;

            /// <summary>How much of the body is there.</summary>
            public float Alpha;

            /// <summary>The blade it stands on, from the smallest.</summary>
            public int Rank;

            public float U;
            public double Size;

            /// <summary>Its middle and the small spot on it that the next smaller one is, in the world.</summary>
            public Vector3 Centre, Diamond;

            /// <summary>Its rim in the world.</summary>
            public readonly Vector3[] Outline = new Vector3[OutlinePoints];
        }

        public const int OutlinePoints = 32;

        const int Most = 12, Steps = 16, MostRibs = 6;

        /// <summary>Seconds in which the light goes from the spot over the ribs to the large picture, and starts again.</summary>
        const double CountSeconds = 6;

        const float WordsPx = 15, FadeSpeed = 2;

        /// <summary>Words stand at this share of a body's depth: the same place on the screen, and before it.</summary>
        public const float Forward = 0.7f;

        static readonly Color Measure = new Color(1f, 0.74f, 0.68f), Red = new Color(1f, 0.048f, 0.028f), Hot = new Color(1f, 0.17f, 0.075f), White = new Color(1f, 0.55f, 0.35f);

        const float Glass = 0, Line = 1, Rib = 2, Gem = 3, Dark = 4;

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 Pos;
            public Vector4 Tier;   // the colour (linear), the wedge's share that is there
            public Vector4 A;      // of a line: pixels across from its middle, half its breadth; tone; solidity
            public Vector4 B;      // kind, which rib, how many ribs, how far along the wedge (0 the spot, 1 the picture)
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4)
        };

        const MeshUpdateFlags Quietly = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        /// <summary>A mesh of loose triangles that is written anew: the glass under the bodies, the rest over them.</summary>
        sealed class Sheet
        {
            public readonly Vertex[] Vertices;
            public int Count;
            public readonly Mesh Mesh;
            public readonly MeshRenderer Renderer;

            public Sheet(string name, int room, Func<string, Mesh, Material, MeshRenderer> add, Material material)
            {
                Vertices = new Vertex[room];
                Mesh = new Mesh { name = name };
                Mesh.MarkDynamic();
                Mesh.SetVertexBufferParams(room, Layout);
                Mesh.SetIndexBufferParams(room, IndexFormat.UInt16);
                ushort[] indices = new ushort[room];
                for (int i = 0; i < room; i++) indices[i] = (ushort)i;
                Mesh.SetIndexBufferData(indices, 0, 0, room, Quietly);
                Mesh.subMeshCount = 1;
                Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
                Renderer = add(name, Mesh, material);
                Renderer.enabled = false;
            }

            public void Write()
            {
                Renderer.enabled = Count > 0;
                if (Count == 0) return;
                Mesh.SetVertexBufferData(Vertices, 0, 0, Count, 0, Quietly);
                Mesh.SetSubMesh(0, new SubMeshDescriptor(0, Count), Quietly);
            }
        }

        sealed class Wedge
        {
            public LabelSpec Label;
            public int Ribs;
            public float Alpha;
            public bool Said;
        }

        readonly Wedge[] wedges = new Wedge[Most + 4];
        Sheet under, over;
        Material glass, lines;
        static readonly int BeatId = Shader.PropertyToID("_Beat");

        // the wedge being laid out
        readonly Vector2[] left = new Vector2[Steps + 1], right = new Vector2[Steps + 1], rim = new Vector2[OutlinePoints];
        readonly List<(Vector2 middle, Vector2 half)> discs = new List<(Vector2, Vector2)>(Most + 4);
        Camera cam;
        float depthFrom, depthTo, px, there;

        /// <summary>The words of every gap between two blades, shown where its wedge stands.</summary>
        public void Prepare(GraphContext ctx, IReadOnlyList<SpaceGap> gaps)
        {
            foreach (SpaceGap gap in gaps)
            {
                if (gap.Rank >= wedges.Length) continue;
                Wedge wedge = new Wedge
                {
                    Ribs = Mathf.Clamp(gap.Ribs, 0, MostRibs),
                    Label = new LabelSpec
                    {
                        Text = gap.Words, Priority = 57, SizePx = WordsPx, Color = Measure, Fixed = true, Align = TextAlignmentOptions.Center, Ids = SpaceShells.Ids,
                        Hidden = true, Fallbacks = new Vector2[2]
                    }
                };
                wedges[gap.Rank] = wedge;
                ctx.Labels.Add(wedge.Label);
            }
        }

        /// <summary>Which gaps a view counts in words: all of them, but not where the whole wheel is small on the screen.</summary>
        public void Words(string view, bool tall)
        {
            for (int rank = 0; rank < wedges.Length; rank++)
                if (wedges[rank] != null)
                    wedges[rank].Said = view != "overview" || rank == 9 && !tall || rank == 1;
        }

        /// <summary>From the layer's Upload: the glass goes right after the blades, the edges, ribs and diamonds over the bodies.</summary>
        public void Build(Func<string, Mesh, Material, MeshRenderer> add)
        {
            Shader shader = Shader.Find("Why/SpaceWedge");
            if (shader == null)
            {
                Debug.LogError("[Why] shader Why/SpaceWedge is missing: no size is shown as a spot of the next");
                return;
            }

            glass = new Material(shader) { renderQueue = GraphMaterials.QueueMatter - 297 };
            lines = new Material(shader) { renderQueue = GraphMaterials.QueueMatter + 12 };
            under = new Sheet("SpaceWedgesGlass", Most * Steps * 12, add, glass);
            over = new Sheet("SpaceWedges", Most * (Steps * 12 + MostRibs * 36 + 48), add, lines);
        }

        /// <summary>
        /// Lays out the wedges between every two bodies on neighbouring blades. <paramref name="ends"/>: by the rank of their blade, the
        /// bodies that stand now (an end that is not here ends no wedge).
        /// </summary>
        public void Tick(GraphContext ctx, CameraRig rig, End[] ends)
        {
            if (under == null) return;
            cam = rig.Cam;
            px = Mathf.Max(1f, Mathf.Min(cam.pixelWidth, cam.pixelHeight) / 1080f);
            under.Count = over.Count = 0;
            bool moved = false;
            int drawn = 0;
            for (int rank = 0; rank < wedges.Length; rank++)
            {
                Wedge wedge = wedges[rank];
                if (wedge == null) continue;
                End small = rank < ends.Length ? ends[rank] : null, large = rank + 1 < ends.Length ? ends[rank + 1] : null;
                bool both = small != null && large != null && small.Here && large.Here && drawn < Most;
                wedge.Alpha = Mathf.MoveTowards(wedge.Alpha, both ? 1 : 0, GraphTime.Delta * FadeSpeed);
                there = small != null && large != null ? wedge.Alpha * Mathf.Min(small.Alpha, large.Alpha) : 0;
                bool shown = there > 0.01f && drawn < Most && Lay(wedge, large, small, ends, ref moved);
                if (shown) drawn++;
                if (wedge.Label.Hidden != !(shown && wedge.Said && there > 0.6f))
                {
                    wedge.Label.Hidden = !wedge.Label.Hidden;
                    moved = true;
                }
            }

            under.Write();
            over.Write();
            float beat = (float)(FlowClock.Seconds % CountSeconds);
            glass.SetFloat(BeatId, beat);
            lines.SetFloat(BeatId, beat);
            if (moved) ctx.Labels.MarkDirty();
        }

        Vector2 Screen(Vector3 w, out float depth)
        {
            Vector3 s = cam.WorldToScreenPoint(w);
            depth = s.z;
            return s;
        }

        /// <summary>The place in the world of a point of the screen, so far along the wedge.</summary>
        Vector3 World(Vector2 s, float along) => cam.ScreenToWorldPoint(new Vector3(s.x, s.y, Mathf.Lerp(depthFrom, depthTo, along)));

        bool Lay(Wedge wedge, End large, End small, End[] ends, ref bool moved)
        {
            Vector2 apex = Screen(large.Diamond, out depthFrom), middle = Screen(small.Centre, out depthTo), home = Screen(large.Centre, out float depthHome);
            if (depthFrom <= 0 || depthTo <= 0 || depthHome <= 0) return false;
            Vector2 axis = middle - apex;
            float length = axis.magnitude;
            if (length < 1) return false;
            Vector2 ahead = axis / length, aside = new Vector2(-ahead.y, ahead.x);

            // the rim of the smaller body, and the two places where lines from the spot just touch it
            float reach = 0;
            for (int i = 0; i < OutlinePoints; i++)
            {
                rim[i] = Screen(small.Outline[i], out float _);
                reach = Mathf.Max(reach, (rim[i] - middle).magnitude);
            }

            if (length < 1.2f * reach) return false;
            float most = -9, least = 9;
            Vector2 upper = middle, lower = middle;
            foreach (Vector2 q in rim)
            {
                Vector2 d = q - apex;
                float angle = Mathf.Atan2(Vector2.Dot(d, aside), Vector2.Dot(d, ahead));
                if (angle > most) (most, upper) = (angle, q);
                if (angle < least) (least, lower) = (angle, q);
            }

            Vector2 bend = Bend(large, small, ahead, aside, length);
            for (int i = 0; i <= Steps; i++)
            {
                float s = i / (float)Steps, a = 2 * s * (1 - s);
                left[i] = (1 - s) * (1 - s) * apex + a * ((apex + upper) * 0.5f + bend) + s * s * upper;
                right[i] = (1 - s) * (1 - s) * apex + a * ((apex + lower) * 0.5f + bend) + s * s * lower;
            }

            // the stretch of the wedge that lies in the dark between the two
            float homeReach = 0;
            for (int i = 0; i < OutlinePoints; i += 2) homeReach = Mathf.Max(homeReach, (Screen(large.Outline[i], out float _) - home).magnitude);
            float from = 1, to = 0;
            for (int i = 1; i <= 64; i++)
            {
                float s = i / 64f;
                Vector2 m = 0.5f * (At(left, s) + At(right, s));
                if ((m - home).magnitude < 0.92f * homeReach || (m - middle).magnitude < 1.02f * reach) continue;
                from = Mathf.Min(from, s);
                to = Mathf.Max(to, s);
            }

            if (to <= from)
            {
                from = 0.35f;
                to = 0.7f;
            }

            Glaze();
            Edges();
            Ribs(wedge.Ribs, from, to);
            Diamond(apex);
            Discs(ends);
            Words(wedge, from, to, ref moved);
            return true;
        }

        /// <summary>A wedge bends as the blades between its two bodies do.</summary>
        Vector2 Bend(End large, End small, Vector2 ahead, Vector2 aside, float length)
        {
            if (Mathf.Abs(large.U - small.U) < 1e-5f) return default;
            double size = 0.5 * (large.Size + small.Size);
            Vector2 On(float u) => Screen(GraphWarp.ToWorld(u, GraphStyle.MatterY, SpaceLaw.Now.Rho(u, size)), out float _);
            Vector2 a = On(large.U), b = On(small.U), m = On(0.5f * (large.U + small.U));
            Vector2 chord = b - a;
            if (chord.sqrMagnitude < 1) return default;
            Vector2 normal = new Vector2(-chord.y, chord.x).normalized;
            float sag = Vector2.Dot(m - 0.5f * (a + b), normal) * Mathf.Min(length / chord.magnitude, 1);
            Vector2 way = normal * sag;
            // across the wedge only, and never far enough to make a hook of it
            return aside * Mathf.Clamp(2 * Vector2.Dot(way, aside), -0.22f * length, 0.22f * length);
        }

        static Vector2 At(Vector2[] line, float s)
        {
            float x = Mathf.Clamp01(s) * Steps;
            int i = Mathf.Min((int)x, Steps - 1);
            return Vector2.Lerp(line[i], line[i + 1], x - i);
        }

        void Put(Sheet sheet, Vector2 s, float along, Color tier, float across, float half, float tone, float solid, float kind, float rib, float ribs)
        {
            if (sheet.Count >= sheet.Vertices.Length) return;
            sheet.Vertices[sheet.Count++] = new Vertex
            {
                Pos = World(s, along), Tier = new Vector4(tier.r, tier.g, tier.b, there), A = new Vector4(across, half, tone, solid), B = new Vector4(kind, rib, ribs, along)
            };
        }

        void Face(Sheet sheet, Vector2 a, Vector2 b, Vector2 c, float sa, float sb, float sc, Color tier, float tone, float solid, float kind, float rib = 0, float ribs = 0)
        {
            Put(sheet, a, sa, tier, 0, 1, tone, solid, kind, rib, ribs);
            Put(sheet, b, sb, tier, 0, 1, tone, solid, kind, rib, ribs);
            Put(sheet, c, sc, tier, 0, 1, tone, solid, kind, rib, ribs);
        }

        /// <summary>A lit line from a to b, so many pixels broad on either side of its middle.</summary>
        void Stroke(Vector2 a, Vector2 b, float sa, float sb, float half, Color tier, float light, float rib = 0, float ribs = 0)
        {
            Vector2 way = b - a;
            if (way.sqrMagnitude < 1e-4f) return;
            way.Normalize();
            float reach = half + 1.5f * px;
            Vector2 n = new Vector2(-way.y, way.x) * reach;
            a -= way * (0.35f * half);
            b += way * (0.35f * half);
            Put(over, a - n, sa, tier, -reach, half, light, 1, Line, rib, ribs);
            Put(over, a + n, sa, tier, reach, half, light, 1, Line, rib, ribs);
            Put(over, b - n, sb, tier, -reach, half, light, 1, Line, rib, ribs);
            Put(over, b - n, sb, tier, -reach, half, light, 1, Line, rib, ribs);
            Put(over, a + n, sa, tier, reach, half, light, 1, Line, rib, ribs);
            Put(over, b + n, sb, tier, reach, half, light, 1, Line, rib, ribs);
        }

        static float Own(int i) => FacetMesh.Chance(i, 41);

        /// <summary>The glass: two rows of facets from the spot to the rim, each in a tone of its own.</summary>
        void Glaze()
        {
            for (int i = 0; i < Steps; i++)
            {
                float s = i / (float)Steps, t = (i + 1f) / Steps;
                Vector2 l0 = left[i], l1 = left[i + 1], r0 = right[i], r1 = right[i + 1], m0 = 0.5f * (l0 + r0), m1 = 0.5f * (l1 + r1);
                // the half toward the light takes more of it
                Face(under, l0, m0, l1, s, s, t, Red, 0.15f + 0.14f * Own(4 * i), 0.74f, Glass);
                Face(under, m0, m1, l1, s, t, t, Red, 0.12f + 0.12f * Own(4 * i + 1), 0.74f, Glass);
                Face(under, m0, r0, m1, s, s, t, Red, 0.06f + 0.08f * Own(4 * i + 2), 0.74f, Glass);
                Face(under, r0, r1, m1, s, t, t, Red, 0.05f + 0.08f * Own(4 * i + 3), 0.74f, Glass);
            }
        }

        void Edges()
        {
            for (int i = 0; i < Steps; i++)
            {
                float s = i / (float)Steps, t = (i + 1f) / Steps;
                Stroke(left[i], left[i + 1], s, t, 1.25f * px, Hot, 1.25f);
                Stroke(right[i], right[i + 1], s, t, 1.25f * px, Hot, 1.25f);
            }
        }

        /// <summary>The ribs: so far apart that each is as much larger than the one before as the last was.</summary>
        void Ribs(int ribs, float from, float to)
        {
            // the span they stand in: they grow with their distance from the spot, so their places grow by a factor
            float a = Mathf.Max(from, 0.34f * to), b = to;
            for (int k = 0; k < ribs; k++)
            {
                float s = a * Mathf.Pow(b / a, (k + 0.5f) / ribs);
                Vector2 l = At(left, s), r = At(right, s), across = r - l;
                float width = across.magnitude;
                if (width < 2) continue;
                across /= width;
                Vector2 along = 0.5f * (At(left, s + 0.02f) + At(right, s + 0.02f) - At(left, s - 0.02f) - At(right, s - 0.02f));
                along = along.sqrMagnitude > 0 ? along.normalized : new Vector2(-across.y, across.x);
                // a plank with pointed ends that stand out past the edges, bent a little to the picture it leads to
                float thick = Mathf.Min((3f + 1.8f * k) * px, 0.2f * width), over2 = (7 + 2 * k) * px;
                Vector2 p = l - across * over2, q = r + across * over2, m = 0.5f * (l + r) + along * thick, n = 0.5f * (l + r) - along * thick;
                Color tone = Color.Lerp(Red, Hot, 0.5f);
                Face(this.over, p, m, n, s, s, s, tone, 0.95f, 1, Rib, k, ribs);
                Face(this.over, m, q, n, s, s, s, tone, 0.6f, 1, Rib, k, ribs);
                Stroke(p, m, s, s, 0.9f * px, Hot, 1.1f, k + 1, ribs);
                Stroke(m, q, s, s, 0.9f * px, Hot, 1.1f, k + 1, ribs);
                Stroke(p, n, s, s, 0.7f * px, Red, 0.8f, k + 1, ribs);
                Stroke(n, q, s, s, 0.7f * px, Red, 0.8f, k + 1, ribs);
            }
        }

        /// <summary>The small spot: a cut diamond in a narrow dark frame, on the larger body.</summary>
        void Diamond(Vector2 at)
        {
            float w = 6.5f * px, h = 8.5f * px;
            Vector2 up = new Vector2(0, h), side = new Vector2(w, 0);
            void Cut(float grow, Color tone, float kind, float lit)
            {
                Vector2 n = at + up * grow, e = at + side * grow, s = at - up * grow, o = at - side * grow;
                Face(over, at, n, o, 0, 0, 0, tone, lit, 1, kind);
                Face(over, at, e, n, 0, 0, 0, tone, lit * 0.75f, 1, kind);
                Face(over, at, o, s, 0, 0, 0, tone, lit * 0.62f, 1, kind);
                Face(over, at, s, e, 0, 0, 0, tone, lit * 0.45f, 1, kind);
            }

            Cut(1.75f, Red, Dark, 0);
            Cut(1, White, Gem, 1);
            Vector2 top = at + up * 1.75f, bottom = at - up * 1.75f, east = at + side * 1.75f, west = at - side * 1.75f;
            Stroke(top, east, 0, 0, 0.8f * px, Hot, 1.4f);
            Stroke(east, bottom, 0, 0, 0.8f * px, Hot, 1.4f);
            Stroke(bottom, west, 0, 0, 0.8f * px, Hot, 1.4f);
            Stroke(west, top, 0, 0, 0.8f * px, Hot, 1.4f);
        }

        /// <summary>What the eye sees of the bodies: no count lies on one.</summary>
        void Discs(End[] ends)
        {
            discs.Clear();
            foreach (End end in ends)
            {
                if (!end.Here) continue;
                Vector2 middle = Screen(end.Centre, out float depth);
                if (depth <= 0) continue;
                Vector2 half = default;
                for (int i = 0; i < OutlinePoints; i += 2)
                {
                    Vector2 q = Screen(end.Outline[i], out float _) - middle;
                    half = Vector2.Max(half, new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)));
                }

                discs.Add((middle, half + Vector2.one * px));
            }
        }

        /// <summary>How much of a box of words would lie on bodies.</summary>
        float Covered(Vector2 at, Vector2 half)
        {
            float covered = 0;
            foreach ((Vector2 middle, Vector2 reach) in discs)
            {
                // the body as the ellipse it looks like
                float x = Mathf.Max(0, Mathf.Abs(at.x - middle.x) - half.x) / reach.x, y = Mathf.Max(0, Mathf.Abs(at.y - middle.y) - half.y) / reach.y;
                covered += Mathf.Max(0, 1 - Mathf.Sqrt(x * x + y * y));
            }

            return covered;
        }

        /// <summary>The count stands beside the middle rib: above the wedge where there is room, else below it, else farther out.</summary>
        void Words(Wedge wedge, float from, float to, ref bool moved)
        {
            float a = Mathf.Max(from, 0.34f * to), s = a * Mathf.Pow(to / a, 0.5f);
            Vector2 l = At(left, s), r = At(right, s), upper = l.y > r.y ? l : r, lower = l.y > r.y ? r : l;
            Vector2 way = (upper - lower).sqrMagnitude > 0 ? (upper - lower).normalized : Vector2.up;
            float ui = Mathf.Max(LabelSystem.UiScale, 0.1f);
            LabelSpec label = wedge.Label;
            Vector2 half = new Vector2(0.5f * label.Width * ui, 0.65f * WordsPx * ui);

            Vector2 at = default, offset = default;
            TextAlignmentOptions align = TextAlignmentOptions.Center;
            float best = float.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                bool below = (i & 1) != 0;
                Vector2 w = below ? -way : way, p = (below ? lower : upper) + w * ((13 + 22 * (i / 2)) * px);
                TextAlignmentOptions side = w.x > 0.35f ? TextAlignmentOptions.Left : w.x < -0.35f ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
                Vector2 off = new Vector2(0, side == TextAlignmentOptions.Center ? 0.5f * WordsPx * Mathf.Sign(w.y) : 0.25f * w.y * WordsPx);
                Vector2 middle = p + off * ui + new Vector2(side == TextAlignmentOptions.Left ? half.x : side == TextAlignmentOptions.Right ? -half.x : 0, 0);
                float cost = 3 * Covered(middle, half) + 0.05f * i;
                if (cost >= best) continue;
                best = cost;
                (at, offset, align) = (p, off, side);
                if (cost <= 0.05f * i) break;
            }

            // well before the bodies, so that none of them hides a word
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(at.x, at.y, Mathf.Min(depthFrom, depthTo) * Forward));
            if (label.Hidden || (Screen(label.Data, out float _) - at).sqrMagnitude > 4 || label.Align != align)
            {
                moved |= !label.Hidden || there > 0.6f;
                if (label.Align != align) label.TextVersion++; // a label on screen is set again only when its text is new
                label.Align = align;
                label.Data = world;
                label.PixelOffset = offset;
                // where a name has the place: the other side of the wedge, or farther out
                Vector2 other = (lower - way * (13 * px) - at) / ui;
                label.Fallbacks[0] = offset + other + new Vector2(0, -0.6f * WordsPx);
                label.Fallbacks[1] = offset + way * 26;
            }
        }
    }
}
