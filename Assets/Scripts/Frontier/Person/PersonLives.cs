using System;

namespace Why.Frontier
{
    /// <summary>What the lives ahead of somebody start from: taken from <see cref="PersonSelf"/> on the main thread, run on a worker.</summary>
    public struct PersonAsk
    {
        public double Age, Keeps, Flows, Saved, Followers, Scale;

        /// <summary>How much faster than usual pay in this kind of work grows a year, and the odds a year that what wears the moat takes the work.</summary>
        public double Drift, Wears;

        /// <summary>What is owned changes by this much in a year; 0: they live on work.</summary>
        public double Swing;

        /// <summary>By the numbers of the outputs: in use or not.</summary>
        public bool[] Does;

        /// <summary>The number of the output that is their own work.</summary>
        public int First;

        public bool Knows;
        public double GoldFrom;
    }

    /// <summary>
    /// The lives that may come for one person: 800 of them, run by the one engine that also runs the hundred lives on the map
    /// (<see cref="FrontierLife"/>, tested against tax records), once as they are and once more for each thing they put out that the engine
    /// knows; what the others bring is added from the ranges in the data. The same life meets the same luck whatever is chosen, so what
    /// changes, changes because of the choice. Any thread.
    /// </summary>
    public sealed class PersonLives
    {
        public const int Lives = 800, Years = 20, Row = Years + 1;

        /// <summary>
        /// The roads (PersonRoads): at these years the lives are sorted by what they keep against today into lanes: less than a third, up to two
        /// thirds, about the same, twice and more, five times and more, thirty times and more; and last those who are no longer alive or lost
        /// their work.
        /// </summary>
        public const int Knots = 9, Lanes = 7, Ended = Lanes - 1;

        public static readonly int[] KnotYear = { 0, 1, 2, 3, 5, 7, 10, 14, 20 };

        /// <summary>Where the lanes part, in steps of ten against today.</summary>
        static readonly double[] LaneFrom = { -0.5, -0.18, 0.3, 0.7, 1.5 };

        /// <summary>More followers than this: widely known.</summary>
        const double Known10k = 10000;

        /// <summary>Of each life the lane at each knot (life * Knots + knot).</summary>
        public readonly byte[] Lane = new byte[Lives * Knots];

        /// <summary>By knot and lane (knot * Lanes + lane): how many are there, their middle height, how many of them are beyond the gold line, how many are widely known.</summary>
        public readonly int[] Count = new int[Knots * Lanes], Gilt = new int[Knots * Lanes], Famous = new int[Knots * Lanes];

        public readonly float[] Mid = new float[Knots * Lanes];

        /// <summary>By pair of neighbouring knots: how many go from which lane to which ((knot * Lanes + from) * Lanes + to).</summary>
        public readonly int[] Flow = new int[(Knots - 1) * Lanes * Lanes];

        /// <summary>What a grain can belong to: the fourteen outputs, by number.</summary>
        public const int Outputs = 14;

        /// <summary>
        /// For the shader, lives across, years up. Way: height in steps of ten against today, how far to the side (a part of the spread), how much
        /// gold is in it, how much of the life is there. Parts: which part of its grains belongs to what they put out is one bar for all lives;
        /// here is only when each of those that can fail does: firm, posts, something made once, a slice of a young firm.
        /// </summary>
        public readonly float[] Way = new float[Lives * Row * 4], Fate = new float[Lives * 4];

        /// <summary>The share of the grains that belongs to each output; they add up to 1.</summary>
        public readonly float[] Share = new float[Outputs];

        /// <summary>
        /// Of 100 after ten years: keep twice as much and more, about as much, less; and how many are no longer alive. While those are fewer than
        /// <see cref="Few"/> they are left out, and the others are counted among themselves.
        /// </summary>
        public int More, Same, Less, Gone;

        /// <summary>Of those in <see cref="More"/>, how many of 100 keep five times as much and more.</summary>
        public int Five;

        const int Few = 5;

        /// <summary>Whether a life is no longer alive so many years on.</summary>
        public bool Dead(int life, int years) => ends[life] <= years;

