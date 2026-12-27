using TMPro;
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

        protected override string Subject => State.id;

        static Color Steel => FrontierLaw.State;

        protected override float Draw(float width)
        {
            Room(width);
            float y = 0;
            // upright it has two sides, about as tall as each other: its people and what it makes, then its growth and the two questions
            if (!Upright || Side == 0) y = Stock(width, y);
            if (Upright && Side == 0) return y - 10;
            y = Heading("Growth, in 100 a year", y);
            y = Track(State.growth, width, y, true, 2, 2);
            y += Say(State.growth.text, 0, y, width, 15, Plain) + 2;
            y += Say(State.growth.basis, 0, y, width, 14, Quiet) + 16;

            y = Yes(State.voters, width, y, 3) + 12;
            y = Yes(State.war, width, y, 4);
            return y + 4;
        }

        /// <summary>Its people and what it makes.</summary>
        float Stock(float width, float y)
        {
            y = Heading("People, million", y);
            y = Track(State.people, width, y, false, 0, 1);
            y += Say(State.people.text, 0, y, width, 15, Plain) + 2;
            y += Say(State.people.basis, 0, y, width, 14, Quiet) + 14;

            if (State.makes.Length > 1 && State.makesRange.Length > 1 && State.makesMarks.Length > 3)
            {
                y = Heading(State.makesHead, y);
                y = Makes(width, y);
                y += Say(State.makesText, 0, y, width, 15, Plain) + 14;
            }

            return y;
        }

        float Heading(string word, float y)
        {
            Mark(word, 0, y, 0, 14, Quiet);
            return y + 20;
        }

        /// <summary>Low, middle and high, each at its mark; where the marks are near, the ends give way to the middle.</summary>
        void Three(float low, float middle, float high, string least, string mean, string most, float y)
        {
            TextMeshProUGUI m = Mark(mean, middle, y - 2, 0.5f, 17, Bright);
            float left = m.rectTransform.anchoredPosition.x, right = left + m.rectTransform.sizeDelta.x;
            Clear(Mark(least, low, y, 0.5f, 14, Quiet), 0, left - 8);
            Clear(Mark(most, high, y, 0.5f, 14, Quiet), right + 8, float.MaxValue);
        }

        /// <summary>
        /// The range on a line of its own measure: the figure that has been measured a closed block with a white edge, the range a short plank
        /// in pieces, its middle marked, every mark with its number; with <paramref name="zero"/> a mark where nothing is.
        /// </summary>
        float Track(TodayBook.Span s, float width, float y, bool zero, int column, int seed)
        {
            if (s.marks.Length < 4) return y;
            float least = Mathf.Min(s.now, s.low), most = Mathf.Max(s.now, s.high);
            if (zero) least = Mathf.Min(0, least);
            float margin = 0.14f * Mathf.Max(most - least, 1e-3f);
            least -= margin;
            most += margin;
            float At(float v) => 3 + (width - 10) * (v - least) / (most - least);
            float low = At(s.low), middle = At(s.middle), high = At(s.high), now = At(s.now), line = y + 30;
            Three(low, middle, high, s.marks[1], s.marks[2], s.marks[3], y);
            Solid.Plank(new Vector2(0.5f * width, line + 5), width - 8, 2, 2, 0, Steel, 0.4f);
            // the nought reaches down out of the pieces that may lie over it
            if (zero) Solid.Plank(new Vector2(At(0), line + 6), 2, 16, 0, 0, Steel, 0.85f);
            ComingFacets into = Column(column, Mathf.Clamp(now - middle, -90, 90));
            Pieces(into, low, high, line, seed);
            into.Plank(new Vector2(middle, line), 8, 22, 4, 0, Steel, 1.35f, true);
            // what has been measured is white; where it lies on the middle it stands lower, so that both are seen
            bool on = Mathf.Abs(now - middle) < 9;
            Front.Plank(new Vector2(now, on ? line + 9 : line), 4, on ? 11 : 18, 3, 0, Color.white, 0.95f);
            TextMeshProUGUI t = Mark(s.post + "  " + s.marks[0], now, line + 14, 0.5f, 14, Plain);
            if (zero)
            {
                float left = t.rectTransform.anchoredPosition.x, right = left + t.rectTransform.sizeDelta.x;
                TextMeshProUGUI nought = Mark("0", At(0), line + 14, 0.5f, 14, Quiet);
                if (At(0) <= now) Clear(nought, 0, left - 8);
                else Clear(nought, right + 8, float.MaxValue);
            }

            return line + 36;
        }

        /// <summary>What it makes now, closed from nothing; under it, on the same measure, what it may make, in pieces from the low end to the high.</summary>
        float Makes(float width, float y)
        {
            const float Label = 46, Past = 52;
            float now = State.makes[0], middle = State.makes[1], low = State.makesRange[0], high = State.makesRange[1];
            float most = Mathf.Max(now, high);
            float At(float v) => Label + (width - Label - Past) * v / most;
            float t = At(now);
            Mark(State.makesPosts.Length > 0 ? State.makesPosts[0] : "", 0, y, 0, 14, Plain);
            Solid.Plank(new Vector2(0.5f * (Label + t), y + 8), t - Label, 11, 4, 0, Steel, 0.9f);
            Front.Plank(new Vector2(t, y + 8), 3, 17, 3, 0, Color.white, 0.95f);
            Mark(State.makesMarks[0], t + 9, y - 2, 0, 17, Bright);
            y += 28;
            Mark(State.makesPosts.Length > 1 ? State.makesPosts[1] : "", 0, y, 0, 14, Plain);
            Solid.Plank(new Vector2(Label + 0.5f * (width - Label - Past), y + 14), width - Label - Past, 2, 2, 0, Steel, 0.4f);
            ComingFacets into = Column(1, Mathf.Clamp(t - At(middle), -90, 90));
            Pieces(into, At(low), At(high), y + 8, 5);
            into.Plank(new Vector2(At(middle), y + 8), 7, 20, 4, 0, Steel, 1.35f, true);
            Three(At(low), At(middle), At(high), State.makesMarks[1], State.makesMarks[2], State.makesMarks[3], y + 21);
            return y + 46;
        }

        void Pieces(ComingFacets into, float from, float to, float y, int seed)
        {
            float long_ = Mathf.Max(6, to - from);
            int pieces = Mathf.Clamp(Mathf.RoundToInt(long_ / 27), 1, 9);
            for (int i = 0; i < pieces; i++)
            {
                float a = Chance(i, seed, 61u) - 0.5f;
                into.Plank(new Vector2(from + (i + 0.5f) * long_ / pieces, y + 5 * a), Mathf.Max(3, long_ / pieces - 6), 9, 3, 24 * a, Steel, 0.86f);
            }
        }

        float Yes(TodayBook.Chance c, float width, float y, int seed)
        {
            if (c == null) return y;
            float side = Hundred(2, y + 2, c.chance, Steel, seed + State.id[0] + 31 * State.id[1], 5.2f), x = side + 18;
            float text = Say(c.text, x, y, width - x, 15, Plain);
            // the reader's word, small beside the count
            Mark(c.says, x, y + text + 3, 0, 14, Quiet);
            return y + Mathf.Max(side + 4, text + 22);
        }
    }
}
