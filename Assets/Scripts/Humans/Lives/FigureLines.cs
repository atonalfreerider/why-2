using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;

namespace Why.Humans.Lives
{
    /// <summary>One famous life as it is drawn: from the bright point of its birth along its own lane to the ember of its end.</summary>
    public sealed class FamousLife
    {
        public string Id, Name, Role, Years, Blurb;
        public int HighlightId, Row, Tier;
        public bool Woman, Ended;
        public float Prominence;
        public double Born, End;

        /// <summary>The life in even steps of time (<see cref="FigureLines.Steps"/> points, data space), and the years ago of each.</summary>
        public Vector3[] Points;

        public float[] YearsAgo;

        /// <summary>The life's name; null for one that is followed without a name.</summary>
        public LabelSpec Label;

        /// <summary>Always stands out, as the example the others are read by.</summary>
        public bool Followed;

        /// <summary>False when the drawing begins later than the life: no point of birth, and no name beside it.</summary>
        public bool BornHere = true;

        /// <summary>Further bright points along the life (0 its beginning .. 1 its end); may be null.</summary>
        public float[] Marks;

        /// <summary>How strong the line is at each of <see cref="Points"/> (0..1); null: the same all along.</summary>
        public float[] Strength;
    }

    /// <summary>
    /// From when to when a famous person was at the height (Tools/frontier/research/orders/R7.json): the years in which they
    /// ruled, taught, made or won most of what they are remembered for. rise: the first year in which strangers knew them.
    /// </summary>
    public sealed class HeightYears
    {
        public double rise, from, to;
        public string on, basis;
        public bool disputed;

        /// <summary>"1861 to 1865, in power", "≈ 1353 to 1336 BCE, in power", "since 1995, the great works".</summary>
        public string Words(double? died, double now)
        {
            string years = !died.HasValue && to >= Math.Floor(now) ? "since " + from.ToString("0", CultureInfo.InvariantCulture)
                : Math.Abs(from - to) < 0.5 ? FigureLines.Years(from, null).Substring(5) : FigureLines.Years(from, to);
            string what = on == "reign" ? "in power" : on == "office" ? "in office" : on == "works" ? "the great works" : on == "teaching" ? "the teaching"
                : on == "voyages" ? "the great voyages" : on == "campaigns" ? "the great campaigns" : "at the top";
            return (basis == "estimate" ? "≈ " : "") + years + ", " + what + (disputed ? " (disputed)" : "");
        }
    }

    /// <summary>
    /// The famous lives (figures.json) inside their streams (worker thread). Each runs from birth to death, or to the present,
    /// on a lane of its own: women west of the stream's middle, men east of it, the most prominent nearest the middle, and no
    /// two that lived at the same time on one lane. It begins as an ordinary life (<see cref="SmvModel"/>'s curve) and stands
    /// highest in the person's own years of height (figures.json, <see cref="HeightYears"/>), the higher the more prominent it
    /// is, woman or man. Before its stream appears (Franklin before the United States, Murasaki Shikibu before Japan is a
    /// stream of its own) a life runs in the stream's first parent.
    ///
    /// Registers "figure:&lt;id&gt;" anchors, a label "Name, role" at each birth, and records every drawn life in
    /// <see cref="Paths"/>. The points of the lives (birth, role, end) are drawn by <see cref="FamousLives"/>.
    /// </summary>
    public sealed class FigureLines
    {
        /// <summary>Points kept of each life for its moving points and the pointer.</summary>
        public const int Steps = 96;

        /// <summary>Longer lives are data errors (a missing death year read as 0, say) and are skipped.</summary>
        const double MaxLifeYears = 125;

        /// <summary>Figure ids of a civ end where its lifeline ids begin (<see cref="GraphIds"/>).</summary>
        const int MaxFiguresPerCiv = GraphIds.CivLifelineBase - GraphIds.CivFigureBase;

        // at the height: min(10, 6 + 0.4 x prominence); before and after, what is left of it lies over an ordinary life
        const float BaseValue = 6f;
        const float BasePerProminence = 0.4f;
        const float MaxProminence = 10f;
        const float DefaultProminence = 5f;
        const int DefaultTier = 2;
        const float OrdinaryValue = 5f, OrdinaryWealth = 0.3f;

        /// <summary>How far the first year in which strangers knew them already lifts a life, and what is left long after the height.</summary>
        const float RiseLift = 0.3f, AfterLift = 0.45f;

        /// <summary>The years in which it goes down to that, and the least a height lasts to each side of a single year.</summary>
        const double AfterYears = 25, LeastHeight = 2.5;

