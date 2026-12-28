using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Economy.Land;
using Why.Economy.Layers;
using Why.UI;

namespace Why.Economy.UI
{
    /// <summary>
    /// The season's controls (SPEC 5.6), shown in the society and betrayal views (never during the tour): play / pause,
    /// one round forward and replay (<see cref="LandView"/>); the season's settings, each stepped with arrows (forgiveness
    /// by the higher OS, by everyone or by nobody; the chance of a mistake; the chance of meeting again; polarization;
    /// partner choice), every change rerunning the season on a worker through <see cref="EconomyState.SetSocial"/> while
    /// playback goes on at the current round; Betray, which makes the selected tie's player betray its partner at the
    /// next round (<see cref="EconomyState.QueueIncident"/>); and the generated readout of the round on screen
    /// ("Round 96 · cooperation 0.73 (opened at 0.33) · in-group 0.74 / out-group 0.73 · co-partisan 0.74 / cross 0.69 ·
    /// 4 coalitions") with the help line on why tit for tat wins.
    /// <para>Landscape: a framed panel at the bottom-left, above the land legend and the HUD's legend
    /// (<see cref="EconomyUiLayout.SocialBox"/>). Portrait: a sheet that ends above the key, so that the key and the views'
    /// names stay open: folded to the four buttons and the round's cooperation; one button unfolds the settings, one a line,
    /// the readout and the help. The box it takes is <see cref="Occupied"/> (canvas units, empty while
    /// hidden), read by the economy UI's layout (<see cref="HudBlocks"/>).</para>
    /// </summary>
    [GraphScenes(GraphScene.Economy)]
    public sealed class SocialPanel : GraphModule
    {
        /// <summary>Above the HUD (40), below the director's tour panel (50) and the HUD's overlay (200).</summary>
        const int SortingOrder = 45;

        /// <summary>Landscape width; rows, arrows, the name column; the readout's and the help's widths (reference pixels).</summary>
        const float LandscapeWidth = 380f, RowHeight = 26f, RowGap = 4f, ArrowWidth = 24f, NameWidth = 118f, TitleHeight = 18f,
            ButtonGap = 6f;

        const float FadeSpeed = 4f;

        /// <summary>The views the panel belongs to.</summary>
        static readonly string[] Views = { "society", "betrayal" };

        /// <summary>The settings' steps (5.6 ranges: mistakes 0-0.20, meeting again 0.50-0.99, polarization 0-2).</summary>
        static readonly float[] NoiseSteps = { 0f, 0.01f, 0.02f, 0.05f, 0.1f, 0.15f, 0.2f };

        static readonly float[] ContinuationSteps = { 0.5f, 0.67f, 0.8f, 0.9f, 0.95f, 0.99f };
        static readonly float[] PolarizationSteps = { 0f, 0.5f, 1f, 1.5f, 2f };
        static readonly string[] ForgiveNames = { "by the higher OS", "everyone", "nobody" };

        const string Help =
            "Tit for tat cannot be exploited by always-defect once the chance of meeting again is at least (T − R)/(T − P) = 0.5; " +
            "it never outscores its partner head to head, it wins by doing well with everyone.";

        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        /// <summary>The canvas box the panel takes while shown (empty otherwise); canvas units of a <see cref="UiFactory.CreateCanvas"/> canvas.</summary>
        public static UiBox Occupied { get; private set; } = UiBox.Empty;

        /// <summary>A labeled value with an arrow on each side.</summary>
        sealed class Stepper
        {
            public RectTransform Rect;
            public TextMeshProUGUI Name, Value;
            public Button Prev, Next;
        }

        enum Setting
        {
            Forgive,
            Noise,
            Continuation,
            Polarization,
            Rewire
        }

