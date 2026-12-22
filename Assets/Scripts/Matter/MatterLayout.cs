using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// One body of matter in its place in the tree: what it formed out of, what formed out of it, its highlight ids, and its size,
    /// by which <see cref="SpaceLaw"/> says where it stands. Times are clock arcs (u, 1 = Big Bang, 0 = now).
    /// </summary>
    public sealed class MatterBand
    {
        /// <summary>The item this is (the universe's for <see cref="IsRootHome"/>).</summary>
        public MatterItem Item;

        /// <summary>The part of the young universe that became our galaxy: our home until the first body forms.</summary>
        public bool IsRootHome;

        /// <summary>Place in <see cref="MatterLayout.Bands"/>, our own lineage first.</summary>
        public int Index;

        /// <summary>Highlight id (<see cref="GraphIds.Matter"/>) and the last id of what formed out of it: one range.</summary>
        public int Id, LastId;

        /// <summary>Index of what it formed out of, -1 for what lies directly in the universe.</summary>
        public int Parent = -1;

        /// <summary>Indices of what formed out of it.</summary>
        public readonly List<int> Children = new List<int>();

        /// <summary>Depth along our lineage (0 = the universe, 1 = the supercluster ...), or -1 beside it.</summary>
        public int PathDepth = -1;

        /// <summary>The innermost body of our lineage that still exists: the Earth.</summary>
        public bool IsHomeNow;

        /// <summary>The arcs at which it forms and ends (0: it still exists).</summary>
        public float UStart, UEnd;

        /// <summary>log10 of its diameter in metres (today's, for what no gravity holds).</summary>
        public double Size;

        /// <summary>Mean density (kg/m^3) of its own matter: what it holds minus what formed out of it. 0 when the data has no size.</summary>
        public double OwnDensity;

        /// <summary>True for our lineage (universe, galaxy, the Sun's cloud, Sun, Earth).</summary>
        public bool InPath => PathDepth >= 0;

        /// <summary>True when it still exists today.</summary>
        public bool Extant => UEnd <= 0;

        /// <summary>Highlight ids of the body and everything that formed out of it.</summary>
        public IdRange Ids => new IdRange(Id, LastId);
    }

    /// <summary>
    /// The matter of matter.json as a tree: what formed out of what, our own lineage first, with ids, times, sizes and densities; and
    /// the measured expansion of space (<see cref="ScaleFactor"/>). Where a size stands on the graph is <see cref="SpaceLaw"/>'s to say.
    /// The red tier runs from the Big Bang (6 o'clock) clockwise to 3 o'clock, where the clock becomes the straight human branch.
    /// Pure math on data: safe on a worker thread.
    /// </summary>
    public sealed class MatterLayout
    {
        /// <summary>What lies in the universe beside our lineage with at least this share of all matter is the gas between the galaxies.</summary>
        const double GasMassFraction = 0.5;

        // flat Lambda-CDM (Planck 2018): dark-energy fraction and Hubble time 1/H0 in years (the matter
        // fraction only sets a constant prefactor, which the normalization to a = 1 today cancels)
        const double OmegaL = 0.69, HubbleTimeYears = 14.4e9;

        /// <summary>Arc where the red layer ends: the 3 o'clock handoff to the straight human branch.</summary>
        public static float EndArc => Mathf.Max(DeepTime.NowArc, GraphWarp.BasePath.HandoffArc);

        /// <summary>The bodies, our lineage first from the Earth outward, each followed by what split off from it.</summary>
        public readonly List<MatterBand> Bands = new List<MatterBand>();

        /// <summary>Our lineage from the universe to our home today (the Earth).</summary>
        public readonly List<MatterItem> Path = new List<MatterItem>();

        /// <summary>The whole universe.</summary>
        public MatterItem Root { get; private set; }

        /// <summary>The universe as our own home, before the first body forms.</summary>
        public MatterBand RootHome { get; private set; }

        /// <summary>The gas between the galaxies, or null.</summary>
        public MatterItem Gas { get; private set; }

        /// <summary>Years ago of the Big Bang, where everything begins, and its clock arc (just short of 1: the clock's own origin is slightly older).</summary>
        public double BigBangYa { get; private set; }

        public float BigBangArc { get; private set; }

        /// <summary>Id of the Big Bang burst (and of the epochs the clock cannot separate from it).</summary>
        public int BurstId => GraphIds.Matter(0);

        /// <summary>Id of the space around our lineage: the universe itself.</summary>
        public int UniverseId => GraphIds.Matter(1);

        /// <summary>Id of the gas between the galaxies.</summary>
        public int GasId { get; private set; }

        /// <summary>Every matter id: the Big Bang, the universe and all bodies.</summary>
        public IdRange AllIds { get; private set; } = IdRange.Empty;

        /// <summary>Ids of our lineage (the young universe, galaxy ... Earth): one contiguous range.</summary>
        public IdRange PathIds { get; private set; } = IdRange.Empty;

        readonly Dictionary<MatterItem, MatterBand> bandOf = new Dictionary<MatterItem, MatterBand>();
        readonly Dictionary<MatterItem, List<MatterItem>> children = new Dictionary<MatterItem, List<MatterItem>>();

        MatterLayout() { }

        /// <summary>The body an item is (for the universe: our young home in it); null for the gas.</summary>
        public MatterBand BandOf(MatterItem item)
        {
            if (item == null) return null;
            if (item == Root) return RootHome;
            return bandOf.TryGetValue(item, out MatterBand b) ? b : null;
        }

        /// <summary>The body with an item's name, or null.</summary>
        public MatterBand Find(string item)
        {
            foreach (MatterBand band in Bands)
            {
                if (!band.IsRootHome && band.Item.Id == item) return band;
            }

            return null;
        }

        /// <summary>Highlight ids of an item and everything that formed out of it.</summary>
        public IdRange IdsOf(MatterItem item)
        {
            if (item == null) return IdRange.Empty;
            if (item == Root) return AllIds;
            if (item == Gas) return IdRange.Single(GasId);
            MatterBand band = BandOf(item);
            return band != null ? band.Ids : IdRange.Empty;
        }

        /// <summary>Builds the tree, its order, ids, times, sizes and densities.</summary>
        public static MatterLayout Build(MatterFile file)
        {
            MatterLayout layout = new MatterLayout();
            if (file == null || file.Items.Count == 0) return layout;
            layout.BuildTree(file.Items);
            layout.BigBangYa = layout.Root.StartYa;
            layout.BigBangArc = DeepTime.Arc(layout.Root.StartYa);
            layout.BuildBands();
            return layout;
        }

        /// <summary>True when there was nothing to lay out.</summary>
        public bool IsEmpty => Root == null;

        void BuildTree(List<MatterItem> items)
        {
            Dictionary<string, MatterItem> byId = new Dictionary<string, MatterItem>(StringComparer.Ordinal);
            foreach (MatterItem item in items)
            {
                if (!byId.ContainsKey(item.Id)) byId.Add(item.Id, item);
            }

            // the root is the parentless item that holds everything (prefer our lineage, then the largest)
            foreach (MatterItem item in byId.Values)
            {
                if (!string.IsNullOrEmpty(item.Parent) && byId.ContainsKey(item.Parent)) continue;
                if (Root == null || (item.InPath && !Root.InPath) ||
                    (item.InPath == Root.InPath && item.MassKg > Root.MassKg))
                {
                    Root = item;
                }
            }

            if (Root == null)
            {
                // every parent chain loops: fall back to the most massive item
                foreach (MatterItem item in byId.Values)
                {
                    if (Root == null || item.MassKg > Root.MassKg) Root = item;
                }
            }

            Dictionary<MatterItem, int> fileOrder = new Dictionary<MatterItem, int>();
            foreach (MatterItem item in byId.Values)
            {
                fileOrder[item] = fileOrder.Count;
                children[item] = new List<MatterItem>();
            }

            foreach (MatterItem item in byId.Values)
            {
                if (item != Root) children[ResolveParent(item, byId)].Add(item);
            }

            foreach (List<MatterItem> list in children.Values)
            {
                list.Sort((a, b) => a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank) : fileOrder[a].CompareTo(fileOrder[b]));
            }

            for (MatterItem node = Root; node != null; node = PathChild(node)) Path.Add(node);

            foreach (MatterItem c in children[Root])
            {
                if (c.InPath || c.EndYa > 0 || c.MassKg < GasMassFraction * Root.MassKg) continue;
                if (Gas == null || c.MassKg > Gas.MassKg) Gas = c;
            }

            if (Gas != null)
            {
                // anything nested in the gas belongs directly to the universe
                children[Root].Remove(Gas);
                children[Root].AddRange(children[Gas]);
                children[Gas].Clear();
            }
        }

        /// <summary>The item's parent, or the root when the parent is missing or the chain loops.</summary>
        MatterItem ResolveParent(MatterItem item, Dictionary<string, MatterItem> byId)
        {
            if (string.IsNullOrEmpty(item.Parent) || !byId.TryGetValue(item.Parent, out MatterItem parent) ||
                parent == item)
            {
                return Root;
            }

            MatterItem walk = parent;
            for (int guard = 0; guard < 64 && walk != null && walk != Root; guard++)
            {
                if (walk == item) return Root;
                walk = !string.IsNullOrEmpty(walk.Parent) && byId.TryGetValue(walk.Parent, out MatterItem up) ? up : null;
            }

            return walk == Root ? parent : Root;
        }

        MatterItem PathChild(MatterItem node)
        {
            foreach (MatterItem c in children[node])
            {
                if (c.InPath) return c;
            }

            return null;
        }

        void BuildBands()
        {
            // a body of our lineage comes after the one inside it and before what split off from it
            List<MatterItem> order = new List<MatterItem>();
            AppendRadial(Root, order);
            foreach (MatterItem item in order)
            {
                MatterBand band = new MatterBand
                {
                    Item = item, IsRootHome = item == Root, Index = Bands.Count, PathDepth = Path.IndexOf(item),
                    UStart = DeepTime.Arc(item.StartYa), UEnd = item.EndYa > 0 ? DeepTime.Arc(item.EndYa) : 0, Size = SizeOf(item)
                };
                Bands.Add(band);
                if (item == Root) RootHome = band;
                else bandOf[item] = band;
            }

            foreach (MatterBand band in Bands)
            {
                if (band.IsRootHome) continue;
                foreach (MatterItem c in children[band.Item])
                {
                    band.Children.Add(bandOf[c].Index);
                    bandOf[c].Parent = band.Index;
                }
            }

            // ids in preorder (our lineage first) so that everything that formed out of a body is one range:
            // 0 = the Big Bang, 1 = the universe, 2 = our young home in it, then the bodies
            int next = 2;
            RootHome.Id = RootHome.LastId = GraphIds.Matter(next++);
            foreach (MatterItem c in OrderedChildren(Root)) AssignIds(bandOf[c], ref next);
            GasId = GraphIds.Matter(next);
            AllIds = new IdRange(GraphIds.Matter(0), Gas != null ? GasId : GraphIds.Matter(next - 1));
            PathIds = new IdRange(GraphIds.Matter(2), GraphIds.Matter(2 + Path.Count - 1));

            MatterItem homeNow = Path[Path.Count - 1];
            foreach (MatterBand band in Bands)
            {
                band.IsHomeNow = !band.IsRootHome && band.Item == homeNow && homeNow.EndYa <= 0;
                band.OwnDensity = band.IsRootHome ? 0 : OwnDensityOf(band);
            }
        }

        void AppendRadial(MatterItem node, List<MatterItem> order)
        {
            MatterItem pathChild = PathChild(node);
            if (pathChild != null) AppendRadial(pathChild, order);
            order.Add(node);
            foreach (MatterItem c in children[node])
            {
                if (c != pathChild) AppendRadial(c, order);
            }
        }

        /// <summary>Children with our lineage first, then by rank.</summary>
        IEnumerable<MatterItem> OrderedChildren(MatterItem node)
        {
            MatterItem pathChild = PathChild(node);
            if (pathChild != null) yield return pathChild;
            foreach (MatterItem c in children[node])
            {
                if (c != pathChild) yield return c;
            }
        }

        void AssignIds(MatterBand band, ref int next)
        {
            band.Id = GraphIds.Matter(next++);
            foreach (MatterItem c in OrderedChildren(band.Item)) AssignIds(bandOf[c], ref next);
            band.LastId = GraphIds.Matter(next - 1);
        }

        /// <summary>log10 of an item's diameter in metres.</summary>
        public static double SizeOf(MatterItem item) => Math.Log10(Math.Max(item.SizeM, 1));

        // ------------------------------------------------------------------ densities

        /// <summary>Mass of a hydrogen atom (kg): densities are quoted as atoms per cubic metre.</summary>
        const double HydrogenKg = 1.6735e-27;

        static double VolumeOf(MatterItem item)
        {
            double r = item.SizeM * 0.5;
            return 4.0 / 3.0 * Math.PI * r * r * r;
        }

        double OwnDensityOf(MatterBand band)
        {
            MatterItem item = band.Item;
            if (item.SizeM <= 0 || item.MassKg <= 0) return 0;
            double mass = item.MassKg, volume = VolumeOf(item);
            // a body that ends hands its matter to what forms out of it (the solar nebula): its own mean density
            if (item.EndYa > 0) return mass / volume;
            double ownMass = mass, ownVolume = volume;
            foreach (int c in band.Children)
            {
                MatterItem child = Bands[c].Item;
                if (child.MassKg <= 0 || child.SizeM <= 0) continue;
                ownMass -= child.MassKg;
                ownVolume -= VolumeOf(child);
            }

            // children that hold nearly everything (or overlap) fall back to the whole body's mean density
            if (ownMass < 0.01 * mass || ownVolume < 0.01 * volume) return mass / volume;
            return ownMass / ownVolume;
        }

        /// <summary>
        /// A density as atoms (hydrogen masses) per cubic metre: "3x10^30" for Earth, "~0.3" for the space between
        /// galaxies. <paramref name="rich"/> gives TextMeshPro rich text for labels ("10&lt;sup&gt;30&lt;/sup&gt;
        /// atoms/m&lt;sup&gt;3&lt;/sup&gt;"), otherwise plain text for tooltips. Null when unknown.
        /// </summary>
        public static string DensityText(double kgPerM3, bool rich)
        {
            if (kgPerM3 <= 0) return null;
            double n = kgPerM3 / HydrogenKg;
            System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
            string value;
            if (n >= 0.095 && n < 9.5)
            {
                value = "~" + n.ToString(n < 1 ? "0.0" : "0", inv);
            }
            else
            {
                // one significant figure: 3x10^30 (Earth), 8x10^29 (the Sun)
                int exponent = (int)Math.Floor(Math.Log10(n));
                int mantissa = (int)Math.Round(n / Math.Pow(10, exponent));
                if (mantissa >= 10)
                {
                    mantissa = 1;
                    exponent++;
                }

                string power = rich ? "10" + SpaceLod.Raised(exponent.ToString(inv)) : "10^" + exponent.ToString(inv);
                value = mantissa == 1 ? power : mantissa.ToString(inv) + "\u00d7" + power;
            }

            return value + (rich ? " atoms/m<sup>3</sup>" : " atoms per cubic metre");
        }

        // ------------------------------------------------------------------ the expansion of space

        /// <summary>
        /// Cosmic scale factor at arc u (1 today), for a flat Lambda-CDM universe:
        /// a(t) proportional to sinh^(2/3)(1.5 sqrt(OL) t / tH), normalized to 1 at the age of the universe in the data.
        /// </summary>
        public float ScaleFactor(float u)
        {
            double t = BigBangYa - DeepTime.YearsAgo(u);
            if (t <= 0) return 0;
            return (float)(RawScaleFactor(t) / RawScaleFactor(BigBangYa));
        }

        static double RawScaleFactor(double t) => Math.Pow(Math.Sinh(StretchPerYear * t), 2.0 / 3.0);

        /// <summary>The age of the universe in the data, and the rate in <see cref="ScaleFactor"/>'s sinh (WhySpace.hlsl uses both).</summary>
        public const double AgeYears = 13.787e9;

        public static readonly double StretchPerYear = 1.5 * Math.Sqrt(OmegaL) / HubbleTimeYears;

        /// <summary>log10 of that sinh^(2/3) today, which <see cref="ScaleFactor"/> is measured against.</summary>
        public static readonly double Log10Today = Math.Log10(RawScaleFactor(AgeYears));

        /// <summary>log10 of <see cref="ScaleFactor"/>, from a year after the Big Bang on.</summary>
        public static double Log10Expansion(double u) => Math.Log10(RawScaleFactor(Math.Max(AgeYears - DeepTime.YearsAgo(u), 1))) - Log10Today;
    }
}
