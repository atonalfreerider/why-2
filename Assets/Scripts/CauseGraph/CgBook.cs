using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Why.CauseGraph
{
    /// <summary>What a body of the graph is.</summary>
    public enum CgKind { Law, Open, Rule, Player, Drive, Outcome, Cause, Named, Good, Proposal }

    /// <summary>What a link of the graph says. The first four mean "cannot do without" and run from below to above.</summary>
    public enum CgLinkKind { Stands, Works, Through, Moves, Acts, Feeds, Quiets, Push, Stream }

    public sealed class CgSign
    {
        public string sign = "", means = "";
    }

    /// <summary>A player by name at one of three moments: growth a year (0.05 = 5 in 100), what it sells or makes, 0 grey .. 1 gold, and where it stands.</summary>
    public sealed class CgWhen
    {
        public string at = "", says = "";
        public float growth, sold, tone;
        public float[] wide, tall;
    }

    /// <summary>What is likely next for a kind of player: a thing that is counted, where it stands and where it will probably stand, with a range (four in five).</summary>
    public sealed class CgComing
    {
        public string name = "", now = "", why = "", url = "";
        public CgThen[] then = Array.Empty<CgThen>();
    }

    public sealed class CgThen
    {
        public string at = "", middle = "", low = "", high = "";
    }

    /// <summary>Somebody who sells a good to swarms today.</summary>
    public sealed class CgSeller
    {
        public string name = "", sells = "", price = "", income = "", url = "";
    }

    /// <summary>Somebody who stood in such a throat before, and what broke it ("" if nothing did).</summary>
    public sealed class CgPast
    {
        public string name = "", text = "", broke = "", url = "";
        public int since;
    }

    /// <summary>One body of the graph, as Tools/graph/export.py writes it. Places are in units of the graph, y up from its lowest law.</summary>
    public sealed class CgNode
    {
        public string id = "", kind = "", level = "", name = "", says = "";

        /// <summary>0 matter, 1 life, 2 mind.</summary>
        public int tier;

        /// <summary>Years ago since when it is at work; -1: from before the Big Bang (it stands on the white star).</summary>
        public double ago;

        /// <summary>Radius in units of the graph (of a good: half the width of its throat).</summary>
        public float size;

        /// <summary>What rests on it, counted (a law 1, a kind of player 4, a cause among people 0.2), and how many laws and causes that are.</summary>
        public float count;
        public int laws, people;

        public float[] wide, tall, wideOpen, tallOpen;

        // rules that are not in the book of laws, and the open step
        public string title = "", who = "", line = "", said = "", measured = "", breaks = "", grade = "", source = "", url = "";
        public CgSign[] signs = Array.Empty<CgSign>();

        // players
        public string left = "", right = "", weights_how = "";
        public CgComing[] coming = Array.Empty<CgComing>();

        // wants and fears: -1 fear, +1 want; causes: +1 lifts, -1 lowers
        public int side;
        public float share;
        public string faces = "";

        // causes
        public int strength;
        public bool acts;
        public string found = "", how = "", against = "";
        [JsonProperty("for")] public string outcome = "";

        // by name
        public CgWhen[] when = Array.Empty<CgWhen>();
        public float[] sizes = Array.Empty<float>();

        // goods: how few can supply it, how badly the need is met, how likely a giant gives it away, what room that leaves (all judged, 0..1)
        public float few, open, giant, room;

        // what small sellers there really took in thirty days (measured), and as what share of its strands that is drawn (0..1)
        public CgTaken taken;
        public float paid;
        public string pay = "", number = "";
        public CgSeller[] sellers = Array.Empty<CgSeller>();
        public CgPast[] past = Array.Empty<CgPast>();

        [JsonIgnore] public int Index { get; internal set; }
        [JsonIgnore] public CgKind Kind { get; internal set; }

        /// <summary>The group that opens and shuts it (index into <see cref="CgBook.groups"/>), or -1: it always stands.</summary>
        [JsonIgnore] public int Group { get; internal set; } = -1;

        /// <summary>Links (indices into <see cref="CgBook.links"/>) to what it cannot do without, and to what cannot do without it.</summary>
        [JsonIgnore] public int[] Below { get; internal set; } = Array.Empty<int>();
        [JsonIgnore] public int[] Above { get; internal set; } = Array.Empty<int>();

        /// <summary>All its other links.</summary>
        [JsonIgnore] public int[] Beside { get; internal set; } = Array.Empty<int>();

        public bool IsLaw => Kind == CgKind.Law || Kind == CgKind.Rule || Kind == CgKind.Open;
    }

    /// <summary>
    /// Of a stream, measured: how many small sellers were looked at, how many of them earned in the last thirty days, what the middle one of these and
    /// the largest took, in dollars; and in the largest shop of small tools how many makers live there and how many users the one in the middle had.
    /// </summary>
    public sealed class CgTaken
    {
        public int read, earn, makers, tools, users;
        public double middle, most;
        public string source = "", url = "", shop = "", shopUrl = "";
    }

    public sealed class CgLink
    {
        public string from = "", to = "", kind = "", why = "";
        public float part = 1;
        public int sign = 1;

        [JsonIgnore] public int A { get; internal set; }
        [JsonIgnore] public int B { get; internal set; }
        [JsonIgnore] public CgLinkKind Kind { get; internal set; }

        /// <summary>
        /// Of all that B stands on, the one it stands on first: the nearest below it (a cause: the want or fear it works through most). These links alone make a
        /// tree, and it is them one sees at rest.
        /// </summary>
        [JsonIgnore] public bool Main { get; internal set; }

        /// <summary>B cannot do without A.</summary>
        [JsonIgnore] public bool Bears => Kind <= CgLinkKind.Moves;
    }

    public sealed class CgGroup
    {
        public string id = "", name = "", says = "";
        public int many;
    }

    public sealed class CgTested
    {
        public float links, news;
        public int shocks;
        public string says = "";
    }

    /// <summary>
    /// The graph of causes: what rests on what, from the laws of matter up to four kinds of players (Data/graph/graph.json, written by
    /// Tools/graph/export.py). Only data: no Unity objects, may be read on a worker thread.
    /// </summary>
    public sealed class CgBook
    {
        public const string Path = "Data/graph/graph";

        public string note = "", made = "";
        public Dictionary<string, float> top = new Dictionary<string, float>();
        public CgGroup[] groups = Array.Empty<CgGroup>();
        public CgTested tested = new CgTested();
        public CgNode[] nodes = Array.Empty<CgNode>();
        public CgLink[] links = Array.Empty<CgLink>();

        [JsonIgnore] public static CgBook Current { get; internal set; }

        readonly Dictionary<string, int> index = new Dictionary<string, int>();

        public CgNode Of(string id) => id != null && index.TryGetValue(id, out int i) ? nodes[i] : null;

        public int GroupOf(string id) => Array.FindIndex(groups, g => g.id == id);

        /// <summary>Height of the topmost law in a shape ("wide" or "tall").</summary>
        public float Top(string shape) => top.TryGetValue(shape, out float t) ? t : 9;

        public static CgBook Load(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            CgBook b = JsonConvert.DeserializeObject<CgBook>(text);
            b.Bind();
            return b;
        }

        /// <summary>Adds bodies that are not in the file (the proposals), before anything is drawn. Their links may name any body.</summary>
        public void Add(IReadOnlyCollection<CgNode> more, IReadOnlyCollection<CgLink> ties)
        {
            var n = new List<CgNode>(nodes);
            n.AddRange(more);
            var l = new List<CgLink>(links);
            l.AddRange(ties);
            nodes = n.ToArray();
            links = l.ToArray();
            Bind();
        }

        void Bind()
        {
            index.Clear();
            for (int i = 0; i < nodes.Length; i++)
            {
                CgNode n = nodes[i];
                n.Index = i;
                index[n.id] = i;
                n.Kind = (CgKind)Enum.Parse(typeof(CgKind), n.kind, true);
                n.Group = n.Kind == CgKind.Cause || n.Kind == CgKind.Outcome ? GroupOf(n.level) : n.Kind == CgKind.Named ? GroupOf("names")
                    : n.Kind == CgKind.Good || n.Kind == CgKind.Proposal ? GroupOf("streams") : -1;
            }

            var below = new List<int>[nodes.Length];
            var above = new List<int>[nodes.Length];
            var beside = new List<int>[nodes.Length];
            for (int i = 0; i < nodes.Length; i++) (below[i], above[i], beside[i]) = (new List<int>(), new List<int>(), new List<int>());
            for (int k = 0; k < links.Length; k++)
            {
                CgLink l = links[k];
                l.A = index[l.from];
                l.B = index[l.to];
                l.Kind = (CgLinkKind)Enum.Parse(typeof(CgLinkKind), l.kind, true);
                if (l.Bears)
                {
                    below[l.B].Add(k);
                    above[l.A].Add(k);
                }
                else
                {
                    beside[l.A].Add(k);
                    beside[l.B].Add(k);
                }
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                (nodes[i].Below, nodes[i].Above, nodes[i].Beside) = (below[i].ToArray(), above[i].ToArray(), beside[i].ToArray());
                CgLink first = null;
                float best = float.MinValue;
                foreach (int k in nodes[i].Below)
                {
                    CgLink l = links[k];
                    float near = l.Kind == CgLinkKind.Through ? 100 + l.part : l.Kind == CgLinkKind.Works ? 0 : nodes[l.A].wide?[1] ?? 0;
                    if (near <= best) continue;
                    (best, first) = (near, l);
                }

                if (first != null) first.Main = true;
            }
        }

        /// <summary>Everything that cannot do without this body, at any distance: steps away (1 stands right on it), 0 for itself, -1 for the rest.</summary>
        public int[] RestsOn(int node) => Walk(node, true);

        /// <summary>Everything this body cannot do without, at any distance.</summary>
        public int[] StandsOn(int node) => Walk(node, false);

        int[] Walk(int from, bool up)
        {
            int[] far = new int[nodes.Length];
            for (int i = 0; i < far.Length; i++) far[i] = -1;
            var queue = new Queue<int>();
            far[from] = 0;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                foreach (int k in up ? nodes[i].Above : nodes[i].Below)
                {
                    int j = up ? links[k].B : links[k].A;
                    if (far[j] >= 0) continue;
                    far[j] = far[i] + 1;
                    queue.Enqueue(j);
                }
            }

            return far;
        }
    }
}