        GraphRoot root;
        RectTransform canvasRect, panel;
        TextMeshProUGUI title, readout, help;
        Button play, step, replay, betray, unfold;
        TextMeshProUGUI playLabel, unfoldLabel;
        Image fill;
        /// <summary>Upright: the settings, the whole readout and the help are unfolded.</summary>
        bool more, shownPortrait;
        Stepper[] steppers;
        UiFade fade;
        HudBlocks hud;
        bool loaded, inView;
        int seenVersion = -1, seenRound = -1, laidOutVersion = -1;
        bool seenPlaying;
        SocialSeasonResult seenSeason;
        HudFrame laidOutFrame;
        string loggedProblems = "";
        readonly List<string> problems = new List<string>();

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            Canvas canvas = UiFactory.CreateCanvas("SocialPanel", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;
            panel = HudKit.FramedPanel(canvasRect, "Social", 1f, true);
            fill = panel.Find("Fill").GetComponent<Image>();

            title = HudKit.Line(panel, "Title", "A SEASON OF TIT FOR TAT", HudKit.SizeSmall, GraphStyle.TextDim, FontStyles.Bold);
            title.characterSpacing = 12;
            play = HudKit.Button(panel, "Play", "Play", HudKit.SizeSmall, TogglePlay);
            playLabel = play.GetComponentInChildren<TextMeshProUGUI>();
            step = HudKit.Button(panel, "Step", "Step", HudKit.SizeSmall, LandView.Step);
            replay = HudKit.Button(panel, "Replay", "Replay", HudKit.SizeSmall, LandView.Replay);
            betray = HudKit.Button(panel, "Betray", "Betray", HudKit.SizeSmall, Betray);
            steppers = new[]
            {
                AddStepper("Forgiveness", Setting.Forgive),
                AddStepper("Mistakes", Setting.Noise),
                AddStepper("Meeting again", Setting.Continuation),
                AddStepper("Polarization", Setting.Polarization),
                AddStepper("Partner choice", Setting.Rewire)
            };
            readout = UiFactory.Text(panel, "Readout", "", HudKit.SizeSmall, GraphStyle.Text);
            help = UiFactory.Text(panel, "Help", Help, HudKit.SizeSmall - 1, HudKit.TextFaint);

            unfold = HudKit.Button(panel, "Unfold", "", HudKit.SizeSmall, () => { more = !more; seenRound = -1; laidOutVersion = -1; });
            unfoldLabel = unfold.GetComponentInChildren<TextMeshProUGUI>();

            fade = new UiFade(panel.gameObject, 0, FadeSpeed, true);
            root.FocusChanged += OnFocusChanged;
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            hud = new HudBlocks(root);
            loaded = true;
            OnFocusChanged(root.CurrentPreset);
            Sync();
        }

        void OnDestroy()
        {
            if (root != null) root.FocusChanged -= OnFocusChanged;
            Occupied = UiBox.Empty;
        }

        void OnFocusChanged(ViewPreset preset)
        {
            inView = preset != null && Array.IndexOf(Views, preset.Id) >= 0;
            if (more) { more = false; seenRound = -1; laidOutVersion = -1; }
        }

