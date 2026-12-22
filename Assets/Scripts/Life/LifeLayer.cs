using System;
using System.Collections.Generic;
using System.Diagnostics;
using Newtonsoft.Json;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Life
{
    /// <summary>
    /// GREEN layer: the tree of life (TimeTree of Life 2009, 1610 families, root 4.2 Ga). Time runs along the clock. Children are
    /// ordered by food chain (top predators inside) with our own lineage (-> Hominidae) always first, so the inner track is the
    /// path that leads to us, and the brightest.
    ///
    /// Layout: a lineage is a chain of first children from a split down to a leaf. Each leaves its parent's line with zero weight
    /// and gains weight gradually; its radius is the log of the summed weight of the living lineages inside it, so the tree widens
    /// only as lineages multiply. Life dissolves before the straight human branch at 3 o'clock, except our own lineage, which stays
    /// lit until Homo sapiens rises into the human layer (300,000 years ago).
    ///
    /// The mass extinctions narrow the tree (<see cref="MassExtinctions"/>): the TimeTree holds only families that survive today, so
    /// the share of species each extinction removed scales the living weight inside the log. The branches that ended for good
    /// (<see cref="LostBranches"/>) stand among the others while they live and leave them their room.
    ///
    /// What is drawn is thinned to what can be read: a strand is as thick as the families that descend from it, and it shows only
    /// where it stands clear of the greater ones beside it (<see cref="LineageRooms"/>, Why/Strand), so a mass extinction leaves a
    /// few strands lit and they fan out again, and going closer opens finer ones.
    ///
    /// Everything is computed on a worker thread and uploaded as two meshes.
    /// </summary>
    public sealed class LifeLayer : GraphLayer
    {
        public const string TreePath = "TimetreeOfLife2009";
        public const string TraitsPath = "Data/life_traits";
        public const string CladesPath = "Data/life_clades";
        public const string DomesticationPath = "Data/domestication";

        /// <summary>Radial extent of the fully grown root system (world units at rhoScale 1).</summary>
        public const float TotalWidth = 3.6f;

        /// <summary>
        /// Highlight ids of the outline along the tree's outer edge, from the free top of the life range (GraphIds.LifeBase,
        /// 10 000 .. 19 999; the tree's nodes take LifeBase + preorder, 10 000 .. 13 103 for the 3104 nodes of the TimeTree
        /// of 2009): 19 000 for the outline outside the mass extinctions, 19 001 + k for the dip and rebound of the k-th
        /// extinction (oldest first, the order of <see cref="MassExtinctions"/>). Each extinction's lifeevent anchor carries
        /// its id, with those of the dips nested in its window, so highlighting the event lights its dip.
        /// </summary>
        public const int OutlineId = GraphIds.LifeBase + 9_000;

        public const int DipIdBase = OutlineId + 1;

        /// <summary>The distance from our lineage over which strands lose half their light.</summary>
        const float OuterFade = 2.4f;

        /// <summary>How much more space a lineage claims as it ages (1 + RootGrowth * age^2).</summary>
        const float RootGrowth = 40f;

        /// <summary>Each kind of line as drawn: ours, the others (thicker by each doubling of the families it leads to), the outline.</summary>
        const float OursPx = 4.2f, OursIntensity = 2.6f, StrandPx = 1.05f, StrandPxPerDoubling = 0.5f, OutlinePx = 1.7f, OutlineAlpha = 0.8f;

        /// <summary>A strand is drawn where it stands this many pixels clear of the greater ones, and a lost branch's strands.</summary>
        const float RoomPx = 8.5f;

        /// <summary>The room written into a strand's vertices goes up to this (radial units).</summary>
        const float RoomMax = 0.6f;

        /// <summary>The share of its first arc over which a lineage leaves its parent's line.</summary>
        const float LeaveShare = 0.3f;

        /// <summary>Life's green as light on the dark (linear); of a branch that ended; of its last glow. The ground hides the red behind.</summary>
        static readonly Color LivingGreen = new Color(0.024f, 0.47f, 0.07f), LostGreen = new Color(0.17f, 0.70f, 0.055f),
            LastGlow = new Color(1f, 0.27f, 0.05f), GroundGreen = new Color(0.0016f, 0.0085f, 0.0034f);

        const float GridStep = 0.001f;
        internal const string Us = "Hominidae";
        const double SapiensYearsAgo = 300_000;

        public override int Order => 10;
        public override IEnumerable<string> RequiredTexts =>
            new[] { TreePath, TraitsPath, CladesPath, DomesticationPath, LostBranches.DataPath };

        public PhyloTree Tree { get; private set; }
        public int LineagePathLength { get; private set; }

        /// <summary>Trophic level, role and common name of every leaf (life_traits.json), read-only after Prepare.</summary>
        public IReadOnlyDictionary<string, Trait> Traits { get; private set; }

        /// <summary>
        /// The mass extinctions the tree narrows at (life_clades.json events with a loss): B(u), immutable after Prepare and
        /// safe to read from other layers' worker threads.
        /// </summary>
        public MassExtinctions Extinctions { get; private set; } = MassExtinctions.None;

        /// <summary>The branches of life that ended, standing among the living ones. Read-only after Prepare.</summary>
        public LostBranches Lost { get; private set; } = LostBranches.None;

        /// <summary>A strand that ends: where, how much room it had, and what ended it (<see cref="EmbersLayer"/> lights them).</summary>
        public readonly struct End
        {
            public readonly float U, Rho, Id;
            public readonly int Extinction;
            public readonly bool Lost;

            public End(float u, float rho, float id, int extinction, bool lost)
            {
                U = u;
                Rho = rho;
                Id = id;
                Extinction = extinction;
                Lost = lost;
            }
        }

        public IReadOnlyList<End> Ends => ends;

        readonly List<End> ends = new List<End>();
        readonly LifeNames names = new LifeNames();
        LineMeshBuilder lines;
        SurfaceMeshBuilder ground;

        // lineage layout
        int lineageCount;
        int[] nodeLineage;          // node -> lineage
        int[] lineageStart;         // lineage -> its oldest node
        int[] lineageParent;        // lineage -> the one it left (-1: ours)
        float[] nodeU;              // node -> arc where it splits (0: a leaf)
        float[] lineageBirthU;      // lineage -> arc where it branches off
        float[] lineageRamp;        // lineage -> arc over which it gains full weight
        float gridTop, gridBottom, growthSpan, prefixTotal = 1f, logK = 1f, logNorm = 1f;
        int gridCount;
        float[] prefix;             // [grid * lineageCount + lineage] = summed weight inside the lineage
        float[] totals;             // [grid] = summed weight of every lineage (the tree's outer edge)

        /// <summary>One leaf of life_traits.json: trophic level t (1 producers .. 5), ecological role, common name.</summary>
        public sealed class Trait
        {
            [JsonProperty("t")] public float T = 2f;
            [JsonProperty("role")] public string Role;
            [JsonProperty("common")] public string Common;
        }

        internal sealed class CladeDto
        {
            public string id;
            public string name;
            public string[] mrca;
            public int tier = 2;
            public string blurb;
        }

        internal sealed class EventDto
        {
            public string id;
            public string name;
            public double mya;
            public int tier = 2;
            public string blurb;

            // a mass extinction: the share of species lost and in what measure, the years until the named measure had
            // recovered, and the fact ids (Docs/research/life) both numbers come from
            public double? loss;
            public string lossMeasure;
            public double? recoveryMyr;
            public string recoveryMeasure;
            public string[] facts;
        }

        internal sealed class CladeFile
        {
            public List<CladeDto> clades = new List<CladeDto>();
            public List<EventDto> events = new List<EventDto>();
        }

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            string newick = ctx.Text(TreePath);
            if (string.IsNullOrEmpty(newick)) return;
            PhyloTree tree = PhyloTree.ParseNewick(newick);
            Tree = tree;
            int n = tree.Count;

            Dictionary<string, Trait> traits = ParseOr(ctx.Text(TraitsPath), new Dictionary<string, Trait>());
            Traits = traits;
            CladeFile cladeFile = ParseOr(ctx.Text(CladesPath), new CladeFile());
            Dictionary<string, double> domesticated = DomesticatedFamilies(ctx.Text(DomesticationPath));
            List<string> problems = new List<string>();
            MassExtinctions extinctions = new MassExtinctions(ExtinctionsOf(cladeFile), problems);
            Extinctions = extinctions;

            // --- ordering: our lineage first, then by food-chain position (top predators inside) ---
            int us = tree.FindLeaf(Us);
            bool[] onPath = new bool[n];
            for (int x = us; x >= 0; x = tree.Parent[x]) onPath[x] = true;

            float[] maxT = new float[n], sumT = new float[n];
            int[] leaves = new int[n];
            for (int i = n - 1; i >= 0; i--) // children always have larger indices than parents
            {
                if (tree.IsLeaf(i))
                {
                    float t = traits.TryGetValue(tree.Label[i] ?? "", out Trait tr) ? tr.T : 2f;
                    maxT[i] = sumT[i] = t;
                    leaves[i] = 1;
                }
                else
                {
                    foreach (int c in tree.Children[i])
                    {
                        maxT[i] = Math.Max(maxT[i], maxT[c]);
                        sumT[i] += sumT[c];
                        leaves[i] += leaves[c];
                    }
                }
            }

            for (int i = 0; i < n; i++)
            {
                List<int> ch = tree.Children[i];
                if (ch.Count < 2) continue;
                ch.Sort((a, b) =>
                {
                    if (onPath[a] != onPath[b]) return onPath[a] ? -1 : 1;
                    float ka = 0.6f * maxT[a] + 0.4f * sumT[a] / leaves[a];
                    float kb = 0.6f * maxT[b] + 0.4f * sumT[b] / leaves[b];
                    return kb.CompareTo(ka);
                });
            }

            // --- preorder numbering (highlight ids) and lineages (first-child chains) ---
            int[] pre = new int[n];
            int[] size = new int[n];
            List<int> order = new List<int>(n);
            Stack<int> stack = new Stack<int>();
            stack.Push(0);
            while (stack.Count > 0)
            {
                int x = stack.Pop();
                pre[x] = order.Count;
                order.Add(x);
                List<int> ch = tree.Children[x];
                for (int k = ch.Count - 1; k >= 0; k--) stack.Push(ch[k]);
            }

            for (int k = order.Count - 1; k >= 0; k--)
            {
                int x = order[k];
                size[x] = 1;
                foreach (int c in tree.Children[x]) size[x] += size[c];
            }

            float uHandoff = GraphWarp.BasePath.HandoffArc;
            float uRoot = DeepTime.Arc(tree.RootAgeMya * 1e6);
            nodeU = new float[n];
            for (int i = 0; i < n; i++) nodeU[i] = tree.IsLeaf(i) ? 0f : DeepTime.Arc(tree.AgeMya[i] * 1e6);
            nodeLineage = new int[n];
            List<int> starts = new List<int>(), parents = new List<int>();
            List<float> births = new List<float>();
            foreach (int x in order) // preorder: lineages are numbered in inner-to-outer order
            {
                int p = tree.Parent[x];
                if (p < 0 || tree.Children[p][0] != x)
                {
                    nodeLineage[x] = starts.Count;
                    starts.Add(x);
                    parents.Add(p < 0 ? -1 : nodeLineage[p]);
                    births.Add(p < 0 ? uRoot : nodeU[p]);
                }
                else
                {
                    nodeLineage[x] = nodeLineage[p];
                }
            }

            lineageCount = starts.Count;
            lineageStart = starts.ToArray();
            lineageParent = parents.ToArray();
            lineageBirthU = births.ToArray();
            lineageRamp = new float[lineageCount];
            for (int l = 0; l < lineageCount; l++)
            {
                lineageRamp[l] = l == 0 ? 0f : Mathf.Clamp(0.45f * (lineageBirthU[l] - uHandoff), 0.004f, 0.05f);
            }

            // --- summed inner weight of every lineage on a fine arc grid ---
            gridTop = uRoot;
            gridBottom = uHandoff;
            growthSpan = Mathf.Max(uRoot - uHandoff, 1e-3f);
            gridCount = Mathf.CeilToInt((gridTop - gridBottom) / GridStep) + 1;
            prefix = new float[gridCount * lineageCount];
            totals = new float[gridCount];
            float total = 0;
            for (int g = 0; g < gridCount; g++)
            {
                float u = GridU(g);
                float sum = 0;
                int row = g * lineageCount;
                for (int l = 0; l < lineageCount; l++)
                {
                    prefix[row + l] = sum;
                    sum += Weight(l, u);
                }

                totals[g] = sum;
                total = Mathf.Max(total, sum);
            }

            // map summed weight to radius logarithmically: early, deep structure and the lineages nearest
            // us get room, the crowded outer bundles of recent families are compressed
            prefixTotal = Mathf.Max(total, 1f);
            logK = prefixTotal * 0.004f;
            logNorm = TotalWidth / Mathf.Log(1f + prefixTotal / logK);

            LineagePathLength = 0;
            for (int x = us; x >= 0; x = tree.Parent[x]) LineagePathLength++;

            Lost = new LostBranches(ctx.Text(LostBranches.DataPath), extinctions,
                (clade, u) => names.PlaceBeside(clade, tree, cladeFile, nodeLineage, lineageBirthU, u));

            // --- geometry ---
            float[] rooms = LineageRooms.Measure(lineageCount, lineageBirthU, PrefixAt, TotalAt, w => Radius(w, 1f), out int[] greatestFirst);
            lines = new LineMeshBuilder(130_000);
            AddStrands(tree, leaves, pre, domesticated, rooms, greatestFirst);
            AddLostStrands();
            AddOutline();
            AddGround();

            // --- anchors and labels ---
            names.Register(ctx, this, cladeFile, pre, size, onPath, nodeLineage);

            // --- self-checks of the collapse: an error fails the smoke test ---
            extinctions.Verify(gridTop, gridBottom, problems);
            for (int k = 0; k < extinctions.Count; k++)
            {
                MassExtinctions.Extinction e = extinctions[k];
                float before = OuterRho(e.UTop, extinctions.B(e.UTop)), after = OuterRho(e.UEvent, extinctions.B(e.UEvent));
                if (!(after < before))
                {
                    problems.Add($"'{e.Id}': the tree's outer edge right after the extinction ({after:0.000}) is not narrower " +
                                 $"than just before it ({before:0.000})");
                }
            }

            if (GraphIds.LifeNode(n - 1) >= OutlineId) problems.Add($"the tree's {n} node ids reach the outline's ({OutlineId})");
            foreach (string problem in problems) Debug.LogError("[Why] mass extinctions: " + problem);

            ctx.Share("life.layer", this);
            Debug.Log($"[Why] LifeLayer.Prepare {sw.ElapsedMilliseconds} ms ({lineageCount} lineages, {Lost.Branches.Count} lost branches, {ends.Count} ends, {lines.VertexCount / 2} points)");
        }

        float GridU(int g) => gridTop - g * GridStep;

        /// <summary>
        /// Space a lineage claims at an arc: 0 before it branches off, easing in, then growing with the square
        /// of its age. Ancient splits therefore open wide gaps between bundles while recent splits stay tight,
        /// and the whole system keeps diverging like roots instead of running in parallel tracks.
        /// </summary>
        float Weight(int l, float u)
        {
            float b = lineageBirthU[l];
            if (u > b) return 0f;
            float age = (b - u) / growthSpan;
            float growth = 1f + RootGrowth * age * age;
            float r = lineageRamp[l];
            if (r <= 0) return growth;
            float t = Mathf.Clamp01((b - u) / r);
            return t * t * (3 - 2 * t) * growth;
        }

        /// <summary>Radial position of a lineage at an arc (interpolated on the grid), narrowed by the mass extinctions.</summary>
        public float RhoAt(int lineage, float u)
        {
            float rho = Radius(InsideOf(lineage, u), Extinctions.B(u));
            int parent = lineageParent[lineage];
            float leaves = LeaveShare * lineageRamp[lineage], since = lineageBirthU[lineage] - u;
            if (parent < 0 || since >= leaves) return rho;

            // it leaves its parent's line instead of starting beside it
            float t = Mathf.Clamp01(since / leaves);
            return Mathf.Lerp(RhoAt(parent, u), rho, t * t * (3 - 2 * t));
        }

        /// <summary>The summed weight inside a lineage, the lost branches that lie inside it included.</summary>
        float InsideOf(int lineage, float u) =>
            Lost.Inside(u, PrefixAt(lineage, u), TotalAt(u), lineage, growthSpan, RootGrowth);

        /// <summary>Radial position in a lost branch at an arc: 0 its inner side, 1 its outer side.</summary>
        public float LostRho(int branch, float across, float u)
        {
            float inside = Lost.Inside(u, PrefixAt(Lost.Branches[branch].Place, u), TotalAt(u), 0, growthSpan, RootGrowth, branch, across);
            return Radius(inside, Extinctions.B(u));
        }

        /// <summary>
        /// Radius of a summed weight with the living weight scaled by b: B(u) applies inside the log, so the radius stays
        /// the log of the summed weight standing inside (b = 1: the undipped tree). The grid and the normalization keep the
        /// undipped weights: on 0.001-arc rows the dips (0.0004 to 0.013 arc) would alias.
        /// </summary>
        float Radius(float weight, float b) => logNorm * Mathf.Log(1f + b * weight / logK);

        /// <summary>The undipped summed weight inside a lineage at an arc (interpolated on the grid).</summary>
        float PrefixAt(int lineage, float u)
        {
            if (lineage >= lineageCount) return TotalAt(u);
            float gf = Mathf.Clamp((gridTop - u) / GridStep, 0, gridCount - 1);
            int g0 = Mathf.Min((int)gf, gridCount - 2);
            float t = gf - g0;
            float p0 = prefix[g0 * lineageCount + lineage];
            float p1 = prefix[(g0 + 1) * lineageCount + lineage];
            return p0 + (p1 - p0) * t;
        }

        /// <summary>The tree's summed living weight at an arc, every lineage alive (interpolated on the grid).</summary>
        float TotalAt(float u)
        {
            float gf = Mathf.Clamp((gridTop - u) / GridStep, 0, gridCount - 1);
            int g0 = Mathf.Min((int)gf, gridCount - 2);
            float t = gf - g0;
            return totals[g0] + (totals[g0 + 1] - totals[g0]) * t;
        }

        /// <summary>Radius of the tree's outer edge at an arc with the living weight scaled by b.</summary>
        float OuterRho(float u, float b) => Radius(TotalAt(u), b);

        /// <summary>Radius of a lineage's own outer side at an arc, where the next one stands.</summary>
        public float OuterRhoOf(int lineage, float u) => lineage + 1 < lineageCount ? RhoAt(lineage + 1, u) : EdgeRho(u);

        /// <summary>Radius of the tree's outer edge at an arc.</summary>
        public float EdgeRho(float u) => OuterRho(u, Extinctions.B(u));

        /// <summary>Radial position of a node's lineage at an arc (narrowed where a mass extinction's dip holds it).</summary>
        public float NodeRho(int node, float u) => RhoAt(nodeLineage[node], Mathf.Clamp(u, gridBottom, gridTop));

        /// <summary>The events of life_clades.json that carry a loss: the mass extinctions the tree collapses at.</summary>
        static IEnumerable<MassExtinctions.Extinction> ExtinctionsOf(CladeFile file)
        {
            foreach (EventDto e in file.events)
            {
                if (e?.loss == null || string.IsNullOrEmpty(e.id)) continue;
                yield return new MassExtinctions.Extinction(e.id, e.mya, e.loss.Value, e.recoveryMyr ?? 0);
            }
        }

        /// <summary>A point of a strand, before the points it does not need are left out.</summary>
        struct Sample
        {
            public float U, Rho, Alpha, Px, Room, Heat, Id;
        }

        /// <summary>A stretch of one lineage's line.</summary>
        readonly struct Run
        {
            public readonly int Lineage;
            public readonly float From, To;

            public Run(int lineage, float from, float to)
            {
                Lineage = lineage;
                From = from;
                To = to;
            }
        }

        readonly List<Sample> samples = new List<Sample>(1024);
        readonly List<LinePoint> pts = new List<LinePoint>(512);
        readonly List<float> ids = new List<float>(512);

        /// <summary>
        /// One line for every lineage, from where it leaves a greater one to today. The greater lines are laid down first on the list
        /// of what is drawn, so that however few of them a view shows, each begins on another.
        /// </summary>
        void AddStrands(PhyloTree tree, int[] leaves, int[] pre, Dictionary<string, double> domesticated, float[] rooms, int[] greatestFirst)
        {
            MassExtinctions extinctions = Extinctions;
            float uEnd = gridBottom, uSapiens = DeepTime.Arc(SapiensYearsAgo);
            float[] drawnTo = new float[lineageCount];
            for (int l = 0; l < lineageCount; l++) drawnTo[l] = float.PositiveInfinity;
            List<Run> runs = new List<Run>(lineageCount * 2);
            int[] first = new int[lineageCount + 1];
            for (int k = 0; k < lineageCount; k++)
            {
                int l = greatestFirst[k], at = first[k] = runs.Count;
                if (lineageBirthU[l] <= uEnd) continue;
                runs.Add(new Run(l, Mathf.Min(lineageBirthU[l], drawnTo[l]), uEnd));
                drawnTo[l] = uEnd;
                float v = lineageBirthU[l];
                for (int q = lineageParent[l]; q >= 0 && drawnTo[q] > v; q = lineageParent[q])
                {
                    bool fresh = float.IsPositiveInfinity(drawnTo[q]);
                    runs.Insert(at, new Run(q, fresh ? lineageBirthU[q] : drawnTo[q], v));
                    drawnTo[q] = v;
                    if (!fresh) break;
                    v = lineageBirthU[q];
                }
            }

            first[lineageCount] = runs.Count;

            // the greatest last, over the others
            for (int k = lineageCount - 1; k >= 0; k--)
            {
                int l = greatestFirst[k];
                if (first[k + 1] == first[k]) continue;
                bool ours = l == 0;
                int leaf = lineageStart[l];
                while (!tree.IsLeaf(leaf)) leaf = tree.Children[leaf][0];

                // families people domesticated stay lit until that moment, then rise into the farm layer
                float uDomesticated = domesticated.TryGetValue(tree.Label[leaf] ?? "", out double domYa) ? DeepTime.Arc(domYa) : -1f;
                samples.Clear();
                for (int i = first[k]; i < first[k + 1]; i++)
                {
                    Run run = runs[i];
                    int q = run.Lineage, node = lineageStart[q];
                    float rampEnd = lineageBirthU[q] - lineageRamp[q];
                    for (float u = run.From; ; u = Next(u, rampEnd, run.To))
                    {
                        while (!tree.IsLeaf(node) && u < nodeU[node]) node = tree.Children[node][0];
                        float handoff = GraphStyle.HandoffFade(u), alpha = 1f;
                        if (ours) alpha = OurFade(u, uSapiens, uEnd);
                        else
                        {
                            // the farther from our lineage, the fainter
                            float away = Radius(InsideOf(q, u), 1f) / OuterFade;
                            alpha = (0.5f + 0.5f * Mathf.Exp(-away * away)) *
                                    (uDomesticated > 0 ? DomesticatedFade(u, uDomesticated, handoff) : handoff * handoff * handoff);
                            // every strand drops at the same arc: a cliff stays unlit, and so does a rebound narrower than a few pixels
                            alpha *= Lit(u);
                        }

                        samples.Add(new Sample
                        {
                            U = u, Rho = RhoAt(q, u), Alpha = alpha, Room = rooms[l] * extinctions.B(u), Id = GraphIds.LifeNode(pre[node]),
                            Px = ours ? OursPx : StrandPx + StrandPxPerDoubling * Mathf.Log(leaves[node], 2)
                        });
                        if (u <= run.To) break;
                    }
                }

                AddThinned(ours ? OursIntensity : 1f, ours ? 1f : 0.6f, 0);
                AddEnds(l, pre[leaf], rooms[l]);
            }
        }

        /// <summary>The light of a strand that is not ours: none on a cliff, nor in a rebound too narrow to follow.</summary>
        float Lit(float u)
        {
            float share = Mathf.Clamp01(2 * Extinctions.LitShare(u) - 1);
            return Extinctions.OnCliff(u) ? 0f : share * share;
        }

        /// <summary>The room of the strands that a mass extinction puts out: greater ones come through, finer ones are not seen.</summary>
        const float EndsFrom = 0.016f, EndsTo = 0.09f;

        void AddEnds(int lineage, int preorder, float room)
        {
            if (lineage == 0 || room < EndsFrom || room > EndsTo) return;
            for (int k = 0; k < Extinctions.Count; k++)
            {
                float u = Extinctions[k].UTop + MassExtinctions.Cliff;
                if (lineageBirthU[lineage] <= u) continue;
                ends.Add(new End(u, RhoAt(lineage, u), GraphIds.LifeNode(preorder), k, false));
            }
        }

        /// <summary>The next sample toward the present: fine while a lineage leaves its parent and through every rebound.</summary>
        float Next(float u, float rampEnd, float to)
        {
            float step = Mathf.Min(u > rampEnd ? GridStep * 1.5f : GridStep * 3f, Lost.StepAt(u));
            int dip = Extinctions.DipAt(u);
            if (dip >= 0) step = Mathf.Min(step, Extinctions[dip].Span / 28f);
            return Extinctions.Next(u, step, to);
        }

        /// <summary>
        /// The strands of the branches that ended: each branch splits like the living ones and all of it ends together, or one strand
        /// after another where no mass extinction ended it. The last stretch of each glows.
        /// </summary>
        void AddLostStrands()
        {
            for (int i = 0; i < Lost.Branches.Count; i++)
            {
                LostBranches.Branch b = Lost.Branches[i];
                float life = b.UStart - b.UEnd, widest = 0, warm = Mathf.Min(0.12f * life, 0.004f);
                for (int k = 1; k <= 16; k++)
                {
                    float u = b.UStart - life * k / 16f;
                    widest = Mathf.Max(widest, LostRho(i, 1, u) - LostRho(i, 0, u));
                }

                for (int s = b.Strands; s >= 1; s--)
                {
                    float born = Born(b, s), end = b.Extinction >= 0 ? b.UEnd : b.UEnd + 0.1f * life * Halved(s), id = b.Ids.Min + s - 1;
                    samples.Clear();
                    for (float u = born; ; u = Next(u, born - 0.3f * life, end))
                    {
                        float rho = LostRho(i, Across(b, s, u), u);
                        if (s == 1) rho = Mathf.Lerp(RhoAt(b.Host, u), rho, Smooth((born - u) / Mathf.Min(0.15f * life, 0.008f)));
                        float last = Mathf.Clamp01(1f - (u - end) / warm);
                        samples.Add(new Sample
                        {
                            U = u, Rho = rho, Alpha = 0.92f * Lit(u), Px = s == 1 ? 2.4f : s <= 3 ? 1.9f : 1.5f,
                            Room = s == 1 ? RoomMax : widest / Mathf.NextPowerOfTwo(s + 1), Heat = last * last,
                            // pointing at the extinction lights the ends it made
                            Id = last > 0 && b.Extinction >= 0 ? DipIdBase + b.Extinction : id
                        });
                        if (u > end) continue;
                        ends.Add(new End(u, rho, id, b.Extinction, true));
                        break;
                    }

                    AddThinned(1f, 0.6f, 255);
                }
            }
        }

        /// <summary>Where across its branch strand s (from 1) runs once it has left the strand it split from: 1/2, 1/4, 3/4, 1/8 ...</summary>
        static float Halved(int s)
        {
            float x = 0, place = 0.5f;
            for (; s > 0; s >>= 1, place *= 0.5f) x += (s & 1) * place;
            return x;
        }

        static float Born(LostBranches.Branch b, int s) =>
            s == 1 ? b.UStart : b.UStart - 0.62f * (b.UStart - b.UEnd) * Mathf.Pow((s - 1f) / Mathf.Max(b.Strands - 1, 1), 0.8f);

        static float Across(LostBranches.Branch b, int s, float u)
        {
            if (s <= 1) return 0.5f;
            int from = s - Mathf.NextPowerOfTwo(s + 1) / 2;
            if (from == 0) from = s / 2;
            return Mathf.Lerp(Across(b, from, u), Halved(s), Smooth((Born(b, s) - u) / (0.32f * (b.UStart - b.UEnd))));
        }

        /// <summary>
        /// The line along the tree's outer edge, rho = logNorm ln(1 + B(u) total(u) / logK): the great dyings read as cuts in it even
        /// where a rebound is a hairline on the clock, and the cut edges glow. Each extinction's dip carries its own highlight id
        /// (<see cref="DipIdBase"/>), the rest <see cref="OutlineId"/>.
        /// </summary>
        void AddOutline()
        {
            samples.Clear();
            for (float u = gridTop; ; u = Next(u, u, gridBottom))
            {
                float handoff = GraphStyle.HandoffFade(u);
                int dip = Extinctions.DipAt(u);
                samples.Add(new Sample
                {
                    U = u, Rho = EdgeRho(u), Alpha = OutlineAlpha * handoff * handoff * handoff, Px = OutlinePx, Room = RoomMax,
                    Heat = Extinctions.OnCliff(u) ? 0.75f : 0f, Id = dip >= 0 ? DipIdBase + dip : OutlineId
                });
                if (u <= gridBottom) break;
            }

            AddThinned(0.8f, 0f, 0);
        }

        /// <summary>The tree's own dark ground: the red behind it does not show between its strands.</summary>
        void AddGround()
        {
            List<Vector3> inner = new List<Vector3>(256), outer = new List<Vector3>(256);
            List<Color32> colors = new List<Color32>(256);
            for (float u = gridTop; ; u = Next(u, u, gridBottom))
            {
                float handoff = GraphStyle.HandoffFade(u);
                inner.Add(new Vector3(u, GraphStyle.LifeY, -0.02f));
                outer.Add(new Vector3(u, GraphStyle.LifeY, EdgeRho(u)));
                colors.Add(new Color32(255, 255, 255, (byte)(236 * handoff * handoff * handoff)));
                if (u <= gridBottom) break;
            }

            // our lineage's id: what a highlight dims, the ground is not
            ground = new SurfaceMeshBuilder();
            ground.AddBand(inner, outer, colors, GraphIds.LifeNode(0));
        }

        /// <summary>Adds the samples as one line, without those a straight stretch does as well without.</summary>
        void AddThinned(float intensity, float flow, byte lost)
        {
            if (samples.Count < 2) return;
            pts.Clear();
            ids.Clear();
            Add(samples[0]);
            int from = 0;
            for (int i = 2; i < samples.Count; i++)
            {
                if (IsStraight(from, i)) continue;
                from = i - 1;
                Add(samples[from]);
            }

            Add(samples[samples.Count - 1]);
            lines.AddPolyline(pts, ids, flow);

            void Add(Sample s)
            {
                // Why/Strand reads a tree's colours as (root of its room, last glow, lost, alpha)
                float room = Mathf.Sqrt(Mathf.Clamp01(s.Room / RoomMax));
                pts.Add(new LinePoint(new Vector3(s.U, GraphStyle.LifeY, s.Rho), new Color32((byte)(room * 255f), (byte)(s.Heat * 255f), lost,
                    (byte)(Mathf.Clamp01(s.Alpha) * 255f)), s.Px, 0f, intensity));
                ids.Add(s.Id);
            }
        }

        bool IsStraight(int a, int b)
        {
            const float longest = 0.006f, offRho = 0.0016f, offAlpha = 0.04f;
            Sample p = samples[a], q = samples[b];
            float span = p.U - q.U;
            if (span > longest) return false;
            for (int i = a + 1; i < b; i++)
            {
                Sample s = samples[i];
                float t = (p.U - s.U) / Mathf.Max(span, 1e-9f);
                if (Mathf.Abs(Mathf.Lerp(p.Rho, q.Rho, t) - s.Rho) > offRho || Mathf.Abs(Mathf.Lerp(p.Alpha, q.Alpha, t) - s.Alpha) > offAlpha ||
                    Mathf.Abs(Mathf.Lerp(p.Heat, q.Heat, t) - s.Heat) > offAlpha || Mathf.Abs(Mathf.Lerp(p.Room, q.Room, t) - s.Room) > 0.1f * s.Room + 1e-3f)
                    return false;
            }

            return true;
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Fully lit until domestication, then gone within a short arc (the thread rises into the farm layer).</summary>
        static float DomesticatedFade(float u, float uDomesticated, float handoff)
        {
            float t = Mathf.Clamp01((u - (uDomesticated - 0.004f)) / 0.004f);
            return Mathf.Max(handoff * handoff * handoff, 0.9f * t * t * (3 - 2 * t));
        }

        /// <summary>Wild families that were domesticated (leaf label -> earliest domestication, years ago).</summary>
        static Dictionary<string, double> DomesticatedFamilies(string json)
        {
            Dictionary<string, double> map = new Dictionary<string, double>();
            if (string.IsNullOrEmpty(json)) return map;
            try
            {
                Newtonsoft.Json.Linq.JToken list = Newtonsoft.Json.Linq.JObject.Parse(json)["domestications"];
                if (list == null) return map;
                foreach (Newtonsoft.Json.Linq.JToken d in list)
                {
                    string family = (string)d["wildFamily"];
                    double ya = (double?)d["yearsAgo"] ?? 0;
                    if (string.IsNullOrEmpty(family) || ya <= 0) continue;
                    map[family] = map.TryGetValue(family, out double prev) ? Math.Max(prev, ya) : ya;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Why] could not read domestications: {e.Message}");
            }

            return map;
        }

        /// <summary>Our lineage stays lit until Homo sapiens rises into the human layer, then hands over.</summary>
        static float OurFade(float u, float uSapiens, float uHandoff)
        {
            float t = Mathf.Clamp01((u - uHandoff) / Mathf.Max(uSapiens - uHandoff, 1e-5f));
            return (0.25f + 0.75f * t * t * (3 - 2 * t)) * Mathf.Clamp01(20f * t);
        }

        public override void Upload(GraphContext ctx)
        {
            if (lines == null) return;
            Material under = GraphMaterials.Surface(GroundGreen, 1f, GraphMaterials.QueueLife);
            under.SetFloat("_EdgeSoft", 0.012f);
            AddMesh("TreeOfLifeGround", ground.ToMesh("TreeOfLifeGround"), under);

            Material strands = MoteMaterials.Strands(GraphMaterials.QueueLife + 1);
            if (strands != null)
            {
                strands.SetColor("_Color", LivingGreen);
                strands.SetColor("_Lost", LostGreen);
                strands.SetColor("_Heat", LastGlow);
                strands.SetFloat("_Room", RoomPx);
                strands.SetFloat("_Flow", 1.3f);
                strands.SetFloat("_BeatRho", 0.9f);
                AddMesh("TreeOfLife", lines.ToMesh("TreeOfLife"), strands);
            }

            names.ShadeWith(AddMesh, GraphMaterials.QueueLife + 2, MoteMaterials.Tint(GroundGreen, 0.88f));
            Highlighter.SetPersistent("life", new[]
            {
                (new IdRange(GraphIds.LifeNode(0), GraphIds.LifeNode(LineagePathLength - 1)), 2.2f)
            });

            lines = null;
            ground = null;
        }

        /// <summary>The figures that stand in the views (<see cref="LifeFiguresLayer"/>), and a word that their names moved.</summary>
        internal IReadOnlyList<LifeNames.Stand> Stands => names.Stands;

        internal void NamesMoved(GraphContext ctx) => names.Moved(ctx);

        public override void OnFocus(ViewPreset preset) => names.OnFocus(preset);

        public override void Tick(GraphContext ctx, CameraRig rig) => names.Tick(ctx, rig);

        static T ParseOr<T>(string json, T fallback) where T : class
        {
            if (string.IsNullOrEmpty(json)) return fallback;
            try
            {
                return JsonConvert.DeserializeObject<T>(json) ?? fallback;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Why] could not parse {typeof(T).Name}: {e.Message}");
                return fallback;
            }
        }
    }
}
