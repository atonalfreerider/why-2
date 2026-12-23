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
    /// the wedge, on its darker side, clear of ribs, bodies and other words, and is left out where there is no room: the ribs say it.
    /// The ribs light one after the other from the spot to the large picture (Why/SpaceWedge).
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

        /// <summary>A count's priority among the words: every name that may stand in its way goes before it.</summary>
        const float WordsPriority = 57;

        /// <summary>The height of a line of words and the gap a count keeps to all else, in its size (more than half its height).</summary>
        const float LineEm = 1.15f, GapEm = 0.65f;

        /// <summary>Where along a wedge a count may stand beside its middle rib (shares of the stretch in the dark), and so much farther out
        /// than the gap (px at 1080p).</summary>
        static readonly float[] AlongAt = { 0.5f, 0.3f, 0.7f, 0.12f, 0.88f }, Farther = { 0, 10, 20, 32 };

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

            /// <summary>As it lies on the screen now: its two edges and the corners of its ribs; how much of it is there, the stretch of it
            /// that lies in the dark, and the depth of its nearer end.</summary>
            public bool Laid;
            public float There, From, To, Near;
            public int Planks;
            public readonly Vector2[] Left = new Vector2[Steps + 1], Right = new Vector2[Steps + 1], Plank = new Vector2[4 * MostRibs];

            /// <summary>The place its count had last (-1: none), so that it does not hop between two that are as good, and the darker of its two
            /// sides (-1: not yet looked at).</summary>
            public int Choice = -1, Dark = -1;

            /// <summary>The rect of the screen that holds its edges and ribs.</summary>
            public Rect Area;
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
        float depthFrom, depthTo, px, there;

        // what no count may lie on: bodies (as the ellipses they look like) and words
        readonly List<(Vector2 middle, Vector2 half)> discs = new List<(Vector2, Vector2)>(Most + 8);
        readonly List<(Vector3 centre, float radius)> covers = new List<(Vector3, float)>(8);
        readonly List<(LabelSpec spec, Rect letters, float em)> shown = new List<(LabelSpec, Rect, float)>(256);
        readonly List<Rect> before = new List<Rect>(128), after = new List<Rect>(128);

        /// <summary>Our own line as it lies on the screen now, a place every little way along it (not a number: behind the eye).</summary>
        readonly Vector2[] ours = new Vector2[97];

        // what the places of the counts hang on, as it was when they were last looked for: the wedges' lie, and the bodies and words about them
        readonly List<float> lie = new List<float>(256), lay = new List<float>(256), about = new List<float>(1024), stood = new List<float>(1024);
        float again;
        int unseen, turn;

        /// <summary>How much of the wedge that is most there is on the screen.</summary>
        public float Seen { get; private set; }

        /// <summary>A ball no count may lie on, for this frame, beside the bodies the wedges are drawn between.</summary>
        public void Covers(Vector3 centre, float radius) => covers.Add((centre, radius));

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
                        Text = gap.Words, Priority = WordsPriority, SizePx = WordsPx, Color = Measure, Fixed = true, Align = TextAlignmentOptions.Center, Ids = SpaceShells.Ids,
                        Hidden = true
                    }
                };
                wedges[gap.Rank] = wedge;
                ctx.Labels.Add(wedge.Label);
            }

            for (int k = 0; k < tens.Length; k++)
            {
                tens[k] = new LabelSpec
                {
                    Text = "\u00D7 10", Priority = WordsPriority + 2, SizePx = TenPx, Color = Measure, Fixed = true, Align = TextAlignmentOptions.Center,
                    Ids = SpaceShells.Ids, Hidden = true
                };
                ctx.Labels.Add(tens[k]);
            }
        }

        /// <summary>The count of a gap in words, or null.</summary>
        public string WordsOf(int rank) => rank >= 0 && rank < wedges.Length && wedges[rank] != null ? wedges[rank].Label.Text : null;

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

        /// <summary>The count and the tens of the stop may stand there; nothing else of the wedges.</summary>
        public void Keep(int rank)
        {
            if (rank < 0 || rank >= wedges.Length || wedges[rank] == null) return;
            SpaceStop.Keep(wedges[rank].Label);
            foreach (LabelSpec ten in tens) SpaceStop.Keep(ten);
        }

        /// <summary>
        /// "Ten times" beside each rib of the wedge at the stop, one after the other from the small spot outward, as their light goes:
        /// all on one side of the wedge, the one where most find room (the lower one, where both do), and the count stands across.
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

        /// <summary>Which gaps a view counts in words: all of them, but not where the whole wheel is small on the screen.</summary>
        public void Words(string view, bool tall)
        {
            for (int rank = 0; rank < wedges.Length; rank++)
                if (wedges[rank] != null)
                {
                    wedges[rank].Said = view != "overview" || rank == 9 && !tall || rank == 1;
                    wedges[rank].Choice = wedges[rank].Dark = -1;
                }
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
        /// Lays out the wedges between every two bodies on neighbouring blades, and then the counts beside them. <paramref name="ends"/>: by the rank
        /// of their blade, the bodies that stand now (an end that is not here ends no wedge). <paramref name="glare"/>: how bright the picture is
        /// behind a point of the screen.
        /// </summary>
        public void Tick(GraphContext ctx, CameraRig rig, End[] ends, Func<Vector2, float> glare)
        {
            if (under == null) return;
            cam = rig.Cam;
            px = Mathf.Max(1f, Mathf.Min(cam.pixelWidth, cam.pixelHeight) / 1080f);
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
                there = wedge.There * Mathf.Lerp(1, Mathf.Lerp(0.22f, 1, SpaceStop.WedgeLight(rank)), SpaceStop.Shown);
                wedge.Laid = there > 0.01f && drawn < Most && Lay(wedge, large, small);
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
            bool said = Say(ctx, ends, glare);
            if (Tens(ctx) | said) ctx.Labels.MarkDirty();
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

            wedge.From = from;
            wedge.To = to;
            wedge.Near = Mathf.Min(depthFrom, depthTo);
            Glaze();
            Edges();
            Ribs(wedge, from, to);
            Diamond(apex);
            Vector2 low = apex, high = apex;
            for (int i = 0; i <= Steps; i++)
            {
                low = Vector2.Min(low, Vector2.Min(left[i], right[i]));
                high = Vector2.Max(high, Vector2.Max(left[i], right[i]));
            }

            for (int i = 0; i < 4 * wedge.Planks; i++)
            {
                low = Vector2.Min(low, wedge.Plank[i]);
                high = Vector2.Max(high, wedge.Plank[i]);
            }

            wedge.Area = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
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
                // a plank with pointed ends that stand out past the edges, bent a little to the picture it leads to
                float thick = Mathf.Min((3f + 1.8f * k) * px, 0.2f * width), over2 = (7 + 2 * k) * px;
                Vector2 p = l - across * over2, q = r + across * over2, m = 0.5f * (l + r) + along * thick, n = 0.5f * (l + r) - along * thick;
                int corner = 4 * wedge.Planks++;
                wedge.Plank[corner] = p;
                wedge.Plank[corner + 1] = m;
                wedge.Plank[corner + 2] = q;
                wedge.Plank[corner + 3] = n;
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

        // ------------------------------------------------------------------ the counts

        /// <summary>What the eye sees of the bodies: no count lies on one.</summary>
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

        /// <summary>Where our own line runs on the screen: no count lies across it.</summary>
        void Ours()
        {
            SpaceLaw law = SpaceLaw.Now;
            for (int i = 0; i < ours.Length; i++)
            {
                float u = (float)law.ArcAt(law.TableFrom + (law.TableTo - law.TableFrom) * i / (ours.Length - 1.0));
                Vector2 at = Screen(GraphWarp.ToWorld(u, GraphStyle.MatterY, 0), out float depth);
                ours[i] = depth > 0 ? at : new Vector2(float.NaN, float.NaN);
            }
        }

        /// <summary>True where a list of places has moved by more than two pixels from the one kept, which it then replaces.</summary>
        static bool Moved(List<float> now, List<float> kept)
        {
            bool moved = now.Count != kept.Count;
            for (int i = 0; !moved && i < now.Count; i++) moved = Mathf.Abs(now[i] - kept[i]) > 2;
            if (!moved) return false;
            kept.Clear();
            kept.AddRange(now);
            return true;
        }

        static void Note(List<float> list, Vector2 p)
        {
            list.Add(p.x);
            list.Add(p.y);
        }

        /// <summary>
        /// The counts, each beside its wedge. They give way to every word that stood before them in the last layout (names, dates); where there
        /// is a choice they take no lesser word's place either. Their places are looked for only when something has moved. True where one has
        /// moved, come or gone.
        /// </summary>
        bool Say(GraphContext ctx, End[] ends, Func<Vector2, float> glare)
        {
            Discs(ends);
            Ours();
            shown.Clear();
            ctx.Labels.Shown(shown);
            before.Clear();
            after.Clear();
            foreach ((LabelSpec spec, Rect letters, float _) in shown)
                if (System.Array.IndexOf(tens, spec) >= 0) continue; // where they will stand, not where the last layout had them
                else if (spec.Priority > WordsPriority) before.Add(letters);
                else if (spec.Priority < WordsPriority) after.Add(letters);

            float ui = Mathf.Max(LabelSystem.UiScale, 0.1f);
            lay.Clear();
            lay.Add(cam.pixelWidth);
            lay.Add(cam.pixelHeight);
            foreach (Wedge wedge in wedges)
            {
                if (wedge == null || !wedge.Laid || !wedge.Said || wedge.There <= 0.6f) continue;
                Note(lay, wedge.Left[0]);
                Note(lay, wedge.Left[Steps / 2]);
                Note(lay, wedge.Left[Steps]);
                Note(lay, wedge.Right[Steps / 2]);
                Note(lay, wedge.Right[Steps]);
                lay.Add(100 * wedge.Label.Width);
            }

            bool shifted = Moved(lay, lie);
            if (shifted) unseen = wedges.Length;
            bool darker = unseen > 0 && Weigh(glare, ui);

            lay.Clear();
            lay.Add(100 * ui);
            foreach ((Vector2 middle, Vector2 half) in discs)
            {
                Note(lay, middle);
                Note(lay, half);
            }

            foreach (Rect word in before)
            {
                Note(lay, word.min);
                Note(lay, word.max);
            }

            foreach (Rect word in after)
            {
                Note(lay, word.min);
                Note(lay, word.max);
            }

            // (a panel that opens or closes moves none of these: so once in a while too)
            if (!(Moved(lay, stood) | shifted | darker) && Time.unscaledTime < again) return false;
            again = Time.unscaledTime + 0.5f;

            bool moved = false;
            foreach (Wedge wedge in wedges)
            {
                if (wedge == null) continue;
                bool may = wedge.Laid && wedge.Said && wedge.There > 0.6f && wedge.Dark >= 0 && (SpaceStop.Rank < 0 || wedges[SpaceStop.Rank] == wedge);
                Vector2 at = default;
                bool found = may && Room(ctx.Labels, wedge, ui, out at);
                LabelSpec label = wedge.Label;
                if (label.Hidden == found)
                {
                    label.Hidden = !found;
                    moved = true;
                }

                if (!found) continue;
                float width = (label.Width > 0 ? label.Width : 0.55f * WordsPx * label.Text.Length) * ui, high = LineEm * WordsPx * ui;
                before.Add(new Rect(at.x - 0.5f * width, at.y - 0.5f * high, width, high)); // the next count keeps off this one
                if (!moved && ((Vector2)cam.WorldToScreenPoint(label.Data) - at).sqrMagnitude <= 4) continue;
                // well before the bodies, so that none of them hides a word
                label.Data = cam.ScreenToWorldPoint(new Vector3(at.x, at.y, wedge.Near * Forward));
                moved = true;
            }

            return moved;
        }

        /// <summary>
        /// Looks which side of one wedge is the darker, one wedge a frame: a look through the shells is dear. True where one has another side
        /// than before.
        /// </summary>
        bool Weigh(Func<Vector2, float> glare, float ui)
        {
            for (int i = 0; i < wedges.Length; i++)
            {
                turn = (turn + 1) % wedges.Length;
                Wedge wedge = wedges[turn];
                if (wedge == null || !wedge.Laid || !wedge.Said || wedge.There <= 0.6f) continue;
                unseen--;
                Vector2 half = Half(wedge.Label, ui);
                float gap = GapEm * WordsPx * ui, middle = Middle(wedge);
                float first = Behind(glare, Beside(wedge, 0, middle, half, gap), half), second = Behind(glare, Beside(wedge, 1, middle, half, gap), half);
                // it stays on its side while the two are much alike
                int side = wedge.Dark >= 0 && Mathf.Abs(first - second) <= 0.08f ? wedge.Dark : first <= second ? 0 : 1;
                if (side == wedge.Dark) return false;
                wedge.Dark = side;
                return true;
            }

            unseen = 0;
            return false;
        }

        /// <summary>Half the box of a count's words.</summary>
        static Vector2 Half(LabelSpec label, float ui) =>
            new Vector2(0.5f * (label.Width > 0 ? label.Width : 0.55f * WordsPx * label.Text.Length), 0.5f * LineEm * WordsPx) * ui;

        /// <summary>The place of a wedge's middle rib.</summary>
        static float Middle(Wedge wedge) => Mathf.Sqrt(Mathf.Max(wedge.From, 0.34f * wedge.To) * wedge.To);

        /// <summary>Looks for the place of a count: beside its wedge on the darker side first, as near its middle rib and its edge as is free.</summary>
        bool Room(LabelSystem labels, Wedge wedge, float ui, out Vector2 at)
        {
            at = default;
            Vector2 half = Half(wedge.Label, ui);
            float gap = GapEm * WordsPx * ui, middle = Middle(wedge);
            float best = float.MaxValue;
            int chosen = -1;
            // at a stop the count stands across the wedge from the ribs' "ten times"
            int first = SpaceStop.Rank >= 0 && tenSide >= 0 ? 1 - tenSide : wedge.Dark;
            for (int n = 0; n < 2; n++)
            for (int far = 0; far < Farther.Length; far++)
            for (int k = 0; k <= AlongAt.Length; k++)
            {
                int side = n == 0 ? first : 1 - first, key = 100 * side + 10 * far + k;
                float cost = 100 * n + 8 * far + k - (key == wedge.Choice && n == 0 ? 12 : 0);
                if (cost >= best) continue;
                float s = k == 0 ? middle : Mathf.Lerp(wedge.From, wedge.To, AlongAt[k - 1]);
                Vector2 centre = Beside(wedge, side, s, half, gap + Farther[far] * px);
                Rect box = new Rect(centre - half, 2 * half);
                if (!Free(labels, box, 0.9f * gap)) continue;
                foreach (Rect lesser in after)
                    if (lesser.Overlaps(box))
                    {
                        cost += 40;
                        break;
                    }

                if (cost >= best) continue;
                best = cost;
                chosen = key;
                at = centre;
            }

            if (chosen >= 0) wedge.Choice = chosen;
            return chosen >= 0;
        }

        /// <summary>The middle of a box of words that stands off one edge of a wedge (0 its one, 1 its other) at a place along it, clear of
        /// that edge by <paramref name="off"/> pixels.</summary>
        static Vector2 Beside(Wedge wedge, int side, float s, Vector2 half, float off)
        {
            Vector2 l = At(wedge.Left, s), r = At(wedge.Right, s), edge = side == 0 ? l : r, out1 = edge - 0.5f * (l + r);
            if (out1.sqrMagnitude < 1e-4f)
            {
                Vector2 along = At(wedge.Left, s + 0.05f) - At(wedge.Left, s - 0.05f);
                out1 = new Vector2(-along.y, along.x) * (side == 0 ? 1 : -1);
            }

            out1.Normalize();
            return edge + out1 * (off + Mathf.Abs(out1.x) * half.x + Mathf.Abs(out1.y) * half.y);
        }

        /// <summary>How bright the picture is behind a box of words.</summary>
        static float Behind(Func<Vector2, float> glare, Vector2 at, Vector2 half) =>
            glare == null ? 0 : glare(at - new Vector2(0.5f * half.x, 0)) + glare(at + new Vector2(0.5f * half.x, 0));

        /// <summary>True where a box of words lies wholly on the screen and clear of the panels, the bodies, the words and every wedge and rib.</summary>
        bool Free(LabelSystem labels, Rect box, float gap)
        {
            if (box.xMin < gap || box.yMin < gap || box.xMax > cam.pixelWidth - gap || box.yMax > cam.pixelHeight - gap || labels.UnderHud(box)) return false;
            Rect wide = Rect.MinMaxRect(box.xMin - gap, box.yMin - gap, box.xMax + gap, box.yMax + gap);
            foreach ((Vector2 middle, Vector2 reach) in discs)
            {
                // the nearest point of the box, on the body as the ellipse it looks like
                float x = (Mathf.Clamp(middle.x, wide.xMin, wide.xMax) - middle.x) / reach.x, y = (Mathf.Clamp(middle.y, wide.yMin, wide.yMax) - middle.y) / reach.y;
                if (x * x + y * y < 1) return false;
            }

            // twice as far from a word, beside it or over it, or the two read as one: a count over a name says it of that body
            Rect roomy = Rect.MinMaxRect(wide.xMin - gap, wide.yMin - gap, wide.xMax + gap, wide.yMax + gap);
            foreach (Rect word in before)
                if (word.Overlaps(roomy)) return false;

            for (int i = 1; i < ours.Length; i++)
                if (!float.IsNaN(ours[i - 1].x) && !float.IsNaN(ours[i].x) && Meets(ours[i - 1], ours[i], wide)) return false;

            Vector2 centre = box.center;
            foreach (Wedge other in wedges)
            {
                if (other == null || !other.Laid || !other.Area.Overlaps(wide)) continue;
                for (int i = 0; i < Steps; i++)
                    if (Meets(other.Left[i], other.Left[i + 1], wide) || Meets(other.Right[i], other.Right[i + 1], wide) ||
                        Within(centre, other.Left[i], other.Left[i + 1], other.Right[i + 1], other.Right[i])) return false;
                for (int k = 0; k < other.Planks; k++)
                {
                    Vector2 p = other.Plank[4 * k], m = other.Plank[4 * k + 1], q = other.Plank[4 * k + 2], n = other.Plank[4 * k + 3];
                    if (Meets(p, m, wide) || Meets(m, q, wide) || Meets(q, n, wide) || Meets(n, p, wide) || Within(centre, p, m, q, n)) return false;
                }
            }

            return true;
        }

        /// <summary>True when the segment from a to b meets a rect.</summary>
        static bool Meets(Vector2 a, Vector2 b, Rect r)
        {
            float t0 = 0, t1 = 1;
            Vector2 d = b - a;
            for (int axis = 0; axis < 2; axis++)
            {
                float low = r.min[axis] - a[axis], high = r.max[axis] - a[axis];
                if (Mathf.Abs(d[axis]) < 1e-5f)
                {
                    if (low > 0 || high < 0) return false;
                    continue;
                }

                float u = low / d[axis], v = high / d[axis];
                t0 = Mathf.Max(t0, Mathf.Min(u, v));
                t1 = Mathf.Min(t1, Mathf.Max(u, v));
            }

            return t0 <= t1;
        }

        /// <summary>True when a point lies inside a four-cornered shape that does not cross itself.</summary>
        static bool Within(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            bool Crosses(Vector2 from, Vector2 to) => from.y > p.y != to.y > p.y && p.x < from.x + (to.x - from.x) * (p.y - from.y) / (to.y - from.y);
            return Crosses(a, b) ^ Crosses(b, c) ^ Crosses(c, d) ^ Crosses(d, a);
        }
    }
}
