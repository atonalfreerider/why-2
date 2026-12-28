using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Laws
{
    public sealed partial class ClocksLayer
    {
        // One clock. What stands in common to the four kinds of picture: its time (the laws speak, then time runs and what came arrives), and
        // under it which law came nearest, and why.

        /// <summary>When time has run to its end, and the moment it runs again from.</summary>
        float End, ReplayFrom;

        /// <summary>When it begins to run and how long it runs: what a test's "ran=" spans.</summary>
        float runsAt, runsFor;

        /// <summary>The curtain on its way from one moment to another, 0 to 1, in the time of the shared axis.</summary>
        float slide = 1, slideFrom, sliding;

        static float Clock(ClockRun r) => r != null && r.came.Length > 0 ? r.came[0][0] : 0;

        /// <summary>The clock of the picture at a share of the run, for a test: 0 before it, 1 after.</summary>
        float Held(float ran) => ran <= 0 ? ReplayFrom : ran >= 1 ? End + 1 : runsAt + ran * runsFor;

        void Timing(float begins, float lasts, float end, float again)
        {
            runsAt = begins;
            runsFor = lasts;
            End = end;
            ReplayFrom = again;
        }

        /// <summary>The words that stand under the picture of one clock: which came nearest, and why. from: when they come.</summary>
        void BuildOne()
        {
            dirtyOne = false;
            Vector2 size = UiFactory.CanvasSize;
            oneMesh.Begin(size, StageHigh);
            oneWords.Clear();
            ClearPaths();
            // said first: how much room they take decides how far the picture above them may reach
            SayUnder(size);
            switch (one.kind)
            {
                case "line" when one.runs != null && one.runs.Length > 0: Line(size); break;
                case "pairs" when one.rows != null: Pairs(size); break;
                case "share" when one.groups != null: Share(size); break;
                case "miss" when one.rows != null: Miss(size); break;
            }

            Under();
            oneMesh.Write(oneCut);
            laid = false;
        }

        /// <summary>The words under the picture, from the top: which came nearest, why, and how typical it is.</summary>
        readonly ClockWords.Word[] below = new ClockWords.Word[3];

        /// <summary>By how much they stand higher than usual: on a phone many lines move up, so that "More" stays clear of the row of views at
        /// the foot, and the picture above gives way by as much.</summary>
        float lift;

        /// <summary>Which law came nearest, why, and small how typical what is shown is. The why is what one is to take away.</summary>
        void SayUnder(Vector2 size)
        {
            bool tall = ScreenLayout.IsPortrait;
            ClockRun r = Run;
            string near = r != null ? r.near
                : one.won != null ? "Nearest" + (one.forecasts > 1 ? " over all " + one.forecasts.ToString("N0", plain) + " forecasts" : "") + ": " + one.won.name + "." : "";
            float x = 0.5f * size.x, y = tall ? size.y - 215 : size.y - 236, wrap = tall ? size.x - 28 : 1120;
            ClockWords.Word head = oneWords.Say(near, tall ? 16 : 22, Bright, new Vector2(x, y), new Vector2(0.5f, 1), wrap, TextAlignmentOptions.Top, true);
            head.Fixed = true;
            y += head.Size.y + (tall ? 5 : 7);
            ClockWords.Word why = oneWords.Say(one.why, tall ? 16 : 23, Plainly, new Vector2(x, y), new Vector2(0.5f, 1), wrap, TextAlignmentOptions.Top);
            why.Fixed = true;
            y += why.Size.y + (tall ? 4 : 8);
            ClockWords.Word among = null;
            if (r != null && !string.IsNullOrEmpty(r.among))
            {
                among = oneWords.Say(r.among, tall ? 13 : 15, Quietly, new Vector2(x, y), new Vector2(0.5f, 1), wrap, TextAlignmentOptions.Top);
                among.Fixed = true;
                y += among.Size.y + 4;
            }

            lift = tall ? Mathf.Max(0, y + 138 - size.y) : 0;
            (below[0], below[1], below[2]) = (head, why, among);
            foreach (ClockWords.Word w in below)
                if (w != null) w.At.y -= lift;
            under = y - lift;
        }

        /// <summary>When those words come, which the picture above has to say, and the law they lead to.</summary>
        void Under()
        {
            // the verdict waits until what came is drawn to its end
            float from = slide < 1 ? 0 : runsAt + runsFor + 0.2f;
            for (int i = 0; i < below.Length; i++)
                if (below[i] != null) below[i].From = from + (i == 0 ? 0 : i == 1 ? 0.3f : 0.5f);
            Lead(Run);
            underFrom = from + 0.6f;
        }

        /// <summary>Which law of the book the picture leads to: the one that came nearest, or else the best of those that spoke.</summary>
        void Lead(ClockRun r)
        {
            string near = r != null ? r.nearest : one.won?.id;
            Law nearest = Behind(near);
            leads = nearest ?? Behind(one.best_law?.id);
            leadWords = leads == null ? "" : (nearest != null ? "The rule: " : "A rule that spoke: ") + leads.name + "\u00A0\u203A";
            foldUnder = -1;
        }

        Law leads;
        string leadWords = "";

        /// <summary>Where the words under the picture end, and when they are all there.</summary>
        float under, underFrom;
    }
}