        /// <summary>What the life in the middle keeps after ten years, against today.</summary>
        public double Middle;

        /// <summary>The three things they do not put out yet that would move their next ten years the most, the strongest first; -1: none (<see cref="Weigh"/>).</summary>
        public readonly int[] Moves = { -1, -1, -1 };

        readonly FrontierLife engine;
        readonly LifeRates rates;
        readonly double[] pay = new double[Lives * Row], part = new double[Lives * Row], sort = new double[Lives];
        readonly float[] ends = new float[Lives], lost = new float[Lives], seen = new float[Lives * Row], heights = new float[Lives];
        readonly byte[] raw = new byte[Row];

        public PersonLives(LifeRates rates)
        {
            this.rates = rates;
            engine = new FrontierLife(rates, Lives);
        }

        static double Chance(int life, int k) => PersonLaw.Chance(life, 700 + k);
        static double Bell(int life, int k) => PersonLaw.Bell((float)Chance(life, k));

        /// <summary>Runs them. ids: the outputs' ids by number.</summary>
        public void Run(PersonAsk a, string[] ids)
        {
            Pays(a, ids);
            Lay(a);
            Sort();
        }

        /// <summary>The lane of a life that stands so high, in steps of ten against today, with so much of it still there.</summary>
        public static int LaneOf(float height, float there)
        {
            if (there < 0.5f) return Ended;
            int lane = 0;
            while (lane < LaneFrom.Length && height >= LaneFrom[lane]) lane++;
            return lane;
        }

        /// <summary>
        /// Sorts the lives into the lanes of the roads. A life changes its lane only if it stays there the year after too, so that a single
        /// year's luck makes no road; whoever is gone stays gone.
        /// </summary>
        void Sort()
        {
            Array.Clear(Count, 0, Count.Length);
            Array.Clear(Gilt, 0, Gilt.Length);
            Array.Clear(Famous, 0, Famous.Length);
            Array.Clear(Flow, 0, Flow.Length);
            float known = (float)Math.Log10(1 + Known10k);
            for (int i = 0; i < Lives; i++)
            {
                for (int y = 0; y < Row; y++)
                {
                    int t = 4 * (y * Lives + i);
                    raw[y] = (byte)LaneOf(Way[t], Way[t + 3]);
                }

                int lane = raw[0], knot = 0;
                for (int y = 0; y < Row; y++)
                {
                    if (lane != Ended && raw[y] != lane && (raw[y] == Ended || y < Years && raw[y + 1] == raw[y])) lane = raw[y];
                    if (knot >= Knots || y != KnotYear[knot]) continue;
                    Lane[i * Knots + knot] = (byte)lane;
                    int at = knot * Lanes + lane;
                    Count[at]++;
                    if (Way[4 * (y * Lives + i) + 2] > 0) Gilt[at]++;
                    if (seen[i * Row + y] >= known) Famous[at]++;
                    if (knot > 0) Flow[((knot - 1) * Lanes + Lane[i * Knots + knot - 1]) * Lanes + lane]++;
                    knot++;
                }
            }

            for (int k = 0; k < Knots; k++)
            {
                for (int l = 0; l < Lanes; l++)
                {
                    int n = 0;
                    for (int i = 0; i < Lives; i++)
                    {
                        if (Lane[i * Knots + k] == l) heights[n++] = Way[4 * (KnotYear[k] * Lives + i)];
                    }

                    if (n == 0)
                    {
                        Mid[k * Lanes + l] = 0;
                        continue;
                    }

                    Array.Sort(heights, 0, n);
                    Mid[k * Lanes + l] = heights[n / 2];
                }
            }
        }

