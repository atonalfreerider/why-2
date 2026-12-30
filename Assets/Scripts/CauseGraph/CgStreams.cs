using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Frontier;

namespace Why.CauseGraph
{
    /// <summary>Names that a part of the graph writes itself: <see cref="CgNames"/> does not silence them.</summary>
    public interface ICgOwnNames
    {
    }

    /// <summary>
    /// What swarms buy, as streams that run from their fears and wants through a throat to those who sell it today, and the proposals that stand in
    /// them as gold rings. (Order S43.) Two static meshes: their corners know the numbers of their bodies, and the shaders work the places, the growth
    /// and the light out of the graph's table. So nothing is worked out here while nothing changes.
    /// </summary>
    public sealed class CgStreams : ICgPart, ICgOwnNames
    {
        /// <summary>
        /// The names of goods and proposals are written here. Set to false if <see cref="CgNames"/> writes them.
        /// </summary>
        public static bool Names = true;

        const float Unit = CgPlaces.Unit;

        /// <summary>How far behind the narrow place those who sell stand (units of the graph).</summary>
        const float SellerFar = 0.95f;

        const int Pieces = 32;

        static readonly int HeadId = Shader.PropertyToID("_CgsHead");
        static readonly Color NameOfGood = new Color(0.88f, 0.90f, 0.96f), NameOfProposal = new Color(1f, 0.80f, 0.40f);

        CgBook book;
        CgLayer graph;
        CgStandInCard card;
        MeshRenderer strands, stones;
        readonly List<int> goods = new List<int>(), proposals = new List<int>();
        readonly Dictionary<LabelSpec, int> names = new Dictionary<LabelSpec, int>();
        int group = -1, head = -1;
        int namedFor = -1, framedFor = -1;
        bool named, ours, hushed;

        public void Build(CgLayer of)
        {
            graph = of;
            book = of.Book;
            goods.Clear();
            proposals.Clear();
            names.Clear();
            (namedFor, framedFor, named, ours, card, strands, stones) = (-1, -1, false, false, null, null, null);
            group = book.GroupOf("streams");
            CgNode swarm = book.Of("swarm");
            foreach (CgNode n in book.nodes)
            {
                if (n.Kind == CgKind.Good) goods.Add(n.Index);
                else if (n.Kind == CgKind.Proposal) proposals.Add(n.Index);
            }

            if (group < 0 || swarm == null || goods.Count == 0) return;
            head = swarm.Index;
            Shader line = Shader.Find("Why/CgStream"), stone = Shader.Find("Why/CgStreamStone");
            if (line == null || stone == null)
            {
                Debug.LogError("[Why] the graph's streams: a shader is missing");
                group = -1;
                return;
            }

            foreach (int i in goods) of.Draw.Elsewhere[i] = true;
            foreach (int i in proposals) of.Draw.Elsewhere[i] = true;
            for (int k = 0; k < book.links.Length; k++)
                if (book.links[k].Kind == CgLinkKind.Stream) of.Draw.LinkElsewhere[k] = true;

            stones = Add("Stream stones", Stones(), new Material(stone));
            strands = Add("Streams", Strands(), new Material(line));
            // with the links, over the ghost of the clock
            strands.sharedMaterial.renderQueue = 3051;
            foreach (Material m in new[] { stones.sharedMaterial, strands.sharedMaterial }) m.SetFloat(HeadId, head);
            Show(false);
            if (CgProposals.Own) Hush(true);
        }