        /// <summary>The lanes on each side (shares of the envelope), and the years two lives on one lane stay apart.</summary>
        const int Lanes = 6;

        const float FirstLane = 0.14f, LanePitch = 0.155f;
        const double LaneApartYears = 8;

        /// <summary>
        /// A name stands under its life, which rises away from it: the role's shape under the point of birth, the name beside
        /// that (px at 1080p).
        /// </summary>
        public static readonly Vector2 RoleOffset = new Vector2(0, -17), NameOffset = new Vector2(14, -17);

        /// <summary>The model's steps (a birth, the start of adult life) are drawn as slopes this many years wide on each side.</summary>
        const double SmoothYears = 6;

        /// <summary>Looks to each side for that: enough that the jump into adulthood is a curve, not a flight of stairs.</summary>
        const int SmoothLooks = 12;

        const float NamePriority = 36f;
        static readonly float[] TierSize = { 15f, 14f, 14f };

        /// <summary>The names' plates: thin enough to see the stream through, dark enough to read on it.</summary>
        static readonly Color Plate = new Color(0.008f, 0.016f, 0.05f, 0.55f);

        /// <summary>Every drawn life, by the row of <see cref="FamousLife.Row"/>.</summary>
        public readonly List<FamousLife> Lives = new List<FamousLife>();

        /// <summary>Every drawn figure's lifeline by year, for modules that follow or connect figures.</summary>
        public readonly FigurePaths Paths = new FigurePaths();

        /// <summary>Figures drawn / skipped (unknown stream, no band during their life, or implausible dates).</summary>
        public int Drawn => Lives.Count;

        public int Skipped { get; private set; }

        readonly HumanWorld world;
        readonly CivLives[] streams;
        readonly List<double> pathYears = new List<double>(128);
        readonly List<Vector3> pathPoints = new List<Vector3>(128);

        /// <summary>The lives already placed on each stream's side and lane.</summary>
        readonly Dictionary<int, List<(double from, double to)>> lanes = new Dictionary<int, List<(double, double)>>();

        sealed class FigureDto
        {
            // nullable, so one incomplete entry cannot break the whole file
            public string id, name, gender, civ, role, blurb;
            public double? born, died;
            public float? prominence;
            public int? tier;
            public HeightYears height;

            [JsonIgnore] public Civ Civ;
            [JsonIgnore] public int Index;
        }

        sealed class FigureFile
        {
            public List<FigureDto> figures = new List<FigureDto>();
        }

        /// <param name="world">the shared human model</param>
        /// <param name="streams">every stream's lives, indexed by <see cref="Civ.Index"/></param>
        public FigureLines(HumanWorld world, CivLives[] streams)
        {
            this.world = world;
            this.streams = streams;
        }

