using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What is said while something has stopped, and the few words the hands on the necks need.</summary>
    public static partial class ChainWords
    {
        static ChainStory stopOf;
        static bool stopBack;
        static int stopDay = -1, stopScene = -1, stopSteps = -1;
        static string stopLine;

        /// <summary>Everything that will be said of a stop, one after the other.</summary>
        internal static IEnumerable<string> Told(ChainStory of)
        {
            for (int k = 0; k < of.Scenes; k++) yield return Say(of.Head(of.From(k)), of.Line(k));
        }

        /// <summary>
        /// What is said of the month shown. While it runs the line above keeps the time at which that became true, or of the last mark that has
        /// gone by since, so that one has the time to read it; at rest it is the month one has chosen.
        /// </summary>
        static string Stopped()
        {
            ChainStory of = ChainState.Story;
            float since = ChainState.Months;
            int scene = of.SceneAt(since);
            if (ChainState.Running) since = scene > 0 && scene == of.Scenes - 1 ? of.Ends : of.Passed(since);
            int day = since < 1 ? Mathf.RoundToInt(ChainStory.Days * since) : 100 * Mathf.FloorToInt(since + 0.01f);
            int steps = of.Steps(scene);
            if (day == stopDay && scene == stopScene && steps == stopSteps && stopOf == of && stopBack == ChainState.Returning) return stopLine;
            (stopDay, stopScene, stopSteps, stopOf, stopBack) = (day, scene, steps, of, ChainState.Returning);
            return stopLine = stopBack ? Say("It runs again.", "The sap comes back from below.") : Say(of.Head(since), of.Line(scene));
        }

        /// <summary>
        /// How much is left, in five words and no number: of 21 real stops the rule told whether something falls in 18, how far often far off
        /// (Tools/frontier/predict/stops/STOPS.md).
        /// </summary>
        static readonly string[] Amounts = { "nearly all", "most", "about half", "little", "hardly any" };

        /// <summary>Which of the five words for this part of a whole, 0 "nearly all" to 4 "hardly any": the borders lie at 85, 60, 40 and 15 of 100.</summary>
        public static int StopStep(float left)
        {
            int of = Mathf.RoundToInt(100 * Mathf.Clamp01(left));
            return of >= 85 ? 0 : of >= 60 ? 1 : of >= 40 ? 2 : of >= 15 ? 3 : 4;
        }


        public static string StopAmount(int step) => Amounts[step];

        /// <summary>What stands under a name once its stock is gone: "most left"; of what still makes nearly all of it, that it is a little short.</summary>
        public static string StopLeft(int step) => step == 0 ? "a little short" : Amounts[step] + " left";

        /// <summary>The same where it is money that fails to come.</summary>
        public static string StopIncome(int step, bool many) => step == 2 ? "half " + (many ? "their" : "its") + " income left" : Amounts[step] + " income left";

        /// <summary>How much of the work that the tree shows goes on, in the same five words. Of what it does not draw it knows nothing: that stands on electricity too.</summary>
        public static string StillDone(int step, int rows) =>
            rows < 3 ? "Of the work drawn here," + (rows == 2 ? "\n" : " ") + Amounts[step] + " is still done." : "Of the work drawn\nhere, " + Amounts[step] + "\nis still done.";

        /// <summary>The number for all work, for whoever asks for it: only what is drawn is counted as lost, so it is that much at least. <paramref name="lost"/>: 0 to 1.</summary>
        internal static string Lost(double lost, int of) => lost * of < 0.995 ? "Of the work drawn here hardly any is lost" : "At least " + OfAll(lost, of) + " of all work is lost";

        [Serializable]
        sealed class Tried { public int of, whether; }

        static Tried tried;

        /// <summary>How the rule did on real stops, from the file that Tools/frontier/predict/stops writes.</summary>
        public static string StopsTried()
        {
            tried ??= JsonUtility.FromJson<Tried>(Resources.Load<TextAsset>("Data/frontier/stops-tried").text);
            return $"Tried on {tried.of} real stops: whether, right in {tried.whether}.\nHow much, often far off.";
        }

        /// <summary>What a leaf is while leaves fall, or null where the usual line is as true.</summary>
        internal static string Fallen()
        {
            if (ChainState.Shock == null) return null;
            ChainNet net = ChainState.Net;
            // in a past year it is the same part of all that was made then
            return $"A lost plate is ${(net.Today ? "1 billion" : Count(1e9 * net.Moments[net.Now].gdp / net.Moments[net.Moments.Count - 1].gdp))} a year that no longer comes";
        }

        /// <summary>What the rings of steel are, where one asks for power and sees the most of them; else null.</summary>
        internal static string Ringed() =>
            ChainState.Net != null && ChainState.Net.Today && FrontierState.Lens == Lens.Power && ChainState.Main == null && ChainState.Land < 0 ? "At each ring of steel a state can stop the flow" : null;

        static readonly Dictionary<string, string> States = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["netherlands"] = "the Netherlands", ["congo"] = "Congo", ["fed"] = "America's central bank", ["pboc"] = "China's central bank", ["ecb"] = "Europe's central bank"
        };

        /// <summary>A state as one says it in a sentence, from the word the file has for it.</summary>
        internal static string StateOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            if (States.TryGetValue(id, out string name)) return name;
            int zone = FrontierRoot.Land.ZoneOf(id);
            return zone >= 0 ? Country(zone) : char.ToUpperInvariant(id[0]) + id.Substring(1);
        }

        /// <summary>Under what a thing does, smaller, whose hand lies on it today; nothing where there is none.</summary>
        internal static string Held(ChainNet.Node n) =>
            ChainState.Net.Today && ChainHands.Now?.Of(n.Index) != null ? "\n<size=85%><color=#AEB9C9>" + Upper(ChainHands.Now.Said(n.Index)) + "." : "";

        /// <summary>A part of a whole in a word: "a fifth".</summary>
        internal static string PartOf(float share) =>
            share < 0.04f ? "a little" : share < 0.08f ? "one in twenty" : share < 0.14f ? "a tenth" : share < 0.23f ? "a fifth" : share < 0.29f ? "a quarter" : share < 0.42f ? "a third" :
            share < 0.59f ? "half" : share < 0.71f ? "two thirds" : share < 0.86f ? "three quarters" : "nearly all";

        /// <summary>A part of all that is worked for in the world: "≈ 4 of 100", "Less than ≈ 1 of 100".</summary>
        internal static string OfAll(double part, int of) =>
            (part * of < 0.995 ? "Less than \u2248 1" : "\u2248 " + Math.Round(part * of).ToString("0", CultureInfo.InvariantCulture)) + " of " + of.ToString("#,0", CultureInfo.InvariantCulture);

        /// <summary>What it is called at the head of a line.</summary>
        internal static string Titled(string words) => Upper(words);

        /// <summary>The name that stands at a thing: the one the sentence has for it, so that one finds there what one has read.</summary>
        internal static string Label(ChainNet.Node n)
        {
            string call = Call(n);
            return Upper(call.StartsWith("the ", StringComparison.Ordinal) ? call.Substring(4) : call);
        }

        /// <summary>One or two by their names, for the head of a sentence, and whether one says "need" of them; what is called by two words comes last: "Supermarkets, meat and milk".</summary>
        internal static (string names, bool many) Both(IReadOnlyList<ChainNet.Node> of, bool inside = false)
        {
            const string And = " and ";
            string first = Call(of[0]), next = of.Count > 1 ? Call(of[1]) : null;
            if (next != null && first.Contains(And)) (first, next) = (next, first);
            string both = next == null ? first : first + (next.Contains(And) ? ", " : And) + next;
            // inside a sentence each name stays as one says it there: "Even now NVIDIA"
            return (inside ? both : Upper(both), next != null || Many(of[0]));
        }
    }

    /// <summary>
    /// What there is to tell of a stop, made by rule from its numbers: what grows round it (what stopped in the middle, over it those
    /// that lose most for want of it, each with the limbs by which the harm came, under it those that are no longer paid), who of them
    /// is named, and one sentence for each month: how long the stock lasts, who runs short, how far it climbs, who can step in.
    /// </summary>
    internal sealed class ChainStory
    {
        /// <summary>
        /// Names of those that stand on what stopped, all names (with that of what stopped, and one less on a tall screen), all things,
        /// the most of them that have stopped, those that are no longer paid, and how many more things there may be to reach the ground.
        /// </summary>
        const int Up = 5, Names = 7, Things = 12, Stops = 3, Paid = 2, Rooted = 8;

        /// <summary>What comes out of the earth stands lower than this.</summary>
        const float Soil = 1.3f;

        /// <summary>With less than this left it shows; and with less than this it almost stands still.</summary>
        const float Shows = ChainShock.Shows, Still = 0.2f;

        /// <summary>Whoever has as many leaves is seen, named or not: nothing is said of all that is not true of it.</summary>
        const double Seen = 20;

        /// <summary>Days in a month, as far as one counts them.</summary>
        public const int Days = 30;

        /// <summary>The months at which one looks who has been hit since the last time, so that those named fell early and late.</summary>
        static readonly float[] Looks = { 0, 3, 9, 24 };

        /// <summary>How much less it counts for each limb on the way that leads to something that stands lower in the whole tree; and one that is hit late counts for its month from this part of the hardest hit on.</summary>
        const double Sinks = 0.4, Late = 0.12;

        readonly ChainNet net;
        readonly ChainShock shock;
        /// <summary>What stopped; of several, the one whose loss costs most.</summary>
        public readonly ChainNet.Node Main;

        /// <summary>What passes the way that is closed, who loses most by it: no way stands in the tree itself, it is the ring round the limbs of this one. Null: what stopped is no way.</summary>
        public readonly ChainNet.Node Through;

        /// <summary>What stands in the middle: what stopped, as far as it is shown, <see cref="Main"/> first, or what passes there.</summary>
        public readonly List<ChainNet.Node> Middle = new List<ChainNet.Node>();

        /// <summary>All else that is shown, and how many limbs from what stopped it is: over it above 0, under it below.</summary>
        public readonly List<(ChainNet.Node node, int away)> Round = new List<(ChainNet.Node, int)>();

        /// <summary>Everything that is shown.</summary>
        public IEnumerable<ChainNet.Node> All()
        {
            foreach (ChainNet.Node n in Middle) yield return n;
            foreach ((ChainNet.Node n, int _) in Round) yield return n;
        }

        /// <summary>The limbs between them.</summary>
        public readonly List<ChainNet.Link> Ways = new List<ChainNet.Link>();

        /// <summary>Who is named, the first first: what stopped, who loses most for want of it, and one that is no longer paid.</summary>
        public readonly List<ChainNet.Node> Named = new List<ChainNet.Node>();

        /// <summary>Those named that lack something: directly or not, they stand on what stopped.</summary>
        public readonly List<ChainNet.Node> Above = new List<ChainNet.Node>();

        /// <summary>Those shown that lived from it and are no longer paid, who loses most first.</summary>
        public readonly List<ChainNet.Node> Below = new List<ChainNet.Node>();

        /// <summary>Those of whom a sentence speaks: whoever reads it looks for their names.</summary>
        public readonly HashSet<ChainNet.Node> Spoken = new HashSet<ChainNet.Node>();

        // how many limbs from what stopped each is, by index: 0 what stopped
        readonly Dictionary<int, int> has = new Dictionary<int, int>();

        /// <summary>For a tree with this line of limbs from its top down to the ground, on a wide or an upright screen.</summary>
        public ChainStory(ChainNet net, ChainShock shock, IReadOnlyList<ChainNet.Link> line, bool upright)
        {
            this.net = net;
            this.shock = shock;
            List<ChainNet.Node> stopped = new List<ChainNet.Node>(shock.Stopped);
            stopped.Sort((a, b) => Costs(b).CompareTo(Costs(a)));
            Main = stopped[0];
            Through = ChainState.Passage(Main) ? Passes() : null;
            foreach (ChainNet.Node one in stopped)
            {
                ChainNet.Node n = one == Main && Through != null ? Through : one;
                if (Middle.Count >= Stops || one != Main && ChainTreeLaw.Leaves(one) <= 0 || !has.TryAdd(n.Index, 0)) continue;
                Middle.Add(n);
            }

            double most = 0;
            for (float m = 0; m <= ChainShock.Months; m += 0.5f) most = Math.Max(most, shock.LostAfter(m));

            // who loses most for want of it, and most of what it had: of each rest first among those the harm reached since the last
            List<(double lost, ChainNet.Node n)> hit = new List<(double, ChainNet.Node)>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (!n.Here || shock.Stops(n.Index) || shock.LeastMade[n.Index] >= Shows) continue;
                double lost = 0;
                foreach (float m in Looks) lost += ChainTreeLaw.Leaves(n) * Math.Pow(1 - shock.MadeAfter(n.Index, m), 2);
                if (lost > 0 && Way(n)) hit.Add((lost * Math.Pow(Sinks, way.FindAll(l => l.To.level < l.From.level).Count), n));
            }

            hit.Sort((a, b) => b.lost.CompareTo(a.lost));
            // whoever is told of has a name: some are kept for those that are no longer paid
            List<(double lost, ChainNet.Link l)> unpaid = Unpaid(line);
            int names = upright ? Names - 1 : Names, up = Mathf.Min(Up, names - Mathf.Min(2, Middle.Count) - (upright ? 1 : Mathf.Clamp(unpaid.Count, 1, Paid)));
            if (Through != null) Above.Add(Through);
            for (int r = 0; r < Looks.Length; r++)
            {
                float from = r == 0 ? -1 : Looks[r - 1] + 0.5f, to = Looks[r] + 0.5f;
                foreach ((double lost, ChainNet.Node n) in hit)
                {
                    if (Above.Count >= up || lost < Late * hit[0].lost) break;
                    if (shock.Hit[n.Index] > from && shock.Hit[n.Index] <= to && Tell(n)) break;
                }
            }

            foreach ((_, ChainNet.Node n) in hit)
            {
                if (Above.Count < up) Tell(n);
            }

            foreach ((_, ChainNet.Link l) in unpaid)
            {
                if (Below.Count >= (Above.Count == 0 ? 2 * Paid : names - Above.Count - Mathf.Min(2, Middle.Count)) || Below.Exists(o => Same(o, l.From)) || !has.TryAdd(l.from, -1)) continue;
                Below.Add(l.From);
                Round.Add((l.From, -1));
                Ways.Add(l);
            }

            Alone();
            Leads();
            Second();
            Roots();
            Named.Add(Main);
            if (Middle.Count > 1) Named.Add(Middle[1]);
            Named.AddRange(Above);
            Named.AddRange(Below);
            Falls();
            Scale = most / Whole >= 0.025 ? 100 : most / Whole >= 0.000995 ? 1000 : 10000;
            Tell();
            Pace();
        }

        /// <summary>All that is worked for in a year, in leaves of today's size: what is lost is a part of that, not only of what this tree shows.</summary>
        public double Whole => Math.Max(1, net.Moments[^1].gdp);

        /// <summary>All that this tree shows of it, in the same leaves: what the line under the ground is measured against.</summary>
        public double Drawn => shock.All();

        /// <summary>Who loses most of those that pass a way.</summary>
        ChainNet.Node Passes()
        {
            ChainNet.Node best = null;
            double most = 0;
            foreach (ChainNet.Link l in Main.Feeds)
            {
                double lost = l.To.Here && !shock.Stops(l.to) ? (0.01 + ChainTreeLaw.Leaves(l.To)) * (1 - shock.Least(l.to)) : 0;
                if (lost <= most) continue;
                most = lost;
                best = l.To;
            }

            return best;
        }

        /// <summary>It is one of those that stopped.</summary>
        public bool Stopped(ChainNet.Node n) => shock.Stops(n.Index);

        /// <summary>Who lived from what stopped, by the limb it was paid through: the next step of the line one knows, then whoever loses most.</summary>
        List<(double lost, ChainNet.Link l)> Unpaid(IReadOnlyList<ChainNet.Link> line)
        {
            List<(double lost, ChainNet.Link l)> unpaid = new List<(double, ChainNet.Link)>();
            foreach (ChainNet.Node s in Middle)
            {
                if (s == Through) continue;
                foreach (ChainNet.Link l in s.Needs)
                {
                    if (l.usd <= 0 || l.From.usd <= 0 || shock.LeastPaid[l.from] > 0.97f || shock.LeastMade[l.from] < 0.8f || shock.Stops(l.from)) continue;
                    // of whom nobody knows what it stands on would hang in the air
                    if (l.From.level >= Soil && l.From.Needs.Count == 0) continue;
                    bool known = false;
                    foreach (ChainNet.Link k in line) known |= k == l;
                    unpaid.Add(((known ? 1e6 : 0) + ChainTreeLaw.Leaves(l.From) * (1 - shock.LeastPaid[l.from]), l));
                }
            }

            unpaid.Sort((a, b) => b.lost.CompareTo(a.lost));
            return unpaid;
        }

        /// <summary>Of how many leaves one says how many are down: the same number in every month, so that one can compare them.</summary>
        public readonly int Scale;

        static (float, float, double) Costs(ChainNet.Node n) => (n.Size > 0 || ChainState.Passage(n) ? Mathf.Round(1000 * ChainOffer.Loss(n)) : -1, n.gate, n.usd);

        /// <summary>It is named, if it is not a firm and the trade it belongs to is named already.</summary>
        bool Tell(ChainNet.Node n)
        {
            if (Above.Contains(n) || Above.Exists(o => Same(o, n)) || !Reach(n)) return false;
            Above.Add(n);
            return true;
        }

        /// <summary>One is a firm and the other the trade it belongs to.</summary>
        static bool Same(ChainNet.Node a, ChainNet.Node b) => a.Index == b.Inside || a.Inside == b.Index;

        readonly List<ChainNet.Link> way = new List<ChainNet.Link>();

        /// <summary>By which limbs the harm came to it, from the last back to what stopped; false: by none one could follow.</summary>
        bool Way(ChainNet.Node n)
        {
            way.Clear();
            for (ChainNet.Node at = n; !shock.Stops(at.Index); at = way[way.Count - 1].From)
            {
                if (way.Count > 6 || !(shock.Because[at.Index] is ChainNet.Link l) || way.Contains(l)) return false;
                way.Add(l);
            }

            return true;
        }

        /// <summary>Shows it with all by which the harm came to it; false where there is no room.</summary>
        bool Reach(ChainNet.Node n)
        {
            if (has.ContainsKey(n.Index)) return true;
            if (!Way(n)) return false;
            int from = way.FindIndex(l => has.ContainsKey(l.from));
            // what stopped is not among those shown, or it leads over one that stands under it here
            if (from < 0 || has[way[from].from] < 0 || has.Count + from + 1 > Things) return false;
            for (int k = from; k >= 0; k--)
            {
                Ways.Add(way[k]);
                has.Add(way[k].to, has[way[k].from] + 1);
                Round.Add((way[k].To, has[way[k].to]));
            }

            return true;
        }

        /// <summary>None of those that stopped hangs in the air: each has the limb that is missed most to one of those shown.</summary>
        void Alone()
        {
            foreach (ChainNet.Node n in Middle)
            {
                if (Ways.Exists(l => l.From == n || l.To == n)) continue;
                ChainNet.Link best = null;
                foreach (ChainNet.Link l in n.Feeds) if (has.TryGetValue(l.to, out int away) && away > 0 && (best == null || l.need > best.need)) best = l;
                foreach (ChainNet.Link l in n.Needs) if (has.TryGetValue(l.from, out int away) && away < 0 && (best == null || l.need > best.need)) best = l;
                if (best != null) Ways.Add(best);
            }
        }

        /// <summary>What passes a way that is closed leads somewhere, though nobody up there feels it: that is where the ring stands.</summary>
        void Leads()
        {
            if (Through == null || Ways.Exists(l => l.From == Through)) return;
            ChainNet.Link best = null;
            foreach (ChainNet.Link l in Through.Feeds)
            {
                if (l.To.Here && !has.ContainsKey(l.to) && (best == null || l.need * ChainTreeLaw.Leaves(l.To) > best.need * ChainTreeLaw.Leaves(best.To))) best = l;
            }

            if (best == null) return;
            Ways.Add(best);
            has.Add(best.to, 1);
            Round.Add((best.To, 1));
            Above.Add(best.To);
        }

        /// <summary>The second legs: what those over it need most of each other besides, for few things stand on one alone.</summary>
        void Second()
        {
            const int Legs = 3;
            const float Hard = 0.3f;
            List<ChainNet.Link> also = new List<ChainNet.Link>();
            foreach (int i in has.Keys)
            {
                foreach (ChainNet.Link l in net.Nodes[i].Needs)
                {
                    if (has.TryGetValue(l.from, out int under) && under > 0 && under < has[i] && l.need >= Hard && !Ways.Exists(o => o.from == l.from && o.to == l.to) && !also.Exists(o => o.from == l.from && o.to == l.to) && ChainState.Sure(l)) also.Add(l);
                }
            }

            also.Sort((a, b) => a.need != b.need ? b.need.CompareTo(a.need) : a.Index.CompareTo(b.Index));
            for (int i = 0; i < also.Count && i < Legs; i++) Ways.Add(also[i]);
        }

        /// <summary>
        /// What stopped, and what lived from it, stands on the ground: each goes on down by as few limbs as it takes to what comes out of
        /// the earth, and of those by what it could least do without. A root that ends in the air looks broken, and one of many joints
        /// like a spine.
        /// </summary>
        void Roots()
        {
            down = new (float, ChainNet.Link)?[net.Nodes.Count];
            List<ChainNet.Node> low = new List<ChainNet.Node>(Middle);
            foreach ((ChainNet.Node n, int away) in Round) if (away < 0) low.Add(n);
            int most = has.Count + Rooted;
            foreach (ChainNet.Node n in low)
            {
                if (Ways.Exists(l => l.To == n)) continue;
                for (ChainNet.Link l = Down(n).by; l != null && has.Count < most; l = Down(l.From).by)
                {
                    Ways.Add(l);
                    // it meets another that goes down already
                    if (!has.TryAdd(l.from, has[l.to] - 1)) break;
                    Round.Add((l.From, has[l.from]));
                }
            }
        }

        // by thing: how far it is down to the ground, and by which limb
        (float far, ChainNet.Link by)?[] down;

        (float far, ChainNet.Link by) Down(ChainNet.Node n)
        {
            const float Lost = 1000;
            if (down[n.Index].HasValue) return down[n.Index].Value;
            (float far, ChainNet.Link by) best = (n.level < Soil ? 0 : Lost, null);
            down[n.Index] = best;
            if (n.level < Soil) return best;
            foreach (ChainNet.Link l in n.Needs)
            {
                if (!l.From.Here || n.level - l.From.level < 0.5f || !ChainState.Sure(l) || has.TryGetValue(l.from, out int away) && away >= 0) continue;
                float far = Down(l.From).far + 1 + 1.5f * (1 - l.need);
                if (far < best.far) best = (far, l);
            }

            down[n.Index] = best;
            return best;
        }

        // ---- the words

        bool One => shock.Stopped.Count == 1;

        /// <summary>What stopped, in the middle of a sentence.</summary>
        string It => One ? ChainWords.Call(Main) : shock.Title;

        /// <summary>
        /// What stands under a name so many months later: "stopped", how long it can still go on, then how much is left in one of the five
        /// words (<see cref="ChainWords.StopLeft"/>), "little income left" where it is money that fails to come, or that it still stands.
        /// <paramref name="left"/>: 0 to 1. A word changes only where it crosses a border, so nothing flickers while the months run.
        /// </summary>
        public string Under(ChainNet.Node n, float left, float since) => Under(n, left, since, out _);

        /// <summary><paramref name="hundred"/>: how many of 100 the word stands for, or -1 where it stands for no amount.</summary>
        public string Under(ChainNet.Node n, float left, float since, out int hundred)
        {
            hundred = -1;
            bool back = ChainState.Returning, many = ChainWords.Many(n);
            if (shock.Stops(n.Index) && shock.Part(n.Index) > 0.95f) return back && left > 0.5f ? many ? "run again" : "runs again" : ChainState.Passage(n) ? "closed" : "stopped";
            // a trade that has stopped in one land says from the start what is left of it, though its leaves come down a moment later
            if (shock.Stops(n.Index) && !back) left = Mathf.Min(left, shock.MadeAfter(n.Index, since));
            // of one that never loses a fifth one does not say how long it lasts. Where what it makes will still fall for lack of stock,
            // that time is told, though it has lost customers already; words of income are for those that lack nothing they use
            bool waits = net.Today && !back && !shock.Stops(n.Index) && shock.MadeAfter(n.Index, since) >= Shows;
            float more = !waits ? 0 : shock.LeastMade[n.Index] < 0.8f ? dry[n.Index] - since :
                left >= Shows && shock.LeastPaid[n.Index] < 0.8f && shock.LeftAfter(n.Index, since) >= Shows ? hit[n.Index] - since : 0;
            if (more > 0) return "\u2248 " + Long(more) + " left";
            int of = Mathf.Min(Mathf.RoundToInt(100 * Mathf.Clamp01(left)), !back && since >= hit[n.Index] ? 99 : 100);
            if (of >= 100) return back && shock.LeftAfter(n.Index, since) < Shows ? "whole again" : many ? "still stand" : "still stands";
            hundred = of;
            bool paid = Below.Contains(n) || shock.MadeAfter(n.Index, since) > left + 0.02f;
            int step = ChainWords.StopStep(of / 100f);
            return paid ? ChainWords.StopIncome(step, many) : ChainWords.StopLeft(step);
        }

        /// <summary>What the pointer says of a thing: how much of it is left, where that does not stand under its name already, and by what it fell.</summary>
        public string Beside(ChainNet.Node n, float left, float since)
        {
            bool named = Named.Contains(n), touched = shock.Stops(n.Index) || shock.Least(n.Index) < Shows;
            if (since == saidOn && n == saidOf && left == saidLeft) return said;
            (saidOf, saidOn, saidLeft) = (n, since, left);
            string under = Under(n, left, since), is_ = (under.StartsWith("still ", StringComparison.Ordinal) ? (ChainWords.Many(n) ? "They " : "It ") + under : ChainWords.Titled(under)) + ".";
            return said = named ? Why(n, since) : touched && !shock.Stops(n.Index) ? is_ + " " + Why(n, since) : is_;
        }

        ChainNet.Node saidOf;
        float saidOn, saidLeft;
        string said;

        /// <summary>
        /// Why it is as it is, in two short sentences: on what it stands that has stopped, and how long it can go on, or could; or who
        /// paid it until then. The same words before and after it falls, but for the time.
        /// </summary>
        public string Why(ChainNet.Node n, float since)
        {
            if (shock.Stops(n.Index)) return ChainWords.WhatItDoes(n);
            bool many = ChainWords.Many(n), today = net.Today, fallen = since >= Hit(n);
            string they = many ? "They" : "It", stand = !today ? "stood" : many ? "stand" : "stands", its = many ? "Their" : "Its";
            float made = shock.LeastMade[n.Index], paid = shock.LeastPaid[n.Index], now = shock.MadeAfter(n.Index, since) - shock.LeftAfter(n.Index, since);
            // the one that has more of its leaves now, or will have
            bool lacks = made < Shows && (now > 0.02f ? false : shock.LeftAfter(n.Index, since) < Shows || made <= paid + 0.05f);
            if (lacks && Way(n))
            {
                ChainNet.Node under = way[0].From, last = way[way.Count - 1].From;
                string on = ChainWords.Call(under), why = $"{they} {stand} on {on}";
                if (way.Count == 2) why += $", and {on} on {ChainWords.Call(last)}";
                else if (way.Count > 2) why += $", and in the end on {ChainWords.Call(last)}";
                if (!today) return why + ".";
                float lasts = Hit(n);
                return why + (lasts < 0.02f ? "." : way.Count == 1 && Kept(under) ? $". {its} stock {(fallen ? "lasted" : "lasts")} \u2248 {Long(lasts)}." : $". {they} {(fallen ? "could" : "can")} go on for \u2248 {Long(lasts)}.");
            }

            if (paid < Shows)
            {
                ChainNet.Link most = null;
                double lost = 0;
                foreach (ChainNet.Link l in n.Feeds)
                {
                    double less = l.Moment == net.Now ? l.ofSeller * (1 - shock.Least(l.to)) : 0;
                    if (less > lost) (lost, most) = (less, l);
                }

                if (most != null) return $"{ChainWords.Titled(ChainWords.Call(most.To))} paid {ChainWords.PartOf(most.ofSeller)} of what {(many ? "they earn" : "it earns")}.";
            }

            bool touched = shock.Least(n.Index) < 0.995f;
            foreach (ChainNet.Link l in n.Needs) touched |= l.Moment == net.Now && shock.Stops(l.from);
            return touched ? $"{they} hardly {(many ? "feel" : "feels")} it." : $"Nothing {(many ? "they need" : "it needs")} has stopped.";
        }

        // by thing: so many months later it begins to lose leaves, for want of something or of money, as far as one sees it; never: infinity
        /// <summary>By thing: the month in which it starts to make less for lack of something, whatever it has lost in customers before.</summary>
        float[] hit, dry;

        void Falls()
        {
            hit = new float[net.Nodes.Count];
            dry = new float[net.Nodes.Count];
            foreach (ChainNet.Node n in net.Nodes)
            {
                hit[n.Index] = dry[n.Index] = float.PositiveInfinity;
                if (!n.Here || shock.Stops(n.Index) || shock.Least(n.Index) >= Shows) continue;
                if (shock.LeastMade[n.Index] < Shows)
                {
                    int m = 0;
                    while (m < shock.Steps - 1 && shock.MadeAfter(n.Index, shock.When(m)) >= Shows) m++;
                    dry[n.Index] = shock.Because[n.Index] is ChainNet.Link b && b.stock > 0 && shock.Empty(b) < shock.When(m) ? shock.Empty(b) : shock.When(m);
                }
                int s = 0;
                while (s < shock.Steps - 1 && shock.LeftAfter(n.Index, shock.When(s)) >= Shows) s++;
                // who loses a buyer at once and lacks something later is told of when that happens
                float at = s == 0 && shock.Hit[n.Index] > 0 ? shock.Hit[n.Index] : shock.When(s);
                // the file knows how long the stock lasts: from then on it runs short, though its first leaves fall a little later
                hit[n.Index] = shock.Because[n.Index] is ChainNet.Link l && l.stock > 0 && shock.Empty(l) < at ? shock.Empty(l) : at;
            }
        }

        /// <summary>So much time, in words one would use: "2 days", "3 weeks", "5 months", "1 year".</summary>
        static string Long(float months)
        {
            (int many, string what) = months < 0.5f ? (Mathf.Max(1, Mathf.RoundToInt(Days * months)), "day") : months < 0.95f ? (Mathf.RoundToInt(4.35f * months), "week") :
                months < 11.5f || months > 12.6f && months < 23.5f ? (Mathf.RoundToInt(months), "month") : (Mathf.RoundToInt(months / 12), "year");
            return many.ToString(CultureInfo.InvariantCulture) + " " + what + (many > 1 ? "s" : "");
        }

        /// <summary>Where one is: what stopped, or how long ago.</summary>
        public string Head(float since)
        {
            if (since < 0.03f)
            {
                // of a whole land this tree knows the largest firms and a few things: that is not all that is worked for there
                if (!One && More() > 1) return ChainWords.Titled(It) + (It.EndsWith("s", StringComparison.Ordinal) ? "'" : "'s") + " largest firms stop";
                return ChainWords.Titled(It) + (One && ChainState.Passage(Main) ? " is closed" : One && ChainWords.Many(Main) ? " stop" : " stops");
            }

            int whole = Mathf.FloorToInt(since + 0.01f);
            return "After " + (since < 1 ? Long(since) : whole == 1 ? "1 month" : whole % 12 != 0 ? whole + " months" : whole == 12 ? "1 year" : whole / 12 + " years");
        }

        /// <summary>What has stopped, for whoever looks at something else meanwhile: "TSMC is stopped", "The Strait of Hormuz is closed".</summary>
        public string Stands() => ChainWords.Titled(It) + (One && ChainWords.Many(Main) ? " are" : " is") + (One && ChainState.Passage(Main) ? " closed" : " stopped");

        // ---- what is told, and from when on

        /// <summary>
        /// A sentence and the day from which it stands. Where it says how much is left of one or two (<see cref="Of"/>), it says it
        /// as the names on the tree do, of the month shown: <see cref="Line"/> is then only what tells it from another sentence.
        /// </summary>
        sealed class Scened
        {
            public float From;
            public string Line, Before, Too, After;
            public List<ChainNet.Node> Of;

            /// <summary>A way has just been closed: a first sign says that they begin to run short.</summary>
            public bool Begins;
        }

        readonly List<Scened> scenes = new List<Scened>();

        public int SceneAt(float since)
        {
            int at = 0;
            while (at + 1 < scenes.Count && scenes[at + 1].From <= since + 1e-3f) at++;
            return at;
        }

        /// <summary>The one sentence of a scene: why it is as one sees it, in the month shown.</summary>
        public string Line(int scene) => scenes[scene].Of == null ? scenes[scene].Line : scenes[scene].Before + HowMuch(scenes[scene]) + scenes[scene].After;

        public float From(int scene) => scenes[scene].From;

        public int Scenes => scenes.Count;

        /// <summary>Changes when the sentence of a scene would say another amount than before.</summary>
        public int Steps(int scene)
        {
            List<ChainNet.Node> of = scenes[scene].Of;
            return of == null ? 0 : 1 + Step(of[0]) + 5 * Step(of[of.Count - 1]);
        }

        static int Step(ChainNet.Node n) => ChainWords.StopStep(ChainState.Left(n.Index));

        /// <summary>
        /// "Apple runs short: little left." A first sign is only that it runs a little short, or where a way is closed that it begins
        /// to; two that are not as far down as each other are told one after the other.
        /// </summary>
        string HowMuch(Scened of)
        {
            ChainNet.Node first = of.Of[0], last = of.Of[of.Of.Count - 1];
            // what follows the start of a sentence keeps its small letter
            bool inside = of.Before.Length > 0 && !of.Before.EndsWith(". ", StringComparison.Ordinal);
            if (Step(first) != Step(last))
            {
                string other = ChainWords.Titled(ChainWords.Call(last));
                return Short(Said(first), ChainWords.Many(first), Step(first), of) + $" {other}: {ChainWords.StopAmount(Step(last))} left.";
            }

            (string names, bool many) = ChainWords.Both(of.Of, inside);
            return Short(names, many, Step(first), of);

            string Said(ChainNet.Node n) => inside ? ChainWords.Call(n) : ChainWords.Titled(ChainWords.Call(n));
        }

        static string Short(string names, bool many, int step, Scened of)
        {
            if (step > 0) return $"{names} {(many ? "run" : "runs")} short{of.Too}: {ChainWords.StopAmount(step)} left.";
            if (of.Begins) return $"{names} {(many ? "begin" : "begins")} to run short.";
            return $"{names} {(many ? "run" : "runs")} a little short{of.Too}.";
        }

        void Add(float from, string line)
        {
            if (line == null || scenes.Count > 0 && scenes[^1].Line == line) return;
            if (scenes.Count > 0 && from <= scenes[^1].From) from = scenes[^1].From + 0.5f / Days;
            scenes.Add(new Scened { From = from, Line = line });
        }

        /// <summary>The same for a sentence that says how much is left of these.</summary>
        void Add(float from, string before, List<ChainNet.Node> of, string too, string after, bool begins = false)
        {
            string tells = before + ChainWords.Both(of).names + too + after;
            if (scenes.Count > 0 && scenes[^1].Line == tells) return;
            Add(from, tells);
            Scened at = scenes[^1];
            (at.Of, at.Before, at.Too, at.After, at.Begins) = (of, before, too, after, begins);
        }

        string Them => Middle.Count > 1 || ChainWords.Many(Main) ? "them" : "it";

        string They => Them == "it" ? "it" : "they";

        /// <summary>Not before this month one asks who could step in: first one sees what falls.</summary>
        const float Early = 3;

        /// <summary>When one sees that it is hit.</summary>
        float Hit(ChainNet.Node n) => hit[n.Index];

        /// <summary>
        /// The sentences, each from the day on which it becomes true: how long the stock lasts, who runs short and when, whether it climbs
        /// further, who can step in, and where it ends.
        /// </summary>
        void Tell()
        {
            List<ChainNet.Node> all = Above.FindAll(n => !float.IsPositiveInfinity(Hit(n)) && ChainTreeLaw.Leaves(n) > 0);
            all.Sort((a, b) => Hit(a) != Hit(b) ? Hit(a).CompareTo(Hit(b)) : ChainTreeLaw.Leaves(b).CompareTo(ChainTreeLaw.Leaves(a)));
            if (Above.Count == 0) Unmissed();
            else if (all.Count == 0) Unfelt();
            else Climbs(all);
        }

        /// <summary>Nobody whom the tree shows lacks it in these years: only those it paid feel it.</summary>
        void Unmissed()
        {
            // whoever needs it for much may have it for longer than one looks: what is built stands for decades
            const float Much = 0.2f, Little = 0.03f;
            float need = 0, lasts = float.PositiveInfinity;
            foreach (ChainNet.Link l in Main.Feeds)
            {
                if (l.Moment != net.Now || !l.To.Here || shock.Stops(l.to)) continue;
                need = Mathf.Max(need, l.need);
                if (l.need >= Much) lasts = Mathf.Min(lasts, ChainShock.Lasts(l).months);
            }

            bool ours = Main.usd > 0 && Main.fromAll > 0.5 * Main.usd;
            string who = need >= Much && lasts >= ChainShock.Months ? net.Today ? $"Above {Them} everyone can go on for \u2248 {Long(lasts)}." : $"Above {Them} everyone lives on what was made before." :
                !ours ? need >= Little ? "Hardly anyone above feels it." : $"This tree does not show who needs {Them}." :
                Main.chain >= 0 && net.Chains[Main.chain].id == "defence" ? $"Only states stand on {Them}." : $"Only we stand on {Them}.";
            if (Below.Count == 0)
            {
                Add(0, who);
                return;
            }

            Add(0, who + $" Those {They} paid lose plates at once.");
            ChainNet.Node most = Below[0];
            if (shock.LeftAfter(most.Index, ChainShock.Months) - shock.LeftAfter(most.Index, 1) > 0.05f) Add(3, $"Those {They} paid find other buyers, slowly.");
        }

        /// <summary>Somebody stands on it, and hardly feels it: there is a way round, or it is a small part of what they need.</summary>
        void Unfelt()
        {
            if (ChainState.Passage(Main))
            {
                Add(0, Known());
                Add(1, Detour());
                return;
            }

            Add(0, (One ? "" : Stand()) + "Hardly anyone above feels it.");
            if (net.Today) Add(Early, Instead());
        }

        /// <summary>The harm runs up, step by step.</summary>
        void Climbs(List<ChainNet.Node> all)
        {
            // so near to each other in time that one tells of them together, months; after how many one asks for help, if nothing falls until then
            const float Same = 1.2f / Days, Asks = 2.4f;
            float first = Hit(all[0]), last = 0;
            double told = 0;
            bool asked = !net.Today;
            List<ChainNet.Node> saidLast = null;
            float saidBy = 0;
            if (ChainState.Passage(Main) && net.Today) Add(0, Known());
            if (first > Same / 2) Add(scenes.Count == 0 ? 0 : 0.3f, Start(all[0], first));
            for (int at = 0, next; at < all.Count; at = next)
            {
                float from = Hit(all[at]);
                for (next = at + 1; next < all.Count && Hit(all[next]) <= from + Mathf.Max(Same, 0.2f * from);) next++;
                List<ChainNet.Node> now = all.GetRange(at, next - at);
                last = Hit(now[^1]);
                float until = next < all.Count ? Hit(all[next]) : Mathf.Min(last + 3, ChainShock.Months);
                now.Sort((a, b) => Down(b, until).CompareTo(Down(a, until)));
                if (now.Count > 2) now.RemoveRange(2, now.Count - 2);
                // what is small beside all that has fallen before has its name on the tree, and no sentence of its own
                double most = Down(now[0], ChainShock.Months) + Down(now[0], until);
                bool small = at > 0 && most < 0.1 * told;
                told = Math.Max(told, most);
                bool once = from <= Same / 2;
                string too = at > 0 ? " too" : once ? " at once" : "", before = at > 0 ? "The harm climbs. " : once && !One ? Stand() : "", after = "";
                if (at == 0 && next < all.Count && Stocks(all[next]))
                    after = once ? " The others have a stock." : !Else(now, until) ? " The others still live on stock." : "";
                if (!small)
                {
                    if (Used(now, too)) Add(once ? 0 : from, before + UsedUp(now) + after);
                    else Add(once ? 0 : from, before, now, too, after, Through != null && too.Length == 0);
                    Spoken.UnionWith(now);
                    (saidLast, saidBy) = (now, until);
                }

                if (asked || last > 26 || until - last < 2 * Asks && next < all.Count) continue;
                asked = true;
                float asks = Mathf.Max(Early, last + Asks), rest = last + Mathf.Max(1.2f, 0.4f * last);
                if (next == all.Count && !Further(last) && rest < asks - 1) Add(rest, "The harm climbs no further.");
                Add(asks, Instead());
            }

            StandsStill(saidLast, saidBy);
            double worst = 0, end = shock.LostAfter(ChainShock.Months);
            int eases = 0;
            for (int m = 0; m <= ChainShock.Months; m++)
            {
                double lost = shock.LostAfter(m);
                if (lost > worst) (worst, eases) = (lost, 0);
                else if (eases == 0 && lost < Eased * worst) eases = m;
            }

            // what one sees rise again is said when it begins, if the last word of all does not say it just then
            if (eases > 0 && eases < 30) Insert(new Scened { From = eases, Line = "Slowly some of the lost work comes back." });
            if (last > 28) return;
            ChainNet.Node low = all[0];
            foreach (ChainNet.Node n in all) low = Down(n, ChainShock.Months) > Down(low, ChainShock.Months) ? n : low;
            bool back = all.TrueForAll(n => shock.LeftAfter(n.Index, ChainShock.Months) > 0.97f);
            float left = shock.LeftAfter(low.Index, ChainShock.Months);
            Spoken.Add(low);
            if (back || left >= Shows || left > 0.85f && end < 0.6 * worst) Add(34, back ? "Everyone above stands again." : "Nearly all of it is back.");
            else Add(34, "Even now ", new List<ChainNet.Node> { low }, "", "");
        }

        /// <summary>
        /// Those of whom the last such sentence said that they run short may go on falling long after it: from the month in which they all
        /// but stop, that is said, before whatever is said later.
        /// </summary>
        void StandsStill(List<ChainNet.Node> of, float said)
        {
            if (of == null || of.TrueForAll(n => shock.MadeAfter(n.Index, said) < Still)) return;
            float month = Mathf.Floor(said) + 1;
            while (month <= ChainShock.Months && !of.TrueForAll(n => shock.MadeAfter(n.Index, month) < Still)) month++;
            if (month > ChainShock.Months) return;
            (string names, bool many) = ChainWords.Both(of);
            Insert(new Scened { From = month, Line = $"{names} almost {(many ? "stand" : "stands")} still.", Of = of, Before = "", Too = "", After = "" });
        }

        /// <summary>Of what was lost at the worst there is only so much left when one says that some of it comes back.</summary>
        const float Eased = 0.9f;

        /// <summary>Among the sentences that are there, at its time.</summary>
        void Insert(Scened one)
        {
            int at = scenes.FindIndex(o => o.From > one.From);
            scenes.Insert(at < 0 ? scenes.Count : at, one);
        }

        /// <summary>How many leaves of it are down.</summary>
        double Down(ChainNet.Node n, float since) => ChainTreeLaw.Leaves(n) * (1 - shock.LeftAfter(n.Index, since));

        /// <summary>
        /// One or two of them lived on a stock of what stopped and have used it up: that is said of them, not how much is left. Where a way
        /// is closed nothing was in stock but what the way brings.
        /// </summary>
        bool Used(List<ChainNet.Node> of, string too) =>
            too.Length == 0 && Through == null && of.TrueForAll(n => shock.Because[n.Index] is ChainNet.Link l && shock.Stops(l.from) && l.stock > 0.4f && Kept(l.From));

        static string UsedUp(List<ChainNet.Node> of)
        {
            (string names, bool many) = ChainWords.Both(of);
            return $"{names} {(many ? "have" : "has")} used up {(many ? "their" : "its")} stock.";
        }

        /// <summary>It is a thing one can put on a shelf: people, lessons, plans and services are not.</summary>
        static bool Kept(ChainNet.Node n) => n.kind != "class" && Array.IndexOf(Services, n.id) < 0;

        static readonly string[] Services =
        {
            "universities", "schools", "writing-and-pictures", "code", "design-software", "arm", "insurers", "banks", "cards", "visa", "mortgages", "asset-managers", "telecoms", "electricity", "grid",
            "data-centres", "clouds", "ai-models", "google", "amazon", "microsoft", "oracle", "coreweave", "xai", "alibaba",
        };

        /// <summary>Whether what brings the harm to it leaves it some time.</summary>
        bool Stocks(ChainNet.Node n) => shock.Because[n.Index] is ChainNet.Link l && l.stock > 0 && Kept(l.From);

        /// <summary>Somebody else whom one sees has been hit by then: named or not, it is not true of all others that they still stand.</summary>
        bool Else(List<ChainNet.Node> but, float by)
        {
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (Hit(n) < by - 0.01f && !but.Contains(n) && ChainTreeLaw.Leaves(n) >= Seen) return true;
            }

            return false;
        }

        /// <summary>Somebody whom one sees is hit later than that, or was hit before and then still loses over a tenth more.</summary>
        bool Further(float than)
        {
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (float.IsPositiveInfinity(Hit(n)) || ChainTreeLaw.Leaves(n) < Seen) continue;
                if (Hit(n) > than + 0.01f) return true;
                float was = shock.LeftAfter(n.Index, than);
                for (float month = Mathf.Floor(than) + 1; month <= ChainShock.Months; month++)
                {
                    if (was - shock.LeftAfter(n.Index, month) > 0.1f) return true;
                }
            }

            return false;
        }

        /// <summary>What is said the moment it stops: how long those above can go on.</summary>
        string Start(ChainNet.Node one, float lasts)
        {
            string who = One ? "" : Stand();
            // the file's own number, where it lives on a stock of just this
            if (shock.Because[one.Index] is ChainNet.Link l && shock.Stops(l.from) && l.stock > 0 && l.stock < lasts) lasts = l.stock;
            if (!net.Today) return who + "How long their stock lasts is our guess: nobody wrote it down.";
            if (!Stocks(one) || !Kept(Main)) return who + $"Above {Them} everyone can go on for {(lasts < 0.5f ? "only " : "")}\u2248 {Long(lasts)}.";
            return who + (One ? $"Above {Them} everyone lives on stock, for" : "The stock above lasts") + $" \u2248 {Long(lasts)}.";
        }

        /// <summary>What the file knows of a way: what happened when it was closed, or what passes there. No guess, so no sign of one.</summary>
        string Known()
        {
            ChainNet.Link best = null;
            foreach (ChainNet.Link l in Main.Feeds) best = l.To == Through ? l : best;
            return best == null || string.IsNullOrEmpty(best.why) ? "Hardly anyone above feels it." : best.why;
        }

        /// <summary>Where a way is closed ships take another.</summary>
        string Detour()
        {
            foreach (ChainNet.Link l in Main.Feeds)
            {
                if (l.To == Through && !string.IsNullOrEmpty(l.others)) return $"Ships take another way: {l.others.Trim().TrimEnd('.')}.";
            }

            return "Hardly anyone above feels it.";
        }

        /// <summary>How many more have stopped than the two that are told of.</summary>
        int More()
        {
            int more = -Mathf.Min(2, Middle.Count);
            foreach (ChainNet.Node n in shock.Stopped) more += ChainTreeLaw.Leaves(n) > 0 ? 1 : 0;
            return more;
        }

        /// <summary>Of several that stopped the first two, and how many more.</summary>
        string Stand()
        {
            int more = More();
            string first = ChainWords.Titled(ChainWords.Call(Main));
            if (Middle.Count < 2) return $"{first} {(ChainWords.Many(Main) ? "stand" : "stands")} still. ";
            string next = ChainWords.Call(Middle[1]);
            if (Main.kind != "company" && more > 1)
                return $"Its {(shock.Part(Main.Index) < 0.95f ? "part of " : "")}{ChainWords.Call(Main)}, {next} and {more} others {(shock.Part(Main.Index) < 0.95f ? "is" : "are")} missing. ";
            return more > 1 ? $"{first}, {next} and {more} others stand still. " : $"{first} and {next} stand still. ";
        }

        // ---- how it is told

        /// <summary>
        /// Seconds a whole crown takes to fall, a month in which nothing does, the time until the first one falls, that for which one reads
        /// a sentence at the least, and that for which it lingers at the months that matter.
        /// </summary>
        const float Crown = 2.6f, Quiet = 0.19f, Waiting = 1.6f, Reads = 2.3f, Lingering = 1.8f;

        /// <summary>So long before a month that matters it goes slowly, months: what fell before lies on the ground when it has come.</summary>
        const float Before = 0.1f;

        /// <summary>The months at which it lingers: when the first of them have fallen, when the last have, and two years later.</summary>
        public readonly List<float> Marks = new List<float>();

        /// <summary>From this month on nothing changes any more that one could see: there it stops by itself.</summary>
        public float Ends { get; private set; } = ChainShock.Months;

        /// <summary>The month at which it lingers now, if it does.</summary>
        public float? Lingers(float since)
        {
            foreach (float m in Marks)
            {
                if (since >= m - Before - 1e-3f && since <= m + 1e-3f) return m;
            }

            return since >= Ends - 1e-3f ? Ends : (float?)null;
        }

        /// <summary>The last time gone by that is told: that at which what is said became true, or a mark after it.</summary>
        public float Passed(float since)
        {
            float at = From(SceneAt(since));
            foreach (float m in Marks) at = m > at && since >= m - Before - 1e-3f ? m : at;
            return at;
        }

        /// <summary>
        /// How long each part of the three years is seen: as slowly as something falls that is shown, as long as one needs to read what is
        /// said of it, and quickly where nothing happens. The months stay those of the calendar.
        /// </summary>
        void Pace()
        {
            List<ChainNet.Node> seen = new List<ChainNet.Node>(Above);
            seen.AddRange(Below);
            seen.RemoveAll(n => shock.Stops(n.Index));
            Marked(seen);

            int all = shock.Steps;
            float[] takes = new float[all];
            float first = scenes.Count > 1 && seen.Count > 0 && Above.Count > 0 ? scenes[1].From : 0;
            for (int s = 1; s < all; s++)
            {
                float a = shock.When(s - 1), b = shock.When(s), fall = 0;
                foreach (ChainNet.Node n in seen) fall = Mathf.Max(fall, Mathf.Abs(shock.LeftAfter(n.Index, a) - shock.LeftAfter(n.Index, b)));
                takes[s] = Mathf.Max(Quiet * (b - a), Crown * fall, b <= first ? Waiting * (b - a) / first : 0);
            }

            // each sentence can be read
            for (int k = 0; k < scenes.Count; k++)
            {
                float from = scenes[k].From, to = k + 1 < scenes.Count ? scenes[k + 1].From : ChainShock.Months, sum = 0;
                bool In(int s) => shock.When(s) > from + 1e-4f && shock.When(s) <= to + 1e-4f;
                for (int s = 1; s < all; s++) sum += In(s) ? takes[s] : 0;
                // the first one stands there from the start
                float least = k == 0 ? 0.6f : Reads;
                for (int s = 1; s < all && sum > 0 && sum < least; s++) takes[s] *= In(s) ? least / sum : 1;
            }

            foreach (float m in Marks)
            {
                if (m > Ends) continue;
                for (int s = 1; s < all; s++)
                {
                    float a = shock.When(s - 1), b = shock.When(s);
                    if (b > m - Before + 1e-4f && b <= m + 1e-4f) takes[s] += Lingering * (b - a) / Before;
                }
            }

            shock.Tell(takes);
        }

        /// <summary>Which months matter: when most of what falls first has fallen, and when most of what falls last has.</summary>
        void Marked(List<ChainNet.Node> seen)
        {
            float[] whole = { 3, 6, 9, 12, 15, 18, 24 };
            float one = float.PositiveInfinity, last = 0;
            foreach (ChainNet.Node n in seen)
            {
                float least = shock.Least(n.Index);
                if (least > Shows || Above.Count > 0 && !Above.Contains(n)) continue;
                for (int s = 0; s < shock.Steps; s++)
                {
                    if (1 - shock.LeftAfter(n.Index, shock.When(s)) < 0.85f * (1 - least)) continue;
                    one = Mathf.Min(one, shock.When(s));
                    last = Mathf.Max(last, shock.When(s));
                    break;
                }
            }

            float Next(float than, float usual)
            {
                foreach (float m in whole) if (m >= than - 0.05f && m >= usual) return m;
                return 24;
            }

            double most = 0;
            for (int m = 0; m <= ChainShock.Months; m++) most = Math.Max(most, shock.LostAfter(m));
            float full = 0;
            while (full < 24 && shock.LostAfter(full) < 0.85 * most) full += 0.5f;
            float a = Next(float.IsPositiveInfinity(one) ? 0 : one, 3), b = Next(Mathf.Min(full, last), a < 9 ? 9 : a + 3);
            Marks.Add(a);
            if (b > a && b < 24) Marks.Add(b);
            if (a < 24) Marks.Add(24);

            // the last month in which something changes
            float end = 0;
            for (int s = 0; s < shock.Steps; s++)
            {
                foreach (ChainNet.Node n in seen)
                {
                    if (Mathf.Abs(shock.LeftAfter(n.Index, shock.When(s)) - shock.LeftAfter(n.Index, ChainShock.Months)) > 0.05f) end = shock.When(s);
                }
            }

            end = Mathf.Ceil(Mathf.Max(end + 0.5f, scenes[^1].From + 1, 3));
            if (end >= 24) return;
            Ends = end + 1;
            Add(end, "It stays like this.");
        }

        // ---- who could take its place

        /// <summary>Who or what could take its place, in the data's own words about the limb whose loss is felt most, or the next on which they tell of any.</summary>
        string Instead()
        {
            double Felt(ChainNet.Link l) => l.need * Math.Sqrt(1 + ChainTreeLaw.Leaves(l.To)) * (1 - shock.Least(l.to));
            List<ChainNet.Link> missed = new List<ChainNet.Link>();
            foreach (ChainNet.Link l in Through != null ? Main.Feeds : Ways)
            {
                if (shock.Stops(l.from) && !shock.Stops(l.to) && !string.IsNullOrEmpty(l.others)) missed.Add(l);
            }

            if (missed.Count == 0) return "Others step in, slowly.";
            // of two that are missed the same the one that can be told in few words
            missed.Sort((a, b) => (Felt(b) / Mathf.Max(48, b.others.Length)).CompareTo(Felt(a) / Mathf.Max(48, a.others.Length)));
            foreach (ChainNet.Link l in missed)
            {
                string of = ChainWords.Call(l.From);
                foreach (string part in l.others.Trim().TrimEnd('.').Split(';'))
                {
                    string said = part.Trim();
                    // a count needs its source and its year beside it, and there is no room for them here
                    if (said.Length == 0 || said.IndexOfAny(Digits) >= 0 || Themselves(said, l.From)) continue;
                    if (said == "nobody" || said == "none") return $"Nobody can take the place of {of}.";
                    if (said == "few") return $"Few can take the place of {of}.";
                    string some = Some(said), small = ChainShock.Carried(l.From) < 0.4f && some.Length < 34 && !said.StartsWith("no", StringComparison.OrdinalIgnoreCase) ? " That replaces little." : "";
                    if (!One) return $"In place of {of}: {some}." + small;
                    bool only = some.Length < 44 && Only(l) && said.IndexOf("makers", StringComparison.Ordinal) < 0;
                    if (only) Spoken.Add(l.To);
                    return "What else is there? " + (only ? $"For {ChainWords.Call(l.To)}: {some}." : ChainWords.Titled(some) + ".") + small;
                }
            }

            return $"Few can take the place of {ChainWords.Call(missed[0].From)}.";
        }

        static readonly char[] Digits = "0123456789".ToCharArray();

        /// <summary>That is so for one who is named, and not for most of the others who need the same.</summary>
        bool Only(ChainNet.Link l)
        {
            int same = 0, all = 0;
            foreach (ChainNet.Link o in l.From.Feeds)
            {
                if (string.IsNullOrEmpty(o.others)) continue;
                all++;
                same += o.others == l.others ? 1 : 0;
            }

            return 2 * same < all && Named.Contains(l.To);
        }

        /// <summary>Words by which one speaks of those who make a thing.</summary>
        static readonly string[] Makers = { "makers", "builders", "firms make", "ones are growing", "mills", "weavers", "chemists", "forges", "glassworks", "packers", "share the market", "China, Korea" };

        /// <summary>
        /// Whether that speaks of some who stand still themselves, and so are no help: a firm that has stopped, one from the land that has,
        /// or, where a thing is made no more in the whole world, those who made it. Nor does it help that there are few.
        /// </summary>
        bool Themselves(string said, ChainNet.Node of)
        {
            if (said.StartsWith("the same few", StringComparison.Ordinal) || said.EndsWith("one maker each", StringComparison.Ordinal)) return true;
            foreach (ChainNet.Node n in shock.Stopped)
            {
                if (n.kind == "company" && Speaks(said, ChainWords.Call(n))) return true;
            }

            if (!One && of.Zone >= 0)
            {
                string land = ChainWords.Country(of.Zone);
                land = land.Substring(land.LastIndexOf(' ') + 1);
                if (said.IndexOf(land.Substring(0, Mathf.Min(4, land.Length)), StringComparison.Ordinal) >= 0) return true;
            }

            // of some trades the file counts the largest firms by themselves: those go on
            if (of.Zone >= 0 || of.kind == "company" || ChainState.Passage(of) || of.kind == "class" || of.name.StartsWith("Other ", StringComparison.Ordinal)) return false;
            foreach (string word in Makers)
            {
                if (said.IndexOf(word, StringComparison.Ordinal) >= 0) return true;
            }

            return Speaks(said, ChainWords.Call(of));
        }

        /// <summary>Whether a name stands in it as a word of its own.</summary>
        static bool Speaks(string said, string name)
        {
            for (int at = said.IndexOf(name, StringComparison.Ordinal); at >= 0; at = said.IndexOf(name, at + 1, StringComparison.Ordinal))
            {
                int end = at + name.Length;
                if ((at == 0 || !char.IsLetter(said[at - 1])) && (end == said.Length || !char.IsLetter(said[end]))) return true;
            }

            return false;
        }

        /// <summary>A long list is told by its first ones, where it can be parted.</summary>
        static string Some(string said)
        {
            const int Room = 48;
            int at = said.Length > Room ? said.LastIndexOf(',', Room) : -1;
            if (at <= 0 || said.IndexOf(" and ", at, StringComparison.Ordinal) >= 0) return said;
            // no part of it ends in the middle of its own list
            int and = said.IndexOf(", and ", 0, at, StringComparison.Ordinal);
            return said.Substring(0, and > 0 ? and : at);
        }
    }
}
