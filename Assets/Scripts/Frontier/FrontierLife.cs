using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Why.Frontier
{
    /// <summary>A way up someone can take. Each has a price: time, risk, privacy, a loan, years, a homeland.</summary>
    public enum Way
    {
        None, Save, Build, Seen, Home, Study, Move
    }

    /// <summary>The rates lives run on (Tools/frontier/build_you.py): each with its kind (measured, derived, fitted, judged, assumed) and its source.</summary>
    public sealed class LifeRates
    {
        public const string Path = "Data/frontier/you";

        public sealed class Rate
        {
            public double[] v;
            public string kind, source, url, date, how;
        }

        public sealed class Fall
        {
            public string name, unit, period, source, url;
            public double odds;
        }

        public sealed class Tier
        {
            public double from, happiness, fear, freedom;
        }

        public sealed class Fame
        {
            public string kind, source;
            public List<Tier> tiers;
        }

        public sealed class Bench
        {
            public string label, source;
            public int years;
            public double[][] matrix;
        }

        public Dictionary<string, Rate> rates;
        public Dictionary<string, double> move;
        public Dictionary<string, Fall> falls;
        public Fame fame;
        public Bench bench;

        public static LifeRates Load(string json) => JsonConvert.DeserializeObject<LifeRates>(json);

        public double[] All(string key) => rates[key].v;
        public double One(string key, int i = 0) => rates[key].v[i];

        /// <summary>A line through knots, read at x; flat beyond its ends.</summary>
        public static double Line(double[] xs, double[] ys, double x)
        {
            if (x <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++)
            {
                if (x < xs[i]) return ys[i - 1] + (ys[i] - ys[i - 1]) * (x - xs[i - 1]) / (xs[i] - xs[i - 1]);
            }

            return ys[Math.Min(xs.Length, ys.Length) - 1];
        }

        /// <summary>The share of take-home pay that stays, at a yearly income before taxes (in US amounts).</summary>
        public double Stays(double income) => One("staysScale", 1) + One("staysScale") * Line(All("splitIncome"), All("splitStays"), income);

        /// <summary>Of what is spent, the share that moves away from something feared.</summary>
        public double FearShare(double income) => Line(All("splitIncome"), All("splitFear"), income);

        /// <summary>What taxes leave of an income (in US amounts).</summary>
        public double AfterTax(double income)
        {
            double[] x = All("splitIncome"), y = All("afterTax");
            int last = x.Length - 1;
            return income <= x[last] ? Line(x, y, income) : y[last] + (y[last + 1] - y[last]) * Math.Min(1, (income - x[last]) / (1e6 - x[last]));
        }

        /// <summary>Share of the world's people whom more others follow.</summary>
        public double WatchedMore(double followers)
        {
            double[] x = All("watchedBy"), y = All("watchedMore");
            if (followers <= 0) return y[0];
            for (int i = 1; i < x.Length; i++)
            {
                if (followers >= x[i]) continue;
                // a straight line between counts of ten, as the counts fall
                double a = Math.Log(1 + x[i - 1]), b = Math.Log(1 + x[i]), k = (Math.Log(1 + followers) - a) / (b - a);
                return Math.Exp(Math.Log(y[i - 1]) + (Math.Log(Math.Max(y[i], 1e-9)) - Math.Log(y[i - 1])) * k);
            }

            return 1e-9;
        }

        /// <summary>What a typical life owned at an age, against what it owns at 40.</summary>
        public double Past(double age) => Line(All("pastAge"), All("pastOwn"), age);

        /// <summary>Of those who are alive at an age, the share still alive some years later.</summary>
        public double Alive(double age, double years)
        {
            double[] at = All("aliveAge"), left = All("alive");
            return age + years >= at[at.Length - 1] + 4 ? 0 : Math.Min(1, Line(at, left, age + years) / Math.Max(1e-4, Line(at, left, age)));
        }
    }

    /// <summary>Where the lives start: what the viewer said, and what was guessed from it.</summary>
    public struct LifeStart
    {
        /// <summary>Years; dollars owned less owed; people who follow them; dollars earned a year before taxes.</summary>
        public double Age, Wealth, Followers, Income;

        /// <summary>Temper, 0 to 1: looks ahead, bold, on guard.</summary>
        public double Ahead, Bold, Guard;

        /// <summary>The share of take-home pay that stays.</summary>
        public double Stays;

        /// <summary>How much of what is usually spent against fears (insurance, repairs, care) is given up: 0 none, 1 all of it.</summary>
        public double Bare;

        public Way Way;

        /// <summary>Amounts of money in this land against the United States, where the rates were measured.</summary>
        public double Scale;

        /// <summary>Pay in the richer land against here, for the same work.</summary>
        public double Move;

        /// <summary>
        /// What is known of the kind of work, all 0 where nothing is: how much faster than usual its pay grows a year (a part of one), and the
        /// odds a year, on top of everybody's, that it is gone for good.
        /// </summary>
        public double Drift, Wears;

        /// <summary>The pay comes from something owned, which changes by this much for good in a year (a standard deviation of its logarithm): no boss, no retirement. 0: from work.</summary>
        public double Swing;
    }

    /// <summary>
    /// Lives like yours, run year by year on what was measured of such lives: pay that grows with age and swings, layoffs, illness, divorce,
    /// an inheritance, markets that rise and fall, a home, a company that opens and may close, followers. Thousands give the odds; a hundred of
    /// them, spread evenly through the thousands, are shown. The same life meets the same luck whatever is chosen, so what changes, changes
    /// because of the choice. Touches nothing of Unity: runs on any thread.
    /// </summary>
    public sealed class FrontierLife
    {
        /// <summary>How many are shown, and how many years they run (2026 to 2050).</summary>
        public const int Hundred = 100, Horizon = 24;

        const int Row = Horizon + 1;

        public readonly int Lives;

        /// <summary>The lives that are shown, each one of the thousands.</summary>
        public readonly int[] Shown = new int[Hundred];

        /// <summary>How many years each of the hundred has left: as many are gone by any year as die by that age (most live past the horizon).</summary>
        public readonly float[] Left = new float[Hundred];

        readonly LifeRates rates;
        readonly float[] own, seen, pay, spare, lost;
        readonly bool[] on;
        readonly int[] order;
        readonly float[] key;

        // the rates, resolved once
        readonly double[] payAge, payGrow, hospital, giftFrom, giftOdds, giftSize, tierFrom, tierOdds, seenFrom, seenPay, home, study, swing, spread, splitIncome, splitStays, taxLeft;

        /// <summary>For each year of a company's life: the odds that it closes, before its luck bends them; and the middle luck of those that start.</summary>
        readonly double[] closes = new double[Row + 1];

        readonly double firmMiddle, firmSorts;
        readonly double retire, pension, layoff, layoffCut, displaced, displacedBack, displacedLasting, hospitalCut, bill, billSize, divorce, divorceKeeps, married,
            gift, giftSpread, ownStocks, stocks, stocksSwing, mix, mixSwing, cash, debt, homeHalf, homeBuy, firmStart, firmSpread, firmWorth, firmTakes,
            firmCost, firmLean, seenSpread, seenHours, seenStops, staysScale, staysLeast, spendsOn, bare;

        public FrontierLife(LifeRates r, int lives)
        {
            rates = r;
            Lives = lives;
            own = new float[lives * Row];
            seen = new float[lives * Row];
            pay = new float[lives * Row];
            spare = new float[lives * Row];
            lost = new float[lives];
            on = new bool[lives * Row];
            order = new int[lives];
            key = new float[lives];
            payAge = r.All("payAge");
            payGrow = r.All("payGrow");
            hospital = r.All("hospital");
            giftFrom = r.All("giftFrom");
            giftOdds = r.All("giftOdds");
            giftSize = r.All("giftSize");
            tierFrom = r.All("tierFrom");
            tierOdds = r.All("tierOdds");
            seenFrom = r.All("seenFrom");
            seenPay = r.All("seenPay");
            home = r.All("home");
            study = r.All("study");
            swing = r.All("paySwing");
            spread = r.All("staysSpread");
            splitIncome = r.All("splitIncome");
            splitStays = r.All("splitStays");
            taxLeft = r.All("afterTax");
            staysScale = r.One("staysScale");
            staysLeast = r.One("staysScale", 1);
            spendsOn = r.One("spendsOn");
            bare = r.One("bare");
            retire = r.One("retire");
            pension = r.One("retire", 1);
            layoff = r.One("layoff");
            layoffCut = r.One("layoffCut");
            displaced = r.One("displaced");
            displacedBack = r.One("displacedBack");
            displacedLasting = r.One("displacedLasting");
            hospitalCut = r.One("hospitalCut");
            bill = r.One("bill");
            billSize = r.One("billSize");
            divorce = r.One("divorce");
            divorceKeeps = r.One("divorceKeeps");
            married = r.One("married");
            gift = r.One("gift");
            giftSpread = r.One("giftSpread");
            ownStocks = r.One("ownStocks");
            stocks = r.One("stocks");
            stocksSwing = r.One("stocksSwing");
            mix = r.One("mix");
            mixSwing = r.One("mixSwing");
            cash = r.One("cash");
            debt = r.One("debt");
            homeHalf = r.One("homeHalf");
            homeBuy = r.One("homeBuy");
            firmStart = r.One("firmStart");
            firmSpread = r.One("firmSpread");
            firmWorth = r.One("firmWorth");
            firmTakes = r.One("firmWorth", 1);
            firmCost = r.One("firmCost");
            firmLean = r.One("firmCost", 1);
            seenSpread = r.One("seenSpread");
            seenHours = r.One("seenHours");
            seenStops = r.One("seenStops");
            firmSorts = r.One("firmSorts");
            firmMiddle = Companies(r.All("openYears"), r.All("open"), r.One("firmOver"));
        }

        /// <summary>
        /// Companies differ in luck, and the small ones close first. Finds, for each year, the odds of closing that leave as many open as were
        /// counted, and the middle size (steps of the spread above or below a million) that leaves the counted share of the seven-year-olds over it.
        /// </summary>
        double Companies(double[] years, double[] open, double over)
        {
            const int n = 81;
            double[] left = new double[n];
            double all = 0, middle = 0;
            for (int i = 0; i < n; i++) all += left[i] = Math.Exp(-0.5 * Math.Pow((i - 40) / 10.0, 2));
            for (int i = 0; i < n; i++) left[i] /= all;
            for (int y = 1; y <= Row; y++)
            {
                double want = y > 20 ? 0.94 : LifeRates.Line(years, open, y) / LifeRates.Line(years, open, y - 1);
                double lo = 0, hi = 2, now = 0;
                for (int i = 0; i < n; i++) now += left[i];
                for (int k = 0; k < 40; k++)
                {
                    double mid = 0.5 * (lo + hi), stay = 0;
                    for (int i = 0; i < n; i++) stay += left[i] * (1 - Closes(mid, (i - 40) / 10.0));
                    if (stay > want * now) lo = mid;
                    else hi = mid;
                }

                closes[y] = lo;
                for (int i = 0; i < n; i++) left[i] *= 1 - Closes(lo, (i - 40) / 10.0);
                if (y != 7) continue;
                double above = 0;
                now = 0;
                for (int i = 0; i < n; i++) now += left[i];
                for (int i = n - 1; i >= 0; i--)
                {
                    above += left[i];
                    if (above < over * now) continue;
                    middle = (i - 40 + (above - over * now) / left[i] - 0.5) / 10.0;
                    break;
                }
            }

            return middle;
        }

        double Closes(double odds, double luck) => Math.Min(0.95, odds * Math.Exp(-firmSorts * luck));

        // ---------------------------------------------------------------- what the lives say

        /// <summary>What a life owns after some years, in steps (<see cref="FrontierLaw.Money(double)"/>).</summary>
        public float Own(int life, float years) => Read(own, life, years);

        /// <summary>Its followers, in steps.</summary>
        public float Seen(int life, float years) => Read(seen, life, years);

        /// <summary>Whether the way chosen still holds: the company open, the money staying, the crowd growing.</summary>
        public bool On(int life, float years) => on[life * Row + (int)Math.Round(Math.Min(Horizon, Math.Max(0, years)))];

        static float Read(float[] of, int life, float years)
        {
            years = Math.Min(Horizon, Math.Max(0, years));
            int y = Math.Min(Horizon - 1, (int)years), k = life * Row + y;
            return of[k] + (of[k + 1] - of[k]) * (years - y);
        }

        /// <summary>The share of the lives that own at least this (steps) after some years.</summary>
        public double Share(float years, float steps)
        {
            int n = 0;
            for (int i = 0; i < Lives; i++) n += Own(i, years) >= steps ? 1 : 0;
            return n / (double)Lives;
        }

        /// <summary>The share that ever owns this much by a year, while they live.</summary>
        public double Ever(float years, float steps)
        {
            int n = 0, last = (int)Math.Round(Math.Min(Horizon, Math.Max(0, years)));
            for (int i = 0; i < Lives; i++)
            {
                double luck = Luck(i);
                for (int y = 0; y <= last && still[y] > luck; y++)
                {
                    if (own[i * Row + y] < steps) continue;
                    n++;
                    break;
                }
            }

            return n / (double)Lives;
        }

        /// <summary>The share that has at least this many followers (steps) after some years.</summary>
        public double SeenShare(float years, float steps)
        {
            int n = 0;
            for (int i = 0; i < Lives; i++) n += Seen(i, years) >= steps ? 1 : 0;
            return n / (double)Lives;
        }

        /// <summary>The share whose way still holds after some years.</summary>
        public double OnShare(float years)
        {
            int n = 0;
            for (int i = 0; i < Lives; i++) n += On(i, years) ? 1 : 0;
            return n / (double)Lives;
        }

        /// <summary>What the life in the middle (or at another share) owns after some years, in steps.</summary>
        public float Middle(int years, float share = 0.5f, bool onlyOn = false)
        {
            int n = 0;
            for (int i = 0; i < Lives; i++)
            {
                if (onlyOn && !on[i * Row + years]) continue;
                key[n++] = own[i * Row + years];
            }

            if (n == 0) return 0;
            Array.Sort(key, 0, n);
            return key[Math.Min(n - 1, (int)(share * n))];
        }

        double Stays(double income) => staysLeast + staysScale * LifeRates.Line(splitIncome, splitStays, income);

        double AfterTax(double income)
        {
            int last = splitIncome.Length - 1;
            return income <= splitIncome[last] ? LifeRates.Line(splitIncome, taxLeft, income)
                : taxLeft[last] + (taxLeft[last + 1] - taxLeft[last]) * Math.Min(1, (income - splitIncome[last]) / (1e6 - splitIncome[last]));
        }

        // ---------------------------------------------------------------- running them

        /// <summary>Runs every life from one start, and picks the hundred to show.</summary>
        public void Run(in LifeStart start)
        {
            for (int i = 0; i < Lives; i++) Live(i, (uint)i, start);
            Choose();
            for (int y = 0; y < Row; y++) still[y] = rates.Alive(start.Age, y);
            for (int h = 0; h < Hundred; h++)
            {
                double luck = Luck(h);
                int y = 1;
                while (y <= Horizon && still[y] > luck) y++;
                Left[h] = y > Horizon ? float.PositiveInfinity : (float)(y - 1 + (still[y - 1] - luck) / Math.Max(1e-6, still[y - 1] - still[y]));
            }
        }

        /// <summary>A life's place among those who live the shortest (1) to the longest (0), spread evenly over any row of them.</summary>
        static double Luck(int i) => (i * 0.7548776662466927 + 0.5) % 1.0;

        readonly double[] still = new double[Row];

        /// <summary>Runs lives that each start in their own place (the checks against surveys).</summary>
        public void RunEach(Func<int, LifeStart> start, uint luck)
        {
            for (int i = 0; i < Lives; i++) Live(i, luck + (uint)i, start(i));
        }

        /// <summary>Dollars earned in a year of a life, before taxes.</summary>
        public double Pay(int life, int years) => pay[life * Row + years];

        /// <summary>Dollars a life has besides its home and its company in a year: what can lie in shares.</summary>
        public double Free(int life, int years) => spare[life * Row + years];

        /// <summary>The first year in which a life lost its work and never got as good a one back, or infinity.</summary>
        public float Lost(int life) => lost[life];

        /// <summary>
        /// The hundred: one from each hundredth of the lives by what they own after ten years, and within it by what they own after twenty, so
        /// that a count of them is a percentage of the thousands in either year.
        /// </summary>
        void Choose()
        {
            const int near = 10, far = 20;
            for (int i = 0; i < Lives; i++)
            {
                order[i] = i;
                key[i] = own[i * Row + near];
            }

            Array.Sort(key, order);
            int each = Lives / Hundred;
            for (int h = 0; h < Hundred; h++)
            {
                int from = h * each;
                for (int k = 0; k < each; k++) key[from + k] = own[order[from + k] * Row + far];
                Array.Sort(key, order, from, each);
                double at = (h * 0.6180339887498949 + 0.5) % 1.0;
                Shown[h] = order[from + Math.Min(each - 1, (int)(at * each))];
            }
        }

        // every chance of a life has its own place in the row of its luck
        const uint HasHome = 1, Invests = 2, Married = 3, Lasts = 10, Passes = 11, Market = 12, House = 13, LaidOff = 14, Gone = 15, Back = 16, Ill = 17, Bill = 18,
            BillSize = 19, Split = 20, Gift = 21, GiftSize = 22, Buys = 23, Starts = 24, Size = 25, ClosesAt = 26, Climbs = 27, Crowd = 28, Finishes = 29, Earns = 30, Keeps = 31, Stops = 32, Year = 33, Turns = 34;

        /// <summary>One life from its start to the horizon.</summary>
        void Live(int at, uint life, in LifeStart s)
        {
            double k = Math.Max(1e-3, s.Scale), age = s.Age, wage = s.Income, has = s.Wealth, crowd = Math.Max(0, s.Followers);
            // the guarded carry less risk into everything, and are hurt less by what falls
            double bold = Clamp(s.Bold * (1.15 - 0.45 * s.Guard)), soft = (1.15 - 0.45 * s.Guard) * (1 + bare * s.Bare);
            double staysMore = s.Stays - Stays(s.Income / k) + spread[0] * Normal(life, 0, Keeps);
            if (s.Way == Way.Save) staysMore += SaveMore;

            // what they have already: a home for those who own as much as owners do, stocks for a little over half
            double house = 0, loan = 0, loan0 = 0;
            double ground = has / (k * 100000);
            if (age >= 25 && has > 0 && Chance(life, 0, HasHome) < Clamp(0.45 + 0.42 * Math.Log10(Math.Max(1e-6, ground)) + 0.42))
            {
                double e = homeHalf * has * Math.Pow(Math.Max(1, has / (k * 450000)), -0.4);
                house = e / 0.6;
                loan = loan0 = house - e;
            }

            bool invests = s.Way == Way.Save || Chance(life, 0, Invests) < Clamp(ownStocks + 0.30 * Math.Log10(Math.Max(0.02, ground)) + 0.1);
            bool wed = Chance(life, 0, Married) < married;
            double firm = 0, firmLuck = 0, cut = 0, heal = 0;
            int firmAge = -1;
            bool degree = false, moved = false, posts = s.Way == Way.Seen, climbed = false;
            int o = at * Row;
            own[o] = Steps(has);
            spare[o] = (float)Math.Max(0, has - (house - loan));
            lost[at] = float.PositiveInfinity;
            seen[o] = Log(1 + crowd);
            pay[o] = (float)(wage * Math.Exp(swing[1] * Normal(life, 0, Passes)));
            on[o] = true;

            for (uint y = 1; y <= Horizon; y++)
            {
                age += 1;
                bool owned = s.Swing > 0, works = owned || age < retire;

                // ---- pay
                // most years change pay a little for good; a few change it a lot: another trade, a return to work, a post lost or won
                if (owned) wage *= Math.Exp(s.Drift + s.Swing * Normal(life, y, Lasts));
                else if (works) wage *= Math.Exp(Math.Log(1 + LifeRates.Line(payAge, payGrow, age) + s.Drift) +
                                            (Chance(life, y, Turns) < swing[2] ? swing[3] : swing[0]) * Normal(life, y, Lasts));
                else if (age - 1 < retire) wage *= pension;
                cut = Math.Max(0, cut - heal);
                if (works && !owned && Chance(life, y, LaidOff) < layoff)
                {
                    cut = Math.Max(cut, layoffCut * soft);
                    heal = 1;
                }

                if (works && Chance(life, y, Gone) < (owned ? 0 : displaced) + s.Wears)
                {
                    cut = Math.Max(cut, layoffCut);
                    heal = layoffCut / 4;
                    if (Chance(life, y, Back) > displacedBack)
                    {
                        wage *= displacedLasting;
                        lost[at] = Math.Min(lost[at], y);
                    }
                }

                if (Chance(life, y, Ill) < (age < 45 ? hospital[0] : age < 65 ? hospital[1] : hospital[2]))
                {
                    if (works && !owned) cut = Math.Max(cut, hospitalCut * soft);
                    heal = hospitalCut / 3;
                }

                double income = wage * (1 - Math.Min(0.6, cut)) * Math.Exp(swing[1] * (works ? 1 : 0.3) * Normal(life, y, Passes));

                // ---- years of study: little pay now, more after them for those who finish
                if (s.Way == Way.Study && works)
                {
                    if (y <= study[0]) income *= study[3];
                    else if (y == (uint)study[0] + 1 && Chance(life, 1, Finishes) < study[2])
                    {
                        degree = true;
                        wage *= 1 + study[1];
                        income *= 1 + study[1];
                    }
                }

                // ---- the same work in a richer land
                if (s.Way == Way.Move && works && y == 2)
                {
                    moved = true;
                    wage *= Math.Max(1, s.Move);
                }

                // ---- a company: it takes money and pay at the start, and most close
                if (firmAge < 0 && works && (s.Way == Way.Build && y == 1 || s.Way != Way.Build && Chance(life, y, Starts) < firmStart * (0.4 + 1.7 * bold)))
                {
                    firmAge = 0;
                    firmLuck = Normal(life, y, Size);
                    double puts = Math.Max(5000 * k, firmCost * Math.Max(0, has));
                    has -= puts;
                    firm = puts;
                }
                else if (firmAge >= 0)
                {
                    firmAge++;
                    if (Chance(life, y, ClosesAt) < Closes(closes[Math.Min(firmAge, Row)], firmLuck))
                    {
                        firmAge = -1;
                        firm = 0;
                    }
                    else
                    {
                        // sales grow with the years; a million in the seventh is the mark the counts were made at
                        double sales = 1e6 * k * Math.Pow(Math.Max(0.4, firmAge / 7.0), 0.8) * Math.Exp(firmSpread * (firmLuck - firmMiddle));
                        firm = firmWorth * sales;
                        double takes = firmTakes * sales * Math.Pow(Math.Max(1, sales / (k * 1e6)), -0.35);
                        income = Math.Max(income * (firmAge <= 2 ? firmLean : 0.8), takes);
                    }
                }

                // ---- followers: a step up is rare, and pays little until it is large
                double climb = 0;
                if (posts || crowd >= 1000)
                {
                    if (posts && Chance(life, y, Stops) < seenStops) posts = false;
                    int t = 0;
                    while (t < tierFrom.Length && crowd >= tierFrom[t]) t++;
                    if (Chance(life, y, Climbs) < (t < tierOdds.Length ? tierOdds[t] : 0.01) * (posts ? 1 : 0.2))
                    {
                        double next = t < tierFrom.Length ? tierFrom[t] : crowd * 3;
                        crowd = Math.Max(crowd, next) * Math.Exp(0.35 * Math.Abs(Normal(life, y, Crowd)));
                        climbed = true;
                    }
                    else crowd *= Math.Exp((posts ? 0.06 : 0) + 0.05 * Normal(life, y, Crowd));
                    if (crowd >= 1000)
                    {
                        // the middle of those who answered, and a wide spread that stays with the person
                        climb = LifeRates.Line(seenFrom, seenPay, crowd) * k * Math.Exp(seenSpread * Normal(life, 0, Earns)) * Math.Min(1, crowd / seenFrom[0]);
                        if (crowd > seenFrom[seenFrom.Length - 1]) climb *= Math.Pow(crowd / 1e6, 0.6);
                        climb = Math.Min(climb, crowd * 4 * k);
                    }
                }

                if (posts) income *= 1 - seenHours;
                income += climb;
                pay[o + y] = (float)income;

                // ---- what stays, and what it earns
                // what is spent follows the pay one is used to: a year that falls short comes half out of what one owns
                bool learns = s.Way == Way.Study && y <= study[0];
                double usual = learns ? 0.55 * wage : wage;
                double used = usual * AfterTax(usual / k), comes = income * AfterTax(income / k);
                double keeps = Clamp(Stays(usual / k) + staysMore + spread[1] * Normal(life, y, Year), -0.4, 0.85);
                double saves = comes - (1 - keeps) * (used + (comes - used) * spendsOn);
                // who owns little cannot overspend for long, and who owes pays back; a student may borrow
                if (!learns && has < 0.3 * wage) saves = Math.Max(saves, has <= 0 ? 0.03 * comes : saves * has / (0.3 * wage));
                double market = Normal(life, y, Market);
                double free = has - (house - loan);
                if (free > 0)
                {
                    double g, w;
                    if (!invests)
                    {
                        g = cash;
                        w = 0.01;
                    }
                    else if (bold > 0.35)
                    {
                        double b = (bold - 0.35) / 0.65;
                        g = mix + (stocks - mix) * b;
                        w = mixSwing + (stocksSwing - mixSwing) * b;
                    }
                    else
                    {
                        double b = bold / 0.35;
                        g = cash + (mix - cash) * (0.3 + 0.7 * b);
                        w = mixSwing * (0.25 + 0.75 * b);
                    }

                    has += free * (Math.Exp(Math.Log(1 + g) + w * market) - 1);
                }
                else if (free < 0) has += free * debt;

                has += saves;
                if (house > 0)
                {
                    double rise = house * (Math.Exp(Math.Log(1 + home[2]) + home[3] * Normal(life, y, House)) - 1);
                    has += rise + loan * home[4];   // what the house gains, and what inflation takes off the loan
                    house += rise;
                    loan = Math.Max(0, loan * (1 - home[4]) - loan0 / 30);
                    if (has < -0.1 * house)
                    {
                        // more owed than the house is worth: it is lost
                        house = loan = 0;
                    }
                }
                else if (age >= 25 && has > home[1] * home[0] * income && income > 0 && (s.Way == Way.Home || Chance(life, y, Buys) < homeBuy))
                {
                    house = home[0] * income;
                    loan = loan0 = Math.Max(0, house - Math.Max(home[1] * house, Math.Min(0.6 * has, 0.5 * house)));
                }

                // ---- what goes wrong, and what comes unasked
                if (Chance(life, y, Bill) < bill) has -= billSize * k * soft * Math.Exp(1.1 * Normal(life, y, BillSize));
                bool parted = wed && Chance(life, y, Split) < divorce;
                if (parted)
                {
                    if (has > 0) has *= divorceKeeps;
                    if (house > 0)
                    {
                        house = 0;
                        loan = 0;
                    }

                    wed = false;
                }

                int band = 0;
                while (band < giftFrom.Length - 1 && has >= giftFrom[band + 1] * k) band++;
                if (Chance(life, y, Gift) < gift * giftOdds[band] * (age < 35 ? 0.7 : age < 70 ? 1.25 : 0.6))
                    has += giftSize[band] * k * Math.Exp(giftSpread * Normal(life, y, GiftSize));

                double all = has + firm;
                own[o + y] = Steps(all);
                spare[o + y] = (float)Math.Max(0, has - (house - loan));
                seen[o + y] = Log(1 + crowd);
                on[o + y] = s.Way == Way.Build ? firmAge >= 0
                    : s.Way == Way.Seen ? posts || climbed
                    : s.Way == Way.Home ? house > 0
                    : s.Way == Way.Study ? degree || y <= study[0]
                    : s.Way == Way.Move ? moved || y < 2
                    : s.Way != Way.Save || cut < layoffCut * 0.99 && !parted;
            }
        }

        /// <summary>What the way "save" keeps more of each take-home dollar.</summary>
        public const double SaveMore = 0.10;

        /// <summary>The share of take-home pay that stays by default: the measured one for this income, bent by temper.</summary>
        public static double StaysFor(LifeRates r, double usIncome, double ahead, double bold, double guard)
        {
            double[] t = r.All("staysTrait");
            return Math.Max(0, r.Stays(usIncome) + t[0] * Z(ahead) + t[1] * Z(bold + 0.15) + t[2] * Z(guard + 0.1));
        }

        /// <summary>A temper setting as a trait in standard deviations (the inverse of <see cref="FrontierPerson.Temper"/>).</summary>
        public static double Z(double share)
        {
            double p = Math.Min(0.985, Math.Max(0.015, share));
            return Math.Log(p / (1 - p)) / 1.6;
        }

        // ---------------------------------------------------------------- the check against tax records

        /// <summary>
        /// Income fifths after some years, as tax records count them: a panel of people of 25 and more with incomes spread as the country's, ranked
        /// at the start and at the end. Percent of each starting fifth (row) in each fifth at the end (column).
        /// </summary>
        public double[][] Fifths(int years)
        {
            float[] first = new float[Lives], last = new float[Lives];
            for (int i = 0; i < Lives; i++)
            {
                uint life = 500000u + (uint)i;
                double a = 25 + 45 * Chance(life, 0, 40), income = 47000 * Math.Exp(0.80 * Normal(life, 0, 41));
                LifeStart s = new LifeStart
                {
                    Age = a, Income = a > 66 ? 0.5 * income : income, Wealth = 94000 * Math.Exp(1.6 * Normal(life, 0, 42)) * rates.Past(a), Scale = 1,
                    Ahead = 0.5, Bold = 0.35, Guard = 0.4, Followers = 100
                };
                s.Stays = rates.Stays(s.Income);
                Live(i, life, s);
                first[i] = pay[i * Row];
                last[i] = pay[i * Row + years];
            }

            int[] from = FifthOf(first), to = FifthOf(last);
            double[][] m = new double[5][];
            for (int i = 0; i < 5; i++) m[i] = new double[5];
            for (int i = 0; i < Lives; i++) m[from[i]][to[i]] += 500.0 / Lives;
            return m;
        }

        static int[] FifthOf(float[] v)
        {
            int[] at = new int[v.Length], f = new int[v.Length];
            for (int i = 0; i < at.Length; i++) at[i] = i;
            Array.Sort((float[])v.Clone(), at);
            for (int i = 0; i < at.Length; i++) f[at[i]] = Math.Min(4, 5 * i / at.Length);
            return f;
        }

        // ---------------------------------------------------------------- chance

        static double Clamp(double v, double lo = 0, double hi = 1) => v < lo ? lo : v > hi ? hi : v;

        static float Log(double v) => (float)Math.Log10(v);

        /// <summary>Dollars as steps (<see cref="FrontierLaw.Money(double)"/>).</summary>
        static float Steps(double dollars) => (float)(Math.Sign(dollars) * Math.Log10(1 + Math.Abs(dollars) / 1000));

        static uint Bits(uint life, uint year, uint what)
        {
            unchecked
            {
                uint h = life * 0x9E3779B1u ^ (year * 64u + what) * 0x85EBCA77u ^ 0x5bd1e995u;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return h;
            }
        }

        static double Chance(uint life, uint year, uint what) => Bits(life, year, what) * (1.0 / 4294967296.0);

        static double Normal(uint life, uint year, uint what) => bell[Bits(life, year, what) >> 20];

        /// <summary>The bell curve at 4,096 even shares.</summary>
        static readonly float[] bell = Bell(4096);

        static float[] Bell(int n)
        {
            float[] b = new float[n];
            for (int i = 0; i < n; i++)
            {
                double p = (i + 0.5) / n, lo = -6, hi = 6;
                for (int k = 0; k < 44; k++)
                {
                    double mid = 0.5 * (lo + hi);
                    if (Below(mid) < p) lo = mid;
                    else hi = mid;
                }

                b[i] = (float)lo;
            }

            return b;
        }

        /// <summary>Share of a bell curve below x (Abramowitz and Stegun 26.2.17, good to 1e-7).</summary>
        static double Below(double x)
        {
            double t = 1 / (1 + 0.2316419 * Math.Abs(x));
            double q = Math.Exp(-x * x / 2) * 0.3989422804014327 * t * (0.319381530 + t * (-0.356563782 + t * (1.781477937 + t * (-1.821255978 + t * 1.330274429))));
            return x >= 0 ? 1 - q : q;
        }
    }
}
