using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Director;
using Why.Humans.Bands;

namespace Why.Humans.Lives
{
    /// <summary>
    /// The famous lives on the screen (main thread; <see cref="FigureLines"/> places them in their streams). Each is a fine
    /// line that begins with a bright point and ends in an ember, and a point of light lives it again and again.
    /// <para>A few stand out at a time: white, with the shape of their <see cref="Roles">role</see> above the birth and their
    /// name beside it. They are chosen again whenever the view moves: the most prominent first, each only where its name has
    /// room around it, more of them the longer lives are on the screen; a life whose name the label system turns away steps
    /// back again. Pointing at any other life brings out its name, and with it the dates and the line about it (the HUD's
    /// tooltip); wherever a life's name stands, the shape of its role stands before it. While one life is followed
    /// (<see cref="Follow"/>) it is the only one to stand out, beside those linked to it.</para>
    /// </summary>
    public sealed class FamousLives
    {
        /// <summary>
        /// On-screen length of a life (px at 1080p) from which it may be named, by tier. Women are asked for as the men of
        /// the tier above them are, so women and men are both seen from afar.
        /// </summary>
        static readonly float[] NamedFrom = { 4f, 95f, 300f };

        /// <summary>Room around a name that no other name enters (px at 1080p), and the part of the height names stand in.</summary>
        const float RoomX = 26f, RoomY = 10.5f, LowestPlace = 0.135f, HighestPlace = 0.89f;

        /// <summary>The most names at once: in the view of all civilizations, and where lives are long on the screen.</summary>
        const int FewNames = 20, ManyNames = 34;

        const float ManyFromPx = 160f;
        const float ChooseSeconds = 0.2f;

        /// <summary>How far the lives linked to the one that is followed stand out.</summary>
        const float Linked = 0.6f;

        const float LineWidth = 1f, FollowedWidth = 1.9f, RoleRadius = 7.5f, PointRadius = 1.7f, BirthRadius = 2.6f, EmberRadius = 5.2f, TravellerRadius = 2.6f;

        /// <summary>Calendar years a point of light lives through in a second.</summary>
        const float YearsPerSecond = 7f;

        /// <summary>The pointer finds a life from this close (px at 1080p), measured against every so manieth of its points.</summary>
        const float Reach = 11f;

        const int PointerStep = 12;

        /// <summary>The pointed life's name stands this far over the pointer (px at 1080p): its letters free, the pointer still on it.</summary>
        const float OverPointer = 7f;

        const int LayoutFrames = 4;

        /// <summary>Distance between the rows names may stand in (px at 1080p).</summary>
        const float RowPitch = 26f;

        /// <summary>Points of a life's line that names keep clear of.</summary>
        const int TracePoints = 32;

        /// <summary>New names wait this long, until those that leave have faded: both may stand in one place.</summary>
        const float ExchangeSeconds = 0.2f;

        /// <summary>Graph context keys of the list of every famous life, and of this drawing of them in their streams.</summary>
        public const string SharedKey = "humans.famousLives", DrawnKey = "humans.famousLivesDrawn";

        const int KindBirth = 0, KindRole = 1, KindEmber = 2, KindTraveller = 3, KindLine = 4;

