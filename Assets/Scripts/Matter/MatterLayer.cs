using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using TMPro;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Matter
{
    /// <summary>
    /// RED layer: the matter that became us, from the Big Bang (6 o'clock) clockwise to 3 o'clock, where the straight human branch
    /// leaves the circle, and on to the present. All of it lies on the clock itself, as one thread of cut plates (<see cref="SpaceThread"/>); round it space
    /// opens, blade after blade (<see cref="ExpansionGridLayer"/>). Also here: the burst of the Big Bang, the epochs along the axis, and the names of matter.
    /// </summary>
    public sealed class MatterLayer : GraphLayer
    {
        /// <summary>Resources path of matter.json (the bands of matter and the epochs).</summary>
        public const string DataPath = "Data/matter";

        /// <summary>The tier's red a shade deeper than its name: laid over black it stays red instead of turning to salmon.</summary>
        static readonly Color Strand = new Color(1f, 0.048f, 0.028f);

        // Big Bang burst
        const int BurstRays = 36;
        const float BurstIntensity = 4.5f;

        /// <summary>A ray reaches full brightness 1 / BurstIgnite of the way out.</summary>
        const float BurstIgnite = 4f;

        // epochs: ticks across the inner edge, labels inside the ring
        const float EpochRho = -0.08f;
        const float TickInner = -0.045f;
        const float TickOuter = 0.02f;

        /// <summary>Epochs closer than this arc share one spot on the clock; their labels are stacked.</summary>
        const float EpochClusterArc = 0.0015f;

        /// <summary>Vertical spacing (px at 1080p) of stacked epoch labels, and their height.</summary>
        const float EpochLabelSpacing = 27f, EpochPx = 15f;

        /// <summary>First highlight id index of the epoch ticks (after the bands).</summary>
        const int EpochIdBase = 100;

        /// <summary>Last matter id index: matter owns the ids 1..999 (<see cref="GraphIds.Matter"/>).</summary>
        const int MaxMatterIndex = 998;

        /// <summary>What the epochs are called on screen, in plain words, where their own name takes an explanation.</summary>
        static readonly Dictionary<string, string> PlainNames = new Dictionary<string, string>
        {
            ["planck_epoch"] = "Planck epoch", ["inflation"] = "Space bursts open", ["quark_epoch"] = "Quarks",
            ["hadron_epoch"] = "Protons and neutrons", ["bbn"] = "First atomic nuclei", ["matter_radiation_equality"] = "Matter outweighs light",
            ["recombination"] = "First light", ["dark_ages"] = "Dark ages", ["cosmic_noon"] = "Most stars are born",
            ["dark_energy"] = "Expansion speeds up", ["solar_nebula_collapse"] = "The cloud falls in", ["solar_system_forms"] = "The Sun lights up",
            ["moon_impact"] = "A world strikes, the Moon forms", ["oldest_rocks"] = "Oldest rocks", ["first_oceans"] = "First oceans"
        };

        /// <summary>The epochs each view names along its axis; the rest speak when the tour or a closer look asks for them.</summary>
        static readonly Dictionary<string, string[]> EpochViews = new Dictionary<string, string[]>
        {
            ["big_bang"] = new[] { "cosmos" }, ["planck_epoch"] = new[] { "cosmos" }, ["inflation"] = new[] { "cosmos" },
            ["quark_epoch"] = new[] { "cosmos" }, ["hadron_epoch"] = new[] { "cosmos" }, ["bbn"] = new[] { "cosmos" },
            ["matter_radiation_equality"] = new[] { "cosmos" }, ["recombination"] = new[] { "cosmos" }, ["first_stars"] = new[] { "cosmos" },
            ["cosmic_noon"] = new[] { "cosmos" }, ["dark_energy"] = new[] { "cosmos" }, ["solar_nebula_collapse"] = new[] { "stars" },
            ["solar_system_forms"] = new[] { "stars" }, ["earth_accretion"] = new[] { "stars" },
            ["first_oceans"] = new[] { "earth" }, ["oldest_rocks"] = new[] { "earth" }, ["ice_ages"] = new[] { "hominins" },
            ["holocene"] = new[] { "prehistory" }
        };

        /// <summary>What the chain of causes names as well, at the same moment under the axis.</summary>
        static readonly HashSet<string> SaidByCauses = new HashSet<string> { "big_bang", "solar_nebula_collapse", "solar_system_forms", "earth_accretion", "first_oceans" };

        /// <summary>What a narrow screen, where all names stand on one side of the axis, has no room for: the bodies show it, or the chain says
        /// nearly the same.</summary>
        static readonly HashSet<string> TooMany = new HashSet<string>
        {
            "cosmic_noon", "dark_energy", "solar_nebula_collapse", "solar_system_forms", "earth_accretion", "first_oceans"
        };

        static readonly HashSet<string> UnderTheAxis = new HashSet<string> { "ice_ages", "holocene", "oldest_rocks" };

        /// <summary>The name of the first stars in Cosmos ends so far from their moment (px): to the left of it, where the lines of the greatest things run to the right (<see cref="SpaceLeads"/>).</summary>
        static readonly Vector2 FirstStarsEnd = new Vector2(-17, 39);

        /// <summary>No name on our own line for gas and galaxies that never became us (the blades of space say what is far, <see cref="SpaceShells"/>), nor a second one for the first stars, which their moment names.</summary>
        static readonly HashSet<string> NotOnOurLine = new HashSet<string> { "intergalactic_gas", "laniakea", "virgo_supercluster", "local_group", "first_stars" };

        /// <summary>What the green layer names as well, and the views in which it does.</summary>
        static readonly Dictionary<string, string[]> SaidByLife = new Dictionary<string, string[]>
        {
            ["great_oxidation"] = new[] { "life" }, ["great_dying"] = new[] { "life", "complex_life", "permian_triassic", "mammals" },
            ["chicxulub"] = new[] { "life", "complex_life", "mammals", "kpg" }
        };

        /// <summary>Persistent glow of our lineage.</summary>
        const float LineageGlow = 1.4f;

        public override int Order => 5;
        public override IEnumerable<string> RequiredTexts => new[] { DataPath };

        /// <summary>The layout (read-only once prepared); null if matter.json is missing.</summary>
        public MatterLayout Layout { get; private set; }

        readonly SpaceThread thread = new SpaceThread();
        LineMeshBuilder burst, ticks;
        Material burstMat, tickMat;
        float emphasis = -1, told = 1;
        readonly ViewNames names = new ViewNames();

        /// <summary>How fast (per second) the red layer eases to a view's matter emphasis.</summary>
        const float EmphasisSpeed = 1.6f;

        /// <summary>The share of its light our thread keeps at zero emphasis (the blades dim fully).</summary>
        const float LineEmphasisFloor = 0.5f;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            MatterFile file = MatterFile.Parse(ctx.Text(DataPath), out string error);
            if (file == null)
            {
                Debug.LogWarning("[Why] MatterLayer: " + error);
                return;
            }

            MatterLayout layout = MatterLayout.Build(file);
            if (layout.IsEmpty)
            {
                Debug.LogWarning("[Why] MatterLayer: matter.json has no items");
                return;
            }

            burst = new LineMeshBuilder(1_000);
            ticks = new LineMeshBuilder(200);
            thread.Prepare(layout);
            BuildBurst(layout);
            List<EpochMark> marks = PlaceEpochs(layout, file);
            BuildEpochTicks(marks);

            RegisterItems(ctx, layout);
            RegisterEpochs(ctx, marks);

            Layout = layout;
            ctx.Share("matter.layer", this);
            Debug.Log($"[Why] MatterLayer.Prepare {sw.ElapsedMilliseconds} ms: {layout.Bands.Count} bodies, {marks.Count} epochs");
        }

        /// <summary>
        /// A radiant burst at 6 o'clock where the clock and every band begin. Rays are laid out in world
        /// units around the Big Bang (converted to arc with the circle's own scale, so they stay round).
        /// </summary>
        void BuildBurst(MatterLayout layout)
        {
            System.Random rng = new System.Random(13787);
            float u0 = layout.BigBangArc;
            float arcPerUnit = 1f / GraphWarp.BasePath.SigmaPerArc;
            List<LinePoint> pts = new List<LinePoint>(8);
            for (int k = 0; k < BurstRays; k++)
            {
                float theta = 2f * Mathf.PI * (k + 0.6f * (float)rng.NextDouble()) / BurstRays;
                float length = 0.05f + 0.35f * Mathf.Pow((float)rng.NextDouble(), 2f);
                pts.Clear();
                const int steps = 6;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float r = length * (0.04f + 0.96f * t);
                    Vector3 p = new Vector3(u0 + r * Mathf.Cos(theta) * arcPerUnit, GraphStyle.MatterY,
                        r * Mathf.Sin(theta));
                    float fade = 1 - t;
                    // rays ignite just off the center: dozens of additive rays piled up at one point would
                    // saturate every channel and bloom into a white blob instead of a red burst
                    float ignite = Mathf.Clamp01(t * BurstIgnite);
                    pts.Add(new LinePoint(p, Tint(ignite * fade * fade), 0.5f + 1.7f * fade, 0, BurstIntensity));
                }

                burst.AddPolyline(pts, layout.BurstId);
            }
        }

        /// <summary>Where an epoch sits on the clock, its highlight ids and its label offset.</summary>
        sealed class EpochMark
        {
            public MatterEpoch Epoch;
            public float U;
            public IdRange Ids;
            public bool AtBigBang;
            public float LabelOffsetY;
        }

        /// <summary>
        /// Epochs the clock cannot separate (the first moments after the Big Bang, the birth of the solar
        /// system) share one spot: their labels are stacked in time order instead of hiding each other.
        /// </summary>
        static List<EpochMark> PlaceEpochs(MatterLayout layout, MatterFile file)
        {
            List<EpochMark> marks = new List<EpochMark>(file.Epochs.Count);
            // epoch ids follow the band ids (never overlapping them) and stay inside the matter range
            int idBase = Math.Max(EpochIdBase, layout.AllIds.Max - GraphIds.MatterBase + 1);
            for (int e = 0; e < file.Epochs.Count; e++)
            {
                MatterEpoch epoch = file.Epochs[e];
                float u = DeepTime.Arc(epoch.Ya);
                bool atBigBang = layout.BigBangArc - u < EpochClusterArc;
                int id = idBase + e <= MaxMatterIndex ? GraphIds.Matter(idBase + e) : GraphIds.None;
                marks.Add(new EpochMark
                {
                    Epoch = epoch,
                    U = u,
                    AtBigBang = atBigBang,
                    Ids = IdRange.Single(atBigBang ? layout.BurstId : id)
                });
            }

            List<EpochMark> sorted = new List<EpochMark>(marks);
            sorted.Sort((a, b) =>
            {
                int c = b.U.CompareTo(a.U);
                return c != 0 ? c : (a.Epoch.AfterBigBangYears ?? 0).CompareTo(b.Epoch.AfterBigBangYears ?? 0);
            });

            for (int start = 0; start < sorted.Count;)
            {
                int end = start + 1;
                while (end < sorted.Count && sorted[end - 1].U - sorted[end].U < EpochClusterArc) end++;
                int count = end - start;
                for (int k = 0; k < count; k++) sorted[start + k].LabelOffsetY = EpochLabelSpacing * (count - 1 - k);
                start = end;
            }

            return marks;
        }

        void BuildEpochTicks(List<EpochMark> marks)
        {
            foreach (EpochMark mark in marks)
            {
                if (mark.AtBigBang) continue; // the burst marks these
                int tier = Mathf.Clamp(mark.Epoch.Tier, 1, 3);
                float alpha = tier == 1 ? 0.7f : tier == 2 ? 0.5f : 0.35f;
                ticks.AddSegment(new Vector3(mark.U, GraphStyle.MatterY, TickInner),
                    new Vector3(mark.U, GraphStyle.MatterY, TickOuter), Tint(alpha), 1.2f, 0, mark.Ids.Min, 1.3f);
            }
        }

        void RegisterItems(GraphContext ctx, MatterLayout layout)
        {
            // the universe: anchored at the Big Bang; its gas and every body where they began
            MatterItem root = layout.Root;
            Anchors.Register(new Anchor
            {
                Key = "matter:" + root.Id, Label = root.DisplayName, Blurb = root.Blurb, Level = GraphLevel.Matter,
                YearsAgo = root.StartYa, EndYearsAgo = Math.Max(0, root.EndYa), Y = GraphStyle.MatterY, Rho = 0,
                Ids = layout.AllIds, Tier = 1
            });
            if (layout.Gas != null) Register(ctx, layout, layout.Gas, layout.IdsOf(layout.Gas), IdRange.Single(layout.GasId), root.Blurb, 2, 16);
            foreach (MatterBand band in layout.Bands)
            {
                if (band.IsRootHome) continue;
                string density = MatterLayout.DensityText(band.OwnDensity, false);
                string blurb = density == null ? band.Item.Blurb : (band.Item.Blurb + " Average density here: about " + density.TrimStart('~') + ".").TrimStart();
                Register(ctx, layout, band.Item, band.Ids, IdRange.Single(band.Id), blurb, band.InPath ? 1 : 2, band.IsHomeNow ? 46 : band.InPath ? 36 : 16);
            }

            // the whole lineage, for the director
            List<string> whole = new List<string>(layout.Path.Count);
            foreach (MatterItem item in layout.Path) whole.Add(item.DisplayName);
            Anchors.Register(new Anchor
            {
                Key = "matter:_lineage", Label = "Our cosmic lineage",
                Blurb = "The matter that became us: " + string.Join(", then ", whole) + ".",
                Level = GraphLevel.Matter, YearsAgo = root.StartYa, EndYearsAgo = 0, Y = GraphStyle.MatterY, Rho = 0,
                Ids = layout.PathIds, Tier = 1
            });
        }

        /// <summary>
        /// An item's anchor, on our own line where it began, and its name there: shown while it is pointed at and up close, not
        /// in the views where the icon itself stands (<see cref="MatterBodiesLayer"/> names it there).
        /// </summary>
        void Register(GraphContext ctx, MatterLayout layout, MatterItem item, IdRange ids, IdRange nameIds, string blurb, int tier, float priority)
        {
            Anchor a = new Anchor
            {
                Key = "matter:" + item.Id, Label = item.DisplayName, Blurb = blurb, Level = GraphLevel.Matter,
                YearsAgo = item.StartYa, EndYearsAgo = Math.Max(0, item.EndYa), Y = GraphStyle.MatterY, Ids = ids, Tier = tier
            };
            Anchors.Register(a);
            if (NotOnOurLine.Contains(item.Id)) return;
            names.Bare(names.Fine(ctx, new LabelSpec
            {
                Text = a.Label, Data = new Vector3(Mathf.Max(a.U, GraphStyle.HandoffFadeStartArc), GraphStyle.MatterY, 0), Priority = priority, SizePx = tier == 1 ? 15 : 14, Color = tier == 1 ? GraphStyle.Text : Quiet,
                Align = TextAlignmentOptions.Left, PixelOffset = new Vector2(6, 8), AnchorKey = a.Key, HandoffFade = true, Ids = nameIds, Plate = OnTheLine
            }, MatterBodiesLayer.StandsIn(item.Id)));
        }

        /// <summary>What a name stands on that comes from close by: there our own line is broad and bright, and the name lies on it.</summary>
        static readonly Color OnTheLine = new Color(0.012f, 0.009f, 0.011f, 0.95f);

        /// <summary>Text a step back from the names, still easy to read over the fan.</summary>
        static readonly Color Quiet = new Color(0.82f, 0.82f, 0.85f);

        void RegisterEpochs(GraphContext ctx, List<EpochMark> marks)
        {
            foreach (EpochMark mark in marks)
            {
                MatterEpoch e = mark.Epoch;
                int tier = Mathf.Clamp(e.Tier, 1, 3);
                Anchor a = new Anchor
                {
                    Key = "epoch:" + e.Id, Label = e.DisplayName, Blurb = e.Blurb, Level = GraphLevel.Matter,
                    YearsAgo = e.Ya, EndYearsAgo = e.Ya, Y = GraphStyle.MatterY, Rho = EpochRho, Ids = mark.Ids,
                    Tier = tier
                };
                Anchors.Register(a);

                // moments the clock cannot resolve say how long after the Big Bang they happened
                double after = e.AfterBigBangYears ?? 0;
                string name = PlainNames.TryGetValue(e.Id, out string plain) ? plain : a.Label;
                bool ladder = mark.AtBigBang;
                // (the first stars, the ladder's last row: their time is a model's, nobody has seen them)
                bool foot = e.Id == "first_stars";
                string plainly = name;
                if ((ladder || foot) && after > 0) name += "  <color=#CF8570>" + (foot ? "\u2248 " : "") + SinceBigBang(after) + "</color>";
                bool first = e.Id == "big_bang";
                if (first)
                {
                    names.Own(ctx, new LabelSpec
                    {
                        // (to the right of its point and under it: there the clock's face is empty; the lines of the greatest things come from the left)
                        Text = name, Data = new Vector3(mark.U, GraphStyle.MatterY, 0), Priority = 58, SizePx = EpochPx + 1, Color = GraphStyle.Text,
                        Align = TextAlignmentOptions.Left, PixelOffset = BesideTheBang, Room = 20, AnchorKey = a.Key, Ids = a.Ids, Plate = OnTheLine, Glance = FirstGlance.Rank(name)
                    }, "overview");
                }

                // the first moments stand in a ladder beside the Big Bang; every later one over its tick on the axis, or under it
                // in the views where life's and our own line run close above
                bool under = UnderTheAxis.Contains(e.Id);
                LabelSpec Label() => new LabelSpec
                {
                    Text = name, Data = new Vector3(mark.U, GraphStyle.MatterY, ladder || under ? EpochRho : TickOuter),
                    Priority = first ? 58 : tier == 1 ? 34 : tier == 2 ? 26 : 20, SizePx = first ? EpochPx + 2 : under ? 14 : EpochPx,
                    Color = first ? GraphStyle.Text : Quiet, Align = ladder || under || foot ? TextAlignmentOptions.Right : TextAlignmentOptions.Left,
                    PixelOffset = ladder ? new Vector2(-10, mark.LabelOffsetY + LadderFoot) : foot ? FirstStarsEnd : default, Beside = ladder || foot ? 0 : under ? -6 : 8,
                    LineHalf = SpaceThread.HalfBreadth(mark.U), AnchorKey = a.Key, Ids = a.Ids
                };
                // a press brings the moment's card, with the law that was at work
                LabelSpec Pressed(LabelSpec spec)
                {
                    // (the first moments all lie 13.8 billion years back: what tells them apart is how soon after the beginning they came)
                    if (!first) spec.OnClick = () => MomentCard.Open(e.Id, spec, (ladder || foot) && after > 0 ? SinceBigBang(after) + " after the Big Bang" : null);
                    return spec;
                }
                bool shown = EpochViews.TryGetValue(e.Id, out string[] views);
                LabelSpec label = shown ? names.Own(ctx, Pressed(Label()), views) : null;
                if (TooMany.Contains(e.Id)) names.Wide(label);
                if (SaidByCauses.Contains(e.Id)) names.InTour(label);
                if (ladder) label ??= names.Fine(ctx, Pressed(Label()), null, "cosmos");
                if (ladder || foot) names.Bare(label);
                if (!ladder)
                {
                    LabelSpec near = Label();
                    near.Text = plainly;
                    near.Plate = OnTheLine;
                    if (foot)
                    {
                        // (no ladder there: on the inner side of our own line, clear of its crystals however near one comes)
                        near.Data = new Vector3(mark.U, GraphStyle.MatterY, 0);
                        near.PixelOffset = default;
                        near.Beside = -8;
                    }

                    names.Bare(names.Fine(ctx, Pressed(near), SaidByLife.TryGetValue(e.Id, out string[] life) ? life : views));
                }
            }
        }

        /// <summary>The ladder begins this far over the axis (px), clear of the axis's own first mark.</summary>
        const float LadderFoot = 42;

        /// <summary>The Big Bang's name in "Everything" (px).</summary>
        public static readonly Vector2 BesideTheBang = new Vector2(13, -21);

        /// <summary>Time after the Big Bang for a label, e.g. "10^-36 s", "3 min", "380,000 years".</summary>
        static string SinceBigBang(double years)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            double seconds = years * 3.15576e7;
            if (seconds < 0.1) return "10" + SpaceLod.Raised(Math.Round(Math.Log10(seconds)).ToString("0", c)) + " s";
            if (seconds < 120) return seconds.ToString(seconds < 10 ? "0.#" : "0", c) + " s";
            if (seconds < 7200) return (seconds / 60).ToString("0", c) + " min";
            if (seconds < 172800) return (seconds / 3600).ToString("0", c) + " hours";
            if (years < 1) return (seconds / 86400).ToString("0", c) + " days";
            if (years < 1e6) return years.ToString("#,0", c) + " years";
            return (years / 1e6).ToString("0.#", c) + " million years";
        }

        public override void Upload(GraphContext ctx)
        {
            if (burst == null) return;
            names.ShadeWith(AddMesh, "NamesOfMatter", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);

            thread.Build(AddMesh);
            burstMat = Lines("MatterBurst", burst, 2);
            tickMat = Lines("MatterTicks", ticks);
            Highlighter.SetPersistent("matter", new[] { (Layout.PathIds, LineageGlow) });
            burst = ticks = null;
        }

        void OnDestroy() => thread.Destroy();

        /// <summary>A mesh of lines; <paramref name="leads"/>: how they grow in the opening (0 by their ids, 2 out of the Big Bang).</summary>
        Material Lines(string name, LineMeshBuilder builder, float leads = 0)
        {
            Material m = MoteMaterials.Strands(GraphMaterials.QueueMatter + 1);
            if (m == null) return null;
            m.SetColor("_Color", Strand);
            m.SetFloat("_Flow", 1.1f);
            m.SetFloat("_Leads", leads);
            GraphMaterials.FadeBeforeHumanBranch(m);
            AddMesh(name, builder.ToMesh(name), m);
            return m;
        }

        public override void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (burstMat == null || rig == null) return;
            SpaceLaw.Tick();
            names.Tick(ctx, rig);

            // emphasis: life-focused views dim the red layer, unless the director points at matter
            float target = 1f;
            GraphRoot root = GraphRoot.Instance;
            if (root != null && root.CurrentPreset != null) target = root.CurrentPreset.MatterEmphasis;
            if (Layout != null && Highlighter.IsHighlighted(Layout.AllIds)) target = 1f;
            float next = emphasis < 0 ? target : Mathf.MoveTowards(emphasis, target, GraphTime.Delta * EmphasisSpeed);
            float named = Mathf.MoveTowards(told, GraphReveal.On ? 0 : 1, GraphTime.Delta * EmphasisSpeed);
            float preBang = GraphReveal.On ? Mathf.Clamp01(GraphReveal.Front / 0.12f) : 1f;
            // our thread dims less than the blades: it stays readable (hidden before Big Bang ignition so E8 stands pure on black)
            thread.Tick(Mathf.Lerp(LineEmphasisFloor, 1f, next) * preBang);
            float line = Mathf.Lerp(LineEmphasisFloor, 1f, next);
            // (where matter has no say, in "The rules", our line begins at one point)
            GraphMaterials.SetAlpha(burstMat, line * Mathf.Clamp01(next * 10) * preBang);
            if (Mathf.Abs(next - emphasis) < 1e-3f && named == told) return;
            emphasis = next;
            told = named;
            GraphMaterials.SetAlpha(tickMat, line * told); // the marks of the epochs come with their names, after the opening
        }

        static Color32 Tint(float alpha) => new Color32(255, 255, 255, (byte)Mathf.Clamp(alpha * 255f, 0, 255));
    }
}
