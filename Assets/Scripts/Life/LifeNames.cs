using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Matter;

namespace Why.Life
{
    /// <summary>
    /// The names on the tree of life and the anchors the tour points at. Each view shows a few names in plain words, standing in the
    /// middle of what they name (<see cref="Shown"/>); every clade, family and event has its own as well, which shows while the tour or
    /// a hover points at it, and close up, unless the view's own names say it already.
    /// </summary>
    sealed class LifeNames
    {
        /// <summary>What a name in a view stands on: a living clade, a branch that ended, or the tree's edge at an event.</summary>
        enum On
        {
            Clade,
            Lost,
            Event
        }

        /// <summary>What a narrow screen does with a figure, time running down and neighbours standing side by side: its name goes
        /// under it, right or left of it, there is no room for its name, or for neither.</summary>
        public enum Narrow
        {
            Under,
            Right,
            Left,
            Unnamed,
            Out
        }

        readonly struct Name
        {
            public readonly string View, Id, Text, Figure;
            public readonly On On;
            public readonly double Mya, TallMya;
            public readonly float Px, FigurePx, Across;
            public readonly int Side;
            public readonly Vector2 Shift;
            public readonly Narrow Narrow;

            /// <summary>A name of a view, and beside it the figure of what it names: its radius in pixels, on which side of it the name
            /// goes (0 under it, 1 right, 2 left, 3 over), how far across its branch it stands, its shift from there in pixels, and what
            /// a narrow screen makes of it. A name along a line may stand at another time on a tall screen (<paramref name="tallMya"/>).</summary>
            public Name(string view, On on, string id, double mya, string text, float px = 16, string figure = null, float figurePx = 0, int side = 0, float across = 0.5f,
                float x = 0, float y = 0, Narrow narrow = Narrow.Under, double tallMya = 0)
            {
                View = view;
                On = on;
                Id = id;
                Mya = mya;
                TallMya = tallMya > 0 ? tallMya : mya;
                Text = text;
                Px = px;
                Figure = figure;
                FigurePx = figurePx;
                Side = side;
                Across = across;
                Shift = new Vector2(x, y);
                Narrow = narrow;
            }
        }

        /// <summary>A figure in a view (<see cref="LifeFiguresLayer"/> draws it) and the name it carries.</summary>
        public readonly struct Stand
        {
            public readonly string View, Figure;
            public readonly Vector3 Data;
            public readonly float Px, Id;
            public readonly Vector2 Shift;
            public readonly bool Ended;
            public readonly LabelSpec Name;

            /// <summary>What answers the pointer on the figure: its name, or the unwritten one with its branch's card.</summary>
            public readonly LabelSpec Card;

            readonly int side;
            readonly Narrow narrow;

            /// <summary>Whether it stands there on this screen, and on which side its name goes.</summary>
            public bool Here => !ScreenLayout.IsPortrait || narrow != Narrow.Out;
            public int Side => !ScreenLayout.IsPortrait ? side : narrow == Narrow.Right ? 1 : narrow == Narrow.Left ? 2 : 0;

            /// <summary>Pointing at these keeps it lit as well: the extinction that ended it, the clade it stands beside.</summary>
            public readonly IdRange EndedBy, Beside;

            public Stand(string view, string figure, Vector3 data, float px, Vector2 shift, int side, Narrow narrow, float id, bool ended, LabelSpec name, LabelSpec card, IdRange endedBy,
                IdRange beside)
            {
                EndedBy = endedBy;
                Beside = beside;
                View = view;
                Figure = figure;
                Data = data;
                Px = px;
                Shift = shift;
                this.side = side;
                this.narrow = narrow;
                Id = id;
                Ended = ended;
                Name = name;
                Card = card;
            }
        }

        /// <summary>Our own line, the inmost.</summary>
        const string Ours = "_lineage";

