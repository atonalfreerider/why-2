using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// One tile's circulation of money: two rivers that gather over its ground to its summit city and go on to its largest companies,
    /// one in leaps toward what is wanted, one low and close away from what is feared, both in the colours of what is bought; gold that
    /// comes from the companies that keep more than the ordinary to their owners and the peaks; wages that fall as rain on the working
    /// ground, in the colour of the work there; and the little that stays. Built on a worker thread from the land's own relief; one
    /// grain is the same money everywhere.
    /// </summary>
    public sealed class MoneyCircuit
    {
        /// <summary>A company money flows to.</summary>
        public sealed class Company
        {
            public string id, name;
            public int tile;
            public float u, v, bu, bv, r, desire;
            public double value, revenue;
            public double? income;

            /// <summary>Of what its work keeps, the part beyond an ordinary tenth of what it sells: that is gold.</summary>
            public float Spike => FrontierTiers.Now.Earned(id, revenue, income ?? 0) is double kept && kept > 0 ? (float)System.Math.Max(0, 1 - 0.1 * revenue / kept) : 0;
        }

        /// <summary>What a circuit is made from.</summary>
        public sealed class Facts
        {
            /// <summary>What the tile's people spend a day, in billions of dollars, and how much of it runs from a fear.</summary>
            public float Day, Fear;

            /// <summary>Of each dollar spent: wages, what is left to owners; and of income, what stays.</summary>
            public float Wages, Owners, Stays;

            /// <summary>What the river toward desire buys, and the one away from fear, as shares: matter, life; the rest is mind.</summary>
            public Vector2 Wants, Needs;

            /// <summary>Dollars a day a grain stands for, in billions.</summary>
            public float Grain;

            /// <summary>One coin in so many is drawn round the eye.</summary>
            public int Cut = 1;

            /// <summary>What a person spends a day against a person of the land that spends most.</summary>
            public float Rich;

            /// <summary>Of all that stays, the part of each fifth of the people, the poorest first.</summary>
            public float[] Savers;

            /// <summary>Per fifth: what a person spends against the average, and how much more of it runs from a fear.</summary>
            public float[][] Fifths;

            /// <summary>The tile's companies, the largest first.</summary>
            public List<Company> Companies;
        }

        /// <summary>The smallest stream drawn, as a share of the tile's spending.</summary>
        const float Least = 0.01f;

        /// <summary>One grain in so many is drawn from afar; the others join as the camera comes to a land.</summary>
        const int Few = 5;

        const int MostCompanies = 8;

        /// <summary>A company further from the summit than this gets a river only if it carries this many billions a day.</summary>
        const float Beside = 0.9f, Great = 2;

        /// <summary>
        /// On the ground (it rises and grows with the land) and in the air, each as drawn from afar and what joins it from near;
        /// most of what falls, wages and what stays; and the lights of what has fallen and lies there.
        /// </summary>
        public readonly FrontierMoneyMesh Ground = new FrontierMoneyMesh(), GroundFine = new FrontierMoneyMesh(), Sky = new FrontierMoneyMesh(), SkyFine = new FrontierMoneyMesh(), Falls = new FrontierMoneyMesh(), Lies = new FrontierMoneyMesh();

        /// <summary>Everything stays inside, in the frontier's space.</summary>
        public readonly Bounds Bounds;

        /// <summary>The gold that comes down to owners, the rivers of what is spent, and all of them.</summary>
        public IReadOnlyList<MoneyRiver> Arches => gold;

        public IReadOnlyList<MoneyRiver> Rivers => rivers;

        /// <summary>Where the tile's companies float (u, v, steps), and how large they are.</summary>
        public IEnumerable<Vector4> Bodies => facts.Companies.Select(c => new Vector4(c.bu, c.bv, FrontierLaw.Money(c.value * 1e9), c.r));

        public IEnumerable<MoneyRiver> All => rivers.Concat(gold);

        /// <summary>Places in the thick of the rain of wages, and a little above where something stays: among them the names find theirs.</summary>
        public readonly List<Vector3> Drops = new List<Vector3>(), Flakes = new List<Vector3>();

        readonly FrontierLand land;
        readonly int tile;
        readonly float half;
        readonly Facts facts;
        readonly MoneyDice dice;
        readonly MoneyWays[] ways = new MoneyWays[2];
        readonly List<MoneyRiver> rivers = new List<MoneyRiver>(), gold = new List<MoneyRiver>();

        public MoneyCircuit(FrontierLand land, int tile, Facts facts)
        {
            this.land = land;
            this.tile = tile;
            this.facts = facts;
            half = land.Tiles[tile].half;
            dice = new MoneyDice((uint)tile + 11);
            Vector2 summit = Summit();
            float top = GroundAt(summit);
            float[,] had = new float[2, 3];   // toward desire, from fear: what the streams so far carry of each tier
            foreach (MoneyReach r in FrontierMoneyRivers.Ground(land, tile, summit, Least, r => Fifth(r, 0), r => 1 - facts.Fear - Fifth(r, 1), ways)) Stream(r, had);
            List<Company> companies = Mouths(summit);
            List<FrontierMoneyRivers.Mouth> mouths = Shares(companies);
            foreach (MoneyReach r in FrontierMoneyRivers.Arcs(tile, new Vector3(summit.x, summit.y, top), mouths)) Add(r, MoneyKind.Desire);
            foreach (MoneyReach r in FrontierMoneyRivers.Low(tile, summit, mouths, at => land.Rank(tile, at).x, rank => land.StepsDrawn(land.Tiles[tile].Zone, FrontierLaw.GroundRank(rank)))) Add(r, MoneyKind.Fear);
            foreach (MoneyReach r in Gold(companies)) gold.Add(new MoneyRiver(r, MoneyKind.Gold, Tier.Mind, facts.Day, dice));

            // what keeps low lies under what leaps, and is drawn before it
            List<MoneyRiver> laid = rivers.OrderBy(r => r.Kind == MoneyKind.Fear ? 0 : 1).ToList();
            rivers.Clear();
            rivers.AddRange(laid);
            foreach (MoneyRiver r in rivers) r.Draw(r.Reach.Air ? Of(r, Ground, Sky) : r.Reach.Stem || r.Most > 0.009f ? Ground : GroundFine, dice);
            foreach (MoneyRiver r in gold) r.Draw(Sky, dice);
            float grains = facts.Day / facts.Grain;
            Scatter(rivers, grains, 1, 0.9f);
            float caught = 0;
            foreach (MoneyRiver r in gold) caught += r.Reach.Flow[0].x;
            Scatter(gold, grains * caught, 1.1f, 1.2f);
            Rain(grains * facts.Wages);
            Stay(grains * facts.Stays);

            Vector2 centre = land.Centre(tile);
            Bounds = new Bounds(new Vector3(centre.x, 0.8f, centre.y), new Vector3(2 * half + 1.4f, 2.6f, 2 * half + 1.4f));
        }

        /// <summary>
        /// A stream over the ground. All of a land buy the same, so each is given the tier that the streams before it, the larger ones, are
        /// furthest short of: together they show the shares although a thin one has one colour.
        /// </summary>
        void Stream(MoneyReach reach, float[,] had)
        {
            MoneyKind kind = reach.Flow[reach.Flow.Count - 1].x > 0 ? MoneyKind.Desire : MoneyKind.Fear;
            Vector2 buys = kind == MoneyKind.Fear ? facts.Needs : facts.Wants;
            float money = 0, all = 0, most = float.NegativeInfinity;
            for (int i = 0; i < reach.At.Count; i++)
            {
                reach.Buys.Add(buys);
                money += reach.Flow[i].x + reach.Flow[i].y;
            }

            for (int t = 0; t < 3; t++) all += had[(int)kind, t];
            int own = 0;
            for (int t = 0; t < 3; t++)
            {
                float lacks = (t == 0 ? buys.x : t == 1 ? buys.y : 1 - buys.x - buys.y) * (all + money) - had[(int)kind, t];
                if (lacks <= most) continue;
                most = lacks;
                own = t;
            }

            had[(int)kind, own] += money;
            rivers.Add(new MoneyRiver(reach, kind, (Tier)own, facts.Day, dice));
        }

        /// <summary>A river from the summit to a company, or to several: it has the colour of what they sell.</summary>
        void Add(MoneyReach reach, MoneyKind kind)
        {
            Vector2 b = reach.Buys[reach.Buys.Count / 2];
            rivers.Add(new MoneyRiver(reach, kind, FrontierTiers.Most(b.x, b.y, 1 - b.x - b.y), facts.Day, dice));
        }

        /// <summary>A river goes with the ground unless it goes through the air.</summary>
        static FrontierMoneyMesh Of(MoneyRiver r, FrontierMoneyMesh ground, FrontierMoneyMesh sky) => !r.Reach.Air || r.Kind == MoneyKind.Fear ? ground : sky;

        /// <summary>The rank whose rise in the years carries what is laid on the ground.</summary>
        const float Typical = 1.2f;

        /// <summary>How high its typical place stands in the year shown, in steps: what is laid on the ground rises with it.</summary>
        public float Stands => land.Steps(land.Tiles[tile].Zone, Typical);

        float GroundAt(Vector2 at) => land.StepsDrawn(land.Tiles[tile].Zone, FrontierLaw.GroundRank(land.Rank(tile, at).x));

        /// <summary>A value of the income fifths at a rank of the land.</summary>
        float Fifth(float rank, int which)
        {
            float x = Mathf.Clamp((1 - Mathf.Pow(10, -rank)) * 5 - 0.5f, 0, 3.999f);
            int i = (int)x;
            return Mathf.Lerp(facts.Fifths[i][which], facts.Fifths[i + 1][which], x - i);
        }

        /// <summary>The tile's first city, or its highest ground where the files name none.</summary>
        Vector2 Summit()
        {
            foreach (FrontierLand.City c in land.Cities)
                if (c.tile == tile) return new Vector2(c.u, c.v);
            return Highest(Vector2.zero, 10);
        }

        /// <summary>The highest ground within reach of a place.</summary>
        Vector2 Highest(Vector2 at, float reach)
        {
            int n = land.Size, row = tile * n * n;
            float most = -1;
            Vector2 best = at;
            for (int k = 0; k < n * n; k++)
            {
                Vector2 f = land.Field[row + k];
                if (f.x <= most || f.y <= 0.01f) continue;
                Vector2 m = Place(k % n, k / n);
                if ((m - at).sqrMagnitude > reach * reach) continue;
                most = f.x;
                best = m;
            }

            return best;
        }

        Vector2 Place(int i, int j) => new Vector2(((i + 0.5f) / land.Size * 2 - 1) * half, ((j + 0.5f) / land.Size * 2 - 1) * half);

        // ---------------------------------------------------------------- companies

        List<Company> Mouths(Vector2 summit)
        {
            List<Company> largest = facts.Companies;
            if (largest.Count > MostCompanies) largest = largest.GetRange(0, MostCompanies);
            double all = 0;
            foreach (Company c in largest) all += c.revenue;
            float Far(Company c) => Vector2.Distance(new Vector2(c.bu, c.bv), summit);
            List<Company> near = largest.FindAll(c => Far(c) < Beside || c.revenue / all * facts.Day > Great);
            if (near.Count == 0 && largest.Count > 0) near.Add(largest[0]);
            return near;
        }

        /// <summary>What reaches each company: the land's two rivers divided as the companies take money, more of the one toward desire where they sell what is wanted.</summary>
        List<FrontierMoneyRivers.Mouth> Shares(List<Company> companies)
        {
            double wants = 1e-9, needs = 1e-9;
            foreach (Company c in companies)
            {
                wants += c.revenue * c.desire;
                needs += c.revenue * (1 - c.desire);
            }

            List<FrontierMoneyRivers.Mouth> mouths = new List<FrontierMoneyRivers.Mouth>();
            foreach (Company c in companies)
                mouths.Add(new FrontierMoneyRivers.Mouth
                {
                    At = Body(c), Seat = new Vector2(c.u, c.v), Sells = FrontierTiers.Now.Company(c.id),
                    Flow = new Vector2((float)(c.revenue * c.desire / wants) * (1 - facts.Fear), (float)(c.revenue * (1 - c.desire) / needs) * facts.Fear)
                });
            return mouths;
        }

        static Vector3 Body(Company c) => new Vector3(c.bu, c.bv, FrontierLaw.Money(c.value * 1e9));

        /// <summary>
        /// Gold: from each company that keeps more than the ordinary to those who are known to own it, and over an arch down on the highest
        /// ground near its seat. The others leave their owners the ordinary, which is no spike.
        /// </summary>
        List<MoneyReach> Gold(List<Company> companies)
        {
            List<MoneyReach> arches = new List<MoneyReach>();
            double all = 0;
            foreach (Company c in companies) all += c.revenue;
            foreach (Company c in companies)
            {
                float share = (float)(c.revenue / all) * facts.Owners * c.Spike;
                if (share <= 0) continue;
                List<FrontierLand.Rich> owners = Owners(c);
                foreach (FrontierLand.Rich o in owners)
                    arches.Add(Arch(c, new Vector3(o.u, o.v, FrontierLaw.Money(o.bn * 1e9)), 0.3f * share / owners.Count));
                Vector2 peak = Highest(new Vector2(c.u, c.v), 0.16f);
                arches.Add(Arch(c, new Vector3(peak.x, peak.y, GroundAt(peak)), owners.Count > 0 ? 0.7f * share : share));
            }

            return arches;
        }

        /// <summary>The richest whose fortune is said to come from a company.</summary>
        List<FrontierLand.Rich> Owners(Company c)
        {
            List<FrontierLand.Rich> owners = new List<FrontierLand.Rich>();
            foreach (string word in c.name.Split(' ', '(', ')', '.', ','))
            {
                if (word.Length < 4 || !char.IsUpper(word[0])) continue;
                foreach (FrontierLand.Rich r in land.Summit)
                    if (owners.Count < 2 && r.tile == tile && r.from != null && r.from.Contains(word) && !owners.Contains(r)) owners.Add(r);
            }

            return owners;
        }

        MoneyReach Arch(Company of, Vector3 to, float share)
        {
            const int n = 28;
            Vector3 from = Body(of);
            MoneyReach r = new MoneyReach { Tile = tile, Air = true, Of = of.id };
            for (int i = 0; i <= n; i++)
            {
                // a quarter of an ellipse: level out of the company, straight down on the ground
                float w = 0.5f * Mathf.PI * i / n, level = Mathf.Sin(w), down = 1 - Mathf.Cos(w);
                r.At.Add(new Vector3(Mathf.Lerp(from.x, to.x, level), Mathf.Lerp(from.y, to.y, level), Mathf.Lerp(from.z, to.z, down)));
                r.Flow.Add(new Vector2(share, 0));
            }

            return r;
        }

        // ---------------------------------------------------------------- grains

        /// <summary>Grains in rivers, more where they carry more and the way is long.</summary>
        void Scatter(List<MoneyRiver> into, float count, float px, float light)
        {
            float all = 0;
            foreach (MoneyRiver r in into) all += r.Carried;
            if (all <= 0) return;
            foreach (MoneyRiver r in into)
            {
                float own = count * r.Carried / all;
                r.Scatter(Of(r, Ground, Sky), own / Few, px, 0.0003f, light, true, dice);
                r.Scatter(Of(r, GroundFine, SkyFine), own * (Few - 1) / Few, px, 0.0003f, light, false, dice);
            }
        }

        /// <summary>
        /// Wages: rain that leaves the height of the companies all along the rivers in the air and falls straight down on people who
        /// live on what they earn, in gusts that cross the land. A drop has the colour of the work it is paid for.
        /// </summary>
        void Rain(float count)
        {
            List<MoneyRiver> air = rivers.FindAll(r => r.Reach.Air && r.Kind == MoneyKind.Desire);
            float all = 0;
            foreach (MoneyRiver r in air) all += r.Carried;
            if (all <= 0) return;
            for (int g = 0, tries = 0; g < count && tries < 12 * count; tries++)
            {
                float pick = dice.Next() * all;
                MoneyRiver from = air[0];
                foreach (MoneyRiver r in air)
                {
                    from = r;
                    pick -= r.Carried;
                    if (pick <= 0) break;
                }

                float x = from.Length * (from.Reach.Stem ? 0.3f + 0.7f * dice.Next() : dice.Next()), way = 6.2832f * dice.Next();
                float off = 0.03f - 0.13f * Mathf.Log(1 - 0.95f * dice.Next());
                Vector3 a = from.At(x);
                a.x += off * Mathf.Cos(way);
                a.y += off * Mathf.Sin(way);
                Vector2 f = land.Rank(tile, a);
                if (f.y <= 0.01f || f.x > Working) continue;
                Vector3 b = new Vector3(a.x + 0.02f, a.y, GroundAt(a));
                a.z -= 0.3f * dice.Next();
                float phase = Mathf.Repeat(1.1f * a.x + 0.8f * a.y + 0.4f * dice.Bell(), 1);
                (g % Few == 0 ? Sky : Falls).Grain(tile, a, b, new Vector2(0, 0.12f * (a.z - b.z)), phase, 8, 0.9f, 0.0002f, FrontierTiers.Light(WorkAt(b, f.x)), 0.35f + 0.6f * dice.Next(), true);
                if (off < 0.12f && g % 3 == 0) Drops.Add(Vector3.Lerp(b, a, 0.45f + 0.35f * dice.Next()));
                g++;
            }
        }

        /// <summary>Up to this rank people live on what they earn: wages fall on them.</summary>
        const float Working = 1.6f;

        /// <summary>
        /// What stays: flakes that settle where people stand and light the ground there, most of them high up, where money is left over. It is
        /// what lifts. A flake has the colour of the light it falls on, and only among those who own over a million is it gold.
        /// </summary>
        void Stay(float count)
        {
            int n = land.Size, grains = Mathf.CeilToInt(count);
            for (int g = 0, tries = 0; g < grains && tries < 60 * grains; tries++)
            {
                int i = (int)(dice.Next() * n), j = (int)(dice.Next() * n);
                Vector2 f = land.Field[(tile * n + j) * n + i];
                if (f.y <= 0 || dice.Next() > Saved(f.x)) continue;
                Vector2 at = Place(i, j);
                Vector3 b = new Vector3(at.x, at.y, GroundAt(at));
                bool few = g % Few == 0;
                bool gold = b.z >= FrontierLaw.HighGround;
                Flake(few ? Ground : Falls, few ? Sky : Lies, b + new Vector3(0, 0, 0.35f + 0.3f * dice.Next()), b, 7, gold ? 1.9f : 1.2f, 0.0004f, gold ? 0.004f : 0.002f, gold ? 1.7f : 0.8f, Kept(b, f.x));
                if (g++ % 3 == 0) Flakes.Add(b + new Vector3(0, 0, 0.2f));
            }
        }

        /// <summary>What the people at a place of the land live from.</summary>
        Tier WorkAt(Vector2 at, float rank)
        {
            Vector2 m = at * land.Grow(tile);
            return FrontierTiers.Of(FrontierTiers.Now.CallingOf(land, tile, m, rank, Mathf.FloorToInt(m.x / land.Side(tile)), Mathf.FloorToInt(m.y / land.Side(tile))));
        }

        Color Kept(Vector3 at, float rank) => at.z >= FrontierLaw.HighGround ? FrontierLaw.Capital : FrontierTiers.Light(WorkAt(at, rank));

        /// <summary>The part of all that stays which stays with the fifth of the people at a rank.</summary>
        float Saved(float rank) => facts.Savers[Mathf.Clamp((int)((1 - Mathf.Pow(10, -rank)) * 5), 0, 4)];

        /// <summary>
        /// It comes down as a flake does, fast above, and stays where it fell: a small light on the ground, which glows round it, until
        /// the next one comes.
        /// </summary>
        /// <param name="lies">The mesh of the light, one that is not lifted with the years: the GPU finds the ground for it.</param>
        /// <param name="glow">How far round it the ground glows, in world units.</param>
        void Flake(FrontierMoneyMesh fall, FrontierMoneyMesh lies, Vector3 from, Vector3 to, float seconds, float px, float world, float glow, float light, Color tint)
        {
            const float landed = 0.93f, onGround = -99;   // as Why/FrFlow has them: a grain goes out from there on; a height that means the ground's
            float phase = dice.Next(), lying = phase + 1 - landed;
            Vector3 there = new Vector3(to.x, to.y, onGround);
            fall.Grain(tile, from, to + new Vector3(0, 0, 0.02f), new Vector2(0, -0.25f * (from.z - to.z)), phase, seconds, px, world, tint, light);
            lies.Grain(tile, there, there, Vector2.zero, lying, seconds, 1.1f * px, 1.5f * world, tint, 1.5f * light);
            lies.Grain(tile, there, there, Vector2.zero, lying, seconds, 1.6f * px, glow, tint, 0.2f * light);
        }

        // ---------------------------------------------------------------- from near

        /// <summary>The most coins round the eye.</summary>
        const int Coins = 2600;

        /// <summary>Coins in a stretch of river as long as it is far from the eye: so many in the thinnest, and more by its width.</summary>
        const float InThin = 22, ByWidth = 9000;

        /// <summary>From this distance on the rills between the people show, and the most cells of the ground to each side that have them.</summary>
        const float RillsFrom = 0.24f;

        const int Cells = 22;

        /// <summary>Between these distances what falls on the whole land gives way to what falls round the eye.</summary>
        public const float FallsFrom = 0.9f, FallsTo = 0.5f;

        struct Stretch
        {
            public MoneyRiver River;
            public float X, Long, Slim, Half, Until;
        }

        struct Rill
        {
            public Vector3 A, B;
            public Vector2 Bow;
            public float Until;

            /// <summary>It springs there, or runs along what it has joined and goes out: no coins on it, and no name beside it.</summary>
            public bool Ends;

            public Vector3 At(float k)
            {
                Vector2 d = B - A, side = new Vector2(-d.y, d.x).normalized * Bow.x;
                return Vector3.Lerp(A, B, k) + 4 * k * (1 - k) * new Vector3(side.x, side.y, Bow.y);
            }

            /// <summary>Toward something wanted; and what it pays for.</summary>
            public bool Wish;

            public Tier Buys;
        }

        readonly List<Stretch> stretches = new List<Stretch>(256);
        readonly List<Rill> rills = new List<Rill>(512);
        readonly bool[] fed = new bool[(2 * Cells + 1) * (2 * Cells + 1)], seen = new bool[(2 * Cells + 1) * (2 * Cells + 1)];
        readonly Vector3[] bent = new Vector3[(2 * Cells + 1) * (2 * Cells + 1)];
        readonly Dictionary<int, Vector3>[] places = { new Dictionary<int, Vector3>(512), new Dictionary<int, Vector3>(512) };   // where the rivers run over their cells
        readonly List<Vector3> course = new List<Vector3>(128);
        readonly List<float> flows = new List<float>(128);
        readonly List<int> cells = new List<int>(128);
        readonly MoneyRiver.Scratch scratch = new MoneyRiver.Scratch();

        /// <summary>
        /// The whole tile as seen from near. Its rivers glow in the distance; toward the eye they part into strands and single coins
        /// that drift by at a walk, and from between the people the rills come that feed them. Worker thread, one call at a time;
        /// allocates nothing once the lists have grown.
        /// </summary>
        public void FromNear(FrontierMoneyMesh mesh, MoneyEye eye)
        {
            dice.Seed((uint)tile + 101);
            foreach (Dictionary<int, Vector3> p in places) p.Clear();
            foreach (MoneyRiver r in rivers)
            {
                r.Settle(land, eye);
                r.DrawNear(mesh, dice, eye, scratch);
                if (!r.Reach.Air) r.Tell(places[(int)r.Kind]);
            }

            foreach (MoneyRiver r in gold) r.DrawNear(mesh, dice, eye, scratch);

            stretches.Clear();
            rills.Clear();
            float all = 0, reach = 2.2f * eye.Distance;
            foreach (MoneyRiver r in rivers) all = Near(r, eye, reach, all);
            foreach (MoneyRiver r in gold) all = Near(r, eye, reach, all);
            float inRivers = all, great = 0;
            if (eye.Distance < RillsFrom)
            {
                foreach (MoneyWays w in ways) great = Mathf.Max(great, Greatest(w, eye));
                for (int side = 0; side < 2; side++) all = Rills(mesh, eye, ways[side], side == 0 ? MoneyKind.Desire : MoneyKind.Fear, great, all);
            }

            if (all <= 0) return;
            float px = 0.7f, world = 0.0011f * eye.Distance;
            for (int g = 0; g < Mathf.Min(all, Coins) / facts.Cut; g++)
            {
                float pick = dice.Next() * all;
                if (pick < inRivers)
                {
                    Stretch s = stretches[First(stretches.Count, pick, false)];
                    s.River.Coin(mesh, s.X - dice.Next() * s.Long, eye, px, world, dice, s.Slim);
                }
                else Drift(mesh, rills[First(rills.Count, pick, true)], eye.Walk, px, world);
            }

            FallsNear(mesh, eye);
        }

        /// <summary>The first of the stretches (or rills) up to which so much money is on its way.</summary>
        int First(int count, float money, bool rill)
        {
            int lo = 0, hi = count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if ((rill ? rills[mid].Until : stretches[mid].Until) < money) lo = mid + 1;
                else hi = mid;
            }

            return lo;
        }

        /// <summary>The stretches of a river within reach, and how many coins they take.</summary>
        float Near(MoneyRiver r, MoneyEye eye, float reach, float all)
        {
            if (eye.Waits(r.Reach)) return all;
            for (int i = 1; i < r.Places; i++)
            {
                Vector3 at = r.Place(i, out float x, out float length, out float width);
                float off = eye.Off(at), away = eye.OffEye(at), slim = eye.Slim(away);
                off -= width * slim;
                if (off > reach) continue;
                all += length / away * (InThin + ByWidth * width * slim / away) * (1 - Mathf.Max(0, off) / reach) * eye.Clear(away);
                stretches.Add(new Stretch { River = r, X = x, Long = length, Slim = slim, Half = width * slim, Until = all });
            }

            return all;
        }

        /// <summary>
        /// Names both rivers of what was last made <see cref="FromNear"/>, where they pass before the eye: on a large one, with room
        /// beside it and no hill between. A name stays where it is unless another place is much better. Worker thread, never beside
        /// <see cref="FromNear"/>.
        /// </summary>
        /// <param name="signs">The two names as they stood; receives where they stand now: toward desire, away from fear.</param>
        /// <param name="alike">How much the view is still the one they were found in, 0 to 1.</param>
        public void Name(MoneyEye eye, MoneyRoom room, MoneySign[] signs, float alike)
        {
            const float Margin = 9;   // so many pixels between a name and the ground, looked for in so many places along it
            const int Across = 11;
            const float Clearly = 12;   // so many pixels nearer to its own river than to the other
            float better = 0.25f * alike;
            Vector3 Unit(Vector3 p) => new Vector3(p.x, p.z * eye.Step, p.y);
            room.Look(Unit(eye.From), Unit(eye.At));
            foreach (Stretch s in stretches)
                for (int i = 0, n = Pieces(s.Long, eye, s.River.At(s.X)); i < n; i++)
                {
                    Vector3 at = s.River.At(s.X - s.Long * i / n);
                    room.Mark(Unit(at), 2 * s.Half, 0.03f);   // its glow, on which a name can be read, and its core
                    room.Mark(Unit(at), s.Half + 0.007f * eye.OffEye(at), 1);
                }

            foreach (Rill r in rills)
                for (int i = 0, n = Pieces(Vector2.Distance(r.A, r.B), eye, r.A); i < n; i++) room.Mark(Unit(r.At((float)i / n)), 0.008f * eye.OffEye(r.A), 0.8f);
            for (int kind = 0; kind < signs.Length; kind++)
            {
                MoneySign best = default, old = signs[kind];
                float least = 1.8f;
                Others(eye, room, kind);

                void Try(MoneySign s, Vector2 px, float wide, float dislike)
                {
                    Rect r = MoneyRoom.Beside(px, s.Side, s.Off, s.Up, 14, s.Stem ? 21 : 0);
                    if (r.xMin < 190 || r.xMax > 1520 || r.yMin < 140 || r.yMax > 920) return;
                    s.Behind = room.Full(r);
                    float cost = dislike + MoneyRoom.Spoilt(s.Behind);
                    if (cost >= least || !Bare(eye, s.At)) return;
                    if (Nearest(r, wide) < Apart(r, px) - wide + Clearly) cost += 0.5f;
                    if (cost >= least) return;
                    float ground = 0;
                    for (int i = 0; i < 2 * Across && cost + 0.5f * ground < least; i++) ground = Mathf.Max(ground, Behind(eye, room.Through(new Vector2(Mathf.Lerp(r.xMin - Margin, r.xMax + Margin, i / 2 / (Across - 1f)), i % 2 == 0 ? r.yMin : r.yMax + Margin))));
                    cost += 0.5f * ground;
                    if (cost >= least) return;
                    s.Behind = Mathf.Max(s.Behind, ground);
                    least = cost;
                    best = s;
                }

                void Offer(Vector3 at, float half, bool stem)
                {
                    if (!room.See(Unit(at), out Vector2 px, out float away) || away < 0.55f * eye.Distance || away > 3.5f * eye.Distance) return;
                    float wide = MoneyRoom.Pixels(half, away), off = 20 + 1.5f * wide, side = Mathf.Abs(px.x - 960) / 960 + Mathf.Abs(px.y - 480) / 640;
                    float dislike = 0.3f * side - 0.8f * Mathf.Sqrt(Mathf.Min(1, half / away / 0.03f)) - (stem ? 0.2f : 0);
                    if (old.Shows && eye.Long(at - old.At) < 0.02f * eye.Distance && room.See(Unit(old.At), out Vector2 there, out _)) Try(old, there, wide, dislike - better);
                    for (int place = 0; place < 4; place++)
                    {
                        // to its right, its left, over it, under it
                        int beside = place == 0 ? 1 : place == 1 ? -1 : 0;
                        Try(new MoneySign { Shows = true, At = at, Side = beside, Off = off, Up = place == 2 ? off + 8 : place == 3 ? -off - 8 : 0, Stem = stem }, px, wide, dislike + (place < 2 ? 0 : 0.05f));
                    }
                }

                foreach (Stretch s in stretches)
                    for (int i = 0, n = (int)s.River.Kind == kind ? Pieces(s.Long, eye, s.River.At(s.X)) : 0; i < n; i++)
                        Offer(s.River.At(s.X - s.Long * i / n), s.Half, s.River.Reach.Air && s.River.Reach.Stem);
                foreach (Rill r in rills)
                    for (int i = 0, n = r.Wish == (kind == 0) && !r.Ends ? Pieces(Vector2.Distance(r.A, r.B), eye, r.A) : 0; i < n; i++)
                    {
                        Vector3 at = r.At((float)i / n);
                        if (Fade(eye, at) > 0.6f) Offer(at, 0.002f * eye.OffEye(r.A), false);
                    }

                signs[kind] = best;
                if (best.Shows && room.See(Unit(best.At), out Vector2 to, out _)) room.Take(MoneyRoom.Beside(to, best.Side, best.Off, best.Up, 14, best.Stem ? 21 : 0));
            }
        }

        readonly List<Vector3> others = new List<Vector3>(1024);   // where on the screen the other of the two rivers passes, and half its width

        /// <summary>Remembers where the other of the two rivers passes.</summary>
        void Others(MoneyEye eye, MoneyRoom room, int kind)
        {
            const int fine = 3;   // times as close as names are offered
            others.Clear();
            void Pass(Vector3 at, float half)
            {
                if (room.See(new Vector3(at.x, at.z * eye.Step, at.y), out Vector2 px, out float away)) others.Add(new Vector3(px.x, px.y, MoneyRoom.Pixels(half, away)));
            }

            foreach (Stretch s in stretches)
                for (int i = 0, n = (int)s.River.Kind == 1 - kind ? fine * Pieces(s.Long, eye, s.River.At(s.X)) : 0; i < n; i++) Pass(s.River.At(s.X - s.Long * i / n), s.Half);
            foreach (Rill r in rills)
                for (int i = 0, n = r.Wish == (kind == 1) && !r.Ends ? fine * Pieces(Vector2.Distance(r.A, r.B), eye, r.A) : 0; i < n; i++) Pass(r.At((float)i / n), 0.002f * eye.OffEye(r.A));
        }

        /// <summary>
        /// How many pixels lie between a name and the edge of the other river, where that is not much smaller than the named one: a
        /// name that stands nearer to it would name the wrong one.
        /// </summary>
        float Nearest(Rect r, float wide)
        {
            float least = float.MaxValue;
            foreach (Vector3 o in others)
                if (o.z > 0.5f * wide) least = Mathf.Min(least, Apart(r, o) - o.z);
            return least;
        }

        static float Apart(Rect r, Vector2 px) => new Vector2(Mathf.Max(0, Mathf.Max(r.xMin - px.x, px.x - r.xMax)), Mathf.Max(0, Mathf.Max(r.yMin - px.y, px.y - r.yMax))).magnitude;

        /// <summary>In how many pieces a stretch is looked at, a few letters each.</summary>
        static int Pieces(float length, MoneyEye eye, Vector3 at) => Mathf.Clamp(Mathf.CeilToInt(length / (0.03f * eye.OffEye(at))), 1, 16);

        /// <summary>Whether no hill stands between the eye and a place.</summary>
        bool Bare(MoneyEye eye, Vector3 at) => Meets(eye, at - eye.From, 0.25f, 0.99f) <= 0;

        /// <summary>How bright the ground is that the eye meets in a direction: 0 for sky and sea.</summary>
        float Behind(MoneyEye eye, Vector3 way)
        {
            float ground = Meets(eye, new Vector3(way.x, way.z, way.y / eye.Step), 0.3f * eye.Distance, 5 * eye.Distance);
            return ground > 0 ? MoneyRoom.Ground(ground) : 0;
        }

        /// <summary>How high the first ground is on a straight way from the eye, 0 where there is none; it misses no peak wider than a letter.</summary>
        float Meets(MoneyEye eye, Vector3 way, float from, float to)
        {
            float top = land.Steps(land.Tiles[tile].Zone, FrontierLaw.GroundEnd);
            for (float k = from; k < to; k *= 1.01f)
            {
                Vector3 p = eye.From + k * way;
                if (p.z < 0) return 0;
                if (p.z > top) continue;
                float ground = GroundAt((Vector2)p * land.Grow(tile));
                if (ground > p.z) return ground;
            }

            return 0;
        }

        /// <summary>What the greatest rill before the eye carries: the others are drawn by it, so that there is a stream to follow everywhere.</summary>
        static float Greatest(MoneyWays way, MoneyEye eye)
        {
            int n = way.N, r = Mathf.CeilToInt(0.6f * eye.Distance / way.Cell);
            int cx = Mathf.FloorToInt((eye.At.x + way.Half) / way.Cell), cy = Mathf.FloorToInt((eye.At.y + way.Half) / way.Cell);
            float most = 0;
            for (int j = -r; j <= r; j++)
                for (int i = -r; i <= r; i++)
                {
                    int k = Cell(cx + i, cy + j, n);
                    if (k >= 0) most = Mathf.Max(most, way.Flow(k));
                }

            return Mathf.Min(most, Least);
        }

        /// <summary>The rills between the people round the eye, down to what a few blocks spend.</summary>
        float Rills(FrontierMoneyMesh mesh, MoneyEye eye, MoneyWays way, MoneyKind kind, float great, float all)
        {
            int n = way.N, r = Mathf.Clamp(Mathf.CeilToInt(1.8f * eye.Distance / way.Cell), 3, Cells), w = 2 * r + 1;
            int cx = Mathf.FloorToInt((eye.At.x + way.Half) / way.Cell), cy = Mathf.FloorToInt((eye.At.y + way.Half) / way.Cell);
            float least = way.Each * 4 * Mathf.Max(1, Mathf.Pow(r / 7f, 1.75f));
            System.Array.Clear(fed, 0, w * w);
            System.Array.Clear(seen, 0, w * w);
            for (int j = 0; j < w; j++)
                for (int i = 0; i < w; i++)
                {
                    int k = Cell(cx - r + i, cy - r + j, n), next = k < 0 ? -1 : way.Next(k);
                    if (next < 0 || way.Flow(k) < least) continue;
                    int x = next % n - cx + r, y = next / n - cy + r;
                    if (x >= 0 && y >= 0 && x < w && y < w) fed[y * w + x] = true;
                }

            for (int j = 0; j < w; j++)
                for (int i = 0; i < w; i++)
                {
                    int k = Cell(cx - r + i, cy - r + j, n);
                    if (k >= 0 && !fed[j * w + i] && way.Flow(k) >= least) all = Follow(mesh, eye, way, kind, great, k, cx - r, cy - r, w, all);
                }

            return all;
        }

        static int Cell(int x, int y, int n) => x < 0 || y < 0 || x >= n || y >= n ? -1 : y * n + x;

        /// <summary>
        /// One rill from where it springs to where it joins another or a river, or leaves the view. It leaves the ground, passes
        /// over it in a smooth line, and its last cells run along what it joins and go out there: two become one without a corner.
        /// </summary>
        float Follow(FrontierMoneyMesh mesh, MoneyEye eye, MoneyWays way, MoneyKind kind, float great, int k, int x0, int y0, int w, float all)
        {
            const int most = 12, passes = 5, together = 5;
            int n = way.N, own = 0, first = k;
            Dictionary<int, Vector3> river = places[(int)kind];
            cells.Clear();
            course.Clear();
            flows.Clear();
            for (int beyond = 0; k >= 0 && beyond < together; k = way.Next(k))
            {
                int x = k % n - x0, y = k / n - y0, c = x >= 0 && y >= 0 && x < w && y < w ? y * w + x : -1;
                bool joined = beyond > 0 || c < 0 || seen[c] || way.Flow(k) > Least;
                if (!river.TryGetValue(k, out Vector3 there))
                {
                    Vector2 at = way.Place(k);
                    there = c >= 0 && seen[c] ? bent[c] : new Vector3(at.x, at.y, Over(at, way.Cell) + eye.Float * Mathf.Min(1, 0.12f * own));
                }

                cells.Add(joined ? -1 : c);
                course.Add(there);
                if (joined)
                {
                    beyond++;
                    flows.Add(flows.Count > 0 ? flows[flows.Count - 1] : way.Flow(k));
                    continue;
                }

                flows.Add(way.Flow(k));
                seen[c] = true;
                own++;
            }

            int m = course.Count;
            if (own < 3)
            {
                // too short to be drawn: nothing may join it
                foreach (int c in cells)
                    if (c >= 0) seen[c] = false;
                return all;
            }

            for (int pass = 0; pass < passes; pass++)
            {
                Vector3 before = course[0];
                for (int i = 1; i < m - 1; i++)
                {
                    Vector3 now = course[i], bent = 0.25f * before + 0.5f * now + 0.25f * course[i + 1];
                    bent.z = Mathf.Max(bent.z, now.z - 0.12f * eye.Float);
                    course[i] = bent;
                    before = now;
                }
            }

            // cells are coarse from near: over a few of them it winds
            for (int i = 0; i < own; i++)
            {
                uint seed = (uint)(tile + 40 * (int)kind);
                Vector3 c = course[i];
                float wind = 0.5f * way.Cell * Mathf.Min(1, 0.5f * (own - i)), length = 2.6f * way.Cell;
                course[i] = c + new Vector3(wind * FrontierMoneyRivers.Wave(c.x, c.y, length, seed), wind * FrontierMoneyRivers.Wave(c.x, c.y, length, seed + 20), 0);
            }

            // what is wanted leaves the ground in arcs of its own, what is feared for stays on it
            for (int i = 0; i < own && kind == MoneyKind.Desire; i++)
            {
                float leap = Mathf.Sin(3.1416f * Mathf.Repeat(i * way.Cell / (0.35f * eye.Distance), 1)), ends = Mathf.Min(1, 0.4f * Mathf.Min(i, own - 1 - i));
                course[i] += new Vector3(0, 0, 0.045f * eye.Distance / eye.Step * leap * ends);
            }

            // a few blocks pay for one thing at a time: a rill has one colour
            Tier buys = MoneyRiver.What(kind == MoneyKind.Desire ? facts.Wants : facts.Needs, FrontierLand.Hash(first % n, first / n, (uint)(tile + 40 * (int)kind + 7)));
            FrontierMoneyMesh.Place[] line = MoneyRiver.Line(most * m + 1);
            Color tint = FrontierTiers.Light(buys);
            float even = MoneyRiver.Even(kind) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(RillsFrom, 0.6f * RillsFrom, eye.Distance));
            int count = 0;
            for (int i = 0; i < m; i++)
            {
                if (cells[i] >= 0) bent[cells[i]] = course[i];
                Vector3 p = course[Mathf.Max(i - 1, 0)], q = course[i], t = course[Mathf.Min(i + 1, m - 1)], u = course[Mathf.Min(i + 2, m - 1)];
                float away = eye.OffEye(q), fade = Fade(eye, q) * eye.Clear(away) * eye.Shows(q, t - p), next = Fade(eye, t) * eye.Clear(eye.OffEye(t)) * eye.Shows(t, u - q);
                int pieces = fade + next > 0 ? Mathf.Clamp(Mathf.CeilToInt(eye.Long(t - q) / (0.03f * away)), 1, most) : 1;
                for (int s = 0; s < (i < m - 1 ? pieces : 1); s++)
                {
                    float k1 = (float)s / pieces, ends = Mathf.Clamp01((i + k1) / 3) * Mathf.Clamp01((m - 1 - i - k1) / (m - own));
                    line[count++] = new FrontierMoneyMesh.Place { At = Bend(p, q, t, u, k1), Half = eye.Rill(away, flows[i] / great), Tint = tint, Light = even * Mathf.Lerp(fade, next, k1) * ends };
                }

                if (i < m - 1) all = Add(q, t, Bend(p, q, t, u, 0.5f), i < own ? Mathf.Min(1, 0.4f * i) : 0, flows[i] / great, kind, buys, all, eye);
            }

            mesh.Ribbon(tile, Body(line, count, 1, 0.45f), count, 0);
            mesh.Ribbon(tile, Body(line, count, 6, 0.24f), count, 0);
            return all;
        }

        /// <summary>The same line so many times as wide and as bright.</summary>
        static FrontierMoneyMesh.Place[] Body(FrontierMoneyMesh.Place[] line, int count, float wide, float light)
        {
            for (int i = 0; i < count; i++)
            {
                line[i].Half *= wide;
                line[i].Light *= light;
            }

            return line;
        }

        /// <summary>The highest ground in a cell, as it is now.</summary>
        float Over(Vector2 at, float cell)
        {
            float grow = land.Grow(tile), high = Mathf.Max(0, GroundAt(at * grow));
            for (int i = 0; i < 4; i++) high = Mathf.Max(high, GroundAt((at + 0.35f * cell * new Vector2((i & 1) * 2 - 1, (i & 2) - 1)) * grow));
            return high;
        }

        /// <summary>How bright a rill still is: they go out far from what is looked at.</summary>
        static float Fade(MoneyEye eye, Vector2 at) => Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.7f, 1.5f, Vector2.Distance(at, eye.At) / eye.Distance));

        /// <param name="many">How thick its coins are against the usual; 0 at its ends.</param>
        /// <param name="part">What it carries against the greatest rill in view.</param>
        float Add(Vector3 a, Vector3 b, Vector3 middle, float many, float part, MoneyKind kind, Tier buys, float all, MoneyEye eye)
        {
            float away = eye.OffEye(b);
            Vector3 d = b - a, bend = middle - 0.5f * (a + b);
            all += many * Vector2.Distance(a, b) / away * (InThin + ByWidth * eye.Rill(1, part)) * Fade(eye, b) * eye.Clear(away);
            rills.Add(new Rill { A = a, B = b, Bow = new Vector2((bend.y * d.x - bend.x * d.y) / Mathf.Max(1e-6f, ((Vector2)d).magnitude), bend.z), Until = all, Ends = many <= 0, Wish = kind == MoneyKind.Desire, Buys = buys });
            return all;
        }

        static Vector3 Bend(Vector3 p, Vector3 q, Vector3 r, Vector3 s, float k) =>
            0.5f * (2 * q + (r - p) * k + (2 * p - 5 * q + 4 * r - s) * (k * k) + (3 * q - p - 3 * r + s) * (k * k * k));

        /// <summary>A coin that drifts along a piece of a rill.</summary>
        void Drift(FrontierMoneyMesh mesh, Rill r, float pace, float px, float world)
        {
            Vector3 d = r.B - r.A, across = new Vector3(-d.y, d.x, 0).normalized * (2 * world * dice.Bell());
            float bright = MoneyRiver.Bright(dice);
            if (r.Wish) pace *= 1.6f;
            else pace *= 0.7f;
            mesh.Grain(tile, r.A + across - 0.06f * d, r.B + across + 0.06f * d, 1.12f * r.Bow, dice.Next(), 1.12f * ((Vector2)d).magnitude / pace, px * (0.75f + 0.5f * bright), world * (0.75f + 0.4f * bright),
                FrontierTiers.Light(r.Buys), bright, r.Wish);
        }

        /// <summary>Round the eye wages fall on the working ground, and flakes settle with those who have something left over.</summary>
        void FallsNear(FrontierMoneyMesh mesh, MoneyEye eye)
        {
            if (eye.Distance >= FallsFrom) return;
            float d = eye.Distance, light = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FallsFrom, FallsTo, d)), high = Mathf.Min(1.1f * d / eye.Step, 5), rich = Mathf.Sqrt(facts.Rich);
            for (int g = (int)(900 * rich + 60) / facts.Cut; g > 0; g--)
                if (Near(eye, out Vector3 b, out float rank) && rank < Working)
                    mesh.Grain(tile, b + new Vector3(0, 0, high * (0.4f + 0.6f * dice.Next())), b, Vector2.zero, dice.Next(), 9, 0.7f, 0.0009f * d, FrontierTiers.Light(WorkAt(b, rank)), light * (0.45f + 0.5f * dice.Next()), true);
            // the mountains stand up as the land draws away, and so much more of it shows on as much of the screen
            for (int g = (int)(Mathf.Lerp(420, 1500, Mathf.InverseLerp(0.15f, FallsTo, d)) * rich + 20) / facts.Cut; g > 0; g--)
                if (Near(eye, out Vector3 b, out float rank) && dice.Next() < Saved(rank))
                    Flake(mesh, mesh, b + new Vector3(0, 0, high * (0.1f + 0.15f * dice.Next())), b, 9, 0.8f, 0.0013f * d, 0.005f * d, 1.4f * light, Kept(b, rank));
        }

        /// <summary>A place on the land round the eye, not right before it, and the rank of the people there.</summary>
        bool Near(MoneyEye eye, out Vector3 place, out float rank)
        {
            float wide = Mathf.Min(1.8f * eye.Distance, 1.2f * half);
            Vector2 at = (Vector2)eye.At + wide * new Vector2(2 * dice.Next() - 1, 2 * dice.Next() - 1), f = land.Rank(tile, at * land.Grow(tile));
            rank = f.x;
            place = f.y > 0 ? new Vector3(at.x, at.y, GroundAt(at * land.Grow(tile))) : Vector3.zero;
            return f.y > 0 && eye.Clear(eye.OffEye(place)) > 0.8f;
        }
    }

    /// <summary>Where a viewer is who has come close to a land, and what they look at.</summary>
    public sealed class MoneyEye
    {
        /// <summary>u, v (2025 size) and steps: the place looked at, and the camera.</summary>
        public Vector3 At, From;

        /// <summary>How high a step is there, and how far the camera is from what it looks at.</summary>
        public float Step, Distance;

        /// <summary>The company looked into, null if none.</summary>
        public string Into;

        /// <summary>
        /// Whether a river waits while one looks into a company: the gold of others does. It would rise behind the body, as if out
        /// of it, and many a company keeps nothing beyond the ordinary.
        /// </summary>
        public bool Waits(MoneyReach river) => Into != null && river.Of != null && river.Of != Into;

        /// <summary>From this far away on rivers have their own width; nearer they narrow by this power.</summary>
        const float Own = 1.8f, Narrows = 0.75f;

        /// <summary>How far a place is from the one looked at, and from the camera.</summary>
        public float Off(Vector3 at) => Long(at - At);

        public float OffEye(Vector3 at) => Long(at - From);

        public float Long(Vector3 d)
        {
            d.z *= Step;
            return d.magnitude;
        }

        /// <summary>
        /// By how much rivers so far away are drawn narrower than they are: all alike, so a greater one stays the greater, and a
        /// great one fills a tenth of the view at most.
        /// </summary>
        public float Slim(float away) => Mathf.Min(1, Mathf.Pow(away / Own, Narrows));

        /// <summary>Nothing passes right before the eye.</summary>
        public float Clear(float away) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 0.7f, away / Distance));

        /// <summary>
        /// How bright a river is where it runs in a direction: full where it crosses the view; faint where it runs straight along the
        /// line of sight, which makes a corner of its gentlest bend.
        /// </summary>
        public float Shows(Vector3 at, Vector3 along)
        {
            Vector3 way = at - From;
            way.z *= Step;
            along.z *= Step;
            return Mathf.SmoothStep(0.06f, 1, Mathf.InverseLerp(0.1f, 0.4f, Vector3.Cross(way, along).magnitude / Mathf.Max(1e-9f, way.magnitude * along.magnitude)));
        }

        /// <summary>Half the width of a fine line so far away.</summary>
        public float Line(float away) => 0.0009f * away;

        /// <summary>Half the width of a rill's line, by what it carries against the greatest one in view.</summary>
        public float Rill(float away, float part) => Line(away) * (0.8f + 1.2f * Mathf.Sqrt(Mathf.Min(1, part)));

        /// <summary>How many steps above the ground streams pass: high enough to be seen beside the eye, whatever its distance.</summary>
        public float Float => Mathf.Min(0.17f * Distance, 0.022f) / Step;

        /// <summary>How fast money passes, in world units a second: at a walk, however near; and how far a coin goes before another takes its place.</summary>
        public float Walk => 0.055f * Distance;

        public float Hop => Mathf.Min(0.5f * Distance, 0.14f);
    }
}
