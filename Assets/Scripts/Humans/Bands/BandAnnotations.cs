using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;

namespace Why.Humans.Bands
{
    /// <summary>
    /// Anchors and labels of the civilization streams (worker thread): "civ:&lt;id&gt;" for every stream,
    /// "civ:humanity" for prehistoric Homo sapiens, "civ:_lineage" for our path along the inner edge, and
    /// "war:&lt;id&gt;" for every war. The streams' names inside their bands are <see cref="StreamNames"/>.
    /// <para>The views of the streams across the layer (<see cref="StreamViews.Named"/>) also name the axis across them and
    /// the states alive now, at the present edge on dark plates, and mark where the Histomap's widths hand over to shares
    /// of world GDP: seen at an angle, the layer's west-to-east width otherwise reads as a rise in rank. Where the time axis
    /// ends a mark leads on into the present (<see cref="PresentDoor"/>).</para>
    /// </summary>
    public static class BandAnnotations
    {
        // the present edge's plates: the axis first, then the states (and the seam) as the view makes room
        const float AxisPriority = 92f;
        const float StatePriority = 72f;
        const float SeamPriority = 64f;
        const float DoorPriority = 91f;

        /// <summary>The way on: brighter than the names around it, in the light that marks now on the time track.</summary>
        static readonly Color DoorColor = new Color(0.80f, 0.89f, 1f);

        /// <summary>
        /// Near opaque: the plates stand over the brightest marks (the stream mass, the Now post's white line), and at 0.75
        /// a third of those additive lines still crossed the letters.
        /// </summary>
        static readonly Color PlateColor = new Color(0.02f, 0.027f, 0.047f, 0.92f);

        /// <summary>
        /// The United States' name stands right of its band's end like every state's, or below the Now label, which stands
        /// beside the end of this westernmost band in most views (px at 1080p; 31 clears Now's plate by about 3 px in the
        /// tour's close view of the present, where 29 left under one).
        /// </summary>
        static readonly Vector2 UsName = new Vector2(10, 0), UsNameLower = new Vector2(10, -31);

        static readonly Vector2[] UsNameFallbacks = { UsNameLower };

        /// <summary>
        /// The places of the way on into the present: where the time axis ends, on its line, as if time went on there; a line
        /// lower where WEST stands beside that end (the civilizations view).
        /// </summary>
        static readonly Vector2 DoorMark = new Vector2(18, 0);

        static readonly Vector2[] DoorFallbacks = { new Vector2(18, -26), new Vector2(18, -52) };

        /// <summary>
        /// More places where WEST shows, on its right: on a portrait screen the readout stands right under the axis's end (the
        /// civilizations view) or over it (the modern era). Two for each, as WEST stands under that end or beside it. The last
        /// three are for a picture in which time ends at the screen's right edge: over the axis, before its end.
        /// </summary>
        static readonly Vector2[] DoorFallbacksByWest =
        {
            DoorFallbacks[0], DoorFallbacks[1], new Vector2(28, -9), new Vector2(72, -9), new Vector2(20, 40), new Vector2(56, 40),
            new Vector2(-110, 24), new Vector2(-138, 20), new Vector2(-152, 42)
        };

        /// <summary>Last year the Histomap (Sparks 1931) gives widths; the extension's shares of world GDP start in 1949.</summary>
        const double HistomapLastYear = 1924, GdpFirstYear = 1949;

        /// <summary>A stream's names through time (civilizations.json "names"), for the people of a year and the present edge.</summary>
        static Dictionary<string, (double from, string name)[]> periods = new Dictionary<string, (double, string)[]>();

        sealed class NamesFile
        {
            public List<NamesDto> civs = new List<NamesDto>();
        }

        sealed class NamesDto
        {
            public string id;
            public List<PeriodDto> names;
        }

        sealed class PeriodDto
        {
            public double from;
            public string name;
        }

        /// <summary>
        /// What a stream was called in a year: its own name until the first of its later names begins. One stream runs
        /// from the Holy Roman Empire to Germany, another through the Soviet Union, and a person of 1914 belongs to the
        /// state of 1914.
        /// </summary>
        public static string NameAt(Civ c, double year)
        {
            if (c == null) return null;
            string name = c.Name;
            if (c.Id != null && periods.TryGetValue(c.Id, out (double from, string name)[] list))
            {
                foreach ((double from, string n) in list)
                {
                    if (year >= from) name = n;
                }
            }

            return name;
        }