        static readonly Name[] Shown =
        {
            new Name("overview", On.Clade, "life", 3700, "Life begins"),

            new Name("earth", On.Clade, "life", 4100, "Life begins"),

            new Name("life", On.Clade, "life", 4000, "Life begins"),
            new Name("life", On.Clade, Ours, 2900, "Our ancestors", 15), // clear of the tour's pointer at the first complex cells
            new Name("life", On.Clade, "bacteria", 1500, "Bacteria", 16, "bacterium", 32, 2, narrow: Narrow.Left),
            new Name("life", On.Lost, "trilobites", 330, "", 0, "trilobite", 25),
            new Name("life", On.Event, "end_permian_extinction", 251.9, "The Great Dying"),
            new Name("life", On.Event, "end_cretaceous_extinction", 66, "The asteroid"),
            new Name("life", On.Lost, "dinosaurs", 100, "", 0, "tyrannosaur", 38),
            new Name("life", On.Clade, "flowering_plants", 30, "Flowers", 16, "flower", 34, 1, narrow: Narrow.Right),
            new Name("life", On.Clade, "insects", 14, "Insects", 16, "butterfly", 27, 1),
            new Name("life", On.Clade, "birds", 19, "Birds", 16, "swallow", 30, 1, narrow: Narrow.Right),
            new Name("life", On.Clade, "placentals", 12, "Mammals", 16, "whale", 32, 1, narrow: Narrow.Right),

            new Name("complex_life", On.Clade, Ours, 140, "Our ancestors", 15, tallMya: 180), // over the back of the dinosaur there
            new Name("complex_life", On.Lost, "ediacarans", 550, "", 0, "frond", 30, 0, 0.5f, 0, 14),
            new Name("complex_life", On.Lost, "trilobites", 330, "Trilobites", 16, "trilobite", 42, narrow: Narrow.Unnamed),
            new Name("complex_life", On.Lost, "armoured_fish", 384, "", 0, "armoured_fish", 32),
            new Name("complex_life", On.Lost, "dinosaurs", 122, "Dinosaurs", 18, "sauropod", 56, 1),
            new Name("complex_life", On.Lost, "ammonites", 104, "", 0, "ammonite", 34),
            new Name("complex_life", On.Event, "end_permian_extinction", 251.9, "The Great Dying"),
            new Name("complex_life", On.Event, "end_cretaceous_extinction", 66, "The asteroid"),
            new Name("complex_life", On.Clade, "flowering_plants", 28, "Flowers", 16, "flower", 42, 1, narrow: Narrow.Right),
            new Name("complex_life", On.Clade, "insects", 21, "Insects", 16, "butterfly", 34, 1),
            new Name("complex_life", On.Clade, "ray_finned_fish", 27, "Fish", 16, "fish", 34, 1),
            new Name("complex_life", On.Clade, "birds", 22, "Birds", 16, "swallow", 36, 1),
            new Name("complex_life", On.Clade, "placentals", 19, "Mammals", 16, "whale", 42, 1),

            new Name("permian_triassic", On.Event, "end_permian_extinction", 251.9, "The Great Dying", 20),
            new Name("permian_triassic", On.Clade, Ours, 238, "Our ancestors", 15),
            new Name("permian_triassic", On.Lost, "trilobites", 284, "Trilobites", 18, "trilobite", 54, 1, narrow: Narrow.Right),
            new Name("permian_triassic", On.Lost, "sea_scorpions", 279, "Sea scorpions", 16, "sea_scorpion", 50, 1, narrow: Narrow.Out),
            new Name("permian_triassic", On.Lost, "gorgonopsians", 262, "Mammals' early kin", 16, "gorgonopsian", 42, 2, 0.5f, 0, 6, Narrow.Right),
            new Name("permian_triassic", On.Clade, "seed_plants", 190, "Plants", 16, "conifer", 44, 1),
            new Name("permian_triassic", On.Clade, "insects", 181, "Insects", 16, "dragonfly", 34, 1, narrow: Narrow.Right),
            new Name("permian_triassic", On.Lost, "ammonites", 189, "Ammonites", 16, "ammonite", 38, 1),
            new Name("permian_triassic", On.Lost, "dinosaurs", 185, "Dinosaurs", 18, "sauropod", 54, 1),
            new Name("permian_triassic", On.Clade, "mammals", 215, "First mammals", 16, "shrew", 30, 2, narrow: Narrow.Right),

            new Name("mammals", On.Clade, Ours, 130, "Our ancestors", 15, tallMya: 163),
            new Name("mammals", On.Lost, "dinosaurs", 110, "Dinosaurs", 18, "sauropod", 58, 1),
            new Name("mammals", On.Lost, "ammonites", 112, "", 0, "ammonite", 36),
            new Name("mammals", On.Event, "end_cretaceous_extinction", 66, "The asteroid", 18),
            new Name("mammals", On.Clade, "flowering_plants", 28, "Flowers and grasses", 16, "flower", 42, 1, narrow: Narrow.Right),
            new Name("mammals", On.Clade, "insects", 23, "Insects", 16, "butterfly", 34, 1),
            new Name("mammals", On.Clade, "ray_finned_fish", 28, "Fish", 16, "fish", 34, 1),
            new Name("mammals", On.Clade, "birds", 25, "Birds", 16, "swallow", 38, 1),
            new Name("mammals", On.Clade, "placentals", 21, "Mammals", 18, "whale", 46, 1),
            new Name("mammals", On.Clade, "mammals", 76, "", 0, "shrew", 28, 0, 0, 0, 15),

            new Name("kpg", On.Event, "end_cretaceous_extinction", 66, "The asteroid", 20),
            new Name("kpg", On.Clade, Ours, 88, "Our ancestors", 15),
            new Name("kpg", On.Lost, "ammonites", 83, "Ammonites", 16, "ammonite", 42, 1),
            new Name("kpg", On.Lost, "dinosaurs", 77, "Dinosaurs", 18, "tyrannosaur", 70, 2, narrow: Narrow.Left),
            new Name("kpg", On.Lost, "pterosaurs", 90, "Flying reptiles", 16, "pterosaur", 44, 1, narrow: Narrow.Out),
            new Name("kpg", On.Lost, "plesiosaurs", 84, "Sea reptiles", 16, "plesiosaur", 44, 1, narrow: Narrow.Out),
            new Name("kpg", On.Clade, "flowering_plants", 47, "Flowers and trees", 16, "flower", 46, 1, narrow: Narrow.Right),
            new Name("kpg", On.Clade, "insects", 42, "Insects", 16, "butterfly", 38, 1),
            new Name("kpg", On.Clade, "ray_finned_fish", 49, "Fish", 16, "fish", 38, 1),
            new Name("kpg", On.Clade, "birds", 44, "Birds", 18, "swallow", 42, 1),
            new Name("kpg", On.Clade, "placentals", 51, "Mammals", 18, "shrew", 42, 1, narrow: Narrow.Right)
        };

