using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What the chain says about a picked thing, always in the same order: why it is here, what it stands on, what stands on it,
    /// who gets the money. And what the shock does, in the order it arrives.
    /// </summary>
    public static class ChainWords
    {
        /// <summary>How many of what a thing stands on, and of what stands on it: as many as a card has room for.</summary>
        static int Rows => ChainRoot.Upright ? 1 : 2;

        /// <summary>The five words, asked of a chain.</summary>
        internal static readonly string[] Questions = { "Who does the work?", "Who pays whom?", "Who holds a gate?", "Who is seen?", "What if one stops?" };

        /// <summary>The clock's three tiers, and the one place gold is allowed.</summary>
        static readonly (string word, Color color, bool loose)[] Tiers =
        {
            ("Matter", GraphStyle.Matter, false), ("Life", GraphStyle.Life, false), ("Mind", GraphStyle.Humans, false), ("Wealth", FrontierLaw.Capital, false)
        };

        internal static (string word, Color color, bool loose)[] Key() => Tiers;

        static readonly string[] Lines =
        {
            "Every light in here is people at work.\n<b><color=#FFFFFF>Where would you stand?</color></b>",
            "Money falls from whoever pays.\nWhere it is caught, it turns to gold.",
            "Where a stream is squeezed, nobody else can do it.\nWhoever holds that place can close it.",
            "White rises from whatever is seen.\nMost of it falls back.",
            "Nothing here stands by itself.\n<b><color=#FFFFFF>Click one: what if it stops?</color></b>"
        };

        const string First = "Money falls like water.\n<b><color=#FFFFFF>Where few can do the work, gold gathers.</color></b>";

        static ChainNet.Node saidOf;
        static int saidLand = -1, saidMonth = -1, saidYear = -1, pastOf = -1;
        static string past;
        static ChainShock saidShock;
        static string line;

        /// <summary>The one sentence of this moment. A new string only when it says something new.</summary>
        internal static string Sentence()
        {
            ChainShock shock = ChainState.Shock;
            if (shock != null)
            {
                int month = Mathf.FloorToInt(ChainState.Month);
                if (shock != saidShock || month != saidMonth || line == null)
                {
                    saidShock = shock;
                    saidMonth = month;
                    line = month < 1 ? $"{Upper(shock.Title)} has stopped.\nEveryone still has some stock."
                        : $"Month {month} without {shock.Title}.\nWhat has no stock and no second source fails first.";
                }

                return line;
            }

            saidMonth = -1;
            saidShock = null;
            if (ChainState.Net.Now != saidYear) line = null;
            saidYear = ChainState.Net.Now;
            if (ChainState.Picked != null || ChainState.Land >= 0)
            {
                if (ChainState.Picked != saidOf || ChainState.Land != saidLand || line == null)
                {
                    saidOf = ChainState.Picked;
                    saidLand = ChainState.Land;
                    string name = saidOf != null ? saidOf.name : FrontierRoot.Land.Zones[saidLand].name;
                    line = saidOf != null ? $"Below: what made {name} possible.\nAbove: what it makes possible."
                        : $"Lit: what is made in {name},\nwhat it takes from others, and what they take from it.";
                }

                return line;
            }

            saidOf = null;
            saidLand = -1;
            line = null;
            if (!ChainState.Net.Today)
            {
                if (pastOf != saidYear) past = Past(ChainState.Net.Moments[pastOf = saidYear]);
                return past;
            }

            return FrontierState.Lens == Lens.People && !asked ? First : Lines[(int)FrontierState.Lens];
        }

        /// <summary>A year of the past: what stood at the top then, and what had to be there first.</summary>
        static string Past(ChainNet.Moment m) =>
            $"In {m.year} the top was {Lower(m.peak)}.\n<b><color=#FFFFFF>What had to be there first?</color></b>";

        /// <summary>Where the past is known for.</summary>
        internal static string Place(ChainNet net) => net.Moments[net.Now].land == "USA" ? "United States" : "the world";

        /// <summary>Something was picked once: the first sentence has done its work.</summary>
        static bool asked;

        internal static void Forget()
        {
            asked = false;
            line = null;
            saidOf = null;
            saidShock = null;
            saidLand = saidMonth = saidYear = pastOf = -1;
            ChainState.PickedChanged += () => asked |= ChainState.Picked != null;
        }

        static readonly List<ChainNet.Link> border = new List<ChainNet.Link>();

        /// <summary>A land as a part of the chain: what it cannot make itself, and what others would miss.</summary>
        public static Card Land(int zone)
        {
            string name = FrontierRoot.Land.Zones[zone].name;
            double made = 0, kept = 0;
            int things = 0;
            foreach (ChainNet.Node n in ChainState.Net.Nodes)
            {
                if (!n.Here || n.Zone != zone || n.usd <= 0) continue;
                made += n.usd;
                kept += n.kept;
                things++;
            }

            Card c = new Card { Title = name, Subtitle = things == 0 ? "Nothing in this chain is made here alone" : "What its companies do in the chain", Accent = FrontierLaw.State };
            if (things > 0)
            {
                c.Row("Comes in, a year", Billions(made));
                c.Row("Of each $100, kept", "$" + Math.Round(100 * kept / made).ToString("0", CultureInfo.InvariantCulture), Mathf.Clamp01((float)(kept / made)), FrontierLaw.State);
            }

            Border(c, zone, true, "It takes from others");
            Border(c, zone, false, "Others take from it");
            if (things > 0) c.Button("What if it stops?", () => ChainState.Stop(zone, name));
            c.Source = "How much each is needed is judged from what is published; money is measured";
            return c;
        }

        static void Border(Card c, int zone, bool takes, string head)
        {
            ChainState.Border(zone, takes, border);
            Neighbours(c, head, border, takes);
        }

        static readonly HashSet<ChainNet.Node> told = new HashSet<ChainNet.Node>();

        /// <summary>The first few at the other end of these links, each once, with what passes between them.</summary>
        static void Neighbours(Card c, string head, List<ChainNet.Link> links, bool below)
        {
            told.Clear();
            foreach (ChainNet.Link l in links)
            {
                ChainNet.Node there = below ? l.From : l.To;
                if (told.Count == Rows) return;
                if (!told.Add(there)) continue;
                if (told.Count == 1) c.Row(head, "");
                c.Row(there.name, l.what, l.need, there.Tint);
            }
        }

        /// <summary>"$57.7B" for billions of dollars.</summary>
        public static string Billions(double bn) => FrontierLaw.Money(bn * 1e9, 3);

        // a name that begins with capitals stays as it is
        static string Lower(string s) => string.IsNullOrEmpty(s) || s.Length > 1 && char.IsUpper(s[1]) ? s : char.ToLower(s[0], CultureInfo.InvariantCulture) + s.Substring(1);

        static string Upper(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0], CultureInfo.InvariantCulture) + s.Substring(1);

        /// <summary>How long it would take to go round it, in words.</summary>
        public static string Wait(float months) =>
            months < 1.5f ? "replaced within weeks" : months < 21 ? $"\u2248{Mathf.RoundToInt(months)} months to replace half" : $"\u2248{Mathf.RoundToInt(months / 12)} years to replace half";

        public static Card Card(ChainNet.Node n)
        {
            Card c = new Card { Title = n.name, Subtitle = Upper(n.does), Text = n.why, Accent = n.Tint, Source = n.source };
            Money(c, n);
            Neighbours(c, "What it stands on", n.Needs, true);
            List<ChainNet.Link> most = new List<ChainNet.Link>(n.Feeds);
            most.Sort((a, b) => b.need.CompareTo(a.need));
            Neighbours(c, "What stands on it", most, false);

            c.Button("What if it stops?", () => ChainState.Stop(n));
            return c;
        }

        /// <summary>Of each $100 that comes in: suppliers, people, what is kept.</summary>
        static void Money(Card c, ChainNet.Node n)
        {
            if (n.usd <= 0) return;
            c.Row(ChainState.Net.Today ? "Comes in, a year" : $"Came in, in {ChainState.Net.Moments[ChainState.Net.Now].year}", Billions(n.usd));
            double kept = n.kept / n.usd, wages = n.people > 0 && n.pay > 0 ? n.people * n.pay / 1e9 / n.usd : 0;
            if (n.kept != 0) c.Row("Of each $100, kept", "$" + Math.Round(100 * kept).ToString("0", CultureInfo.InvariantCulture), Mathf.Clamp01((float)kept), n.gold > 0 ? FrontierLaw.Capital : FrontierLaw.State);
            else if (wages > 0 && wages < 1) c.Row("Paid to its people", "$" + Math.Round(100 * wages).ToString("0", CultureInfo.InvariantCulture), (float)wages, FrontierLaw.People);
        }

        /// <summary>The first things a shock reaches, in order: "month 3: NVIDIA, 60% less".</summary>
        public static Card Shock(ChainShock s, ChainNet net, float month)
        {
            Card c = new Card { Title = "If " + s.Title + " stops", Accent = FrontierLaw.State, Source = "Simulated from who needs what, how long stocks last and how long another source takes; need and time are judged" };
            double lost = s.Lost(month);
            c.Text = month < 0.5f ? "Nothing is felt yet: everyone still has stock." : $"After {Mathf.RoundToInt(month)} months \u2248{Billions(lost)} a year of work cannot be done.";
            List<ChainNet.Node> hit = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && !float.IsNaN(s.Hit[n.Index]) && s.Hit[n.Index] <= month && !s.Stopped.Contains(n)) hit.Add(n);
            }

            hit.Sort((a, b) => ((1 - s.Made(b.Index, month)) * b.usd).CompareTo((1 - s.Made(a.Index, month)) * a.usd));
            for (int i = 0; i < hit.Count && i < 6; i++)
            {
                float loses = 1 - s.Made(hit[i].Index, month);
                c.Row(hit[i].name, $"\u2248{Mathf.RoundToInt(100 * loses)}% less, from month {Mathf.RoundToInt(s.Hit[hit[i].Index])}", loses, hit[i].Tint);
            }

            c.Button("Let it run again", ChainState.EndShock);
            return c;
        }
    }
}
