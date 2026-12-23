using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The work that is not drawn. In every year the Tree shows only the trades somebody counted, and one leaf stands for the same part
    /// of all that was made; so the rest of that year's work stands behind it as a wood in the dusk: 8 to 16 dark cut crowns, flat,
    /// round or narrow and tall, each on one thick stem that forks once, without names, that together have as many leaves as are
    /// missing, by the same law of size as the crowns of the Tree (<see cref="ChainTreeLaw.Pad"/>). One name in it says how much that
    /// is. In 1900 it is a small wood, in 2015 a large one, and the Tree never looks as if the economy had shrunk. One mesh, drawn by
    /// Why/ChWoodland. Main thread after <see cref="Prepare"/>.
    /// </summary>
    public sealed class ChainWoodlandLayer : GraphLayer
    {
        public override int Order => 69;

        /// <summary>The most and the fewest crowns there are, and about how many leaves one of them has.</summary>
        const int Crowns = 16, Fewest = 8;

        const float Each = 7000;

        /// <summary>How broad a crown of so many leaves may be at most (as the Tree crowds the leaves of a giant).</summary>
        const float Largest = 1.3f;

        /// <summary>
        /// The three kinds of tree: flat, round, and narrow and tall. Half their breadth and height for a crown of the same leaves,
        /// whose product is about the same for all three; and where their stem forks, as a part of the way from the ground to the crown.
        /// </summary>
        static readonly float[] Broader = { 1.60f, 1.08f, 0.66f }, Higher = { 0.66f, 1.00f, 1.55f }, Forks = { 0.50f, 0.40f, 0.28f };

        /// <summary>
        /// Which kind each place has. It follows from the place alone, so that a tree is the same tree in every year; the first eight
        /// places, which stand in every year, have all three.
        /// </summary>
        static readonly int[] Kind = { 0, 2, 1, 0, 2, 1, 1, 0, 0, 1, 0, 2, 1, 2, 1, 1 };

        /// <summary>Seconds a change of year takes, as that of the Tree does.</summary>
        const float Turns = 1.8f;

        /// <summary>Not all crowns of a wood are alike: by this much one has more leaves than the next.</summary>
        static readonly float[] Weight = { 1.25f, 1.18f, 1.05f, 1.00f, 0.92f, 1.10f, 0.86f, 0.95f, 1.12f, 0.90f, 1.02f, 0.84f, 1.08f, 0.82f, 0.94f, 0.80f };

        /// <summary>
        /// Where the crowns stand, as the first view sees them: to the side and how high on the plane of the Tree, and how far behind it
        /// they really are. The first eight stand in every year, the others come with more leaves.
        /// </summary>
        static readonly Vector3[] Wide =
        {
            new Vector3(-5.5f, 3.3f, 4.0f), new Vector3(5.5f, 3.0f, 4.5f), new Vector3(-3.2f, 4.5f, 6.0f), new Vector3(3.5f, 4.4f, 6.0f),
            new Vector3(-1.7f, 2.7f, 7.0f), new Vector3(1.7f, 3.4f, 5.5f), new Vector3(-6.6f, 5.0f, 7.0f), new Vector3(6.9f, 4.8f, 7.0f),
            new Vector3(0.2f, 4.6f, 8.0f), new Vector3(-4.0f, 2.3f, 3.6f), new Vector3(4.1f, 2.0f, 3.6f), new Vector3(-7.2f, 2.5f, 5.5f),
            new Vector3(7.4f, 2.3f, 5.5f), new Vector3(2.6f, 2.1f, 7.5f), new Vector3(-0.4f, 1.9f, 8.5f), new Vector3(5.6f, 5.6f, 9.0f)
        };

        /// <summary>Upright they stand low and close before one another, so that the crowns in front hide the stems of those behind.</summary>
        static readonly Vector3[] Tall =
        {
            new Vector3(-2.7f, 3.5f, 4.0f), new Vector3(2.7f, 3.1f, 4.5f), new Vector3(-1.7f, 4.9f, 6.0f), new Vector3(1.8f, 4.6f, 6.0f),
            new Vector3(-0.8f, 2.7f, 5.0f), new Vector3(3.0f, 5.3f, 5.5f), new Vector3(-3.0f, 5.4f, 7.0f), new Vector3(0.2f, 5.6f, 7.0f),
            new Vector3(-2.6f, 1.7f, 3.6f), new Vector3(2.3f, 1.6f, 3.6f), new Vector3(-1.3f, 3.8f, 8.0f), new Vector3(0.8f, 1.9f, 4.2f),
            new Vector3(3.2f, 3.9f, 7.5f), new Vector3(-3.2f, 4.1f, 8.0f), new Vector3(1.1f, 3.4f, 9.0f), new Vector3(-1.6f, 2.0f, 4.4f)
        };

        static readonly int AtId = Shader.PropertyToID("_WdAt"), UpId = Shader.PropertyToID("_WdUp"), BaseId = Shader.PropertyToID("_WdBase"), ShowId = Shader.PropertyToID("_WdShow"), ForkId = Shader.PropertyToID("_WdFork");

        static readonly Color Quiet = new Color(0.66f, 0.71f, 0.80f), Lit = new Color(1, 1, 1);

        ChainNet net;
        bool hooked;

        // of each year: how many leaves each crown has, what part of all work is missing, and of what the drawn work is made
        float[][] leaves;
        int[] share;
        string[] who;
        Vector3 works;

        /// <summary>The trades everybody knows, by their names on the Tree and in a sentence: those of them that have no crown in a year stand in its wood.</summary>
        static readonly (string id, string word)[] Known = { ("farmers", "farms"), ("shops", "shops"), ("builders", "builders"), ("hospitals", "hospitals"), ("schools", "schools"), ("banks", "banks") };

        /// <summary>A crown is a trade's own by its id or by its name: "Supermarkets and food shops" are shops.</summary>
        static bool Is(ChainNet.Node a, string id, string word)
        {
            if (a.id == id) return true;
            string name = " " + a.name.ToLowerInvariant() + " ";
            return name.Contains(" " + word + " ") || name.Contains(" " + id + " ");
        }

        internal static bool Everybody(ChainNet.Node a)
        {
            foreach ((string id, string word) in Known)
                if (Is(a, id, word)) return true;
            return false;
        }

        Mesh mesh;
        Material paint;
        MeshRenderer wood;
        readonly Vector4[] at = new Vector4[Crowns], up = new Vector4[Crowns], foot = new Vector4[Crowns];
        readonly float[] fork = new float[Crowns];
        readonly float[] from = new float[Crowns], to = new float[Crowns], shown = new float[Crowns];
        readonly Vector3[] place = new Vector3[Crowns];
        float since = Turns, dim, gone;
        int laid = -1, said = -1;
        float shape;

        LabelSystem labels;
        LabelSpec label;

        /// <summary>The name is pointed at: the line at the foot says what the wood is.</summary>
        bool Pointed => labels != null && labels.Hovered == label && !label.Hidden;

        static ChainWoodlandLayer standing;

        /// <summary>
        /// The crown of the wood, of the year shown, into which what was drawn at a place of the Tree goes back: a point before it, and
        /// half its breadth (w). The nearest one as the eye sees them, rather one above, so that one sees them go up and back while the
        /// others fall; w 0: there is no wood.
        /// </summary>
        internal static Vector4 Into(Vector3 from)
        {
            ChainWoodlandLayer w = standing;
            if (w == null || w.wood == null || ChainTree.Whole == null) return Vector4.zero;
            bool upright = ChainRoot.Upright;
            float ground = ChainForm.Now.Ground, leaf = ChainTree.Whole.Leaf, nearest = float.MaxValue;
            Vector3 eye = ChainRoot.EyeOf(ChainRoot.Opening());
            Vector4 into = Vector4.zero;
            for (int k = 0; k < Crowns; k++)
            {
                float n = w.leaves[w.net.Now][k];
                if (n <= 1) continue;
                ChainTreeLaw.Pad(leaf, n, Largest, 0, out float wide, out float high);
                Vector3 spot = (upright ? Tall : Wide)[k];
                float tall = Mathf.Sqrt(wide * high) * Higher[Kind[k]], broad = Mathf.Sqrt(wide * high) * Broader[Kind[k]];
                Vector2 seen = new Vector2(spot.x, Mathf.Max(spot.y, ground + (upright ? 0.80f : 0.42f) + tall));
                float off = (seen - (Vector2)from - new Vector2(0, 1.2f)).sqrMagnitude;
                if (off >= nearest) continue;
                nearest = off;
                float far = (spot.z - eye.z) / -eye.z;
                Vector3 centre = eye + far * (new Vector3(seen.x, seen.y, 0) - eye);
                // before its front, or one would not see it arrive
                into = new Vector4(centre.x, centre.y, centre.z - broad * far, broad * far);
            }

            return into;
        }

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            if (net == null) return;
            double all = net.Moments[net.Moments.Count - 1].gdp;
            leaves = new float[net.Moments.Count][];
            share = new int[net.Moments.Count];
            who = new string[net.Moments.Count];
            double[] of = new double[3];
            for (int m = 0; m < net.Moments.Count; m++)
            {
                double drawn = 0;
                foreach (ChainNet.Node a in net.Moments[m].Facts)
                {
                    if (a == null) continue;
                    double own = ChainTreeLaw.Leaves(a);
                    drawn += own;
                    for (int k = 0; k < 3; k++) of[k] += own * a.works[k];
                }

                // a leaf of a year is as large a part of all that was made then as one of today, so what is missing is counted in the same leaves
                List<string> here = new List<string>();
                foreach ((string id, string word) in Known)
                {
                    bool crowned = false;
                    foreach (ChainNet.Node a in net.Moments[m].Facts)
                        crowned |= a != null && ChainTreeLaw.Leaves(a) >= 0.5 && Is(a, id, word);
                    if (here.Count < 3 && !crowned) here.Add(word);
                }

                who[m] = here.Count == 0 ? null : string.Join(", ", here) + " and more";
                double missing = Math.Max(0, all - drawn);
                share[m] = (int)Math.Round(100 * missing / all);
                int crowns = Mathf.Clamp(Mathf.RoundToInt((float)missing / Each), Fewest, Crowns);
                float weights = 0;
                for (int k = 0; k < crowns; k++) weights += Weight[k];
                leaves[m] = new float[Crowns];
                for (int k = 0; k < crowns; k++) leaves[m][k] = (float)missing * Weight[k] / weights;
            }

            double sum = Math.Max(1e-9, of[0] + of[1] + of[2]);
            works = new Vector3((float)(of[0] / sum), (float)(of[1] / sum), (float)(of[2] / sum));
        }

        public override void Upload(GraphContext ctx)
        {
            if (net == null || !(ChainForm.Now is ChainTree)) return;
            transform.SetParent(ChainRoot.Transform, false);
            mesh = Cut();
            paint = new Material(Shader.Find("Why/ChWoodland")) { name = "Chain woodland" };
            wood = AddMesh("Woodland", mesh, paint);
            for (int k = 0; k < Crowns; k++) fork[k] = Forks[Kind[k]];
            paint.SetFloatArray(ForkId, fork);
            wood.enabled = false;

            labels = ctx.Labels;
            label = new LabelSpec
            {
                Text = "All other work", Fixed = true, Hidden = true, OnTop = true, Undimmed = true, Candidates = false, SizePx = 15.5f, Priority = 140,
                Color = Quiet, Align = TextAlignmentOptions.Center
            };
            labels.Replace(this, new List<LabelSpec> { label });

            for (int k = 0; k < Crowns; k++) from[k] = to[k] = shown[k] = leaves[net.Now][k];
            ChainState.Turned += Turn;
            standing = this;
        }

        /// <summary>
        /// The line at the foot says what the wood is while its name is pointed at. Hooked at the first frame, after every layer has had
        /// its say, so that no other line of the foot hides it. The line is short: a longer one runs into the year beside it.
        /// </summary>
        void Hook()
        {
            if (hooked || !(FrontierMode.Words[(int)Mode.Why] is ModeWords words)) return;
            hooked = true;
            Func<string> light = words.Light;
            words.Light = () => Pointed ? "The dark wood: the trades not drawn here, leaf for leaf" : light?.Invoke();
        }

        /// <summary>Another year: each crown goes from where it is this moment to what it has then.</summary>
        void Turn()
        {
            for (int k = 0; k < Crowns; k++)
            {
                from[k] = shown[k];
                to[k] = leaves[net.Now][k];
            }

            since = 0;
        }

        static float Part(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (wood == null || ChainTree.Whole == null) return;
            Hook();
            float open = ChainRoot.Shown, dt = GraphTime.Delta;
            if (open <= 0.002f)
            {
                wood.enabled = false;
                since = Turns;
                for (int k = 0; k < Crowns; k++) from[k] = shown[k] = to[k];
                Hide();
                return;
            }

            if (laid != ChainRoot.Version || Mathf.Abs(shape - ScreenLayout.Aspect) > 0.01f) Lay();
            since = Mathf.Min(Turns, since + Mathf.Min(dt, 0.05f));
            float u = since / Turns;

            // it steps back while something else is told, and leaves the stage to a law or to a look ahead
            bool picked = ChainState.Main != null || ChainState.Land >= 0 || ChainState.Shock != null || ChainState.Told || FrontierState.Lens == Lens.Future;
            dim = Mathf.MoveTowards(dim, picked || ChainScene.Now == Scene.Stop || ChainScene.Now == Scene.Push || ChainScene.Now == Scene.Moat ? 1 : 0, 1.6f * dt);
            gone = Mathf.MoveTowards(gone, ChainScene.Now == Scene.Law || ChainScene.Now == Scene.Fate ? 1 : 0, 2 * dt);
            // it stands behind the Tree for the eye of this view only; one who stands beside the Tree with a person would have it before the Tree
            float light = (1 - 0.55f * dim) * (1 - gone) * (1 - Part(0, 0.3f, ChainRoot.Back)) * (1 - Part(0.05f, 0.55f, Passage.Sunk)); // and it goes into the night with a Tree that sinks

            float ground = ChainForm.Now.Ground, leaf = ChainTree.Whole.Leaf;
            bool upright = ChainRoot.Upright;
            Vector3 eye = ChainRoot.EyeOf(ChainRoot.Opening());
            for (int k = 0; k < Crowns; k++)
            {
                // ---- what it has this moment: what is new grows from the ground, its stem first; what is gone falls and lies down
                float n = to[k], stem = 1, crown = 1, drop = 0;
                bool there = from[k] > 1 || to[k] > 1;
                if (!there) stem = crown = 0;
                else if (from[k] <= 1)
                {
                    stem = Part(0.05f, 0.55f, u);
                    crown = Part(0.45f, 0.95f, u);
                }
                else if (to[k] <= 1)
                {
                    n = from[k];
                    drop = Mathf.Clamp01(u / 0.55f);
                    crown = 1 - Part(0.35f, 0.70f, u);
                    stem = 1 - Part(0.25f, 0.75f, u);
                }
                else n = Mathf.Lerp(from[k], to[k], Part(0.15f, 0.90f, u));

                shown[k] = u >= 1 ? to[k] : drop > 0 ? from[k] : n * (stem > 0 ? 1 : 0);
                // from the map it grows with the Tree
                stem *= Part(0.35f, 0.75f, open);
                crown *= Part(0.60f, 0.98f, open);

                Vector3 spot = (upright ? Tall : Wide)[k];
                // the farther back it stands the larger it is made, so that on the screen it keeps the size its leaves ask for
                float far = (spot.z - eye.z) / -eye.z;
                // as large as the law says; its kind decides how that is shared between breadth and height
                ChainTreeLaw.Pad(leaf, n, Largest, 0, out float wide, out float high);
                float r = Mathf.Sqrt(wide * high), shaped = 0.93f + 0.14f * (k * 0.618f % 1);
                int kind = Kind[k];
                float broad = r * Broader[kind] * shaped, tall = r * Higher[kind] / shaped;
                // a crown never sits on the ground: it stands clear of it on a piece of stem, whatever it has
                float over = Mathf.Max(spot.y, ground + (upright ? 0.80f : 0.42f) + tall);
                Vector3 centre = eye + far * (new Vector3(spot.x, over, 0) - eye);
                centre.y = Mathf.Lerp(centre.y, ground + 0.15f, drop * drop);
                place[k] = centre;
                at[k] = new Vector4(centre.x, centre.y, centre.z, broad * far);
                // the stem is thicker than the wood of the Tree would be that carries so many leaves: there is only one, and it must read
                float thick = Mathf.Min(leaf * 0.34f * Mathf.Sqrt(n), 0.19f * r + 0.03f) * far;
                up[k] = new Vector4(tall * far, thick, stem, crown);
                // it stands where the eye sees the ground of the Tree, however far behind it is, so that one wood stands in one land;
                // upright, where stems side by side would stand as a row of poles, they rise from behind the Tree and lean out
                float lean = ((k * 0.381966f % 1) - 0.5f) * 1.1f * r, rooted = (upright ? 0.86f * centre.x : centre.x) + lean * far;
                foot[k] = new Vector4(rooted, eye.y + far * (ground - 0.15f - eye.y), centre.z, spot.z);
            }

            wood.enabled = light > 0.01f;
            paint.SetVectorArray(AtId, at);
            paint.SetVectorArray(UpId, up);
            paint.SetVectorArray(BaseId, foot);
            paint.SetVector(ShowId, new Vector4(light, upright ? 1 : 0, 0, 0));
            Name(rig, eye, u, open, ground);
        }

        /// <summary>The stage changed: the name finds its place again, and says again what it says.</summary>
        void Lay()
        {
            laid = ChainRoot.Version;
            shape = ScreenLayout.Aspect;
            said = -1;
        }

        void Hide()
        {
            if (label == null || label.Hidden) return;
            label.Hidden = true;
            labels.MarkDirty();
        }

        /// <summary>The one name in the wood: how much of all work it is. Low at its left, where nothing of the Tree reaches.</summary>
        void Name(CameraRig rig, Vector3 eye, float u, float open, float ground)
        {
            bool want = open > 0.97f && u > 0.7f && ChainState.Main == null && ChainState.Land < 0 && ChainState.Shock == null && ChainScene.Now == Scene.None && ChainRoot.Back <= 0
                        && !ChainState.Told && ChainRoot.Distance > 0.75f * ChainRoot.Far;
            if (!want)
            {
                Hide();
                return;
            }

            if (said != net.Now)
            {
                said = net.Now;
                string all = net.Today ? "All other work in the world" : "All other work";
                string sum = $"{all}:\n\u2248 {share[net.Now]} of 100 dollars";
                labels.SetText(label, who[net.Now] == null ? sum : $"{sum}\n<size=88%>{who[net.Now]}</size>");
                labels.MarkDirty();
            }

            label.Color = Pointed ? Lit : Quiet;
            Vector3 spot = ChainRoot.Upright ? new Vector3(-2.15f, ground + 0.62f, 2) : new Vector3(-6.4f, ground + 1.15f, 3);
            float far = (spot.z - eye.z) / -eye.z;
            Vector3 world = ChainRoot.ToWorld(eye + far * (new Vector3(spot.x, spot.y, 0) - eye));
            if (label.Hidden || (label.Data - world).sqrMagnitude > 1e-6f)
            {
                label.Data = world;
                label.Hidden = false;
                labels.MarkDirty();
            }
        }

        // ---- the mesh: every crown a few cut bodies on one stem that forks once, each vertex told which crown it is of

        /// <summary>
        /// One body of a crown: how many sides it has; its rings from the top down, each how high and how wide in parts of its half
        /// height and breadth; how high its point stands below. Few and large faces.
        /// </summary>
        struct Body
        {
            public Vector3 Middle, Half;
            public int Sides;
            public Vector2[] Rings;
            public float Under;
        }

        /// <summary>
        /// The bodies of a crown of one kind, in a crown that reaches about 1 to every side and up: a flat one is a broad shallow cap with
        /// a smaller one below its side, a round one a ball of few faces, a tall one a spindle.
        /// </summary>
        static Body[] Bodies(int kind, float side)
        {
            if (kind == 0)
            {
                Vector2[] cap = { new Vector2(0.62f, 0.62f), new Vector2(-0.22f, 1.00f) };
                return new[]
                {
                    new Body { Middle = new Vector3(side * -0.04f, 0.14f, 0), Half = new Vector3(0.96f, 0.90f, 0.86f), Sides = 7, Rings = cap, Under = -0.62f },
                    new Body { Middle = new Vector3(side * 0.50f, -0.52f, -0.20f), Half = new Vector3(0.52f, 0.58f, 0.50f), Sides = 6, Rings = cap, Under = -0.56f }
                };
            }

            if (kind == 1)
            {
                Vector2[] ball = { new Vector2(0.64f, 0.72f), new Vector2(0.00f, 1.00f), new Vector2(-0.62f, 0.72f) };
                return new[]
                {
                    new Body { Middle = new Vector3(side * -0.12f, 0.12f, 0), Half = new Vector3(0.88f, 0.88f, 0.80f), Sides = 7, Rings = ball, Under = -0.94f },
                    new Body { Middle = new Vector3(side * 0.66f, -0.38f, -0.24f), Half = new Vector3(0.52f, 0.54f, 0.48f), Sides = 6, Rings = ball, Under = -0.94f }
                };
            }

            // as a cypress: broadest low down, drawn out to a point at the top
            return new[]
            {
                new Body
                {
                    Middle = new Vector3(0, 0, 0), Half = new Vector3(1.0f, 1.0f, 0.9f), Sides = 6, Under = -1.0f,
                    Rings = new[] { new Vector2(0.46f, 0.46f), new Vector2(-0.10f, 0.86f), new Vector2(-0.58f, 1.00f), new Vector2(-0.88f, 0.66f) }
                }
            };
        }

        Mesh Cut()
        {
            List<Vector3> point = new List<Vector3>();
            List<Vector4> of = new List<Vector4>(), side0 = new List<Vector4>(), side1 = new List<Vector4>(), side2 = new List<Vector4>();
            System.Random chance = new System.Random(31);
            float U() => (float)chance.NextDouble();

            void Corner(Vector3 p, int crown, int kind, float own, int corner, Vector4 a, Vector4 b, Vector4 c)
            {
                point.Add(p);
                of.Add(new Vector4(crown, kind, own, corner));
                side0.Add(a);
                side1.Add(b);
                side2.Add(c);
            }

            // which tier a face is of: as many of each as the drawn work has
            int Tier() => U() is float t && t < works.x ? 0 : t < works.x + works.y ? 1 : 2;

            for (int crown = 0; crown < Crowns; crown++)
            {
                float turned = U();
                float aside = crown % 2 == 0 ? -1 : 1;
                foreach (Body body in Bodies(Kind[crown], aside))
                {
                    // a point on top, the rings, a point below
                    int round = body.Sides, rings = body.Rings.Length;
                    Vector3 middle = body.Middle, half = body.Half;
                    List<Vector3> v = new List<Vector3> { middle + new Vector3((U() - 0.5f) * 0.24f * half.x, half.y, 0) };
                    for (int r = 0; r < rings; r++)
                    {
                        for (int i = 0; i < round; i++)
                        {
                            float a = 2 * Mathf.PI * (i + 0.5f * (r % 2) + turned + 0.22f * (U() - 0.5f)) / round, jag = 0.90f + 0.20f * U();
                            float wide = body.Rings[r].y * jag;
                            v.Add(middle + new Vector3(half.x * wide * Mathf.Cos(a), half.y * (body.Rings[r].x + 0.12f * (U() - 0.5f)), half.z * wide * Mathf.Sin(a)));
                        }
                    }

                    v.Add(middle + new Vector3(0, body.Under * half.y, 0));
                    List<int> face = new List<int>();
                    int Ring(int r, int i) => 1 + r * round + (i % round + round) % round;
                    for (int i = 0; i < round; i++)
                    {
                        face.AddRange(new[] { 0, Ring(0, i + 1), Ring(0, i) });
                        for (int r = 0; r < rings - 1; r++)
                        {
                            // every second ring is turned by half a step, one way or the other
                            int shift = r % 2 == 0 ? 0 : 1;
                            face.AddRange(new[] { Ring(r, i), Ring(r, i + 1), Ring(r + 1, i + shift) });
                            face.AddRange(new[] { Ring(r, i + 1 - shift), Ring(r + 1, i + 1), Ring(r + 1, i) });
                        }

                        face.AddRange(new[] { v.Count - 1, Ring(rings - 1, i), Ring(rings - 1, i + 1) });
                    }

                    // each face looks out, and knows where the one beyond each side looks
                    int faces = face.Count / 3;
                    Vector3[] looks = new Vector3[faces];
                    Vector3 heart = middle + new Vector3(0, 0.05f * half.y, 0);
                    Dictionary<(int, int), (int one, int two)> meet = new Dictionary<(int, int), (int, int)>();
                    (int, int) Side(int f, int k)
                    {
                        int p = face[3 * f + (k + 1) % 3], q = face[3 * f + (k + 2) % 3];
                        return p < q ? (p, q) : (q, p);
                    }

                    for (int f = 0; f < faces; f++)
                    {
                        Vector3 a = v[face[3 * f]], b = v[face[3 * f + 1]], c = v[face[3 * f + 2]], n = Vector3.Cross(b - a, c - a).normalized;
                        looks[f] = Vector3.Dot(n, (a + b + c) / 3 - heart) < 0 ? -n : n;
                        for (int k = 0; k < 3; k++) meet[Side(f, k)] = meet.TryGetValue(Side(f, k), out (int one, int two) m) ? (m.one, f) : (f, f);
                    }

                    for (int f = 0; f < faces; f++)
                    {
                        Vector4[] beyond = new Vector4[3];
                        for (int k = 0; k < 3; k++)
                        {
                            (int one, int two) = meet[Side(f, k)];
                            Vector3 n = looks[one == f ? two : one];
                            beyond[k] = new Vector4(n.x, n.y, n.z, 0);
                        }

                        float own = U();
                        beyond[0].w = Tier();
                        for (int k = 0; k < 3; k++) Corner(v[face[3 * f + k]], crown, 0, own, k, beyond[0], beyond[1], beyond[2]);
                    }
                }

                // the stem: one trunk from the ground to a fork, and there two limbs into the crown. A vertex says which place of that way
                // it is (0 the foot, 1 the fork, 2 the end of a limb), and where round the stem it stands; the shader puts it there
                void Piece(Vector2 into, int lower, int sides, float thin0, float thin1)
                {
                    float twist = U();
                    for (int i = 0; i < sides; i++)
                    {
                        float a = 2 * Mathf.PI * (i + twist) / sides, b = 2 * Mathf.PI * (i + 1 + twist) / sides, own = U(), tier = Tier();
                        Vector3 p = new Vector3(Mathf.Cos(a) * thin0, lower, Mathf.Sin(a) * thin0), q = new Vector3(Mathf.Cos(b) * thin0, lower, Mathf.Sin(b) * thin0);
                        Vector3 r = new Vector3(Mathf.Cos(a) * thin1, lower + 1, Mathf.Sin(a) * thin1), s = new Vector3(Mathf.Cos(b) * thin1, lower + 1, Mathf.Sin(b) * thin1);
                        Vector4 rest = new Vector4(into.x, into.y, 0, tier);
                        // only the long edges are lit, softly: where a face begins and ends along the stem
                        Corner(p, crown, 1, own, 0, rest, default, default);
                        Corner(q, crown, 1, own, 1, rest, default, default);
                        Corner(r, crown, 1, own, 2, rest, default, default);
                        Corner(q, crown, 1, own, 0, rest, default, default);
                        Corner(s, crown, 1, own, 1, rest, default, default);
                        Corner(r, crown, 1, own, 2, rest, default, default);
                    }
                }

                // where the two limbs end in the crown, in parts of its half breadth and height: the second goes into the body at the side
                (Vector2 up0, Vector2 out0) = Kind[crown] == 0 ? (new Vector2(-0.46f * aside, 0.06f), new Vector2(0.56f * aside, -0.50f))
                    : Kind[crown] == 1 ? (new Vector2(-0.40f * aside, 0.14f), new Vector2(0.68f * aside, -0.40f))
                    : (new Vector2(-0.30f, -0.46f), new Vector2(0.22f, 0.02f));
                Piece(Vector2.zero, 0, 5, 1.00f, 0.74f);
                Piece(up0, 1, 5, 0.64f, 0.24f);
                Piece(out0, 1, 5, 0.58f, 0.22f);
            }

            Mesh cut = new Mesh { name = "Chain woodland", indexFormat = IndexFormat.UInt32 };
            cut.SetVertices(point);
            cut.SetUVs(0, of);
            cut.SetUVs(1, side0);
            cut.SetUVs(2, side1);
            cut.SetUVs(3, side2);
            int[] index = new int[point.Count];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            cut.SetIndices(index, MeshTopology.Triangles, 0, false);
            cut.bounds = new Bounds(new Vector3(0, 5, 6), 60 * Vector3.one);
            cut.UploadMeshData(true);
            return cut;
        }

        void OnDestroy()
        {
            ChainState.Turned -= Turn;
            if (standing == this) standing = null;
            if (mesh) Destroy(mesh);
            if (paint) Destroy(paint);
        }
    }
}