        readonly List<Stand> stands = new List<Stand>();

        public IReadOnlyList<Stand> Stands => stands;

        /// <summary>Where the green line begins (data space), which "Life begins" stands beside in Early Earth; null while there is no tree.</summary>
        public static Vector3? Begins { get; private set; }

        const float FinePx = 14, CladePx = 16;

        /// <summary>A name keeps its letters so far from our own line, clear of that one's light (px at 1080p).</summary>
        const float OffOurs = 10;

        /// <summary>"Life begins" in Early Earth: so far from the beginning of the green line, which lies on the crystals of ours on a tall screen (px at 1080p).</summary>
        public static Vector2 BesideTheBeginning => new Vector2(ScreenLayout.IsPortrait ? 44 : 14, 13);

        /// <summary>The names the tour and a hover bring up.</summary>
        static readonly Color Quiet = new Color(0.82f, 0.90f, 0.84f);

        readonly ViewNames names = new ViewNames();

        public void OnFocus(ViewPreset preset) => names.OnFocus(preset);

        public void Tick(GraphContext ctx, CameraRig rig)
        {
            if (begins != null && begins.PixelOffset != BesideTheBeginning)
            {
                begins.PixelOffset = BesideTheBeginning;
                ctx.Labels.MarkDirty();
            }

            names.Tick(ctx, rig);
        }