        static readonly int PxId = Shader.PropertyToID("_Px"), AlphaId = Shader.PropertyToID("_Alpha"), MomentId = Shader.PropertyToID("_Moment");

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
        };

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 Pos;
            public Vector4 P, Q;
        }

        readonly List<FamousLife> lives;

        /// <summary>Rows of <see cref="lives"/>, the first to be named first.</summary>
        readonly int[] order;

        /// <summary>
        /// The places of a name, as drops below the first (px at 1080p): right under the point of birth, in a view of few lives the
        /// row below that, and last over the birth.
        /// </summary>
        readonly float[] drops;

        /// <summary>How strong the line of a named life is, beside one that is followed (1).</summary>
        readonly float strength;

        /// <summary>Points of a line between two of the life's own: more where lives are long on the screen.</summary>
        readonly int finer;

        readonly float[] lengthPx, target, drop;

        /// <summary>How wide each name is set, in text heights (0: not measured yet).</summary>
        readonly float[] textEm;

        /// <summary>
        /// What the shader knows of each life: how far it stands out, and of the mark of its role how far from its first place at
        /// the birth it stands (px at 1080p), and at which point of the life (0 its beginning .. 1 its end; -1: nowhere).
        /// </summary>
        readonly Vector4[] standing;

        /// <summary>The last three of these for a life whose name stands elsewhere than at its birth.</summary>
        readonly Vector3[] marks;
        readonly Vector2[] births;
        readonly bool[] named, wasNamed;

        /// <summary>Lives whose name stands on the screen, and those it was refused for as long as the view holds still.</summary>
        readonly bool[] placed, refused;

        /// <summary>Lives brought out by another that is linked to them.</summary>
        readonly bool[] called;

        /// <summary>Names that wait for others to leave, and those that step aside for a line brought out across them.</summary>
        readonly bool[] waiting, struck;

        /// <summary>Lives whose role's mark stands before a name of theirs elsewhere than at the birth.</summary>
        readonly bool[] marked;

        readonly Dictionary<LabelSpec, int> ofLabel = new Dictionary<LabelSpec, int>();

        /// <summary>The names elsewhere, at the pointer and at the ends of threads: whose, and the point of the life they stand at.</summary>
        readonly Dictionary<LabelSpec, (int life, float along)> elsewhere = new Dictionary<LabelSpec, (int, float)>();
        readonly TourRings rings = new TourRings();
        readonly List<(LabelSpec spec, Rect letters, float em)> onScreen = new List<(LabelSpec, Rect, float)>(128);
        readonly List<Rect> taken = new List<Rect>(96);

        /// <summary>The lives that stand out so far, and the lines of the lives on the screen, looked up when a name asks for them.</summary>
        readonly List<int> lit = new List<int>(48);

        readonly Vector2[] trace;
        readonly Rect[] around;
        readonly bool[] traced;
        readonly LabelSpec[] pointed = new LabelSpec[2];
        Texture2D state;
        int pointedAt = -1, spare, camera = -1, warp = -1, places = -1;

        /// <summary>The life the tour's arrow names itself: it stands out without a second name (-1: none).</summary>
        int told = -1;

        string toldKey;

        /// <summary>The life that is followed (-1: none), and its name, which its follower places.</summary>
        int subject = -1;

        LabelSpec subjectName;
        int placedFrame, pointedFrame;
        float nextChoice, comeAt, pointedAlong, alpha = -1;
        bool shown, moving = true, again, travelling, broughtOut;

        public Material Material { get; private set; }

        /// <summary>False while every life is faded out.</summary>
        public bool Visible => alpha > 0.002f;

        /// <summary>The streams' names, which the lives' names keep clear of (null: none).</summary>
        public StreamNames StreamNames;

        /// <summary>What no name of the view touches (data space, null: nothing): a line, from one end to the other, or a part of the picture between four corners.</summary>
        public Vector3[] Bar;

        /// <summary>The same on the screen (pixels).</summary>
        readonly Vector2[] bar = new Vector2[4];

        /// <summary>Makes the labels for the pointed life (worker thread).</summary>
        public FamousLives(List<FamousLife> lives, LabelSystem labels, int rows = 1, float strength = 1, int finer = 1)
        {
            this.lives = lives;
            this.strength = strength;
            this.finer = finer;
            drops = new float[rows + 1];
            for (int i = 0; i < rows; i++) drops[i] = i * RowPitch;
            drops[rows] = 2 * FigureLines.NameOffset.y;
            int n = lives.Count;
            trace = new Vector2[n * TracePoints];
            around = new Rect[n];
            traced = new bool[n];
            lengthPx = new float[n];
            textEm = new float[n];
            standing = new Vector4[n];
            marks = new Vector3[n];
            for (int i = 0; i < n; i++) marks[i].z = -1;
            target = new float[n];
            drop = new float[n];
            births = new Vector2[n];
            named = new bool[n];
            wasNamed = new bool[n];
            placed = new bool[n];
            refused = new bool[n];
            called = new bool[n];
            waiting = new bool[n];
            struck = new bool[n];
            marked = new bool[n];
            order = new int[n];
            for (int i = 0; i < n; i++)
            {
                order[i] = i;
                if (lives[i].Label != null) ofLabel[lives[i].Label] = i;
            }

            Array.Sort(order, (a, b) =>
            {
                int c = NameTier(lives[a]).CompareTo(NameTier(lives[b]));
                if (c == 0) c = lives[b].Prominence.CompareTo(lives[a].Prominence);
                return c != 0 ? c : a.CompareTo(b);
            });
            for (int i = 0; i < pointed.Length; i++)
            {
                pointed[i] = new LabelSpec
                {
                    Text = " ", Priority = 400, SizePx = 15, Color = GraphStyle.Text, Align = TextAlignmentOptions.Center, Hidden = true,
                    Undimmed = true, Plate = new Color(0.008f, 0.016f, 0.05f, 0.85f)
                };
                labels?.Add(pointed[i]);
            }
        }

        /// <summary>The tier a life is named with: women one before their own.</summary>
        static int NameTier(FamousLife life) => Mathf.Max(0, life.Tier - 1 - (life.Woman ? 1 : 0));

        /// <summary>One mesh with every line and point of every life, and the textures it reads them from.</summary>
        public Mesh Upload()
        {
            if (lives.Count == 0) return null;
            const int steps = FigureLines.Steps;
            int fine = (steps - 1) * finer;
            Texture2D texture = new Texture2D(steps, lives.Count, TextureFormat.RGBAFloat, false, true)
            {
                name = "FamousLives", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            Color[] texels = new Color[steps * lives.Count];
            List<Vertex> vertices = new List<Vertex>(lives.Count * (2 * fine + 50));
            List<int> indices = new List<int>(lives.Count * (6 * fine + 72));
            foreach (FamousLife life in lives)
            {
                float phase = life.Row * 0.618034f % 1f, small = life.Tier < 2 ? 1f : 0.85f;
                for (int i = 0; i < steps; i++)
                {
                    Vector3 p = life.Points[i];
                    texels[life.Row * steps + i] = new Color(p.x, life.YearsAgo[i], p.y, p.z);
                }

                for (int i = 0; i <= fine; i++)
                {
                    float strong = (life.Followed ? 1 : strength) * (life.Strength != null ? life.Strength[(i + finer / 2) / finer] : 1);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        vertices.Add(new Vertex
                        {
                            Pos = new Vector3(life.Row, i / (float)fine, phase), P = new Vector4(side, strong, life.HighlightId, 0),
                            Q = new Vector4(0, 0, life.Followed ? FollowedWidth : LineWidth, KindLine)
                        });
                    }

                    if (i > 0) Quad(indices, vertices.Count - 4);
                }

                if (life.BornHere) Point(vertices, indices, life, 0, phase, 0, Vector2.zero, BirthRadius * small, KindBirth);
                for (int i = 0; life.Marks != null && i < life.Marks.Length; i++)
                {
                    Point(vertices, indices, life, life.Marks[i], phase, 0, Vector2.zero, 1.6f * BirthRadius, KindBirth);
                }

                Vector2[] shape = Roles.Shape(life.Role);
                for (int i = 0; shape != null && i < shape.Length; i++)
                {
                    Point(vertices, indices, life, 0, phase, 0, FigureLines.RoleOffset + shape[i] * RoleRadius, PointRadius * Roles.PointSize(life.Role, i), KindRole);
                }

                if (life.Ended) Point(vertices, indices, life, 1, phase, FlowClock.SeamlessRate(0.16f), Vector2.zero, EmberRadius * small, KindEmber);
                float years = Mathf.Max((float)(life.End - life.Born), 5f);
                Point(vertices, indices, life, 0, phase, FlowClock.SeamlessRate(YearsPerSecond / years), Vector2.zero, TravellerRadius * small, KindTraveller);
            }

            texture.SetPixels(texels);
            texture.Apply(false, true);
            state = new Texture2D(lives.Count, 1, TextureFormat.RGBAFloat, false, true) { name = "FamousLivesState", filterMode = FilterMode.Point };
            state.SetPixelData(standing, 0);
            state.Apply(false);

            Mesh mesh = new Mesh { name = "FamousLives" };
            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            mesh.SetVertexBufferParams(vertices.Count, Layout);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Count, 0, flags);
            mesh.SetIndexBufferParams(indices.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Count, flags);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices.Count), flags);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            mesh.UploadMeshData(true);

            Material = new Material(Shader.Find("Why/Lives")) { renderQueue = GraphMaterials.QueueHumans + 4 };
            Material.SetTexture("_Lives", texture);
            Material.SetTexture("_State", state);
            return mesh;
        }

        static void Point(List<Vertex> vertices, List<int> indices, FamousLife life, float along, float phase, float rate, Vector2 offset, float radius, int kind)
        {
            for (int c = 0; c < 4; c++)
            {
                vertices.Add(new Vertex
                {
                    Pos = new Vector3(life.Row, along, phase), P = new Vector4(c % 2 * 2 - 1, c / 2 * 2 - 1, life.HighlightId, rate),
                    Q = new Vector4(offset.x, offset.y, radius, kind)
                });
            }

            Quad(indices, vertices.Count - 4);
        }

        static void Quad(List<int> indices, int a)
        {
            indices.Add(a);
            indices.Add(a + 1);
            indices.Add(a + 2);
            indices.Add(a + 2);
            indices.Add(a + 1);
            indices.Add(a + 3);
        }

        /// <summary>
        /// Brings out one life beyond all others, with the shape of its role before the name given (row -1: no longer). Its light
        /// stands at <paramref name="along"/> (0 birth .. 1 end), and what lies ahead of it is this bright.
        /// </summary>
        public void Follow(int row, LabelSpec name, float along, float ahead)
        {
            if (Material == null) return;
            if (row != subject)
            {
                subject = row;
                subjectName = name;
                again = moving = broughtOut = true;
            }

            Material.SetVector(MomentId, new Vector4(row, along, ahead, 0));
        }

        /// <summary>Chooses who is named, and brings out the life under the pointer.</summary>
        /// <param name="presence">how much of the lives the view shows at all</param>
        /// <param name="names">whether the view names them</param>
        public void Tick(CameraRig rig, LabelSystem labels, float presence, bool names)
        {
            if (Material == null || labels == null) return;
            float step = GraphTime.Delta * 1.5f, next = Mathf.MoveTowards(Mathf.Max(alpha, 0), presence, step);
            if (next != alpha)
            {
                alpha = next;
                Material.SetFloat(AlphaId, alpha);
            }

            Material.SetFloat(PxId, LabelSystem.UiScale);
            bool changed = false;
            if (names && presence > 0.05f)
            {
                int streams = StreamNames != null ? StreamNames.Version : 0;
                bool moved = rig.Version != camera || GraphWarp.Version != warp || streams != places;
                string key = DirectorMode.Current?.AttentionTarget?.Key;
                if (key != toldKey)
                {
                    toldKey = key;
                    told = IndexOf(key);
                    again = moving = true;
                }

                again |= rings.Follow();

                // a view that is reached, its streams named, names its most prominent, whatever way led to it
                bool flying = rig.Flying || GraphWarp.Animating;
                bool arrived = travelling && !flying && (StreamNames == null || StreamNames.Settled);
                travelling |= flying;
                LookAtNames(labels, !moved, rig.Cam);
                if (!shown || ((moved || again || arrived) && GraphTime.Now >= nextChoice))
                {
                    if (!shown || moved || arrived) Array.Clear(refused, 0, refused.Length);
                    shown = true;
                    again = false;
                    if (arrived) travelling = false;
                    camera = rig.Version;
                    warp = GraphWarp.Version;
                    places = streams;
                    nextChoice = GraphTime.Now + ChooseSeconds;
                    Choose(rig.Cam, arrived);
                    broughtOut = true;
                }

                changed = PointAt(rig.Cam, labels);
                if (broughtOut) StepAside(rig.Cam);
                if (comeAt > 0 && GraphTime.Now >= comeAt)
                {
                    comeAt = 0;
                    Array.Clear(waiting, 0, waiting.Length);
                }

                changed |= ShowNames();
                if (changed || broughtOut) placedFrame = Time.frameCount;
                broughtOut = false;
            }
            else if (shown)
            {
                shown = false;
                changed = true;
                pointedAt = -1;
                foreach (LabelSpec spec in pointed)
                {
                    spec.Hidden = true;
                    elsewhere.Remove(spec);
                }

                Array.Clear(named, 0, named.Length);
                Array.Clear(target, 0, target.Length);
                ShowNames();
            }

            if (changed)
            {
                labels.MarkDirty();
                moving = true;
            }

            if (moving) Stand(step * 1.6f);
        }

        /// <summary>The life whose name has this anchor, -1 if none. A method of its own: a closure in Tick would be made every frame.</summary>
        int IndexOf(string key) => key == null ? -1 : lives.FindIndex(life => life.Label != null && life.Label.AnchorKey == key);

        /// <summary>
        /// The label system has the last word on what stands on the screen: a life stands out only while its name does, and one
        /// whose name found no place gives its room to another, unless it only makes way for a life brought out.
        /// </summary>
        void LookAtNames(LabelSystem labels, bool still, Camera cam)
        {
            if (Time.frameCount <= placedFrame) return;
            onScreen.Clear();
            labels.Shown(onScreen);
            Array.Clear(placed, 0, placed.Length);
            Array.Clear(marked, 0, marked.Length);
            foreach ((LabelSpec spec, Rect letters, float em) label in onScreen)
            {
                if (ofLabel.TryGetValue(label.spec, out int i)) placed[i] = true;
                else if (subject >= 0 && label.spec == subjectName) Mark(subject, 0, label.spec, label.letters, still, cam);
                else if (elsewhere.TryGetValue(label.spec, out (int life, float along) name)) Mark(name.life, name.along, label.spec, label.letters, still, cam);
            }

            for (int i = 0; i < named.Length; i++)
            {
                if (!marked[i] && marks[i].z >= 0)
                {
                    marks[i].z = -1;
                    moving = true;
                }

                float to = named[i] && placed[i] ? 1 : 0;
                moving |= target[i] != to;
                target[i] = to;
                if (!still || !named[i] || placed[i] || waiting[i] || struck[i] || refused[i] || elsewhere.Count > 0) continue;
                refused[i] = again = true;
            }
        }

        /// <summary>
        /// Stands the mark of a life's role before the letters of a name of its own that is not at its birth. A name moved to the
        /// pointer keeps its mark where it was until the next layout has moved the letters too.
        /// </summary>
        void Mark(int i, float along, LabelSpec name, Rect letters, bool still, Camera cam)
        {
            marked[i] = true;
            if (marks[i].z >= 0 && (!still || name == pointed[spare] && Time.frameCount < pointedFrame + LayoutFrames)) return;
            Vector2 point = cam.WorldToScreenPoint(GraphWarp.ToWorld(name.Data));
            Vector2 at = (new Vector2(letters.xMin, letters.center.y) - point) / LabelSystem.UiScale - FigureLines.NameOffset;
            if (textEm[i] <= 0) textEm[i] = WidthEm(name.Text);
            // the label system reckons with a rough width, wider than the letters are set
            at.x += (name.EstimateEm - textEm[i]) * name.SizePx * (name.Align == TextAlignmentOptions.Right ? 1 : name.Align == TextAlignmentOptions.Center ? 0.5f : 0);
            Vector3 mark = new Vector3(at.x, at.y, along);
            if (marks[i].z >= 0 && Mathf.Abs(along - marks[i].z) < 1e-3f && (mark - marks[i]).sqrMagnitude < 0.25f) return;
            marks[i] = mark;
            moving = true;
        }

        /// <summary>
        /// Gives a name the width its letters have, and this much room before them for the mark of the role (px at 1080p): the label
        /// system's rough one leaves a gap before a point it ends at and pushes its neighbours away. Once the name was taken in.
        /// </summary>
        internal static void Fit(LabelSpec name, float room)
        {
            float em = WidthEm(name.Text) + room / name.SizePx;
            name.WidthEm += em - name.EstimateEm;
            name.EstimateEm = em;
            name.Width = name.WidthEm * name.SizePx;
        }

        /// <summary>The width of a text as the labels' font sets it, in text heights.</summary>
        static float WidthEm(string text)
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            float width = 0;
            bool tag = false;
            foreach (char c in text)
            {
                if (c == '<') tag = true;
                if (!tag) width += font.characterLookupTable.TryGetValue(c, out TMP_Character letter) ? letter.glyph.metrics.horizontalAdvance / font.faceInfo.pointSize : 0.5f;
                if (c == '>') tag = false;
            }

            return width;
        }

        /// <summary>
        /// Brings out the lives of these rows for as long as they are called (an empty list: none), and stands the marks of their
        /// roles before the names given: whose, and the point of the life the name stands at (0 .. 1).
        /// </summary>
        public void Call(List<int> rowsOfLives, List<(LabelSpec name, int life, float along)> names)
        {
            Array.Clear(called, 0, called.Length);
            foreach (int row in rowsOfLives) called[row] = true;
            elsewhere.Clear();
            foreach ((LabelSpec name, int life, float along) n in names) elsewhere[n.name] = (n.life, n.along);
            if (pointedAt >= 0) elsewhere[pointed[spare]] = (pointedAt, pointedAlong);
            moving = broughtOut = true;
        }

        /// <summary>
        /// A name steps aside while the line of a life brought out by the pointer, or by a thread, runs through it; those of the
        /// lives brought out stay.
        /// </summary>
        void StepAside(Camera cam)
        {
            float scale = LabelSystem.UiScale;
            for (int i = 0; i < struck.Length; i++)
            {
                struck[i] = false;
                if (!named[i] || i == pointedAt || called[i]) continue;
                Rect letters = Letters(i, drop[i], scale);
                for (int j = 0; j < struck.Length && !struck[i]; j++)
                {
                    if (j != i && (j == pointedAt || called[j]) && lengthPx[j] > 0) struck[i] = Crosses(j, letters, cam);
                }
            }
        }

        /// <summary>Shows the names of the lives that are named, but for those that wait, step aside or stand at the pointer. True if one came or went.</summary>
        bool ShowNames()
        {
            bool changed = false;
            for (int i = 0; i < named.Length; i++)
            {
                LabelSpec label = lives[i].Label;
                if (label == null) continue;
                bool hide = !named[i] || i == pointedAt || waiting[i] || struck[i];
                Vector2 place = new Vector2(FigureLines.NameOffset.x, FigureLines.NameOffset.y - drop[i]);
                changed |= label.Hidden != hide || !hide && label.PixelOffset != place;
                label.Hidden = hide;
                label.PixelOffset = place;
            }

            return changed;
        }

        /// <summary>Eases every life toward standing out or stepping back.</summary>
        void Stand(float step)
        {
            moving = false;
            for (int i = 0; i < standing.Length; i++)
            {
                bool guest = target[i] <= 0 && (i == pointedAt || i == told || called[i] || i == subject);
                Vector4 was = standing[i], to = guest ? new Vector4(i == subject ? 2 : subject >= 0 && i != pointedAt ? Linked : 1, marks[i].x, marks[i].y, marks[i].z) : new Vector4(lives[i].Followed ? 1 : target[i], 0, -drop[i], 0);
                if (to.x <= 0) to = new Vector4(0, was.y, was.z, was.w); // a mark goes out where it stands
                if (was == to) continue;
                to.x = Mathf.MoveTowards(was.x, to.x, step);
                standing[i] = to;
                moving = true;
            }

            if (!moving) return;
            state.SetPixelData(standing, 0);
            state.Apply(false);
        }

        /// <summary>
        /// Names the lives that have room, the first in <see cref="order"/> first; those already named keep their name, and its
        /// place, before others of their tier, unless all are chosen <paramref name="afresh"/>.
        /// </summary>
        void Choose(Camera cam, bool afresh)
        {
            float scale = LabelSystem.UiScale, w = Screen.width, h = Screen.height, longest = 0;
            int n = lives.Count;
            for (int i = 0; i < n; i++)
            {
                FamousLife life = lives[i];
                Vector3 a = cam.WorldToScreenPoint(GraphWarp.ToWorld(life.Points[0])), b = cam.WorldToScreenPoint(GraphWarp.ToWorld(life.Points[FigureLines.Steps - 1]));
                births[i] = a;
                lengthPx[i] = a.z > 0 && b.z > 0 && GraphWarp.FocusFade(life.Points[0].x, GraphWarp.Current) > 0.5f ? Vector2.Distance(a, b) / scale : 0;
                if (a.x > 0 && a.x < w) longest = Mathf.Max(longest, lengthPx[i]);
                wasNamed[i] = named[i];
                named[i] = traced[i] = false;
            }

            lit.Clear();
            for (int i = 0; i < n; i++)
            {
                if (lengthPx[i] > 0 && (lives[i].Followed || i == told)) lit.Add(i);
            }

            taken.Clear();
            StreamNames?.Rects(cam, taken);
            rings.Find(cam);
            for (int i = 0; Bar != null && i < Bar.Length; i++) bar[i] = cam.WorldToScreenPoint(GraphWarp.ToWorld(Bar[i]));
            int room = subject >= 0 ? 0 : Mathf.RoundToInt(Mathf.Lerp(FewNames, ManyNames, Mathf.InverseLerp(ManyFromPx * 0.5f, ManyFromPx, longest)));
            for (int pass = 0; pass < 2 * NamedFrom.Length && room > 0; pass++)
            {
                int tier = pass / 2;
                bool kept = pass % 2 == 0;
                for (int j = 0; j < n && room > 0; j++)
                {
                    int i = order[j];
                    FamousLife life = lives[i];
                    if (life.Label == null || !life.BornHere || refused[i] || i == told || NameTier(life) != tier || (wasNamed[i] && !afresh) != kept || lengthPx[i] < NamedFrom[tier]) continue;
                    if (kept) named[i] = Room(i, drop[i], cam, scale, w, h);
                    foreach (float below in drops)
                    {
                        if (!named[i]) named[i] = Room(i, below, cam, scale, w, h);
                    }

                    if (named[i]) room--;
                }
            }

            bool leaving = false;
            for (int i = 0; i < n; i++) leaving |= wasNamed[i] && !named[i] && !waiting[i];
            if (leaving && comeAt <= 0) comeAt = GraphTime.Now + ExchangeSeconds;
            for (int i = 0; i < n; i++) waiting[i] = named[i] && comeAt > 0 && (waiting[i] || !wasNamed[i]);
        }

        /// <summary>
        /// Takes this place of a life's name if it lies in the picture, no other name is near, and no line that stands out crosses
        /// it: neither one of those named so far, nor the bar, nor the life's own, which may not cross another name either.
        /// </summary>
        bool Room(int i, float below, Camera cam, float scale, float w, float h)
        {
            Rect letters = Letters(i, below, scale), rect = Rect.MinMaxRect(births[i].x - RoleRadius * scale, letters.yMin, letters.xMax, letters.yMax);
            if (rect.xMin < 12 * scale || rect.xMax > w - 12 * scale || rect.yMin < LowestPlace * h || rect.yMax > HighestPlace * h) return false;
            float x = RoomX * scale, y = RoomY * scale;
            if (Taken(Rect.MinMaxRect(rect.xMin - x, rect.yMin - y, rect.xMax + x, rect.yMax + y)) || rings.Meet(rect, lives[i].Label.AnchorKey)) return false;
            if (OnBar(letters) || Crosses(i, letters, cam)) return false;
            foreach (int other in lit)
            {
                if (Crosses(other, letters, cam)) return false;
            }

            foreach (Rect name in taken)
            {
                if (Crosses(i, name, cam)) return false;
            }

            taken.Add(rect);
            lit.Add(i);
            drop[i] = below;
            return true;
        }

        /// <summary>Where the letters of a life's name lie on the screen, this far below their first place beside the birth.</summary>
        Rect Letters(int i, float below, float scale)
        {
            LabelSpec label = lives[i].Label;
            float height = label.SizePx * scale;
            return new Rect(births[i].x + FigureLines.NameOffset.x * scale, births[i].y + (FigureLines.NameOffset.y - below) * scale - 0.5f * height, label.Width * scale, height);
        }

        bool Taken(Rect rect)
        {
            foreach (Rect r in taken)
            {
                if (r.Overlaps(rect)) return true;
            }

            return false;
        }

        /// <summary>Whether a place on the screen touches what no name touches (<see cref="Bar"/>).</summary>
        bool OnBar(Rect letters)
        {
            int n = Bar?.Length ?? 0;
            Vector2 middle = letters.center;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = bar[i], b = bar[j];
                if (Cuts(letters, a, b)) return true;
                if (n > 2 && a.y > middle.y != b.y > middle.y && middle.x < (b.x - a.x) * (middle.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }

            return inside;
        }

        /// <summary>Whether the line of a life runs through a place on the screen.</summary>
        bool Crosses(int i, Rect rect, Camera cam)
        {
            int first = i * TracePoints;
            if (!traced[i])
            {
                traced[i] = true;
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
                for (int k = 0; k < TracePoints; k++)
                {
                    Vector2 at = cam.WorldToScreenPoint(GraphWarp.ToWorld(lives[i].Points[k * (FigureLines.Steps - 1) / (TracePoints - 1)]));
                    trace[first + k] = at;
                    min = Vector2.Min(min, at);
                    max = Vector2.Max(max, at);
                }

                around[i] = Rect.MinMaxRect(min.x, min.y, max.x + 0.1f, max.y + 0.1f);
            }

            if (!around[i].Overlaps(rect)) return false;
            for (int k = first + 1; k < first + TracePoints; k++)
            {
                if (Cuts(rect, trace[k - 1], trace[k])) return true;
            }

            return false;
        }

        /// <summary>Whether a straight line runs through a rectangle (Liang and Barsky's clipping).</summary>
        internal static bool Cuts(Rect r, Vector2 a, Vector2 b)
        {
            float from = 0, to = 1;
            return Clip(a.x - b.x, a.x - r.xMin, ref from, ref to) && Clip(b.x - a.x, r.xMax - a.x, ref from, ref to) &&
                   Clip(a.y - b.y, a.y - r.yMin, ref from, ref to) && Clip(b.y - a.y, r.yMax - a.y, ref from, ref to);
        }

        static bool Clip(float way, float room, ref float from, ref float to)
        {
            if (way == 0) return room >= 0;
            float t = room / way;
            if (way < 0) from = Mathf.Max(from, t);
            else to = Mathf.Min(to, t);
            return from <= to;
        }

        /// <summary>
        /// Brings out the life nearest the pointer: its name stands right at the pointer, so the HUD's tooltip tells the rest, and
        /// comes along when the pointer slides out of it along the life. A name already under the pointer is left alone.
        /// </summary>
        bool PointAt(Camera cam, LabelSystem labels)
        {
            int found = -1;
            float along = 0;
            Vector3 place = default;
            GraphRoot root = GraphRoot.Instance;
            if (PointerInput.Available && (root == null || !root.TourActive) && !UI.HudKit.PointerOverUi() &&
                (labels.Hovered == null || labels.Hovered == pointed[0] || labels.Hovered == pointed[1]))
            {
                found = Nearest(cam, PointerInput.Position, out place, out along);
                if (found == subject) found = -1;
            }

            if (found == pointedAt)
            {
                // a name just placed is under the pointer only after the next layout
                if (found < 0 || labels.Hovered == pointed[spare] || Time.frameCount < pointedFrame + LayoutFrames || IsAtPointer(pointed[spare], cam)) return false;
                PlaceAtPointer(pointed[spare], place, along, cam);
                return true;
            }

            if (pointedAt >= 0)
            {
                pointed[spare].Hidden = true;
                elsewhere.Remove(pointed[spare]);
                spare = 1 - spare; // the HUD looks up a label's anchor once, so another life needs another label
            }

            pointedAt = found;
            broughtOut = true;
            if (found < 0) return true;
            FamousLife life = lives[found];
            LabelSpec spec = pointed[spare];
            spec.AnchorKey = life.Label.AnchorKey;
            spec.Ids = life.Label.Ids;
            spec.OnClick = life.Label.OnClick;
            PlaceAtPointer(spec, place, along, cam);
            spec.Hidden = false;
            labels.SetText(spec, life.Label.Text);
            return true;
        }

        void PlaceAtPointer(LabelSpec spec, Vector3 place, float along, Camera cam)
        {
            Vector2 on = cam.WorldToScreenPoint(GraphWarp.ToWorld(place));
            spec.Data = place;
            spec.PixelOffset = (PointerInput.Position - on) / LabelSystem.UiScale + new Vector2(0, OverPointer);
            pointedFrame = Time.frameCount;
            pointedAlong = along;
            elsewhere[spec] = (pointedAt, along);
        }

        /// <summary>False once the pointer or the life under it has moved away from where the name was placed.</summary>
        static bool IsAtPointer(LabelSpec spec, Camera cam)
        {
            Vector2 on = cam.WorldToScreenPoint(GraphWarp.ToWorld(spec.Data));
            return (on + (spec.PixelOffset - new Vector2(0, OverPointer)) * LabelSystem.UiScale - PointerInput.Position).sqrMagnitude < 4f;
        }

        int Nearest(Camera cam, Vector2 pointer, out Vector3 place, out float at)
        {
            float scale = LabelSystem.UiScale, best = Reach * scale;
            int found = -1;
            place = default;
            at = 0;
            for (int i = 0; i < lives.Count; i++)
            {
                float length = lengthPx[i] * scale;
                FamousLife life = lives[i];
                if (length <= 0 || life.Label == null) continue;
                Vector3 a = cam.WorldToScreenPoint(GraphWarp.ToWorld(life.Points[0]));
                if (a.z <= 0 || ((Vector2)a - pointer).sqrMagnitude > (1.6f * length + best) * (1.6f * length + best)) continue;
                Vector3 before = life.Points[0];
                for (int k = PointerStep; k < FigureLines.Steps + PointerStep - 1; k += PointerStep)
                {
                    int end = Mathf.Min(k, FigureLines.Steps - 1);
                    Vector3 data = life.Points[end];
                    Vector3 b = cam.WorldToScreenPoint(GraphWarp.ToWorld(data));
                    Vector2 way = b - a;
                    float along = Mathf.Clamp01(Vector2.Dot(pointer - (Vector2)a, way) / Mathf.Max(way.sqrMagnitude, 1e-3f));
                    float d = Vector2.Distance(pointer, (Vector2)a + way * along);
                    if (d < best)
                    {
                        best = d;
                        found = i;
                        place = Vector3.Lerp(before, data, along);
                        at = Mathf.Lerp(k - PointerStep, end, along) / (FigureLines.Steps - 1);
                    }

                    a = b;
                    before = data;
                }
            }

            return found;
        }
    }
}
