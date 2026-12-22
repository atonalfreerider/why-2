using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// A land or a person on the stage of <see cref="ChainFateStage"/>. No thing of the tree has their future; the app's own possible worlds and
    /// its own lives have it: a leaf is as sure as the part of these in which it is there.
    /// </summary>
    internal sealed class ChainFateOther
    {
        /// <summary>Stands for it where a thing of the tree would; its kind is "land" or "life".</summary>
        public ChainNet.Node Node;

        public ChainField.Fate Fate;
        public ChainField.Moat Moat;

        /// <summary>What it makes or earns in a year, $bn.</summary>
        public double Usd;

        /// <summary>After each of the years that were counted: the part of all worlds, or lives, in which it is smaller than today.</summary>
        public float[] Less;

        /// <summary>Its land; -1: a person.</summary>
        public int Zone = -1;

        /// <summary>Who follows it, by how much a land makes, and how many years that one would need to have caught up; -1: nobody does in sight.</summary>
        public int Next = -1;

        public float Ahead;

        public bool Person => Zone < 0;
    }

    /// <summary>
    /// What may become of the lands and of a nurse, worked out once, when one looks ahead for the first time: of a land from the 200 worlds of
    /// <see cref="FrontierFutures"/> (incomes and people), of the nurse from lives of an American of 35 (<see cref="FrontierLife"/>).
    /// </summary>
    internal static class ChainFateOthers
    {
        /// <summary>Worlds that are counted, and lives; a land with fewer leaves on the tree has no colours of its own yet.</summary>
        internal const int Worlds = 200;

        internal static int Lives => ChainLeavesLayer.Few > 1 ? 1000 : 2000;

        const int LeastLeaves = 30;

        /// <summary>Nobody looks further than so many years for who catches up.</summary>
        const int Furthest = 60;

        /// <summary>What a hospital nurse in America is paid, dollars a year (web.json, hospital-nurse).</summary>
        const double NursePay = 100200;

        static readonly Dictionary<ChainNet.Node, ChainFateOther> byNode = new Dictionary<ChainNet.Node, ChainFateOther>();
        static ChainFateOther[] lands;
        static Task<List<ChainFateOther>> making;
        static string worldText, lifeText;

        internal static ChainFateOther Nurse { get; private set; }

        internal static bool Ready { get; private set; }

        internal static void Reset(string worlds, string life)
        {
            (worldText, lifeText) = (worlds, life);
            byNode.Clear();
            lands = null;
            making = null;
            Nurse = null;
            Ready = false;
        }

        /// <summary>What stands behind a node that is none of the tree; null for one of the tree.</summary>
        internal static ChainFateOther Of(ChainNet.Node n) => n != null && byNode.TryGetValue(n, out ChainFateOther o) ? o : null;

        internal static ChainFateOther Land(int zone) => lands != null && zone >= 0 && zone < lands.Length ? lands[zone] : null;

        /// <summary>"china", "nurse", or the id of a land; null if nobody knows it.</summary>
        internal static ChainFateOther Of(string id) => id == "nurse" ? Nurse : Land(FrontierRoot.Land.ZoneOf(id == "china" ? "CHN" : id == "america" ? "USA" : id));

        /// <summary>Begins to work it out, and says once that it is done. Main thread.</summary>
        internal static bool Tick()
        {
            if (Ready || worldText == null || lifeText == null) return false;
            if (making == null)
            {
                FrontierLand land = FrontierRoot.Land;
                ChainNet net = ChainState.Net;
                int lives = Lives;
                making = Task.Run(() => Make(land, net, lives));
            }

            if (!making.IsCompleted) return false;
            Ready = true;
            if (making.IsFaulted)
            {
                Debug.LogException(making.Exception);
                return false;
            }

            lands = new ChainFateOther[FrontierRoot.Land.Zones.Count];
            foreach (ChainFateOther o in making.Result)
            {
                byNode[o.Node] = o;
                if (o.Person) Nurse = o;
                else lands[o.Zone] = o;
            }

            return true;
        }

        /// <summary>For the shot list, which does not wait.</summary>
        internal static void Wait()
        {
            Tick();
            making?.Wait();
            Tick();
        }

        // ---------------------------------------------------------------- any thread

        static List<ChainFateOther> Make(FrontierLand land, ChainNet net, int lives)
        {
            List<ChainFateOther> all = Countries(land, net);
            all.Add(Person(net, lives));
            return all;
        }

        static List<ChainFateOther> Countries(FrontierLand land, ChainNet net)
        {
            FrontierFutures future = FrontierFutures.Build(worldText, land);
            int zones = land.Zones.Count, count = Mathf.Min(Worlds, future.Worlds);
            float[] low = new float[future.Worlds * zones], own = new float[low.Length], people = new float[low.Length];
            // what a land works on is what its things in the tree work on
            Vector3[] works = new Vector3[zones];
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Zone >= 0 && n.Here) works[n.Zone] += (float)ChainTreeLaw.Leaves(n) * new Vector3(n.works[0], n.works[1], n.works[2]);
            }

            List<ChainFateOther> all = new List<ChainFateOther>();
            int[] years = ChainField.Now.Chances.years;
            float[][][] sizes = new float[zones][][];
            for (int z = 0; z < zones; z++) sizes[z] = new float[years.Length][];
            for (int y = 0; y < years.Length; y++)
            {
                float year = future.First + years[y];
                future.Show(year, null, 0, low, own, people);
                for (int z = 0; z < zones; z++)
                {
                    float grown = (float)(Makes(land, z, year) / Makes(land, z, future.First));
                    float[] of = sizes[z][y] = new float[count];
                    for (int w = 0; w < count; w++) of[w] = grown * Mathf.Pow(10, low[w * zones + z] + people[w * zones + z]);
                }
            }

            for (int z = 0; z < zones; z++)
            {
                float leaves = works[z].x + works[z].y + works[z].z;
                if (leaves < LeastLeaves) continue;
                ChainFateOther o = new ChainFateOther { Zone = z, Usd = Makes(land, z, future.First) };
                Vector3 part = works[z] / leaves;
                o.Node = new ChainNet.Node { id = land.Zones[z].id, name = land.Zones[z].name, kind = "land", works = new[] { part.x, part.y, part.z }, usd = o.Usd, Index = 200 + z, Zone = z, Here = true };
                (o.Fate, o.Less) = Count(sizes[z]);
                Follows(land, future.First, o);
                // what is before a land is no moat that was judged, but it is drawn as one: of what states are made of
                if (o.Next >= 0) o.Moat = new ChainField.Moat { id = o.Node.id, word = o.Ahead >= ChainField.Deep ? "deep" : "shallow", years = o.Ahead, kinds = new[] { "licence" }, by = "nothing" };
                all.Add(o);
            }

            return all;
        }

        /// <summary>What a land makes in a year, $bn, by what money buys there; past the last year that is expected it goes on as in the ten years before.</summary>
        static double Makes(FrontierLand land, int zone, float year)
        {
            const float last = 2050;
            double At(float y) => land.Zones[zone].gdpPerPerson * land.Income(zone, y) * land.Population(zone, y) * 1e-6;
            return year <= last ? At(year) : At(last) * Math.Pow(At(last) / At(last - 10), (year - last) / 10);
        }

        static void Follows(FrontierLand land, int first, ChainFateOther o)
        {
            for (int z = 0; z < land.Zones.Count; z++)
            {
                if (z == o.Zone || Makes(land, z, first) >= o.Usd) continue;
                float before = Mathf.Log((float)(Makes(land, z, first) / o.Usd));
                for (int y = 1; y <= Furthest && (o.Next < 0 || y <= o.Ahead + 1); y++)
                {
                    float now = Mathf.Log((float)(Makes(land, z, first + y) / Makes(land, o.Zone, first + y)));
                    if (now >= 0)
                    {
                        float years = y - now / Mathf.Max(1e-6f, now - before);
                        if (o.Next < 0 || years < o.Ahead) (o.Next, o.Ahead) = (z, years);
                        break;
                    }

                    before = now;
                }
            }
        }

        static ChainFateOther Person(ChainNet net, int lives)
        {
            LifeRates rates = LifeRates.Load(lifeText);
            FrontierLife life = new FrontierLife(rates, lives);
            // what an American of that age owns in the middle hardly bends what one is paid
            life.Run(new LifeStart { Age = 35, Income = NursePay, Wealth = 0.94 * NursePay, Followers = 100, Ahead = 0.5, Bold = 0.35, Guard = 0.4, Stays = rates.Stays(NursePay), Way = Way.None, Scale = 1, Move = 1 });
            int[] years = ChainField.Now.Chances.years;
            float[][] sizes = new float[years.Length][];
            for (int y = 0; y < years.Length; y++)
            {
                sizes[y] = new float[lives];
                for (int i = 0; i < lives; i++) sizes[y][i] = (float)(life.Pay(i, years[y]) / NursePay);
            }

            ChainFateOther o = new ChainFateOther { Usd = NursePay * 1e-9, Moat = ChainField.Now.OfWork("hospital-nurse") };
            o.Node = new ChainNet.Node { id = "nurse", name = "A nurse", kind = "life", works = net.Of("doctors-nurses")?.works ?? new[] { 0.1f, 0.5f, 0.4f }, usd = o.Usd, Index = 300, Here = true };
            (o.Fate, o.Less) = Count(sizes);
            return o;
        }

        /// <summary>Turns how large it is in every world, or life, after each of the years into the table all the others have.</summary>
        static (ChainField.Fate, float[]) Count(float[][] sizes)
        {
            float[] shares = ChainField.Now.Chances.shares, less = new float[sizes.Length];
            ChainField.Fate f = new ChainField.Fate { gone = new float[sizes.Length], q = new float[sizes.Length][], of = "leaves" };
            for (int y = 0; y < sizes.Length; y++)
            {
                float[] of = sizes[y];
                Array.Sort(of);
                int smaller = 0;
                while (smaller < of.Length && of[smaller] < 1) smaller++;
                less[y] = smaller / (float)of.Length;
                f.q[y] = new float[shares.Length];
                for (int k = 0; k < shares.Length; k++)
                {
                    float at = 0.01f * shares[k] * (of.Length - 1);
                    int a = Mathf.Min((int)at, of.Length - 2);
                    f.q[y][k] = Mathf.Lerp(of[a], of[a + 1], at - a);
                }
            }

            return (f, less);
        }
    }
}