        /// <summary>"Life begins" in Early Earth.</summary>
        LabelSpec begins;

        public void Moved(GraphContext ctx) => names.Moved(ctx);

        public void ShadeWith(Func<string, Mesh, Material, MeshRenderer> add, int queue, Color32 ground) => names.ShadeWith(add, "NamesOfLife", queue, ground);

        /// <summary>The lineage index just outside a clade and the living lineage next to it at an arc, for a branch that begins there.</summary>
        public (int place, int host)? PlaceBeside(string clade, PhyloTree tree, LifeLayer.CladeFile file, int[] nodeLineage, float[] birthU, float u)
        {
            foreach (LifeLayer.CladeDto c in file.clades)
            {
                if (c?.id != clade) continue;
                int node = NodeOf(tree, c);
                if (node < 0) return null;
                int place = LastLineage(tree, nodeLineage, node) + 1, host = place - 1;
                while (host > 0 && birthU[host] <= u) host--;
                return (place, host);
            }

            return null;
        }

        static int NodeOf(PhyloTree tree, LifeLayer.CladeDto c)
        {
            if (c?.mrca == null || c.mrca.Length == 0) return -1;
            int a = tree.FindLeaf(c.mrca[0]), b = c.mrca.Length > 1 ? tree.FindLeaf(c.mrca[1]) : a;
            return a == b ? a : tree.Mrca(a, b);
        }

        /// <summary>The outermost lineage of a clade: a clade's lineages follow one another.</summary>
        static int LastLineage(PhyloTree tree, int[] nodeLineage, int node)
        {
            while (!tree.IsLeaf(node)) node = tree.Children[node][tree.Children[node].Count - 1];
            return nodeLineage[node];
        }

        public void Register(GraphContext ctx, LifeLayer life, LifeLayer.CladeFile file, int[] pre, int[] size, bool[] onPath, int[] nodeLineage)
        {
            Leaves(ctx, life, pre);
            Clades(ctx, life, file, pre, size, onPath);
            Lost(ctx, life);
            Events(ctx, life, file);
            foreach (Name name in Shown) Show(ctx, life, file, nodeLineage, name);
        }