        /// <summary>Reads the streams' later names from civilizations.json (worker thread; unknown or missing names keep the stream's own).</summary>
        public static void ReadNames(string civilizationsJson)
        {
            Dictionary<string, (double, string)[]> map = new Dictionary<string, (double, string)[]>();
            try
            {
                NamesFile file = JsonConvert.DeserializeObject<NamesFile>(civilizationsJson ?? "{}");
                foreach (NamesDto c in file?.civs ?? new List<NamesDto>())
                {
                    if (c?.id == null || c.names == null || c.names.Count == 0) continue;
                    List<(double, string)> list = new List<(double, string)>();
                    foreach (PeriodDto p in c.names)
                    {
                        if (p != null && !string.IsNullOrWhiteSpace(p.name)) list.Add((p.from, p.name));
                    }

                    list.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                    map[c.id] = list.ToArray();
                }
            }
            catch (JsonException e)
            {
                Debug.LogWarning("[Why] BandAnnotations: the streams' later names were not read (" + e.Message + ")");
            }

            periods = map;
        }

        /// <summary>The labels that only some views show, hidden until then.</summary>
        public sealed class ViewLabels
        {
            /// <summary>WEST and EAST, in the views of the streams: the ends of the axis across them.</summary>
            public readonly List<LabelSpec> Axis = new List<LabelSpec>();

            /// <summary>The states alive now, in the same views: beside the present edge, and for a tall screen, which ends there, before it.</summary>
            public readonly List<LabelSpec> Edge = new List<LabelSpec>(), TallEdge = new List<LabelSpec>();

            /// <summary>How many people lived, in the view of all civilizations.</summary>
            public readonly List<LabelSpec> People = new List<LabelSpec>();

            /// <summary>What the widths are measured by, where that changes in the view.</summary>
            public readonly List<LabelSpec> Measure = new List<LabelSpec>();

            /// <summary>The wars, from close by or when one is pointed at.</summary>
            public readonly List<LabelSpec> Wars = new List<LabelSpec>();

            /// <summary>How many men a war left missing, at the bite in the stream's edge, where one is near enough to see it; and its rim there.</summary>
            public readonly List<(LabelSpec Label, Vector3 Rim)> Missing = new List<(LabelSpec, Vector3)>();

            /// <summary>The first measure's place over the time axis, and over the streams' outer edge for a view with no room there.</summary>
            public Vector3 MeasureOnAxis, MeasureOverStreams;

            public void PlaceMeasure(bool tall, string view)
            {
                if (Measure.Count == 0) return;
                bool all = view == "civilizations", over = tall && all;
                Measure[0].Data = over ? MeasureOverStreams : MeasureOnAxis;
                // (with all streams in view the one of the United States dips toward the axis just there)
                Measure[0].PixelOffset = over ? new Vector2(-30, 60) : new Vector2(all ? -46 : 0, MeasureOverAxis);
            }

            /// <summary>Stands WEST beside its end of the axis, or under it on a tall screen, which ends there: in the modern era under time's own line as well, which runs close to that end.</summary>
            public void PlaceWest(bool tall, string view) => Axis[0].PixelOffset = !tall ? ByWestEnd : view == "modern" ? UnderTime : view == "present" ? ByThePost : UnderWestEnd;
        }

        /// <summary>WEST's places at its end of the axis (px at 1080p): clear of the time axis, which ends right there.</summary>
        static readonly Vector2 ByWestEnd = new Vector2(47, -10), UnderWestEnd = new Vector2(-20, -40), UnderTime = new Vector2(-20, -63), ByThePost = new Vector2(26, -70);

        const double Tier1Share = 0.12;

        /// <summary>Calendar years at which the outer edge says how many people lived.</summary>
        static readonly double[] PeopleYears = { 1, 1000, 1500, 1800, 1950 };

        const float PeoplePriority = 58f;

        /// <summary>How far over the time axis the measure of the widths stands (px at 1080p): between the axis and the streams.</summary>
        const float MeasureOverAxis = 26f;

        // wars: priority around 6, a little higher for deadlier wars
        const float WarPriorityBase = 4f;
        const float WarPriorityPerDecade = 0.4f;
        const float WarLabelSize = 14f;
        static readonly Color WarPlate = new Color(0.008f, 0.016f, 0.05f, 0.6f);