        /// <summary>
        /// Parses figures.json and draws every figure; a missing or broken file draws none. Samples the streams'
        /// grids, which are not thread safe: nothing else may use them meanwhile.
        /// </summary>
        public void Build(string json, Action<LabelSpec> addLabel)
        {
            FigureFile file = null;
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    file = JsonConvert.DeserializeObject<FigureFile>(json);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Why] LifelinesLayer could not parse figures: {e.Message}");
                }
            }

            if (file?.figures == null) return;
            Dictionary<string, int> perCiv = new Dictionary<string, int>();
            List<FigureDto> order = new List<FigureDto>();
            foreach (FigureDto f in file.figures)
            {
                if (f == null || string.IsNullOrEmpty(f.id) || string.IsNullOrEmpty(f.civ)) continue;

                // the k-th figure of a stream keeps its id whether or not earlier ones could be drawn
                perCiv.TryGetValue(f.civ, out f.Index);
                perCiv[f.civ] = f.Index + 1;
                if (f.born.HasValue && f.Index < MaxFiguresPerCiv && world.ById.TryGetValue(f.civ, out f.Civ)) order.Add(f);
                else Skipped++;
            }

            // the most prominent choose their lanes first
            order.Sort((a, b) =>
            {
                int c = (b.prominence ?? DefaultProminence).CompareTo(a.prominence ?? DefaultProminence);
                return c != 0 ? c : string.CompareOrdinal(a.id, b.id);
            });
            foreach (FigureDto f in order)
            {
                if (!Draw(f, addLabel)) Skipped++;
            }
        }

        bool Draw(FigureDto f, Action<LabelSpec> addLabel)
        {
            double now = world.NowYear, born = f.born.Value;
            double end = f.died ?? now; // the living run into the present moment
            if (end <= born || end - born > MaxLifeYears) return false;

            bool male = string.Equals(f.gender, "m", StringComparison.OrdinalIgnoreCase);
            float prominence = Mathf.Clamp(f.prominence ?? DefaultProminence, 1f, MaxProminence);
            float top = GraphStyle.HumansY + GraphStyle.SmvHeight * Mathf.Min(1f, (BaseValue + BasePerProminence * prominence) / 10f);
            float offset = (male ? 1f : -1f) * (FirstLane + LanePitch * Lane(f.Civ, male, born, end));
            int tier = Mathf.Clamp(f.tier ?? DefaultTier, 1, 3);
            FamousLife life = new FamousLife
            {
                Id = f.id, Name = ShortName(string.IsNullOrEmpty(f.name) ? f.id : f.name), Role = f.role,
                Years = Years(born, f.died), Blurb = f.blurb, HighlightId = GraphIds.Figure(f.Civ.Index, f.Index),
                Row = Lives.Count, Tier = tier, Woman = !male, Ended = f.died.HasValue, Prominence = prominence,
                Born = born, End = end, Points = new Vector3[Steps], YearsAgo = new float[Steps]
            };

            bool At(double year, out Vector3 data)
            {
                data = default;
                if (!Locate(f.Civ, year, out float u, out float center, out float envWomen, out float envMen)) return false;
                data = new Vector3(u, 0, center + offset * (male ? envMen : envWomen));
                float height = 0, weight = 0;
                for (int k = -SmoothLooks; k <= SmoothLooks; k++)
                {
                    double t = year + k * SmoothYears / SmoothLooks;
                    if (t < born || t > end) continue;
                    float age = (float)(t - born), w = SmoothLooks + 1 - Math.Abs(k);
                    height += w * Mathf.Lerp(SmvModel.Height(SmvModel.Value(male, OrdinaryValue, age, false, 0, OrdinaryWealth), age), top, Lift(f.height, t));
                    weight += w;
                }

                data.y = height / Mathf.Max(weight, 1e-3f);
                return true;
            }

            pathYears.Clear();
            pathPoints.Clear();
            int steps = Math.Max(2, (int)Math.Ceiling(end - born));
            for (int i = 0; i <= steps; i++)
            {
                double year = Math.Min(end, born + i);
                if (!At(year, out Vector3 data)) continue; // outside every band: the figure outlived its stream or came early
                pathYears.Add(year);
                pathPoints.Add(data);
            }

            if (pathPoints.Count < 2) return false;
            Paths.Add(f.id, pathYears, pathPoints);

            // even steps through the part of the life that is drawn
            double from = pathYears[0], to = pathYears[pathYears.Count - 1];
            for (int i = 0; i < Steps; i++)
            {
                double year = from + (to - from) * i / (Steps - 1);
                Paths.TryGetPoint(f.id, year, out life.Points[i]);
                life.YearsAgo[i] = (float)Math.Max(now - year, 1e-3);
            }

            Vector3 peak = pathPoints[0];
            foreach (Vector3 p in pathPoints)
            {
                if (p.y > peak.y) peak = p;
            }

            Lives.Add(life);
            Register(life, f, peak, addLabel);
            return true;
        }

        /// <summary>How much of the height a year holds: 0 before strangers knew the person, 1 in the years of height.</summary>
        static float Lift(HeightYears h, double year)
        {
            if (h == null) return 0.6f; // nobody has looked: neither high nor low
            double from = h.from - LeastHeight, to = h.to + LeastHeight;
            if (year >= from && year <= to) return 1;
            if (year > to) return Mathf.Lerp(1, AfterLift, Mathf.SmoothStep(0, 1, (float)((year - to) / AfterYears)));
            return year < h.rise ? 0 : Mathf.Lerp(RiseLift, 1, (float)((year - h.rise) / Math.Max(from - h.rise, 0.5)));
        }

        /// <summary>
        /// The free lane nearest the middle of the stream for a life of these years, or the one where it shares the fewest
        /// years with others when all are taken.
        /// </summary>
        int Lane(Civ civ, bool male, double born, double end)
        {
            int best = 0;
            double least = double.MaxValue;
            for (int lane = 0; lane < Lanes; lane++)
            {
                double shared = 0;
                foreach ((double from, double to) in Placed(civ, male, lane))
                {
                    shared += Math.Max(0, Math.Min(end, to) - Math.Max(born, from) + LaneApartYears);
                }

                if (shared >= least) continue;
                least = shared;
                best = lane;
                if (shared <= 0) break;
            }

            Placed(civ, male, best).Add((born, end));
            return best;
        }

        List<(double from, double to)> Placed(Civ civ, bool male, int lane)
        {
            int key = (civ.Index * 2 + (male ? 1 : 0)) * Lanes + lane;
            if (!lanes.TryGetValue(key, out List<(double, double)> list)) lanes[key] = list = new List<(double, double)>();
            return list;
        }

        /// <summary>Clock arc, band center and envelope of the figure's stream at a moment, or of the first parent alive then.</summary>
        bool Locate(Civ civ, double year, out float u, out float center, out float envWomen, out float envMen)
        {
            if (Locate(Stream(civ), year, out u, out center, out envWomen, out envMen)) return true;
            foreach (string pid in civ.Parents)
            {
                if (pid != null && world.ById.TryGetValue(pid, out Civ parent) && parent != civ &&
                    Locate(Stream(parent), year, out u, out center, out envWomen, out envMen))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>From the stream's grid where it has one (exactly where its lifelines are), else from the model.</summary>
        bool Locate(CivLives s, double year, out float u, out float center, out float envWomen, out float envMen)
        {
            u = center = envWomen = envMen = 0;
            if (s == null) return false;
            if (s.Grid != null && year >= s.Grid.Time(0) && year <= s.LineEnd)
            {
                s.Grid.At(year, out u, out center, out envWomen, out envMen);
                return true;
            }

            if (!s.Sample(year, out center, out envWomen, out envMen)) return false;
            u = DeepTime.Arc(world.NowYear - year);
            return true;
        }

        /// <summary>The simulated stream of a civ (null if it has none).</summary>
        CivLives Stream(Civ civ) => civ.Index >= 0 && civ.Index < streams.Length ? streams[civ.Index] : null;

        void Register(FamousLife life, FigureDto f, Vector3 peak, Action<LabelSpec> addLabel)
        {
            Anchor anchor = new Anchor
            {
                Key = "figure:" + f.id,
                Label = (string.IsNullOrEmpty(f.name) ? f.id : f.name) + " (" + life.Years + ")",
                Blurb = f.blurb,
                Level = GraphLevel.Humans,
                YearsAgo = YearsAgo(life.Born),
                EndYearsAgo = f.died.HasValue ? Math.Max(0, YearsAgo(f.died.Value)) : 0,
                Y = peak.y,
                Rho = peak.z,
                Ids = IdRange.Single(life.HighlightId),
                Tier = life.Tier
            };
            Anchors.Register(anchor);

            life.Label = new LabelSpec
            {
                Text = Title(life),
                Data = life.Points[0],
                Priority = NamePriority,
                Rank = life.Prominence,
                SizePx = TierSize[life.Tier - 1],
                Color = Color.white,
                Align = TextAlignmentOptions.Left,
                PixelOffset = NameOffset,
                Plate = Plate,
                AnchorKey = anchor.Key,
                Ids = anchor.Ids,
                Hidden = true
            };
            addLabel(life.Label);
        }

        /// <summary>Years ago of a year as figures.json counts it, straight from 1 BCE (-1) to 1 CE; the clock counts a year 0 between.</summary>
        double YearsAgo(double year) => DeepTime.YearsAgoFromCalendar(year, world.NowYear);

        /// <summary>"Marie Curie, scientist", the role quieter than the name.</summary>
        static string Title(FamousLife life)
        {
            string word = Roles.Word(life.Role, life.Id);
            return word.Length == 0 ? life.Name : life.Name + "<color=#A9BEF2>, " + word + "</color>";
        }

        /// <summary>
        /// A name as short as it is known: without what figures.json adds in brackets, or the added name itself where it is the
        /// better known one ("the Buddha"). Cleopatra needs no number.
        /// </summary>
        static string ShortName(string name)
        {
            if (name == "Cleopatra VII") return "Cleopatra";
            int open = name.IndexOf(" (", StringComparison.Ordinal), close = name.IndexOf(')');
            if (open <= 0 || close < open) return name;
            string added = name.Substring(open + 2, close - open - 2);
            return added.StartsWith("the ", StringComparison.Ordinal) ? "The " + added.Substring(4) : name.Substring(0, open);
        }

        /// <summary>"1809 to 1865", "100 to 44 BCE", "63 BCE to 14 CE", "born 1961" (negative years are BCE).</summary>
        public static string Years(double born, double? died)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            string Year(double y) => Math.Abs(Math.Round(y)).ToString("0", c);
            if (!died.HasValue) return "born " + Year(born) + (born < 0 ? " BCE" : "");
            double d = died.Value;
            if (born < 0 && d < 0) return Year(born) + " to " + Year(d) + " BCE";
            if (born < 0) return Year(born) + " BCE to " + Year(d) + " CE";
            return Year(born) + " to " + Year(d);
        }
    }
}
