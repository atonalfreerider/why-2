using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Why.Frontier
{
    /// <summary>
    /// The kinds of work one can look at from inside: how much money runs past somebody who does it, how much of it stays, how hard they
    /// are to replace, and what else a person can put out (Tools/frontier/build_web.py and build_work.py, every number with its source).
    /// Read once on a worker thread; what keeps others from their place comes from <see cref="ChainField"/>.
    /// </summary>
    public sealed class PersonNet
    {
        public const string Path = "Data/frontier/web", WordsPath = "Data/frontier/person-work";

        /// <summary>One kind of work, and the average person who does it.</summary>
        public sealed class Work
        {
            public string id, who, kind, zone, at, flowIs, gate, scale, source, basis;

            /// <summary>Dollars a year that run past, what is kept of them, that as a part of one, and what the pattern over all kinds would let them keep.</summary>
            public double flows, keeps, share, law;

            /// <summary>How hard to replace, 0 (anyone, after a few days) to 4 (nobody else today).</summary>
            public float rare;

            /// <summary>How much of the work a machine could do, 0 to 1 (judged).</summary>
            public float machine;

            /// <summary>Jobs of this kind in ten years against today, a part of one; null: nobody counted.</summary>
            public float? growth;

            public double? people;

            /// <summary>What the work is made of: things, care, knowledge, adding up to 1.</summary>
            public float[] tiers = { 0, 0, 1 };

            /// <summary>The river is a pile of savings, not a year's stream: it cannot be set beside the others.</summary>
            public bool stock;

            /// <summary>As they are called on their stage ("A nurse"), and beside their light among all kinds of work ("Nurse").</summary>
            [JsonIgnore] public string Title, Short;

            /// <summary>Who pays, many of them, which people of the map they may stand for, which output is their own work, and how that is called.</summary>
            [JsonIgnore] public string Payer, Many, Stands, First = "hours", Called = "Work";

            /// <summary>Of a hundred parts of what the river runs through, how many they own (a founder's slice of the firm); 0: not said.</summary>
            [JsonIgnore] public int Parts;

            /// <summary>What keeps others from this place, how long a newcomer would need, and what wears it down: judged, as for everything on the Tree.</summary>
            [JsonIgnore] public ChainField.Moat Moat;

            [JsonIgnore] public int Index;

            [JsonIgnore] public bool Person => kind == "person";

            /// <summary>It catches by itself: whoever owns it stands dry beside the river.</summary>
            [JsonIgnore] public bool Owns => scale == "while asleep" && First != "made-once" && First != "content" && First != "hours" || id == "share-saver";

            /// <summary>Too much for one body to hold: a ring instead of a round light.</summary>
            [JsonIgnore] public bool Giant => !Person || keeps > 3e6;
        }

        /// <summary>One of the fourteen things a person can put out.</summary>
        public sealed class Output
        {
            public string id, name, needs;
            public string[] reaches = Array.Empty<string>();

            /// <summary>Dollars a year: the lowest tenth or quarter, the middle, the best tenth.</summary>
            public double? low, middle, high;

            /// <summary>Years until it pays; of one, how many never get there.</summary>
            public float? until, fails;

            public bool asleep, grows;
            public float[] tiers = { 0, 0, 1 };
            [JsonIgnore] public string Called;
            [JsonIgnore] public int Index;
        }

        /// <summary>A place that grows, or shrinks.</summary>
        public sealed class Centre
        {
            public string id, name, at;
            public float? growth, nextShare;
            public float[] tiers = { 0, 0, 1 };

            /// <summary>How much it draws, 0.06 to 1.</summary>
            [JsonIgnore] public float Pull;
        }

        public sealed class Fame
        {
            /// <summary>Followers, and how many accounts have more.</summary>
            public double[][] accounts = Array.Empty<double[]>();

            /// <summary>Followers, and what the middle maker with so many earns a year.</summary>
            public double[][] income = Array.Empty<double[]>();

            /// <summary>By the name of the place: minutes until half of all who will ever see a post have seen it; how many see one on average.</summary>
            public object[][] halfLifeMinutes = Array.Empty<object[]>(), viewsPerPost = Array.Empty<object[]>();

            /// <summary>Of one who has over 10,000 followers how many pass 100,000 within a year; of one over that, a million.</summary>
            public object[][] climb = Array.Empty<object[]>();

            /// <summary>The number that stands beside a name in one of these lists.</summary>
            public static double Beside(object[][] list, string name)
            {
                foreach (object[] row in list)
                {
                    if (row.Length > 1 && string.Equals(row[0] as string, name, StringComparison.OrdinalIgnoreCase)) return Convert.ToDouble(row[1], System.Globalization.CultureInfo.InvariantCulture);
                }

                return 0;
            }

            /// <summary>What the middle maker with so many followers earns a year: between two counted ones along the line that joins them, nothing below the first.</summary>
            public double Pays(double followers)
            {
                if (income.Length == 0 || followers < income[0][0]) return 0;
                for (int i = 1; i < income.Length; i++)
                {
                    if (followers > income[i][0]) continue;
                    double t = Math.Log(followers / income[i - 1][0]) / Math.Log(income[i][0] / income[i - 1][0]);
                    return income[i - 1][1] * Math.Pow(income[i][1] / income[i - 1][1], t);
                }

                return income[income.Length - 1][1];
            }
        }

        public readonly List<Work> Works = new List<Work>();
        public readonly List<Output> Outputs = new List<Output>();
        public readonly List<Centre> Centres = new List<Centre>();
        public readonly Dictionary<string, double> Lands = new Dictionary<string, double>(StringComparer.Ordinal);
        public Fame Seen { get; private set; } = new Fame();
        public string[] RareIs { get; private set; } = Array.Empty<string>();

        /// <summary>What nine in ten who work full time in the United States do not reach, dollars a year: beyond it what stays is gold.</summary>
        public double GoldFrom { get; private set; } = 159692;

        /// <summary>How the yearly sales of the largest firms changed after rising prices: over so many years, at the shares <see cref="FirmShares"/>, as a multiple.</summary>
        public readonly Dictionary<int, double[]> Firms = new Dictionary<int, double[]>();

        public double[] FirmShares { get; private set; } = Array.Empty<double>();

        readonly Dictionary<string, Work> byId = new Dictionary<string, Work>(StringComparer.Ordinal);
        readonly Dictionary<string, Output> outputs = new Dictionary<string, Output>(StringComparer.Ordinal);
        readonly Dictionary<string, Centre> centres = new Dictionary<string, Centre>(StringComparer.Ordinal);

        public Work Of(string id) => id != null && byId.TryGetValue(id, out Work w) ? w : null;

        /// <summary>A kind of work by its id or a part of it ("nurse", "founder").</summary>
        public Work Find(string said)
        {
            if (string.IsNullOrEmpty(said) || said == "none") return null;
            if (Of(said) is Work w) return w;
            foreach (Work k in Works)
            {
                if (k.Person && (k.id.EndsWith(said, StringComparison.OrdinalIgnoreCase) || k.id.StartsWith(said, StringComparison.OrdinalIgnoreCase))) return k;
            }

            return null;
        }

        public Output Out(string id) => id != null && outputs.TryGetValue(id, out Output o) ? o : null;
        public Centre Place(string id) => id != null && centres.TryGetValue(id, out Centre c) ? c : null;

        /// <summary>Another kind of work that is about as hard to replace and past which about as much runs, or null.</summary>
        public Work Like(float rare, double flows, Work not)
        {
            Work best = null;
            double least = 1;
            foreach (Work w in Works)
            {
                if (!w.Person || w == not || w.stock || w.flows <= 0) continue;
                double r = Math.Abs(w.rare - rare) / 0.15, f = Math.Abs(Math.Log10(w.flows / Math.Max(1, flows))) / 0.3;
                if (r > 1 || f > 1 || r + f >= 2 * least) continue;
                least = (r + f) / 2;
                best = w;
            }

            return best;
        }

        // ---- reading

        sealed class Web
        {
            public Work[] work;
            public Output[] outputs;
            public Centre[] centres;
            public Fame fame;
            public string[] rareIs;
            public double goldFrom;
            public Dictionary<string, double> land;
        }

        sealed class Said
        {
            public string id, title, @short, payer, many, stands, first, called, source;
            public int parts;
        }

        sealed class Growth
        {
            public double[] shares;
            public Dictionary<string, double[]> times;
        }

        sealed class Words
        {
            public Said[] work;
            public Dictionary<string, string> names;
            public Growth firms;
        }

        public static PersonNet Load(string web, string words)
        {
            // what nobody knows is null in the file and stays as it is here
            JsonSerializerSettings leave = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
            Web w = JsonConvert.DeserializeObject<Web>(web, leave);
            Words s = JsonConvert.DeserializeObject<Words>(words, leave);
            PersonNet net = new PersonNet { Seen = w.fame ?? new Fame(), RareIs = w.rareIs ?? Array.Empty<string>(), GoldFrom = w.goldFrom };
            foreach (KeyValuePair<string, double> l in w.land) net.Lands[l.Key] = l.Value;
            Dictionary<string, Said> said = new Dictionary<string, Said>(StringComparer.Ordinal);
            foreach (Said x in s.work) said[x.id] = x;
            foreach (Work k in w.work)
            {
                k.Index = net.Works.Count;
                net.Works.Add(k);
                net.byId[k.id] = k;
                k.Moat = new ChainField.Moat { id = k.id, word = "none", says = "", by = "nothing", wears = "" };
                if (!said.TryGetValue(k.id, out Said x)) continue;
                k.Title = x.title;
                k.Short = x.@short ?? k.who;
                k.Payer = x.payer;
                k.Many = x.many;
                k.Stands = x.stands;
                k.First = x.first ?? "hours";
                k.Called = x.called ?? "Work";
                k.Parts = x.parts;
                k.source = x.source ?? k.source;
            }

            foreach (Output o in w.outputs)
            {
                o.Index = net.Outputs.Count;
                o.Called = s.names != null && s.names.TryGetValue(o.id, out string called) ? called : o.name;
                net.Outputs.Add(o);
                net.outputs[o.id] = o;
            }

            foreach (Centre c in w.centres)
            {
                // money there grows so much a year; where only its jobs were counted, that is over ten
                c.Pull = PersonLaw.Pull(c.growth ?? c.nextShare / 10 ?? 0);
                net.Centres.Add(c);
                net.centres[c.id] = c;
            }

            if (s.firms != null)
            {
                net.FirmShares = s.firms.shares;
                foreach (KeyValuePair<string, double[]> t in s.firms.times) net.Firms[int.Parse(t.Key)] = t.Value;
            }

            return net;
        }

        /// <summary>Takes what is known of moats from where the whole chain has it.</summary>
        public void Join(ChainField field)
        {
            foreach (Work k in Works)
            {
                if (field?.OfWork(k.id) is ChainField.Moat m) k.Moat = m;
            }
        }

        /// <summary>
        /// The kind of work nearest to somebody of the map: of those that may stand for what they do, the one whose pay is nearest in steps
        /// of ten, one of another land half a step further off. stands: null if nobody knows what they do. Null: they have no river of their own
        /// (at home, at school, retired).
        /// </summary>
        public Work Nearest(string stands, string zone, double income)
        {
            Work best = null;
            double least = double.PositiveInfinity;
            foreach (Work w in Works)
            {
                if (!w.Person || string.IsNullOrEmpty(w.Stands) || stands != null && w.Stands != stands) continue;
                double off = Off(w, zone, income);
                if (off >= least) continue;
                least = off;
                best = w;
            }

            return best;
        }

        /// <summary>How far a kind of work is from somebody's pay, in steps of ten; one of another land is half a step further off.</summary>
        public static double Off(Work w, string zone, double income) => Math.Abs(Math.Log10(Math.Max(1, income) / Math.Max(1, w.keeps))) + (w.zone == zone ? 0 : 0.5);
    }
}