        /// <summary>Registers every anchor and label; returns the labels only some views show.</summary>
        public static ViewLabels Register(GraphContext ctx, HumanWorld world, BandGeometry geometry)
        {
            foreach (StreamInfo s in geometry.Streams) RegisterStream(world, s);
            RegisterLineage();
            ViewLabels labels = new ViewLabels();
            foreach (WarInfo w in geometry.Wars) labels.Wars.Add(RegisterWar(ctx, world, w));
            foreach ((Vector3 rim, Vector3 edge, float share) in geometry.Missing) labels.Missing.Add((Missing(ctx, edge, share), rim));
            RegisterPresentEdge(ctx, world, labels);
            TakeAxis(world, labels);
            foreach (LabelSpec wide in labels.Edge) labels.TallEdge.Add(Tall(ctx, wide));
            RegisterPeople(ctx, world, labels.People);
            return labels;
        }

        /// <summary>The words at a bite: how many of every hundred men the wars have left missing there, as the model has it.</summary>
        static LabelSpec Missing(GraphContext ctx, Vector3 edge, float share)
        {
            LabelSpec label = new LabelSpec
            {
                Text = $"\u2248 {Mathf.RoundToInt(100 * share)} of 100 men missing",
                Data = edge,
                Priority = PeoplePriority,
                SizePx = 15f,
                Color = GraphStyle.Text,
                Align = TextAlignmentOptions.Left,
                PixelOffset = new Vector2(16, 16),
                Fallbacks = MissingPlaces,
                Inset = 24,
                Plate = PlateColor,
                Undimmed = true,
                Hidden = true
            };
            ctx.Labels.Add(label);
            return label;
        }

        // the last two stand before the bite, for one at the screen's right edge
        static readonly Vector2[] MissingPlaces = { new Vector2(60, 22), new Vector2(120, 26), new Vector2(16, 36), new Vector2(200, 40), new Vector2(-190, 22), new Vector2(-190, 40) };

        /// <summary>The way on where the branch ends: the marker that opens the frontier (the HUD hides it there).</summary>
        public static LabelSpec PresentDoor { get; private set; }

        /// <summary>
        /// Gives the way on its places by WEST in the views that name the axis across the streams; in others the last of them
        /// would put it on the branch itself. True when they changed.
        /// </summary>
        public static bool PlaceDoor()
        {
            string view = GraphRoot.Instance != null ? GraphRoot.Instance.CurrentPreset?.Id : null;
            if (PresentDoor == null || view == null) return false;
            Vector2[] places = view == "civilizations" || view == "modern" || view == "present" || view == "smv" ? DoorFallbacksByWest : DoorFallbacks;
            if (PresentDoor.Fallbacks == places) return false;
            PresentDoor.Fallbacks = places;
            return true;
        }

        /// <summary>
        /// The present edge of the layer: WEST at its inner side and EAST at its outer one, each state alive now at its
        /// band (by today's name), the seam where the Histomap hands over to shares of world GDP, and the way on into the
        /// present (<see cref="PresentDoor"/>).
        /// </summary>
        static void RegisterPresentEdge(GraphContext ctx, HumanWorld world, ViewLabels labels)
        {
            List<LabelSpec> widthLabels = labels.Edge, measure = labels.Measure;
            double year = world.NowYear - 0.5;
            float u = DeepTime.Arc(world.NowYear - year), outer = HumanWorld.HumanRho0 + world.LayerWidth(year);
            void Add(LabelSpec spec, bool widthViewsOnly)
            {
                spec.Hidden = widthViewsOnly;
                ctx.Labels.Add(spec);
                if (widthViewsOnly) widthLabels.Add(spec);
            }

            // WEST hangs on the Now post, under the floor: low enough to clear the tour's target ring on the "now" anchor
            Add(Edge("WEST", new Vector3(u, GraphStyle.HumansY, HumanWorld.HumanRho0), new Vector2(0, -28)), true);
            Add(Edge("EAST", new Vector3(u, GraphStyle.HumansY, outer), new Vector2(0, 16)), true);
            foreach (Civ c in world.Civs)
            {
                if (!c.Extant || c == world.Humanity || !world.TryBand(c, year, out float lo, out float hi)) continue;
                bool us = c.Id == "united_states";
                Add(new LabelSpec
                {
                    Text = NameAt(c, year),
                    Plate = PlateColor,
                    Data = new Vector3(u, GraphStyle.HumansY, 0.5f * (lo + hi)),
                    Priority = StatePriority + 10f * Mathf.Clamp01((hi - lo) / Mathf.Max(outer, 1e-3f)),
                    SizePx = 16f,
                    Color = GraphStyle.Text,
                    Align = TextAlignmentOptions.Left,
                    PixelOffset = us ? UsName : new Vector2(10, 0),
                    Fallbacks = us ? UsNameFallbacks : null,
                    AnchorKey = "civ:" + c.Id
                }, true);
                if (us)
                {
                    Add(PresentDoor = new LabelSpec
                    {
                        Text = "The present \u203A",
                        Plate = PlateColor,
                        Data = new Vector3(0, Axis.TimeAxisLayer.AxisY, Axis.TimeAxisLayer.RingRho),
                        Priority = DoorPriority,
                        SizePx = 17f,
                        Color = DoorColor,
                        Align = TextAlignmentOptions.Left,
                        PixelOffset = DoorMark,
                        Fallbacks = DoorFallbacks,
                        Glance = FirstGlance.Rank("The present"),
                        OnClick = () => GraphRoot.Instance.Focus("frontier")
                    }, false);
                }
            }

            // the seam: each measure is named up to its year, and from its year, just over the time axis
            void Measure(string text, double at, TextAlignmentOptions align)
            {
                LabelSpec spec = new LabelSpec
                {
                    Text = text,
                    Data = new Vector3(DeepTime.Arc(world.NowYear - at), Axis.TimeAxisLayer.AxisY, Axis.TimeAxisLayer.RingRho),
                    Priority = SeamPriority,
                    SizePx = 14f,
                    Color = GraphStyle.TextDim,
                    Align = align,
                    PixelOffset = new Vector2(0, MeasureOverAxis),
                    Undimmed = true,
                    Hidden = true
                };
                ctx.Labels.Add(spec);
                measure.Add(spec);
            }

            Measure("width: the Histomap of 1931\nit leaves out most of Africa, the Americas and Oceania", HistomapLastYear, TextAlignmentOptions.Right);
            Measure("width: share of world GDP", GdpFirstYear, TextAlignmentOptions.Left);
            labels.MeasureOnAxis = measure[0].Data;
            labels.MeasureOverStreams = new Vector3(measure[0].Data.x, GraphStyle.HumansY, HumanWorld.HumanRho0 + world.LayerWidth(HistomapLastYear));
        }

