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
        /// <summary>The year's spending and saving (negative: borrowing), what is owned and what is owed.</summary>
        public double Spending, Saving, Assets, Debt;
        /// <summary>Shares of the year's income spent, saved and borrowed; spending passes 1 where some of it is borrowed.</summary>
        public float Spend = .9f, Save = .1f, Borrow;

        void Shares(double income)
        {
            income = Math.Max(1e-6, income);
            Spend = (float)Math.Max(0, Math.Min(2, Spending / income));
            Save = (float)Math.Max(0, Math.Min(1, Saving / income));
            Borrow = (float)Math.Max(0, Math.Min(1, -Saving / income));
        }

        /// <summary>A simulated person's mind in a year: <see cref="EconomicLives.DriveWeights"/> and the PersonYear.
        /// Null when the person was not simulated then.</summary>
        public static MindState Of(EconomicLives lives, int person, int year)
        {
            if (lives == null || !lives.TryGet(person, year, out PersonYear r)) return null;
            var m = new MindState();
            if (!lives.DriveWeights(person, year, m.Desire, m.Fear)) for (int k = 0; k < 5; k++) m.Desire[k] = m.Fear[k] = .2f;
            m.FearShare = r.FearShare; m.Reason = r.Reason; m.Future = r.Future; m.Fantasy = r.Fantasy;
            m.Spending = r.Spending; m.Saving = r.Saving; m.Debt = r.Debt; m.Assets = Math.Max(0, r.Wealth + r.Debt);
            m.Shares(Math.Max(1, r.Disposable));
            return m;
        }

        /// <summary>A group's mind: its adults' mean drives (up to 48 sampled in index order), with the scenario ledger's
        /// fear, reason and balance sheet when one runs.</summary>
        public static MindState Of(EconomicLives lives, Player p, int year, PlayerMindProgram.State state)
        {
            var m = new MindState { Group = true }; int n = 0;
            float[] d = new float[5], f = new float[5];
            if (lives != null && p?.Adults != null)
                for (int a = 0; a < p.Adults.Length && n < 48; a++)
                {
                    if (!lives.DriveWeights(p.Adults[a], year, d, f)) continue;
                    for (int k = 0; k < 5; k++) { m.Desire[k] += d[k]; m.Fear[k] += f[k]; }
                    n++;
                }
            for (int k = 0; k < 5; k++) { m.Desire[k] = n > 0 ? m.Desire[k] / n : .2f; m.Fear[k] = n > 0 ? m.Fear[k] / n : .2f; }
            if (p == null) return m;
            m.FearShare = state?.Fear ?? p.Fear; m.Reason = state?.Reason ?? p.Reason; m.Future = p.Future; m.Fantasy = state?.Fantasy ?? p.Fantasy;
            m.Spending = state?.Spending ?? p.Spending; m.Saving = state?.Saving ?? p.Saving;
            m.Assets = state?.Assets ?? Math.Max(0, p.Wealth + p.Debt); m.Debt = state?.Debt ?? p.Debt;
            m.Shares(m.Spending + m.Saving);
            return m;
        }
    }
}
