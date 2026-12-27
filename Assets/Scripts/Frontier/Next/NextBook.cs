using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The book of forecasts: for every year one can turn back to, what the engine said from there with nothing later, how wrong
    /// it had been until then, and what happened. The file is written by the prediction engine; this reads it once on a worker
    /// thread and works out what the picture needs. Groups and what is in them are whatever the file holds.
    /// </summary>
    public sealed class NextBook
    {
        public const string SharedKey = "frontier.next", Path = "Data/frontier/predict";

        /// <summary>Things in one river at most (WhyNext.hlsl has the same). Of the longest list, what homes have, never more than two dozen are there at a time.</summary>
        public const int MostStrands = 72;

        /// <summary>Years ahead at most.</summary>
        public const int MostAhead = 30;

        /// <summary>Years of the past the shaders have room for.</summary>
        public const int MostYears = 256;

        /// <summary>What pushes a forecast up or holds it down.</summary>
        public sealed class Cause
        {
            public string id, name, says;

            /// <summary>How much larger the misses get without it, percent, and the lowest and the highest that may be: below 0 nothing is proven.</summary>
            public float? worth, low, high;

            /// <summary>
            /// How it is told in few words where it lifts a thing, and where it holds it down, if the file has them; and how in the
            /// years in which all that was known until then said the opposite of the reason one would give (much trade, less growth).
            /// </summary>
            public Cause up, down, turned;

            public int[] years = Array.Empty<int>();

            public Cause When(bool lifts, int from)
            {
                Cause told = turned != null && Array.IndexOf(turned.years, from) >= 0 ? turned : this;
                return (lifts ? told.up : told.down) ?? this;
            }

            /// <summary>Its name beside its stream; where the file has only a sentence for it, the word the engine has.</summary>
            public string Word(bool lifts, int from)
            {
                string word = When(lifts, from).name ?? name ?? id ?? "";
                return word.Length <= 26 ? word : id != null && id.Length > 2 && id.Length <= 26 ? char.ToUpperInvariant(id[0]) + id.Substring(1).Replace('_', ' ') : Cut(word);
            }

            /// <summary>The engine's own verdict: the forecasts are surely better with it.</summary>
            public bool? proven;

            [JsonIgnore] public bool Proven => proven ?? low.HasValue && low.Value > 0;

            /// <summary>What the tests say against it: nothing where it is proven, or where it is no more than arithmetic (nothing to test).</summary>
            [JsonIgnore] public string Doubt => Proven || !worth.HasValue ? "" : high.HasValue && high.Value < 0 ? "It misled in tests." : !low.HasValue ? "Too few tests to tell." : "Not proven.";
        }

        /// <summary>One forecast of one thing: made in <see cref="from"/>, for each of the years after it.</summary>
        public sealed class Cast
        {
            public int from;
            /// <summary>The year of the newest number the rule had then, where that is not the year it was made in.</summary>
            public int? known;
            /// <summary>For each year ahead; the file may give fewer, one for each distance that was scored.</summary>
            public float?[] mid, lo80, hi80, lo50, hi50, why;

            /// <summary>
            /// The middle, the ends of the ranges and what came, in doublings of what was there when the forecast was made (below 0:
            /// less than then); the amounts that go with the middle and with reality. Index: years ahead, 0 the year it was made in.
            /// Real is NaN where nobody knows yet. Path is reality as it is drawn (<see cref="Strand.Climb"/>).
            /// </summary>
            [JsonIgnore] public float[] Low80, Low50, Mid, High50, High80, Real, Path, Amount, RealAmount;

            /// <summary>The thing is falling, and the rule lets it rise again later. Such turns came true too seldom to be told as a forecast.</summary>
            public bool turns;

            /// <summary>Then its middle is told only up to its lowest point, so many years ahead (0: today). Beyond it nobody can say, and where it is lost not even how wide the range is.</summary>
            [JsonIgnore] public int Sure = MostAhead;

            [JsonIgnore] public bool Lost;

            /// <summary>Too far to say: by then it would have had to rise again.</summary>
            public bool Untold(int ahead) => turns && ahead > Sure;

            /// <summary>How fast the thing itself had changed until then (<see cref="Strand.Pace"/>), and how fast most things of its river had: what simple guesses are made of. NaN where too little was known.</summary>
            [JsonIgnore] public float Pace = float.NaN, Usually = float.NaN;

            /// <summary>Years ahead it reaches.</summary>
            [JsonIgnore] public int Ahead;

            /// <summary>So many doublings from the low end of a range to the high one say nothing about a number: ten times.</summary>
            public const float Empty = 3.3219f;

            public bool Vague(int ahead) => Ahead > 0 && High80[Mathf.Min(ahead, Ahead)] - Low80[Mathf.Min(ahead, Ahead)] >= Empty;

            /// <summary>Reality is known so many years ahead, and it lies outside the range that should hold eight times out of ten.</summary>
            public bool Missed(int ahead) => ahead > 0 && ahead <= Ahead && !Untold(ahead) && !float.IsNaN(Real[ahead]) && (Real[ahead] > High80[ahead] + 1e-4f || Real[ahead] < Low80[ahead] - 1e-4f);

            /// <summary>The year ahead from which reality stays outside the range until <paramref name="ahead"/>, 0 where it does not.</summary>
            public int Left(int ahead)
            {
                if (!Missed(ahead)) return 0;
                while (ahead > 1 && Missed(ahead - 1)) ahead--;
                return ahead;
            }

            /// <summary>The last year ahead that is known, not beyond one.</summary>
            public int Seen(int ahead)
            {
                int h = Mathf.Min(ahead, Ahead);
                while (h > 0 && float.IsNaN(Real[h])) h--;
                return h;
            }
        }

        /// <summary>One thing that is forecast: a layer of the river, an arm of the delta. The file calls it a series.</summary>
        public sealed class Strand
        {
            public string id, group, name, unit;

            /// <summary>Its name in a word or two, where the file has one.</summary>
            [JsonProperty("short")] public string brief;

            /// <summary>The first year, then a value for every year.</summary>
            public float?[] points;

            public Cast[] casts;

            /// <summary>What it works on: matter, living things, knowledge, and (a fourth number) wealth itself.</summary>
            public float[] works;

            /// <summary>It is a price: what falls got cheaper.</summary>
            public bool price;

            /// <summary>Its place in the river, in the file, the years it is known for, the land it tells of, and which works most in it (0 matter, 1 life, 2 mind, 3 wealth).</summary>
            [JsonIgnore] public int Index, Rank, First, Last, Zone = -1, Tier;
            [JsonIgnore] public Group Group;
            [JsonIgnore] public string Word;

            /// <summary>Its forecast from each year of <see cref="Group.Casts"/>, null where it had none yet.</summary>
            [JsonIgnore] public Cast[] At;

            /// <summary>Between which angles it runs round the river, bottom -π/2 to top π/2, for every year of the river.</summary>
            [JsonIgnore] public float[] From, To;

            /// <summary>Its shares of matter, life, mind and wealth, adding up to 1, and the colour of the largest.</summary>
            [JsonIgnore] public Vector4 Works;

            [JsonIgnore] public Color Tint;

            /// <summary>Some of its values are not above zero: it is told by differences, not by doublings; this much is one of them.</summary>
            [JsonIgnore] public float Plain;

            /// <summary>
            /// What it is counted in, without the thousands or billions, which go into the number; the sign of a currency; what stands
            /// behind an amount (" per watt"); how much one of its numbers stands for.
            /// </summary>
            [JsonIgnore] public string Counted = "", Coin = "", Per = "";

            [JsonIgnore] public double Each = 1;

            /// <summary>The part of its id that tells it from the others in its group ("industry.software": software).</summary>
            [JsonIgnore] public string Key => id.StartsWith(group + ".", StringComparison.Ordinal) ? id.Substring(group.Length + 1) : id.Substring(id.IndexOf('.') + 1);

            float[] filled;

            /// <summary>What was measured in a year, NaN when nothing was.</summary>
            public float Value(int year)
            {
                int i = year - First + 1;
                return i < 1 || i >= points.Length || !points[i].HasValue ? float.NaN : points[i].Value;
            }

            /// <summary>The same with the years between two measurements filled in; NaN before the first and after the last.</summary>
            public float Filled(int year)
            {
                int i = year - First;
                return i < 0 || i >= filled.Length ? float.NaN : filled[i];
            }

            /// <summary>The year of the last count that was known in a year: that one, or the last before it in which somebody counted.</summary>
            public int Since(int year)
            {
                int y = Mathf.Clamp(year, First, Last);
                while (y > First && float.IsNaN(Value(y))) y--;
                return y;
            }

            /// <summary>What was known when a forecast was made. (Never a number filled in between two counts: that would know the later one.)</summary>
            public float Now(Cast c) => c.from < First ? float.NaN : Value(Since(c.from));

            internal bool Read(int[] distances)
            {
                // a forecast without a single number says nothing, but for one that says just that
                casts = Array.FindAll(casts ?? Array.Empty<Cast>(), c => c?.mid != null && c.mid.Length > 0 && (c.turns || Array.Exists(c.mid, v => v.HasValue)));
                Units();
                if (points == null || points.Length < 3 || !points[0].HasValue || casts.Length == 0) return false;
                First = (int)points[0].Value;
                filled = new float[points.Length - 1];
                int known = -1;
                bool above = true;
                for (int i = 0; i < filled.Length; i++)
                {
                    float? v = points[i + 1];
                    filled[i] = v ?? float.NaN;
                    if (!v.HasValue) continue;
                    above &= v.Value > 0;
                    if (known < 0) First += i;
                    known = i;
                }

                if (known < 0) return false;
                foreach (Cast c in casts)
                {
                    foreach (float? v in c.mid) above &= !v.HasValue || v.Value > 0;
                    foreach (float? v in c.lo80 ?? c.mid) above &= !v.HasValue || v.Value > 0;
                }

                // the list starts with its first measured year and ends with its last
                int skip = First - (int)points[0].Value;
                Last = First + known - skip;
                filled = new ArraySegment<float>(filled, skip, known - skip + 1).ToArray();
                float?[] own = new float?[filled.Length + 1];
                own[0] = First;
                for (int i = 0; i < filled.Length; i++) own[i + 1] = points[i + 1 + skip];
                points = own;
                for (int i = 1, last = 0; i < filled.Length; i++)
                {
                    if (float.IsNaN(filled[i])) continue;
                    for (int k = last + 1; k < i; k++)
                    {
                        float t = (k - last) / (float)(i - last);
                        filled[k] = above ? filled[last] * Mathf.Pow(filled[i] / filled[last], t) : Mathf.Lerp(filled[last], filled[i], t);
                    }

                    last = i;
                }

                foreach (Cast c in casts)
                {
                    if (c.turns) Turn(c, distances, Now(c), above);
                }

                // a number for each distance that was scored, not for each year
                int far = distances.Length > 1 ? distances[distances.Length - 1] : 0;
                foreach (Cast c in casts)
                {
                    if (c.mid.Length != distances.Length || far <= distances.Length) continue;
                    float now = Now(c);
                    c.mid = Between(c.mid, distances, now, above);
                    c.lo80 = Between(c.lo80, distances, now, above);
                    c.hi80 = Between(c.hi80, distances, now, above);
                    c.lo50 = Between(c.lo50, distances, now, above);
                    c.hi50 = Between(c.hi50, distances, now, above);
                }

                Plain = 0;
                if (!above)
                {
                    float sum = 0;
                    int n = 0;
                    foreach (Cast c in casts)
                    {
                        for (int h = 0; h < c.mid.Length; h++, n++) sum += Mathf.Abs((Get(c.hi80, h) ?? 0) - (Get(c.lo80, h) ?? 0));
                    }

                    Plain = Mathf.Max(1e-6f, sum / Mathf.Max(1, n));
                }

                return true;
            }

            /// <summary>
            /// Finds the lowest point of a forecast that turns. Where the file has no numbers after it, the last ones are held and the range
            /// opens on from there: only so that single grains have somewhere to go before they end. No number is ever told from it.
            /// </summary>
            static void Turn(Cast c, int[] distances, float now, bool above)
            {
                int n = c.mid.Length, last = -1;
                int At(int i) => i < 0 ? 0 : n == distances.Length ? distances[i] : i + 1;
                float Of(float v) => above ? Mathf.Log(Mathf.Clamp(v, 1e-37f, 3e38f), 2) : v;
                float To(float v) => above ? Mathf.Pow(2, v) : v;
                float least = float.IsNaN(now) ? float.PositiveInfinity : now;
                int lowest = -1;
                for (int i = 0; i < n && c.mid[i].HasValue; i++)
                {
                    last = i;
                    if (c.mid[i].Value >= least) continue;
                    least = c.mid[i].Value;
                    lowest = i;
                }

                c.Lost = last < n - 1;
                c.Sure = At(c.Lost ? last : lowest);
                if (!c.Lost) return;
                float from = last >= 0 ? Of(c.mid[last].Value) : float.IsNaN(now) ? 0 : Of(now), since = Mathf.Max(1, At(last));
                float Reach(float?[] a, float usual) => last >= 0 && a != null && last < a.Length && a[last].HasValue ? Of(a[last].Value) - from : usual;
                float[] wide = { Reach(c.lo80, -Unsure), Reach(c.hi80, Unsure), Reach(c.lo50, -0.5f * Unsure), Reach(c.hi50, 0.5f * Unsure) };
                float?[][] all = { new float?[n], new float?[n], new float?[n], new float?[n] };
                float?[][] had = { c.lo80, c.hi80, c.lo50, c.hi50 };
                c.mid = (float?[])c.mid.Clone();
                for (int i = 0; i < n; i++)
                {
                    float opens = Mathf.Min(2, Mathf.Sqrt(At(i) / (last >= 0 ? since : 10f)));
                    for (int k = 0; k < 4; k++) all[k][i] = i <= last ? had[k] != null && i < had[k].Length ? had[k][i] : null : To(from + wide[k] * opens);
                    if (i > last) c.mid[i] = To(from);
                }

                (c.lo80, c.hi80, c.lo50, c.hi50) = (all[0], all[1], all[2], all[3]);
            }

            /// <summary>How wide the grains part in ten years where nothing at all is known, in doublings.</summary>
            const float Unsure = 0.30f;

            static readonly (string word, double each)[] Thousands = { ("trillion ", 1e12), ("billion ", 1e9), ("million ", 1e6), ("thousand ", 1e3) };
            static readonly (string word, string sign)[] Coins = { ("US dollars", "$"), ("international dollars", "$"), ("dollars", "$"), ("British pounds", "\u00A3") };

            /// <summary>"billion dollars of 2025": dollars, a billion in each number.</summary>
            void Units()
            {
                Counted = unit ?? "";
                // the year whose money it is comes first in some
                string bare = Counted.Length > 5 && Counted[4] == ' ' && int.TryParse(Counted.Substring(0, 4), out int _) ? Counted.Substring(5) : Counted;
                foreach ((string word, double each) in Thousands)
                {
                    while (bare.StartsWith(word, StringComparison.Ordinal))
                    {
                        Each *= each;
                        Counted = bare = bare.Substring(word.Length);
                    }
                }

                foreach ((string word, string sign) in Coins)
                {
                    if (Coin.Length > 0 || !bare.StartsWith(word, StringComparison.Ordinal)) continue;
                    Coin = sign;
                    bare = bare.Substring(word.Length);
                }

                // what is said behind a comma or in brackets stands on the card
                foreach (string cut in new[] { ",", " (", " of 20", " of the day" })
                {
                    int i = bare.IndexOf(cut, StringComparison.Ordinal);
                    if (i >= 0) bare = bare.Substring(0, i);
                }

                if (Coin.Length > 0) Per = bare;
                else if (bare.Length > 0 && bare.Length <= 24 && bare[0] != '%' && !bare.Contains("100")) Per = " " + bare;
            }

            /// <summary>
            /// A curve for every year through the numbers known for a few distances, from what was known at the start: between two of
            /// them it never leaves the room between them (slopes after Fritsch and Carlson). In doublings where all is above zero.
            /// </summary>
            static float?[] Between(float?[] few, int[] at, float now, bool above)
            {
                if (few == null) return null;
                List<float> x = new List<float>(), y = new List<float>();
                float Of(float v) => above ? Mathf.Log(Mathf.Clamp(v, 1e-37f, 3e38f), 2) : v;
                if (!float.IsNaN(now))
                {
                    x.Add(0);
                    y.Add(Of(now));
                }

                for (int i = 0; i < few.Length && i < at.Length; i++)
                {
                    if (!few[i].HasValue) continue;
                    x.Add(at[i]);
                    y.Add(Of(few[i].Value));
                }

                int n = x.Count;
                if (n == 0) return few;
                float[] step = new float[n], slope = new float[n];
                for (int i = 0; i + 1 < n; i++) step[i] = (y[i + 1] - y[i]) / (x[i + 1] - x[i]);
                for (int i = 0; i < n; i++)
                {
                    if (n == 1) break;
                    if (i == 0 || i == n - 1) slope[i] = step[i == 0 ? 0 : n - 2];
                    else if (step[i - 1] * step[i] > 0)
                    {
                        float a = x[i] - x[i - 1], b = x[i + 1] - x[i];
                        slope[i] = 3 * (a + b) / ((2 * b + a) / step[i - 1] + (b + 2 * a) / step[i]);
                    }
                }

                float?[] all = new float?[Mathf.RoundToInt(x[n - 1])];
                for (int h = 1, k = 0; h <= all.Length; h++)
                {
                    while (k + 2 < n && h > x[k + 1]) k++;
                    float v = y[0];
                    if (n > 1)
                    {
                        float wide = x[k + 1] - x[k], t = Mathf.Max(0, (h - x[k]) / wide), t2 = t * t, t3 = t2 * t;
                        v = (2 * t3 - 3 * t2 + 1) * y[k] + (t3 - 2 * t2 + t) * wide * slope[k] + (3 * t2 - 2 * t3) * y[k + 1] + (t3 - t2) * wide * slope[k + 1];
                    }

                    all[h - 1] = above ? Mathf.Pow(2, v) : v;
                }

                return all;
            }

            /// <summary>How far a value lies above another, in doublings (or in its own steps where it can fall below zero).</summary>
            public float Doublings(float value, float than) => Plain > 0 ? (value - than) / Plain : Mathf.Log(Mathf.Max(1e-30f, value), 2) - Mathf.Log(Mathf.Max(1e-30f, than), 2);

            /// <summary>The value so many doublings from another.</summary>
            public float Times(float than, float doublings) => Plain > 0 ? than + doublings * Plain : than * Mathf.Pow(2, doublings);

            static float? Get(float?[] a, int i) => a != null && i < a.Length ? a[i] : null;

            internal void Reckon(Func<int, float> total, Func<int, int, float> guess)
            {
                foreach (Cast c in casts)
                {
                    c.Ahead = Mathf.Min(MostAhead, c.mid.Length);
                    while (c.Ahead > 0 && !c.mid[c.Ahead - 1].HasValue) c.Ahead--;
                    int n = c.Ahead + 1;
                    c.Low80 = new float[n];
                    c.Low50 = new float[n];
                    c.Mid = new float[n];
                    c.High50 = new float[n];
                    c.High80 = new float[n];
                    c.Real = new float[n];
                    c.Amount = new float[n];
                    c.RealAmount = new float[n];
                    float now = Now(c), mid = float.IsNaN(now) ? c.mid[0] ?? 1 : now, was = mid;
                    // where nobody counted in the year it was made in, what came runs from the last count before it to the next one
                    int next = c.from;
                    while (next < Last && float.IsNaN(Value(next))) next++;
                    for (int h = 0; h < n; h++)
                    {
                        if (h > 0) mid = c.mid[h - 1] ?? mid;
                        float real = Filled(c.from + h), at = Doublings(mid, was);
                        c.Mid[h] = at;
                        c.Real[h] = float.IsNaN(real) ? float.NaN : c.from + h < next ? Doublings(Filled(next), was) * h / (next - c.from) : Doublings(real, was);
                        c.Amount[h] = Mathf.Max(0, mid * guess(c.from, h));
                        c.RealAmount[h] = float.IsNaN(real) ? c.Amount[h] : Mathf.Max(0, Times(was, c.Real[h]) * total(c.from + h));
                        if (h == 0) continue;
                        c.Low80[h] = Mathf.Min(at, Doublings(Get(c.lo80, h - 1) ?? mid, was));
                        c.High80[h] = Mathf.Max(at, Doublings(Get(c.hi80, h - 1) ?? mid, was));
                        c.Low50[h] = c.lo50 != null ? Mathf.Clamp(Doublings(Get(c.lo50, h - 1) ?? mid, was), c.Low80[h], at) : Mathf.Lerp(at, c.Low80[h], 0.526f);
                        c.High50[h] = c.hi50 != null ? Mathf.Clamp(Doublings(Get(c.hi50, h - 1) ?? mid, was), at, c.High80[h]) : Mathf.Lerp(at, c.High80[h], 0.526f);
                    }
                }
            }

            /// <summary>How fast it changed over the ten years before a forecast, a year: in doublings, or in its own numbers where <paramref name="plain"/>. NaN where too little is known.</summary>
            internal float Pace(int from, bool plain)
            {
                float now = from < First ? float.NaN : Value(Since(from)), then = float.NaN;
                int back = 0;
                for (int k = 5; k <= 15; k++)
                {
                    float v = Value(from - k);
                    if (float.IsNaN(v) || !plain && v <= 0 || back > 0 && Mathf.Abs(k - 10) >= Mathf.Abs(back - 10)) continue;
                    back = k;
                    then = v;
                }

                if (float.IsNaN(now) || back == 0 || !plain && now <= 0) return float.NaN;
                return (plain ? now - then : Mathf.Log(now / then, 2)) / back;
            }

            /// <summary>
            /// What is told by its records alone stands still for years and then leaps a hundredfold. It is drawn climbing to such a leap
            /// over the years before it, never more than so many doublings in one year. Where it ends it is exact.
            /// </summary>
            internal void Climb(Cast c, float most)
            {
                c.Path = c.Real;
                if (Plain > 0) return;
                float beyond = 0; // how far the way lies off reality a year later
                for (int h = c.Real.Length - 1; h > 1; h--)
                {
                    if (float.IsNaN(c.Real[h]) || float.IsNaN(c.Real[h - 1])) continue;
                    float leap = c.Real[h] - c.Real[h - 1] + beyond;
                    beyond = leap - Mathf.Clamp(leap, -most, most);
                    if (beyond == 0) continue;
                    if (c.Path == c.Real) c.Path = (float[])c.Real.Clone();
                    c.Path[h - 1] += beyond;
                }
            }
        }

        /// <summary>A river one can choose: things that are forecast together and scored together.</summary>
        public sealed class Group
        {
            public string id, name, unit;
            /// <summary>The word it stands under in the row of rivers, and the way it is counted, where the same things are counted in two ways.</summary>
            [JsonProperty("short")] public string brief;
            public string title, way;

            /// <summary>What one looks up here, behind a name that other rivers have too ("Canada: output").</summary>
            public string of;

            /// <summary>It has no place in the row: it is found by its things' names, and by the examples that tell of them.</summary>
            public bool aside;

            /// <summary>Its things are told by how high they stand, not by how much they change (shares of all homes).</summary>
            public bool level;

            public int[] distances = Array.Empty<int>();
            public long trials;

            /// <summary>For each distance how many forecasts were tested.</summary>
            public float?[] trialsAt;

            /// <summary>
            /// For each distance: how far off the engine was in the middle, "nothing changes", and "the last pace goes on", percent (or
            /// points: <see cref="missUnit"/>); how often the ranges held; how many of 100 came lower than was said, since 1990.
            /// </summary>
            public float?[] miss, still, trend, inside80, inside50, cameLower;

            /// <summary>Which simple guess was the best one for each distance: "still", "trend", "half" of the trend, or the "usual" pace of all its things.</summary>
            public string[] bestSimple;

            /// <summary>Of a hundred things that were falling and that the rule let rise again so many really did. Empty where too few have ended to tell.</summary>
            public float? comebacks;

            /// <summary>How much nearer the engine came than that best simple guess, percent: on average, and between what and what.</summary>
            public float?[][] betterThanBest;

            public string missUnit;

            /// <summary>It is scored in points of a hundred, not in percent of the number itself.</summary>
            [JsonIgnore] public bool Points => missUnit == "points";

            public Cause[] causes = Array.Empty<Cause>();

            /// <summary>Whether its things add up to a whole (the river is as thick as that whole).</summary>
            public bool? adds;

            /// <summary>The first year, then the whole for every year, where the things are shares of it.</summary>
            public float?[] total;

            [JsonIgnore] public int Index;
            [JsonIgnore] public string Word;

            /// <summary>The ways the same things are counted in, itself among them, in the order of the file.</summary>
            [JsonIgnore] public List<Group> Ways;

            /// <summary>Its things are all counted alike.</summary>
            [JsonIgnore] public bool Alike;

            /// <summary>Its things, the lowest layer of the river first.</summary>
            [JsonIgnore] public readonly List<Strand> Strands = new List<Strand>();

            /// <summary>The years a forecast was made in, and the years the river itself is known for.</summary>
            [JsonIgnore] public int[] Casts;

            [JsonIgnore] public int First, Last;

            /// <summary>Years ahead the forecasts reach, and the years ahead that are told: as far as the tests carry.</summary>
            [JsonIgnore] public int Ahead, Told;

            /// <summary>Its things add up to a whole: the river is as thick as that whole.</summary>
            [JsonIgnore] public bool Adds;

            /// <summary>How far the ranges reach from "nothing changes" in the year that is told, in doublings: three of four forecasts stay within it.</summary>
            [JsonIgnore] public float Reach = 1;

            /// <summary>At least one of its causes is proven by the tests.</summary>
            [JsonIgnore] public bool Proven;

            /// <summary>How thick the river is in each year against its thickest, 0 to 1 (the root of what it carries).</summary>
            [JsonIgnore] public float[] Thick;

            /// <summary>The amount that fills the river at its thickest.</summary>
            [JsonIgnore] public float Most;

            /// <summary>How far a forecast is usually off at the far end, in doublings (half the range that holds eight times out of ten).</summary>
            [JsonIgnore] public float Usual;

            /// <summary>Which simple guess was the best one so many years ahead.</summary>
            string Best(int ahead)
            {
                int i = Nearest(ahead);
                return bestSimple != null && i >= 0 && i < bestSimple.Length && bestSimple[i] != null ? bestSimple[i] : "still";
            }

            /// <summary>The same in words that end a sentence.</summary>
            public string Guess(int ahead)
            {
                string best = Best(ahead);
                return best == "trend" ? "the last ten years go on" : best == "half" ? "half the last ten years' change" : best == "usual" ? "all change alike" : "nothing changes";
            }

            /// <summary>What that guess said of a thing so many years after a forecast; where too little was known for one, that nothing changes.</summary>
            public float Simple(Strand s, Cast c, int ahead)
            {
                string best = Best(ahead);
                float now = s.Now(c), pace = best == "trend" ? c.Pace : best == "half" ? 0.5f * c.Pace : best == "usual" ? c.Usually : 0;
                if (float.IsNaN(pace)) pace = 0;
                return Points || s.Plain > 0 ? now + pace * ahead : now * Mathf.Pow(2, pace * ahead);
            }

            public Cause CauseAt(int i) => i >= 0 && i < causes.Length ? causes[i] : null;

            /// <summary>The last forecast made in a year or before it.</summary>
            public int CastAt(float year)
            {
                int at = 0;
                while (at + 1 < Casts.Length && Casts[at + 1] <= year + 1e-3f) at++;
                return at;
            }

            /// <summary>The place in one of the lists by distance for so many years ahead: the nearest distance that was tried.</summary>
            public int Nearest(int ahead)
            {
                int best = -1;
                for (int i = 0; i < distances.Length; i++)
                {
                    if (best < 0 || Mathf.Abs(distances[i] - ahead) < Mathf.Abs(distances[best] - ahead)) best = i;
                }

                return best;
            }
        }

        /// <summary>What someone said would come.</summary>
        public sealed class Saying
        {
            public string id, who, what, about;
            public int year, until;
            public double? number, actual;

            /// <summary>The number as it was said, where it had to be worked out from words or from another unit ("as much as America").</summary>
            public string told;

            /// <summary>The same in the fewest words, to follow a name and a year.</summary>
            [JsonProperty("short")] public string Brief;

            /// <summary>What it was about, where that is one of the things forecast here.</summary>
            [JsonIgnore] public Strand Strand;

            /// <summary>How far the number lies from what was there when a forecast was made, in doublings, and for how many years ahead it was said. False where there is none, or it was told in another unit.</summary>
            public bool Beside(Cast c, out int ahead, out float off)
            {
                ahead = c == null ? 0 : Mathf.Clamp(until - c.from, 1, c.Ahead);
                off = ahead > 0 && number.HasValue && Strand != null && c.mid[ahead - 1].HasValue ? Strand.Doublings((float)number.Value, Strand.Now(c)) : float.NaN;
                return !float.IsNaN(off) && Mathf.Abs(off - c.Mid[ahead]) < 12;
            }
        }

        /// <summary>A stop of the past: what the engine says it did, and what it did.</summary>
        public sealed class Stop
        {
            public string id, title, why;

            /// <summary>What really stood behind what came, in a sentence.</summary>
            public string really;

            public int year;
            public JToken said, happened, observed;

            /// <summary>What it says with plain values in place of all that was guessed afterwards, by people who knew how it ended.</summary>
            public JToken saidPlain;

            /// <summary>What was measured before and after it: what the two rivers are.</summary>
            public string what;

            /// <summary>What it stopped: matter, living things, knowledge, wealth.</summary>
            public float[] works;

            /// <summary>The change that was predicted, the one that came, and the one predicted without guesses, as shares of the whole (-0.12: an eighth less).</summary>
            [JsonIgnore] public float Said, Happened, Bare;

            [JsonIgnore] public Vector4 Works;

            /// <summary>What it says rests on guesses made afterwards.</summary>
            [JsonIgnore] public bool Hindsight => Mathf.Abs(Said - Bare) > 0.015f;
        }

        /// <summary>How far off a way to say what a stop does was at all of them, in the middle, points.</summary>
        public sealed class Tried
        {
            public float? middleMiss;
            public int of;
        }

        /// <summary>The engine at all stops: with all it was told, without what had been guessed afterwards, and whoever says that nothing happens.</summary>
        public sealed class StopScore
        {
            public Tried engine, withPlainValues, nothingHappens;
        }

        /// <summary>A past forecast worth looking at: a year, a question, and what it teaches.</summary>
        public sealed class Example
        {
            public string id, title, engine, happened, hit, why, lesson;

            /// <summary>In the fewest words: the number the forecast gave ("98% of homes"), what came ("35%"), and what nobody had foreseen, where somebody knows it.</summary>
            public string told, came, unforeseen;

            /// <summary>The same two numbers for the thing it is compared with.</summary>
            public string[] beside;

            public JToken said;
            public int year, until;
            public string[] series = Array.Empty<string>();
            [JsonIgnore] public Group Group;
            [JsonIgnore] public readonly List<Strand> Strands = new List<Strand>();

            /// <summary>What people said then: in words, and those with a number that has a place in the picture.</summary>
            [JsonIgnore] public string Words;

            [JsonIgnore] public readonly List<Saying> Said = new List<Saying>();
        }

        sealed class File
        {
            public string asOf;
            public Group[] groups;
            public Strand[] series;
            public Saying[] said;
            public Stop[] shocks;
            public StopScore shockScore;
            public Example[] examples;
            public Dictionary<string, string> trades;
            public string wealthiest;
        }

        Dictionary<string, string> trades;

        /// <summary>The thing a company or something of the chain belongs to, by its id ("nvidia": chips), or null.</summary>
        public Strand Trade(string id) => id != null && trades != null && trades.TryGetValue(id, out string s) ? Of(s) : null;

        /// <summary>What tells how much the richest own, or null.</summary>
        public Strand Wealthiest { get; private set; }

        public string AsOf { get; private set; }
        public readonly List<Group> Groups = new List<Group>();
        public readonly List<Example> Examples = new List<Example>();
        public readonly List<Saying> Said = new List<Saying>();
        public readonly List<Stop> Stops = new List<Stop>();
        public StopScore OfStops { get; private set; }

        /// <summary>The rivers of the row: of those that count the same things the first one.</summary>
        public readonly List<Group> Row = new List<Group>();

        readonly Dictionary<string, Strand> strands = new Dictionary<string, Strand>(StringComparer.Ordinal), keys = new Dictionary<string, Strand>(StringComparer.Ordinal);

        /// <summary>A thing by its id, or by the end of it that tells it from others: then in the first river of the row that has it.</summary>
        public Strand Of(string id) => id == null ? null : strands.TryGetValue(id, out Strand s) || keys.TryGetValue(id, out s) ? s : null;

        /// <summary>What <see cref="Read"/> gives is shared under this key.</summary>
        public const string ReadKey = "next.read";

        /// <summary>Reads the file. It is by far the longest of the present, and nothing in it needs the land: so it is read first.</summary>
        internal static object Read(string json)
        {
            // a field that comes in another form than it used to is left out: the rest of the book still opens
            string odd = null;
            File f = JsonConvert.DeserializeObject<File>(json, new JsonSerializerSettings
            {
                Converters = { new Lenient() }, NullValueHandling = NullValueHandling.Ignore,
                Error = (_, e) =>
                {
                    odd ??= e.ErrorContext.Path;
                    e.ErrorContext.Handled = true;
                }
            }) ?? new File();
            if (odd != null) Debug.LogWarning($"[Why] {Path}: '{odd}' is not in the form expected and was left out");
            return f;
        }

        internal static NextBook Load(object read, FrontierLand land)
        {
            File f = (File)read;
            NextBook book = new NextBook { AsOf = f.asOf, OfStops = f.shockScore };
            Dictionary<string, Group> groups = new Dictionary<string, Group>(StringComparer.Ordinal);
            f.groups = Array.FindAll(f.groups ?? Array.Empty<Group>(), g => g?.id != null);
            foreach (Group g in f.groups) groups[g.id] = g;
            foreach (Strand s in f.series ?? Array.Empty<Strand>())
            {
                if (s?.group == null || !groups.TryGetValue(s.group, out Group g) || g.Strands.Count >= MostStrands || !s.Read(g.distances ?? Array.Empty<int>())) continue;
                s.Group = g;
                g.Strands.Add(s);
                book.strands[s.id] = s;
            }

            foreach (Group g in f.groups)
            {
                if (g.Strands.Count == 0) continue;
                g.Index = book.Groups.Count;
                g.Word = g.brief ?? Shorten(g.name);
                book.Groups.Add(g);
                book.Reckon(g, land);
                g.Ways = book.Groups.Find(o => o != g && o.brief != null && o.brief == g.brief && o.aside == g.aside && o.way != null && g.way != null)?.Ways;
                if (g.Ways == null)
                {
                    g.Ways = new List<Group>();
                    if (!g.aside) book.Row.Add(g);
                }

                g.Ways.Add(g);
            }

            if (book.Row.Count == 0 && book.Groups.Count > 0) book.Row.Add(book.Groups[0]);
            foreach (bool aside in new[] { false, true })
            {
                foreach (Group g in book.Groups)
                {
                    if (g.aside != aside) continue;
                    foreach (Strand s in g.Strands)
                    {
                        if (!book.keys.ContainsKey(s.Key)) book.keys.Add(s.Key, s);
                    }
                }
            }

            book.trades = f.trades;
            book.Wealthiest = book.Of(f.wealthiest);
            foreach (Example e in f.examples ?? Array.Empty<Example>())
            {
                foreach (string id in e.series ?? Array.Empty<string>())
                {
                    if (book.Of(id) is Strand s) e.Strands.Add(s);
                }

                if (e.Strands.Count == 0) continue;
                e.Group = e.Strands[0].Group;
                book.Examples.Add(e);
            }

            foreach (Saying s in f.said ?? Array.Empty<Saying>())
            {
                s.Strand = book.Of(s.about);
                book.Said.Add(s);
            }

            foreach (Example e in book.Examples) book.Hear(e);
            // shares of the whole or percent: a list with a change of more than one and a half can only be percent
            float most = 0;
            foreach (Stop s in f.shocks ?? Array.Empty<Stop>())
            {
                s.Said = Change(s.said);
                s.Happened = Change(s.happened);
                s.Bare = Change(s.saidPlain);
                foreach (float v in new[] { s.Said, s.Happened }) most = Mathf.Max(most, float.IsNaN(v) ? 0 : Mathf.Abs(v));
            }

            foreach (Stop s in f.shocks ?? Array.Empty<Stop>())
            {
                s.what ??= Measured(s.observed);
                if (most > 1.5f)
                {
                    s.Said *= 0.01f;
                    s.Happened *= 0.01f;
                    s.Bare *= 0.01f;
                }

                s.Works = s.works == null ? new Vector4(1, 0, 0, 0) : Shares(s.works);
                if (!float.IsNaN(s.Said) && !float.IsNaN(s.Happened)) book.Stops.Add(s);
            }

            return book;
        }

        /// <summary>What was said at the time: the example names it by its id, tells it in words, or holds all of it.</summary>
        void Hear(Example e)
        {
            void Add(Saying s)
            {
                if (s == null || e.Said.Contains(s)) return;
                e.Said.Add(s);
                if (!string.IsNullOrEmpty(s.what)) e.Words ??= (s.year == e.year ? "Said then" : "Said in " + s.year) + (string.IsNullOrEmpty(s.who) ? ": " : " by " + s.who + ": ") + s.what;
            }

            foreach (JToken t in e.said is JArray many ? (IEnumerable<JToken>)many : new[] { e.said })
            {
                if (t == null || t.Type == JTokenType.Null) continue;
                if (t.Type == JTokenType.Object)
                {
                    Saying s = t.ToObject<Saying>(JsonSerializer.Create(new JsonSerializerSettings { Converters = { new Lenient() } }));
                    s.Strand = Of(s.about ?? (string)t["series"]) ?? (e.Strands.Count == 1 ? e.Strands[0] : null);
                    if (s.year == 0) s.year = e.year;
                    if (s.until == 0) s.until = e.until;
                    Add(s);
                    continue;
                }

                string words = t.ToString();
                Saying known = Said.Find(x => x.id == words);
                if (known != null) Add(known);
                else if (words.Length > 0) e.Words ??= "Said then: " + words;
            }

            // someone else's word about one of its things, given in the same years
            foreach (Saying s in Said)
            {
                if (s.Strand != null && e.Strands.Contains(s.Strand) && Mathf.Abs(s.year - e.year) <= 3) Add(s);
            }
        }

        /// <summary>Texts that come as an object, and counts that come as a list: the words inside, the sum.</summary>
        sealed class Lenient : JsonConverter
        {
            static readonly string[] inside = { "text", "says", "what", "words", "name", "title" };

            public override bool CanWrite => false;
            public override bool CanConvert(Type type) => type == typeof(string) || type == typeof(long);
            public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();

            public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
            {
                JToken t = JToken.Load(reader);
                if (type == typeof(long))
                {
                    double sum = 0;
                    foreach (JToken v in t is JArray list ? (IEnumerable<JToken>)list : new[] { t }) sum += v.Type == JTokenType.Integer || v.Type == JTokenType.Float ? v.Value<double>() : 0;
                    return (long)sum;
                }

                if (t is JObject o)
                {
                    foreach (string key in inside)
                    {
                        if (o[key]?.Type == JTokenType.String) return (string)o[key];
                    }

                    return null;
                }

                return t.Type == JTokenType.Null ? null : t is JArray ? null : t.Type == JTokenType.String ? (string)t : t.ToString();
            }
        }

        /// <summary>What the main measurement of a stop was made on, where the file lists all of them.</summary>
        static string Measured(JToken observed)
        {
            JToken first = null;
            foreach (JToken t in observed as JArray ?? new JArray())
            {
                if (t.Type != JTokenType.Object) continue;
                first ??= t;
                if ((bool?)t["main"] == true) return (string)t["what"];
            }

            return (string)first?["what"];
        }

        /// <summary>A change as the file has it: a number, or a number inside an object.</summary>
        static float Change(JToken t)
        {
            if (t == null) return float.NaN;
            if (t.Type == JTokenType.Object) t = t["change"] ?? t["value"] ?? t["mid"];
            return t == null || t.Type != JTokenType.Float && t.Type != JTokenType.Integer ? float.NaN : t.Value<float>();
        }

        // ------------------------------------------------------------------ names

        /// <summary>A name's first part, where it goes on ("Work in the United States": Work).</summary>
        static string Shorten(string name)
        {
            foreach (string cut in new[] { " in ", " of ", ": ", ", ", " (", " & " })
            {
                int i = name.IndexOf(cut, StringComparison.Ordinal);
                if (i > 2) name = name.Substring(0, i);
            }

            return name;
        }

        /// <summary>What all names of a group begin or end with says nothing in a list of them: it is left out.</summary>
        static void Name(Group g)
        {
            List<Strand> all = g.Strands;
            int head = 0, tail = 0;
            if (all.Count > 2)
            {
                string[][] words = new string[all.Count][];
                int least = int.MaxValue;
                for (int i = 0; i < words.Length; i++)
                {
                    words[i] = all[i].name.Split(' ');
                    least = Mathf.Min(least, words[i].Length);
                }

                bool Same(Func<string[], string> at)
                {
                    foreach (string[] w in words)
                    {
                        if (at(w) != at(words[0])) return false;
                    }

                    return true;
                }

                while (head < least - 1 && Same(w => w[head])) head++;
                while (tail < least - 1 - head && Same(w => w[w.Length - 1 - tail])) tail++;
            }

            foreach (Strand s in all)
            {
                if (s.brief != null)
                {
                    s.Word = s.brief;
                    continue;
                }

                string[] w = s.name.Split(' ');
                string name = string.Join(" ", w, head, w.Length - head - tail).Trim(' ', ':', ',');
                if (name.Length > 16)
                {
                    foreach (string cut in new[] { " & ", ", ", " (", ": " })
                    {
                        int i = name.IndexOf(cut, StringComparison.Ordinal);
                        if (i > 3) name = name.Substring(0, i);
                    }
                }

                s.Word = Cut(name.Length > 0 ? char.ToUpperInvariant(name[0]) + name.Substring(1) : s.name);
            }

            // two of the same name keep all of it
            foreach (Strand s in all)
            {
                foreach (Strand t in all)
                {
                    if (s == t || s.Word != t.Word || s.name == t.name) continue;
                    s.Word = Cut(s.name);
                    t.Word = Cut(t.name);
                }
            }
        }

        static readonly string[] Turns = { " in ", " of ", " per ", " for ", " with ", " from ", " at ", " on ", " to ", " by " };

        /// <summary>A name that is too long for the end of an arm goes as far as it can stand alone ("Dollar billionaires in the world"), else as far as its last whole word.</summary>
        static string Cut(string name)
        {
            const int most = 28;
            if (name.Length <= most) return name;
            int end = -1;
            foreach (string turn in Turns) end = Mathf.Max(end, name.LastIndexOf(turn, most, StringComparison.Ordinal));
            if (end < 6) end = name.LastIndexOf(' ', most);
            return name.Substring(0, end > 5 ? end : most).TrimEnd(' ', ',', ':', '&');
        }

        // ------------------------------------------------------------------ the river

        void Reckon(Group g, FrontierLand land)
        {
            Name(g);
            foreach (Strand s in g.Strands)
            {
                s.Works = Shares(s.works);
                s.Tier = Largest(s.Works);
                s.Tint = Tiers(s.Tier);
                // "land.USA" and "USA.output" are the same land
                foreach (string part in s.id.Split('.'))
                {
                    if (s.Zone < 0 && land != null) s.Zone = land.ZoneOf(part);
                }
            }

            // matter lies at the bottom, life runs over it, mind on top; inside each what is expected to grow lies above what is not
            g.Proven = Array.Exists(g.causes ?? Array.Empty<Cause>(), c => c != null && c.Proven);
            g.Told = Tells(g);
            Dictionary<Strand, float> level = new Dictionary<Strand, float>();
            for (int i = 0; i < g.Strands.Count; i++) g.Strands[i].Rank = i;
            foreach (Strand s in g.Strands)
            {
                float grows = 0;
                int n1 = 0;
                foreach (Cast c in s.casts)
                {
                    float now = s.Now(c);
                    if (c.turns || g.Told > c.mid.Length || !c.mid[g.Told - 1].HasValue || float.IsNaN(now)) continue;
                    grows += Mathf.Clamp(s.Doublings(c.mid[g.Told - 1].Value, now), -8, 8);
                    n1++;
                }

                level[s] = 100 * s.Tier + (n1 > 0 ? grows / n1 : 0) + s.Rank * 1e-4f;
            }

            g.Strands.Sort((a, b) => level[a].CompareTo(level[b]));

            SortedSet<int> years = new SortedSet<int>();
            g.First = int.MaxValue;
            g.Last = int.MinValue;
            for (int i = 0; i < g.Strands.Count; i++)
            {
                Strand s = g.Strands[i];
                s.Index = i;
                g.First = Mathf.Min(g.First, s.First);
                g.Last = Mathf.Max(g.Last, s.Last);
                foreach (Cast c in s.casts) years.Add(c.from);
            }

            g.Casts = new int[years.Count];
            years.CopyTo(g.Casts);
            g.First = Mathf.Max(g.First, g.Last - MostYears + 1);
            bool same = g.Alike = true;
            foreach (Strand s in g.Strands)
            {
                g.Alike &= s.unit == g.Strands[0].unit;
                same &= s.unit == g.Strands[0].unit && s.Plain <= 0;
            }

            bool adds = g.Adds = same && (g.adds ?? !(g.unit ?? "").Contains(" per "));

            int n = g.Last - g.First + 1;
            float[] whole = new float[n];
            bool shares = adds && g.total != null && g.total.Length > 2 && g.total[0].HasValue;
            for (int i = 0; i < n; i++) whole[i] = shares ? Whole(g.total, g.First + i) : 1;
            if (!adds)
            {
                // things that do not add up lie side by side, all of a size, and the river is as thick in every year
                foreach (Strand s in g.Strands) s.Reckon(_ => 1, (_, __) => 1);
                foreach (Strand s in g.Strands)
                {
                    foreach (Cast c in s.casts)
                    {
                        for (int h = 0; h < c.Amount.Length; h++) c.Amount[h] = c.RealAmount[h] = 1;
                    }
                }
            }
            else
            {
                // what one could know of the whole's growth in a year is the growth until then
                float Guess(int from, int h)
                {
                    if (!shares) return 1;
                    int i = Mathf.Clamp(from - g.First, 0, n - 1), back = Mathf.Max(0, i - 20);
                    float pace = i > back ? Mathf.Log(whole[i] / whole[back]) / (i - back) : 0;
                    return whole[i] * Mathf.Exp(pace * h) * 0.01f;
                }

                float Total(int year) => shares ? whole[Mathf.Clamp(year - g.First, 0, n - 1)] * 0.01f : 1;
                foreach (Strand s in g.Strands) s.Reckon(Total, Guess);
            }

            // how fast things had changed until each forecast: the simple guesses the headline counts against
            foreach (int from in g.Casts)
            {
                List<float> paces = new List<float>();
                List<Cast> made = new List<Cast>();
                foreach (Strand s in g.Strands)
                {
                    float pace = s.Pace(from, g.Points || s.Plain > 0);
                    if (!float.IsNaN(pace)) paces.Add(pace);
                    foreach (Cast c in s.casts)
                    {
                        if (c.from != from) continue;
                        c.Pace = pace;
                        made.Add(c);
                    }
                }

                paces.Sort();
                if (paces.Count == 0) continue;
                foreach (Cast c in made) c.Usually = 0.5f * (paces[(paces.Count - 1) / 2] + paces[paces.Count / 2]);
            }

            float[] sum = new float[n];
            float[][] amount = new float[g.Strands.Count][];
            for (int k = 0; k < amount.Length; k++)
            {
                amount[k] = new float[n];
                // what one began to measure later joins the river little by little, the slower the longer ago that was
                int since = Mathf.Max(0, g.Strands[k].First - g.First);
                float joins = since > 0 ? 5 + 0.35f * (g.Last - g.Strands[k].First) : 0;
                for (int i = 0; i < n; i++)
                {
                    // where the measuring ends the thing does not: it stays for a while, then leaves little by little
                    int over = g.First + i - g.Strands[k].Last;
                    float v = g.Strands[k].Filled(over > 0 ? g.Strands[k].Last : g.First + i);
                    if (float.IsNaN(v)) continue;
                    float in01 = joins > 0 ? Mathf.SmoothStep(0, 1, (i - since + 1) / joins) : 1;
                    if (over > 0) in01 *= 1 - Mathf.SmoothStep(0, 1, (over - Stays) / Leaves);
                    sum[i] += amount[k][i] = in01 * (adds ? Mathf.Max(0, v * (shares ? whole[i] * 0.01f : 1)) : 1);
                }
            }

            g.Most = 1e-9f;
            foreach (float v in sum) g.Most = Mathf.Max(g.Most, v);
            g.Thick = new float[n];
            for (int i = 0; i < n; i++) g.Thick[i] = adds ? Mathf.Sqrt(sum[i] / g.Most) : 1;
            for (int k = 0; k < amount.Length; k++)
            {
                g.Strands[k].From = new float[n];
                g.Strands[k].To = new float[n];
            }

            for (int i = 0; i < n; i++)
            {
                float below = 0;
                for (int k = 0; k < amount.Length; k++)
                {
                    g.Strands[k].From[i] = Slice(below / Mathf.Max(1e-9f, sum[i]));
                    below += amount[k][i];
                    g.Strands[k].To[i] = Slice(below / Mathf.Max(1e-9f, sum[i]));
                }
            }

            g.Ahead = 1;
            List<float> usual = new List<float>(), reach = new List<float>();
            foreach (Strand s in g.Strands)
            {
                s.At = new Cast[g.Casts.Length];
                foreach (Cast c in s.casts)
                {
                    s.At[Array.IndexOf(g.Casts, c.from)] = c;
                    g.Ahead = Mathf.Max(g.Ahead, c.Ahead);
                    if (c.Ahead == 0 || c.Lost) continue;
                    usual.Add(0.5f * (c.High80[c.Ahead] - c.Low80[c.Ahead]));
                    int told = Mathf.Min(g.Told, c.Ahead);
                    reach.Add(Mathf.Max(Mathf.Abs(c.High80[told]), Mathf.Abs(c.Low80[told])));
                }
            }

            usual.Sort();
            g.Usual = usual.Count > 0 ? Mathf.Max(1e-4f, usual[usual.Count / 2]) : 1;
            reach.Sort();
            g.Reach = reach.Count > 0 ? Mathf.Max(0.02f, reach[reach.Count * 3 / 4]) : 1;
            foreach (Strand s in g.Strands)
            {
                foreach (Cast c in s.casts) s.Climb(c, Mathf.Max(Leap, 0.5f * g.Usual));
            }
        }

        /// <summary>Years ahead told of a river: ten, where the tests went as far, else the farthest that has forecasts.</summary>
        static int Tells(Group g)
        {
            int told = 0, first = 0;
            foreach (int d in g.distances)
            {
                bool any = g.Strands.Exists(s => Array.Exists(s.casts, c => d <= c.mid.Length && c.mid[d - 1].HasValue));
                if (!any) continue;
                if (first == 0) first = d;
                if (d <= MostTold) told = Mathf.Max(told, d);
            }

            return told > 0 ? told : first > 0 ? first : 1;
        }

        /// <summary>No forecast is told farther ahead than this many years: beyond them there are too few tests.</summary>
        const int MostTold = 10;

        static float Whole(float?[] total, int year)
        {
            int i = Mathf.Clamp(year - (int)total[0].Value + 1, 1, total.Length - 1);
            while (i > 1 && !total[i].HasValue) i--;
            return total[i] ?? 1;
        }

        /// <summary>Doublings in one year that are drawn as they came; what grows faster is one of the few that leap from record to record.</summary>
        const float Leap = 1.2f;

        /// <summary>Years a thing stays in the river after it was measured last, and years it takes to leave.</summary>
        const float Stays = 8, Leaves = 14;

        /// <summary>The angle below which a share of a disc's area lies, -π/2 at its foot to π/2 at its top.</summary>
        static float Slice(float share)
        {
            float want = Mathf.Clamp01(share) * Mathf.PI, lo = -0.5f * Mathf.PI, hi = 0.5f * Mathf.PI;
            for (int i = 0; i < 24; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (0.5f * Mathf.PI + mid + Mathf.Sin(mid) * Mathf.Cos(mid) < want) lo = mid;
                else hi = mid;
            }

            return 0.5f * (lo + hi);
        }

        /// <summary>Nothing said: what people know and decide.</summary>
        static Vector4 Shares(float[] works)
        {
            if (works == null || works.Length < 3) return new Vector4(0, 0, 1, 0);
            Vector4 w = new Vector4(Mathf.Max(0, works[0]), Mathf.Max(0, works[1]), Mathf.Max(0, works[2]), works.Length > 3 ? Mathf.Max(0, works[3]) : 0);
            float sum = w.x + w.y + w.z + w.w;
            return sum > 1e-6f ? w / sum : new Vector4(0, 0, 1, 0);
        }

        static int Largest(Vector4 w) => w.w >= w.x && w.w >= w.y && w.w >= w.z ? 3 : w.x >= w.y && w.x >= w.z ? 0 : w.y >= w.z ? 1 : 2;

        static Color Tiers(int tier) => tier == 3 ? FrontierLaw.Capital : tier == 0 ? GraphStyle.Matter : tier == 1 ? GraphStyle.Life : GraphStyle.Humans;
    }
}