        /// <summary>A view's name, in the middle of what it names at its time.</summary>
        void Show(GraphContext ctx, LifeLayer life, LifeLayer.CladeFile file, int[] nodeLineage, Name name)
        {
            string key = name.On == On.Clade ? "clade:" + name.Id : name.On == On.Lost ? "lost:" + name.Id : "lifeevent:" + name.Id;
            if (!Anchors.TryGet(key, out Anchor anchor))
            {
                Debug.LogWarning($"[Why] LifeNames: '{key}' is not in the tree");
                return;
            }

            float u = DeepTime.Arc(name.Mya * 1e6), rho = 0, y = GraphStyle.LifeY;
            Vector2? upright = null; // where a tall screen has its name, if not there
            LabelSpec label = new LabelSpec
            {
                Text = name.Text, Priority = 62, SizePx = name.Px, Color = ViewNames.Bright, Align = TextAlignmentOptions.Center,
                AnchorKey = key, Ids = anchor.Ids, HandoffFade = true,
                Glance = FirstGlance.Rank(name.Text)
            };
            switch (name.On)
            {
                case On.Clade when name.Id == Ours:
                    label.Beside = OffOurs;
                    label.Priority = 55;
                    break;
                case On.Clade:
                    LifeLayer.CladeDto clade = file.clades.Find(c => c?.id == name.Id);
                    int node = NodeOf(life.Tree, clade), inner = nodeLineage[node];
                    if (inner == 0 && name.Id == "life")
                    {
                        // the trunk is a line, its name stands beside it
                        label.Beside = OffOurs;
                        if (name.View == "overview")
                        {
                            // under our own line, by the point of that moment: over it the lines of the Sun and the Earth come down (MatterBodiesLayer)
                            label.Beside = -OffOurs;
                            label.LineHalf = SpaceThread.HalfBreadth(u);
                            label.Align = TextAlignmentOptions.Left;
                            label.Room = 26;
                            y = GraphStyle.MatterY;
                        }
                        else if (name.View == "earth")
                        {
                            // at the very beginning of the line, which falls away from there
                            u = DeepTime.Arc(anchor.YearsAgo);
                            Begins = new Vector3(u, GraphStyle.LifeY, 0);
                            label.Beside = 0;
                            begins = label;
                            label.Align = TextAlignmentOptions.Left;
                        }

                        break;
                    }

                    rho = Mathf.Lerp(life.RhoAt(inner, u), life.OuterRhoOf(LastLineage(life.Tree, nodeLineage, node), u), name.Across);
                    break;
                case On.Lost:
                    for (int i = 0; i < life.Lost.Branches.Count; i++)
                    {
                        if (life.Lost.Branches[i].Id == name.Id) rho = life.LostRho(i, name.Across, u);
                    }

                    break;
                default:
                    rho = life.EdgeRho(u + 2 * MassExtinctions.Cliff);
                    label.PixelOffset = new Vector2(0, 0.9f * name.Px + 6);
                    if (name.Id == "end_cretaceous_extinction")
                    {
                        // the asteroid comes down here: its name keeps out of its way
                        label.Align = TextAlignmentOptions.Right;
                        label.PixelOffset = new Vector2(-8, 0.9f * name.Px + 4);
                    }
                    else if (name.View == "life")
                    {
                        // (its embers fly high over the rim; upright it stands further right, where it leaves the lowest step of the food pyramid its name)
                        upright = new Vector2(40, 0.9f * name.Px + 28);
                        label.PixelOffset = new Vector2(10, 0.9f * name.Px + 28);
                    }
                    else if (name.View == "complex_life")
                    {
                        // (higher still; where time runs up the screen they fly past its end)
                        upright = label.PixelOffset;
                        label.PixelOffset = new Vector2(0, 0.9f * name.Px + 44);
                    }

                    label.Priority = 66;
                    label.Ids = IdRange.Single(anchor.Ids.Min);
                    break;
            }

            label.Data = new Vector3(u, y, rho);
            bool named = !string.IsNullOrEmpty(name.Text);
            if (named) names.Own(ctx, label, name.View);
            if (named && name.Narrow is Narrow.Unnamed or Narrow.Out) names.Wide(label);
            if (named && (label.Beside > 0 || upright.HasValue))
            {
                // the clock's ring, and the figures close beside our line, leave a tall screen little room there: in two rows
                names.Wide(label);
                names.Tall(names.Own(ctx, new LabelSpec
                {
                    Text = label.Beside > 0 ? name.Text.Replace(' ', '\n') : name.Text, Priority = label.Priority, SizePx = label.SizePx, Color = label.Color, Align = label.Align, AnchorKey = key, Ids = label.Ids,
                    HandoffFade = true, Data = new Vector3(DeepTime.Arc(name.TallMya * 1e6), y, rho), Beside = 1.6f * label.Beside, PixelOffset = upright ?? default,
                    // (our line lies near the left edge of a narrow screen: a name comes in rather than stay away, but no further, or its last letters touch the line)
                    Edge = 1
                }, name.View));
            }

            if (name.Figure == null) return;
            IdRange endedBy = IdRange.Empty, beside = IdRange.Empty;
            foreach (LostBranches.Branch b in life.Lost.Branches)
            {
                if (name.On != On.Lost || b.Id != name.Id) continue;
                if (b.Extinction >= 0) endedBy = IdRange.Single(LifeLayer.DipIdBase + b.Extinction);
                if (Anchors.TryGet("clade:" + b.Beside, out Anchor clade)) beside = IdRange.Single(clade.Ids.Min);
            }

            stands.Add(new Stand(name.View, name.Figure, label.Data, name.FigurePx, name.Shift, name.Side, name.Narrow, anchor.Ids.Min, name.On == On.Lost, named ? label : null, label,
                endedBy, beside));
        }

