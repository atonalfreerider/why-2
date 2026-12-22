using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The work that is not drawn. In every year the Tree shows only the trades somebody counted, and one leaf stands for the same part
    /// of all that was made; so the rest of that year's work stands behind it as a wood in the dusk: 8 to 16 dark cut crowns on dark
    /// stems, without names, that together have as many leaves as are missing, by the same law of size as the crowns of the Tree
    /// (<see cref="ChainTreeLaw.Pad"/>). One name in it says how much that is. In 1900 it is a small wood, in 2015 a large one, and
    /// the Tree never looks as if the economy had shrunk. One mesh, drawn by Why/ChWoodland. Main thread after <see cref="Prepare"/>.
    /// </summary>
    public sealed class ChainWoodlandLayer : GraphLayer
    {
        public override int Order => 69;

        /// <summary>The most and the fewest crowns there are, and about how many leaves one of them has.</summary>
        const int Crowns = 16, Fewest = 8;

        const float Each = 7000;

        /// <summary>
        /// How high and broad a crown is at most (as the Tree crowds the leaves of a giant), and how flat: flatter than the Tree's, so that
        /// it does not reach up into the ring.
        /// </summary>
        const float Largest = 1.3f, Flat = 1.9f;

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

        static readonly Vector3[] Tall =
        {
            new Vector3(-2.7f, 4.1f, 4.0f), new Vector3(2.7f, 3.8f, 4.5f), new Vector3(-1.4f, 5.8f, 6.0f), new Vector3(1.6f, 5.6f, 6.0f),
            new Vector3(-0.3f, 3.4f, 7.0f), new Vector3(2.9f, 6.2f, 5.5f), new Vector3(-2.9f, 6.1f, 7.0f), new Vector3(0.2f, 6.4f, 7.0f),
            new Vector3(-2.9f, 2.6f, 5.0f), new Vector3(2.8f, 2.3f, 3.6f), new Vector3(-0.9f, 4.6f, 8.0f), new Vector3(0.9f, 2.2f, 8.0f),
            new Vector3(3.2f, 4.9f, 7.5f), new Vector3(-3.2f, 5.1f, 8.0f), new Vector3(1.4f, 4.4f, 9.0f), new Vector3(-1.7f, 2.9f, 9.0f)
        };

        static readonly int AtId = Shader.PropertyToID("_WdAt"), UpId = Shader.PropertyToID("_WdUp"), BaseId = Shader.PropertyToID("_WdBase"), ShowId = Shader.PropertyToID("_WdShow");

        ChainNet net;

        // of each year: how many leaves each crown has, what part of all work is missing, and of what the drawn work is made
        float[][] leaves;
        int[] share;
        Vector3 works;

        Mesh mesh;
        Material paint;
        MeshRenderer wood;
        readonly Vector4[] at = new Vector4[Crowns], up = new Vector4[Crowns], foot = new Vector4[Crowns];
        readonly float[] from = new float[Crowns], to = new float[Crowns], shown = new float[Crowns];
        readonly Vector3[] place = new Vector3[Crowns];
        float since = Turns, dim, gone;
        int laid = -1, said = -1;
        float shape;

        LabelSystem labels;
        LabelSpec label;

        /// <summary>The name is pointed at: the line at the foot says what the wood is.</summary>
        bool Pointed => labels != null && labels.Hovered == label && !label.Hidden;

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            if (net == null) return;
            double all = net.Moments[net.Moments.Count - 1].gdp;
            leaves = new float[net.Moments.Count][];
            share = new int[net.Moments.Count];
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
            wood.enabled = false;

            labels = ctx.Labels;
            label = new LabelSpec
            {
                Text = "All other work", Fixed = true, Hidden = true, OnTop = true, Undimmed = true, Candidates = false, SizePx = 15.5f, Priority = 140,
                Color = new Color(0.66f, 0.71f, 0.80f), Align = TextAlignmentOptions.Center
            };
            labels.Replace(this, new List<LabelSpec> { label });

            for (int k = 0; k < Crowns; k++) from[k] = to[k] = shown[k] = leaves[net.Now][k];
            ChainState.Turned += Turn;
            if (FrontierMode.Words[(int)Mode.Why] is ModeWords words)
            {
                Func<string> light = words.Light;
                words.Light = () => Pointed ? "The dark wood: the trades not drawn here, leaf for leaf as large as on the Tree" : light?.Invoke();
            }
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
            float light = (1 - 0.55f * dim) * (1 - gone) * (1 - 0.6f * ChainRoot.Back);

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
                ChainTreeLaw.Pad(leaf, n, Largest, Flat, out float broad, out float tall);
                float shaped = 0.86f + 0.28f * (k * 0.618f % 1);
                broad *= shaped;
                tall /= shaped;
                Vector3 centre = eye + far * (new Vector3(spot.x, spot.y, 0) - eye);
                centre.y = Mathf.Lerp(centre.y, ground + 0.15f, drop * drop);
                place[k] = centre;
                at[k] = new Vector4(centre.x, centre.y, centre.z, broad * far);
                // the stem is as thick as the wood of the Tree would be that carries so many leaves
                up[k] = new Vector4(tall * far, leaf * 0.15f * Mathf.Sqrt(n) * far * 1.25f, stem, crown);
                // it stands where the eye sees the ground of the Tree, however far behind it is, so that one wood stands in one land
                foot[k] = new Vector4(centre.x + (k % 3 - 1) * 0.22f * broad * far, eye.y + far * (ground - 0.1f - eye.y), centre.z, spot.z);
            }

            wood.enabled = light > 0.01f;
            paint.SetVectorArray(AtId, at);
            paint.SetVectorArray(UpId, up);
            paint.SetVectorArray(BaseId, foot);
            paint.SetVector(ShowId, new Vector4(light, 0, 0, 0));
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
                labels.SetText(label, $"{all}:\n\u2248 {share[net.Now]} of 100 dollars");
                labels.MarkDirty();
            }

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

        // ---- the mesh: every crown a few cut domes on a stem that forks under them, each vertex told which crown it is of

        /// <summary>
        /// The lobes of one crown, their middles and half breadths, in a crown that reaches about 1 to every side and up: one large and
        /// one to three beside it, so that no two crowns are alike.
        /// </summary>
        static (Vector3 middle, Vector3 half)[] Lobes(int crown, Func<float> chance)
        {
            var lobes = new (Vector3, Vector3)[2 + (crown * 7 + 1) % 3];
            float side = chance() < 0.5f ? -1 : 1;
            lobes[0] = (new Vector3(side * -0.08f, 0.10f, 0), new Vector3(0.58f + 0.16f * chance(), 0.90f + 0.20f * chance(), 0.64f));
            for (int i = 1; i < lobes.Length; i++)
            {
                float at = i == 3 ? 0.25f * (chance() - 0.5f) : (i == 1 ? side : -side) * (0.48f + 0.14f * chance()), wide = 0.34f + 0.18f * chance();
                lobes[i] = (new Vector3(at, i == 3 ? 0.62f : -0.30f + 0.34f * chance(), (chance() - 0.5f) * 0.4f), new Vector3(wide, wide * (1.3f + 0.4f * chance()), wide));
            }

            return lobes;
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
                (Vector3 middle, Vector3 half)[] lobes = Lobes(crown, U);
                foreach ((Vector3 middle, Vector3 half) in lobes)
                {
                    // a dome: a point on top, three rings, flat below
                    const int Round = 8;
                    float[] high = { 0.66f, 0.12f, -0.30f }, wide = { 0.66f, 1.00f, 0.74f };
                    List<Vector3> v = new List<Vector3> { middle + new Vector3((U() - 0.5f) * 0.3f * half.x, half.y, 0) };
                    for (int r = 0; r < 3; r++)
                    {
                        for (int i = 0; i < Round; i++)
                        {
                            float a = 2 * Mathf.PI * (i + 0.5f * (r % 2) + turned + 0.3f * (U() - 0.5f)) / Round, jag = 0.88f + 0.24f * U();
                            v.Add(middle + new Vector3(half.x * wide[r] * jag * Mathf.Cos(a), half.y * (high[r] + 0.16f * (U() - 0.5f)), half.z * wide[r] * jag * Mathf.Sin(a)));
                        }
                    }

                    v.Add(middle + new Vector3(0, -0.34f * half.y, 0));
                    List<int> face = new List<int>();
                    int Ring(int r, int i) => 1 + r * Round + (i % Round + Round) % Round;
                    for (int i = 0; i < Round; i++)
                    {
                        face.AddRange(new[] { 0, Ring(0, i + 1), Ring(0, i) });
                        for (int r = 0; r < 2; r++)
                        {
                            // the lower ring of the two is turned by half a step against the upper, one way or the other
                            int shift = r % 2 == 0 ? 0 : 1;
                            face.AddRange(new[] { Ring(r, i), Ring(r, i + 1), Ring(r + 1, i + shift) });
                            face.AddRange(new[] { Ring(r, i + 1 - shift), Ring(r + 1, i + 1), Ring(r + 1, i) });
                        }

                        face.AddRange(new[] { v.Count - 1, Ring(2, i), Ring(2, i + 1) });
                    }

                    // each face looks out, and knows where the one beyond each side looks
                    int faces = face.Count / 3;
                    Vector3[] looks = new Vector3[faces];
                    Vector3 heart = middle + new Vector3(0, 0.15f * half.y, 0);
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

                // the stem: from the ground over a knee to a fork, and from there into each lobe. A vertex says which place of that way it is
                // (0 to 3), and where round the stem it stands; the shader puts it there
                void Piece(int lobe, int lower, int sides, float thin0, float thin1)
                {
                    float twist = U();
                    for (int i = 0; i < sides; i++)
                    {
                        float a = 2 * Mathf.PI * (i + twist) / sides, b = 2 * Mathf.PI * (i + 1 + twist) / sides, own = U(), tier = Tier();
                        Vector3 p = new Vector3(Mathf.Cos(a) * thin0, lower, Mathf.Sin(a) * thin0), q = new Vector3(Mathf.Cos(b) * thin0, lower, Mathf.Sin(b) * thin0);
                        Vector3 r = new Vector3(Mathf.Cos(a) * thin1, lower + 1, Mathf.Sin(a) * thin1), s = new Vector3(Mathf.Cos(b) * thin1, lower + 1, Mathf.Sin(b) * thin1);
                        Vector4 rest = new Vector4(lobes[lobe].middle.x, lobes[lobe].middle.y, lobes[lobe].middle.z, tier);
                        // only the long edges are lit, softly: where a face begins and ends along the stem
                        Corner(p, crown, 1, own, 0, rest, default, default);
                        Corner(q, crown, 1, own, 1, rest, default, default);
                        Corner(r, crown, 1, own, 2, rest, default, default);
                        Corner(q, crown, 1, own, 0, rest, default, default);
                        Corner(s, crown, 1, own, 1, rest, default, default);
                        Corner(r, crown, 1, own, 2, rest, default, default);
                    }
                }

                Piece(0, 0, 5, 1.00f, 0.80f);
                Piece(0, 1, 5, 0.80f, 0.64f);
                for (int lobe = 0; lobe < lobes.Length; lobe++) Piece(lobe, 2, 4, lobe == 0 ? 0.55f : 0.42f, 0.16f);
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
            if (mesh) Destroy(mesh);
            if (paint) Destroy(paint);
        }
    }
}
