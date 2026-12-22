using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;

namespace Why.Causes
{
    /// <summary>One turning point: what happened, when, and the links that lead into and out of it.</summary>
    public sealed class TurningPoint
    {
        public string Id, Name, Blurb, Anchor;
        public GraphLevel Level;
        public double YearsAgo;

        /// <summary>Calendar year (negative: BCE), 0 where only an age is known.</summary>
        public int Year;

        /// <summary>Its place in time among all of them (0: the oldest), and on the clock.</summary>
        public int Index;

        public float Arc;

        /// <summary>What led to it and what it led to, the strongest first.</summary>
        public readonly List<CauseLink> Causes = new List<CauseLink>(), Effects = new List<CauseLink>();

        /// <summary>
        /// Where a walk goes from here: the cause on the strongest unbroken way from the Big Bang and the effect on the
        /// strongest unbroken way to now, or the strongest there is where the ways are not drawn; null at the ends.
        /// </summary>
        public CauseLink Back, Ahead;

        /// <summary>Its place on the main chain (0: the Big Bang), -1 beside it.</summary>
        public int Step = -1;

        /// <summary>How early it is kept where there is room for few (0: first).</summary>
        public int Rank;

        /// <summary>When it was, in words: "1687", "3500 BCE", "300,000 years ago", "3.7 billion years ago".</summary>
        public string When;

