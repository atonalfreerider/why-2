using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// One of the hundred: how large it was from one quarter to the next for ten years. Drawn by a seed from the same table as the field, so
    /// that in every year as many of the stories are at least so large as the field says. Main thread.
    /// </summary>
    internal sealed class ChainFateStory
    {
        const int PerYear = 4;

        /// <summary>Three slow swings, a year, in radians: what goes well or badly for a firm does so for years.</summary>
        static readonly float[] Pace = { 0.25f, 0.55f, 0.95f };

        /// <summary>No story is larger than so many of a hundred get: beyond that there is hardly a field left to play in.</summary>
        const float Largest = 96;

        readonly float[] size = new float[ChainFate.Last * PerYear + 1];

        /// <summary>The year in which it was gone or bought; 0: it was not. And how large it was then, and how far into its years that was.</summary>
        public int GoneIn { get; private set; }

        public float Before { get; private set; }

        public float When { get; private set; }

        public void Draw(ChainField.Fate fate, int seed)
        {
            System.Random chance = new System.Random(77 + seed);
            // ends are spread evenly over the hundred: a few stories in a row already tell how wide the field is
            float end = Mathf.Repeat(0.31f + 0.6180340f * seed, 1), gone = ChainFate.Gone(fate, ChainFate.Last);
            float leaves = end < gone ? Year(fate, end) : float.PositiveInfinity;
            double rank = Normal(end < gone ? 0.10 + 0.5 * chance.NextDouble() : (end - gone) / Mathf.Max(1e-3f, 1 - gone));
            float[] turn = new float[Pace.Length];
            for (int k = 0; k < turn.Length; k++) turn[k] = 6.28318f * (float)chance.NextDouble();
            for (int i = 0; i < size.Length; i++)
            {
                float t = i / (float)PerYear, with = Mathf.Exp(-0.10f * (ChainFate.Last - t)), own = 0;
                for (int k = 0; k < turn.Length; k++) own += Mathf.Sin(turn[k] + Pace[k] * t) * Mathf.Sqrt(2f / turn.Length);
                float place = Below(with * (float)rank + Mathf.Sqrt(1 - with * with) * own), lost = ChainFate.Gone(fate, t);
                size[i] = t >= leaves ? 0 : ChainFate.Times(fate, Mathf.Min(Largest, 100 * (lost + (1 - lost) * place)), t);
                if (size[i] > 0) Before = size[i];
            }

            When = leaves;
            GoneIn = float.IsInfinity(leaves) ? 0 : Mathf.Clamp(Mathf.CeilToInt(leaves), 1, ChainFate.Last);
        }

        /// <summary>How large it is after so many years; where it is gone, how large it was before.</summary>
        public float At(float years)
        {
            if (years >= When) return Before;
            float i = Mathf.Clamp(years, 0, ChainFate.Last) * PerYear;
            int a = Mathf.Min((int)i, size.Length - 2);
            return size[a + 1] <= 0 ? size[a] : Mathf.Lerp(size[a], size[a + 1], Mathf.SmoothStep(0, 1, i - a));
        }

        /// <summary>The year by which so many of all are gone.</summary>
        static float Year(ChainField.Fate fate, float gone)
        {
            float low = 0, high = ChainFate.Last;
            for (int k = 0; k < 16; k++)
            {
                float mid = 0.5f * (low + high);
                if (ChainFate.Gone(fate, mid) < gone) low = mid;
                else high = mid;
            }

            return high;
        }

        /// <summary>The part of a bell curve that lies below a place on it, and the place below which such a part lies.</summary>
        static float Below(float x)
        {
            float t = 1 / (1 + 0.2316419f * Mathf.Abs(x)), tail = 0.3989423f * Mathf.Exp(-0.5f * x * x) * t * (0.3193815f + t * (-0.3565638f + t * (1.781478f + t * (-1.821256f + t * 1.330274f))));
            return x > 0 ? 1 - tail : tail;
        }

        static double Normal(double part)
        {
            double low = -4, high = 4;
            for (int k = 0; k < 30; k++)
            {
                double mid = 0.5 * (low + high);
                if (Below((float)mid) < part) low = mid;
                else high = mid;
            }

            return low;
        }
    }

    /// <summary>
    /// One single future plays over the field of a thing: ten years long one sees how large that one was; if it ended, its leaves come down and the
    /// stem stands bare for a while. The field stands back meanwhile. It begins when the field has been looked at for long enough, or when
    /// somebody touches the field. Main thread.
    /// </summary>
    internal sealed class ChainFatePlay
    {
        /// <summary>So long one looks at the field before a single future comes by itself; so long it opens; so long a year takes; so long the tenth stays; so long the field needs to come back.</summary>
        const float Rests = 12, Opens = 0.6f, PerYear = 0.64f, Stays = 1.8f, Closes = 1;

        /// <summary>Of a future that ends: so long its leaves let go one after another, so long each falls (both ChFateCrown.shader), so long one looks at the bare stem.</summary>
        internal const float LetsGo = 1.8f, Falls = 1.4f, Bare = 1.5f;

        /// <summary>How strongly the field is still there behind a single future.</summary>
        const float Behind = 0.40f;

        readonly ChainFateStory story = new ChainFateStory();
        float rested, clock, ends;
        int seed;

        /// <summary>The thing it plays for; null: none does.</summary>
        public ChainFateStage.Thing Of { get; private set; }

        /// <summary>How much of it one sees; the year it has come to; how large it is then; seconds since it ended (less than 0: it has not).</summary>
        public float Seen { get; private set; }

        public float Year { get; private set; }

        public float Size => story.At(Year);

        public float Ended { get; private set; } = -1;

        /// <summary>The year in which it is gone; 0: it is still there at the end. And whether that has happened by now.</summary>
        public int GoneIn => story.GoneIn;

        public bool Gone => story.GoneIn > 0 && Ended >= 0;

        /// <summary>How brightly the field shines behind it, and how much of the field is there at all.</summary>
        public float Light => Of == null ? 1 : Mathf.Lerp(1, Behind, Seen);

        public float Field => Of == null || Ended < 0 ? 1 : Mathf.Max(1 - Mathf.Clamp01(Ended / 0.9f), 1 - Seen);

        /// <summary>It speaks: its words stand where those of the field were.</summary>
        public bool Speaks => Of != null && clock < ends;

        /// <summary>Only this story is told, for the shot list; -1: one after another. And none by itself.</summary>
        public int Only = -1;

        public bool Quiet;

        public void Stop()
        {
            (Of, Seen, Ended, rested) = (null, 0, -1, 0);
        }

        /// <summary>Plays the next one at once.</summary>
        public void Begin(ChainFateStage.Thing t)
        {
            if (t == null) return;
            story.Draw(t.Fate, Only >= 0 ? Only : seed++);
            (Of, Seen, Ended, Year, clock) = (t, 0, -1, 0, 0);
            float years = Mathf.Min(ChainFate.Last, story.When);
            ends = 0.4f + years * PerYear + (story.GoneIn > 0 ? LetsGo + Falls + Bare : Stays);
        }

        /// <param name="may">All stands and one looks as far ahead as one can.</param>
        /// <param name="next">For whom the next one comes, if one does.</param>
        public void Tick(bool may, ChainFateStage.Thing next, float dt)
        {
            if (!may)
            {
                rested = 0;
                if (Of != null && (Seen = Mathf.MoveTowards(Seen, 0, 3 * dt)) <= 0) Stop();
                return;
            }

            if (Of == null)
            {
                rested += dt;
                if (!Quiet && rested >= Rests) Begin(next);
                return;
            }

            clock += dt;
            float years = (clock - 0.4f) / PerYear;
            Year = Mathf.Clamp(years, 0, Mathf.Min(ChainFate.Last, story.When));
            Ended = story.GoneIn > 0 ? Mathf.Max(-1, (years - story.When) * PerYear) : -1;
            if (Ended <= 0) Ended = -1;
            Seen = clock < ends ? Mathf.Clamp01(clock / Opens) : Mathf.Clamp01(1 - (clock - ends) / Closes);
            if (clock >= ends + Closes) Stop();
        }

        /// <summary>For the shot list: the next one comes at once.</summary>
        public void Soon() => rested = Rests;
    }
}
