using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The model behind the future lens: 200 possible worlds from today to 2050 (Tools/frontier/build_future.py has the numbers and
    /// their sources). In each, every land grows as expected, drifts from that as far as forecasts have missed since 1950, and is hit by
    /// events that come by chance and hit linked lands together. Seeded: the same worlds every time.
    ///
    /// A world is told against the expected path: log10 factors on what people earn (the low ground) and on what owners have (the high
    /// ground), 0 in the middle world. Worker thread to build; main thread to ask.
    /// </summary>
    public sealed class FrontierFutures
    {
        public const string Path = "Data/frontier/future";
        public const int Lands = 20;

        /// <summary>Something that may happen: how often, where, and what it does to each land.</summary>
        public sealed class Event
        {
            public string id, name, role, chance, line, source;
            public int tile, since, until;
            public float u, v, up, odds, first, rise, half, stay, keep, lag;
            public bool measured, once, sure;

            /// <summary>Its name stands over it, where there is no room beside it.</summary>
            public bool above;
            public float[] low, own, later, wave;
            public int[] via;
            public string[] fact;
            [JsonIgnore] public int Index;

            /// <summary>Its colour says what it strikes or brings: matter, life or mind; the wealth of owners is gold, a quarrel of states steel.</summary>
            [JsonIgnore] public Color Color => FrontierTiers.Now.Event(id) is Tier t ? FrontierTiers.Color(t) : Role;

            /// <summary>The same as light, raw numbers for a shader.</summary>
            [JsonIgnore] public Color Light => FrontierTiers.Now.Event(id) is Tier t ? FrontierTiers.Light(t) : Role;

            Color Role => role == "capital" ? FrontierLaw.Capital : FrontierLaw.State;

            /// <summary>Whether it stands in the field in a year: a truce that ends in 2027 is settled long before 2040.</summary>
            public bool Stands(float year) => (until == 0 || year < until) && year >= since;

            /// <summary>Share of its full effect <paramref name="tau"/> years after it began (0: the first year).</summary>
            public float Shape(int tau)
            {
                if (tau < 0) return 0;
                float full = Mathf.Min(1, (tau + 1) / rise), late = Mathf.Max(0, tau + 1 - rise);
                return full * (stay + (1 - stay) * Mathf.Pow(2, -late / half));
            }

            /// <summary>The same for what owners gain and keep.</summary>
            float Kept(int tau) => tau < 0 ? 0 : Mathf.Max(Shape(tau), keep * Mathf.Min(1, (tau + 1) / rise));

            float After(int tau) => lag <= 0 ? 0 : Mathf.Clamp01((tau - lag) / 8);

            /// <summary>What it does to a land's incomes (log10) in its year <paramref name="tau"/>, with the trade that falls after it.</summary>
            public float Low(int zone, int tau) =>
                (low[zone] + (wave != null ? wave[zone] : 0)) * Shape(tau) + (later != null ? later[zone] * After(tau) : 0);

            /// <summary>What it does to what a land's owners have.</summary>
            public float Own(int zone, int tau) => own[zone] * Kept(tau);
        }

        public sealed class LandFacts
        {
            public string id, name;
            public float drift, shake;

            /// <summary>Shares of people by age, today and in 2050: 0 to 14, 15 to 24, 25 to 39, 40 to 64, 65 and older.</summary>
            public float[] ages, ages2050;
        }

        public sealed class SizeClass
        {
            public float below, gone;
            public int cases;
            public float[] change;
        }

        sealed class Owners
        {
            public float swing, back;
        }

        sealed class Companies
        {
            public SizeClass[] classes;
        }

        sealed class File
        {
            public int first, last, worlds;
            public float people;
            public Owners owners;
            public LandFacts[] lands;
            public Event[] events;
            public Companies companies;
        }

        public int Worlds { get; private set; }
        public int First { get; private set; }
        public int Last { get; private set; }
        public IReadOnlyList<Event> Events => events;
        public IReadOnlyList<LandFacts> Facts => lands;

        Event[] events;
        LandFacts[] lands;
        SizeClass[] sizes;
        int years, zones;

        // world by world, year by year, land by land: log10 against the expected path
        float[] low, own;

        // the same with one event made to begin in a chosen year, for "what if"
        float[] ifLow, ifOwn;
        int ifEvent = -1, ifStart;

        // the land's size, log10, at the last year; it opens evenly from today
        float[] people;

        // the year each event first happens in each world (int.MaxValue: never), and all its years
        int[,] began;
        List<int>[,] all;

        // the middle of all worlds, taken out so that the middle world is the expected one
        float[] midLow, midOwn;

        int At(int world, int year, int zone) => (world * years + year) * zones + zone;

        // ---------------------------------------------------------------- building (worker thread)

        public static FrontierFutures Build(string json, FrontierLand land)
        {
            File f = JsonConvert.DeserializeObject<File>(json);
            FrontierFutures m = new FrontierFutures
            {
                Worlds = f.worlds, First = f.first, Last = f.last, years = f.last - f.first + 1, zones = land.Zones.Count,
                events = f.events, sizes = f.companies.classes,
                lands = new LandFacts[land.Zones.Count]
            };
            foreach (LandFacts l in f.lands) m.lands[land.ZoneOf(l.id)] = l;
            for (int e = 0; e < m.events.Length; e++) m.events[e].Index = e;
            m.Run(f);
            return m;
        }

        /// <summary>How much richer than expected a land is in a world at the end, log10: its people more, its owners less.</summary>
        internal float Luck(int world, int zone) => 0.7f * low[At(world, years - 1, zone)] + 0.3f * own[At(world, years - 1, zone)];

        /// <summary>A small generator of our own, so the worlds are the same on every machine.</summary>
        struct Dice
        {
            uint s;
            public Dice(uint seed) => s = seed * 2654435761u + 77777u;

            public float Next()
            {
                unchecked
                {
                    s += 0x9E3779B9u;
                    uint h = s;
                    h ^= h >> 16;
                    h *= 0x85EBCA6Bu;
                    h ^= h >> 13;
                    h *= 0xC2B2AE35u;
                    h ^= h >> 16;
                    return (h >> 8) * (1f / 16777216f);
                }
            }

            /// <summary>A normal draw.</summary>
            public float Normal() => Mathf.Sqrt(-2 * Mathf.Log(Mathf.Max(1e-7f, 1 - Next()))) * Mathf.Cos(2 * Mathf.PI * Next());
        }

        const float Log10E = 0.4342945f;

        /// <summary>How much of a land's luck it shares with all others (assumed).</summary>
        const float Shared = 0.5f;

        void Run(File f)
        {
            int n = Worlds * years * zones;
            low = new float[n];
            own = new float[n];
            people = new float[Worlds * zones];
            began = new int[events.Length, Worlds];
            all = new List<int>[events.Length, Worlds];
            float apart = Mathf.Sqrt(1 - Shared * Shared), back = 1 - f.owners.back, kick = f.owners.swing * Mathf.Sqrt(1 - back * back);
            float[] sway = new float[zones], drift = new float[zones], walk = new float[zones];
            for (int w = 0; w < Worlds; w++)
            {
                Dice dice = new Dice((uint)w + 1);
                float together = dice.Normal();
                for (int z = 0; z < zones; z++)
                {
                    drift[z] = lands[z].drift * (Shared * together + apart * dice.Normal());
                    people[w * zones + z] = Log10E * f.people * dice.Normal();
                    sway[z] = walk[z] = 0;
                }

                for (int y = 1; y < years; y++)
                {
                    float year = dice.Normal(), shares = dice.Normal();
                    for (int z = 0; z < zones; z++)
                    {
                        walk[z] += drift[z] + lands[z].shake * (Shared * year + apart * dice.Normal());
                        sway[z] = back * sway[z] + kick * (0.7f * shares + 0.714f * dice.Normal());
                        low[At(w, y, z)] = Log10E * walk[z];
                        own[At(w, y, z)] = Log10E * (walk[z] + sway[z]);
                    }
                }

                for (int e = 0; e < events.Length; e++)
                {
                    Event ev = events[e];
                    began[e, w] = int.MaxValue;
                    List<int> when = all[e, w] = new List<int>();
                    for (int y = 1; y < years; y++)
                    {
                        float odds = y == 1 && ev.first > 0 ? ev.first : ev.odds, die = dice.Next();
                        // what is sure changes every world alike and is in the expected path already
                        if (ev.sure || die >= odds || ev.once && when.Count > 0) continue;
                        // one at a time: a second crash comes after the first has passed
                        if (when.Count > 0 && y - when[when.Count - 1] < 3) continue;
                        when.Add(y);
                        if (began[e, w] == int.MaxValue) began[e, w] = First + y;
                        Add(low, own, ev, w, y, 1);
                    }
                }
            }

            midLow = Middle(low);
            midOwn = Middle(own);
            Center(low, midLow);
            Center(own, midOwn);
            ifLow = new float[n];
            ifOwn = new float[n];
        }

        void Add(float[] lo, float[] ow, Event e, int w, int start, float sign)
        {
            for (int y = start; y < years; y++)
            {
                for (int z = 0; z < zones; z++)
                {
                    int k = At(w, y, z);
                    lo[k] += sign * e.Low(z, y - start);
                    ow[k] += sign * e.Own(z, y - start);
                }
            }
        }

        float[] Middle(float[] x)
        {
            float[] mid = new float[years * zones], row = new float[Worlds];
            for (int y = 0; y < years; y++)
            {
                for (int z = 0; z < zones; z++)
                {
                    for (int w = 0; w < Worlds; w++) row[w] = x[At(w, y, z)];
                    Array.Sort(row);
                    mid[y * zones + z] = 0.5f * (row[Worlds / 2 - 1] + row[Worlds / 2]);
                }
            }

            return mid;
        }

        void Center(float[] x, float[] mid)
        {
            for (int w = 0; w < Worlds; w++)
            {
                for (int k = 0; k < years * zones; k++) x[w * years * zones + k] -= mid[k];
            }
        }

        // ---------------------------------------------------------------- asking (main thread)

        /// <summary>
        /// Every world in a year (rows of <see cref="Worlds"/>, one value a land): log10 factors on incomes, on what owners have and on
        /// the number of people. With an event, each world in which it happens has it begin in <paramref name="start"/>; the others go on without.
        /// </summary>
        public void Show(float year, Event what, int start, float[] lowNow, float[] ownNow, float[] peopleNow)
        {
            if (what != null && (ifEvent != what.Index || ifStart != start)) Suppose(what, start);
            float at = Mathf.Clamp(year - First, 0, years - 1.0001f);
            int y = (int)at;
            float k = at - y, open = Mathf.Pow(Mathf.Clamp01(at / (years - 1)), 1.2f), by = Mathf.Max(year, start);
            for (int w = 0; w < Worlds; w++)
            {
                bool hit = what != null && Happened(what.Index, w, by);
                float[] lo = hit ? ifLow : low, ow = hit ? ifOwn : own;
                for (int z = 0; z < zones; z++)
                {
                    int a = At(w, y, z), b = a + zones, i = w * zones + z;
                    lowNow[i] = lo[a] + (lo[b] - lo[a]) * k;
                    ownNow[i] = ow[a] + (ow[b] - ow[a]) * k;
                    peopleNow[i] = people[i] * open;
                }
            }
        }

        void Suppose(Event e, int start)
        {
            ifEvent = e.Index;
            ifStart = start;
            Array.Copy(low, ifLow, low.Length);
            Array.Copy(own, ifOwn, own.Length);
            for (int w = 0; w < Worlds; w++)
            {
                foreach (int y in all[e.Index, w]) Add(ifLow, ifOwn, e, w, y, -1);
                Add(ifLow, ifOwn, e, w, Mathf.Clamp(start - First, 0, years - 1), 1);
            }
        }

        /// <summary>What an event alone does to a land in a year when it began in <paramref name="start"/>: log10 factors on incomes and on what owners have.</summary>
        public void Effect(Event e, int start, float year, int zone, out float onLow, out float onOwn)
        {
            float tau = year - start;
            int a = Mathf.FloorToInt(tau);
            float k = tau - a;
            onLow = Mathf.Lerp(e.Low(zone, a), e.Low(zone, a + 1), k);
            onOwn = Mathf.Lerp(e.Own(zone, a), e.Own(zone, a + 1), k);
        }

        /// <summary>Whether an event has happened in a world by a year.</summary>
        public bool Happened(int e, int world, float year) => events[e].sure || began[e, world] <= year;

        /// <summary>In how many worlds an event has happened by a year.</summary>
        public int Count(int e, float year)
        {
            int n = 0;
            for (int w = 0; w < Worlds; w++) n += Happened(e, w, year) ? 1 : 0;
            return n;
        }

        readonly float[] sorted = new float[1024];

        /// <summary>A land's income against today's in a poor world (one in ten is poorer), the middle one and a rich one (one in ten is richer).</summary>
        public void Range(FrontierLand land, int zone, float year, out float poor, out float middle, out float rich, out int poorer)
        {
            float at = Mathf.Clamp(year - First, 0, years - 1.0001f);
            int y = (int)at;
            float k = at - y;
            middle = (float)(land.Income(zone, year) / land.Income(zone, First));
            poorer = 0;
            float edge = -Mathf.Log10(middle);
            for (int w = 0; w < Worlds; w++)
            {
                int a = At(w, y, zone);
                float x = low[a] + (low[a + zones] - low[a]) * k;
                sorted[w] = x;
                if (x < edge) poorer++;
            }

            Array.Sort(sorted, 0, Worlds);
            poor = middle * Mathf.Pow(10, sorted[Worlds / 10]);
            rich = middle * Mathf.Pow(10, sorted[Worlds - 1 - Worlds / 10]);
        }

        /// <summary>A land's income in one world against today's.</summary>
        public float Income(FrontierLand land, int world, int zone, float year)
        {
            float at = Mathf.Clamp(year - First, 0, years - 1.0001f);
            int a = At(world, (int)at, zone);
            float k = at - (int)at;
            return (float)(land.Income(zone, year) / land.Income(zone, First)) * Mathf.Pow(10, low[a] + (low[a + zones] - low[a]) * k);
        }

        /// <summary>One world in a few words: of the lands most people know, the one that ends poorest against today and the one that did best against what is expected.</summary>
        public string Story(FrontierLand land, int world, float year)
        {
            float at = Mathf.Clamp(year - First, 0, years - 1.0001f);
            int a = At(world, (int)at, 0), worst = -1, best = -1;
            float lo = 99, hi = -99;
            for (int z = 0; z < zones; z++)
            {
                if (land.Population(z, First) < 200_000 && lands[z].id != "RUS" && lands[z].id != "JPN") continue;
                float x = Income(land, world, z, year);
                if (x < lo) { lo = x; worst = z; }
            }

            for (int z = 0; z < zones; z++)
            {
                if (z == worst || land.Population(z, First) < 200_000 && lands[z].id != "RUS" && lands[z].id != "JPN") continue;
                float x = low[a + z] / Mathf.Max(0.01f, lands[z].drift * 24 + lands[z].shake * 5);
                if (x > hi) { hi = x; best = z; }
            }

            string first = Than(Income(land, world, worst, year), out string how1), second = Than(Income(land, world, best, year), out string how2);
            return $"{Start(lands[worst].name)} {first}{how1}, {lands[best].name} {second}{how2}";
        }

        static string Start(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>"12% poorer", "twice as rich", "as rich as today".</summary>
        static string Than(float ratio, out string how)
        {
            how = "";
            if (ratio < 0.975f) { how = " poorer"; return Mathf.RoundToInt(100 * (1 - ratio)) + "%"; }
            if (ratio < 1.025f) return "as rich as today";
            if (ratio < 1.75f) { how = " richer"; return Mathf.RoundToInt(100 * (ratio - 1)) + "%"; }
            if (ratio < 2.4f) return "twice as rich";
            if (ratio < 3.5f) return "three times as rich";
            return ratio < 4.5f ? "four times as rich" : "five times as rich";
        }

        /// <summary>"12% poorer" for a log10 factor.</summary>
        public static string Than(float log10, bool against) => Than(Mathf.Pow(10, log10), out string how) + how;

        // ---------------------------------------------------------------- companies

        /// <summary>What becomes of a hundred companies like one in ten years.</summary>
        public sealed class Sizes
        {
            /// <summary>Value against today's, smallest first; 0: gone (failed, bought or merged).</summary>
            public readonly float[] Of = new float[100];

            public int Larger, Twice, Half, Gone;

            /// <summary>The same from the field of what may come (ten years ahead): a hundred ways it went for firms like it.</summary>
            public static Sizes From(ChainField field, ChainField.Fate fate)
            {
                int last = field.Chances.years.Length - 1;
                float years = field.Chances.years[last];
                Sizes r = new Sizes { Gone = Mathf.RoundToInt(100 * fate.gone[last]) };
                for (int i = r.Gone; i < 100; i++) r.Of[i] = field.Times(fate, i + 0.5f, last);
                r.Larger = Mathf.RoundToInt(100 * field.AtLeast(fate, 1, years));
                r.Twice = Mathf.RoundToInt(100 * field.AtLeast(fate, 2, years));
                r.Half = Mathf.Max(0, Mathf.RoundToInt(100 * (1 - field.AtLeast(fate, 0.5f, years))) - r.Gone);
                return r;
            }
        }

        /// <summary>
        /// A hundred futures of a company worth <paramref name="billions"/>, as companies of its size went in ten years; a bold temper
        /// spreads them wider (assumed: from three quarters of the usual spread to half as much again).
        /// </summary>
        public Sizes Of(double billions, Temper temper)
        {
            SizeClass c = sizes[sizes.Length - 1];
            foreach (SizeClass s in sizes)
            {
                if (s.below <= 0 || billions < s.below)
                {
                    c = s;
                    break;
                }
            }

            Sizes r = new Sizes();
            float wide = 0.75f + 0.75f * temper.Bold, middle = c.change[c.change.Length / 2];
            int gone = Mathf.RoundToInt(100 * Mathf.Clamp01(c.gone * (0.6f + 1.4f * temper.Bold)));
            for (int i = 0; i < 100; i++)
            {
                if (i < gone)
                {
                    r.Gone++;
                    continue;
                }

                float q = (i - gone + 0.5f) / (100 - gone) * (c.change.Length - 1);
                int k = Mathf.Min((int)q, c.change.Length - 2);
                float x = middle + (Mathf.Lerp(c.change[k], c.change[k + 1], q - k) - middle) * wide;
                r.Of[i] = Mathf.Exp(x);
                if (x > 0) r.Larger++;
                if (x > 0.693f) r.Twice++;
                if (x < -0.693f) r.Half++;
            }

            return r;
        }
    }
}