        Stepper AddStepper(string name, Setting setting)
        {
            Stepper s = new Stepper { Rect = UiFactory.Rect(panel, name) };
            s.Name = HudKit.Line(s.Rect, "Name", name, HudKit.SizeSmall, GraphStyle.TextDim, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            s.Prev = HudKit.Button(s.Rect, "Prev", "<", HudKit.SizeBody, () => Change(setting, -1));
            s.Value = HudKit.Line(s.Rect, "Value", "", HudKit.SizeSmall, GraphStyle.Text, FontStyles.Normal, TextAlignmentOptions.Midline);
            s.Next = HudKit.Button(s.Rect, "Next", ">", HudKit.SizeBody, () => Change(setting, 1));
            return s;
        }

        // ------------------------------------------------------------------ actions

        static void TogglePlay() => LandView.Play(!LandView.Playing);

        /// <summary>The selected tie's betrayal at the next round (the social layer runs it and plays into it).</summary>
        static void Betray()
        {
            if (EconomyState.SelectedTie >= 0) EconomyState.QueueIncident(EconomyState.SelectedTie);
        }

        /// <summary>Moves one setting a step and hands them all to the shared state (the land reruns the season on a worker).</summary>
        static void Change(Setting setting, int direction)
        {
            SocialSettings s = EconomyState.Social;
            switch (setting)
            {
                case Setting.Forgive:
                    s.Forgive = (byte)((s.Forgive + direction + 3) % 3);
                    break;
                case Setting.Noise:
                    s.Noise = NoiseSteps[StepIndex(NoiseSteps, s.Noise, direction)];
                    break;
                case Setting.Continuation:
                    s.Continuation = ContinuationSteps[StepIndex(ContinuationSteps, s.Continuation, direction)];
                    break;
                case Setting.Polarization:
                    s.Polarization = PolarizationSteps[StepIndex(PolarizationSteps, s.Polarization, direction)];
                    break;
                default:
                    s.Rewire = !s.Rewire;
                    break;
            }

            EconomyState.SetSocial(s);
        }

        static int StepIndex(float[] steps, float value, int direction) => Mathf.Clamp(Nearest(steps, value) + direction, 0, steps.Length - 1);

        static int Nearest(float[] steps, float value)
        {
            int best = 0;
            for (int i = 1; i < steps.Length; i++)
            {
                if (Mathf.Abs(steps[i] - value) < Mathf.Abs(steps[best] - value)) best = i;
            }

            return best;
        }

        // ------------------------------------------------------------------ texts

        /// <summary>Shows the shared state's settings and what the buttons can do now.</summary>
        void Sync()
        {
            seenVersion = EconomyState.Version;
            SocialSettings s = EconomyState.Social;
            steppers[0].Value.text = ForgiveNames[Mathf.Clamp(s.Forgive, 0, 2)];
            steppers[1].Value.text = Percent(s.Noise);
            steppers[2].Value.text = Percent(s.Continuation);
            steppers[3].Value.text = "×" + s.Polarization.ToString("0.#", Ci);
            steppers[4].Value.text = s.Rewire ? "on" : "off";
            int noise = Nearest(NoiseSteps, s.Noise), again = Nearest(ContinuationSteps, s.Continuation),
                polar = Nearest(PolarizationSteps, s.Polarization);
            steppers[1].Prev.interactable = noise > 0;
            steppers[1].Next.interactable = noise < NoiseSteps.Length - 1;
            steppers[2].Prev.interactable = again > 0;
            steppers[2].Next.interactable = again < ContinuationSteps.Length - 1;
            steppers[3].Prev.interactable = polar > 0;
            steppers[3].Next.interactable = polar < PolarizationSteps.Length - 1;
            betray.interactable = EconomyState.SelectedTie >= 0 && EconomyState.PendingIncident < 0;
        }

        /// <summary>
        /// "Round 96 · cooperation 0.73 (opened at 0.33) · in-group 0.74 / out-group 0.73 · co-partisan 0.74 / cross 0.69 ·
        /// 4 coalitions" for the season and round on screen, plus the betrayal when the season has one.
        /// </summary>
        static string Readout(SocialSeasonResult s, int round)
        {
            if (s?.Cooperation == null || s.Cooperation.Length == 0) return "The season is not computed yet.";
            int t = Mathf.Clamp(round, 0, s.Cooperation.Length - 1);
            string line = "Round " + t.ToString(Ci) + " · cooperation " + Num(s.Cooperation[t]) + " (opened at " + Num(s.Cooperation[0]) +
                          ") · in-group " + Num(s.SameGroup[t]) + " / out-group " + Num(s.OtherGroup[t]) + " · co-partisan " +
                          Num(s.CoPartisan[t]) + " / cross " + Num(s.CrossPartisan[t]) + " · " +
                          SocialLayer.CoalitionsAt(s, t).ToString(Ci) + " coalitions";
            if (s.Incident.HasValue)
            {
                Incident inc = s.Incident.Value;
                line += "\nA betrayal in round " + inc.Round.ToString(Ci) + ": " + s.Hit.ToString(Ci) + " players hit, calm after " +
                        s.CalmAfter.ToString(Ci) + " rounds.";
            }

            return line;
        }

        /// <summary>The folded sheet's one line.</summary>
        static string Brief(SocialSeasonResult s, int round)
        {
            if (s?.Cooperation == null || s.Cooperation.Length == 0) return "The season is not computed yet.";
            int t = Mathf.Clamp(round, 0, s.Cooperation.Length - 1);
            return "Round " + t.ToString(Ci) + " · cooperation " + Num(s.Cooperation[t]) + " (simulated)";
        }

        static string Num(float v) => v.ToString("0.00", Ci);

        static string Percent(float v)
        {
            float p = 100 * v;
            return p.ToString(Mathf.Abs(p - Mathf.Round(p)) < 0.05f ? "0" : "0.#", Ci) + "%";
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (!loaded) return;
            bool show = inView && !root.TourActive && SocialLayer.Shown != null;
            if (show != fade.Shown)
            {
                fade.Show(show);
                if (show) laidOutVersion = -1; // measure the texts again now that they are active
            }

            if (EconomyState.Version != seenVersion) Sync();
            if (LandView.Playing != seenPlaying)
            {
                seenPlaying = LandView.Playing;
                playLabel.text = seenPlaying ? "Pause" : "Play";
            }

            SocialSeasonResult season = SocialLayer.Shown;
            if (ScreenLayout.IsPortrait != shownPortrait) { shownPortrait = ScreenLayout.IsPortrait; seenRound = -1; }
            if (LandView.Round != seenRound || !ReferenceEquals(season, seenSeason))
            {
                seenRound = LandView.Round;
                seenSeason = season;
                string text = shownPortrait && !more ? Brief(season, seenRound) : Readout(season, seenRound);
                if (readout.text != text)
                {
                    // another number of lines, or the folded line for the full readout: the sheet is laid out again
                    bool lines = readout.text.Contains("\n") != text.Contains("\n") || readout.text.Contains("opened at") != text.Contains("opened at");
                    readout.text = text;
                    if (lines) laidOutVersion = -1;
                }
            }
        }

        void LateUpdate()
        {
            fade.Tick(GraphTime.Delta);
            if (!loaded || !fade.Shown && fade.Alpha <= 0.001f)
            {
                Occupied = UiBox.Empty;
                return;
            }

            // the frame without this panel's own box (it keeps clear of the others' and of the bowl)
            HudFrame f = hud.Measure(canvasRect, UiFactory.CanvasSize);
            f.SocialPanel = UiBox.Empty;
            if (laidOutVersion == ScreenLayout.Version && f.Near(laidOutFrame)) return;
            laidOutVersion = ScreenLayout.Version;
            laidOutFrame = f;
            bool portrait = f.Portrait;
            // unfolded it stands over the land's foot, which must not show through
            Color body = UiFactory.PanelColor;
            body.a = portrait && !more ? .94f : 1;
            fill.color = body;
            if (portrait)
            {
                // above the key, so that the views' names stay open: the way out of the view
                float width = Mathf.Min(440, f.Canvas.x - 16), h = Content(width - 2 * HudKit.Pad, false);
                float foot = f.Legend.IsEmpty ? f.Canvas.y - 8 : f.Legend.Y - f.Gap;
                float scale = Mathf.Min(1, (foot - f.Title.Bottom - f.Gap) / h);
                Occupied = new UiBox((f.Canvas.x - width * scale) * .5f, foot - h * scale, width * scale, h * scale);
                Apply(Occupied, width, h, scale);
            }
            else
            {
                float h = Content(LandscapeWidth - 2 * HudKit.Pad, true);
                Occupied = EconomyUiLayout.SocialBox(f, LandscapeWidth, h, out float scale);
                Apply(Occupied, LandscapeWidth, h, scale);
            }

            problems.Clear();
            // upright it stands over the land's foot by design: only the wide panel is checked against the bowl and the blocks
            if (!portrait) EconomyUiLayout.Check(f, "social panel", Occupied, problems, false);
            string text = string.Join("; ", problems);
            if (text == loggedProblems) return;
            loggedProblems = text;
            if (text.Length > 0) Debug.LogWarning("[Why] SocialPanel layout: " + text);
        }

        /// <summary>Places the panel by its top-left corner at a box, its content laid out at width × height, drawn at a scale.</summary>
        void Apply(UiBox box, float width, float height, float scale)
        {
            panel.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(box.X, -box.Y), new Vector2(width, height));
            panel.localScale = new Vector3(scale, scale, 1);
        }