        /// <summary>
        /// Which of the things they do not put out would change most for this very person: with each of them the same lives are run once more, and
        /// what is weighed is how far their tenth year lies from where it lay, in steps of ten, up or down.
        /// </summary>
        public void Weigh(PersonAsk a, string[] ids)
        {
            Pays(a, ids);
            double[] was = new double[Lives];
            for (int i = 0; i < Lives; i++) was[i] = Math.Log10(Math.Max(100, Tenth(i)));
            double[] much = new double[3];
            for (int k = 0; k < 3; k++) Moves[k] = -1;
            for (int o = 0; o < ids.Length && o < Outputs; o++)
            {
                if (a.Does[o] || ids[o] == "kin-care" || ids[o] == "votes-and-time") continue;
                PersonAsk with = a;
                with.Does = (bool[])a.Does.Clone();
                with.Does[o] = true;
                Pays(with, ids);
                double sum = 0;
                for (int i = 0; i < Lives; i++) sum += Math.Abs(Math.Log10(Math.Max(100, Tenth(i))) - was[i]);
                sum /= Lives;
                for (int k = 0; k < 3; k++)
                {
                    if (sum <= much[k] || sum < 0.002) continue;
                    for (int j = 2; j > k; j--) (much[j], Moves[j]) = (much[j - 1], Moves[j - 1]);
                    (much[k], Moves[k]) = (sum, o);
                    break;
                }
            }
        }

        /// <summary>What a life keeps in its tenth year, with the years beside it.</summary>
        double Tenth(int i) => pay[i * Row + 10] * 0.5 + pay[i * Row + 9] * 0.25 + pay[i * Row + 11] * 0.25;

