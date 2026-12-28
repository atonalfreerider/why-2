using System;
using Why.Economy.Land;

namespace Why.Economy.Model
{
    /// <summary>What one decision is made of: the ten drives (each pole sums to 1), the motive's fear share, reason,
    /// future orientation and fantasy, the year's spending and saving and what is owned and owed.</summary>
    public sealed class MindState
    {
        public string Title = "";
        public readonly float[] Desire = new float[5], Fear = new float[5];
        public float FearShare = .5f, Reason = .5f, Future = .5f, Fantasy;
        /// <summary>A group of households (money in billions of dollars) rather than one simulated person (dollars).</summary>
        public bool Group;
        /// <summary>The year's spending and saving (negative: more was spent than came in), what is owned and what is owed. Of what was
        /// spent beyond the income, <see cref="Drawn"/> came out of their own savings and <see cref="Borrowed"/> was borrowed.</summary>
        public double Spending, Saving, Assets, Debt, Drawn, Borrowed;
        /// <summary>Shares of the year's income spent, saved, taken out of savings and borrowed; spending passes 1 where more was spent than came in.</summary>
        public float Spend = .9f, Save = .1f, Draw, Borrow;

        /// <summary>The shares of an income, with what of the gap was borrowed: their own savings give first, as the simulation books it, and
        /// only the rest is borrowed (under a twentieth of the gap is not told apart).</summary>
        void Shares(double income, double borrowed)
        {
            double gap = Math.Max(0, -Saving);
            Borrowed = borrowed < .05 * gap ? 0 : borrowed > .95 * gap ? gap : borrowed;
            Drawn = gap - Borrowed;
            income = Math.Max(1e-6, income);
            Spend = (float)Math.Max(0, Math.Min(2, Spending / income));
            Save = (float)Math.Max(0, Math.Min(1, Saving / income));
            Draw = (float)Math.Min(1, Drawn / income);
            Borrow = (float)Math.Min(1, Borrowed / income);
        }

        /// <summary>A simulated person's mind in a year: <see cref="EconomicLives.DriveWeights"/> and the PersonYear.
        /// Null when the person was not simulated then, or not yet grown up: a child's drives are not told of.</summary>
        public static MindState Of(EconomicLives lives, int person, int year)
        {
            if (lives == null || !lives.TryGet(person, year, out PersonYear r) || !r.Adult) return null;
            var m = new MindState();
            if (!lives.DriveWeights(person, year, m.Desire, m.Fear)) for (int k = 0; k < 5; k++) m.Desire[k] = m.Fear[k] = .2f;
            m.FearShare = r.FearShare; m.Reason = r.Reason; m.Future = r.Future; m.Fantasy = r.Fantasy;
            m.Spending = r.Spending; m.Saving = r.Saving; m.Debt = r.Debt; m.Assets = Math.Max(0, r.Wealth + r.Debt);
            // the runway is the household's financial assets at the start of the year over its spending
            m.Shares(Math.Max(1, r.Disposable), -r.Saving - r.Runway * r.Spending);
            return m;
        }

        /// <summary>A group's mind: its adults' mean drives (up to 48 sampled in index order), with the scenario ledger's
        /// fear, reason and balance sheet when one runs.</summary>
        public static MindState Of(EconomicLives lives, Player p, int year, PlayerMindProgram.State state)
        {
            var m = new MindState { Group = true }; int n = 0; double gaps = 0, covered = 0;
            float[] d = new float[5], f = new float[5];
            if (lives != null && p?.Adults != null)
                for (int a = 0; a < p.Adults.Length && n < 48; a++)
                {
                    if (!lives.DriveWeights(p.Adults[a], year, d, f)) continue;
                    for (int k = 0; k < 5; k++) { m.Desire[k] += d[k]; m.Fear[k] += f[k]; }
                    n++;
                    if (!lives.TryGet(p.Adults[a], year, out PersonYear y) || y.Saving >= 0) continue;
                    gaps -= y.Saving;
                    covered += Math.Min(-y.Saving, y.Runway * y.Spending);
                }
            for (int k = 0; k < 5; k++) { m.Desire[k] = n > 0 ? m.Desire[k] / n : .2f; m.Fear[k] = n > 0 ? m.Fear[k] / n : .2f; }
            if (p == null) return m;
            m.FearShare = state?.Fear ?? p.Fear; m.Reason = state?.Reason ?? p.Reason; m.Future = p.Future; m.Fantasy = state?.Fantasy ?? p.Fantasy;
            m.Spending = state?.Spending ?? p.Spending; m.Saving = state?.Saving ?? p.Saving;
            m.Assets = state?.Assets ?? Math.Max(0, p.Wealth + p.Debt); m.Debt = state?.Debt ?? p.Debt;
            // measured: as those of its members share it who spend more than comes in; in a scenario: as the last step booked it
            m.Shares(m.Spending + m.Saving, state?.Borrowed >= 0 ? state.Borrowed : gaps > 0 ? -m.Saving * (1 - covered / gaps) : 0);
            return m;
        }
    }
}
