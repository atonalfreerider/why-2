using System;
using System.Globalization;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// A firm's coming years: what it sold in its last four quarters as a closed pile of planks, beside it for each date the range the
    /// forecast gives (eight times of ten) as planks in pieces, wider apart the farther the date, the middle marked; under it what it keeps of
    /// each dollar and whether it stays among the ten most valuable.
    /// </summary>
    internal sealed class ComingFirm : ComingPart
    {
        public TodayBook.Firm Firm;
        public Color Tier;

        /// <summary>The year the time bar stands at: the column nearest it is the bright one.</summary>
        public float Year;

        public override float Wide => 540;

        const float Top = 26;

        float Chart => Upright ? 150 : 232;

        static readonly float[] across = { 0.09f, 0.43f, 0.775f };
        static readonly float[] broad = { 58, 76, 96 };

        /// <summary>The column whose date is nearest the year asked for, 1 or 2.</summary>
        int Nearest
        {
            get
            {
                int best = 1;
                for (int i = 1; i < Firm.sales.Length && i < 2; i++)
                    if (Mathf.Abs(Firm.sales[i].at - Year - 0.8f) < Mathf.Abs(Firm.sales[best - 1].at - Year - 0.8f)) best = i + 1;
                return best;
            }
        }

        protected override string Key => Firm.id + "|" + Nearest;

        protected override string Subject => Firm.id;

        // a half goes to the even number, as in the sentences (money() in Tools/laws/today/export.py): a pile and its sentence say one number
        static string Figure(float v) => System.Math.Round((double)v, v < 10 ? 1 : 0, System.MidpointRounding.ToEven).ToString(v < 10 ? "0.#" : "#,0", CultureInfo.InvariantCulture);

        protected override float Draw(float width)
        {
            Room(width);
            float y = 0;
            warned = false;
            if (Firm.sales.Length > 0 && (!Upright || Side == 0)) y = Sales(width);
            if (Upright && Side == 0) return y + 4;
            if (Firm.keeps != null) y = Keeps(width, y > 0 ? y + 16 : 0);
            if (Firm.ten.Length > 0) y = Ten(width, y > 0 ? y + 16 : 0);
            return y + 4;
        }

        // whether the warning that there is hardly a firm like it already stands on this side of the card
        bool warned;

        float Sales(float width)
        {
            Mark("Sales in a year, billion dollars", 0, 0, 0, 14, Quiet);
            float now = Firm.sales[0].now, most = now;
            foreach (TodayBook.Dated d in Firm.sales) most = Mathf.Max(most, d.high);
            float ground = Top + Chart, scale = (Chart - 30) / Mathf.Max(most, 1), step = most / (Upright ? 16 : 22);
            int near = Nearest;
            Solid.Plank(new Vector2(0.5f * width, ground + 3), width - 6, 3, 4, 0, Frontier.FrontierLaw.State, 0.4f);

            // today: closed, one plank on the other
            float x = across[0] * width + 8;
            for (int k = 0; k * step < now; k++)
            {
                float v0 = k * step, v1 = Mathf.Min((k + 1) * step, now), h = Mathf.Max(1.5f, (v1 - v0) * scale - 1.2f);
                Solid.Plank(new Vector2(x, ground - 0.5f * (v0 + v1) * scale), broad[0], h, 5, 0, Tier, 0.94f + 0.12f * Chance(k, 0, 51u));
            }

            Mark(Figure(now), x, ground - now * scale - 26, 0.5f, 17, Bright);
            Mark("today", x, ground + 9, 0.5f, 14, Plain);

            float line = ground - now * scale, from = x + 0.5f * broad[0] + 10;
            for (int i = 0; i < Firm.sales.Length && i < 2; i++)
            {
                TodayBook.Dated d = Firm.sales[i];
                float far = 0.5f * (i + 1), wide = broad[i + 1], cx = across[i + 1] * width, light = near == i + 1 ? 1 : 0.78f;
                // where today's level runs on to: as far as the first date, past which it would look like a minus before the second
                if (i == 0)
                    for (float dash = from; dash < cx - 0.5f * wide - 12; dash += 12) Solid.Plank(new Vector2(dash, line), 6, 1.6f, 0, 0, Frontier.FrontierLaw.State, 0.8f);
                // the pile comes out of the closed one
                ComingFacets column = Column(i, x - cx);
                for (int k = 0; k * step < d.high; k++)
                {
                    float v0 = k * step, v1 = Mathf.Min((k + 1) * step, d.high), v = 0.5f * (v0 + v1), h = (v1 - v0) * scale;
                    float a = Chance(k, i, 53u) - 0.5f, b = Chance(k, i, 55u) - 0.5f;
                    if (v1 <= d.low)
                    {
                        // below the low end: what nine of ten reach; still to come, so still apart
                        column.Plank(new Vector2(cx + 8 * far * a, ground - v * scale), wide - 14, Mathf.Max(1.5f, h * (0.64f - 0.18f * far)), 4, 5 * far * b, Tier, 0.5f * light);
                        continue;
                    }

                    float up = Mathf.Clamp01((v - d.low) / Mathf.Max(1e-3f, d.high - d.low));
                    column.Plank(new Vector2(cx + (10 + 14 * far) * a, ground - v * scale), wide * (1 - 0.45f * up * far), Mathf.Max(1.5f, h * (0.62f - 0.2f * far)), 4, (6 + 12 * far) * b, Tier, (0.9f - 0.2f * up) * light);
                }

                float mid = ground - d.middle * scale;
                column.Plank(new Vector2(cx, mid), wide + 10, 7, 6, 0, Tier, near == i + 1 ? 1.25f : 1, true);
                // the three numbers stand beside their levels, clear of each other and of the ground
                float right = cx + 0.5f * wide + 18, low = Mathf.Min(Mathf.Max(ground - d.low * scale, mid + 17), ground - 18);
                float middle = Mathf.Min(mid, low - 17), high = Mathf.Min(ground - d.high * scale, middle - 17);
                Mark(Figure(d.high), right, high - 9, 0, 14, Quiet);
                Mark(Figure(d.middle), right, middle - 11, 0, 17, near == i + 1 ? Bright : Plain);
                Mark(Figure(d.low), right, low - 9, 0, 14, Quiet);
                int colon = d.text.IndexOf(':');
                Mark(colon > 0 ? d.text.Substring(0, colon) : "", cx, ground + 9, 0.5f, 14, near == i + 1 ? Bright : Plain);
            }

            // one sentence, for the date the year is nearest to
            TodayBook.Dated told = Firm.sales[Mathf.Min(near, Firm.sales.Length) - 1];
            float y = ground + 36;
            y += Say(told.text, 0, y, width, 15, Plain) + 4;
            if (LawDesk.Today.held.TryGetValue("sales", out string held)) y += Say(held, 0, y + 2, width, 14, Quiet) + 2;
            if (told.rare) y += Say(LawDesk.Today.rare, 0, y + 4, width, 14, Plain) + 4;
            warned = told.rare;
            return y;
        }

        /// <summary>
        /// One dollar from end to end, twice: what it keeps of it today, closed; what it may keep in three years, in pieces. The faint line
        /// under each is the whole dollar. A loss runs the other way from the nought and hangs under its line, darker.
        /// </summary>
        float Keeps(float width, float y)
        {
            TodayBook.Span k = Firm.keeps;
            Mark("What it keeps of one dollar", 0, y, 0, 14, Quiet);
            y += 22;
            y += Say(k.text, 0, y, width, 15, Plain) + 8;
            const float Label = 78;
            float least = Mathf.Min(0, k.low), most = Mathf.Max(100, k.high), wide = width - Label - 8;
            float At(float v) => Label + wide * (v - least) / (most - least);
            float zero = At(0), now = At(k.now);
            bool losing = least < 0;

            void Dollar(float line)
            {
                Solid.Plank(new Vector2(0.5f * (zero + At(100)), line), At(100) - zero, 2, 2, 0, Frontier.FrontierLaw.State, 0.45f);
                if (losing) Solid.Plank(new Vector2(zero, line - 1), 2, 22, 0, 0, Frontier.FrontierLaw.State, 0.9f);
            }

            Mark("today", 0, y, 0, 14, Plain);
            Dollar(y + 14);
            bool lost = k.now < 0;
            Solid.Plank(new Vector2(0.5f * (zero + now), lost ? y + 20 : y + 8), Mathf.Max(2, Mathf.Abs(now - zero)), 10, lost ? 0 : 4, 0, Tier, lost ? 0.72f : 0.95f);
            y += losing ? 32 : 24;
            Mark("may keep", 0, y, 0, 14, Plain);
            Dollar(y + 14);
            Range(At(k.low), At(k.middle), At(k.high), y + 8, zero, Tier, 9);
            y += 26;
            if (losing)
            {
                Mark("0", zero, y - 2, 0.5f, 14, Quiet);
                y += 18;
            }

            if (LawDesk.Today.held.TryGetValue("keeps", out string held)) y += Say(held, 0, y, width, 14, Quiet);
            if (k.rare && !warned) y += 4 + Say(LawDesk.Today.rare, 0, y + 4, width, 14, Plain);
            return y;
        }

        float Ten(float width, float y)
        {
            // the two dates beside each other: under one another they made the card taller than the screen leaves room for
            float half = 0.5f * (width - 12), high = 0;
            for (int i = 0; i < Firm.ten.Length && i < 2; i++)
            {
                TodayBook.Chance c = Firm.ten[i];
                float left = i * (half + 12), side = Hundred(left + 2, y + 2, c.chance, Tier, i, 5);
                float text = Say(c.text, left + side + 12, y, half - side - 12, 15, Plain);
                high = Mathf.Max(high, Mathf.Max(side + 4, text));
            }

            y += high + 8;
            return y + Say(Firm.tenBasis, 0, y, width, 14, Quiet);
        }

        /// <summary>A short plank in pieces from the low end to the high one, its middle marked; below <paramref name="zero"/> it hangs lower and darker.</summary>
        void Range(float low, float middle, float high, float y, float zero, Color tier, float tall)
        {
            float long_ = Mathf.Max(8, high - low);
            int pieces = Mathf.Clamp(Mathf.RoundToInt(long_ / 26), 2, 9);
            ComingFacets column = Column(2, Mathf.Clamp(zero - middle, -60, 60));
            for (int i = 0; i < pieces; i++)
            {
                float a = Chance(i, 7, 57u) - 0.5f, x = low + (i + 0.5f) * long_ / pieces;
                bool lost = x < zero - 1;
                column.Plank(new Vector2(x, (lost ? y + 13 : y) + 4 * a), Mathf.Max(3, long_ / pieces - 5), tall - 1, lost ? 0 : 3, 18 * a, tier, lost ? 0.55f : 0.74f);
            }

            column.Plank(new Vector2(middle, middle < zero - 1 ? y + 13 : y), 6, tall + 9, 4, 0, tier, 1.2f, true);
        }
    }
}