        /// <summary>What each life keeps in each year, and when it ends or loses its work.</summary>
        void Pays(PersonAsk a, string[] ids)
        {
            double scale = Math.Max(1e-3, a.Scale);
            LifeStart s = new LifeStart
            {
                Age = a.Age, Wealth = a.Saved, Followers = a.Followers, Income = a.Keeps, Ahead = 0.5, Bold = 0.35, Guard = 0.4, Scale = scale, Drift = a.Drift, Wears = a.Wears, Swing = a.Swing
            };
            s.Stays = rates.Stays(a.Keeps / scale);
            engine.Run(s);
            for (int i = 0; i < Lives; i++)
            {
                Fate[4 * i] = Fate[4 * i + 1] = Fate[4 * i + 2] = Fate[4 * i + 3] = 99;
                for (int y = 0; y < Row; y++)
                {
                    pay[i * Row + y] = engine.Pay(i, y);
                    seen[i * Row + y] = engine.Seen(i, y);
                }
            }

            // what every life has, before anything else is put out
            double[] alive = new double[Row];
            for (int y = 0; y < Row; y++) alive[y] = rates.Alive(a.Age, y);
            for (int i = 0; i < Lives; i++)
            {
                double luck = (i * 0.7548776662466927 + 0.5) % 1.0;
                int y = 1;
                while (y <= Years && alive[y] > luck) y++;
                ends[i] = y > Years ? 99 : y - (float)Chance(i, 1);
                lost[i] = engine.Lost(i);
            }

            Array.Clear(Share, 0, Outputs);
            bool Uses(string id, out int o)
            {
                o = Array.IndexOf(ids, id);
                return o >= 0 && a.Does[o];
            }

            float work = a.Does[a.First] ? 1f : 0;
            if (work > 0) Share[a.First] = 1;
            else Array.Clear(pay, 0, pay.Length);

            double[] saved = null;
            if (Uses("capital", out int o1) || Uses("money-lent", out o1))
            {
                saved = new double[Lives * Row];
                for (int i = 0; i < Lives; i++)
                {
                    for (int y = 0; y < Row; y++) saved[i * Row + y] = engine.Free(i, y);
                }
            }

            if (Uses("capital", out o1))
            {
                // 6.7 % a year after rising prices is what shares brought over a century, with good and bad decades
                Share[o1] = 0.26f;
                for (int i = 0; i < Lives; i++)
                {
                    double own = 0.067 * Math.Exp(0.35 * Bell(i, 2));
                    for (int y = 0; y < Row; y++) pay[i * Row + y] += own * saved[i * Row + y];
                }
            }

            if (Uses("money-lent", out o1))
            {
                Share[o1] = 0.12f;
                for (int i = 0; i < Lives * Row; i++) pay[i] += 0.003 * saved[i];
            }

            if (Uses("business", out o1) && o1 != a.First)
            {
                s.Way = Frontier.Way.Build;
                Add(s);
                Share[o1] = 0.40f;
                for (int i = 0; i < Lives; i++)
                {
                    int y = 1;
                    while (y <= Years && engine.On(i, y)) y++;
                    Fate[4 * i] = y > Years ? 99 : y - (float)Chance(i, 3);
                }
            }

            if (Uses("content", out o1) && o1 != a.First)
            {
                s.Way = Frontier.Way.Seen;
                Add(s);
                Share[o1] = 0.10f;
                for (int i = 0; i < Lives; i++)
                {
                    for (int k = 0; k < Row; k++) seen[i * Row + k] = engine.Seen(i, k);
                    int y = 1;
                    while (y <= Years && engine.On(i, y)) y++;
                    Fate[4 * i + 1] = y > Years ? 99 : y - (float)Chance(i, 4);
                }
            }

            if (Uses("own-learning", out o1))
            {
                s.Way = Frontier.Way.Study;
                Add(s);
                Share[o1] = 0.18f;
            }

            if (Uses("teaching", out o1))
            {
                // one evening of four hours a week, at what teachers are paid
                Share[o1] = 0.14f;
                Put(43350 * 0.1 * scale, 0.02, 0.30, 5, a.Age, 0);
            }

            if (Uses("craft", out o1) && o1 != a.First)
            {
                Share[o1] = 0.14f;
                Put(12100 * scale, 0.02, 1.25, 6, a.Age, 1);
            }

            if (Uses("good-name", out o1))
            {
                // sellers with a good name got 8.1 % more for the same
                Share[o1] = 0.12f;
                for (int i = 0; i < Lives; i++)
                {
                    for (int y = 0; y < Row; y++) pay[i * Row + y] *= 1 + 0.081 * Math.Min(1, y / 3.0);
                }
            }

            if (Uses("made-once", out o1) && o1 != a.First)
            {
                Share[o1] = 0.24f;
                for (int i = 0; i < Lives; i++)
                {
                    // the middle one earns $864 a year; 83 of 100 never pass $1,000 a month; one in ten more than $30,888
                    double z = Bell(i, 7), a1 = 864 * Math.Exp(2.79 * z) * scale;
                    if (z < 0.95) Fate[4 * i + 2] = 1 + 3 * (float)Chance(i, 8);
                    for (int y = 1; y < Row; y++) pay[i * Row + y] += Math.Min(a1, 2e6 * scale) * Math.Exp(-0.12 * (y - 1));
                }
            }

            if (Uses("founder-share", out o1) && o1 != a.First)
            {
                Share[o1] = 0.24f;
                for (int i = 0; i < Lives; i++)
                {
                    // three of four get nothing; one of the rest is paid once, as if it lay in shares afterwards
                    double c = Chance(i, 9);
                    int when = 5 + (int)(6 * Chance(i, 10));
                    if (c < 0.75)
                    {
                        Fate[4 * i + 3] = 2 + 5 * (float)Chance(i, 11);
                        continue;
                    }

                    double sum = 5800000 * Math.Exp(1.5 * PersonLaw.Bell((float)((c - 0.75) / 0.25))) * scale;
                    for (int y = when; y < Row; y++) pay[i * Row + y] += 0.067 * Math.Min(sum, 1e9);
                }
            }

            if (Uses("rented-home", out o1) && o1 != a.First)
            {
                // with a loan it costs for years; when the loan is paid the rent is theirs
                Share[o1] = 0.18f;
                for (int i = 0; i < Lives; i++)
                {
                    double b = Bell(i, 12);
                    for (int y = 1; y < Row; y++) pay[i * Row + y] += scale * (-2790 + (11142 + 2790) * Math.Min(1, y / 18.0)) * Math.Exp(0.25 * b);
                }
            }

            if (Uses("votes-and-time", out o1)) Share[o1] = 0.06f;
            float sum1 = 0;
            for (int o = 0; o < Outputs; o++) sum1 += Share[o];
            if (sum1 > 0)
            {
                // their work keeps at least 45 of 100 grains
                float rest = sum1 - Share[a.First] * work;
                if (work > 0 && rest > 0)
                {
                    float k = Math.Min(1, 0.55f / rest);
                    for (int o = 0; o < Outputs; o++) Share[o] = o == a.First ? 1 - rest * k : Share[o] * k;
                }
                else for (int o = 0; o < Outputs; o++) Share[o] /= sum1;
            }

        }