        /// <summary>The views whose own names say it already.</summary>
        static string[] SaidIn(On on, string id, string text, string[] more = null)
        {
            List<string> views = more == null ? new List<string>() : new List<string>(more);
            foreach (Name n in Shown)
            {
                bool same = n.Text.Length > 0 && ((n.On == on && n.Id == id) || string.Equals(n.Text, text, StringComparison.OrdinalIgnoreCase));
                if (same && !views.Contains(n.View)) views.Add(n.View);
            }

            return views.ToArray();
        }

        /// <summary>The branches that ended, as anchors: a click tells what they were.</summary>
        static void Lost(GraphContext ctx, LifeLayer life)
        {
            for (int i = 0; i < life.Lost.Branches.Count; i++)
            {
                LostBranches.Branch b = life.Lost.Branches[i];
                float u = b.UEnd + 0.12f * (b.UStart - b.UEnd);
                Anchors.Register(new Anchor
                {
                    Key = "lost:" + b.Id, Label = b.Name, Blurb = b.Blurb, Level = GraphLevel.Life, YearsAgo = DeepTime.YearsAgo(u),
                    EndYearsAgo = b.EndMya * 1e6, BeganYearsAgo = b.StartMya * 1e6, Y = GraphStyle.LifeY, Rho = life.LostRho(i, 0.5f, u), Ids = b.Ids, Tier = 2
                });
            }
        }

        void Leaves(GraphContext ctx, LifeLayer life, int[] pre)
        {
            PhyloTree tree = life.Tree;
            for (int v = 0; v < tree.Count; v++)
            {
                if (!tree.IsLeaf(v) || string.IsNullOrEmpty(tree.Label[v])) continue;
                string label = tree.Label[v];
                life.Traits.TryGetValue(label, out LifeLayer.Trait tr);
                string display = tr != null && !string.IsNullOrEmpty(tr.Common) ? $"{tr.Common} ({label})" : label;
                double splitYa = tree.AgeMya[tree.Parent[v]] * 1e6;
                float u0 = DeepTime.Arc(splitYa), rho = life.NodeRho(v, u0 - 0.004f);
                Anchor a = new Anchor
                {
                    Key = "leaf:" + label,
                    Label = display,
                    Blurb = tr != null ? $"{Cap(tr.Role)} - trophic level {tr.T:0.0}" : null,
                    Level = GraphLevel.Life,
                    YearsAgo = splitYa,
                    EndYearsAgo = 0,
                    Y = GraphStyle.LifeY,
                    Rho = rho,
                    Ids = IdRange.Single(GraphIds.LifeNode(pre[v])),
                    Tier = 3
                };
                Anchors.Register(a);

                // the family's name stands where its own branch begins, where life is still visible
                bool isUs = label == LifeLayer.Us;
                if (!isUs && GraphStyle.HandoffFade(u0 - 0.004f) < 0.3f) continue;
                names.Fine(ctx, new LabelSpec
                {
                    Text = tr != null && !string.IsNullOrEmpty(tr.Common) ? tr.Common : label,
                    Data = new Vector3(u0 - 0.004f, GraphStyle.LifeY, rho),
                    Priority = isUs ? 60 : 0.2f + (tr?.T ?? 2) * 0.02f,
                    SizePx = isUs ? CladePx : FinePx,
                    Color = isUs ? GraphStyle.Text : Quiet,
                    PixelOffset = new Vector2(4, 8),
                    AnchorKey = a.Key,
                    HandoffFade = !isUs,
                    Ids = a.Ids
                }, null, null, ViewNames.VeryClose);
            }
        }

