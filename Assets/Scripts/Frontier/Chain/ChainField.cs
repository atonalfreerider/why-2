using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The field everyone in the chain stands in: what keeps others from taking a stream (moats), the laws of competition, what pushes
    /// the field from above and from below, how fast each thing grows, and what may become of each (Tools/frontier/build_moats.py and
    /// build_field.py, every number with its source). Read once on a worker thread; main thread after that.
    /// </summary>
    public sealed class ChainField
    {
        public const string MoatsPath = "Data/frontier/moats", Path = "Data/frontier/field";

        /// <summary>From so many years on a moat is called deep (the rule of build_moats.py): the time a rival with enough money would need.</summary>
        public const float Deep = 5;

        /// <summary>What keeps others from taking a stream that somebody stands in.</summary>
        public sealed class Moat
        {
            /// <summary>The thing, or the kind of work, it belongs to.</summary>
            public string id;

            /// <summary>"deep", "shallow" or "none".</summary>
            public string word;

            /// <summary>How long a rival with enough money would need to get in; for a person at work: how long a newcomer would need.</summary>
            public float years;

            /// <summary>What it is made of, the strongest first, three at most: know-how, scale, crowd, leaving, place, licence, name, learning, money.</summary>
            public string[] kinds = Array.Empty<string>();

            /// <summary>The reason in a few words; who tries, in words; how many they are; who has tried and what became of it.</summary>
            public string says, rivals, tried;

            public int? n;

            /// <summary>Those of the rivals who have a name, four at most; and the thing of the chain each of them is, or null.</summary>
            [JsonIgnore] public (string name, ChainNet.Node node)[] Against = Array.Empty<(string, ChainNet.Node)>();

            /// <summary>Its part of its stream, 0 to 1, of what, and how that is known (measured, derived, judged).</summary>
            public float? share;

            public string shareOf, shareIs;

            /// <summary>What it kept of each dollar that came in, by year: [2024, 0.51]; less than nothing where more was spent than came in.</summary>
            public float[][] margin = Array.Empty<float[]>();

            /// <summary>
            /// How that was counted: work (from the work itself, before interest and tax), tax (before tax, with gains made once), net (after
            /// everything), other. Two things may stand side by side only where it is the same. And whose it is, where a trade has none of its
            /// own: "UMC", "listed grocers worldwide"; for a firm a remark: "nearly all of it paper gain on one bet, OpenAI".
            /// </summary>
            public string keptIs, keptBy;

            /// <summary>What wears it down: technology, environment, rules, rivals or nothing; and how, in words.</summary>
            public string by, wears;

            /// <summary>How fast it wears, 0 to 3; what buyers would do if it alone asked a tenth more, 0 (gone tomorrow) to 3 (nothing).</summary>
            public float wear, price;

            /// <summary>It grows deeper (1), stays (0) or grows shallower (-1).</summary>
            public int trend;

            public string basis, source, url;

            public bool IsDeep => word == "deep";
            public bool Any => word != "none" && word != null;

            /// <summary>"≈ deep moat", "≈ shallow moat", "≈ no moat": how deep one is, is judged, so it never stands without its sign.</summary>
            public string Name => word == "deep" ? "\u2248\u00A0deep moat" : word == "shallow" ? "\u2248\u00A0shallow moat" : "\u2248\u00A0no moat";

            /// <summary>What it keeps of a dollar in the newest year in which that is known, and that year; null and 0 where it is not.</summary>
            public float? Keeps => margin.Length > 0 ? margin[margin.Length - 1][1] : (float?)null;

            public int KeepsIn => margin.Length > 0 ? (int)margin[margin.Length - 1][0] : 0;
        }

        public sealed class From
        {
            /// <summary>measured, derived, judged or assumed.</summary>
            public string basis, source, url, what;
        }

        /// <summary>A law of competition and survival: it holds for firms, for people and for states.</summary>
        public sealed class Law
        {
            public string id, says, more, number, what;

            /// <summary>How well it holds (firmly, mostly, half, weakly), where it does not, what speaks against it, and what would prove it wrong.</summary>
            public string holds, but, against, wrongIf;

            /// <summary>Things in which it is at work today, and why each.</summary>
            public Seen[] seen = Array.Empty<Seen>();

            public string example;
            public From exampleFrom, from;

            /// <summary>What was counted: x (years, or makers) and the part that is left; and of what, in words.</summary>
            public float[][] curve;
            public string curveOf;
        }

        public sealed class Seen
        {
            public string id, why;
            [JsonIgnore] public ChainNet.Node Node;
        }

        /// <summary>Something that shifted the field between two of the years the chain is known for, or shifts it now.</summary>
        public sealed class Push
        {
            public string id, name;

            /// <summary>technology (from above), environment (from below) or rules (from a state's hand).</summary>
            public string kind;

            /// <summary>Between which two years of the chain, and when it pushed; 0 and null where it is under way.</summary>
            public int from, to;
            public int[] when;

            /// <summary>What happened; the number that shows it.</summary>
            public string did, number;

            /// <summary>Under way now: what it is, how fast it goes, since when.</summary>
            public string says, speed;
            public int since;

            /// <summary>Whom it lifted and whom it sank, by id; and those that are no node of the chain, by name.</summary>
            public string[] up = Array.Empty<string>(), down = Array.Empty<string>(), upNames = Array.Empty<string>(), downNames = Array.Empty<string>();

            [JsonIgnore] public ChainNet.Node[] Up = Array.Empty<ChainNet.Node>(), Down = Array.Empty<ChainNet.Node>();

            /// <summary>How large it was, 0 to 1, and of what (0 and null: not counted).</summary>
            public float size;
            public string sizeOf, basis, source, url;

            public bool FromAbove => kind == "technology";
            public bool FromBelow => kind == "environment";
        }

        /// <summary>
        /// What may become of one thing, counted from what became of others like it. For each of <see cref="Odds.years"/> one row: of a
        /// hundred futures so many (<see cref="Odds.shares"/>) are smaller than the number in the same place, 1 being today; a firm that
        /// is gone or bought counts as 0.
        /// </summary>
        public sealed class Fate
        {
            /// <summary>In how many futures it is gone or bought after each of the years, 0 to 1.</summary>
            public float[] gone;
            public float[][] q;

            /// <summary>"leaves" (what stays with it) or, where it loses money and has none to count, "sales" (what comes in).</summary>
            public string of;

            /// <summary>Which others: their size, their pace, their years of losses, what they keep, and whether they had a deep moat.</summary>
            public Like like;
        }

        public sealed class Like
        {
            public string size, pace, keeps;
            public int losses;
            public bool deep;
        }

        /// <summary>Of what a firm keeps beyond the ordinary, the part that is left after each of <see cref="Odds.years"/>: behind a deep moat, and without one.</summary>
        public sealed class Lead
        {
            public float[] deep, others;
            public From from;
        }

        public sealed class Odds
        {
            public int[] years;
            public float[] shares;
            public Dictionary<string, Fate> firms;

            /// <summary>The same rows for any trade, and for those that make goods one can weigh.</summary>
            public float[][] trades, goods;
            public Lead lead;
            public From firmsFrom, tradesFrom;
        }

        sealed class MoatFile
        {
            public Moat[] moats, work;
        }

        sealed class File
        {
            public string asOf;
            public Law[] laws;
            public Push[] pushes, now;
            public float whole;
            public Dictionary<string, object[]> growth;
            public Odds odds;
        }

        /// <summary>What was read, or null while there is nothing.</summary>
        public static ChainField Now { get; internal set; }

        readonly Dictionary<string, Moat> work = new Dictionary<string, Moat>(StringComparer.Ordinal), moats = new Dictionary<string, Moat>(StringComparer.Ordinal);
        readonly Dictionary<string, (float now, float five, string basis)> growth = new Dictionary<string, (float, float, string)>(StringComparer.Ordinal);
        Moat[] byNode = Array.Empty<Moat>();

        public string AsOf { get; private set; }

        /// <summary>The nine laws, in the order in which one is shown them.</summary>
        public IReadOnlyList<Law> Laws { get; private set; }

        /// <summary>The pushes between the years of the chain, and those under way now.</summary>
        public IReadOnlyList<Push> Pushes { get; private set; }

        public IReadOnlyList<Push> UnderWay { get; private set; }

        /// <summary>How fast everything the world makes grew in the last year: who grows more slowly loses ground.</summary>
        public float Whole { get; private set; }

        public Odds Chances { get; private set; }

        /// <summary>What protects a thing today, or null where nobody looked it up (and in years before today, for which it was not).</summary>
        public Moat Of(ChainNet.Node n) => n == null || ChainState.Net == null || !ChainState.Net.Today || n.Index >= byNode.Length ? null : byNode[n.Index];

        /// <summary>The same of a firm of the map or a trade, by its id, whatever year the Tree shows: not all of them stand in the chain.</summary>
        public Moat OfFirm(string id) => id != null && moats.TryGetValue(id, out Moat m) ? m : null;

        /// <summary>The same by a kind of work: "nurse", "surgeon" (web.json).</summary>
        public Moat OfWork(string id) => id != null && work.TryGetValue(id, out Moat m) ? m : null;

        /// <summary>How fast a thing grew in the last year, as a part of itself (0.93: nearly twice as large), and a year on average over five; basis null: not known.</summary>
        public (float now, float five, string basis) Growth(ChainNet.Node n) => n != null && growth.TryGetValue(n.id, out (float, float, string) g) ? g : (0, float.NaN, null);

        /// <summary>What may become of it: a firm by firms like it, a trade by how trades have changed; null for places and people.</summary>
        public Fate FateOf(ChainNet.Node n)
        {
            if (n == null || Chances == null) return null;
            if (n.kind == "company") return Chances.firms.TryGetValue(n.id, out Fate f) ? f : null;
            return n.kind == "industry" ? trade : n.kind == "good" ? good : null;
        }

        Fate trade, good;

        /// <summary>The chance (0 to 1) that a thing is at least so many times as large as today after so many years (any number up to the last).</summary>
        public float AtLeast(Fate f, float times, float years)
        {
            float[] shares = Chances.shares;
            float Chance(float[] q)
            {
                if (times <= q[0]) return 1 - (q[0] > 0 ? 0.01f * shares[0] * Mathf.Clamp01(times / q[0]) : 0);
                for (int i = 1; i < q.Length; i++)
                {
                    if (times <= q[i]) return 1 - 0.01f * Mathf.Lerp(shares[i - 1], shares[i], q[i] > q[i - 1] ? (times - q[i - 1]) / (q[i] - q[i - 1]) : 1);
                }

                return 0.01f * (100 - shares[q.Length - 1]) * Mathf.Exp(-3f * (times / Mathf.Max(1e-3f, q[q.Length - 1]) - 1));
            }

            int[] at = Chances.years;
            float before = times <= 1 ? 1 : 0;
            if (years <= 0) return before;
            for (int i = 0, last = 0; i < at.Length; last = at[i++])
            {
                float now = Chance(f.q[i]);
                if (years <= at[i]) return Mathf.Lerp(before, now, (years - last) / (at[i] - last));
                before = now;
            }

            return before;
        }

        /// <summary>
        /// How much of what a firm keeps beyond the ordinary (its gold) is left after so many years, 1 being all of it: rivals take the
        /// gold first, and more of it stays behind a deep moat. So the gold is the least sure part of a crown, not the surest.
        /// </summary>
        public float LeadLeft(bool deep, float years)
        {
            if (Chances?.lead == null || years <= 0) return 1;
            float[] left = deep ? Chances.lead.deep : Chances.lead.others;
            float before = 1;
            for (int i = 0, last = 0; i < left.Length; last = Chances.years[i++])
            {
                if (years <= Chances.years[i]) return Mathf.Lerp(before, left[i], (years - last) / (Chances.years[i] - last));
                before = left[i];
            }

            return before;
        }

        /// <summary>How many times as large as today it is in the future that so many of a hundred do not reach (50: the middle one).</summary>
        public float Times(Fate f, float share, int row)
        {
            float[] shares = Chances.shares, q = f.q[row];
            for (int i = 1; i < q.Length; i++)
            {
                if (share <= shares[i]) return Mathf.Lerp(q[i - 1], q[i], Mathf.Clamp01((share - shares[i - 1]) / (shares[i] - shares[i - 1])));
            }

            return q[q.Length - 1];
        }

        /// <summary>Any thread. Null texts give an empty field: what is not known is not shown.</summary>
        public static ChainField Load(string moatText, string fieldText)
        {
            ChainField c = new ChainField();
            MoatFile m = string.IsNullOrEmpty(moatText) ? new MoatFile() : JsonConvert.DeserializeObject<MoatFile>(moatText);
            foreach (Moat x in m.moats ?? Array.Empty<Moat>()) c.moats[x.id] = x;
            foreach (Moat x in m.work ?? Array.Empty<Moat>()) c.work[x.id] = x;
            File f = string.IsNullOrEmpty(fieldText) ? new File() : JsonConvert.DeserializeObject<File>(fieldText);
            c.AsOf = f.asOf;
            c.Laws = f.laws ?? Array.Empty<Law>();
            c.Pushes = f.pushes ?? Array.Empty<Push>();
            c.UnderWay = f.now ?? Array.Empty<Push>();
            c.Whole = f.whole;
            c.Chances = f.odds;
            if (f.growth != null)
            {
                foreach (KeyValuePair<string, object[]> g in f.growth) c.growth[g.Key] = (Convert.ToSingle(g.Value[0]), g.Value[1] == null ? float.NaN : Convert.ToSingle(g.Value[1]), (string)g.Value[2]);
            }

            if (f.odds != null)
            {
                c.trade = new Fate { q = f.odds.trades, gone = new float[f.odds.years.Length], of = "leaves" };
                c.good = new Fate { q = f.odds.goods, gone = new float[f.odds.years.Length], of = "leaves" };
            }

            return c;
        }

        /// <summary>"Samsung, Intel; Empyrean in China" -> the names in it, and the things of the chain they mean. What is no name ("millions of small firms") is left out.</summary>
        static (string, ChainNet.Node)[] Named(string who, ChainNet net)
        {
            List<(string, ChainNet.Node)> all = new List<(string, ChainNet.Node)>();
            foreach (string part in (who ?? "").Split(',', ';'))
            {
                string name = part.Trim();
                foreach (string end in new[] { " (", " with ", " in ", " and " })
                {
                    int at = name.IndexOf(end, StringComparison.Ordinal);
                    if (at > 0) name = name.Substring(0, at);
                }

                if (name.StartsWith("and ", StringComparison.Ordinal)) name = name.Substring(4);
                if (name.Length == 0 || !char.IsUpper(name[0]) && !(name.Length > 1 && char.IsUpper(name[1])) || name.Split(' ').Length > 3 || name.IndexOf('\'') >= 0) continue;
                ChainNet.Node node = null;
                foreach (ChainNet.Node n in net.Nodes)
                {
                    if (n.kind != "company" || n.name == null) continue;
                    if (string.Equals(n.name, name, StringComparison.OrdinalIgnoreCase) || n.name.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase) || n.name.IndexOf("(" + name + ")", StringComparison.OrdinalIgnoreCase) >= 0) node = n;
                }

                all.Add((name, node));
                if (all.Count == 4) break;
            }

            return all.ToArray();
        }

        /// <summary>Finds the things the field speaks of among those of the chain.</summary>
        internal void Join(ChainNet net)
        {
            byNode = new Moat[net.Nodes.Count];
            foreach (ChainNet.Node n in net.Nodes) byNode[n.Index] = moats.TryGetValue(n.id, out Moat m) ? m : null;
            foreach (Moat m in moats.Values) m.Against = Named(m.rivals, net);
            foreach (Law l in Laws)
            {
                foreach (Seen s in l.seen) s.Node = net.Of(s.id);
                l.seen = Array.FindAll(l.seen, s => s.Node != null);
            }

            ChainNet.Node[] All(string[] ids) => Array.FindAll(Array.ConvertAll(ids ?? Array.Empty<string>(), net.Of), n => n != null);
            foreach (IReadOnlyList<Push> list in new[] { Pushes, UnderWay })
            {
                foreach (Push p in list) (p.Up, p.Down) = (All(p.up), All(p.down));
            }
        }
    }

    /// <summary>Reads the field after the chain itself (<see cref="ChainLayer"/>, 50) and before all that shows it.</summary>
    public sealed class ChainFieldLayer : GraphLayer
    {
        public override int Order => 60;

        public override IEnumerable<string> RequiredTexts => new[] { ChainField.MoatsPath, ChainField.Path };

        ChainField field;

        public override void Prepare(GraphContext ctx) => field = ChainField.Load(ctx.Text(ChainField.MoatsPath), ctx.Text(ChainField.Path));

        public override void Upload(GraphContext ctx)
        {
            ChainField.Now = null;
            if (field == null || ChainState.Net == null) return;
            field.Join(ChainState.Net);
            ChainField.Now = field;
            ChainScene.Reset();
        }

        public override void Tick(GraphContext ctx, CameraRig rig) => ChainScene.Tick();

        void OnDestroy()
        {
            if (ChainField.Now == field) ChainField.Now = null;
        }
    }
}
