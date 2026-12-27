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
            switch (one.kind)
            {
                case "line" when one.runs != null && one.runs.Length > 0: Line(size); break;
                case "pairs" when one.rows != null: Pairs(size); break;
                case "share" when one.groups != null: Share(size); break;
                case "miss" when one.rows != null: Miss(size); break;
            }

            Under(size);
            oneMesh.Write(oneCut);
            laid = false;
        }

        /// <summary>Which law came nearest, why, and small how typical what is shown is. The why is what one is to take away.</summary>
        void Under(Vector2 size)
        {
            bool tall = ScreenLayout.IsPortrait;
            ClockRun r = Run;
            string near = r != null ? r.near
                : one.won != null ? "Nearest" + (one.forecasts > 1 ? " over all " + one.forecasts.ToString("N0", plain) + " forecasts" : "") + ": " + one.won.name + "." : "";
            float x = 0.5f * size.x, y = tall ? size.y - 215 : size.y - 236, wrap = tall ? size.x - 28 : 1120;
            float from = slide < 1 ? 0 : runsAt + 0.3f * runsFor;
            int first = oneWords.Count;
            ClockWords.Word head = oneWords.Say(near, tall ? 16 : 22, Bright, new Vector2(x, y), new Vector2(0.5f, 1), wrap, TextAlignmentOptions.Top, true);
            head.Fixed = true;
            head.From = from;
            y += head.Size.y + (tall ? 5 : 7);
            ClockWords.Word why = oneWords.Say(one.why, tall ? 16 : 23, Plainly, new Vector2(x, y), new Vector2(0.5f, 1), wrap, TextAlignmentOptions.Top);
            why.Fixed = true;
            why.From = from + 0.3f;
            y += why.Size.y + (tall ? 4 : 8);
            if (r != null && !string.IsNullOrEmpty(r.among))
            {
                ClockWords.Word among = oneWords.Say(r.among, tall ? 13 : 15, Quietly, new Vector2(x, y), new Vector2(0.5f, 1), wrap, TextAlignmentOptions.Top);
                among.Fixed = true;
                among.From = from + 0.5f;
                y += among.Size.y + 4;
            }

            // on a phone many lines move up, so that "More" stays clear of the row of views at the foot
            float lift = tall ? Mathf.Max(0, y + 111 - size.y) : 0;
            for (int i = first; i < oneWords.Count; i++) oneWords[i].At.y -= lift;
            under = y - lift;
            Lead(r);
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
