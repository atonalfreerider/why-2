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
    /// lies in the gap between the blades and bends as they do. Across it stand three ribs, one for each ten times between the two
    /// sizes, each larger than the one before in the same proportion: a thousand times. The ribs light one after the other from the
    /// spot to the large picture (Why/SpaceWedge).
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

        const float FadeSpeed = 2;

        /// <summary>The priority of "ten times" among the words: every name that may stand in its way goes before it.</summary>
        const float WordsPriority = 59;

        /// <summary>The height of a line of words, in its size.</summary>
        const float LineEm = 1.15f;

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
            public int Ribs;
            public float Alpha;

            /// <summary>As it lies on the screen now: its two edges and the corners of its ribs; how much of it is there, and the depth of its
            /// nearer end.</summary>
            public bool Laid;
            public float There, Near;
            public int Planks;
            public readonly Vector2[] Left = new Vector2[Steps + 1], Right = new Vector2[Steps + 1], Plank = new Vector2[4 * MostRibs];
        }

        readonly Wedge[] wedges = new Wedge[Most + 4];

        /// <summary>Beside each rib of the wedge the camera is at: that it is ten times.</summary>
        readonly LabelSpec[] tens = new LabelSpec[MostRibs];
        readonly Vector2[] tenAt = new Vector2[MostRibs];
        int tenRank = -1, tenSide = -1;

        const float TenPx = 14;

        /// <summary>Seconds from one rib's light to the next one's (Why/SpaceWedge's own).</summary>
        const float RibEach = 0.6f;
        Sheet under, over;
        Material glass, lines;
        static readonly int BeatId = Shader.PropertyToID("_Beat");

        // the wedge being laid out
        readonly Vector2[] rim = new Vector2[OutlinePoints];
        Vector2[] left, right;
        Camera cam;
        float depthFrom, depthTo, px, mark, there;

        // what no "ten times" may lie on: bodies (as the ellipses they look like) and words
        readonly List<(Vector2 middle, Vector2 half)> discs = new List<(Vector2, Vector2)>(Most + 8);
        readonly List<(Vector3 centre, float radius)> covers = new List<(Vector3, float)>(8);
        readonly List<(LabelSpec spec, Rect letters, float em)> shown = new List<(LabelSpec, Rect, float)>(256);
        readonly List<Rect> before = new List<Rect>(128);

        /// <summary>How much of the wedge that is most there is on the screen.</summary>
        public float Seen { get; private set; }

        /// <summary>A ball no word may lie on, for this frame, beside the bodies the wedges are drawn between.</summary>
        public void Covers(Vector3 centre, float radius) => covers.Add((centre, radius));

        /// <summary>A wedge for every gap between two blades, and the "ten times" beside the ribs of one.</summary>
        public void Prepare(GraphContext ctx, IReadOnlyList<SpaceGap> gaps)
        {
            foreach (SpaceGap gap in gaps)
            {
                if (gap.Rank >= wedges.Length) continue;
                wedges[gap.Rank] = new Wedge { Ribs = Mathf.Clamp(gap.Ribs, 0, MostRibs) };
            }

            for (int k = 0; k < tens.Length; k++)
            {
                tens[k] = new LabelSpec
                {
                    Text = "\u00D7 10", Priority = WordsPriority, SizePx = TenPx, Color = Measure, Fixed = true, Align = TextAlignmentOptions.Center,
                    Ids = SpaceShells.Ids, Hidden = true
                };
                ctx.Labels.Add(tens[k]);
            }
        }

        /// <summary>
        /// The wedge the camera is at, of those that are laid (-1: none): both its ends well in the picture, long enough to be what one
        /// looks at, its middle nearest the middle of the screen. <paramref name="now"/> keeps it while another is hardly better.
        /// </summary>
        public int Looked(int now)
        {
            if (cam == null) return -1;
            float wide = cam.pixelWidth, high = cam.pixelHeight, small = Mathf.Min(wide, high), best = float.MaxValue;
            int found = -1;
            Rect inside = Rect.MinMaxRect(-0.02f * wide, -0.02f * high, 1.02f * wide, 1.02f * high), middle = Rect.MinMaxRect(0.22f * wide, 0.2f * high, 0.78f * wide, 0.8f * high);
            for (int rank = 0; rank < wedges.Length; rank++)
            {
                Wedge wedge = wedges[rank];
                if (wedge == null || !wedge.Laid || wedge.There <= 0.05f) continue;
                Vector2 apex = wedge.Left[0], end = 0.5f * (wedge.Left[Steps] + wedge.Right[Steps]), half = 0.5f * (apex + end);
                if (!inside.Contains(apex) || !inside.Contains(end) || !middle.Contains(half) || (end - apex).magnitude < 0.24f * small) continue;
                float off = (half - new Vector2(0.5f * wide, 0.5f * high)).magnitude - (rank == now ? 0.12f * small : 0);
                if (off >= best) continue;
                best = off;
                found = rank;
            }

            return found;
        }

        /// <summary>The tens of the stop may stand there.</summary>
        public void Keep(int rank)
        {
            if (rank < 0 || rank >= wedges.Length || wedges[rank] == null) return;
            foreach (LabelSpec ten in tens) SpaceStop.Keep(ten);
        }

        /// <summary>
        /// "Ten times" beside each rib of the wedge at the stop, one after the other from the small spot outward, as their light goes:
        /// all on one side of the wedge, the one where most find room (the lower one, where both do).
        /// </summary>
        bool Tens(GraphContext ctx)
        {
            int rank = SpaceStop.Rank;
            Wedge wedge = rank >= 0 && rank < wedges.Length ? wedges[rank] : null;
            if (rank != tenRank || SpaceStop.Since < 0)
            {
                tenRank = rank;
                tenSide = -1;
            }

            float ui = Mathf.Max(LabelSystem.UiScale, 0.1f);
            bool on = wedge != null && wedge.Laid && wedge.There > 0.5f && SpaceStop.Since >= 0;
            // (chosen anew until the first rib lights: the camera is still settling)
            if (on && (tenSide < 0 || SpaceStop.Since < RibEach))
            {
                int left = 0, right = 0;
                Vector2 across = default;
                for (int k = 0; k < wedge.Planks; k++)
                {
                    if (Ten(ctx.Labels, wedge, k, 0, ui, 0, out Vector2 _)) left++;
                    if (Ten(ctx.Labels, wedge, k, 1, ui, 0, out Vector2 _)) right++;
                    across += wedge.Plank[4 * k + 2] - wedge.Plank[4 * k];
                }

                // where the ribs lie level: the side to the right
                int lower = Mathf.Abs(across.y) > 0.5f * Mathf.Abs(across.x) ? across.y < 0 ? 1 : 0 : across.x > 0 ? 1 : 0;
                tenSide = left > right ? 0 : right > left ? 1 : lower;
            }

            bool moved = false;
            for (int k = 0; k < tens.Length; k++)
            {
                LabelSpec label = tens[k];
                Vector2 at = default;
                bool found = on && k < wedge.Planks && SpaceStop.Since >= RibEach * (k + 1) && Ten(ctx.Labels, wedge, k, tenSide, ui, k, out at);
                if (label.Hidden == found)
                {
                    label.Hidden = !found;
                    moved = true;
                }

                if (!found) continue;
                tenAt[k] = at;
                if (!moved && ((Vector2)cam.WorldToScreenPoint(label.Data) - at).sqrMagnitude <= 1) continue;
                label.Data = cam.ScreenToWorldPoint(new Vector3(at.x, at.y, wedge.Near * Forward));
                moved = true;
            }

            return moved;
        }

        /// <summary>The place of a "ten times" off one pointed end of rib <paramref name="k"/>, clear of those of the first <paramref name="others"/> ribs.</summary>
        bool Ten(LabelSystem labels, Wedge wedge, int k, int side, float ui, int others, out Vector2 at)
        {
            LabelSpec label = tens[k];
            Vector2 half = new Vector2(0.5f * (label.Width > 0 ? label.Width : 0.55f * TenPx * 4), 0.5f * LineEm * TenPx) * ui;
            Vector2 p = wedge.Plank[4 * k], q = wedge.Plank[4 * k + 2], tip = side == 0 ? p : q, out1 = (tip - 0.5f * (p + q)).normalized;
            float off = 0.45f * TenPx * ui + Mathf.Abs(out1.x) * half.x + Mathf.Abs(out1.y) * half.y;
            // on out along the rib, or else a line beside it
            Vector2 beside = new Vector2(-out1.y, out1.x) * (2.4f * half.y);
            for (int n = 0; n < 9; n++)
            for (int m = 0; m < 3; m++)
            {
                at = tip + out1 * (off + 10 * px * n) + beside * (m == 2 ? -1 : m);
                if (Clear(labels, new Rect(at - half, 2 * half), others)) return true;
            }

            at = default;
            return false;
        }


        /// <summary>True where a "ten times" meets no body, no other word and no panel.</summary>
        bool Clear(LabelSystem labels, Rect box, int k)
        {
            if (box.xMin < 0 || box.yMin < 0 || box.xMax > cam.pixelWidth || box.yMax > cam.pixelHeight || labels.UnderHud(box)) return false;
            foreach ((Vector2 middle, Vector2 reach) in discs)
            {
                float x = (Mathf.Clamp(middle.x, box.xMin, box.xMax) - middle.x) / reach.x, y = (Mathf.Clamp(middle.y, box.yMin, box.yMax) - middle.y) / reach.y;
                if (x * x + y * y < 1) return false;
            }

            float air = 4 * px;
            Rect wide = Rect.MinMaxRect(box.xMin - air, box.yMin - air, box.xMax + air, box.yMax + air);
            foreach (Rect word in before)
                if (word.Overlaps(wide)) return false;
            // (the labels' layout pads each by four pixels: closer than that, one of two would not be drawn)
            Rect padded = Rect.MinMaxRect(box.xMin - 9, box.yMin - 9, box.xMax + 9, box.yMax + 9);
            for (int i = 0; i < k; i++)
                if (!tens[i].Hidden && new Rect(tenAt[i] - 0.5f * box.size, box.size).Overlaps(padded)) return false;
            return true;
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
        /// Lays out the wedges between every two bodies on neighbouring blades, and at a stop the "ten times" beside the ribs. <paramref name="ends"/>: by the rank
        /// of their blade, the bodies that stand now (an end that is not here ends no wedge).
        /// </summary>
        public void Tick(GraphContext ctx, CameraRig rig, End[] ends)
        {
            if (under == null) return;
            cam = rig.Cam;
            float small1 = Mathf.Min(cam.pixelWidth, cam.pixelHeight) / 1080f;
            px = Mathf.Max(1f, small1);
            // the marks on a wedge (its spot, its ribs) shrink with a small screen as the bodies do, and grow at a stop
            mark = Mathf.Max(0.6f, small1) * (1 + 0.7f * SpaceStop.Shown);
            under.Count = over.Count = 0;
            int drawn = 0;
            Seen = 0;
            for (int rank = 0; rank < wedges.Length; rank++)
            {
                Wedge wedge = wedges[rank];
                if (wedge == null) continue;
                End small = rank < ends.Length ? ends[rank] : null, large = rank + 1 < ends.Length ? ends[rank + 1] : null;
                bool both = small != null && large != null && small.Here && large.Here && drawn < Most;
                wedge.Alpha = Mathf.MoveTowards(wedge.Alpha, both ? 1 : 0, GraphTime.Delta * FadeSpeed);
                wedge.There = small != null && large != null ? wedge.Alpha * Mathf.Min(small.Alpha, large.Alpha) : 0;
                // at a stop the other wedges go dim with their blades
                there = wedge.There * Mathf.Lerp(1, Mathf.Lerp(0.002f, 1, SpaceStop.WedgeLight(rank)), SpaceStop.Shown);
                wedge.Laid = wedge.There > 0.01f && drawn < Most && Lay(wedge, large, small);
                if (!wedge.Laid) continue;
                drawn++;
                Seen = Mathf.Max(Seen, there);
            }

            under.Write();
            over.Write();
            // at a stop the light starts from the spot as one arrives, and each rib gets its "ten times" as it lights
            float beat = SpaceStop.Rank < 0 ? (float)(FlowClock.Seconds % CountSeconds)
                : SpaceStop.Since < 0 ? (float)CountSeconds - 0.1f : (float)(SpaceStop.Since % CountSeconds);
            glass.SetFloat(BeatId, beat);
            lines.SetFloat(BeatId, beat);
            if (SpaceStop.Rank >= 0)
            {
                Discs(ends);
                shown.Clear();
                ctx.Labels.Shown(shown);
                before.Clear();
                foreach ((LabelSpec spec, Rect letters, float _) in shown)
                    if (System.Array.IndexOf(tens, spec) < 0) before.Add(letters); // where they will stand, not where the last layout had them
            }

            if (Tens(ctx)) ctx.Labels.MarkDirty();
            covers.Clear();
        }

        Vector2 Screen(Vector3 w, out float depth)
        {
            Vector3 s = cam.WorldToScreenPoint(w);
            depth = s.z;
            return s;
        }

        /// <summary>The place in the world of a point of the screen, so far along the wedge.</summary>
        Vector3 World(Vector2 s, float along) => cam.ScreenToWorldPoint(new Vector3(s.x, s.y, Mathf.Lerp(depthFrom, depthTo, along)));

        bool Lay(Wedge wedge, End large, End small)
        {
            left = wedge.Left;
            right = wedge.Right;
            Vector2 apex = Screen(large.Diamond, out depthFrom), middle = Screen(small.Centre, out depthTo), home = Screen(large.Centre, out float depthHome);
            // (written so that a place that is no number, seen once in a flight on a loaded machine, lays nothing)
            if (!(depthFrom > 0 && depthTo > 0 && depthHome > 0)) return false;
            Vector2 axis = middle - apex;
            float length = axis.magnitude;
            if (!(length >= 1)) return false;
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

            wedge.Near = Mathf.Min(depthFrom, depthTo);
            Glaze();
            Edges();
            Ribs(wedge, from, to);
            Diamond(apex);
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
            float over = Mathf.Clamp(2 * Vector2.Dot(way, aside), -0.22f * length, 0.22f * length);
            return float.IsNaN(over) ? default : aside * over;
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
        void Ribs(Wedge wedge, float from, float to)
        {
            // the span they stand in: they grow with their distance from the spot, so their places grow by a factor
            float a = Mathf.Max(from, 0.34f * to), b = to;
            int ribs = wedge.Ribs;
            wedge.Planks = 0;
            for (int k = 0; k < ribs; k++)
            {
                float s = a * Mathf.Pow(b / a, (k + 0.5f) / ribs);
                Vector2 l = At(left, s), r = At(right, s), across = r - l;
                float width = across.magnitude;
                if (width < 2) continue;
                across /= width;
                Vector2 along = 0.5f * (At(left, s + 0.02f) + At(right, s + 0.02f) - At(left, s - 0.02f) - At(right, s - 0.02f));
                along = along.sqrMagnitude > 0 ? along.normalized : new Vector2(-across.y, across.x);
                // a bar of a ruler, straight across, with a short tick at either end just past the edges: thin, so that nobody takes it
                // for a blade
                float thick = Mathf.Min((1.5f + 0.5f * k) * mark, 0.1f * width), past = (3 + k) * mark, tick = (4 + 1.5f * k) * mark;
                Vector2 p = l - across * past, q = r + across * past, up = new Vector2(-across.y, across.x);
                int corner = 4 * wedge.Planks++;
                wedge.Plank[corner] = p;
                wedge.Plank[corner + 1] = 0.5f * (l + r) + up * thick;
                wedge.Plank[corner + 2] = q;
                wedge.Plank[corner + 3] = 0.5f * (l + r) - up * thick;
                Color tone = Color.Lerp(Hot, White, 0.35f);
                Face(this.over, p + up * thick, q + up * thick, q - up * thick, s, s, s, tone, 0.85f, 1, Rib, k, ribs);
                Face(this.over, p + up * thick, q - up * thick, p - up * thick, s, s, s, tone, 0.65f, 1, Rib, k, ribs);
                foreach (Vector2 end in new[] { p, q })
                    Stroke(end - up * tick, end + up * tick, s, s, 0.9f * px, Hot, 1.1f, k + 1, ribs);
            }
        }

        /// <summary>The small spot: a cut diamond in a narrow dark frame, on the larger body.</summary>
        void Diamond(Vector2 at)
        {
            float w = 4.2f * mark, h = 5.4f * mark;
            Vector2 up = new Vector2(0, h), side = new Vector2(w, 0);
            void Cut(float grow, Color tone, float kind, float lit)
            {
                Vector2 n = at + up * grow, e = at + side * grow, s = at - up * grow, o = at - side * grow;
                Face(over, at, n, o, 0, 0, 0, tone, lit, 1, kind);
                Face(over, at, e, n, 0, 0, 0, tone, lit * 0.75f, 1, kind);
                Face(over, at, o, s, 0, 0, 0, tone, lit * 0.62f, 1, kind);
                Face(over, at, s, e, 0, 0, 0, tone, lit * 0.45f, 1, kind);
            }

            Cut(1.6f, Red, Dark, 0);
            Cut(1, Color.Lerp(Hot, White, 0.7f), Gem, 0.9f);
            Vector2 top = at + up * 1.6f, bottom = at - up * 1.6f, east = at + side * 1.6f, west = at - side * 1.6f;
            Stroke(top, east, 0, 0, 0.8f * px, Hot, 1.4f);
            Stroke(east, bottom, 0, 0, 0.8f * px, Hot, 1.4f);
            Stroke(bottom, west, 0, 0, 0.8f * px, Hot, 1.4f);
            Stroke(west, top, 0, 0, 0.8f * px, Hot, 1.4f);
        }

        // ------------------------------------------------------------------ what a word keeps off

        /// <summary>What the eye sees of the bodies: no "ten times" lies on one.</summary>
        void Discs(End[] ends)
        {
            discs.Clear();
            foreach (End end in ends)
            {
                if (!end.Here) continue;
                Vector2 middle = Screen(end.Centre, out float depth);
                // a body far off the screen and almost beside the eye looks as large as the whole picture: it is not in it
                if (depth <= 0 || middle.x < -cam.pixelWidth || middle.x > 2 * cam.pixelWidth || middle.y < -cam.pixelHeight || middle.y > 2 * cam.pixelHeight) continue;
                Vector2 half = default;
                for (int i = 0; i < OutlinePoints; i += 2)
                {
                    Vector2 q = Screen(end.Outline[i], out float _) - middle;
                    half = Vector2.Max(half, new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)));
                }

                discs.Add((middle, half + Vector2.one * px));
            }

            foreach ((Vector3 centre, float radius) in covers)
            {
                Vector2 middle = Screen(centre, out float depth);
                if (depth <= 0) continue;
                float reach = ((Vector2)cam.WorldToScreenPoint(centre + cam.transform.right * radius) - middle).magnitude;
                discs.Add((middle, Vector2.one * (reach + px)));
            }
        }

    }
}