        MeshRenderer Add(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(graph.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            (r.shadowCastingMode, r.receiveShadows, r.lightProbeUsage, r.reflectionProbeUsage) =
                (ShadowCastingMode.Off, false, LightProbeUsage.Off, ReflectionProbeUsage.Off);
            return r;
        }

        /// <summary>TextMesh Pro writes a letter it has no shape for into the log, and such a letter may come out of an own file.</summary>
        void Hush(bool on)
        {
            FieldInfo quiet = typeof(TMP_Settings).GetField("m_warningsDisabled", BindingFlags.Instance | BindingFlags.NonPublic);
            TMP_Settings settings = TMP_Settings.instance;
            if (quiet == null || settings == null || on == TMP_Settings.warningsDisabled) return;
            quiet.SetValue(settings, on);
            hushed = on;
        }

        void Show(bool on)
        {
            if (strands == null) return;
            if (strands.enabled != on) strands.enabled = on;
            if (stones.enabled != on) stones.enabled = on;
        }

        // ------------------------------------------------------------------ the strands

        /// <summary>Where seller k of n stands behind its throat: along the stream, across it, in depth (units).</summary>
        static Vector3 Seller(int k, int n)
        {
            float gap = Mathf.Min(0.17f, 0.66f / Mathf.Max(1, n));
            return new Vector3(SellerFar + (k % 2) * 0.12f, (k - 0.5f * (n - 1)) * gap, (k % 3 - 1) * 0.08f);
        }

        /// <summary>
        /// All streams in one mesh, and the gold threads from the rings home. uv0: where it starts, where it goes, the whole radius of the throat,
        /// a chance. uv1: its lane in the throat, its seller along and across. uv2: 0 strand or 1 thread, a chance, how bright, seller in depth.
        /// </summary>
        Mesh Strands()
        {
            var pos = new List<Vector3>();
            var u0 = new List<Vector4>();
            var u1 = new List<Vector4>();
            var u2 = new List<Vector4>();
            var tri = new List<int>();
            float thin = PersonRoot.Phone ? 0.5f : 1;
            foreach (int g in goods)
            {
                CgNode n = book.nodes[g];
                var chance = new System.Random(g * 4111 + 5);
                float Any() => (float)chance.NextDouble();
                var from = new List<(int node, float share)>();
                float sum = 0;
                foreach (int k in n.Beside)
                {
                    CgLink l = book.links[k];
                    if (l.Kind != CgLinkKind.Stream || l.B != g || book.nodes[l.A].Kind != CgKind.Drive) continue;
                    from.Add((l.A, l.part));
                    sum += l.part;
                }

                if (from.Count == 0) continue;
                int many = Mathf.RoundToInt(Mathf.Clamp(40 + 80 * n.open, 40, 120) * thin), sellers = Mathf.Max(1, n.sellers.Length);
                for (int s = 0; s < many; s++)
                {
                    // each drive has its share of the strands
                    float at = (s + 0.5f) / many * sum, run = 0;
                    int d = from[from.Count - 1].node;
                    foreach ((int node, float share) in from)
                    {
                        run += share;
                        if (at > run) continue;
                        d = node;
                        break;
                    }

                    float turn = 2.39996f * s, wide = Mathf.Sqrt((s * 0.6180339f) % 1f);
                    Vector3 end = Seller(s % sellers, sellers);
                    Ribbon(new Vector4(d, g, n.size * Unit, Any()), new Vector4(Mathf.Cos(turn) * wide, Mathf.Sin(turn) * wide, end.x, end.y),
                        new Vector4(0, Any(), n.open, end.z));
                }
            }

            CgNode food = book.Of("person:food");
            foreach (int p in proposals)
            {
                CgProposal q = CgProposals.Of(book.nodes[p]);
                if (q == null || food == null) continue;
                float bright = Mathf.Max(0.4f, 1.15f - 0.25f * (q.rank - 1));
                // (a thread's lane says which stream it takes from)
                Ribbon(new Vector4(p, food.Index, book.nodes[p].size * Unit, (p * 0.6180339f) % 1f), new Vector4(book.Of("good:" + q.stream).Index, 0, 0, 0),
                    new Vector4(1, 0.5f, bright, 0));
            }

            var mesh = new Mesh { name = "Graph streams", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(pos);
            mesh.SetUVs(0, u0);
            mesh.SetUVs(1, u1);
            mesh.SetUVs(2, u2);
            mesh.SetTriangles(tri, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            mesh.UploadMeshData(true);
            return mesh;

            void Ribbon(Vector4 a, Vector4 b, Vector4 c)
            {
                int first = pos.Count;
                for (int s = 0; s <= Pieces; s++)
                for (int side = -1; side <= 1; side += 2)
                {
                    pos.Add(new Vector3((float)s / Pieces, side, 0));
                    u0.Add(a);
                    u1.Add(b);
                    u2.Add(c);
                }

                for (int s = 0; s < Pieces; s++)
                {
                    int v = first + 2 * s;
                    tri.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
                }
            }
        }

        // ------------------------------------------------------------------ the stones: the gorge, those who sell, the rings

        const int Wall = 0, Seller_ = 1, Ring = 2, Splinter = 3;

        sealed class Cut
        {
            public readonly List<Vector3> pos = new List<Vector3>(), normal = new List<Vector3>(), b = new List<Vector3>(), c = new List<Vector3>();
            public readonly List<Vector4> corner = new List<Vector4>(), a = new List<Vector4>(), of = new List<Vector4>(), at = new List<Vector4>(), look = new List<Vector4>();

            /// <summary>
            /// One cut stone about the points. places are in the frame of a stream (along it, across it, in depth), from the stone's own middle.
            /// lip: how near a point is to the narrow place.
            /// </summary>
            public void Stone(List<Vector3> p, Vector3 middle, int kind, Vector4 bodies, float broken, float gold, float bright, System.Random chance, float lip)
            {
                List<int> f = CgCuts.Hull(p);
                Vector3 mean = Vector3.zero;
                foreach (Vector3 v in p) mean += v / p.Count;
                var flat = new Vector3[f.Count / 3];
                var beside = new Dictionary<(int, int), int>();
                for (int t = 0; t < flat.Length; t++)
                {
                    int x = f[3 * t], y = f[3 * t + 1], z = f[3 * t + 2];
                    flat[t] = Vector3.Cross(p[y] - p[x], p[z] - p[x]).normalized;
                    if (Vector3.Dot(flat[t], p[x] - mean) < 0) flat[t] = -flat[t];
                    (beside[(x, y)], beside[(y, z)], beside[(z, x)]) = (t, t, t);
                }

                for (int t = 0; t < flat.Length; t++)
                {
                    int x = f[3 * t], y = f[3 * t + 1], z = f[3 * t + 2];
                    Vector3 ox = Beyond(y, z), oy = Beyond(z, x), oz = Beyond(x, y);
                    float own = (float)chance.NextDouble();
                    // a facet that looks into the narrow place is a wall of it
                    float wall = lip > 0 ? Mathf.Clamp01(-flat[t].y * 1.2f) * Mathf.Clamp01(1 - (middle.y + (p[x].y + p[y].y + p[z].y) / 3) / lip) : 0;
                    for (int k = 0; k < 3; k++)
                    {
                        pos.Add(p[f[3 * t + k]]);
                        normal.Add(flat[t]);
                        corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, kind));
                        a.Add(new Vector4(ox.x, ox.y, ox.z, own));
                        b.Add(oy);
                        c.Add(oz);
                        of.Add(bodies);
                        at.Add(new Vector4(middle.x, middle.y, middle.z, broken));
                        look.Add(new Vector4(gold, bright, wall, 0));
                    }
                }

                Vector3 Beyond(int from, int to) => beside.TryGetValue((to, from), out int o) ? flat[o] : Vector3.up;
            }

            public Mesh Mesh()
            {
                var mesh = new Mesh { name = "Graph stream stones", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(pos);
                mesh.SetNormals(normal);
                mesh.SetUVs(0, corner);
                mesh.SetUVs(1, a);
                mesh.SetUVs(2, b);
                mesh.SetUVs(3, c);
                mesh.SetUVs(4, of);
                mesh.SetUVs(5, at);
                mesh.SetUVs(6, look);
                var all = new int[pos.Count];
                for (int i = 0; i < all.Length; i++) all[i] = i;
                mesh.SetIndices(all, MeshTopology.Triangles, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        Mesh Stones()
        {
            var cut = new Cut();
            var p = new List<Vector3>();
            foreach (int g in goods)
            {
                CgNode n = book.nodes[g];
                var chance = new System.Random(g * 911 + 3);
                float Any() => (float)chance.NextDouble();
                float Odd() => Any() - 0.5f;
                // of the walls: the bodies they belong to, the whole radius of the throat
                var bodies = new Vector4(g, g, n.size * Unit, 0);
                float gold = Mathf.Clamp01(n.room / 0.3f), broken = Mathf.Clamp01((n.giant - 0.4f) / 0.5f);

                for (int side = -1; side <= 1; side += 2)
                {
                    bodies.w = side;
                    // the rock that makes the narrow place, its shoulders before and behind it, and one that stands at the back
                    Rock(new Vector3(0, 0, 0), 0.15f, 0.38f, 0.12f, 0);
                    Rock(new Vector3(-0.20f, 0.05f, -0.02f), 0.11f, 0.27f, 0.10f, -0.08f);
                    Rock(new Vector3(0.20f, 0.06f, 0.02f), 0.11f, 0.23f, 0.10f, 0.08f);
                    Rock(new Vector3(-0.06f, 0.12f, 0.17f), 0.16f, 0.34f, 0.07f, 0.02f);

                    // along: how long it is on each side of its middle; high: how far out it reaches; lean: how its far end stands off
                    void Rock(Vector3 middle, float along, float high, float deep, float lean)
                    {
                        // broken walls stand apart, out of place
                        middle += broken * new Vector3(0.8f * middle.x + 0.05f * Odd(), 0.03f * Any(), 0.05f * Odd());
                        float tilt = broken * 0.8f * Odd(), s = Mathf.Sin(tilt), c = Mathf.Cos(tilt), small = 1 - 0.3f * broken * Any();
                        p.Clear();
                        P(-along * 0.7f, 0, 0.35f * deep);
                        P(along * 0.7f, 0.005f, -0.35f * deep);
                        P(-along, 0.35f * high, deep);
                        P(along, 0.30f * high, deep);
                        P(-along * 0.8f, 0.4f * high, -deep);
                        P(along * 0.9f, 0.45f * high, -deep);
                        P(-along * 0.3f + lean, high, 0.2f * deep);
                        P(along * 0.6f + lean, high * 0.78f, -0.3f * deep);
                        cut.Stone(p, middle, Wall, bodies, broken, gold, 1, chance, 0.14f);

                        void P(float a, float out_, float z)
                        {
                            var v = new Vector3(a + 0.04f * Odd(), out_ * (1 + 0.25f * Odd()), z + 0.03f * Odd()) * small;
                            // turned about the depth, around the middle of the rock
                            float x = v.x, y = v.y - 0.3f * high;
                            p.Add(new Vector3(c * x - s * y, s * x + c * y + 0.3f * high, v.z));
                        }
                    }
                }

                // shards that come loose and drift off
                int loose = Mathf.RoundToInt(10 * broken * (n.giant > 0.6f ? 1 : 0.5f));
                for (int k = 0; k < loose; k++)
                {
                    bodies.w = k % 2 == 0 ? 1 : -1;
                    Lump(new Vector3(0.45f * Odd(), 0.16f + 0.22f * Any(), 0.2f * Odd()), 0.025f + 0.025f * Any(), Splinter, bodies, broken, 0);
                }

                // those who sell it today
                bodies.w = 1;
                int sellers = n.sellers.Length;
                for (int k = 0; k < sellers; k++) Lump(Seller(k, sellers), 0.07f, Seller_, bodies, 0, 0);

                void Lump(Vector3 middle, float r, int kind, Vector4 of, float k, float lip)
                {
                    p.Clear();
                    for (int i = 0; i < 9; i++)
                    {
                        float high = 1 - 2 * (i + 0.5f) / 9, round = Mathf.Sqrt(1 - high * high), t = 2.39996f * i + Any();
                        p.Add(r * new Vector3(round * Mathf.Cos(t), high, round * Mathf.Sin(t)) * (0.8f + 0.4f * Any()));
                    }

                    cut.Stone(p, middle, kind, of, k, 0, 1, chance, lip);
                }
            }

            foreach (int i in proposals)
            {
                CgProposal q = CgProposals.Of(book.nodes[i]);
                CgNode good = q == null ? null : book.Of("good:" + q.stream);
                if (good == null) continue;
                var chance = new System.Random(i * 577 + 1);
                float round = good.size + 0.17f, bright = Mathf.Max(0.45f, 1.25f - 0.3f * (q.rank - 1));
                var bodies = new Vector4(i, good.Index, book.nodes[i].size * Unit, 1);
                // a ring round the stream, leaned so that it is seen as a ring: its two ways across, and the way through it
                Vector3 u = Vector3.up, v = new Vector3(0.55f, 0, 0.84f), through = Vector3.Cross(u, v);
                const int plates = 9;
                for (int k = 0; k < plates; k++)
                {
                    float from = 2 * Mathf.PI * (k + 0.07f) / plates, to = 2 * Mathf.PI * (k + 0.93f) / plates;
                    p.Clear();
                    Vector3 middle = Around(0.5f * (from + to), round + 0.025f);
                    foreach (float a in new[] { from, to })
                    {
                        p.Add(Around(a, round) + 0.022f * through - middle);
                        p.Add(Around(a, round) - 0.022f * through - middle);
                        p.Add(Around(a, round + 0.06f) + 0.012f * through - middle);
                        p.Add(Around(a, round + 0.06f) - 0.012f * through - middle);
                    }

                    cut.Stone(p, middle, Ring, bodies, 0, 1, bright, chance, 0);
                }

                Vector3 Around(float a, float r) => r * (Mathf.Cos(a) * u + Mathf.Sin(a) * v);
            }

            return cut.Mesh();
        }

        // ------------------------------------------------------------------ every frame

        public void Tick(CgLayer of, CameraRig rig, float seconds, bool on)
        {
            if (strands == null) return;
            bool there = on && CgState.Blend > 0.5f && CgState.Open[group] > 0;
            Show(there);
            int chosen = CgState.Chosen;
            bool mine = chosen >= 0 && (book.nodes[chosen].Kind == CgKind.Good || book.nodes[chosen].Kind == CgKind.Proposal);
            Frame(rig, mine ? chosen : -1);
            if (CgStandInCard.On) Card(mine && CgState.Blend > 0.75f ? chosen : -1);
            if (Names) Name(there && CgState.Open[group] > 0.9f && CgState.Blend > 0.9f);
        }

        void Card(int node)
        {
            if (card == null)
            {
                if (node < 0) return;
                card = new CgStandInCard(graph.transform);
                card.Cross(() => CgState.Choose(-1));
            }

            card.Show(book, node);
        }

        /// <summary>A good or a proposal that is chosen is looked at from near: its drives, its throat and those who sell, clear of the card.</summary>
        void Frame(CameraRig rig, int node)
        {
            if (CgState.Blend < 0.99f || CgState.Held)
            {
                // the layer leads the camera between the stops
                if (CgState.Want < 1) (framedFor, ours) = (-1, false);
                return;
            }

            int want = node < 0 ? -1 : node * 2 + (ScreenLayout.IsPortrait ? 1 : 0);
            if (want == framedFor) return;
            framedFor = want;
            if (node < 0)
            {
                if (ours) rig.FlyTo(CgLayer.Pose(1), 1.3f);
                ours = false;
                return;
            }

            ours = true;
            CgNode n = book.nodes[node];
            CgNode good = n.Kind == CgKind.Good ? n : book.Of("good:" + CgProposals.Of(n)?.stream);
            if (good == null) return;
            Vector3 g = CgPlaces.InGraph(good.Index), h = CgPlaces.InGraph(head);
            Vector3 way = new Vector3(g.x - h.x, g.y - h.y, 0).normalized;
            var box = new Bounds(g, Vector3.one * 1.1f);
            box.Encapsulate(g + way * (SellerFar + 0.2f) * Unit);
            foreach (int k in good.Beside)
            {
                CgLink l = book.links[k];
                if (l.B == good.Index && book.nodes[l.A].Kind == CgKind.Drive && l.part >= 0.15f) box.Encapsulate(CgPlaces.InGraph(l.A));
            }

            Vector4 wide = CgLayer.Room, tall = CgLayer.RoomTall;
            float side = Mathf.Min(0.45f, (CgStandInCard.Wide + 40) / UiFactory.CanvasSize.x);
            CgLayer.Room = new Vector4(wide.x, side, wide.z, wide.w);
            CgLayer.RoomTall = new Vector4(tall.x, tall.y, CgStandInCard.TallShare + 0.03f, tall.w);
            CameraPose pose = CgLayer.Fit(box, 0, 7);
            (CgLayer.Room, CgLayer.RoomTall) = (wide, tall);
            rig.FlyTo(pose, 1.3f);
        }

        /// <summary>The names at the throats and at the best rings. Made anew only when what is looked at changes; moved while the bodies move.</summary>
        void Name(bool on)
        {
            LabelSystem labels = graph.Root.Labels;
            if (!on)
            {
                if (named) labels.Clear(this);
                named = false;
                return;
            }

            if (!named || namedFor != CgState.Version)
            {
                (named, namedFor) = (true, CgState.Version);
                names.Clear();
                // a good is named at the far end of its stream, so that its narrow place stays clear
                foreach (int i in goods) Label(i, NameOfGood, 20);
                foreach (int i in proposals)
                {
                    CgProposal q = CgProposals.Of(book.nodes[i]);
                    if (q != null && (q.rank <= 3 || i == CgState.Hot || i == CgState.Chosen)) Label(i, NameOfProposal, i == CgState.Hot || i == CgState.Chosen ? 40 : 30);
                }

                labels.Replace(this, names.Keys);
            }
            else if (CgPlaces.Moved)
            {
                // what has fallen with what it stood on takes its name along
                foreach (KeyValuePair<LabelSpec, int> l in names) l.Key.Hidden = CgPlaces.Fallen[GoodOf(l.Value)] > 0.5f;
                foreach (KeyValuePair<LabelSpec, int> l in names) l.Key.Data = Where(l.Value);
                labels.MarkDirty();
            }

            void Label(int node, Color colour, float priority)
            {
                CgNode n = book.nodes[node];
                bool gold = n.Kind == CgKind.Proposal;
                float shows = Mathf.Lerp(0.25f, 1, Mathf.InverseLerp(0.16f, 1, Dimmed(node)));
                var s = new LabelSpec
                {
                    Text = n.name.Replace("<", "‹"), Fixed = true, Data = Where(node), SizePx = 14, Priority = priority,
                    Align = gold || Way(node).x > 0.45f ? TextAlignmentOptions.Left : TextAlignmentOptions.Center,
                    Color = new Color(colour.r, colour.g, colour.b, shows), OnTop = true,
                    Fallbacks = gold ? new[] { new Vector2(0, -20), new Vector2(0, 20), new Vector2(0, -40), new Vector2(-230, 0) }
                        : new[] { new Vector2(0, -16), new Vector2(0, 16), new Vector2(70, 0), new Vector2(-70, 0), new Vector2(0, -34), new Vector2(0, 34) },
                    Plate = new Color(0.01f, 0.011f, 0.016f, 0.62f * shows)
                };
                names[s] = node;
            }
        }

        /// <summary>How much of a body will show once the light has settled: its own light goes there softly.</summary>
        float Dimmed(int node)
        {
            int chosen = CgState.Chosen, hot = CgState.Hot;
            if (chosen < 0) chosen = hot;
            if (chosen < 0 || chosen == node || hot == node) return 1;
            foreach (int k in book.nodes[chosen].Beside)
            {
                CgLink l = book.links[k];
                if (l.A == node || l.B == node) return 1;
            }

            return 0.16f;
        }

        /// <summary>The good of a good or of a proposal.</summary>
        int GoodOf(int node)
        {
            CgProposal q = CgProposals.Of(book.nodes[node]);
            return q == null ? node : book.Of("good:" + q.stream).Index;
        }

        /// <summary>The way the stream of a good runs, in the picture.</summary>
        Vector3 Way(int node)
        {
            Vector3 d = CgPlaces.At[node] - CgPlaces.At[head];
            return new Vector3(d.x, d.y, 0).normalized;
        }

        /// <summary>A good's name where its stream ends, a proposal's beside its ring.</summary>
        Vector3 Where(int node)
        {
            CgNode n = book.nodes[node];
            CgProposal q = CgProposals.Of(n);
            CgNode good = q == null ? null : book.Of("good:" + q.stream);
            return CgPlaces.At[node] + (good != null ? new Vector3(good.size + 0.30f, 0, 0) : Way(node) * (SellerFar + 0.28f)) * Unit;
        }

        public void Drop()
        {
            if (hushed) Hush(false);
            card?.Drop();
            card = null;
            if (graph != null && graph.Root != null && graph.Root.Labels != null) graph.Root.Labels.Clear(this);
            foreach (MeshRenderer r in new[] { strands, stones })
            {
                if (r == null) continue;
                UnityEngine.Object.Destroy(r.sharedMaterial);
                UnityEngine.Object.Destroy(r.GetComponent<MeshFilter>().sharedMesh);
                UnityEngine.Object.Destroy(r.gameObject);
            }
        }
    }
}
