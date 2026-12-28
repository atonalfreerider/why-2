using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    public sealed partial class ClocksLayer
    {
        // What a hand can take hold of at one clock: the curtain (a click runs it again, a drag moves it), the line of the case's clocks, the
        // neighbours to both sides, the way back, and "More", which unfolds what else there is to say.

        RectTransform frame, line, grab, panel;
        CanvasGroup frameGroup;
        FrontierWord before, next_, back, fold, rule, shut;
        Image bar, knob;
        readonly List<Image> dots = new List<Image>();
        TextMeshProUGUI firstClock, nowClock, lastClock, panelMore, panelMine, panelNote, panelSources;

        /// <summary>The moment under each dot, where all of them have room.</summary>
        readonly List<TextMeshProUGUI> moments = new List<TextMeshProUGUI>();

        const int MostNamed = 12;

        /// <summary>Above so many moments there are no dots: they would run into one smear. The rail and its handle say it.</summary>
        const int MostDots = 25;

        bool unfolded, grabStale = true;
        Rect panelAt;

        ClockCase framed;
        int framedRun = -1, framedShape = -1;
        float backWide, backAside = -1;
        float lineLeft, lineWide, dragFrom = float.NaN, foldUnder = -1, foldAcross = -1, foldDrawn, unfoldedDrawn;
        int dragRun;
        bool dragged;

        static Image Dot(Transform parent, string name, Color color)
        {
            Image i = UiFactory.Panel(parent, name, color, false);
            i.sprite = UiFactory.Rounded;
            i.type = Image.Type.Simple;
            return i;
        }

        void MakeFrame()
        {
            frame = UiFactory.Rect(canvas.transform, "Frame").Fill();
            frameGroup = frame.gameObject.AddComponent<CanvasGroup>();

            grab = UiFactory.Rect(frame, "Curtain");
            Image area_ = grab.gameObject.AddComponent<Image>();
            area_.color = Color.clear;
            FrontierDrag pull = grab.gameObject.AddComponent<FrontierDrag>();
            pull.Moved = Pull;
            pull.Ended = LetGo;
            FrontierUi.Clickable(grab.gameObject);

            line = UiFactory.Rect(frame, "Clocks of the case");
            Image area = line.gameObject.AddComponent<Image>();
            area.color = Color.clear;
            FrontierDrag along = line.gameObject.AddComponent<FrontierDrag>();
            along.Moved = Scrub;
            FrontierUi.Clickable(line.gameObject);
            bar = UiFactory.Panel(line, "Line", new Color(1, 1, 1, 0.35f), false);
            bar.sprite = null;
            for (int i = 0; i < 64; i++) dots.Add(Dot(line, "Clock", new Color(0.78f, 0.80f, 0.86f)));
            knob = Dot(line, "Here", Color.white);
            for (int i = 0; i < MostNamed; i++) moments.Add(FrontierUi.Bare(HudKit.Line(line, "Moment", "", 14, Quietly, FontStyles.Normal, TextAlignmentOptions.Center)));
            firstClock = FrontierUi.Bare(HudKit.Line(line, "First", "", 14, Quietly, FontStyles.Normal, TextAlignmentOptions.Center));
            lastClock = FrontierUi.Bare(HudKit.Line(line, "Last", "", 14, Quietly, FontStyles.Normal, TextAlignmentOptions.Center));
            nowClock = FrontierUi.Bare(HudKit.Line(line, "Now", "", 15, Bright, FontStyles.Normal, TextAlignmentOptions.Center));

            before = new FrontierWord(frame, "Before", "‹", 16, Quietly, () => Step(-1));
            next_ = new FrontierWord(frame, "After", "›", 16, Quietly, () => Step(1));
            back = new FrontierWord(frame, "All", "‹ All clocks", 16, Plainly, Close);
            fold = new FrontierWord(frame, "More", "More ›", 17, Plainly, () => Unfold(!unfolded));
            rule = new FrontierWord(frame, "Rule", "", 17, Plainly, () => Tell(leads));
            before.Reach = next_.Reach = back.Reach = fold.Reach = rule.Reach = 8;

            panel = HudKit.FramedPanel(canvas.transform, "More", 0.985f, true);
            TextMeshProUGUI Text(string name, float size, Color color)
            {
                TextMeshProUGUI t = UiFactory.Text(panel, name, "", size, color);
                t.textWrappingMode = TextWrappingModes.Normal;
                return t;
            }

            panelMore = Text("More", 19, Bright);
            panelMine = Text("Mine", 18, Plainly);
            panelNote = Text("Note", 15, Plainly);
            panelSources = Text("Sources", 14, Quietly);
            shut = new FrontierWord(panel, "Less", "Less", 16, Plainly, () => Unfold(false));
            shut.Reach = 8;
            panel.gameObject.SetActive(false);
            frame.gameObject.SetActive(false);
        }

        /// <summary>Folds out what else there is to say about the clock that is open, or folds it away.</summary>
        void Unfold(bool on)
        {
            if (panel == null) return;
            on &= inside && one != null;
            // the ten seconds before the line runs again count from the closing, not from before the reading
            if (unfolded && !on) oneTime = Mathf.Min(oneTime, End);
            unfolded = on;
            if (panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on);
            fold.Text.text = on ? "Less" : "More ›";
            if (!on) return;

            bool tall = ScreenLayout.IsPortrait;
            Vector2 size = UiFactory.CanvasSize;
            // in the middle of what a law's card leaves free
            unfoldedDrawn = Drawn;
            float drawn = tall ? 0 : unfoldedDrawn, wide = tall ? size.x - 24 : Mathf.Min(940, size.x - 2 * drawn - 24), pad = tall ? 16 : 26, inner = wide - 2 * pad;
            panelMore.fontSize = tall ? 16 : 19;
            panelMine.fontSize = tall ? 15 : 18;
            panelNote.fontSize = tall ? 13 : 15;
            panelSources.fontSize = tall ? 13 : 14;
            panelMore.text = one.more;
            panelMine.text = one.expected != null ? "Named before the clock ran: " + one.expected.name + ", " + one.sure.ToString(plain) + " in 100 sure." : "";
            panelNote.text = one.note;
            StringBuilder sources = new StringBuilder("Sources:");
            foreach (ClockSource s in one.sources) sources.Append('\n').Append(s.source).Append(": ").Append(s.what);
            panelSources.text = sources.ToString();

            float y = pad;
            foreach (TextMeshProUGUI t in new[] { panelMore, panelMine, panelNote, panelSources })
            {
                Vector2 s = HudKit.Measure(t, t.text, inner);
                HudKit.PlaceTopLeft(t.rectTransform, pad, y, new Vector2(inner, s.y));
                y += s.y + (tall ? 10 : 14);
            }

            shut.Place(wide - pad - 40, y + 10);
            y += 30 + pad * 0.5f;
            // (upright it stands above the two rows of the pictures' names)
            float foot = Mathf.Min(tall ? 114 : 92, Mathf.Max(4, size.y - y - 8));
            panel.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-drawn, foot), new Vector2(wide, y));
            panelAt = new Rect(0.5f * (size.x - wide) - drawn, foot, wide, y);
            panel.SetAsLastSibling();
        }

        /// <summary>The screen changed its shape.</summary>
        void LayFrame()
        {
            framedShape = -1;
            foldUnder = -1;
            if (unfolded) Unfold(true);
        }

        /// <summary>The words and dots of the frame, for the clock and the moment that are open.</summary>
        void Frame()
        {
            framed = one;
            framedRun = run;
            framedShape = ScreenLayout.Version;
            bool tall = ScreenLayout.IsPortrait;
            Vector2 size = UiFactory.CanvasSize;
            int n = book.Sorted.Count, at = book.Sorted.IndexOf(one);
            ClockCase earlier = book.Sorted[(at + n - 1) % n], later = book.Sorted[(at + 1) % n];
            float y = size.y - 35;

            before.Text.fontSize = next_.Text.fontSize = tall ? 26 : 16;
            before.Text.text = tall ? "‹" : "‹  " + earlier.name;
            next_.Text.text = tall ? "›" : later.name + "  ›";
            before.Place(tall ? 14 : 36, y);
            float w = next_.Fit();
            next_.Place(size.x - (tall ? 14 : 36) - w, y);

            back.Text.text = "‹ All " + n.ToString(plain) + " clocks";
            backWide = back.Fit();
            PlaceBack(size);

            int runs = one.runs?.Length ?? 0;
            bool many = runs > 1;
            line.gameObject.SetActive(many);
            grab.gameObject.SetActive(one.kind == "line" && runs > 0);
            if (!many) return;
            lineWide = tall ? size.x - 108 : Mathf.Clamp(size.x - 900, 420, 640);
            lineLeft = 0.5f * (size.x - lineWide);
            line.Place(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(lineLeft - 12, -y), new Vector2(lineWide + 24, 30));
            HudKit.PlaceTopLeft(bar.rectTransform, 12, 14, new Vector2(lineWide, 2));
            for (int i = 0; i < dots.Count; i++)
            {
                bool used = i < runs && runs <= MostDots;
                dots[i].gameObject.SetActive(used);
                if (!used) continue;
                const float d = 8;
                dots[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(12 + lineWide * one.runs[i].t, 0), new Vector2(d, d));
            }

            float x = 12 + lineWide * one.runs[run].t;
            knob.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(15, 15));
            knob.transform.SetAsLastSibling();
            firstClock.text = Short(one.runs[0]);
            lastClock.text = Short(one.runs[runs - 1]);
            nowClock.text = Short(one.runs[run]);
            float a = HudKit.Measure(firstClock, firstClock.text).x, b = HudKit.Measure(lastClock, lastClock.text).x, c = HudKit.Measure(nowClock, nowClock.text).x;
            // the open one under its knob, whole on the screen; the ends of the line beside it, on a phone under it, where the open one is not
            float now = Mathf.Clamp(lineLeft + x - 12, 0.5f * c + 6, size.x - 0.5f * c - 6) - lineLeft + 12;
            nowClock.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(now, -18), new Vector2(c + 4, 20));
            if (tall)
            {
                firstClock.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(46 - lineLeft + 12, -18), new Vector2(a + 4, 18));
                lastClock.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(size.x - 46 - lineLeft + 12, -18), new Vector2(b + 4, 18));
            }
            else
            {
                firstClock.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(2, 0), new Vector2(a + 4, 18));
                lastClock.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(lineWide + 22, 0), new Vector2(b + 4, 18));
            }

            float left = lineLeft + now - 12 - 0.5f * c, right = left + c;
            firstClock.gameObject.SetActive(run > 0 && (!tall || left > 46 + a + 10));
            lastClock.gameObject.SetActive(run < runs - 1 && (!tall || right < size.x - 46 - b - 10));

            // every moment under its dot, where no two would touch; else the open one and the two ends
            bool every = runs <= MostNamed;
            float taken = -1e6f;
            for (int i = 0; i < moments.Count; i++)
            {
                bool used = every && i < runs;
                if (used)
                {
                    moments[i].text = Short(one.runs[i]);
                    float wide = HudKit.Measure(moments[i], moments[i].text).x, middle = lineWide * one.runs[i].t + 12;
                    moments[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(middle, -18), new Vector2(wide + 4, 18));
                    every = middle - 0.5f * wide > taken + 9;
                    taken = middle + 0.5f * wide;
                }

                moments[i].gameObject.SetActive(used && i != run);
            }

            if (every)
            {
                nowClock.rectTransform.anchoredPosition = new Vector2(12 + lineWide * one.runs[run].t, -18);
                firstClock.gameObject.SetActive(false);
                lastClock.gameObject.SetActive(false);
            }
            else
            {
                foreach (TextMeshProUGUI m in moments) m.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// The way back to all clocks: under the buttons of the bar, and left of a law's card while one stands there; on a phone at the right, beside
        /// the way back to the clock.
        /// </summary>
        void PlaceBack(Vector2 size)
        {
            bool tall = ScreenLayout.IsPortrait;
            backAside = Aside;
            back.Place(size.x - (tall ? 14 : 24) - backWide - (tall ? 0 : LawCard.SideRoom * (1 - backAside) / (1 - Beside)), tall ? 103 : 100);
        }

        /// <summary>A moment as short as the line of clocks needs it: a town where each run is a town.</summary>
        string Short(ClockRun r) => one.id == "weather" ? r.line : r.clock;

        void Scrub(Vector2 screen, Camera _)
        {
            if (one?.runs == null) return;
            float x = screen.x / UiFactory.CanvasScale;
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < one.runs.Length; i++)
            {
                float d = Mathf.Abs(lineLeft + lineWide * one.runs[i].t - x);
                if (d >= least) continue;
                least = d;
                best = i;
            }

            held = float.NaN;
            Turn(best);
        }

        void Pull(Vector2 screen, Camera _)
        {
            float x = screen.x / UiFactory.CanvasScale;
            if (float.IsNaN(dragFrom))
            {
                dragFrom = x;
                dragRun = run;
                dragged = false;
            }

            int by = Mathf.RoundToInt((x - dragFrom) / 55f);
            dragged |= by != 0 || Mathf.Abs(x - dragFrom) > 8;
            held = float.NaN;
            Turn(dragRun + by);
        }

        void LetGo()
        {
            if (!dragged)
            {
                held = float.NaN;
                Replay();
            }

            dragFrom = float.NaN;
        }

        void TickFrame(bool may, float time, float dt)
        {
            bool on = may && inside && one != null && zoom > 0.75f && NextStage.Shown > 0.9f;
            if (frame.gameObject.activeSelf != on)
            {
                frame.gameObject.SetActive(on);
                // a hand on the curtain's handle is not told that it let go when the handle vanishes under it
                if (!on) dragFrom = float.NaN;
                framedShape = -1;
                grabStale = true;
            }

            if (unfolded && !may) Unfold(false);
            else if (unfolded && unfoldedDrawn != Drawn) Unfold(true); // the card beside it came or went
            if (!on) return;
            if (framed != one || framedRun != run || framedShape != ScreenLayout.Version) Frame();
            float a = Mathf.InverseLerp(0.75f, 1, zoom);
            if (frameGroup.alpha != a) frameGroup.alpha = a;

            if (backAside != Aside) PlaceBack(UiFactory.CanvasSize);

            // "More" stands under the why, once that is there
            float said = Mathf.Clamp01((time - underFrom) / 0.45f);
            Vector2 size = UiFactory.CanvasSize;
            float drawn = Drawn;
            if (foldUnder != under || foldAcross != size.x || foldDrawn != drawn)
            {
                foldUnder = under;
                foldAcross = size.x;
                foldDrawn = drawn;
                // and beside it the law it leads to
                rule.Text.text = leadWords;
                float m = fold.Fit(), w = leads != null ? rule.Fit() + 44 : 0;
                if (m + w > size.x - 28)
                {
                    // on a phone its name alone
                    rule.Text.text = leads.name + "\u00A0\u203A";
                    w = rule.Fit() + 44;
                }

                float x = 0.5f * (size.x - m - w) - drawn;
                fold.Place(x, under + 13);
                if (leads != null) rule.Place(x + m + 44, under + 13);
            }

            fold.Rest = new Color(Plainly.r, Plainly.g, Plainly.b, unfolded ? 0 : said);
            fold.Show(said > 0.01f && !unfolded);
            rule.Rest = fold.Rest;
            rule.Show(said > 0.01f && !unfolded && leads != null);

            // the handle follows the curtain only when something has moved
            if (grabStale && grab.gameObject.activeSelf && root.Rig.Cam != null)
            {
                grabStale = false;
                float scale = UiFactory.CanvasScale;
                Camera cam = root.Rig.Cam;
                Vector2 high = (Vector2)cam.WorldToScreenPoint(oneRoot.TransformPoint(oneMesh.Place(curtainAt, curtainFrom))) / scale;
                Vector2 low = (Vector2)cam.WorldToScreenPoint(oneRoot.TransformPoint(oneMesh.Place(curtainAt, curtainTo))) / scale;
                grab.Place(Vector2.zero, new Vector2(0.5f, 0), new Vector2(Mathf.Round(low.x), Mathf.Round(low.y)), new Vector2(48, Mathf.Round(high.y - low.y)));
            }

            before.Tick(dt);
            next_.Tick(dt);
            back.Tick(dt);
            fold.Tick(dt);
            rule.Tick(dt);
            if (unfolded) shut.Tick(dt);
        }
    }
}
