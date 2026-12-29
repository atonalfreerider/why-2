using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Economy.Land;
using Why.Economy.Layers;
using Why.Economy.Model;

namespace Why.Economy.UI
{
    /// <summary>
    /// "Where you stand": the viewer tells the model about their household with steppers (no keyboard, so it works with
    /// a mouse and with hands in the headset): age, household income, net worth, debt, saving, the industry they work in,
    /// whether they live with a partner, own their home or a business. The "you" view draws them on the hill
    /// (<see cref="HillYouLayer"/>) and this panel reads out the place: percentiles, rung, where each dollar they spend
    /// goes, the share of all wages and owners' income that goes to people ranked above them (the population's, not a
    /// trace of their purchases), two named distances (the cushion, the home counted, and independence), and the odds of
    /// people who stood there a decade ago with how many simulated adults they rest on and a 95% range. Nothing entered
    /// is stored or sent anywhere. Upright it is folded to one sentence of what was entered and a button to change it,
    /// so that the picture stands free above it. Shown in the "you" view.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class YouPanel : GraphModule
    {
        static readonly int[] Ages = { 18, 20, 22, 25, 28, 30, 33, 35, 38, 40, 43, 45, 48, 50, 53, 55, 58, 60, 63, 65, 68, 70, 75, 80, 85, 90 };
        static readonly double[] Incomes = { 0, 10e3, 15e3, 20e3, 25e3, 30e3, 35e3, 40e3, 45e3, 50e3, 60e3, 70e3, 80e3, 85e3, 90e3, 100e3, 120e3, 140e3, 160e3,
            180e3, 200e3, 250e3, 300e3, 400e3, 500e3, 750e3, 1e6, 2e6, 5e6, 10e6, 50e6, 100e6 };
        static readonly double[] Worths = { -100e3, -50e3, -20e3, -10e3, 0, 5e3, 10e3, 25e3, 50e3, 75e3, 100e3, 150e3, 190e3, 250e3, 300e3, 400e3, 500e3, 750e3,
            1e6, 1.5e6, 2e6, 3e6, 5e6, 10e6, 20e6, 50e6, 100e6, 1e9, 10e9, 100e9 };
        static readonly double[] Debts = { 0, 5e3, 10e3, 20e3, 30e3, 50e3, 75e3, 100e3, 120e3, 150e3, 200e3, 300e3, 400e3, 500e3, 750e3, 1e6, 2e6 };
        static readonly double[] Savings = { double.NaN, -.2, -.1, -.05, 0, .03, .05, .08, .1, .15, .2, .25, .3, .4, .5 };

        GraphRoot root;
        RectTransform canvasRect, panel, inputs, window;
        TextMeshProUGUI title, reading, note, household;
        Button median, unfold, edit;
        TextMeshProUGUI unfoldLabel, editLabel;
        HudBlocks hud;
        /// <summary>Upright the panel is folded to one sentence until the steppers or the reading are asked for.</summary>
        bool more, change;
        /// <summary>Folds the sheet to its sentence ("What if?" opened: upright the two would stand over each other).</summary>
        public static void Fold() => foldRequested = true;
        static bool foldRequested;
        /// <summary>The inputs' width, the height of the rows above the reading and the folded panel's height, in the panel's
        /// own units.</summary>
        const float InputsWidth = 390, ReadingTop = 272, FoldedHigh = 100;

        /// <summary>Upright, the room of the picture (screen pixels from the top): from under the heading (during the tour from
        /// the screen's head) to the top of the folded panel; zero on a wide screen.</summary>
        public static Vector2 Room { get; private set; }

        /// <summary>Upright, the upper edge of the opened sheet (screen pixels from the top), which stands over the picture's
        /// lower words; zero while it is folded and on a wide screen.</summary>
        public static float Sheet { get; private set; }
        readonly List<(TextMeshProUGUI value, Func<string> text)> values = new List<(TextMeshProUGUI, Func<string>)>();
        readonly List<int> industries = new List<int>();
        /// <summary>The reading on screen: the panel redraws whenever the layer publishes a new one (a reading always
        /// belongs to the inputs it was computed from, so the steppers and the text never disagree).</summary>
        YouModel.Result shownReading; bool seeded;
        /// <summary>The household its words were last written for (<see cref="YouState.Version"/>).</summary>
        int written = -1;
        float rowY;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            Canvas canvas = UiFactory.CreateCanvas("Where you stand", 47, transform);
            canvasRect = (RectTransform)canvas.transform;
            panel = UiFactory.Panel(canvas.transform, "You", new Color(.02f, .03f, .05f, .94f)).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1, 1);
            panel.anchoredPosition = new Vector2(-18, -176); panel.sizeDelta = new Vector2(392, 700);
            title = Text("Title", 15, 12, 10, 368, 22); title.text = "<b>WHERE YOU STAND</b>";
            note = Text("Note", 10.5f, 12, 32, 368, 30);
            note.text = "Tell the model about your household. Nothing you enter is stored or sent: it places you among the year's simulated population.";
            note.textWrappingMode = TextWrappingModes.Normal; note.color = new Color(.7f, .76f, .84f);
            rowY = 68;
            inputs = UiFactory.Rect(panel, "Inputs");
            Place(inputs, 0, 0, InputsWidth, ReadingTop);
            Stepper("Age", () => YouState.Inputs.Age.ToString(LandFacts.Ci), d => Change(i => { i.Age = Step(Ages, i.Age, d); return i; }));
            Stepper("Household income", () => Dollars(YouState.Inputs.Income) + " a year", d => Change(i => { i.Income = Step(Incomes, i.Income, d); return i; }));
            Stepper("Net worth", () => Dollars(YouState.Inputs.NetWorth), d => Change(i => { i.NetWorth = Step(Worths, i.NetWorth, d); return i; }));
            Stepper("Debt", () => Dollars(YouState.Inputs.Debt), d => Change(i => { i.Debt = Step(Debts, i.Debt, d); return i; }));
            Stepper("Saving", () => double.IsNaN(YouState.Inputs.Saving) ? "typical at your income" : LandFacts.Percent(YouState.Inputs.Saving) + " of after-tax income",
                d => Change(i => { i.Saving = StepSaving(i.Saving, d); return i; }));
            Stepper("Works in", () => IndustryName(YouState.Inputs.Industry), d => Change(i => { i.Industry = StepIndustry(i.Industry, d); return i; }));
            Toggle("Partner", 12, () => YouState.Inputs.Partnered ? "with a partner" : "single", () => Change(i => { i.Partnered = !i.Partnered; return i; }));
            Toggle("Home", 136, () => YouState.Inputs.Homeowner ? "owns a home" : "rents", () => Change(i => { i.Homeowner = !i.Homeowner; return i; }));
            Toggle("Business", 260, () => YouState.Inputs.Owner ? "owns a business" : "no business", () => Change(i => { i.Owner = !i.Owner; return i; }));
            // the reading scrolls inside its window where the panel has not room for all of it
            window = UiFactory.Rect(panel, "Window");
            window.gameObject.AddComponent<RectMask2D>();
            window.gameObject.AddComponent<Image>().color = Color.clear; // so that wheel and finger move it between its lines too
            reading = Text("Reading", 12, 0, 0, 368, 100);
            reading.transform.SetParent(window, false);
            reading.textWrappingMode = TextWrappingModes.Normal; reading.overflowMode = TextOverflowModes.Overflow;
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = window; scroll.content = reading.rectTransform; scroll.horizontal = false;
            scroll.scrollSensitivity = 30; scroll.movementType = ScrollRect.MovementType.Clamped;
            median = UiFactory.Button(panel, "Median", "Start from the median household", 11, Seed);
            unfold = UiFactory.Button(panel, "Unfold", "", 11, () => { more = !more; change = false; if (more) HillControls.Fold(); });
            unfoldLabel = unfold.GetComponentInChildren<TextMeshProUGUI>();
            household = Text("Household", 13, 12, 36, 396, 20);
            edit = UiFactory.Button(panel, "Change", "", 13, () => { change = !change; if (change) HillControls.Fold(); });
            editLabel = edit.GetComponentInChildren<TextMeshProUGUI>();
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            industries.Clear(); industries.Add(-1);
            var data = LandService.Model?.Data;
            if (data == null) return;
            for (int i = 0; i < data.Industries.Count; i++) if (data.Industries[i].TierIndex > 0) industries.Add(i);
            for (int i = 0; i < data.Industries.Count; i++) if (data.Industries[i].TierIndex == 0) industries.Add(i);
        }

        void Update()
        {
            if (!root || !root.IsLoaded) return;
            bool show = LandView.PresetId == "you";   // also during the tour: its "you" stop asks the viewer to use it
            panel.gameObject.SetActive(show);
            if (foldRequested || !show) { more = change = foldRequested = false; if (!show) return; }
            var r = YouState.Reading;
            if (!seeded && r != null && !YouState.Entered) Seed();
            Vector2 canvas = UiFactory.CanvasSize;
            bool portrait = ScreenLayout.IsPortrait;
            if (written != YouState.Version)
            {
                written = YouState.Version;
                foreach (var v in values) v.value.text = v.text();
                var i = YouState.Inputs;
                household.text = i.Age.ToString(LandFacts.Ci) + " years old, " + Dollars(i.Income) + " a year, " +
                    PersonLife.Money(Math.Abs(i.NetWorth)) + (i.NetWorth < 0 ? " owed" : " owned");
            }
            if (r != null && !ReferenceEquals(r, shownReading))
            {
                shownReading = r;
                title.text = "<b>WHERE YOU STAND</b> · " + r.Year;
                reading.text = Describe(r, YouState.ReadingInputs);
                reading.rectTransform.sizeDelta = new Vector2(368, reading.GetPreferredValues(reading.text, 368, 10000).y);
            }
            Layout(canvas, portrait);
        }

        /// <summary>Wide, the right column under the year, everything open. Upright, a sheet that ends above the key, so that
        /// the views' names stay open (during the tour above its card): one sentence, the steppers, or the sentence and the
        /// reading, which leave the "What if?" button free. Outside the tour the reading lies over the key: above it there was
        /// no room for its last lines, and nothing told that they were missing.</summary>
        void Layout(Vector2 canvas, bool portrait)
        {
            bool open = !portrait || more, folded = portrait && !more && !change, steppers = !portrait || change;
            float lift = portrait ? 30 : 0, from = portrait ? 64 : ReadingTop, width, height, x = 0;
            if (portrait)
            {
                hud ??= new HudBlocks(root);
                HudFrame f = hud.Measure(canvasRect, canvas);
                float bottom = hud.AboveKey(canvasRect, canvas), top = Mathf.Max(f.Title.Bottom, EconomyControls.Occupied.Bottom);
                top = Mathf.Max(top, HudBlocks.Chip.y / UiFactory.CanvasScale) + f.Gap;
                var director = Why.Director.DirectorMode.Current;
                if (root.TourActive && director != null && director.TryGetCardRect(out Rect card)) bottom = Mathf.Max(bottom, card.yMax + f.Gap);
                // (the picture keeps the room it has over the folded panel, whatever is opened)
                float ends = bottom + FoldedHigh;
                bool over = more && !root.TourActive;
                if (over) bottom = hud.AboveViews(canvasRect, canvas);
                width = Mathf.Min(420, canvas.x - 16);
                // only the reading gives way where there is little room, and keeps a few of its lines: the sentence and the steppers need all of theirs
                height = more ? Mathf.Max(from + 140, Mathf.Min(from + reading.rectTransform.sizeDelta.y + 48, canvas.y - bottom - top)) : folded ? FoldedHigh : ReadingTop - lift + 40;
                x = Mathf.Max(0, (width - InputsWidth) * .5f);
                if (over) { x += (canvas.x - 16 - width) * .5f; width = canvas.x - 16; }
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 0); panel.anchoredPosition = new Vector2(0, bottom);
                float head = root.TourActive ? 24f * Screen.width / 1080 : Mathf.Max(hud.HeadingFoot, HudBlocks.Chip.y);
                Stand(new Vector2(head, (canvas.y - ends) * UiFactory.CanvasScale));
                Sheet = folded ? 0 : (canvas.y - bottom - height) * UiFactory.CanvasScale;
            }
            else
            {
                float top = EconomyUiLayout.SideColumnTop; width = 392; height = Mathf.Min(700, canvas.y - top - 54);
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1, 1); panel.anchoredPosition = new Vector2(-18, -top);
                Stand(default);
                Sheet = 0;
            }
            panel.sizeDelta = new Vector2(width, height);
            // upright it stands over the picture, whose words must not show through
            panel.GetComponent<Image>().color = new Color(.02f, .03f, .05f, portrait ? 1 : .94f);
            title.rectTransform.anchoredPosition = new Vector2(folded ? 12 : 12 + x, -10);
            note.gameObject.SetActive(!portrait);
            inputs.gameObject.SetActive(steppers); inputs.anchoredPosition = new Vector2(x, lift);
            window.gameObject.SetActive(open);
            // as many whole lines as there is room for
            float line = reading.fontSize * reading.font.faceInfo.lineHeight / reading.font.faceInfo.pointSize;
            if (open) Place(window, 12 + x, from, 368, Mathf.Max(0, Mathf.Floor((height - from - 40) / line + .1f) * line));
            household.gameObject.SetActive(portrait && !change);
            Place(household.rectTransform, folded ? 12 : 12 + x, 36, width - 24, 20);
            unfold.gameObject.SetActive(portrait);
            unfoldLabel.text = more ? "Show less" : "Show the reading";
            edit.gameObject.SetActive(portrait && !more);
            editLabel.text = change ? "Done" : "Change";
            median.gameObject.SetActive(open);
            float foot = height - 32, half = (width - 30) * .5f;
            if (!portrait) Place((RectTransform)median.transform, 12, foot, 368, 24);
            else if (more)
            {
                Place((RectTransform)median.transform, 12 + x, foot, 240, 24);
                Place((RectTransform)unfold.transform, 258 + x, foot, 122, 24);
            }
            else
            {
                foot = height - 38;
                Place((RectTransform)edit.transform, 12, foot, half, 30);
                Place((RectTransform)unfold.transform, 18 + half, foot, half, 30);
            }
        }

        /// <summary>Publishes the picture's room, and has the view aim anew when it changes.</summary>
        static void Stand(Vector2 room)
        {
            if ((room - Room).sqrMagnitude < 16) return;
            Room = room;
            HillPresets.RefreshYouView();
        }

        /// <summary>Starts from the year's median household (the model's medians: household income, net worth per adult and
        /// the middle income's debt per adult, both doubled for a couple).</summary>
        void Seed()
        {
            var r = YouState.Reading; seeded = true;
            if (r == null) return;
            var i = YouState.Inputs;
            i.Income = Round(r.MedianIncome); i.NetWorth = Round(r.MedianWealth * (i.Partnered ? 2 : 1)); i.Saving = double.NaN;
            // the year's own debt too, else an early year stood with today's
            i.Debt = Round(r.MedianDebt * (i.Partnered ? 2 : 1));
            if (r.ModalIndustry >= 0) i.Industry = r.ModalIndustry;
            YouState.Set(i, false);
        }

        static string Describe(YouModel.Result r, YouModel.Inputs you)
        {
            var data = LandService.Model.Data;
            string Pct(double v) => LandFacts.Percent(v);
            string place = you.Industry >= 0 && you.Industry < data.Industries.Count && data.Industries[you.Industry].TierIndex > 0
                ? "on the hill of <b>" + data.Industries[you.Industry].Name + "</b>" : you.Industry >= 0 ? "on the valley floor beside the government that pays you" : "on the valley floor (no paying hill)";
            string wealthGroup = r.WealthGroup == 3 ? "the top 1% (the clouds)" : r.WealthGroup == 2 ? "the next 9%" : r.WealthGroup == 1 ? "the 50-90%" : "the bottom half";
            string s = "<b>Your altitude.</b> The " + Ord(r.IncomeRank) + " percentile of household income (" + Mobility.QuintileNames[r.Quintile] + ") and the " +
                Ord(r.WealthRank) + " of net worth among adults: " + wealthGroup + " by wealth. You stand " + place + ".\n\n";
            // the lives' fixed shares per kind of spending, as in the year readout's model line: not the markets' "sold by fear",
            // which Jev judged item by item
            s += "<b>Your dollar.</b> People at your income spend " + Pct(r.Fear) + " of their money moving away from a fear and buy fantasy with " + Pct(r.Fantasy) +
                " (the model's fixed shares for each kind of spending). " +
                "Of each dollar you spend, " + Cents(r.Wages) + " becomes wages, " + Cents(r.Owners) + " owners' surplus (" + Pct(r.Persuaded) + " of it sold by persuasion), " +
                Cents(r.Taxes) + " taxes, " + Cents(r.Upkeep) + " upkeep and " + Cents(r.Imports) + " leaves for imports: about " + PersonLife.Money(r.PaysOwners) +
                " a year to owners. Of all wages and owners' income in the simulated population, " + Pct(r.Uphill) + " goes to households ranked above you; " +
                "your spending is assumed to pay people the way everyone's does. The top 1% hold " + Pct(r.OwnersToTop1) + " of all income from ownership.\n\n";
            string years = r.YearsToIndependence == 0 ? "you are there" : double.IsNaN(r.YearsToIndependence) ? "not within a century at this saving" : "about " + r.YearsToIndependence.ToString("0", LandFacts.Ci) + " years away";
            s += "<b>Cushion: " + r.Cushion.ToString("0.0", LandFacts.Ci) + " years of spending</b> (your net worth, home included). " +
                "<b>Independence: " + PersonLife.Money(r.Independence) + "</b>, 25 years of spending to live on at a 4% yield: " + years +
                " at a 4% real return, saving " + Pct(r.Saving) + " of after-tax income (typical here " + Pct(r.TypicalSaving) + ").\n\n";
            if (r.OddsLines > 0)
            {
                string Odds(double share) => Pct(share) + " ±" + (100 * r.Margin(share)).ToString("0", LandFacts.Ci);
                string who = r.OddsAllAges ? "your fifth (every age: too few were " + Mobility.AgeBandNames[r.AgeBand] + ")" : "your fifth aged " + Mobility.AgeBandNames[r.AgeBand];
                s += "<b>Your odds.</b> Of adults in " + who + " ten years ago, " + Odds(r.Up) + " climbed, " + Odds(r.Stay) + " stayed and " + Odds(r.Down) + " fell " +
                     "(n ≈ " + r.OddsLines + " simulated; ± is a 95% range).";
                var m = HillMobilityLayer.Shown;
                if (m != null)
                {
                    var falls = m.Leading(false, 1.3, .04, 3); var climbs = m.Leading(true, 1.3, .04, 3);
                    if (falls.Count > 0) s += " Falls came with " + Join(falls, m, false) + ";";
                    if (climbs.Count > 0) s += " climbs with " + Join(climbs, m, true) + ".";
                }
            }
            s += "\n\n<size=85%><color=#8A96A6>A reading of a calibrated simulation, not advice: " + r.Neighbors + " simulated adults at your income stand behind the averages; each stands for 100,000 people.</color></size>";
            return s;
        }

        static string Join(List<Mobility.Cause> list, Mobility m, bool up)
        {
            var parts = new List<string>();
            foreach (var c in list) parts.Add(Mobility.CauseNames[(int)c] + " (" + LandFacts.Percent(m.ShareWith(c, up)) + ")");
            return string.Join(", ", parts);
        }

        // ------------------------------------------------------------------ steppers

        void Stepper(string label, Func<string> text, Action<int> step)
        {
            var name = Text(label, 12, 12, rowY + 3, 118, 20); name.text = label; name.color = new Color(.72f, .78f, .86f);
            name.transform.SetParent(inputs, false);
            var minus = UiFactory.Button(inputs, label + " -", "−", 14, () => step(-1)); Place((RectTransform)minus.transform, 132, rowY, 26, 24);
            var value = Text(label + " value", 12.5f, 162, rowY + 3, 182, 20); value.alignment = TextAlignmentOptions.Center; value.transform.SetParent(inputs, false);
            var plus = UiFactory.Button(inputs, label + " +", "+", 14, () => step(1)); Place((RectTransform)plus.transform, 348, rowY, 26, 24);
            values.Add((value, text)); rowY += 29;
        }

        void Toggle(string name, float x, Func<string> text, Action flip)
        {
            var b = UiFactory.Button(inputs, name, text(), 11, flip); Place((RectTransform)b.transform, x, rowY + 2, 118, 24);
            values.Add((b.GetComponentInChildren<TextMeshProUGUI>(), text));
        }

        static void Change(Func<YouModel.Inputs, YouModel.Inputs> edit) => YouState.Set(edit(YouState.Inputs));

        static int Step(int[] ladder, int value, int d)
        {
            int k = 0; while (k < ladder.Length - 1 && ladder[k] < value) k++;
            if (ladder[k] != value && d < 0) return ladder[Math.Max(0, k - 1)];
            return ladder[Math.Max(0, Math.Min(ladder.Length - 1, k + d))];
        }

        static double Step(double[] ladder, double value, int d)
        {
            int k = 0; while (k < ladder.Length - 1 && ladder[k] < value - 1e-6) k++;
            if (Math.Abs(ladder[k] - value) > 1e-6 && d < 0) return ladder[Math.Max(0, k - 1)];
            return ladder[Math.Max(0, Math.Min(ladder.Length - 1, k + d))];
        }

        static double StepSaving(double value, int d)
        {
            int k = 0;
            if (!double.IsNaN(value)) { k = 1; while (k < Savings.Length - 1 && Savings[k] < value - 1e-6) k++; }
            return Savings[Math.Max(0, Math.Min(Savings.Length - 1, k + d))];
        }

        int StepIndustry(int value, int d)
        {
            if (industries.Count == 0) return value;
            int k = Math.Max(0, industries.IndexOf(value));
            return industries[(k + d + industries.Count) % industries.Count];
        }

        static string IndustryName(int i)
        {
            var data = LandService.Model?.Data;
            return i < 0 || data == null || i >= data.Industries.Count ? "not working / retired" : data.Industries[i].Name;
        }

        static double Round(double v)
        {
            if (v <= 0) return 0;
            double mag = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1);
            return Math.Round(v / mag) * mag;
        }

        static string Dollars(double v) => (v < 0 ? "−" : "") + PersonLife.Money(Math.Abs(v));
        static string Cents(double share) => Mathf.RoundToInt((float)share * 100).ToString(LandFacts.Ci) + "¢";
        static string Ord(double share)
        {
            int p = Mathf.Clamp(Mathf.RoundToInt((float)share * 100), 1, 99);
            string suffix = p % 100 >= 11 && p % 100 <= 13 ? "th" : p % 10 == 1 ? "st" : p % 10 == 2 ? "nd" : p % 10 == 3 ? "rd" : "th";
            return p.ToString(LandFacts.Ci) + suffix;
        }

        TextMeshProUGUI Text(string name, float size, float x, float y, float w, float h)
        {
            var t = UiFactory.Text(panel, name, "", size, GraphStyle.Text); Place(t.rectTransform, x, y, w, h); return t;
        }

        static void Place(RectTransform r, float x, float y, float width, float height)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(width, height);
        }
    }
}