        /// <summary>How many people lived, along the layer's outer edge: the whole layer widens with them.</summary>
        static void RegisterPeople(GraphContext ctx, HumanWorld world, List<LabelSpec> peopleLabels)
        {
            foreach (double year in PeopleYears)
            {
                LabelSpec label = new LabelSpec
                {
                    Text = Domination.Stratum.InWords(world.WorldPopulation(year)) + " people on Earth",
                    Data = new Vector3(DeepTime.Arc(world.NowYear - year), GraphStyle.HumansY, HumanWorld.HumanRho0 + world.LayerWidth(year)),
                    Priority = PeoplePriority,
                    SizePx = 14f,
                    Color = Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.4f),
                    Align = TextAlignmentOptions.Right,
                    PixelOffset = new Vector2(0, 14),
                    Hidden = true
                };
                ctx.Labels.Add(label);
                peopleLabels.Add(label);
            }
        }

        /// <summary>How far the axis across the streams runs past them at the present edge (rho).</summary>
        public const float AxisOverhang = 0.12f;

        /// <summary>The axis across the streams at the present edge: its western and its eastern end (data space).</summary>
        public static Vector3[] AxisEnds(HumanWorld world)
        {
            float u = DeepTime.Arc(0.5);
            return new[]
            {
                new Vector3(u, GraphStyle.HumansY, HumanWorld.HumanRho0 - AxisOverhang),
                new Vector3(u, GraphStyle.HumansY, HumanWorld.HumanRho0 + world.LayerWidth(world.NowYear) + AxisOverhang)
            };
        }

        /// <summary>WEST and EAST, the first two names of the present edge, move to the ends of the axis that is drawn there.</summary>
        static void TakeAxis(HumanWorld world, ViewLabels labels)
        {
            Vector3[] ends = AxisEnds(world);
            for (int i = 0; i < ends.Length; i++)
            {
                labels.Edge[i].Data = ends[i];
                labels.Axis.Add(labels.Edge[i]);
            }

            labels.Edge.RemoveRange(0, ends.Length);
            labels.PlaceWest(false, null);
        }

        /// <summary>A state's name for a tall screen: on the end of its band.</summary>
        static LabelSpec Tall(GraphContext ctx, LabelSpec wide)
        {
            LabelSpec tall = new LabelSpec
            {
                Text = wide.Text, Data = wide.Data, Priority = wide.Priority, SizePx = wide.SizePx, Color = wide.Color, Plate = wide.Plate,
                AnchorKey = wide.AnchorKey, Hidden = true, Align = TextAlignmentOptions.Right, PixelOffset = new Vector2(-8, 0)
            };
            ctx.Labels.Add(tall);
            return tall;
        }

