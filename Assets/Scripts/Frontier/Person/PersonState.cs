using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Somebody who stands in the river: the work they do, how it was pulled, what else they put out. What runs past, what stays and how rare
    /// they are follow from it by <see cref="PersonLaw"/>.
    /// </summary>
    public sealed class PersonSelf
    {
        public readonly PersonNet.Work Work;

        /// <summary>One of the map, or the viewer: their own pay (0: what this work brings), savings, age and followers in place of the average one's. Null: whoever does this work.</summary>
        public FrontierPerson Own { get; internal set; }

        public readonly bool You;

        /// <summary>How much more runs past than usual, in steps of ten; how much rarer the work is than it is, in steps.</summary>
        public float River, Rarer;

        public bool Asleep;

        /// <summary>What they put out, by the numbers of <see cref="PersonNet.Outputs"/>.</summary>
        public readonly bool[] Does;

        public PersonSelf(PersonNet net, PersonNet.Work work, FrontierPerson own, bool you)
        {
            Work = work;
            Own = own;
            You = you;
            Does = new bool[net.Outputs.Count];
            Usual(net);
        }

        /// <summary>What is assumed of everybody: their work, savings, posts to people they know, a child; whoever teaches others for a living also does so one evening a week.</summary>
        public void Usual(PersonNet net)
        {
            Array.Clear(Does, 0, Does.Length);
            Put(net, Work.First);
            if (!Work.Person) return;
            Put(net, "capital");
            Put(net, "content");
            Put(net, "kin-care");
            if (Work.Stands == "knowing") Put(net, "teaching");
        }

        void Put(PersonNet net, string id)
        {
            if (net.Out(id) is PersonNet.Output o) Does[o.Index] = true;
        }

        /// <summary>Dollars a year kept as things are, before a handle was pulled.</summary>
        public double OwnKeeps => Own == null ? Work.keeps : Saver ? Math.Max(0, Own.Wealth) * Work.share : Own.Income > 0 ? Own.Income : Work.keeps;

        public double OwnFlows => Own == null ? Work.flows : Saver ? Math.Max(1, Own.Wealth) : Own.Income > 0 ? Own.Income / Math.Max(1e-9, Work.share) : Work.flows;

        public double Flows => OwnFlows * Math.Pow(10, River);

        public double Keeps => Work.stock ? OwnKeeps * Math.Pow(10, River) : River == 0 && Rarer == 0 ? OwnKeeps : PersonLaw.Keeps(OwnKeeps, OwnFlows, River, Rarer);

        public double Share => Keeps / Math.Max(1, Flows);

        public float Rare => Mathf.Clamp(Work.rare + Rarer, 0, 4);

        /// <summary>They live from what they have saved.</summary>
        public bool Saver => Work.id == "share-saver";

        /// <summary>Something they own does the catching: they stand dry beside it, and the night changes nothing.</summary>
        public bool Owns => Work.Owns;

        public int Age => Own?.Age ?? 40;

        public double Followers => Own != null ? Math.Max(1, Own.Followers) : 214;

        /// <summary>What they have saved: theirs, or as much as they keep in five months.</summary>
        public double Saved => Own != null ? Math.Max(0, Own.Wealth) : Saver ? Work.flows : 0.4 * Work.keeps;

        /// <summary>Years a newcomer needs to take this place, judged; and what such a moat is called: "deep", "shallow" or "none".</summary>
        public float MoatYears => PersonLaw.Years(Work.Moat.years, Rarer);

        public string MoatIs => PersonLaw.Word(MoatYears) == PersonLaw.Word(Work.Moat.years) ? Work.Moat.word ?? "none" : PersonLaw.Word(MoatYears);

        public bool Pulled => Mathf.Abs(River) > 0.005f || Mathf.Abs(Rarer) > 0.005f;
    }

    /// <summary>
    /// Who stands in the river, beside whom, and what was asked about them. Knows nothing of drawing; everything that draws, writes or can be
    /// pulled reads it and hears <see cref="Changed"/>. Main thread.
    /// </summary>
    public static class PersonState
    {
        /// <summary>
        /// The kind of the picks that open somebody. They have no <see cref="Pick.Id"/>: by an id the other ways to see the present look for
        /// the same thing among their own, and nobody stands there who is only a kind of work.
        /// </summary>
        public const string Kind = "work";

        public static PersonNet Net { get; internal set; }

        /// <summary>Who stands in the river, or null: nobody is open.</summary>
        public static PersonSelf Self { get; private set; }

        /// <summary>Who stands beside them, or null.</summary>
        public static PersonSelf Beside { get; private set; }

        /// <summary>The one a handle was taken of last: what is said is about them.</summary>
        public static PersonSelf Held { get; set; }

        /// <summary>Counts up whenever something about them changes.</summary>
        public static int Version { get; private set; }

        /// <summary>What was changed last: an output by its number, or -1.</summary>
        public static int Touched { get; private set; } = -1;

        /// <summary>When that was, on the app's clock.</summary>
        public static float TouchedAt { get; private set; } = -100;

        /// <summary>When a post was sent last.</summary>
        public static float PostedAt { get; private set; } = -100;

        /// <summary>Agents go out from their mind (<see cref="PersonAgents"/>).</summary>
        public static bool Agents { get; private set; }

        /// <summary>The field of all kinds of work is open to choose from: another work, or beside whom.</summary>
        public static bool Choosing { get; private set; }

        public static bool ChoosingBeside { get; private set; }

        /// <summary>Other people stand there, or none do any more.</summary>
        public static event Action Opened;

        /// <summary>Something about them changed.</summary>
        public static event Action Changed;

        public static void Open(PersonNet.Work work, FrontierPerson own = null, bool you = false)
        {
            if (Net != null && work != null) Open(new PersonSelf(Net, work, own, you));
        }

        public static void Open(PersonSelf self)
        {
            if (Net == null || self == null || self == Self) return;
            self.Asleep = Self != null && Self.Asleep;
            Self = Held = self;
            Choosing = false;
            Touched = -1;
            if (Beside != null && Beside.Work == self.Work) Beside = null;
            Version++;
            Opened?.Invoke();
        }

        /// <summary>They have said something else of themselves: everything follows, and what was pulled stays pulled.</summary>
        public static void Renew(FrontierPerson own)
        {
            if (Self == null || own == null || Self.Own == own) return;
            Self.Own = own;
            Say();
        }

        public static void Close()
        {
            if (Self == null) return;
            Self = Beside = Held = null;
            Choosing = Agents = false;
            Touched = -1;
            Version++;
            Opened?.Invoke();
        }

        public static void Stand(PersonNet.Work beside)
        {
            if (Self == null || Beside?.Work == beside) return;
            Beside = beside == null || beside == Self.Work ? null : new PersonSelf(Net, beside, null, false);
            // whoever has gone has no handles any more
            if (Beside == null || Held != Beside) Held = Self;
            Choosing = false;
            Version++;
            Opened?.Invoke();
        }

        /// <summary>Opens or closes the field one chooses from.</summary>
        public static void Choose(bool on, bool beside = false)
        {
            if (Self == null || Choosing == on && ChoosingBeside == beside) return;
            Choosing = on;
            ChoosingBeside = beside;
            Say();
        }

        /// <summary>Pulls the bank: so many steps of ten more runs past.</summary>
        public static void Pull(PersonSelf of, float river)
        {
            river = Mathf.Clamp(river, -2, 4);
            if (of == null || of.River == river) return;
            of.River = river;
            Held = of;
            Say();
        }

        /// <summary>Closes or opens the fingers: how hard to replace, 0 to 4.</summary>
        public static void Close(PersonSelf of, float rare)
        {
            if (of == null) return;
            rare = Mathf.Clamp(rare, 0, 4) - of.Work.rare;
            if (Mathf.Abs(rare) < 1e-3f) rare = 0;
            if (of.Rarer == rare) return;
            of.Rarer = rare;
            Held = of;
            Say();
        }

        public static void Sleep(PersonSelf of, bool on)
        {
            if (of == null || of.Asleep == on) return;
            of.Asleep = on;
            Held = of;
            Say();
        }

        /// <summary>Sends the agents out, or calls them back. What may come does not move by it: nobody has counted a life with them.</summary>
        public static void SetAgents(bool on)
        {
            if (Agents == on) return;
            Agents = on;
            Say();
        }

        public static void Output(int i, bool on)
        {
            if (Self == null || i < 0 || i >= Self.Does.Length) return;
            Touched = i;
            TouchedAt = GraphTime.Now;
            Self.Does[i] = on;
            Say();
        }

        /// <summary>Everything as it was before a handle was pulled.</summary>
        public static void AsItIs()
        {
            if (Self == null) return;
            foreach (PersonSelf p in new[] { Self, Beside })
            {
                if (p == null) continue;
                p.River = p.Rarer = 0;
                p.Asleep = false;
            }

            Self.Usual(Net);
            Agents = false;
            Say();
        }

        public static void Post()
        {
            PostedAt = GraphTime.Now;
            Say();
        }

        static void Say()
        {
            Version++;
            Changed?.Invoke();
        }

        internal static void Reset()
        {
            Net = null;
            Self = Beside = Held = null;
            Choosing = ChoosingBeside = Agents = false;
            Touched = -1;
            TouchedAt = PostedAt = -100;
            Version = 0;
            Opened = Changed = null;
        }
    }
}
