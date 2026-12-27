using System;
using System.Globalization;
using UnityEngine;
using Why.Frontier;

namespace Why.Laws
{
    /// <summary>
    /// A state's coming years: its people, what it makes and how fast that grows, each as one short plank in pieces with its middle marked and
    /// today's closed one beside it; whether its voters rule it and whether a new war comes, each as a hundred facets of which so many sit in
    /// their places as states like it did so, with the word of a model that reads small beside it. States are steel.
    /// </summary>
    internal sealed class ComingState : ComingPart
    {
        public TodayBook.State State;

        public override float Wide => 470;

        protected override string Key => State.id;

        /// <summary>Whether it has a second side upright.</summary>
        public bool HasYes => State.voters != null || State.war != null;

        static Color Steel => FrontierLaw.State;

        protected override float Draw(float width)
        {
            Room(width);
            float y = 0;
            if (Upright && Side == 1) return Yes(State.war, width, Yes(State.voters, width, 4, 3) + 12, 4) + 4;
            y = Heading("People", y);
            y = Track(State.people.now, State.people.low, State.people.middle, State.people.high, width, y, false, 1);
            y += Say(State.people.text, 0, y, width, 15, Plain) + 14;

            if (State.makes.Length > 1)
            {
                y = Heading("What it makes", y);
                y = Makes(State.makes[0], State.makes[1], width, y);
                y += Say(State.makesText, 0, y, width, 15, Plain) + 14;
            }

            y = Heading("Growth", y);
            y = Track(State.growth.now, State.growth.low, State.growth.middle, State.growth.high, width, y, true, 2);
            y += Say(State.growth.text, 0, y, width, 15, Plain) + 2;
            if (LawDesk.Today.held.TryGetValue("growth", out string held)) y += Say(held, 0, y, width, 14, Quiet);
            if (Upright) return y + 4;
            y += 16;

            y = Yes(State.voters, width, y, 3) + 12;
            y = Yes(State.war, width, y, 4);
            return y + 4;
        }

        float Heading(string word, float y)
        {
            Mark(word, 0, y, 0, 14, Quiet);
            return y + 22;
        }

        /// <summary>
        /// The range on a line of its own measure: today a closed block with a white edge (it has been measured), the range a short plank in
        /// pieces, its middle marked; with <paramref name="zero"/> a mark where nothing is.
        /// </summary>
        float Track(float now, float low, float middle, float high, float width, float y, bool zero, int seed)
        {
            float least = Mathf.Min(now, low), most = Mathf.Max(now, high);
            if (zero) least = Mathf.Min(0, least);
            float margin = 0.18f * Mathf.Max(most - least, 1e-3f);
            least -= margin;
            most += margin;
            float At(float v) => 3 + (width - 10) * (v - least) / (most - least);
            Solid.Plank(new Vector2(0.5f * width, y + 12), width - 8, 2, 2, 0, Steel, 0.4f);
            if (zero)
            {
                Solid.Plank(new Vector2(At(0), y + 9), 2, 14, 0, 0, Steel, 0.75f);
                Mark("0", At(0), y + 18, 0.5f, 14, Quiet);
            }

            Pieces(At(low), At(high), y + 7, seed);
            Front.Plank(new Vector2(At(middle), y + 7), 8, 22, 4, 0, Steel, 1.35f, true);
            float t = At(now);
            // what has been measured is white
            Front.Plank(new Vector2(t, y + 7), 4, 18, 3, 0, Color.white, 0.95f);
            // the word stands clear of the nought
            bool crowded = zero && Mathf.Abs(t - At(0)) < 34;
            Mark("today", crowded ? t + 8 : t, y + 18, crowded ? 0 : 0.5f, 14, Plain);
            return y + 38;
        }

        /// <summary>What it makes now, closed from nothing; what more it may make, in pieces.</summary>
        float Makes(float now, float later, float width, float y)
        {
            float most = Mathf.Max(now, later) * 1.02f;
            float At(float v) => 3 + (width - 10) * v / most;
            float t = At(now), end = At(later);
            Solid.Plank(new Vector2(0.5f * (3 + Mathf.Min(t, end)), y + 7), Mathf.Min(t, end) - 3, 11, 4, 0, Steel, 0.9f);
            Front.Plank(new Vector2(t, y + 7), 3, 17, 3, 0, Color.white, 0.95f);
            if (later > now) Pieces(t + 6, end, y + 7, 5);
            else Front.Plank(new Vector2(end, y + 7), 4, 18, 4, 0, Steel, 1.2f, true);
            Mark("today", t, y + 17, 1, 14, Plain);
            return y + 37;
        }

        void Pieces(float from, float to, float y, int seed)
        {
            float long_ = Mathf.Max(6, to - from);
            int pieces = Mathf.Clamp(Mathf.RoundToInt(long_ / 27), 1, 9);
            for (int i = 0; i < pieces; i++)
            {
                float a = Chance(i, seed, 61u) - 0.5f;
                Loose[i % 3].Plank(new Vector2(from + (i + 0.5f) * long_ / pieces, y + 5 * a), Mathf.Max(3, long_ / pieces - 6), 9, 3, 24 * a, Steel, 0.86f);
            }
        }

        float Yes(TodayBook.Chance c, float width, float y, int seed)
        {
            if (c == null) return y;
            float side = Hundred(2, y + 2, c.chance, Steel, seed + State.id[0] + 31 * State.id[1], 5.2f), x = side + 18;
            float text = Say(c.text, x, y, width - x, 15, Plain);
            // the reader's word, small beside the count
            string says = c.reader < 0.005f ? "< 1" : c.reader > 0.995f ? "> 99" : Mathf.RoundToInt(100 * c.reader).ToString(CultureInfo.InvariantCulture);
            Mark($"reading model: {says} of 100", x, y + text + 3, 0, 14, Quiet);
            return y + Mathf.Max(side + 4, text + 22);
        }
    }
}
