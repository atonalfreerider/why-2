using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using TMPro;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Life
{
    /// <summary>
    /// The food chain, standing on the tree of life at three moments of its history: a pyramid of cut slabs for each
    /// (<see cref="FoodPyramid"/>), plants below, plant eaters on them, hunters on top, each step a tenth of the one it lives on,
    /// because only about 10% of the energy passes a step up (Lindeman's ecological efficiency; the rest leaves as heat).
    ///
    /// Trophic levels come from life_traits.json: a family's level is its role and trophic level t (see <see cref="LevelOf"/>), and a
    /// lineage at a moment takes the dominant level of the families descending from it. The families that stand for each step
    /// (<see cref="Slices"/>) are hand-picked textbook food chains of each age; each is checked against the data when the layer
    /// builds (dominant level, levels rising along the chain) and skipped if it fails.
    ///
    /// A view shows the pyramids it has room for (<see cref="Spots"/>); while the tour points at them their steps carry the names of
    /// those families instead of plants, plant eaters and hunters.
    /// </summary>
    public sealed class TrophicFlowLayer : GraphLayer
    {
        /// <summary>Highlight ids of the food chains: 16 per slice from here (unused by the other layers of the graph).</summary>
        public const int IdBase = 50_000;

        const int IdsPerSlice = 16;

        // trophic levels (Lindeman): producers, primary consumers, secondary consumers, top predators
        const int Producers = 0, Herbivores = 1, Predators = 2, TopPredators = 3, LevelCount = 4;

        /// <summary>Consumers below this trophic level (carnivorous plants, mixotrophs) are not a clean level.</summary>
        const float ConsumerMinT = 2f;

        /// <summary>Consumers below this trophic level are primary consumers (herbivores, filter feeders).</summary>
        const float HerbivoreMaxT = 2.5f;

        /// <summary>
        /// Consumers at or above this trophic level are top predators (t ~ 4, with a margin so insect eaters,
        /// which reach 3.5 in the data, stay secondary consumers).
        /// </summary>
        const float PredatorMaxT = 3.8f;

        /// <summary>Share of a lineage's classified descendant families that must belong to its level.</summary>
        const float MinPurity = 0.5f;

        /// <summary>Share of the energy passed from one trophic level to the next (roughly 10%).</summary>
        const float Efficiency = 0.1f;

        /// <summary>How far the eye looks down on a pyramid (degrees), and its names.</summary>
        const float Above = 27, NamePx = 15, NameGapPx = 27, NameRowPx = 30;

        static readonly string[] StepNames = { "Plants", "Plant eaters", "Hunters" };

        /// <summary>A pyramid in a view: it stands on the tree's edge at its time, its radius and its shift from there in pixels, on a
        /// narrow screen and on a wide one, and whether its steps are named (the others only while the tour points at them).</summary>
        readonly struct Spot
        {
            public readonly string View, Slice;
            public readonly float Px;
            public readonly Vector2 Wide, Narrow;
            public readonly bool Named;

            public Vector2 Shift => ScreenLayout.IsPortrait ? Narrow : Wide;

            public Spot(string view, string slice, float px, float x, float y, bool named, float? narrowY = null)
            {
                View = view;
                Slice = slice;
                Px = px;
                Wide = new Vector2(x, y);
                Narrow = new Vector2(x, narrowY ?? y);
                Named = named;
            }
        }

        static readonly Spot[] Spots =
        {
            new Spot("life", "devonian", 72, -100, 42, true, 78),
            new Spot("complex_life", "devonian", 92, -34, 50, true),
            new Spot("complex_life", "jurassic", 60, -14, 34, false, -16),
            new Spot("complex_life", "miocene", 54, 0, 30, false),
            new Spot("mammals", "jurassic", 96, -46, 56, true, 26),
            new Spot("mammals", "miocene", 56, 0, 30, false)
        };

        /// <summary>One link of a food chain: a leaf family whose lineage at the slice stands for its level.</summary>
        readonly struct Rep
        {
            public readonly string Leaf;
            public readonly string Name;

            public Rep(string leaf, string name)
            {
                Leaf = leaf;
                Name = name;
            }
        }

        /// <summary>A moment of the history of life with a food chain, lowest level first.</summary>
        sealed class Slice
        {
            public string Id;
            public string Era;
            public string Setting;
            public double YearsAgo;
            public Rep[] Chain;
        }

        /// <summary>
        /// The moments, all well before life dissolves ahead of the human branch (5 million years ago): the
        /// Devonian seas (the first with top predators in the tree of today's families), the age of dinosaurs,
        /// and the grasslands of the Miocene, on which our own lineage is already the innermost branch.
        /// </summary>
        static readonly Slice[] Slices =
        {
            new Slice
            {
                Id = "devonian", Era = "Devonian", Setting = "In the Devonian seas", YearsAgo = 380e6,
                Chain = new[]
                {
                    new Rep("Chlorophyta", "green algae"), new Rep("Lepadidae", "crustaceans"),
                    new Rep("Octopodidae-1", "cephalopods"), new Rep("Lamnidae", "sharks")
                }
            },
            new Slice
            {
                Id = "jurassic", Era = "Jurassic", Setting = "In the age of dinosaurs", YearsAgo = 150e6,
                Chain = new[]
                {
                    new Rep("Cycadaceae", "cycads"), new Rep("Chrysomelidae-1", "leaf beetles"),
                    new Rep("Ranidae", "amphibians"), new Rep("Crocodylidae", "crocodilians")
                }
            },
            new Slice
            {
                Id = "miocene", Era = "Miocene", Setting = "On the Miocene grasslands", YearsAgo = 12e6,
                Chain = new[]
                {
                    new Rep("Poaceae", "grasses"), new Rep("Lepidoptera", "moths and butterflies"),
                    new Rep("Hirundinidae", "swallows"), new Rep("Falconidae", "falcons")
                }
            },
        };

        public override int Order => 31; // the first build tier after LifeLayer's (everything below 30 builds at once)

        sealed class Pyramid
        {
            public string Slice;
            public IdRange Ids;
            public Vector3 At;
            public FacetMesh Facets;
            public Standing Standing;
            public Spot? Now;
            public readonly LabelSpec[] Plain = new LabelSpec[FoodPyramid.Steps], Own = new LabelSpec[FoodPyramid.Steps];
        }

        readonly List<Pyramid> pyramids = new List<Pyramid>();
        ViewWatch watch;

        static IdRange SliceIds(int s) => new IdRange(IdBase + s * IdsPerSlice, IdBase + (s + 1) * IdsPerSlice - 1);

        /// <summary>A representative resolved on the tree: its lineage at the slice and the level it stands for.</summary>
        struct Endpoint
        {
            public string Name;
            public int Level;
            public float Rho;
        }

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            LifeLayer life = ctx.Shared<LifeLayer>("life.layer");
            PhyloTree tree = life?.Tree;
            if (tree == null || life.Traits == null) return;

            // --- classified descendant families per node and level (children have larger indices) ---
            int n = tree.Count;
            int[] counts = new int[n * LevelCount];
            for (int i = n - 1; i >= 0; i--)
            {
                if (tree.IsLeaf(i))
                {
                    life.Traits.TryGetValue(tree.Label[i] ?? "", out LifeLayer.Trait tr);
                    int level = LevelOf(tr);
                    if (level >= 0) counts[i * LevelCount + level] = 1;
                    continue;
                }

                foreach (int c in tree.Children[i])
                {
                    for (int k = 0; k < LevelCount; k++) counts[i * LevelCount + k] += counts[c * LevelCount + k];
                }
            }

            // --- one food chain per slice ---
            List<Endpoint> chain = new List<Endpoint>(LevelCount);
            for (int s = 0; s < Slices.Length; s++)
            {
                Slice slice = Slices[s];
                float u = DeepTime.Arc(slice.YearsAgo);
                if (GraphStyle.HandoffFade(u) < 0.99f)
                {
                    Debug.LogWarning($"[Why] trophic slice '{slice.Id}' lies where life dissolves; skipped");
                    continue;
                }

                // a food chain at the depth of a mass extinction would stand on a collapsed tree: keep the slices outside the dips
                float standing = life.Extinctions.B(u);
                if (standing < 0.99f)
                {
                    Debug.LogWarning($"[Why] trophic slice '{slice.Id}' lies in a mass extinction's dip " +
                                     $"(B = {standing.ToString("0.00", CultureInfo.InvariantCulture)})");
                }

                ResolveChain(tree, life, counts, slice, u, chain);
                if (chain.Count < 2) continue;

                Anchor anchor = new Anchor
                {
                    Key = "trophic:" + slice.Id,
                    Label = $"Calories flow upward ({slice.Era})",
                    Blurb = Blurb(slice, chain),
                    Level = GraphLevel.Life,
                    YearsAgo = slice.YearsAgo,
                    EndYearsAgo = slice.YearsAgo,
                    Y = GraphStyle.LifeY,
                    Rho = life.EdgeRho(u),
                    Ids = SliceIds(s),
                    Tier = 2
                };
                Anchors.Register(anchor);

                Pyramid p = new Pyramid { Slice = slice.Id, Ids = anchor.Ids, At = anchor.Data, Facets = new FacetMesh() };
                FoodPyramid.Build(p.Facets, anchor.Ids.Min, 40 + s);
                for (int step = 0; step < FoodPyramid.Steps; step++)
                {
                    p.Plain[step] = Name(ctx, StepNames[step], anchor);
                    if (step < chain.Count) p.Own[step] = Name(ctx, Sentence(chain[step].Name), anchor);
                }

                pyramids.Add(p);
            }

            Debug.Log($"[Why] TrophicFlowLayer.Prepare {sw.ElapsedMilliseconds} ms ({pyramids.Count} food chains)");
        }

        static LabelSpec Name(GraphContext ctx, string text, Anchor anchor)
        {
            LabelSpec label = new LabelSpec
            {
                Text = text, Data = anchor.Data, Priority = 58, SizePx = NamePx, Color = ViewNames.Bright, Align = TextAlignmentOptions.Right, AnchorKey = anchor.Key, Ids = anchor.Ids, HandoffFade = true,
                Hidden = true
            };
            ctx.Labels.Add(label);
            return label;
        }

        static string Sentence(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>
        /// Trophic level of a family (-1 = not on the grazing chain). Producers by role; consumers by their
        /// trophic level t: below 2.5 herbivores and filter feeders, below 3.8 predators, above top predators.
        /// Decomposers, detritivores, parasites and symbionts feed beside the chain and are left out.
        /// </summary>
        static int LevelOf(LifeLayer.Trait tr)
        {
            if (tr == null || string.IsNullOrEmpty(tr.Role)) return -1;
            switch (tr.Role)
            {
                case "producer":
                case "chemotroph":
                    return Producers;
                case "herbivore":
                case "filter_feeder":
                case "omnivore":
                case "insectivore":
                case "carnivore":
                case "apex":
                    if (tr.T < ConsumerMinT) return -1;
                    return tr.T < HerbivoreMaxT ? Herbivores : tr.T < PredatorMaxT ? Predators : TopPredators;
                default:
                    return -1;
            }
        }

        /// <summary>
        /// Resolves a slice's representatives on the tree: the lineage each family descends from at that moment,
        /// the level that lineage stands for (the dominant level of its classified descendants) and its radius.
        /// Representatives that fail the data (unknown, mixed, or not a step up the chain) are skipped.
        /// </summary>
        static void ResolveChain(PhyloTree tree, LifeLayer life, int[] counts, Slice slice, float u, List<Endpoint> chain)
        {
            chain.Clear();
            double mya = slice.YearsAgo / 1e6;
            foreach (Rep rep in slice.Chain)
            {
                int leaf = tree.FindLeaf(rep.Leaf);
                if (leaf < 0)
                {
                    Debug.LogWarning($"[Why] trophic slice '{slice.Id}': family '{rep.Leaf}' not in the tree");
                    continue;
                }

                // climb to the node whose branch spans the moment (it split later than the moment, its parent earlier)
                int node = leaf;
                while (tree.Parent[node] >= 0 && tree.AgeMya[tree.Parent[node]] <= mya) node = tree.Parent[node];
                if (tree.Parent[node] < 0 && tree.RootAgeMya <= mya) continue;

                int best = -1, total = 0;
                for (int k = 0; k < LevelCount; k++)
                {
                    int c = counts[node * LevelCount + k];
                    total += c;
                    if (best < 0 || c > counts[node * LevelCount + best]) best = k;
                }

                bool rises = chain.Count == 0 || best > chain[chain.Count - 1].Level;
                if (total == 0 || counts[node * LevelCount + best] < MinPurity * total || !rises)
                {
                    Debug.LogWarning($"[Why] trophic slice '{slice.Id}': '{rep.Leaf}' does not stand for the next level; skipped");
                    continue;
                }

                chain.Add(new Endpoint { Name = rep.Name, Level = best, Rho = life.NodeRho(node, u) });
            }
        }

        static string Blurb(Slice slice, List<Endpoint> chain)
        {
            string lowest = chain[0].Name, top = chain[chain.Count - 1].Name;
            string total = Percent(Mathf.Pow(Efficiency, chain[chain.Count - 1].Level - chain[0].Level));
            string middle = "";
            for (int k = 1; k < chain.Count - 1; k++) middle += (k == 1 ? "" : ", then ") + chain[k].Name;
            string through = middle.Length > 0 ? $" through {middle}" : "";
            return $"{slice.Setting}, the calories {lowest} captured from sunlight fed the {top}{through}. Each step up " +
                   $"the food chain passes on only roughly 10% of the energy (the rest is spent as heat and waste), so " +
                   $"about {total} reaches the top: predators are few, and the tree orders them toward its inner track, " +
                   "where our own lineage runs.";
        }

        static string Percent(float share) => (share * 100f).ToString("0.###", CultureInfo.InvariantCulture) + "%";

        public override void Upload(GraphContext ctx)
        {
            foreach (Pyramid p in pyramids)
            {
                Material material = FacetMesh.Material(GraphMaterials.QueueLife + 4);
                if (material == null) return;
                material.SetFloat("_Lift", 1.1f);
                material.SetFloat("_Beat", 0.22f);
                material.SetVector("_Run", new Vector4(0.19f, 0.6f, 0, 0.8f));      // a light climbs the steps
                p.Standing = new Standing(AddMesh("Food chain " + p.Slice, p.Facets.ToMesh("Food chain " + p.Slice, new Bounds(Vector3.zero, Vector3.one * 6)), material), material);
                p.Facets = null;
            }

            ctx.Labels?.Obstacles.Add(InTheWay);
        }

        /// <summary>No name lies on a pyramid: neither on its broad lowest step nor on those above it.</summary>
        void InTheWay(List<Obstacle> into)
        {
            CameraRig rig = GraphRoot.Instance.Rig;
            float up = Mathf.Cos(Above * Mathf.Deg2Rad), deep = Mathf.Sin(Above * Mathf.Deg2Rad);
            foreach (Pyramid p in pyramids)
            {
                if (p.Standing == null || !p.Now.HasValue) continue;
                Vector3 place = p.Standing.Goal, at = rig.Cam.WorldToScreenPoint(place);
                if (at.z <= 0) continue;
                float radius = p.Standing.GoalRadius * rig.PixelsPerUnit(place);
                Vector2 foot = at, rise = Vector2.up * (up * radius), half = new Vector2(1, deep) * radius;
                into.Add(new Obstacle { From = foot, To = foot + rise * FoodPyramid.TopOf(0), Half = half });
                into.Add(new Obstacle { From = foot, To = foot + rise * FoodPyramid.TopOf(FoodPyramid.Steps - 1), Half = half * FoodPyramid.RadiusOf(1) });
            }
        }

        public override void OnFocus(ViewPreset preset)
        {
            if (preset == null) return;
            WarpState warp = preset.Warp();
            string view = ViewNames.Like(preset);
            foreach (Pyramid p in pyramids)
            {
                p.Now = null;
                foreach (Spot spot in Spots)
                    if (spot.View == view && spot.Slice == p.Slice) p.Now = spot;
                if (p.Now.HasValue) p.Standing?.Stand(preset, warp, p.At, p.Now.Value.Px, p.Now.Value.Shift, Above);
                else p.Standing?.Leave();
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (rig == null) return;
            if (watch.Again() is ViewPreset view) OnFocus(view);
            bool moved = false;
            foreach (Pyramid p in pyramids)
            {
                Standing s = p.Standing;
                if (s == null) continue;
                bool shown = s.Tick(rig) && p.Now.HasValue;
                if (shown)
                {
                    // it stands as the view set it and turns its outline to the eye
                    Vector3 place = s.Place, pole = s.Turn * Vector3.up, sight = Vector3.ProjectOnPlane(place - rig.Cam.transform.position, pole);
                    s.Renderer.transform.SetPositionAndRotation(place, sight.sqrMagnitude > 1e-9f ? Quaternion.LookRotation(sight, pole) : s.Turn);
                }

                bool own = shown && Highlighter.HasHighlight && Highlighter.IsHighlighted(p.Ids);
                for (int step = 0; step < FoodPyramid.Steps; step++)
                {
                    moved |= Show(p.Own[step], own);
                    moved |= Show(p.Plain[step], shown && !own && p.Now.Value.Named);
                    if (!shown) continue;
                    moved |= Place(p.Own[step], p, step, rig);
                    moved |= Place(p.Plain[step], p, step, rig);
                }
            }

            if (moved) ctx.Labels.MarkDirty();
        }

        static bool Show(LabelSpec label, bool shown)
        {
            if (label == null || label.Hidden != shown) return false;
            label.Hidden = !shown;
            return true;
        }

        /// <summary>The steps' names keep in a column beside the widest, each at the height of its own, left of it or on a narrow screen
        /// right of it, where there is room; true when one had to follow.</summary>
        static bool Place(LabelSpec label, Pyramid p, int step, CameraRig rig)
        {
            if (label == null || label.Hidden) return false;
            float r = p.Standing.OnScreen(rig, out Vector2 at), high = float.MinValue;
            for (int i = 0; i <= step; i++)
                high = Mathf.Max(high + NameRowPx, 0.5f * (FoodPyramid.FloorOf(i) + FoodPyramid.TopOf(i)) * Mathf.Cos(Above * Mathf.Deg2Rad) * r);
            bool right = ScreenLayout.IsPortrait;
            return Standing.Beside(label, right ? 1 : 2, at + new Vector2(right ? r + NameGapPx : -r - NameGapPx, high));
        }
    }
}
