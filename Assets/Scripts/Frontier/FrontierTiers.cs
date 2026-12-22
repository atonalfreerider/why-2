using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>The clock's three tiers. On the map everything wears the one it deals with most, never two of them mixed.</summary>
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
    /// the rest by a chance that neighbours share, and are parted at the measured shares. Mirrors FrWorkOf in WhyFrontier.hlsl.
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
            public Dictionary<string, int> buys, state, arms, events;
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

        // ---------------------------------------------------------------- the order of work (mirrors WhyFrontier.hlsl)

        /// <summary>How much of someone's place in the order of work is what they own; the rest is chance.</summary>
        const float Pull = 0.55f;

        /// <summary>
        /// The chance neighbours share: waves over the land, the longest first; how much of it is a person's own. The short waves are weak, so
        /// that a light keeps its color as one comes closer and they are drawn: of ten, eight to nine do.
        /// </summary>
        const float WaveLength = 0.34f, WaveRatio = 0.34f, WaveFade = 0.45f, NoiseSpread = 0.2262f, Own = 0.2f;

        const int Waves = 8;

        /// <summary>From how many pixels on a wave is drawn, and is drawn whole.</summary>
        const float WaveFrom = 9, WaveWhole = 18;

        /// <summary>The people who are asked in each land to find where the shares part them.</summary>
        static int Asked => SystemInfo.deviceType == DeviceType.Handheld ? 2000 : 5000;

        /// <summary>As the ground is seen with this many waves, and last with all of them and everyone's own chance.</summary>
        const int Depths = 5;

        /// <summary>With how many waves less one the whole world is drawn, and a land.</summary>
        const int FarDepth = 1, NearDepth = 3;

        /// <summary>At so many even places in a land's order of work it is known how much light falls on all up to there.</summary>
        const int Parts = 256;

        TierFile file;
        ZoneShares[] byZone;
        float[][][] sorted;    // zone, depth, the scores of those asked in order
        Vector4[][] lit;       // zone, place in the order: the light on all up to there and how many they are, from afar (x, y) and from near (z, w)

        public IReadOnlyList<WorkFacts> Kinds => file.work;

        public static FrontierTiers Load(string json, FrontierLand land)
        {
            FrontierTiers t = new FrontierTiers { file = JsonConvert.DeserializeObject<TierFile>(json) };
            Dictionary<string, ZoneShares> shares = t.file.zones.ToDictionary(z => z.id);
            t.byZone = land.Zones.Select(z => shares[z.id]).ToArray();
            t.sorted = new float[land.Zones.Count][][];
            t.lit = new Vector4[land.Zones.Count][];
            int asked = Asked;
            Parallel.For(0, land.Zones.Count, z => t.sorted[z] = Ask(land, z, asked, out t.lit[z]));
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

        /// <summary>
        /// The scores of people spread evenly over a land, in order: as they are, and as they look with only the longest waves drawn. And how the
        /// light that falls on them adds up in that order (<see cref="Fair"/>).
        /// </summary>
        static float[][] Ask(FrontierLand land, int zone, int count, out Vector4[] lit)
        {
            float[][] found = new float[Depths][];
            for (int d = 0; d < Depths; d++) found[d] = new float[count];
            Vector2[] light = new Vector2[count];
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
                    light[k] = Lit(land, i, m, land.Steps(zone, r.x));
                    if (light[k].x > 0) light[k] *= InSight(land, zone, i, m);
                    float plain = Quantile(land.Rank(i, m, false).x), sum = 0, all = 0, l = WaveLength, a = 1, rest = Mathf.Sqrt(1 - Pull * Pull);
                    m = land.Even(i, m);
                    for (int o = 0; o < Depths - 1; o++, l *= WaveRatio, a *= WaveFade)
                    {
                        sum += a * Noise(m / l, (uint)(701 + 16 * i + o));
                        all += a * a;
                        found[o][k] = Pull * plain + rest * sum / NoiseSpread / Mathf.Sqrt(all);
                    }

                    found[Depths - 1][k] = Score(i, m, r.x, Mathf.FloorToInt(m.x / land.PersonSide), Mathf.FloorToInt(m.y / land.PersonSide));
                    k++;
                }
            }

            lit = new Vector4[Parts + 1];
            Vector2[] order = new Vector2[count];
            for (int d = 0; d < Depths; d++)
            {
                if (d != FarDepth && d != NearDepth)
                {
                    Array.Sort(found[d]);
                    continue;
                }

                Array.Copy(light, order, count);
                Array.Sort(found[d], order);
                double sum = 0;
                for (int n = 0, all = 0, part = 1; n < count; n++)
                {
                    float one = d == FarDepth ? order[n].x : order[n].y;
                    if (one >= 0)
                    {
                        sum += one;
                        all++;
                    }

                    for (; part <= Parts && n + 1 >= (long)part * count / Parts; part++)
                    {
                        if (d == FarDepth) (lit[part].x, lit[part].y) = ((float)sum, all);
                        else (lit[part].z, lit[part].w) = ((float)sum, all);
                    }
                }
            }

            return found;
        }

        /// <summary>The eye sees twice the light as only a third brighter: what it sees grows with this power of the light.</summary>
        const float Eye = 1 / 2.2f;

        /// <summary>
        /// How brightly a person's light is seen from afar (x) and from near (y), as Why/FrPeople has it: more on crests and on slopes to the sun,
        /// more for those who own more. Less than nothing for an owner of a million: that light is gold.
        /// </summary>
        static Vector2 Lit(FrontierLand land, int tile, Vector2 m, float steps)
        {
            if (steps >= 3) return -Vector2.one;
            float half = land.Tiles[tile].half, rich = Mathf.Clamp01(steps / 2.6f);
            int n = land.Size, x = Mathf.Clamp((int)((m.x / half * 0.5f + 0.5f) * n), 0, n - 1), y = Mathf.Clamp((int)((m.y / half * 0.5f + 0.5f) * n), 0, n - 1), at = 2 * ((tile * n + y) * n + x);
            float crest = land.Crest[at] / 255f, sun = 0.2f + 0.8f * 2 * land.Crest[at + 1] / 255f;
            float light = crest < 0.5f ? Mathf.Lerp(0.22f, 1, 2 * crest) : Mathf.Lerp(1, 2.6f, 2 * crest - 1);
            return new Vector2(Mathf.Pow(light * sun * (0.54f + 0.25f * rich * rich), Eye), Mathf.Pow(light * (0.5f + 0.5f * sun) * (0.36f + 0.34f * rich) * (steps < 0 ? 0.9f : 1), Eye));
        }

        /// <summary>
        /// How much of the picture a place fills where the whole world is in sight (x), and where a land is (y): seen from the south, a slope toward
        /// the viewer fills more than level ground (1), one that falls away less, and what lies behind a ridge nothing.
        /// </summary>
        static Vector2 InSight(FrontierLand land, int zone, int tile, Vector2 m)
        {
            // how steep the ground looks from there: its height at that distance against how steeply one looks down on it (46 and 38 degrees)
            Vector2 steep = FrontierLaw.StepHeight * new Vector2(FrontierRoot.LiftAt(11) / 1.04f, FrontierRoot.LiftAt(2.6f) / 0.78f);
            float Up(float south) => land.StepsDrawn(zone, FrontierLaw.GroundRank(land.Rank(tile, m - new Vector2(0, south), false).x));
            float cell = 2 * land.Tiles[tile].half / land.Size, here = Up(0), over = 0;
            for (float d = 1.5f * cell; d < 0.7f; d *= 1.5f) over = Mathf.Max(over, (Up(d) - here) / (d + 0.5f * cell));
            // the lights on a slope are as many as on level ground, their glow on it is spread over all of it
            float slope = (Up(-cell) - Up(cell)) / (2 * cell);
            return new Vector2(over * steep.x > 1 ? 0 : 0.5f + 0.5f * Mathf.Clamp(1 + slope * steep.x, 0, 3), over * steep.y > 1 ? 0 : 0.5f + 0.5f * Mathf.Clamp(1 + slope * steep.y, 0, 3));
        }

        /// <summary>
        /// By how much the lights of each work (matter, life, mind) are raised or held back, so that to the eye they shine together as brightly as
        /// they are many. Who farms stands low, mostly in the shade and often behind a hill, who knows stands on the crests in the sun: with the same
        /// light for all a land of farmers would look like one of workshops and offices. The hills and valleys of each color stay as they are.
        /// </summary>
        /// <param name="afar">From near (0) to where the whole world is in sight (1), as FrAfar in WhyFrontier.hlsl.</param>
        public Vector3 Fair(int zone, float year, float afar)
        {
            Vector4 s = Shares(zone, year), farm = UpTo(zone, s.x), make = UpTo(zone, s.x + s.y), care = UpTo(zone, s.x + s.y + s.z), all = UpTo(zone, 1);
            return new Vector3(One(make - farm, all, afar), One(farm + care - make, all, afar), One(all - care, all, afar));
        }

        static float One(Vector4 of, Vector4 all, float afar)
        {
            // too few to say: the more so the nearer to the land's own light
            float far = all.x / all.y, near = all.z / all.w, few = 0.004f * all.y;
            return Mathf.Clamp(Mathf.Pow(Mathf.Lerp((of.w + few) / (of.z / near + few), (of.y + few) / (of.x / far + few), afar), 1 / Eye), 0.4f, 2.6f);
        }

        Vector4 UpTo(int zone, float share)
        {
            float x = Mathf.Clamp01(share) * Parts;
            int i = Mathf.Min((int)x, Parts - 1);
            return Vector4.LerpUnclamped(lit[zone][i], lit[zone][i + 1], x - i);
        }

        /// <summary>The scores that part a land's people into the four callings, for a year, as the ground is drawn when a pixel is this wide (0: as it is).</summary>
        public Vector3 Cuts(int zone, float year, float pixel = 0)
        {
            Vector4 s = Shares(zone, year);
            Vector3 upTo = new Vector3(s.x, s.x + s.y, s.x + s.y + s.z);
            int depth = 0;
            float part = 0, l = WaveLength * WaveRatio;
            for (int o = 1; o < Depths; o++, l *= WaveRatio)
            {
                float k = pixel <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(WaveFrom, WaveWhole, l / pixel));
                if (k <= 0) break;
                depth = o;
                part = k;
                if (k < 1) break;
            }

            return depth == 0 ? Cut(sorted[zone][0], upTo) : Vector3.Lerp(Cut(sorted[zone][depth - 1], upTo), Cut(sorted[zone][depth], upTo), part);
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

        /// <summary>What an event of the future strikes or brings; none when it is about the wealth of owners or a quarrel of states.</summary>
        public Tier? Event(string id) => file.events.TryGetValue(id, out int t) ? (Tier?)t : null;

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