        internal string InWords()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            if (YearsAgo <= 0) return "today";
            if (Year < 0) return (-Year).ToString(c) + " BCE";
            if (Year > 0) return Year.ToString(c) + (Year < 1000 ? " CE" : "");
            if (YearsAgo >= 1e9) return (YearsAgo / 1e9).ToString("0.#", c) + " billion years ago";
            if (YearsAgo >= 1e6) return (YearsAgo / 1e6).ToString(YearsAgo >= 1e8 ? "0" : "0.#", c) + " million years ago";
            return YearsAgo.ToString("N0", c) + " years ago";
        }
    }

    /// <summary>One thing that led to another: how, who argues it, and what Jev judged about it.</summary>
    public sealed class CauseLink
    {
        public TurningPoint From, To;

        /// <summary>One sentence: how the cause worked.</summary>
        public string How;

        /// <summary>Who argues it: author and year.</summary>
        public string Reference;

        /// <summary>Judged probability that the effect would have been unlikely or very different without the cause.</summary>
        public float Need;

        /// <summary>False for a link nobody has judged yet.</summary>
        public bool Judged;

        /// <summary>The law at work, in plain words ("Law of life: ..."); null where the judgment was less than half sure.</summary>
        public string Law;

        /// <summary>The tier whose law it is.</summary>
        public GraphLevel LawLevel;

        /// <summary>What the effect would have been without the cause, in words; empty where nobody judged it.</summary>
        public string Without => !Judged ? "" : Need >= 0.8f ? "hardly possible" : Need >= 0.6f ? "later, or different" : "perhaps the same";
    }

    /// <summary>
    /// The turning points from the Big Bang to now and the links between them (Data/causes.json, Tools/causes/build.py).
    /// The main chain is the way from the Big Bang to now whose links are, taken together, the most needed.
    /// </summary>
    public sealed class CauseWeb
    {
        public const string DataPath = "Data/causes";

        /// <summary>The turning points kept first where there is room for few: the turns everyone can name.</summary>
        static readonly string[] Landmarks =
        {
            "big_bang", "now", "life", "farming", "science", "sapiens", "earth", "first_stars", "upright", "oxygen", "rome", "cities",
            "fire", "land_plants", "heavy_elements", "billions", "algebra", "primates", "written_law", "flowers", "photosynthesis",
            "solar_system", "germs", "writing", "islam", "tools", "out_of_africa", "church", "oceans"
        };

        public readonly List<TurningPoint> Points = new List<TurningPoint>();

        /// <summary>The main chain, from the Big Bang to now.</summary>
        public readonly List<TurningPoint> Chain = new List<TurningPoint>();

        public TurningPoint Now, First;

        sealed class PointRow
        {
            public string id = "", name = "", anchor = "", tier = "", blurb = "";
            public double yearsAgo;
            public int year;
        }

        sealed class LinkRow
        {
            public string from = "", to = "", how = "", law = "";
            [JsonProperty("ref")] public string reference = "";
            public float? need, lawP;
        }

        sealed class LawRow
        {
            public string id = "", text = "", tier = "", say = "";
        }

        sealed class File
        {
            public List<LawRow> laws = new List<LawRow>();
            public List<PointRow> nodes = new List<PointRow>();
            public List<LinkRow> links = new List<LinkRow>();
        }

        /// <summary>Any thread. Throws when the file does not hold a chain from the Big Bang to now.</summary>
        public static CauseWeb Parse(string json, double nowYear)
        {
            File file = JsonConvert.DeserializeObject<File>(json) ?? new File();
            CauseWeb web = new CauseWeb();
            Dictionary<string, TurningPoint> byId = new Dictionary<string, TurningPoint>(StringComparer.Ordinal);
            foreach (PointRow r in file.nodes)
            {
                TurningPoint p = new TurningPoint
                {
                    Id = r.id, Name = r.name, Blurb = r.blurb, Anchor = r.anchor, Year = r.year,
                    YearsAgo = r.yearsAgo <= 0 ? 0 : r.year != 0 ? nowYear - r.year : r.yearsAgo,
                    Level = Tier(r.tier),
                    Rank = Array.IndexOf(Landmarks, r.id)
                };
                p.Arc = Math.Max(DeepTime.Arc(p.YearsAgo), DeepTime.NowArc);
                p.When = p.InWords();
                if (p.Rank < 0) p.Rank = Landmarks.Length;
                byId[p.Id] = p;
                web.Points.Add(p);
            }

            // time order; the file's order breaks ties
            List<TurningPoint> order = new List<TurningPoint>(web.Points);
            web.Points.Sort((a, b) =>
            {
                int c = b.YearsAgo.CompareTo(a.YearsAgo);
                return c != 0 ? c : order.IndexOf(a).CompareTo(order.IndexOf(b));
            });
            for (int i = 0; i < web.Points.Count; i++) web.Points[i].Index = i;

            Dictionary<string, LawRow> laws = new Dictionary<string, LawRow>(StringComparer.Ordinal);
            foreach (LawRow l in file.laws) laws[l.id] = l;
            foreach (LinkRow r in file.links)
            {
                if (!byId.TryGetValue(r.from, out TurningPoint from) || !byId.TryGetValue(r.to, out TurningPoint to)) continue;
                CauseLink link = new CauseLink { From = from, To = to, How = r.how, Reference = r.reference, Need = r.need ?? 0.5f, Judged = r.need.HasValue };
                if (r.lawP >= 0.5f && r.law != null && laws.TryGetValue(r.law, out LawRow law))
                {
                    // the law's own tier, else that of what it brought about
                    link.LawLevel = law.tier.Length > 0 ? Tier(law.tier) : to.Level;
                    string whose = link.LawLevel == GraphLevel.Matter ? "matter" : link.LawLevel == GraphLevel.Life ? "life" : "people";
                    link.Law = "Law of " + whose + ": " + (law.say.Length > 0 ? law.say : law.text);
                }

                from.Effects.Add(link);
                to.Causes.Add(link);
            }

            foreach (TurningPoint p in web.Points)
            {
                p.Causes.Sort((a, b) => b.Need.CompareTo(a.Need));
                p.Effects.Sort((a, b) => b.Need.CompareTo(a.Need));
            }

            byId.TryGetValue("big_bang", out web.First);
            byId.TryGetValue("now", out web.Now);
            if (web.First == null || web.Now == null) throw new FormatException(DataPath + " has no Big Bang or no now");
            web.FindWays();
            return web;
        }

        static GraphLevel Tier(string tier) => tier == "matter" ? GraphLevel.Matter : tier == "life" ? GraphLevel.Life : GraphLevel.Humans;

        /// <summary>
        /// The strongest ways: the needs along a way multiply, and each point keeps the link of the best way that reaches it
        /// from the Big Bang and the best that leads from it to now.
        /// </summary>
        void FindWays()
        {
            float[] from = new float[Points.Count], to = new float[Points.Count];
            from[First.Index] = 1;
            to[Now.Index] = 1;
            foreach (TurningPoint p in Points)
            {
                foreach (CauseLink l in p.Causes)
                {
                    float way = from[l.From.Index] * l.Need;
                    if (way <= from[p.Index]) continue;
                    from[p.Index] = way;
                    p.Back = l;
                }

                if (p.Back == null && p.Causes.Count > 0) p.Back = p.Causes[0];
            }

            for (int i = Points.Count - 1; i >= 0; i--)
            {
                TurningPoint p = Points[i];
                foreach (CauseLink l in p.Effects)
                {
                    float way = to[l.To.Index] * l.Need;
                    if (way <= to[p.Index]) continue;
                    to[p.Index] = way;
                    p.Ahead = l;
                }

                if (p.Ahead == null && p.Effects.Count > 0) p.Ahead = p.Effects[0];
            }

            for (TurningPoint p = Now; p != null; p = p.Back?.From) Chain.Add(p);
            Chain.Reverse();
            if (Chain[0] != First) throw new FormatException(DataPath + ": the way back from now ends at " + Chain[0].Id);
            for (int i = 0; i < Chain.Count; i++) Chain[i].Step = i;
        }
    }
}