        void Clades(GraphContext ctx, LifeLayer life, LifeLayer.CladeFile file, int[] pre, int[] size, bool[] onPath)
        {
            PhyloTree tree = life.Tree;
            foreach (LifeLayer.CladeDto c in file.clades)
            {
                if (c?.mrca == null || c.mrca.Length == 0 || string.IsNullOrEmpty(c.id)) continue;
                int node = NodeOf(tree, c);
                if (node < 0)
                {
                    Debug.LogWarning($"[Why] clade '{c.id}' MRCA leaves not found: {string.Join(",", c.mrca)}");
                    continue;
                }

                // a clade is anchored at its crown (where it starts to diversify); a single leaf at its stem
                double stemYa = node == 0 ? tree.RootAgeMya * 1e6 : tree.AgeMya[tree.Parent[node]] * 1e6;
                double crownYa = tree.AgeMya[node] * 1e6;
                double ya = tree.IsLeaf(node) ? stemYa : crownYa;
                Anchor anchor = new Anchor
                {
                    Key = "clade:" + c.id,
                    Label = c.name ?? c.id,
                    Blurb = c.blurb,
                    Level = GraphLevel.Life,
                    YearsAgo = ya,
                    EndYearsAgo = 0,
                    Y = GraphStyle.LifeY,
                    Rho = life.NodeRho(node, DeepTime.Arc(ya)),
                    Ids = new IdRange(GraphIds.LifeNode(pre[node]), GraphIds.LifeNode(pre[node] + size[node] - 1)),
                    Tier = c.tier
                };
                Anchors.Register(anchor);

                bool ancestral = onPath[node];
                LabelSpec Label() => new LabelSpec
                {
                    Text = anchor.Label,
                    Data = anchor.Data,
                    // our ancestors (clades that contain us) lead; the rest of the biosphere recedes
                    Priority = (c.tier == 1 ? 40 : c.tier == 2 ? 20 : 8) + (ancestral ? 30 : 0),
                    SizePx = c.tier == 1 ? CladePx : FinePx,
                    Color = ancestral ? ViewNames.Bright : Quiet,
                    // (just before the first tetrapods the embers of a dying come down to our line)
                    PixelOffset = new Vector2(6, 13), Beside = ancestral ? OffOurs : 0, Along = c.id == "tetrapods" ? 20 : 0, Align = TextAlignmentOptions.Left,
                    AnchorKey = anchor.Key,
                    HandoffFade = c.id != "hominidae",
                    Ids = IdRange.Single(anchor.Ids.Min)
                };
                if (AncestorsIn.TryGetValue(c.id, out string[] views)) names.Wide(names.Own(ctx, Label(), views));
                names.Fine(ctx, Label(), SaidIn(On.Clade, c.id, anchor.Label, views));
            }

            // our whole lineage is always addressable
            Anchors.Register(new Anchor
            {
                Key = "clade:_lineage", Label = "Our lineage", Level = GraphLevel.Life,
                YearsAgo = tree.RootAgeMya * 1e6, EndYearsAgo = 0, Y = GraphStyle.LifeY, Rho = 0,
                Ids = new IdRange(GraphIds.LifeNode(0), GraphIds.LifeNode(life.LineagePathLength - 1)), Tier = 1
            });
        }

        /// <summary>Our own ancestors, named along the bright line.</summary>
        static readonly Dictionary<string, string[]> AncestorsIn = new Dictionary<string, string[]>
        {
            // the stations of our line, small, each where its branch begins (life_clades.json)
            ["eukaryotes"] = new[] { "life" }, ["animals"] = new[] { "life", "complex_life" }, ["vertebrates"] = new[] { "complex_life" },
            ["tetrapods"] = new[] { "complex_life" }, ["anthropoids"] = new[] { "mammals" },
            ["hominidae"] = new[] { "life", "complex_life", "mammals" }
        };

