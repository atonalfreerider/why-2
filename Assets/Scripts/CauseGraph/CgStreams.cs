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
    public sealed class CgStreams : ICgPart, ICgOwnNames, ICgView, ICgHits
    {
        /// <summary>
        /// The names of goods and proposals are written here. Set to false if <see cref="CgNames"/> writes them.
        /// </summary>
        public static bool Names = true;

        const float Unit = CgPlaces.Unit;

        /// <summary>How far behind the narrow place those who sell stand (units of the graph).</summary>
        const float SellerFar = 0.95f;

        const int Pieces = 32;

        /// <summary>How many throats are named while nothing is looked at.</summary>
        const int NamedThroats = 8;

        /// <summary>How far outside the narrow place a ring lies (units of the graph).</summary>
        const float RingOut = 0.17f;

        static readonly int HeadId = Shader.PropertyToID("_CgsHead");
        static readonly Color NameOfGood = new Color(0.88f, 0.90f, 0.96f), NameOfProposal = new Color(1f, 0.80f, 0.40f);

        CgBook book;
        CgLayer graph;
        CgStandInCard card;
        MeshRenderer strands, stones;
        readonly List<int> goods = new List<int>(), proposals = new List<int>();
        readonly Dictionary<LabelSpec, int> names = new Dictionary<LabelSpec, int>();
        /// <summary>The throats with most room and need, and the best ring: named while nothing is looked at.</summary>
        readonly HashSet<int> foremost = new HashSet<int>();
        int group = -1, head = -1;
        int namedFor = -1;
        bool named, hushed;

        public void Build(CgLayer of)
        {
            graph = of;
            book = of.Book;
            goods.Clear();
            proposals.Clear();
            names.Clear();
            (namedFor, named, card, strands, stones) = (-1, false, null, null, null);
            foremost.Clear();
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

            var roomy = new List<int>(goods);
            roomy.Sort((a, b) => Worth(book.nodes[b]).CompareTo(Worth(book.nodes[a])));
            for (int i = 0; i < roomy.Count && i < NamedThroats; i++) foremost.Add(roomy[i]);
            if (proposals.Count > 0)
            {
                int best = proposals[0];
                foreach (int i in proposals)
                    if (CgProposals.Of(book.nodes[i])?.rank < CgProposals.Of(book.nodes[best])?.rank) best = i;
                foremost.Add(best);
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
            var before = new Dictionary<string, int>();
            foreach (int p in proposals)
            {
                CgProposal q = CgProposals.Of(book.nodes[p]);
                if (q == null || food == null) continue;
                float bright = Mathf.Max(0.4f, 1.15f - 0.25f * (q.rank - 1));
                before.TryGetValue(q.stream, out int place);
                before[q.stream] = place + 1;
                // (a thread's lane says which stream it takes from)
                Ribbon(new Vector4(p, food.Index, book.nodes[p].size * Unit, (p * 0.6180339f) % 1f), new Vector4(book.Of("good:" + q.stream).Index, 0, 0, 0),
                    new Vector4(1, 0.5f, bright, place));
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

            var behind = new Dictionary<string, int>();
            foreach (int i in proposals)
            {
                CgProposal q = CgProposals.Of(book.nodes[i]);
                CgNode good = q == null ? null : book.Of("good:" + q.stream);
                if (good == null) continue;
                behind.TryGetValue(q.stream, out int place);
                behind[q.stream] = place + 1;
                float thick = Mathf.Max(0.4f, 1 - 0.15f * place);
                var chance = new System.Random(i * 577 + 1);
                float round = good.size + RingOut, bright = Mathf.Max(0.45f, 1.25f - 0.3f * (q.rank - 1));
                var bodies = new Vector4(i, good.Index, book.nodes[i].size * Unit, 1);
                // a ring round the stream, leaned so that it is seen as a ring: its two ways across, and the way through it
                Vector3 u = Vector3.up, v = new Vector3(0.55f, 0, 0.84f), through = Vector3.Cross(u, v);
                const int plates = 9;
                for (int k = 0; k < plates; k++)
                {
                    float from = 2 * Mathf.PI * (k + 0.07f) / plates, to = 2 * Mathf.PI * (k + 0.93f) / plates;
                    p.Clear();
                    Vector3 middle = Around(0.5f * (from + to), round + 0.025f * thick);
                    foreach (float a in new[] { from, to })
                    {
                        p.Add(Around(a, round) + 0.022f * thick * through - middle);
                        p.Add(Around(a, round) - 0.022f * thick * through - middle);
                        p.Add(Around(a, round + 0.06f * thick) + 0.012f * thick * through - middle);
                        p.Add(Around(a, round + 0.06f * thick) - 0.012f * thick * through - middle);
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
            bool mine = chosen >= 0 && book.nodes[chosen].Kind >= CgKind.Good;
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

        // ------------------------------------------------------------------ from where it is looked at

        /// <summary>Where a body will rest with the groups as they are asked for: the camera must not aim at places that are still moving.</summary>
        Vector3 Stand(int i)
        {
            CgNode n = book.nodes[i];
            int g = n.Group >= 0 ? n.Group : book.GroupOf(n.level);
            bool open = n.wideOpen != null && g >= 0 && CgState.Asked[g], tall = CgPlaces.Shape == "tall";
            float[] wide = open ? n.wideOpen : n.wide, narrow = open ? n.tallOpen : n.tall;
            return CgPlaces.World(tall && narrow != null ? narrow : wide);
        }

        static Vector3 Out(Vector3 from, Vector3 to) => new Vector3(to.x - from.x, to.y - from.y, 0).normalized;

        /// <summary>
        /// A chosen good or proposal is looked at from near: its drives, its throat and those who sell, clear of the card. With the streams open, nothing
        /// else chosen and no head but the swarm's, the swarm and its fan fill the picture and the lower graph runs out of it.
        /// </summary>
        public bool Look(out CameraPose pose)
        {
            pose = default;
            if (strands == null || !CgState.Asked[group]) return false;
            int chosen = CgState.Chosen;
            if (chosen >= 0 && book.nodes[chosen].Kind >= CgKind.Good)
            {
                CgNode good = book.nodes[GoodOf(chosen)];
                Vector3 g = Stand(good.Index);
                var box = new Bounds(g, Vector3.one * 1.1f);
                box.Encapsulate(g + Out(Stand(head), g) * (SellerFar + 0.2f) * Unit);
                foreach (int k in good.Beside)
                {
                    CgLink l = book.links[k];
                    if (l.B == good.Index && book.nodes[l.A].Kind == CgKind.Drive && l.part >= 0.15f) box.Encapsulate(Stand(l.A));
                }

                Vector4 wide = CgLayer.Room, tall = CgLayer.RoomTall;
                if (CgStandInCard.On)
                {
                    float side = Mathf.Min(0.45f, (CgStandInCard.Wide + 40) / UiFactory.CanvasSize.x);
                    CgLayer.Room = new Vector4(wide.x, side, wide.z, wide.w);
                    CgLayer.RoomTall = new Vector4(tall.x, tall.y, CgStandInCard.TallShare + 0.03f, tall.w);
                }

                pose = CgLayer.Fit(box, 0, 7);
                (CgLayer.Room, CgLayer.RoomTall) = (wide, tall);
                return true;
            }

            // a chosen law or cause lights its way down the whole graph
            if (chosen >= 0) return false;
            int swarm = book.GroupOf("swarm");
            for (int k = 0; k < book.groups.Length; k++)
                if (k != group && k != swarm && CgState.Asked[k]) return false;
            Vector3 at = Stand(head);
            var fan = new Bounds(at, Vector3.one * book.nodes[head].size * 2 * Unit);
            foreach (int i in goods)
            {
                Vector3 g = Stand(i);
                fan.Encapsulate(g);
                fan.Encapsulate(g + Out(at, g) * (SellerFar + 0.2f) * Unit);
            }

            if (swarm >= 0 && CgState.Asked[swarm])
                foreach (CgNode n in book.nodes)
                    if (n.Kind == CgKind.Drive && n.level == "swarm") fan.Encapsulate(Stand(n.Index));
            pose = CgLayer.Fit(fan, 0, 7);
            return true;
        }

        // ------------------------------------------------------------------ what the pointer hits

        /// <summary>One sees the gold ring, the rocks, the sellers and the names, so these are what can be pointed at. Rings before goods.</summary>
        public int Under(CameraRig rig, Vector2 at)
        {
            if (strands == null || !strands.enabled || CgState.Blend < 0.9f) return -1;
            LabelSpec over = graph.Root.Labels.Hovered;
            if (over != null && names.TryGetValue(over, out int said)) return said;
            var map = new ScreenMap(rig.Cam);
            float best = float.MaxValue;
            int found = -1;
            foreach (int i in proposals)
            {
                // what has stepped back is not drawn, so it is not hit
                if (CgPlaces.Radius[i] <= 0.001f || graph.Draw.Dim(i) < 0.3f) continue;
                CgNode good = book.nodes[GoodOf(i)];
                Vector3 along = Way(good.Index), across = new Vector3(-along.y, along.x, 0), lean = along * 0.55f + Vector3.forward * 0.84f;
                float round = (good.size + RingOut + 0.03f) * Unit;
                float band = Mathf.Max(9 * LabelSystem.UiScale, 0.05f * Unit * rig.PixelsPerUnit(CgPlaces.At[i]));
                Vector3 last = map.Point(CgPlaces.At[i] + across * round);
                for (int k = 1; k <= 24; k++)
                {
                    float a = 2 * Mathf.PI * k / 24;
                    Vector3 next = map.Point(CgPlaces.At[i] + (across * Mathf.Cos(a) + lean * Mathf.Sin(a)) * round);
                    float off = last.z > 0 && next.z > 0 ? From(at, last, next) : float.MaxValue;
                    last = next;
                    if (off > band || off >= best) continue;
                    (best, found) = (off, i);
                }
            }

            if (found >= 0) return found;
            foreach (int i in goods)
            {
                if (CgPlaces.Radius[i] <= 0.001f || graph.Draw.Dim(i) < 0.3f) continue;
                CgNode n = book.nodes[i];
                Near(i, CgPlaces.At[i], (n.size + 0.34f) * Unit);
                Vector3 along = Way(i), across = new Vector3(-along.y, along.x, 0);
                for (int k = 0; k < n.sellers.Length; k++)
                {
                    Vector3 s = Seller(k, n.sellers.Length);
                    Near(i, CgPlaces.At[i] + (along * s.x + across * s.y + Vector3.forward * s.z) * Unit, 0.09f * Unit);
                }
            }

            return found;

            // (of discs that hold the point, the one whose middle it is nearest to, as a share of its size)
            void Near(int i, Vector3 middle, float reach)
            {
                Vector3 p = map.Point(middle);
                if (p.z <= 0) return;
                float off = ((Vector2)p - at).magnitude / Mathf.Max(7 * LabelSystem.UiScale, reach * rig.PixelsPerUnit(middle));
                if (off > 1 || off >= best) return;
                (best, found) = (off, i);
            }
        }

        static float From(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude));
            return (p - a - d * t).magnitude;
        }

        // ------------------------------------------------------------------ the names

        static float Worth(CgNode good) => good.room + 0.25f * good.open;

        /// <summary>
        /// Whether a good or a proposal is named now. At rest: the throats with most room and need and the best ring. While a stream is looked at:
        /// its good and its proposals alone, so that no other name lies on it. Always: what is pointed at.
        /// </summary>
        bool Said(int node)
        {
            int chosen = CgState.Chosen;
            if (node == CgState.Hot || node == chosen) return true;
            if (chosen < 0) return foremost.Contains(node);
            if (book.nodes[chosen].Kind >= CgKind.Good)
            {
                if (GoodOf(node) != GoodOf(chosen)) return false;
                CgProposal q = CgProposals.Of(book.nodes[node]);
                return q == null || q.rank <= 3;
            }

            foreach (int k in book.nodes[chosen].Beside)
            {
                CgLink l = book.links[k];
                if (l.A == node || l.B == node) return true;
            }

            foreach (int k in book.nodes[chosen].Above)
                if (book.links[k].B == node) return true;
            return false;
        }

        /// <summary>The names at the throats and at the rings. Made anew only when what is looked at changes; moved while the bodies move.</summary>
        void Name(bool on)
        {
            LabelSystem labels = graph.Root.Labels;
            if (!on)
            {
                if (named) labels.Clear(this);
                named = false;
                names.Clear();
                return;
            }

            if (!named || namedFor != CgState.Version)
            {
                (named, namedFor) = (true, CgState.Version);
                names.Clear();
                foreach (int i in goods)
                    if (Said(i)) Label(i, NameOfGood, i == CgState.Hot || i == CgState.Chosen ? 40 : 30 + Worth(book.nodes[i]));
                foreach (int i in proposals)
                    if (Said(i)) Label(i, NameOfProposal, i == CgState.Hot || i == CgState.Chosen ? 40 : 29);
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
                bool ring = n.Kind == CgKind.Proposal;
                // a name stands on one side of what it names, and gives way only further out on that side
                Vector2 way = ring ? Aside(node) : (Vector2)Way(node);
                bool level = Mathf.Abs(way.x) > 0.45f;
                var s = new LabelSpec
                {
                    Text = n.name.Replace("<", "‹"), Fixed = true, Data = Where(node), SizePx = 14, Priority = priority,
                    Align = !level ? TextAlignmentOptions.Center : way.x > 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right,
                    Color = colour, OnTop = true,
                    Fallbacks = !level ? new[] { way * 18, way * 36, way * 54 }
                        : ring ? new[] { way * 26, way * 26 + new Vector2(0, -18), way * 26 + new Vector2(0, 18), way * 60 }
                        // where the card or the edge takes all room further out: back under or over those who sell
                        : new[] { way * 26, way * 60, new Vector2(-way.x * 90, -124), new Vector2(-way.x * 90, 124) },
                    Plate = new Color(0.01f, 0.011f, 0.016f, 0.62f)
                };
                names[s] = node;
            }
        }

        /// <summary>The good of a good or of a proposal.</summary>
        int GoodOf(int node)
        {
            CgProposal q = CgProposals.Of(book.nodes[node]);
            return q == null ? node : book.Of("good:" + q.stream).Index;
        }

        /// <summary>The way the stream of a good runs, in the picture.</summary>
        Vector3 Way(int node) => Out(CgPlaces.At[head], CgPlaces.At[node]);

        /// <summary>Across the stream of a ring: over a stream that runs sideways, to the right of one that runs up or down.</summary>
        Vector2 Aside(int node)
        {
            Vector3 along = Way(GoodOf(node));
            var across = new Vector2(-along.y, along.x);
            bool sideways = Mathf.Abs(along.x) > Mathf.Abs(along.y);
            return (sideways ? across.y : across.x) < 0 ? -across : across;
        }

        /// <summary>A good's name where its stream ends, a proposal's beyond the edge of its ring.</summary>
        Vector3 Where(int node)
        {
            if (book.nodes[node].Kind != CgKind.Proposal) return CgPlaces.At[node] + Way(node) * (SellerFar + 0.26f) * Unit;
            return CgPlaces.At[node] + (Vector3)Aside(node) * (book.nodes[GoodOf(node)].size + RingOut + 0.11f) * Unit;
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