        /// <summary>Places the panel's content in a column of the given inner width; returns the panel's height.</summary>
        float Content(float inner, bool landscape)
        {
            float y = HudKit.Pad - 2;
            title.gameObject.SetActive(landscape);
            if (landscape)
            {
                HudKit.PlaceTopLeft(title.rectTransform, HudKit.Pad, y, new Vector2(inner, TitleHeight));
                y += TitleHeight + RowGap;
            }

            // play / step / replay / betray in one row
            float bw = (inner - 3 * ButtonGap) / 4;
            Button[] row = { play, step, replay, betray };
            for (int i = 0; i < row.Length; i++)
            {
                HudKit.PlaceTopLeft((RectTransform)row[i].transform, HudKit.Pad + i * (bw + ButtonGap), y, new Vector2(bw, RowHeight));
            }

            y += RowHeight + RowGap + 2;
            bool open = landscape || more;
            foreach (Stepper s in steppers)
            {
                s.Rect.gameObject.SetActive(open);
                if (!open) continue;
                PlaceStepper(s, HudKit.Pad, y, inner, NameWidth);
                y += RowHeight + RowGap;
            }

            y += RowGap;
            y = Wrapped(readout, y, inner) + RowGap;
            help.gameObject.SetActive(open);
            if (open) y = Wrapped(help, y, inner);
            unfold.gameObject.SetActive(!landscape);
            if (!landscape)
            {
                unfoldLabel.text = more ? "Show less" : "Change the season";
                y += RowGap;
                HudKit.PlaceTopLeft((RectTransform)unfold.transform, HudKit.Pad, y, new Vector2(inner, RowHeight));
                y += RowHeight;
            }

            return y + HudKit.Pad - 2;
        }

