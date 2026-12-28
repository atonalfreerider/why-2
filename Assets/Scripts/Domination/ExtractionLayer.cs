using System;
using System.Collections.Generic;
using System.Diagnostics;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Domination
{
    /// <summary>
    /// Mineral extraction - matter under human control, the stratum beneath the farm (red: it is still matter), completing the
    /// hierarchy: humans, then the life they farm, then the matter they dig up. Its body (<see cref="Stratum"/>, drawn by
    /// <see cref="FootprintLayer"/>) grows with the tonnes dug up in a year: fossil fuels, metal ores, and sand, stone and other
    /// minerals. This layer reads the data and registers the anchors: the stratum, its kinds, every material where people first
    /// used it, and the events of its history.
    /// </summary>
    public sealed class ExtractionLayer : GraphLayer
    {
        public const string DataPath = "Data/extraction";

        static readonly (string key, string name)[] Categories =
        {
            ("fossil_fuels", "Fossil fuels"), ("metal_ores", "Metal ores"), ("non_metallic_minerals", "Sand, stone & other minerals")
        };

        public override int Order => 41;
        public override IEnumerable<string> RequiredTexts => new[] { DataPath };

        readonly List<LabelSpec> labels = new List<LabelSpec>();
        readonly StrataEmphasis emphasis = new StrataEmphasis(new IdRange(GraphIds.ExtractionBase, GraphIds.ExtractionBase + 9999));

        /// <summary>How strongly the stratum is shown.</summary>
        public float Shown => Mathf.Max(emphasis.Current, 0);

        void AddLabel(GraphContext ctx, LabelSpec spec)
        {
            ctx.Labels.Add(spec);
            lock (labels) labels.Add(spec);
        }

        sealed class Material_
        {
            public string id, name, category, blurb;
            public double firstYearsAgo;
        }

        sealed class Event_
        {
            public string id, name, category, blurb;
            public double yearsAgo;
            public int tier = 2;
        }

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            string json = ctx.Text(DataPath);
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning("[Why] ExtractionLayer: Data/extraction.json missing");
                return;
            }

            JObject root;
            try
            {
                root = JObject.Parse(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Why] ExtractionLayer: could not parse extraction.json: {e.Message}");
                return;
            }

            JObject series = root["series"] as JObject;
            Stratum minerals = new Stratum { Name = "Minerals", Y = GraphStyle.ExtractionY, Start = -8000 };
            foreach ((string key, string name) in Categories)
            {
                Series tonnes = ReadSeries(series?[key]);
                if (!tonnes.Empty) minerals.Kinds.Add(new StratumKind { Id = key, Name = name, Values = tonnes, HighlightId = GraphIds.ExtractionBase + minerals.Kinds.Count });
            }

            if (minerals.Kinds.Count == 0) return;
            double now = ctx.NowYear;
            double Megatonnes(double year)
            {
                double t = 0;
                foreach (StratumKind kind in minerals.Kinds) t += kind.Values.At(year);
                return t;
            }

            minerals.Quantity = year => 1e6 * Megatonnes(year);
            minerals.Reference = minerals.Quantity(now);
            minerals.Share = (kind, year) => minerals.Kinds[kind].Values.At(year) / Math.Max(Megatonnes(year), 1e-12);
            ctx.Share(Stratum.MineralsKey, minerals);

            List<Material_> materials = root["materials"]?.ToObject<List<Material_>>() ?? new List<Material_>();
            List<Event_> events = root["events"]?.ToObject<List<Event_>>() ?? new List<Event_>();
            // the file counts its years back from the year it was made in, not from today
            double since = now - (root.Value<double?>("countedFrom") ?? now);
            foreach (Material_ m in materials)
            {
                if (m != null && m.firstYearsAgo > 0) m.firstYearsAgo += since;
            }

            foreach (Event_ e in events)
            {
                if (e != null && e.yearsAgo > 0) e.yearsAgo += since;
            }

            Vector3 at = minerals.Center(1850, now);
            Anchors.Register(new Anchor
            {
                Key = "extraction:all", Label = "Mineral extraction", Level = GraphLevel.Matter,
                Blurb = $"Matter under human control: about {Stratum.InWords(minerals.Quantity(now))} tonnes of fuels, ores and minerals are dug up " +
                        "every year. Four fifths of all that was ever dug up came out after 1950.",
                YearsAgo = now - 1850, EndYearsAgo = 0, Y = at.y, Rho = at.z,
                Ids = new IdRange(GraphIds.ExtractionBase, GraphIds.ExtractionBase + 99), Tier = 1
            });
            at = minerals.Center(1950, now);
            foreach (StratumKind kind in minerals.Kinds)
            {
                Anchors.Register(new Anchor
                {
                    Key = "extraction:" + kind.Id, Label = kind.Name, Level = GraphLevel.Matter,
                    Blurb = kind.Name + ": megatonnes extracted per year (UN IRP / Krausmann et al.; rough before 1900).",
                    YearsAgo = now - 1950, EndYearsAgo = 0, Y = at.y, Rho = at.z, Ids = IdRange.Single(kind.HighlightId), Tier = 2
                });
            }

            foreach (Material_ mat in materials)
            {
                if (mat == null || string.IsNullOrEmpty(mat.id) || mat.firstYearsAgo <= 0) continue;
                StratumKind kind = minerals.Kinds.Find(k => k.Id == mat.category);
                at = minerals.Center(now - mat.firstYearsAgo, now);
                Anchors.Register(new Anchor
                {
                    Key = "resource:" + mat.id, Label = mat.name, Level = GraphLevel.Matter, Blurb = mat.blurb,
                    YearsAgo = mat.firstYearsAgo, EndYearsAgo = 0, Y = at.y, Rho = at.z,
                    Ids = kind != null ? IdRange.Single(kind.HighlightId) : IdRange.Empty, Tier = 2
                });
            }

            RegisterEvents(ctx, events, minerals, now);
            Debug.Log($"[Why] ExtractionLayer.Prepare {sw.ElapsedMilliseconds} ms ({minerals.Kinds.Count} categories, " +
                      $"{materials.Count} materials, {events.Count} events)");
        }

        void RegisterEvents(GraphContext ctx, List<Event_> events, Stratum minerals, double now)
        {
            foreach (Event_ e in events)
            {
                if (e == null || string.IsNullOrEmpty(e.id) || e.yearsAgo <= 0) continue;
                Vector3 at = minerals.Center(now - e.yearsAgo, now);
                Anchor a = new Anchor
                {
                    Key = "extractionevent:" + e.id, Label = e.name, Level = GraphLevel.Matter, Blurb = e.blurb,
                    YearsAgo = e.yearsAgo, EndYearsAgo = e.yearsAgo, Y = at.y, Rho = at.z,
                    Tier = e.tier
                };
                Anchors.Register(a);
                if (e.tier > 1) continue;
                AddLabel(ctx, new LabelSpec
                {
                    // under the body, wherever its outline is by then
                    Text = e.name, Data = at + Vector3.down * minerals.Radius(now - e.yearsAgo), Priority = 14, SizePx = 14,
                    Color = new Color(1f, 0.78f, 0.72f), Align = TMPro.TextAlignmentOptions.Right, PixelOffset = new Vector2(4, -15), AnchorKey = a.Key
                });
            }
        }

        static Series ReadSeries(JToken token)
        {
            if (token == null) return new Series(null);
            try
            {
                return new Series(token.ToObject<List<double[]>>());
            }
            catch (Exception)
            {
                return new Series(null);
            }
        }

        public override void Upload(GraphContext ctx)
        {
            lock (labels) labels.ForEach(emphasis.Add);
        }

        /// <summary>Faint in human-focused views unless the director points at the extraction layer.</summary>
        public override void Tick(GraphContext ctx, CameraRig rig) => emphasis.Tick(GraphTime.Delta);
    }
}
