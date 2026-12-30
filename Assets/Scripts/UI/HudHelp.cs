using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Why.UI
{
    /// <summary>
    /// The controls sheet (H or ?): a centered panel of columns over a dimmed backdrop (three in the universe, whose
    /// third is about the present, and three in the economy, whose third lists its views); on a portrait screen the
    /// columns stack into one, which is moved with the wheel or a finger.
    /// Views are listed from the preset catalog, so new presets appear automatically: the universe's numbered
    /// ones (its time track names them all), and every one of the economy's, by chapter (most have no key, so the
    /// sheet is where a viewer learns they exist). Closes with H, ?, Esc or a click outside.
    /// </summary>
    public sealed class HudHelp
    {
        const float PanelPad = 28f;
        const float KeyWidth = 160f;
        const float ActionWidth = 240f;
        const float ColumnWidth = KeyWidth + ActionWidth;
        const float ColumnGap = 40f;
        const float RowGap = 7f;
        const float SectionGap = 16f;
        const float CloseSize = 34f;

        readonly UiFade fade;
        readonly RectTransform panel, window, content, leftColumn, rightColumn, thirdColumn;
        // over the new pictures of "Your life" the sheet says four things about them and nothing about the graph
        readonly RectTransform lifeColumn;
        readonly float lifeHeight;
        readonly TextMeshProUGUI title;
        readonly ScrollRect scroll;
        readonly TextMeshProUGUI hint;
        readonly Vector2 hintSize;
        readonly RectTransform closer;
        readonly TextMeshProUGUI more;   // under the last whole row: the sheet goes on below
        readonly float columnsTop, leftHeight, rightHeight, thirdHeight;
        Vector2 canvas;
        bool upright;

        /// <summary>The least letters of the sheet: its headings and the way out.</summary>
        static float Small => GraphScene.IsEconomy || GraphScene.IsPersonal ? HudKit.SizeSmall : HudKit.SizeBody;

        /// <summary>True while the sheet is open (or opening).</summary>
        public bool Open => fade.Shown;

        public HudHelp(Transform parent)
        {
            RectTransform root = UiFactory.Rect(parent, "Help").Fill();

            // clicking the dimmed backdrop closes the sheet
            Image backdrop = UiFactory.Rect(root, "Backdrop").Fill().gameObject.AddComponent<Image>();
            backdrop.color = new Color(0, 0, 0, 0.45f);
            Button close = backdrop.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.navigation = new Navigation { mode = Navigation.Mode.None };
            close.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                Show(false);
            });

            // over the universe's bright lines and names less would let them through the sheet's own words
            panel = HudKit.FramedPanel(root, "Panel", GraphScene.IsEconomy ? 0.94f : 1f, true);

            title = HudKit.Line(panel, "Title", "Exploring the graph", HudKit.SizeTitle,
                GraphStyle.Text, FontStyles.Bold);
            Vector2 titleSize = HudKit.FitText(title);
            HudKit.PlaceTopLeft(title.rectTransform, PanelPad, PanelPad - 4, titleSize);

            hint = HudKit.Line(panel, "Hint", "H, ? or Esc to close", Small, HudKit.TextFaint,
                FontStyles.Normal, TextAlignmentOptions.TopRight);
            hintSize = HudKit.FitText(hint);
            // the way out in the corner, as the cards have
            closer = (RectTransform)HudKit.Button(panel, "Close", "\u00D7", 20, () => Show(false)).transform;

            more = HudKit.Line(panel, "More", "\u203A", 24, GraphStyle.TextDim, FontStyles.Normal, TextAlignmentOptions.Center);
            more.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
            columnsTop = PanelPad + titleSize.y + 18;
            window = UiFactory.Rect(panel, "Window");
            window.gameObject.AddComponent<RectMask2D>();
            window.gameObject.AddComponent<Image>().color = Color.clear; // so that wheel and finger move the sheet between its lines too
            content = UiFactory.Rect(window, "Content");
            scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = window;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            leftColumn = ColumnRect("LeftColumn");
            rightColumn = ColumnRect("RightColumn");
            var navigate = Section("Navigate", new[]
            {
                Row("Drag", GraphScene.IsEconomy || GraphScene.IsPersonal ? "pull what is under the cursor along"
                    : "pull the clock and the lands along; the tree and the river of forecasts turn"),
                Row("Right drag", "turn the view, higher or lower"),
                Row("Shift + drag", "slide the view sideways, up or down (or the middle button)"),
                Row("Scroll", "go to what is under the cursor, and back"),
                Row("W A S D   Q E", GraphScene.IsEconomy || GraphScene.IsPersonal ? "move" : "move; not in The rules or at the ring"),
                Row("+   -", "zoom in / out"),
                Row("Tab", GraphScene.IsEconomy || GraphScene.IsPersonal ? "back to the universe (or use the bottom bar)"
                    : "to the present, and back to where you were"),
            });
            if (GraphScene.IsEconomy)
            {
                // the economy's 26 views need a column of their own to read at full size
                thirdColumn = ColumnRect("ViewsColumn");
                leftHeight = Column(leftColumn, new[] { navigate, EconomyGuide() });
                thirdHeight = Column(thirdColumn, EconomyViewSections());
            }
            else if (GraphScene.IsPersonal) leftHeight = Column(leftColumn, new[] { navigate, Section("Views", ViewRows()) });
            else
            {
                leftHeight = Column(leftColumn, new[] { navigate, Section("Views", ViewRows()), SpaceSection() });
                thirdColumn = ColumnRect("PresentColumn");
                thirdHeight = Column(thirdColumn, PresentSections());
            }

            rightHeight = Column(rightColumn, GraphScene.IsEconomy ? EconomySections() : GraphScene.IsPersonal ? PersonalSections() : new[]
            {
                Section("Time lens", new[]
                {
                    Row("U", "unroll the timeline around what you are looking at; again to roll it back"),
                    Row("[   ]", "unrolled: widen / narrow the time window"),
                }),
                Section("Guide and details", new[]
                {
                    Row("T", "guided tour: Space or Right next, Left back, P pause, Esc exit; it ends in the present"),
                    Row("M", "in the tour: mute / unmute the spoken narration"),
                    Row("F", "show / hide the people alive at the moment you are looking at; a click on one, or on a famous name, follows that life"),
                    Row("L", "what rules here: the laws at work in this view, a click on one opens its card; under Why, the laws of competition; after [ or ], log, mixed or linear time"),
                    Row("comma, full stop", "on a law's card: turn its number down or up"),
                    Row("All rules of this time", "the way on from what rules here: every law of the times one looks at"),
                    Row("/", "find anything by name: a law, a moment, a view, a life"),
                    Row("Hover a label", "what it is, when, and why it matters"),
                    Row("Click a label", "focus and highlight it"),
                    Row("Esc", "clear the highlight, stop following, close this sheet"),
                    Row("V", "vertical 9:16 window for recording phone videos; again to go back"),
                    Row("K", "what rests on what: the clock as a graph of causes; again, back"),
                    Row("C", "all the ways to see, with a picture of each"),
                    Row("H   ?", "this help"),
                    Row("G", "scale probe: point at the red layer to read metres from us and metres per unit"),
                    Row("F3", "frame rate and build stats"),
                }),
                Section("The rules, under the Big Bang", new[]
                {
                    Row("A question", "a click goes near it, or near one of its large equations: every law has its equation there, and its name"),
                    Row("Left  Right", "go near a question, then on to the next; Esc or Down: back to the whole"),
                    Row("An equation", "one law: a click opens its card, with what it said and what was measured"),
                    Row("Drag   Wheel", "pull the drawing along, come nearer; Esc: back to the whole"),
                    Row("Go there", "on that card: to the place on the clock where the law began to rule"),
                }),
            });

            if (GraphScene.IsPersonal)
            {
                lifeColumn = ColumnRect("LifeColumn");
                lifeHeight = Column(lifeColumn, LifeSections());
            }

            Layout(new Vector2(UiFactory.LandscapeReference.x, UiFactory.LandscapeReference.y), false);

            // created last: a hidden fade deactivates the sheet, and text must be measured while active
            fade = new UiFade(root.gameObject, 0, 7f, true);
        }

        /// <summary>How far the hand of the clock turns while our own matter comes to fill a tenth of the space, until the Earth forms and after it.</summary>
        public const int DegreesToTheEarth = 6, DegreesAfterIt = 17;

        /// <summary>What the red blades of the clock are, and our own line.</summary>
        static (string heading, (string key, string action)[] rows) SpaceSection() => Section("Sizes of space (red)", new[]
        {
            Row("A blade", "space as wide as something we know, from all we can see down to you; downward it has no end, it only fades"),
            Row("From blade to blade", "a thousand times: the two brighter lines between them are ten and a hundred times, and at the tips stand the powers of ten"),
            Row("Its way", "what is far runs with us at first, then falls behind: its light left long ago"),
            Row("Where it leaves", $"our own matter filled as much space then: ten times less every {DegreesToTheEarth} degrees of the clock until the Earth forms, then every {DegreesAfterIt}"),
            Row("The red thread", "our own matter, from the Big Bang to the Earth and to you"),
            Row("A grey line", "from a thing to the moment when our own matter was that thing")
        });

        /// <summary>The third column of the universe: the present and its three ways to see.</summary>
        static (string heading, (string key, string action)[] rows)[] PresentSections()
        {
            return new[]
            {
                Section("In the present", new[]
                {
                    Row("Space", "the next way to see it: where, why, what next"),
                    Row("T", "show me around, in seventeen short stops"),
                    Row("1 – 5", "one question each: people, money, power, attention, future"),
                    Row("Click", "who or what it is; twice to go there"),
                    Row("Esc", "let go of it; with nothing picked, the whole of it again"),
                    Row("/", "find anything by name, here and on the clock"),
                    Row("Place me", "where you stand, and the ways up from there"),
                    Row("Rules at work", "the laws of what you see, folded out"),
                    Row("0", "from the start"),
                }),
                Section("Where: the lands", new[]
                {
                    Row("As large as", "their share of the world's power; under Power also by one lever alone, or by their people"),
                    Row("Drag the ring", "the sea rises to an amount of money: whoever is still dry owns more"),
                    Row("The years", "1980 to today, then as many futures as grains"),
                    Row("Coming years", "on the card of a firm or a state: what was forecast for it, and locked"),
                }),
                Section("Why: the tree", new[]
                {
                    Row("What if it stops?", "pick anything, take it away and see what falls, month by month"),
                    Row("W", "what pushes the field now, one force after another"),
                    Row("The golden ring", "who owns and who steers"),
                    Row("The years", "the same tree in 1900, 1929, 1955, 1980, 2000 and 2015"),
                }),
                Section("What next: the river of forecasts", new[]
                {
                    Row("Drag the light", "back to any year: what one would have said then, and what came"),
                    Row("Who stays", "a head is as solid as its chance to stay; drag the date along"),
                    Row("Old clocks", "39 times the clock was set back: click a plate to see which law came nearest, and why"),
                }),
            };
        }

        /// <summary>The right column of the personal life-story scene.</summary>
        static (string heading, (string key, string action)[] rows)[] LifeSections()
        {
            return new[]
            {
                Section("The pictures of your life", new[]
                {
                    Row("1 – 4", "ways ahead, narrow places, how you came here, the earlier drawing (the words at the foot)"),
                    Row("Click", "a way, a narrow place or a chapter, or its name: its card says what it is; click it again or press Esc to close"),
                    Row("↑ ↓   ← →", "the next way, place or chapter; earlier or later in time (or drag the line of time)"),
                    Row("Drag, wheel", "turn about the head, come closer; H closes this"),
                }),
            };
        }

        static (string heading, (string key, string action)[] rows)[] PersonalSections()
        {
            return new[]
            {
                Section("Personal causality", new[]
                {
                    Row("P", "show / hide the Life Intelligence & Narrate drawer"),
                    Row("4", "this earlier drawing; 1 – 3 the pictures: ways ahead, narrow places, how you came here"),
                    Row("Narrate tab", "paste unpunctuated transcripts to map live into 3D or load any local JSON profile"),
                    Row("CLI analyzer", "From a folder of your own: python3 Tools/personal/analyze.py --input <folder>. Nothing leaves this computer unless you add --ask-jev."),
                }),
                Section("Privacy & details", new[]
                {
                    Row("100% offline", "private profiles live in ~/.why-personal/profile.json (gitignored, never committed)"),
                    Row("Jev", "only where your file holds its answers; the app itself asks nothing"),
                    Row("H   ?", "this help"),
                    Row("F3", "frame rate and build stats"),
                }),
            };
        }

        /// <summary>The right column of the economy scene: the hills' own controls instead of the lens and the figures.</summary>
        static (string heading, (string key, string action)[] rows)[] EconomySections()
        {
            return new[]
            {
                Section("The year", new[]
                {
                    Row(",   .", "one year back / forward (with Shift: ten); the wave opens that year"),
                    Row("R", "replay the wave from 1950, year by year, with what changed; again to pause (Shift: from the start)"),
                    Row("Year chip", "play / pause the replay, ‹ › step; drag the scrubber to pick a year; ticks mark turning points"),
                }),
                Section("On the hills", new[]
                {
                    Row("Click a hilltop", "fly to that industry"),
                    Row("Click a gold stone", "fly to that company: its money, its owners and the groups in its industry"),
                    Row("Click a small stone", "its group of households: who they are, their money, their minds, their encounters"),
                    Row("Double-click a stone", "the simulated people in that group; click one to follow them"),
                    Row("Click a line on the road", "look inside one simulated person (in views 1 and 2 it also opens that year)"),
                    Row("N", "the next notable person (owner, striver, the indebted ...); the person views follow them; with a group open, its next member"),
                    Row("F", "find any individual actor (simulated Americans or Instagram social cloud) and read their Jev-calibrated causal behaviour & mobility prediction"),
                    Row("What if? ›", "change one group's reason, fear or the pressure from sellers, and step the years; Reset undoes it"),
                    Row("Explore the hill ›", "the tiers and their industries, down to one company, one group and one person"),
                    Row("Other states", "the tabs choose the government the US hills stand on"),
                    Row("Encounters panel", "views 8 and Betrayal: play the rounds, forgiveness, mistakes, partner choice, betray a tie"),
                    Row("Firm spending", "‹ › step through the firms"),
                    Row("You", "the panel's steppers tell the model about your household"),
                }),
            };
        }

        /// <summary>The economy's guide and details (under Navigate: its right column holds the hills' controls).</summary>
        static (string heading, (string key, string action)[] rows) EconomyGuide() => Section("Guide and details", new[]
        {
            Row("T", "guided tour: Space or Right next, Left back, P pause, Esc exit"),
            Row("Hover a label", "what it is, how large, and where the numbers come from"),
            Row("Click a label", "focus and highlight it"),
            Row("Esc", "close the panel in front, clear the highlight, close this sheet"),
            Row("V", "vertical 9:16 window for recording phone videos; again to go back"),
            Row("H   ?", "this help"),
            Row("F3", "frame rate and build stats"),
            Row("Jev", "an AI model; numbers marked with it are its judgments, not measurements"),
        });

        /// <summary>
        /// Every view of the economy by chapter (<see cref="Economy.HillPresets.Chapters"/>): its caption in the bar with its
        /// number key where it has one, and its title; views the chapters miss are listed last, so none goes unlisted.
        /// </summary>
        static IEnumerable<(string heading, (string key, string action)[] rows)> EconomyViewSections()
        {
            HashSet<string> listed = new HashSet<string>();
            List<(string, (string, string)[])> sections = new List<(string, (string, string)[])>();
            foreach ((string chapter, string[] ids) in Economy.HillPresets.Chapters)
            {
                List<(string, string)> rows = new List<(string, string)>();
                foreach (string id in ids)
                {
                    ViewPreset p = Find(id);
                    if (p == null || !listed.Add(id)) continue;
                    rows.Add(ViewRow(p));
                }

                if (rows.Count > 0) sections.Add(("Views: " + chapter.ToLowerInvariant(), rows.ToArray()));
            }

            List<(string, string)> rest = new List<(string, string)>();
            foreach (ViewPreset p in ViewPresets.All)
            {
                if (listed.Add(p.Id)) rest.Add(ViewRow(p));
            }

            if (rest.Count > 0) sections.Add(("Views: more", rest.ToArray()));
            return sections;

            static ViewPreset Find(string id)
            {
                foreach (ViewPreset p in ViewPresets.All)
                {
                    if (p.Id == id) return p;
                }

                return null;
            }

            static (string, string) ViewRow(ViewPreset p)
            {
                string key = HudKit.KeyName(p.Key);
                return ((key != null ? key + "   " : "") + Economy.HillPresets.ShortTitle(p), p.Title);
            }
        }

        public void Show(bool show)
        {
            if (show && !fade.Shown)
            {
                // on a narrow screen what belongs to the picture one comes from is read first
                Layout(canvas, upright);
                content.anchoredPosition = Vector2.zero;
            }

            fade.Show(show);
        }

        public void Toggle() => Show(!fade.Shown);

        public void Tick(float dt)
        {
            fade.Tick(dt);
            more.gameObject.SetActive(scroll.vertical && content.anchoredPosition.y < content.sizeDelta.y - window.sizeDelta.y - 1);
        }

        /// <summary>
        /// Its columns side by side, shrunk to fit a canvas that is too short for them; or on a portrait screen one above the
        /// other at full size, as much of them as the screen holds.
        /// </summary>
        public void Layout(Vector2 canvasSize, bool portrait)
        {
            (canvas, upright) = (canvasSize, portrait);
            float width, tall, fit;
            bool life = lifeColumn != null && Personal.LifeDesk.Picture != Personal.LifePicture.Before;
            if (lifeColumn != null)
            {
                lifeColumn.gameObject.SetActive(life);
                leftColumn.gameObject.SetActive(!life);
                rightColumn.gameObject.SetActive(!life);
                title.text = life ? "What one can do here" : "Exploring the graph";
                HudKit.FitText(title);
            }

            if (life)
            {
                width = ColumnWidth;
                tall = lifeHeight - SectionGap;
                lifeColumn.anchoredPosition = Vector2.zero;
                fit = Mathf.Min(1f, (canvasSize.x - 2 * HudKit.Gap) / (width + 2 * PanelPad), (canvasSize.y - 2 * HudKit.Gap) / (columnsTop + tall + PanelPad));
            }
            else if (portrait)
            {
                // the views' list of the economy would be long, and its bar lists them
                bool third = thirdColumn != null && !GraphScene.IsEconomy, first = third && Hud.FrontierShown;
                if (thirdColumn != null) thirdColumn.gameObject.SetActive(third);
                float y = 0;
                if (first) Next(thirdColumn, thirdHeight);
                Next(leftColumn, leftHeight);
                Next(rightColumn, rightHeight);
                if (third && !first) Next(thirdColumn, thirdHeight);
                tall = y - SectionGap;
                width = ColumnWidth;
                fit = Mathf.Min(1f, (canvasSize.x - 2 * HudKit.Gap) / (width + 2 * PanelPad));

                void Next(RectTransform column, float height)
                {
                    column.anchoredPosition = new Vector2(0, -y);
                    y += height;
                }
            }
            else
            {
                int columns = thirdColumn != null ? 3 : 2;
                if (thirdColumn != null) thirdColumn.gameObject.SetActive(true);
                leftColumn.anchoredPosition = Vector2.zero;
                rightColumn.anchoredPosition = new Vector2(ColumnWidth + ColumnGap, 0);
                if (thirdColumn != null) thirdColumn.anchoredPosition = new Vector2(2 * (ColumnWidth + ColumnGap), 0);
                width = columns * ColumnWidth + (columns - 1) * ColumnGap;
                tall = Mathf.Max(leftHeight, Mathf.Max(rightHeight, thirdHeight)) - SectionGap;
                fit = Mathf.Min(1f, (canvasSize.x - 2 * HudKit.Gap) / (width + 2 * PanelPad), (canvasSize.y - 2 * HudKit.Gap) / (columnsTop + tall + PanelPad));
            }

            float seen = Mathf.Min(tall, (canvasSize.y - 2 * HudKit.Gap) / fit - columnsTop - PanelPad);
            // no line is cut in half where the screen ends
            if (seen < tall - 1) seen = WholeRows(seen);
            more.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f * PanelPad), new Vector2(24, 24));
            HudKit.PlaceTopLeft(window, PanelPad, columnsTop, new Vector2(width, seen));
            HudKit.PlaceTopLeft(content, 0, 0, new Vector2(width, tall));
            scroll.vertical = seen < tall - 1;
            panel.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width + 2 * PanelPad, columnsTop + seen + PanelPad));
            HudKit.PlaceTopLeft(closer, width + 2 * PanelPad - CloseSize - 14, 14, new Vector2(CloseSize, CloseSize));
            HudKit.PlaceTopLeft(hint.rectTransform, width + 2 * PanelPad - CloseSize - 26 - hintSize.x, 14 + 0.5f * (CloseSize - hintSize.y), hintSize);
            panel.localScale = new Vector3(fit, fit, 1);
        }

        /// <summary>The most of the columns that fits in this height and ends under a whole row, not under a heading.</summary>
        float WholeRows(float room)
        {
            List<(float top, float bottom, bool heading)> lines = new List<(float, float, bool)>();
            foreach (RectTransform column in content)
            {
                if (!column.gameObject.activeSelf) continue;
                foreach (RectTransform line in column)
                {
                    float top = -column.anchoredPosition.y - line.anchoredPosition.y;
                    lines.Add((top, top + line.sizeDelta.y, line.GetComponent<TextMeshProUGUI>().fontStyle == FontStyles.Bold));
                }
            }

            float best = 0;
            foreach ((float _, float bottom, bool heading) in lines)
            {
                if (heading || bottom <= best || bottom > room) continue;
                if (!lines.Exists(l => l.top < bottom - 0.5f && l.bottom > bottom + 0.5f)) best = bottom;
            }

            return best > 0 ? best + 0.5f * RowGap : room;
        }

        RectTransform ColumnRect(string name)
        {
            RectTransform rt = UiFactory.Rect(content, name);
            HudKit.PlaceTopLeft(rt, 0, 0, new Vector2(ColumnWidth, 0));
            return rt;
        }

        static (string key, string action) Row(string key, string action) => (key, action);

        static (string heading, (string key, string action)[] rows) Section(string heading,
            (string key, string action)[] rows) => (heading, rows);

        /// <summary>
        /// One row per numbered preset ("1  Everything"), in key order: the catalog is ordered by period, and
        /// keys added later (e.g. 9) sit between others there.
        /// </summary>
        static (string key, string action)[] ViewRows()
        {
            // (key order with 0 last, catalog position as the tie-break: List.Sort is not stable)
            List<(int order, int index, string key, string title)> numbered = new List<(int, int, string, string)>();
            foreach (ViewPreset p in ViewPresets.All)
            {
                string key = HudKit.KeyName(p.Key);
                if (key == null) continue;
                int digit = p.Key - KeyCode.Alpha0;
                numbered.Add((digit == 0 ? 10 : digit, numbered.Count, key, p.Title));
            }

            numbered.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : a.index.CompareTo(b.index));

            List<(string, string)> rows = new List<(string, string)>();
            foreach ((int order, int index, string key, string title) in numbered) rows.Add((key, title));
            if (GraphScene.IsPersonal) return rows.ToArray();
            rows.Add(("Time track", "every view: click a name, a mark or a moment on the line, or drag along it"));
            rows.Add(("In the present", "1 to 5 are its own questions, under What next 1 to 9 its pictures; the other numbers still lead back"));
            return rows.ToArray();
        }

        /// <summary>Lay out sections top-down in a column container; returns the height of its content.</summary>
        static float Column(RectTransform column, IEnumerable<(string heading, (string key, string action)[] rows)> sections)
        {
            float y = 0;
            foreach ((string heading, (string key, string action)[] rows) in sections)
            {
                TextMeshProUGUI h = HudKit.Line(column, heading, heading.ToUpperInvariant(), Small == HudKit.SizeBody ? Small : Small - 1,
                    HudKit.TextFaint, FontStyles.Bold);
                h.characterSpacing = 12;
                Vector2 hs = HudKit.FitText(h);
                HudKit.PlaceTopLeft(h.rectTransform, 0, y, hs);
                y += hs.y + 8;

                foreach ((string key, string action) in rows)
                {
                    TextMeshProUGUI k = UiFactory.Text(column, key, key, HudKit.SizeBody, GraphStyle.Text);
                    TextMeshProUGUI a = UiFactory.Text(column, action, action, HudKit.SizeBody, GraphStyle.TextDim);
                    k.richText = a.richText = false;
                    Vector2 ks = HudKit.Measure(k, key, KeyWidth - 12);
                    Vector2 s = HudKit.Measure(a, action, ColumnWidth - KeyWidth);
                    HudKit.PlaceTopLeft(k.rectTransform, 0, y, new Vector2(KeyWidth - 12, ks.y));
                    HudKit.PlaceTopLeft(a.rectTransform, KeyWidth, y, new Vector2(ColumnWidth - KeyWidth, s.y));
                    y += Mathf.Max(ks.y, s.y) + RowGap;
                }

                y += SectionGap;
            }

            return y;
        }
    }
}