        /// <summary>A stepper's name, arrows and value inside a cell of the given width (top-left at x, y).</summary>
        static void PlaceStepper(Stepper s, float x, float y, float width, float nameWidth)
        {
            HudKit.PlaceTopLeft(s.Rect, x, y, new Vector2(width, RowHeight));
            HudKit.PlaceTopLeft(s.Name.rectTransform, 0, 0, new Vector2(nameWidth, RowHeight));
            float valueWidth = width - nameWidth - 2 * ArrowWidth - 8;
            HudKit.PlaceTopLeft((RectTransform)s.Prev.transform, nameWidth + 2, 2, new Vector2(ArrowWidth, RowHeight - 4));
            HudKit.PlaceTopLeft(s.Value.rectTransform, nameWidth + ArrowWidth + 4, 0, new Vector2(valueWidth, RowHeight));
            HudKit.PlaceTopLeft((RectTransform)s.Next.transform, width - ArrowWidth, 2, new Vector2(ArrowWidth, RowHeight - 4));
        }

        /// <summary>A wrapped text below y at the width; returns the y below it.</summary>
        static float Wrapped(TextMeshProUGUI t, float y, float width)
        {
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            float height = HudKit.Measure(t, t.text, width).y;
            HudKit.PlaceTopLeft(t.rectTransform, HudKit.Pad, y, new Vector2(width, height));
            return y + height;
        }
    }
}
