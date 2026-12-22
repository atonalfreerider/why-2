using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Domination
{
    /// <summary>
    /// Livestock and crops - life under human control, the stratum directly beneath the people (green: it is still life). Its body
    /// (<see cref="Stratum"/>, drawn by <see cref="FootprintLayer"/>) grows with the land it takes, crops and grazing together; the
    /// grazing part is divided among the animals by their weight. This layer reads the data and registers the anchors: the
    /// stratum, its kinds, and every domestication where it entered. Beside it run the wild mammals, which shrink on the
    /// livestock's own scale of carbon.
    /// </summary>
    public sealed class FarmLayer : GraphLayer
    {
        public const string DataPath = "Data/domestication";

        /// <summary>
        /// Highlight id of the wild mammals: outside farm:all (FarmBase .. FarmBase+99), so picking the livestock and
        /// crops never lights the wild mammals or the reverse (a tour stop names farm:wild_mammals to light them), but inside
        /// the farm's <see cref="StrataEmphasis"/> range (FarmBase .. ExtractionBase - 1), so highlighting it brings the faint
        /// farm stratum back to full strength. Livestock takes FarmBase+0..4, cropland FarmBase+50 and
        /// the domestications FarmBase+100 on (+100 .. +134 for the 35 of domestication.json).
        /// </summary>
        const int WildMammalsId = GraphIds.FarmBase + 9_000;

        /// <summary>Calendar year of the wild mammals' label: before the collapse, where the tour looks at the first farms.</summary>
        const double WildLabelYear = -6500;

        /// <summary>The wild mammals stand beside the subject, which is the farm: they shine less.</summary>
        public const float WildStrength = 0.2f;

        /// <summary>Domestications this old have names on the graph: the ones farming began with.</summary>
        const double FoundersYearsAgo = 9000;

        static readonly (string key, string name)[] Livestock =
        {
            ("cattle", "Cattle"), ("sheep_goats", "Sheep & goats"), ("pigs", "Pigs"), ("poultry", "Poultry"),
            ("horses_other", "Horses, camels & other")
        };

        public override int Order => 40;
        public override IEnumerable<string> RequiredTexts => new[] { DataPath };

        readonly List<LabelSpec> labels = new List<LabelSpec>();
        readonly StrataEmphasis emphasis = new StrataEmphasis(new IdRange(GraphIds.FarmBase, GraphIds.ExtractionBase - 1));

        /// <summary>How strongly the farm is shown, and how strongly the wild mammals beside it (only while they are pointed at).</summary>
        public float Shown => Mathf.Max(emphasis.Current, 0);

        public float WildShown { get; private set; }

        LabelSpec wildLabel;

        void AddLabel(GraphContext ctx, LabelSpec spec)
        {
            ctx.Labels.Add(spec);
            lock (labels) labels.Add(spec);
        }

        sealed class Domestication
        {
            public string id, name, kind, region, wildFamily, group, blurb;
            public double yearsAgo;
        }

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            string json = ctx.Text(DataPath);
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning("[Why] FarmLayer: Data/domestication.json missing");
                return;
            }

            JObject root;
            try
            {
                root = JObject.Parse(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Why] FarmLayer: could not parse domestication.json: {e.Message}");
                return;
            }

            JObject series = root["series"] as JObject;
            JObject livestock = series?["livestockMtC"] as JObject;
            Stratum farm = new Stratum { Name = "Livestock and crops", Y = GraphStyle.FarmY, Start = -10000 };
            foreach ((string key, string name) in Livestock)
            {
                Series animals = ReadSeries(livestock?[key]);
                if (!animals.Empty) farm.Kinds.Add(new StratumKind { Id = key, Name = name, Values = animals, HighlightId = GraphIds.FarmBase + farm.Kinds.Count });
            }

            int herds = farm.Kinds.Count;
            Series cropland = ReadSeries(series?["croplandMha"]), pasture = ReadSeries(series?["pastureMha"]);
            if (cropland.Empty || pasture.Empty || herds == 0)
            {
                Debug.LogWarning("[Why] FarmLayer: the land and livestock series are missing; the farm is not drawn");
                return;
            }

            farm.Kinds.Add(new StratumKind { Id = "cropland", Name = "Cropland", Values = cropland, HighlightId = GraphIds.FarmBase + 50 });
            double now = ctx.NowYear;
            double Herds(double year)
            {
                double m = 0;
                for (int i = 0; i < herds; i++) m += farm.Kinds[i].Values.At(year);
                return m;
            }

            farm.Quantity = year => 1e6 * (cropland.At(year) + pasture.At(year));
            farm.Reference = farm.Quantity(now);
            farm.Share = (kind, year) =>
            {
                double crops = cropland.At(year), land = crops + pasture.At(year), mass = Herds(year);
                if (land <= 0) return kind == herds ? 1 : 0;
                return kind == herds ? crops / land : mass > 0 ? (land - crops) / land * farm.Kinds[kind].Values.At(year) / mass : (land - crops) / land / herds;
            };
            ctx.Share(Stratum.FarmKey, farm);

            IdRange all = new IdRange(GraphIds.FarmBase, GraphIds.FarmBase + 99);
            Vector3 middle = farm.Center(1800, now);
            Anchors.Register(new Anchor
            {
                Key = "farm:all", Label = "Livestock & crops", Level = GraphLevel.Life,
                Blurb = "Life under human control. Livestock now outweighs all wild mammals many times over, and " +
                        "cropland covers about an eighth of the land.",
                YearsAgo = now - 1800, EndYearsAgo = 0, Y = middle.y, Rho = middle.z, Ids = all, Tier = 1
            });
            RegisterKinds(farm, now);
            List<Domestication> domestications =
                root["domestications"]?.ToObject<List<Domestication>>() ?? new List<Domestication>();
            RegisterDomestications(ctx, domestications, farm, now);
            bool wild = AddWildMammals(ctx, series?["wildMammalMtC"], Herds, farm, pasture.At(now) / (cropland.At(now) + pasture.At(now)), now);
            Debug.Log($"[Why] FarmLayer.Prepare {sw.ElapsedMilliseconds} ms ({farm.Kinds.Count} kinds, " +
                      $"{domestications.Count} domestications{(wild ? ", wild mammals" : "")})");
        }

        /// <summary>
        /// The present mass extinction as biomass: wild land and marine mammals (series.wildMammalMtC) beside the livestock. The
        /// area of their body has the livestock's own scale, so the two compare by weight. Returns false, after an error, when the
        /// series is missing or malformed.
        /// </summary>
        /// <param name="grazed">the livestock's share of the farm's cross-section today</param>
        bool AddWildMammals(GraphContext ctx, JToken token, Func<double, double> livestockMass, Stratum farm, double grazed, double now)
        {
            List<double[]> data = ReadWildMammals(token);
            if (data == null) return false;

            Series mass = new Series(data);
            double first = data[0][0];
            Stratum wild = new Stratum
            {
                Name = "Wild mammals", Y = GraphStyle.LifeY, Start = first, Quantity = mass.At, Reference = livestockMass(now) / grazed, Share = (_, __) => 1
            };
            wild.Kinds.Add(new StratumKind { Id = "wild_mammals", Name = wild.Name, Values = mass, HighlightId = WildMammalsId });
            ctx.Share(Stratum.WildKey, wild);

            IdRange ids = IdRange.Single(WildMammalsId);
            Vector3 at = wild.Center(first, now);
            Anchor anchor = new Anchor
            {
                Key = "farm:wild_mammals", Label = wild.Name, Level = GraphLevel.Life,
                Blurb = WildMammalsBlurb(data, livestockMass),
                YearsAgo = now - first, EndYearsAgo = 0, Y = at.y, Rho = at.z, Ids = ids, Tier = 2
            };
            Anchors.Register(anchor);
            wildLabel = new LabelSpec
            {
                Text = wild.Name, Data = wild.Center(WildLabelYear, now), Priority = 56, SizePx = 16, Color = Color.white, Plate = new Color(0.01f, 0.01f, 0.012f, 0.7f),
                Align = TMPro.TextAlignmentOptions.Center, AnchorKey = anchor.Key, Ids = ids, Hidden = true
            };
            ctx.Labels.Add(wildLabel);
            return true;
        }

        /// <summary>
        /// The wild mammals' tooltip: the series' own first and last values, the livestock in the last year from the
        /// same file, and the sources and caveat domestication.json gives for the series.
        /// </summary>
        static string WildMammalsBlurb(List<double[]> data, Func<double, double> livestockMass)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            double[] a = data[0], b = data[data.Count - 1];
            double livestock = livestockMass(b[0]);
            return $"Wild land and marine mammals: {a[1].ToString("0.##", c)} megatonnes of carbon in {Year(a[0])}, " +
                   $"{b[1].ToString("0.##", c)} in {Year(b[0])}" +
                   (livestock > 0 ? $", against {livestock.ToString("0", c)} for livestock. " : ". ") +
                   "After Bar-On, Phillips and Milo 2018, Greenspoon et al. 2023 and Barnosky 2008 (PNAS); before " +
                   "about 1900 a rough reconstruction.";
        }

        /// <summary>A calendar year of the data as text: "10,000 BCE" (negative years are BCE) or "2023".</summary>
        static string Year(double year)
        {
            double y = Math.Round(year);
            return y < 0 ? (-y).ToString("#,0", CultureInfo.InvariantCulture) + " BCE" : y.ToString("0", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// series.wildMammalMtC as [calendar year, MtC] rows, read strictly because the stream and its tooltip quote
        /// them: at least two rows, each two finite numbers, the years rising and no mass below zero. Null, after an
        /// error, when the series is missing or malformed.
        /// </summary>
        static List<double[]> ReadWildMammals(JToken token)
        {
            string problem = null;
            List<double[]> rows = new List<double[]>();
            JArray array = token as JArray;
            if (token == null) problem = "is missing";
            else if (array == null || array.Count < 2) problem = "is not a list of at least two [year, MtC] rows";
            else
            {
                for (int i = 0; i < array.Count && problem == null; i++)
                {
                    JArray row = array[i] as JArray;
                    if (row == null || row.Count != 2 || !IsNumber(row[0]) || !IsNumber(row[1]))
                    {
                        problem = $"has a row {i} that is not [year, MtC]";
                        continue;
                    }

                    double year = (double)row[0], mass = (double)row[1];
                    if (double.IsNaN(year) || double.IsInfinity(year) || double.IsNaN(mass) || double.IsInfinity(mass) ||
                        mass < 0)
                        problem = $"has a row {i} whose year or mass is not a finite number (masses at least zero)";
                    else if (rows.Count > 0 && year <= rows[rows.Count - 1][0])
                        problem = $"has a row {i} whose year does not follow the row before it";
                    else
                        rows.Add(new[] { year, mass });
                }
            }

            if (problem == null) return rows;
            Debug.LogError($"[Why] FarmLayer: series.wildMammalMtC in domestication.json {problem}; " +
                           "the wild mammals stream is not drawn");
            return null;
        }

        static bool IsNumber(JToken t) => t.Type == JTokenType.Integer || t.Type == JTokenType.Float;

        static void RegisterKinds(Stratum farm, double now)
        {
            foreach (StratumKind kind in farm.Kinds)
            {
                bool crops = kind.Id == "cropland";
                Vector3 at = farm.Center(1950, now);
                Anchors.Register(new Anchor
                {
                    Key = "farm:" + kind.Id, Label = kind.Name, Level = GraphLevel.Life,
                    Blurb = crops ? "Cropland area (HYDE)." : kind.Name + " biomass (carbon), its share of the land all livestock grazes.",
                    YearsAgo = now - 1950, EndYearsAgo = 0, Y = at.y, Rho = at.z, Ids = IdRange.Single(kind.HighlightId), Tier = 2
                });
            }
        }

        /// <summary>
        /// Anchors (for the tour and tooltips) where each domestication enters the farm, and small labels for those farming began
        /// with. No threads are drawn from the tree of life: seen side-on in the unrolled human-era views they
        /// read as tall green spikes over the early civilizations.
        /// </summary>
        void RegisterDomestications(GraphContext ctx, List<Domestication> list, Stratum farm, double now)
        {
            foreach (Domestication d in list)
            {
                if (d == null || string.IsNullOrEmpty(d.id) || d.yearsAgo <= 0) continue;
                StratumKind kind = farm.Kinds.Find(k => k.Id == d.group) ?? (d.kind == "plant" ? farm.Kinds.Find(k => k.Id == "cropland") : null);
                Vector3 at = farm.Center(now - d.yearsAgo, now);
                Anchor anchor = new Anchor
                {
                    Key = "domestication:" + d.id, Label = d.name + " domesticated", Level = GraphLevel.Life,
                    Blurb = d.blurb + (string.IsNullOrEmpty(d.region) ? "" : " (" + d.region + ")"),
                    YearsAgo = d.yearsAgo, EndYearsAgo = d.yearsAgo, Y = at.y, Rho = at.z,
                    Ids = IdRange.Single(kind != null ? kind.HighlightId : GraphIds.FarmBase + 100 + list.IndexOf(d)), Tier = 2
                };
                Anchors.Register(anchor);
                if (d.yearsAgo < FoundersYearsAgo) continue;
                AddLabel(ctx, new LabelSpec
                {
                    Text = d.name, Data = at, Priority = 7, SizePx = 14,
                    Color = GraphStyle.Text, PixelOffset = new Vector2(4, -14), AnchorKey = anchor.Key, Ids = anchor.Ids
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

        /// <summary>Faint in human-focused views unless the director points at the farm.</summary>
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            float dt = GraphTime.Delta;
            emphasis.Tick(dt);
            if (wildLabel == null) return;
            WildShown = Mathf.MoveTowards(WildShown, Highlighter.IsHighlighted(wildLabel.Ids) ? WildStrength : 0, dt);
            bool hide = WildShown < 0.5f * WildStrength;
            if (wildLabel.Hidden == hide) return;
            wildLabel.Hidden = hide;
            ctx.Labels.MarkDirty();
        }
    }
}
