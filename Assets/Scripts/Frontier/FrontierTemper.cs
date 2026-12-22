using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The temper of any actor, a person, a company or a state, in three settings from 0 to 1: how far it looks ahead, how much it
    /// stakes on what may fail, and how much of what it does guards against others. A person's follow from the five traits
    /// (<see cref="FrontierPerson.Traits"/>, 40 to 47% of their differences inherited); a company's and a state's were judged by Jev.
    /// </summary>
    public readonly struct Temper
    {
        public readonly float Ahead, Bold, Guard;

        public Temper(float ahead, float bold, float guard)
        {
            Ahead = Mathf.Clamp01(ahead);
            Bold = Mathf.Clamp01(bold);
            Guard = Mathf.Clamp01(guard);
        }

        /// <summary>From the data files' three numbers; the middle when they are missing.</summary>
        public static Temper From(float[] v) => v != null && v.Length > 2 ? new Temper(v[0], v[1], v[2]) : new Temper(0.5f, 0.35f, 0.4f);

        /// <summary>What stands out, in plain words: "looks far ahead, bets big". Empty when nothing does.</summary>
        public string Words
        {
            get
            {
                List<string> w = new List<string>(3);
                if (Ahead > 0.72f) w.Add("looks far ahead");
                else if (Ahead < 0.36f) w.Add("lives for today");
                if (Bold > 0.6f) w.Add("bets big");
                else if (Bold < 0.2f) w.Add("repeats what works");
                if (Guard > 0.62f) w.Add("is always on guard");
                else if (Guard < 0.24f) w.Add("trusts others");
                return string.Join(", ", w);
            }
        }
    }
}
