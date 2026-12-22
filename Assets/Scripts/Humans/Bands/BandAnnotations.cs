using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;

namespace Why.Humans.Bands
{
    /// <summary>
    /// Anchors and labels of the civilization streams (worker thread): "civ:&lt;id&gt;" for every stream,
    /// "civ:humanity" for prehistoric Homo sapiens, "civ:_lineage" for our path along the inner edge, and
    /// "war:&lt;id&gt;" for every war. Label priorities are the level of detail: the most powerful streams
    /// are named first, small streams and wars appear as the view makes room.
    /// <para>The views of the streams' widths (<see cref="CivBandsLayer.WidthViews"/>) also name the axis across them and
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
        // streams: priority = base + scale * largest power share; text size grows with importance
        const float StreamPriorityBase = 8f;
        const float StreamPriorityScale = 60f;
        const float HumanityPriority = 45f;
        const float StreamSizeMin = 12f;
        const float StreamSizeRange = 4f;
        const double Tier1Share = 0.12;

        // wars: priority around 6, a little higher for deadlier wars
        const float WarPriorityBase = 4f;
        const float WarPriorityPerDecade = 0.4f;
        const float WarLabelSize = 11f;

        /// <summary>Registers every anchor and label; returns the labels only the width views show (hidden until then).</summary>
        public static List<LabelSpec> Register(GraphContext ctx, HumanWorld world, BandGeometry geometry)
        {
            foreach (StreamInfo s in geometry.Streams) RegisterStream(ctx, world, s);
            RegisterLineage();
            foreach (WarInfo w in geometry.Wars) RegisterWar(ctx, world, w);
            List<LabelSpec> widthLabels = new List<LabelSpec>();
            RegisterPresentEdge(ctx, world, widthLabels);
            return widthLabels;
        }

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
            Vector2[] places = view == "civilizations" || view == "modern" || view == "present" ? DoorFallbacksByWest : DoorFallbacks;
            if (PresentDoor.Fallbacks == places) return false;
            PresentDoor.Fallbacks = places;
            return true;
        }

        /// <summary>
        /// The present edge of the layer: WEST at its inner side and EAST at its outer one, each state alive now at its
        /// band (by today's name), the seam where the Histomap hands over to shares of world GDP, and the way on into the
        /// present (<see cref="PresentDoor"/>).
        /// </summary>
        static void RegisterPresentEdge(GraphContext ctx, HumanWorld world, List<LabelSpec> widthLabels)
        {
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
                    SizePx = 12.5f,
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
                        Text = "The present \u25B8",
                        Plate = PlateColor,
                        Data = new Vector3(0, Axis.TimeAxisLayer.AxisY, Axis.TimeAxisLayer.RingRho),
                        Priority = DoorPriority,
                        SizePx = 17f,
                        Color = DoorColor,
                        Align = TextAlignmentOptions.Left,
                        PixelOffset = DoorMark,
                        Fallbacks = DoorFallbacks,
                        OnClick = () => GraphRoot.Instance.Focus("frontier")
                    }, false);
                }
            }

            // the seam hangs under the layer's inner edge, where no lifelines rise: over the stream mass even a plate lost
            // the note to the lines' bloom. In the closer views the mass's halo still reaches it, and the bloom is added over
            // its plate, so the tour does not dim it (dimmed, it read at 1.7:1 under the mass), and it hangs 40 px down, out
            // of the brightest halo, at 12 px (14 px down at 11 px, it read at 2.3:1 in the modern era). Not lower: where 1924
            // is close to now on screen (the civilizations view and its stops) it gives way to WEST beside it, as it does
            // today; from about 50 px down it would clear WEST and, ranked above the axis's years, take the places of those
            // just under it (1800 to 2000)
            float seamU = DeepTime.Arc(world.NowYear - HistomapLastYear);
            Add(new LabelSpec
            {
                Text = "widths: the Histomap to " + HistomapLastYear.ToString("0") + " \u00B7 shares of world GDP from " +
                       GdpFirstYear.ToString("0"),
                Plate = PlateColor,
                Data = new Vector3(seamU, GraphStyle.HumansY, HumanWorld.HumanRho0),
                Priority = SeamPriority,
                SizePx = 12f,
                Color = GraphStyle.Text,
                Align = TextAlignmentOptions.Center,
                PixelOffset = new Vector2(0, -40),
                Undimmed = true
            }, true);
        }

        static LabelSpec Edge(string text, Vector3 data, Vector2 offset) => new LabelSpec
        {
            Text = text,
            Plate = PlateColor,
            Data = data,
            Priority = AxisPriority,
            SizePx = 13f,
            Color = GraphStyle.Text,
            Align = TextAlignmentOptions.Center,
            PixelOffset = offset
        };

        /// <summary>
        /// The anchor sits on the band where the stream's data begins (its first Histomap slice), so the
        /// director's arrow lands on the stream; it spans the stream's own data years (emergence and
        /// dissolution are drawing, not history).
        /// </summary>
        static void RegisterStream(GraphContext ctx, HumanWorld world, StreamInfo s)
        {
            Civ c = s.Civ;
            bool humanity = c == world.Humanity;
            string blurb = c.Blurb ?? c.Region;
            if (!string.IsNullOrEmpty(c.Source)) blurb = string.IsNullOrEmpty(blurb) ? c.Source : blurb + " (" + c.Source + ")";

            Anchor anchor = new Anchor
            {
                Key = "civ:" + c.Id,
                Label = c.Name,
                Blurb = blurb,
                Level = GraphLevel.Humans,
                YearsAgo = world.NowYear - c.StartYear,
                EndYearsAgo = c.Extant ? 0 : Math.Max(0, world.NowYear - c.EndYear),
                Y = GraphStyle.HumansY,
                Rho = s.AnchorRho,
                Ids = new IdRange(GraphIds.Civ(c.Index), GraphIds.CivEnd(c.Index)),
                Tier = humanity || s.MaxShare > Tier1Share ? 1 : 2
            };
            Anchors.Register(anchor);
            if (!s.HasLabel) return;

            float importance = Mathf.Clamp01((float)s.MaxShare / 0.5f);
            ctx.Labels.Add(new LabelSpec
            {
                Text = c.Name,
                Data = new Vector3(s.LabelU, GraphStyle.HumansY, s.LabelRho),
                Priority = humanity ? HumanityPriority : StreamPriorityBase + StreamPriorityScale * (float)s.MaxShare,
                SizePx = humanity ? StreamSizeMin + StreamSizeRange : StreamSizeMin + StreamSizeRange * importance,
                Color = GraphStyle.Text,
                Align = TextAlignmentOptions.Center,
                AnchorKey = anchor.Key,
                Ids = anchor.Ids
            });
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

        static void RegisterWar(GraphContext ctx, HumanWorld world, WarInfo w)
        {
            War war = w.War;
            Anchor anchor = new Anchor
            {
                Key = "war:" + war.id,
                Label = war.name ?? war.id,
                Blurb = war.blurb,
                Level = GraphLevel.Humans,
                YearsAgo = world.NowYear - war.startYear,
                EndYearsAgo = Math.Max(0, world.NowYear - Math.Max(war.endYear, war.startYear)),
                Y = GraphStyle.HumansY + BandGeometry.WarY,
                Rho = w.Rho,
                Ids = IdRange.Single(w.Id),
                Tier = 2
            };
            Anchors.Register(anchor);

            float decades = (float)Math.Log10(Math.Max(war.deaths, 1e4));
            ctx.Labels.Add(new LabelSpec
            {
                Text = anchor.Label,
                Data = anchor.Data,
                Priority = WarPriorityBase + WarPriorityPerDecade * decades,
                SizePx = WarLabelSize,
                Color = GraphStyle.TextDim,
                Align = TextAlignmentOptions.Center,
                PixelOffset = new Vector2(0, 10),
                AnchorKey = anchor.Key,
                Ids = anchor.Ids
            });
        }
    }
}
