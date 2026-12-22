using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What is said while something has stopped, in the order in which it arrives.</summary>
    public static partial class ChainWords
    {
        static int stopMonth = -1;
        static string stopTitle, stopLine;

        /// <summary>The one sentence of a month without it.</summary>
        static string Stopped()
        {
            int month = Mathf.FloorToInt(ChainState.Month);
            string title = ChainState.Shock.Title;
            if (month == stopMonth && title == stopTitle) return stopLine;
            stopMonth = month;
            stopTitle = title;
            return stopLine = month < 1 ? $"{Upper(title)} has stopped.\nEveryone still has some stock."
                : $"Month {month} without {title}.\nWhat has no stock and no second source fails first.";
        }

        /// <summary>The first things a shock reaches, in order: "month 3: NVIDIA, 60% less".</summary>
        public static Card Shock(ChainShock s, ChainNet net, float month)
        {
            Card c = new Card { Title = "If " + s.Title + " stops", Accent = FrontierLaw.State, Source = "Simulated from who needs what, how long stocks last and how long another source takes; need and time are judged" };
            double lost = s.Lost(month);
            c.Text = month < 0.5f ? "Nothing is felt yet: everyone still has stock." : $"After {Mathf.RoundToInt(month)} months \u2248{Billions(lost)} a year of work cannot be done.";
            List<ChainNet.Node> hit = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && !float.IsNaN(s.Hit[n.Index]) && s.Hit[n.Index] <= month && !s.Stopped.Contains(n)) hit.Add(n);
            }

            hit.Sort((a, b) => ((1 - s.Made(b.Index, month)) * b.usd).CompareTo((1 - s.Made(a.Index, month)) * a.usd));
            for (int i = 0; i < hit.Count && i < 6; i++)
            {
                float loses = 1 - s.Made(hit[i].Index, month);
                c.Row(hit[i].name, $"\u2248{Mathf.RoundToInt(100 * loses)}% less, from month {Mathf.RoundToInt(s.Hit[hit[i].Index])}", loses, hit[i].Tint);
            }

            c.Button("Let it run again", ChainState.EndShock);
            return c;
        }
    }
}
