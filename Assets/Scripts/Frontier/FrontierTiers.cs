using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>The clock's three tiers: what a thing is made of. Goods on their way, what lies open and the cards wear them; the map's lights do not.</summary>
    public enum Tier
    {
        Matter, Life, Mind
    }

    /// <summary>What people live from, in the order of what they own: the soil, things, the care of others, what they know.</summary>
    public enum Calling
    {
        Farming, Making, Caring, Knowing
    }

    /// <summary>
    /// The one place that knows which tier a thing on the map has: every kind of work, of goods, of what a dollar buys and every
    /// company, as judged by AI, and the measured shares of the people of each land in each work by year
    /// (Tools/frontier/build_tiers.py). And who does what: the people of a land stand in an order of work, mostly by what they own,
    /// the rest by a chance that neighbours share, and are parted at the measured shares.
    /// </summary>
    public sealed class FrontierTiers
    {
        public const string Path = "Data/frontier/tiers";

        public sealed class WorkFacts
        {
            public string id, name, from;
            public int tier, group;
        }

        public sealed class ZoneShares
        {
            public string id, basis;
            public float[][] shares;
            public float[] fine;
        }

        /// <summary>Of a company whose profit is mostly not from its work: what that keeps of a dollar sold (null: not known here), and what to say of the rest.</summary>
        public sealed class Kept
        {
            public double? work;
            public string says;
        }

        sealed class TierFile
        {
            public int[] years;
            public List<WorkFacts> work;
            public List<ZoneShares> zones;
            public Dictionary<string, float[]> goods, companies;
            public Dictionary<string, Kept> keeps;
            public Dictionary<string, int> buys, state, arms;
            public float[][] ways;
            public float[][][] motives;
        }

        /// <summary>The table, from the ground layer's Prepare on.</summary>
        public static FrontierTiers Now { get; private set; }

        // ---------------------------------------------------------------- colours

        /// <summary>A tier's colour, for words, marks and bars.</summary>
        public static Color Color(Tier t) => t == Tier.Matter ? GraphStyle.Matter : t == Tier.Life ? GraphStyle.Life : GraphStyle.Humans;

        /// <summary>The same as light, for a mesh or a shader: green held back until none outshines the others (FrTierLight in WhyFrontier.hlsl).</summary>
        public static Color Light(Tier t)
        {
            Color c = Color(t);
            return t == Tier.Life ? new Color(0.78f * c.r, 0.78f * c.g, 0.78f * c.b) : c;
        }

        /// <summary>A tier's colour in small type: a step paler, or red and blue sink into the night.</summary>
        public static Color Word(Tier t) => t == Tier.Matter ? new Color(1f, 0.42f, 0.36f) : t == Tier.Life ? new Color(0.44f, 0.92f, 0.50f) : new Color(0.52f, 0.70f, 1f);

        public static Tier Of(Calling c) => c == Calling.Making ? Tier.Matter : c == Calling.Knowing ? Tier.Mind : Tier.Life;

        /// <summary>The largest of three shares; when it is a near thing the higher tier (as ChainNet.Tier).</summary>
        public static Tier Most(float matter, float life, float mind)
        {
            float most = Mathf.Max(matter, Mathf.Max(life, mind)) - 0.1f;
            return mind >= most ? Tier.Mind : life >= most ? Tier.Life : Tier.Matter;
        }

        // ---------------------------------------------------------------- the order of work

        /// <summary>How much of someone's place in the order of work is what they own; the rest is chance.</summary>
        const float Pull = 0.55f;

        /// <summary>The chance neighbours share: waves over the land, the longest first; how much of it is a person's own.</summary>
        const float WaveLength = 0.34f, WaveRatio = 0.34f, WaveFade = 0.45f, NoiseSpread = 0.2262f, Own = 0.2f;

        const int Waves = 8;

        /// <summary>The people who are asked in each land to find where the shares part them.</summary>
        static int Asked => SystemInfo.deviceType == DeviceType.Handheld ? 2000 : 5000;

        TierFile file;
        ZoneShares[] byZone;
        float[][] sorted;      // zone, the scores of those asked in order

        public IReadOnlyList<WorkFacts> Kinds => file.work;

        public static FrontierTiers Load(string json, FrontierLand land)
        {
            FrontierTiers t = new FrontierTiers { file = JsonConvert.DeserializeObject<TierFile>(json) };
            Dictionary<string, ZoneShares> shares = t.file.zones.ToDictionary(z => z.id);
            t.byZone = land.Zones.Select(z => shares[z.id]).ToArray();
            t.sorted = new float[land.Zones.Count][];
            int asked = Asked;
            Parallel.For(0, land.Zones.Count, z => t.sorted[z] = Ask(land, z, asked));
            Now = t;
            return t;
        }

        /// <summary>The normal quantile of a rank (Abramowitz and Stegun 26.2.23), as FrNormal in WhyFrontier.hlsl.</summary>
        static float Quantile(float rank)
        {
            float above = Mathf.Pow(10, -rank), p = Mathf.Clamp(Mathf.Min(above, 1 - above), 1e-7f, 0.5f), w = Mathf.Sqrt(-2 * Mathf.Log(p));
            float z = w - (2.515517f + w * (0.802853f + w * 0.010328f)) / (1 + w * (1.432788f + w * (0.189269f + w * 0.001308f)));
            return above < 0.5f ? z : -z;
        }

        static float Noise(Vector2 p, uint seed)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
            float fx = p.x - x, fy = p.y - y;
            fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10);
            fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            float a = Mathf.Lerp(FrontierLand.Hash(x, y, seed), FrontierLand.Hash(x + 1, y, seed), fx);
            float b = Mathf.Lerp(FrontierLand.Hash(x, y + 1, seed), FrontierLand.Hash(x + 1, y + 1, seed), fx);
            return Mathf.Lerp(a, b, fy) - 0.5f;
        }

        static float OwnChance(int x, int y) => (FrontierLand.Hash(x, y, 13u) - 0.5f) * 3.4641f;

        /// <summary>
        /// Where the person on a patch stands in the land's order of work.
        /// </summary>
        /// <param name="m">The place from the tile's centre as if everyone had the same room (<see cref="FrontierLand.Even"/>).</param>
        static float Score(int tile, Vector2 m, float rank, int x, int y)
        {
            float sum = 0, all = 0, l = WaveLength, a = 1;
            for (int o = 0; o < Waves; o++, l *= WaveRatio, a *= WaveFade)
            {
                sum += a * Noise(m / l, (uint)(701 + 16 * tile + o));
                all += a * a;
            }

            float n = (sum / NoiseSpread + Own * OwnChance(x, y)) / Mathf.Sqrt(all + Own * Own);
            return Pull * Quantile(rank) + Mathf.Sqrt(1 - Pull * Pull) * n;
        }

        /// <summary>The scores of people spread evenly over a land, in order.</summary>
        static float[] Ask(FrontierLand land, int zone, int count)
        {
            float[] found = new float[count];
            List<int> tiles = land.Zones[zone].Tiles;
            double people = 0, before = 0;
            foreach (int i in tiles) people += land.Tiles[i].people;
            int k = 0;
            foreach (int i in tiles)
            {
                before += land.Tiles[i].people;
                int to = i == tiles[tiles.Count - 1] ? count : (int)Math.Round(count * before / people);
                float half = land.Tiles[i].half;
                for (int n = 1; k < to; n++)
                {
                    // each as far from all before as can be: so many asked tell the shares to half a point, as many by chance to a whole one
                    Vector2 m = new Vector2((float)(n * 0.7548776662466927 % 1), (float)(n * 0.5698402909980532 % 1)) * (2 * half) - new Vector2(half, half);
                    Vector2 r = land.Rank(i, m);
                    if (r.y <= 0) continue;
                    m = land.Even(i, m);
                    found[k++] = Score(i, m, r.x, Mathf.FloorToInt(m.x / land.PersonSide), Mathf.FloorToInt(m.y / land.PersonSide));
                }
            }

            Array.Sort(found);
            return found;
        }

        /// <summary>The scores that part a land's people into the four callings, for a year.</summary>
        public Vector3 Cuts(int zone, float year)
        {
            Vector4 s = Shares(zone, year);
            return Cut(sorted[zone], new Vector3(s.x, s.x + s.y, s.x + s.y + s.z));
        }

        static Vector3 Cut(float[] s, Vector3 upTo) => new Vector3(At(s, upTo.x), At(s, upTo.y), At(s, upTo.z));

        static float At(float[] s, float share)
        {
            float x = Mathf.Clamp01(share) * (s.Length - 1);
            int i = Mathf.Min((int)x, s.Length - 2);
            return Mathf.Lerp(s[i], s[i + 1], x - i);
        }

        /// <summary>What the household of the person on a patch lives from, in the year shown.</summary>
        /// <param name="m">The place from the tile's centre in the year shown.</param>
        public Calling CallingOf(FrontierLand land, int tile, Vector2 m, float rank, int x, int y)
        {
            float s = Score(tile, land.Even(tile, m), rank, x, y);
            Vector3 cut = Cuts(land.Tiles[tile].Zone, land.Year);
            return s < cut.x ? Calling.Farming : s < cut.y ? Calling.Making : s < cut.z ? Calling.Caring : Calling.Knowing;
        }

        // ---------------------------------------------------------------- the shares

        /// <summary>Between which two years of the table a year lies, and how far.</summary>
        float Slot(float year, out int a)
        {
            int[] ys = file.years;
            a = 0;
            while (a < ys.Length - 2 && year >= ys[a + 1]) a++;
            return Mathf.Clamp01((year - ys[a]) / (ys[a + 1] - ys[a]));
        }

        /// <summary>Shares of a land's people at work by <see cref="Calling"/>, in a year.</summary>
        public Vector4 Shares(int zone, float year)
        {
            float k = Slot(year, out int a);
            float[] f = byZone[zone].shares[a], g = byZone[zone].shares[a + 1];
            return new Vector4(Mathf.Lerp(f[0], g[0], k), Mathf.Lerp(f[1], g[1], k), Mathf.Lerp(f[2], g[2], k), Mathf.Lerp(f[3], g[3], k));
        }

        /// <summary>
        /// How it is known how many farm, make things and serve in a land in a year: counted, or for some lands in earlier years assumed from its
        /// neighbours. How those who serve divide into caring and knowing is counted for 2025 alone.
        /// </summary>
        public bool Assumed(int zone, float year)
        {
            float k = Slot(year, out int a);
            string how = byZone[zone].basis;
            return how[a] == 'a' && k < 1 || how[a + 1] == 'a' && k > 0;
        }

        /// <summary>The same by tier: matter, life, mind.</summary>
        public Vector3 TiersOf(int zone, float year)
        {
            Vector4 s = Shares(zone, year);
            return new Vector3(s.y, s.x + s.z, s.w);
        }

        static readonly string[] Plainly = { "farming", "making and moving things", "serving and caring", "what they know" };

        /// <summary>
        /// One kind of work within a calling, as common in the land as measured in 2025: "factory work". A generation away from that nobody has
        /// counted the kinds here: then only the calling is told.
        /// </summary>
        public string LivesFrom(int zone, Calling calling, float chance, float year)
        {
            if (Mathf.Abs(year - FrontierLand.BaseYear) > 20) return Plainly[(int)calling];
            float[] fine = byZone[zone].fine;
            float all = 0;
            for (int i = 0; i < file.work.Count; i++) all += file.work[i].group == (int)calling ? fine[i] : 0;
            WorkFacts last = null;
            for (int i = 0; i < file.work.Count; i++)
            {
                if (file.work[i].group != (int)calling || fine[i] <= 0) continue;
                last = file.work[i];
                chance -= fine[i] / all;
                if (chance <= 0) break;
            }

            return last?.from ?? "";
        }

        // ---------------------------------------------------------------- goods, purposes, companies

        /// <summary>What a kind of goods is made of, as shares of its grains: matter, life, mind.</summary>
        public Vector3 Goods(string kind) => file.goods.TryGetValue(kind, out float[] g) ? new Vector3(g[0], g[1], g[2]) : new Vector3(1, 0, 0);

        /// <summary>What sails on a way of power.json from its first land to its second (or back): matter, life, mind; and the services beside it against its goods.</summary>
        public Vector4 Sails(int way, bool back)
        {
            float[] w = file.ways[way];
            int o = back ? 4 : 0;
            return new Vector4(w[o], w[o + 1], w[o + 2], w[o + 3]);
        }

        /// <summary>The tier of what a household pays for ("food", "home", "health"…).</summary>
        public Tier Buys(string purpose) => file.buys.TryGetValue(purpose, out int t) ? (Tier)t : Tier.Matter;

        /// <summary>
        /// What the money buys that serves one person's want (0 to 4) or fear (5 to 9), of a kind of spending of person.json: the parts that are
        /// matter and life, the rest is mind.
        /// </summary>
        public Vector2 Motive(int kind, int motive) => new Vector2(file.motives[kind][motive][0], file.motives[kind][motive][1]);

        /// <summary>The tier of an arm of a state's two rivers, by its name in rivers.json.</summary>
        public Tier Arm(string name) => file.arms.TryGetValue(name, out int t) ? (Tier)t : Tier.Mind;

        /// <summary>What a company works on, as shares: matter, life, mind.</summary>
        public Vector3 Company(string id) => id != null && file.companies.TryGetValue(id, out float[] c) ? new Vector3(c[0], c[1], c[2]) : new Vector3(0, 0, 1);

        /// <summary>Null for a company whose profit is its work's.</summary>
        public Kept Beside(string id) => file.keeps != null && file.keeps.TryGetValue(id, out Kept k) ? k : null;

        /// <summary>What a company's own work keeps a year: its profit, unless most of that comes from what it owns. By this it is gold.</summary>
        public double Earned(string id, double revenue, double profit) => Beside(id)?.work is double w ? Math.Min(profit, w * revenue) : profit;

        public Tier CompanyTier(string id)
        {
            Vector3 c = Company(id);
            return Most(c.x, c.y, c.z);
        }
    }
}