        /// <summary>Where each life runs, and what a hundred of them come to in ten years.</summary>
        void Lay(PersonAsk a)
        {
            bool work = a.Does[a.First];
            double today = 0;
            for (int i = 0; i < Lives; i++) sort[i] = pay[i * Row];
            Array.Sort(sort);
            today = Math.Max(1, sort[Lives / 2]);
            double least = Math.Max(a.Keeps, 1);
            if (!work) today = Math.Max(today, 0.05 * least);
            int more = 0, five = 0, less = 0, count = 0;
            for (int i = 0; i < Lives; i++)
            {
                double first = pay[i * Row], side = Bell(i, 20), drift = 0;
                float end = Math.Min(ends[i], lost[i] < Years ? lost[i] + 0.4f + (float)Chance(i, 13) : 99);
                // height follows what stays from year to year; the luck of a single year is softened
                double soft = 0;
                for (int y = 0; y < Row; y++)
                {
                    double v = Math.Max(1, pay[i * Row + y]), h = Math.Log10(v / today);
                    // everybody begins at what they keep today
                    double begin = Math.Log10(Math.Max(1, first) / today) * Math.Exp(-y / 1.5);
                    h -= begin;
                    soft = y == 0 ? 0 : soft + 0.72 * (h - soft);
                    drift += 0.22 * PersonLaw.Bell(PersonLaw.Chance(i * 31 + y, 760));
                    int t = 4 * (y * Lives + i);
                    Way[t] = (float)Math.Max(-1.6, Math.Min(4.2, soft));
                    Way[t + 1] = (float)(0.75 * side + 0.35 * drift);
                    double gold = Math.Log10(Math.Max(1, v / Math.Max(1, a.GoldFrom)));
                    Way[t + 2] = (float)Math.Min(1.5, gold);
                    Way[t + 3] = end > 90 ? 1 : Math.Max(0, Math.Min(1, end - y + 0.5f));
                }

                if (ends[i] <= 10) continue;
                count++;
                double ten = Tenth(i);
                sort[count - 1] = ten / today;
                if (ten >= 5 * today) five++;
                if (ten >= 2 * today) more++;
                else if (ten < today / 1.5) less++;
            }

            Array.Sort(sort, 0, Math.Max(1, count));
            Middle = count > 0 ? sort[count / 2] : 1;
            Gone = (int)Math.Round(100.0 * (Lives - count) / Lives);
            if (Gone < Few) Gone = 0;
            double all = Gone > 0 ? Lives : Math.Max(1, count);
            More = (int)Math.Round(100 * more / all);
            Five = (int)Math.Round(100 * five / all);
            Less = (int)Math.Round(100 * less / all);
            Same = Math.Max(0, 100 - More - Less - Gone);
        }

        /// <summary>Runs the engine once more with a way it knows, and adds what that brings against the lives as they are.</summary>
        void Add(LifeStart s)
        {
            Frontier.Way way = s.Way;
            s.Way = Frontier.Way.None;
            engine.Run(s);
            for (int i = 0; i < Lives * Row; i++) part[i] = -engine.Pay(i / Row, i % Row);
            s.Way = way;
            engine.Run(s);
            for (int i = 0; i < Lives * Row; i++) pay[i] += part[i] + engine.Pay(i / Row, i % Row);
        }

        /// <summary>Something that brings about as much every year, more to some and less to others, until they are old.</summary>
        void Put(double middle, double grows, double spread, int k, double age, int from)
        {
            for (int i = 0; i < Lives; i++)
            {
                double own = middle * Math.Exp(spread * Bell(i, k));
                for (int y = from; y < Row; y++) pay[i * Row + y] += own * Math.Pow(1 + grows, y) * (age + y < 70 ? 1 : 0.3);
            }
        }
    }
}
