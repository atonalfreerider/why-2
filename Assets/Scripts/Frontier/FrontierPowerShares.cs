using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What a land is as large as: all seven levers of power together, one of them, or its people. In the order of the files.</summary>
    public enum Measure
    {
        Power,
        Make,
        Fight,
        Bombs,
        Pay,
        Know,
        Own,
        Need,
        People
    }

    /// <summary>
    /// The lands' shares of the world's power (Data/frontier/hegemony.json, made by Tools/frontier/build_hegemony.py): for every land and lever
    /// each fifth year since 1980, with the year the Soviet Union ended twice, before and after; and how far such shares strayed, which is the
    /// field the future is drawn as.
    /// </summary>
    public sealed class PowerShares
    {
        public const string Path = "Data/frontier/hegemony";

        /// <summary>The measures with shares: power and its seven levers.</summary>
        public const int Count = 8;

        /// <summary>
        /// How far shares stray: on the scale ln(s / (1 - s)) typically c (years / 10)^p (s / .05)^-q. tail: at how many such widths the
        /// chance to be still further out on one side has come down to 1/2, .45, ... 1/20.
        /// </summary>
        public sealed class Stray
        {
            public float c, p, q;
            public float[] tail;
        }

        public sealed class Lever
        {
            public string id, button, word, what, source, url;
            public Stray field;
        }

        /// <summary>What a land was called until some year, and what one must know of it then.</summary>
        public sealed class Earlier
        {
            public float until;
            public string name, text;
        }

        public sealed class Holding
        {
            public string id, since;
            public Earlier before;

            /// <summary>By measure and step, 1 is all of the world.</summary>
            public float[][] shares;

            /// <summary>Thousands, by step; the Soviet Union's whole people while it stood.</summary>
            public double[] people;
        }

        public sealed class Part
        {
            public string id;
            public double[] people;

            /// <summary>Where a land is drawn in several tiles: what lies on this one of all the land holds, by measure and step.</summary>
            public float[][] parts;
        }

        /// <summary>The land that ended: until then those tiles were its own, under that name.</summary>
        public sealed class Union
        {
            public string land, name;
            public float until;
            public string[] tiles;
        }

        public float[] years;
        public float least;

        /// <summary>What all lands together spend on arms, billions of dollars of that year, and how many atom bombs they hold, by step.</summary>
        public float[] arms, warheads;
        public List<Lever> measures;
        public List<Holding> lands;
        public List<Part> tiles;
        public Union union;

        /// <summary>The same shares as the lands are drawn by, by measure, land and step: nobody has less than an islet, and they add up to 1.</summary>
        [JsonIgnore] float[][][] drawn;

        public static PowerShares Load(string json, IReadOnlyDictionary<string, int> zones)
        {
            PowerShares p = JsonConvert.DeserializeObject<PowerShares>(json);
            p.lands.Sort((a, b) => zones[a.id].CompareTo(zones[b.id]));
            p.drawn = new float[Count][][];
            for (int m = 0; m < Count; m++)
            {
                p.drawn[m] = new float[p.lands.Count][];
                for (int z = 0; z < p.lands.Count; z++) p.drawn[m][z] = new float[p.years.Length];
                for (int s = 0; s < p.years.Length; s++)
                {
                    float all = 0;
                    foreach (Holding l in p.lands) all += Mathf.Max(p.least, l.shares[m][s]);
                    for (int z = 0; z < p.lands.Count; z++) p.drawn[m][z][s] = Mathf.Max(p.least, p.lands[z].shares[m][s]) / all;
                }
            }

            return p;
        }

        float At(float[] row, float year)
        {
            float k = FrontierLand.Slot(years, year, out int a);
            return Mathf.Lerp(row[a], row[a + 1], k);
        }

        /// <summary>A land's share of the world, 0 to 1; after the last year it stays as it is, the middle of what can come.</summary>
        public float Share(int zone, Measure m, float year) => At(lands[zone].shares[(int)m], year);

        /// <summary>The same as it is drawn: never quite nothing.</summary>
        public float Drawn(int zone, Measure m, float year) => At(drawn[(int)m][zone], year);

        /// <summary>
        /// One typical stray of a share after so many years, on the scale of ln(s / (1 - s)). Who has nothing of a lever now does not stray: how
        /// a land comes by its first bomb the past shares do not say.
        /// </summary>
        float Width(int zone, Measure m, float years)
        {
            if (Share(zone, m, FrontierLand.BaseYear) < least) return 0;
            Stray f = measures[(int)m].field;
            return f.c * Mathf.Pow(Mathf.Max(years, 1e-3f) / 10, f.p) * Mathf.Pow(Mathf.Max(least, Share(zone, m, FrontierLand.BaseYear)) / 0.05f, -f.q);
        }

        /// <summary>What a land spends on arms in a year, billions of dollars.</summary>
        public float Arms(int zone, float year) => Share(zone, Measure.Fight, year) * At(arms, year);

        /// <summary>How many atom bombs a land holds.</summary>
        public float Warheads(int zone, float year) => Share(zone, Measure.Bombs, year) * At(warheads, year);

        static float Logit(float s) => Mathf.Log(s / (1 - s));

        /// <summary>The share a land has when it has strayed so many widths within some years, before all shares are made to add up; and how many widths a share is off.</summary>
        internal float Gone(int zone, Measure m, float years, float widths) => 1 / (1 + Mathf.Exp(-Logit(Share(zone, m, FrontierLand.BaseYear)) - widths * Width(zone, m, years)));

        internal float Widths(int zone, Measure m, float years, float share) => (Logit(share) - Logit(Share(zone, m, FrontierLand.BaseYear))) / Mathf.Max(1e-6f, Width(zone, m, years));

        /// <summary>The share of the world a land has in a later year with a chance of 1 in 20 to have still less (x) or still more (y).</summary>
        public Vector2 Range(int zone, Measure m, float year)
        {
            float s = Share(zone, m, year), far = Width(zone, m, year - FrontierLand.BaseYear) * measures[(int)m].field.tail[9];
            if (far <= 0) return Vector2.one * s;
            float l = Logit(s);
            return new Vector2(1 / (1 + Mathf.Exp(far - l)), 1 / (1 + Mathf.Exp(-far - l)));
        }

        /// <summary>
        /// The chances that a land will be at least so many times as large as now after some years: for every entry of <paramref name="times"/>
        /// (rising) one in <paramref name="chance"/>. Certain below what all but 1 in 20 futures leave it, nothing past what only 1 in 20 bring.
        /// </summary>
        public void Chances(int zone, Measure m, float years, float[] times, float[] chance, int from, int count)
        {
            float s = Mathf.Max(least, Share(zone, m, FrontierLand.BaseYear)), wide = m == Measure.People || years <= 0 ? 0 : Width(zone, m, years), now = Logit(s);
            float[] tail = m == Measure.People ? null : measures[(int)m].field.tail;
            for (int i = 0; i < count; i++)
            {
                float t = times[from + i];
                if (wide < 1e-4f)
                {
                    chance[from + i] = t <= 1 ? 1 : 0;
                    continue;
                }

                float x = t * s < 1e-5f ? -99 : (Logit(Mathf.Min(0.98f, t * s)) - now) / wide, off = Mathf.Abs(x);
                int k = 0;
                while (k < 9 && tail[k + 1] < off) k++;
                float further = k < 9 ? 0.5f - 0.05f * (k + Mathf.InverseLerp(tail[k], tail[k + 1], off)) : 0;
                chance[from + i] = x > 0 ? further : 1 - further;
            }
        }

        /// <summary>A share as it is said: "26", "3.7", "0.4", of every hundred.</summary>
        public static string Say(float share)
        {
            float v = 100 * share;
            return v >= 9.95f ? v.ToString("0", System.Globalization.CultureInfo.InvariantCulture) : v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