        void Events(GraphContext ctx, LifeLayer life, LifeLayer.CladeFile file)
        {
            MassExtinctions extinctions = life.Extinctions;
            foreach (LifeLayer.EventDto e in file.events)
            {
                if (e == null || string.IsNullOrEmpty(e.id)) continue;

                // a mass extinction carries its dip on the outline (and the dips nested in its window): highlighting the
                // event lights them, and its card states the loss and the recovery in the data's own measures
                int k = extinctions.IndexOf(e.id), marked = Array.IndexOf(Marked, e.id);
                Anchor a = new Anchor
                {
                    Key = "lifeevent:" + e.id,
                    Label = e.name ?? e.id,
                    Blurb = k >= 0 ? JoinBlurb(e.blurb, LossText(e)) : e.blurb,
                    Level = GraphLevel.Life,
                    YearsAgo = e.mya * 1e6,
                    EndYearsAgo = e.mya * 1e6,
                    Y = GraphStyle.LifeY,
                    Rho = -0.06f,
                    Ids = k >= 0 ? new IdRange(LifeLayer.DipIdBase + k, LifeLayer.DipIdBase + extinctions.LastNested(k))
                        : marked >= 0 ? IdRange.Single(EventIdBase + marked) : IdRange.Empty,
                    Tier = e.tier
                };
                Anchors.Register(a);

                // beside its tick under the trunk where a view names it, over the trunk where something points at it
                LabelSpec Label(bool under) => new LabelSpec
                {
                    Text = a.Label, Data = under ? a.Data : new Vector3(a.Data.x, GraphStyle.LifeY, 0), Priority = e.tier == 1 ? 30 : e.tier == 2 ? 14 : 6,
                    SizePx = FinePx, Color = Quiet, Align = under ? TextAlignmentOptions.Right : TextAlignmentOptions.Center,
                    PixelOffset = new Vector2(-6, 0), Beside = under ? 0 : OffOurs, AnchorKey = a.Key,
                    // the label brightens with its own dip: highlighting the end-Permian (whose window holds the
                    // end-Triassic's dip) lights both labels, highlighting the end-Triassic only its own
                    Ids = k >= 0 ? IdRange.Single(LifeLayer.DipIdBase + k) : a.Ids
                };
                if (EventsIn.TryGetValue(e.id, out string[] views)) names.Own(ctx, Label(e.id != "earliest_life"), views);
                if (!SaidByMatter.Contains(e.id)) names.Fine(ctx, Label(false), SaidIn(On.Event, e.id, a.Label, views));
            }
        }

        /// <summary>The turning points a view names, a few each: under the line where the first people's own line runs over it.</summary>
        static readonly Dictionary<string, string[]> EventsIn = new Dictionary<string, string[]>
        {
            ["earliest_life"] = new[] { "earth" }, ["first_hominins"] = new[] { "hominins" }, ["first_stone_tools"] = new[] { "hominins" },
            ["homo_erectus"] = new[] { "hominins" }, ["control_of_fire"] = new[] { "hominins" }, ["homo_sapiens"] = new[] { "hominins" },
            ["out_of_africa"] = new[] { "hominins", "prehistory" }, ["agriculture"] = new[] { "prehistory" }
        };

        /// <summary>Turning points the tour points at beside the one it speaks of: an id of their own lets it bring up their names.</summary>
        static readonly string[] Marked = { "ediacaran_biota", "first_forests", "tetrapods_on_land", "first_mammals" };

        const int EventIdBase = LifeLayer.DipIdBase + 99;

        /// <summary>What the red layer names as well (MatterLayer).</summary>
        static readonly HashSet<string> SaidByMatter = new HashSet<string> { "snowball_earth", "great_oxidation" };

        /// <summary>
        /// What a mass extinction's dip stands for, in the data's own measures, e.g. "Lost: 81% of marine species. Recovery:
        /// global marine diversity took 75 million years, to the Middle Jurassic." The depth of the dip is a share of
        /// species, never measured biomass, and the card says so.
        /// </summary>
        static string LossText(LifeLayer.EventDto e)
        {
            string percent = Math.Round((e.loss ?? 0) * 100).ToString("0", System.Globalization.CultureInfo.InvariantCulture);
            string text = $"Lost: {percent}% of {(string.IsNullOrEmpty(e.lossMeasure) ? "species" : e.lossMeasure)}.";
            if (!string.IsNullOrEmpty(e.recoveryMeasure)) text += $" Recovery: {e.recoveryMeasure}.";
            return text + " The tree's dip stands for this share of species, not for measured biomass.";
        }

        static string JoinBlurb(string blurb, string more) => string.IsNullOrEmpty(blurb) ? more : blurb + "\n\n" + more;

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1).Replace('_', ' ');
    }
}