        static LabelSpec Edge(string text, Vector3 data, Vector2 offset) => new LabelSpec
        {
            Text = text,
            Data = data,
            Priority = AxisPriority,
            SizePx = 20f,
            Color = GraphStyle.Text,
            Align = TextAlignmentOptions.Center,
            PixelOffset = offset
        };

        /// <summary>
        /// The anchor sits on the band where the stream's data begins (its first Histomap slice), so the
        /// director's arrow lands on the stream; it spans the stream's own data years (emergence and
        /// dissolution are drawing, not history).
        /// </summary>
        static void RegisterStream(HumanWorld world, StreamInfo s)
        {
            Civ c = s.Civ;
            bool humanity = c == world.Humanity;
            string blurb = string.Join(" ", new[] { c.Blurb ?? c.Region, c.Note, Width(c, humanity) }.Where(part => !string.IsNullOrEmpty(part)));

            Anchor anchor = new Anchor
            {
                Key = "civ:" + c.Id,
                Label = c.Name,
                Blurb = blurb,
                Level = GraphLevel.Humans,
                YearsAgo = world.NowYear - c.StartYear,
                // (the stream of all people only hands over to the others where the chart begins: nobody ended there)
                EndYearsAgo = c.Extant || humanity ? 0 : Math.Max(0, world.NowYear - c.EndYear),
                Step = c.Step,
                Y = GraphStyle.HumansY,
                Rho = s.AnchorRho,
                Ids = new IdRange(GraphIds.Civ(c.Index), GraphIds.CivEnd(c.Index)),
                Tier = humanity || s.MaxShare > Tier1Share ? 1 : 2
            };
            Anchors.Register(anchor);
        }

        /// <summary>One sentence on where a stream's width comes from; the whole of it stands in the file (<c>source</c>).</summary>
        static string Width(Civ c, bool humanity)
        {
            if (humanity) return "How many there were: HYDE 3.2 and Our World in Data.";
            bool chart = c.Source != null && c.Source.StartsWith("Histomap"), since = c.Extant;
            return chart
                ? since ? "Its width: the Histomap of 1931, from 1949 on its share of the world's output." : "Its width: the Histomap of 1931."
                : since ? "Its width is our estimate, since our copy of the Histomap of 1931 lacks it; from 1949 on it is its share of the world's output." : "Its width is our estimate, since our copy of the Histomap of 1931 lacks it.";
        }

        static void RegisterLineage()
        {
            Anchors.Register(new Anchor
            {
                Key = CivBandsLayer.LineageAnchor,
                Label = "Our path",
                Blurb = "The inner edge of the human layer: Homo sapiens rising out of the tree of life, then the " +
                        "westernmost stream of each age in the Histomap, down to the present. Inside is most " +
                        "relevant to us; everything further out split off along the way.",
                Level = GraphLevel.Humans,
                YearsAgo = HumanWorld.SapiensYearsAgo,
                EndYearsAgo = 0,
                Y = GraphStyle.HumansY,
                Rho = 0,
                Ids = IdRange.Single(CivBandsLayer.LineageId),
                Tier = 1
            });
        }

        static LabelSpec RegisterWar(GraphContext ctx, HumanWorld world, WarInfo w)
        {
            War war = w.War;
            Anchor anchor = new Anchor
            {
                Key = "war:" + war.id,
                Label = war.name ?? war.id,
                Blurb = war.blurb,
                Level = GraphLevel.Humans,
                YearsAgo = DeepTime.YearsAgoFromCalendar(war.startYear, world.NowYear),
                EndYearsAgo = Math.Max(0, DeepTime.YearsAgoFromCalendar(Math.Max(war.endYear, war.startYear), world.NowYear)),
                Y = GraphStyle.HumansY + BandGeometry.WarY,
                Rho = w.Rho,
                Ids = IdRange.Single(w.Id),
                Tier = 2
            };
            Anchors.Register(anchor);

            float decades = (float)Math.Log10(Math.Max(war.deaths, 1e4));
            LabelSpec label = new LabelSpec
            {
                Text = anchor.Label,
                Data = anchor.Data,
                Priority = WarPriorityBase + WarPriorityPerDecade * decades,
                SizePx = WarLabelSize,
                Color = GraphStyle.TextDim,
                Align = TextAlignmentOptions.Center,
                PixelOffset = new Vector2(0, 10),
                Plate = WarPlate,
                AnchorKey = anchor.Key,
                Ids = anchor.Ids,
                Hidden = true
            };
            ctx.Labels.Add(label);
            return label;
        }
    }
}
