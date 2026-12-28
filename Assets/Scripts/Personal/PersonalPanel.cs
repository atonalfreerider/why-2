using System;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Economy.Model;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// Interactive Personal Causal Intelligence &amp; Offline Life-Story Narration drawer for <c>Assets/Scenes/Personal.unity</c>.
    /// <para>
    /// Displays five tabs: <b>Overview</b>, <b>2026–27 Decisions</b>, <b>Rivers</b>, <b>Timeline</b>, and <b>Narrate / Load</b>
    /// (allowing any individual to paste their own unpunctuated life narration, map it live into 3D, and save/load locally
    /// from <c>~/.why-personal/profile.json</c> completely offline from Git). Press <c>P</c> to collapse or expand.
    /// </para>
    /// </summary>
    [GraphScenes(GraphScene.Personal)]
    public sealed class PersonalPanel : GraphModule
    {
        const int SortingOrder = 46;
        const float PanelWidth = 450f, PanelHeight = 760f;
        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        GraphRoot root;
        RectTransform panel, chip;
        TextMeshProUGUI headerText, badgeText, bodyText, statusText;
        RectTransform readContainer, narrateContainer;
        TMP_InputField nameInput, birthInput, incomeInput, netWorthInput, burnInput, followersInput, narrativeInput, pathInput;
        readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[5];

        int activeTab; // 0 Overview, 1 Decisions, 2 Rivers, 3 Timeline, 4 Narrate/Load
        bool expanded = true;

        Canvas canvas;
        CanvasGroup group;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("PersonalPanel", SortingOrder, transform);
            group = canvas.gameObject.AddComponent<CanvasGroup>();

            chip = (RectTransform)UiFactory.Button(canvas.transform, "OpenPersonal", "Your life ◄ (P)", 12, () => SetExpanded(true)).transform;
            chip.anchorMin = chip.anchorMax = chip.pivot = new Vector2(1, 1);
            chip.anchoredPosition = new Vector2(-18, -72);
            chip.sizeDelta = new Vector2(180, 30);

            panel = UiFactory.Panel(canvas.transform, "PersonalDrawer", new Color(.018f, .024f, .038f, .94f)).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1, 1);
            panel.anchoredPosition = new Vector2(-18, -72);
            panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);

            headerText = Text(panel, "Header", "<b>Your life: its causes, and what may come next</b>", 13.5f, 14, 10, PanelWidth - 100, 22);
            var hide = UiFactory.Button(panel, "Hide", "Hide ►", 11, () => SetExpanded(false));
            Place((RectTransform)hide.transform, PanelWidth - 74, 8, 60, 22);

            badgeText = Text(panel, "Badge", "", 10.5f, 14, 34, PanelWidth - 28, 18);

            // 5 navigation tabs
            string[] tabs = { "Overview", "Decisions", "Rivers", "Timeline", "Narrate" };
            float tx = 14f, tw = (PanelWidth - 28f - 16f) / 5f;
            for (int i = 0; i < 5; i++)
            {
                int tab = i;
                Button b = UiFactory.Button(panel, "Tab_" + tabs[i], tabs[i], 10.5f, () => SelectTab(tab));
                tabLabels[i] = b.GetComponentInChildren<TextMeshProUGUI>();
                Place((RectTransform)b.transform, tx + i * (tw + 4f), 58, tw, 24);
            }

            // Readout container (tabs 0..3)
            readContainer = UiFactory.Rect(panel, "ReadContainer");
            Place(readContainer, 14, 90, PanelWidth - 28, PanelHeight - 104);
            bodyText = UiFactory.Text(readContainer, "Body", "", 11.5f, GraphStyle.Text);
            bodyText.rectTransform.Fill(0, 0, 0, 0);
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            bodyText.overflowMode = TextOverflowModes.Overflow;
            bodyText.richText = true;

            // Narrate / Offline Load container (tab 4)
            narrateContainer = UiFactory.Rect(panel, "NarrateContainer");
            Place(narrateContainer, 14, 90, PanelWidth - 28, PanelHeight - 104);
            BuildNarrateTab(narrateContainer);

            SetExpanded(true);
            SelectTab(0);
            // shown by Update, and only over the earlier drawing
            canvas.gameObject.SetActive(false);
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            PersonalCausalityLayer.ProfileChanged += OnProfileChanged;
            RefreshView();
        }

        void OnDestroy() => PersonalCausalityLayer.ProfileChanged -= OnProfileChanged;

        void OnProfileChanged(PersonalProfile _) => RefreshView();

        void Update()
        {
            if (!root || !root.IsLoaded) return;
            // the drawer belongs to the earlier drawing: the new pictures show nothing of it
            bool here = LifeDesk.Picture == LifePicture.Before;
            if (here && !canvas.gameObject.activeSelf)
            {
                canvas.gameObject.SetActive(true);
                group.alpha = 0;
                // on an upright screen the drawer would lie over the whole drawing and its heading: it waits as a button
                if (ScreenLayout.IsPortrait)
                {
                    SetExpanded(false);
                    chip.anchoredPosition = new Vector2(-18, -140);
                }
                else chip.anchoredPosition = new Vector2(-18, -72);
            }

            if (!canvas.gameObject.activeSelf) return;
            float see = Mathf.MoveTowards(group.alpha, here ? 1 : 0, GraphTime.Delta * (here ? 1.5f : 4));
            if (see != group.alpha) group.alpha = see;
            group.blocksRaycasts = here;
            if (!here)
            {
                if (see <= 0) canvas.gameObject.SetActive(false);
                return;
            }
            Keyboard kb = Keyboard.current;
            if (kb != null && !HudKit.TypingInField() && kb.pKey.wasPressedThisFrame)
                SetExpanded(!expanded);
        }

        void SetExpanded(bool on)
        {
            expanded = on;
            panel.gameObject.SetActive(on);
            chip.gameObject.SetActive(!on);
        }

        void SelectTab(int tab)
        {
            activeTab = tab;
            for (int i = 0; i < tabLabels.Length; i++)
                tabLabels[i].fontStyle = i == tab ? FontStyles.Bold : FontStyles.Normal;
            readContainer.gameObject.SetActive(tab < 4);
            narrateContainer.gameObject.SetActive(tab == 4);
            RefreshView();
            if (tab == 1 || tab == 2) root?.Focus("mobility");
            else if (tab == 3) root?.Focus("timeline");
        }

        void RefreshView()
        {
            PersonalProfile p = PersonalCausalityLayer.ActiveProfile;
            if (p == null) return;

            badgeText.text = p.IsSample
                ? "<color=#E6A23C>● FICTIONAL SAMPLE PROFILE</color>  <color=#8EA0B5>(" +
                  (p.Unreadable ? "your profile.json could not be read" : "no ~/.why-personal/profile.json found") + ")</color>"
                : "<color=#38D98A>● OFFLINE PRIVATE PROFILE</color>  <color=#8EA0B5>(local only · gitignored · never in Git)</color>";

            if (activeTab == 0) bodyText.text = FormatOverview(p);
            else if (activeTab == 1) bodyText.text = FormatDecisions(p);
            else if (activeTab == 2) bodyText.text = FormatRivers(p);
            else if (activeTab == 3) bodyText.text = FormatTimeline(p);
            else PopulateNarrateFields(p);
        }

        // ------------------------------------------------------------------ Tab Formatters

        static string FormatOverview(PersonalProfile p)
        {
            var sb = new StringBuilder(1200);
            sb.Append("<b>").Append(p.Identity.DisplayName).Append("</b> · age ").Append(p.Identity.Age)
              .Append(" · ").Append(p.Identity.Location).Append('\n');
            sb.Append("<color=#9AB0C8>").Append(p.Identity.Bio).Append("</color>\n\n");

            sb.Append("<b>2026–2027 CAUSAL SCORES</b>\n");
            sb.Append("• Value Capture <b>").Append(p.Intelligence.ValueCaptureScore.ToString("0", Ci))
              .Append("/100</b> · Happiness <b>").Append(p.Intelligence.HappinessScore.ToString("0", Ci))
              .Append("/100</b> · Autonomy <b>").Append(p.Intelligence.AutonomyScore.ToString("0", Ci)).Append("/100</b>\n");
            sb.Append("• Economic Rung: Income <b>").Append(Mathf.RoundToInt(p.Financial.IncomePercentile * 100))
              .Append("%ile</b> · NW <b>").Append(PersonLife.Money(p.Financial.NetWorth))
              .Append("</b> · Target Burn <b>$").Append(p.Financial.MonthlyTargetBurn.ToString("N0", Ci)).Append("/mo</b>\n");
            sb.Append("• Fame Position: <b>").Append(ActorPredictor.FormatFollowers(p.Fame.Followers))
              .Append("</b> followers (").Append(p.Fame.FameTierId.Replace('_', ' '))
              .Append(") · ").Append(p.Fame.Mutuals).Append(" mutuals · <b>")
              .Append(p.Fame.CloudOverlapCount).Append("</b> global cloud bridges\n\n");

            if (!string.IsNullOrEmpty(p.Motives.CoreTension))
                sb.Append("<b>CORE CAUSAL TENSION</b>\n").Append(p.Motives.CoreTension).Append("\n\n");

            if (!string.IsNullOrEmpty(p.Intelligence.FameVsHappinessNote))
                sb.Append("<b>FAME vs. HAPPINESS (Jev Calibrated)</b>\n<color=#B8D4E8>")
                  .Append(p.Intelligence.FameVsHappinessNote).Append("</color>\n\n");

            if (p.Intelligence.Scenarios.Count > 0)
            {
                sb.Append("<b>2026–2027 PREDICTIVE BRANCHES</b>\n");
                foreach (var sc in p.Intelligence.Scenarios)
                {
                    sb.Append("• <b>").Append(sc.Name).Append("</b> (p=").Append(Mathf.RoundToInt(sc.Probability * 100))
                      .Append("%): Econ ").Append(Mathf.RoundToInt(sc.EndEconomicLevel * 100))
                      .Append("%, Happy ").Append(Mathf.RoundToInt(sc.EndHappiness * 100)).Append("%\n  <size=88%><color=#9AB0C8>")
                      .Append(sc.Summary).Append("</color></size>\n");
                }
            }
            if (!string.IsNullOrEmpty(p.Intelligence.MacroSummary))
                sb.Append("\n<size=85%><color=#7C8FA6>").Append(p.Intelligence.MacroSummary).Append("</color></size>");
            if (p.Jev.Used)
                sb.Append("\n<size=85%><color=#7C8FA6>Jev judgments: ").Append(p.Jev.Model).Append(" (").Append(p.Jev.Tokens).Append(" tokens, ").Append(p.Jev.JudgedAt).Append(")</color></size>");
            return sb.ToString();
        }

        static string FormatDecisions(PersonalProfile p)
        {
            var sb = new StringBuilder(1400);
            sb.Append("<b>JEV-RANKED 2026–2027 DECISION PLAYBOOK</b>\n<size=88%><color=#9AB0C8>Ranked by TypeSafe Jev priority &amp; happiness alignment for late-2026 macro reality.</color></size>\n\n");
            for (int i = 0; i < Math.Min(6, p.Intelligence.Decisions.Count); i++)
            {
                var d = p.Intelligence.Decisions[i];
                sb.Append("<b>#").Append(d.Rank).Append(" ").Append(d.Title).Append("</b>\n");
                sb.Append("<size=86%><color=#E6C15A>").Append(d.Horizon)
                  .Append(" · Jev Priority ").Append(d.JevPriorityScore.ToString("0.0", Ci))
                  .Append("/4 · Happiness ").Append(d.JevHappinessAlignment.ToString("0.0", Ci)).Append("/4</color></size>\n");
                sb.Append(d.Action).Append('\n');
                if (!string.IsNullOrEmpty(d.ExpectedMonthlyImpact))
                    sb.Append("<size=86%><color=#6CE0A0>Impact: ").Append(d.ExpectedMonthlyImpact).Append("</color></size>");
                if (!string.IsNullOrEmpty(d.AvoidPitfall))
                    sb.Append(" · <size=86%><color=#F07890>Avoid: ").Append(d.AvoidPitfall).Append("</color></size>");
                sb.Append("\n\n");
            }
            return sb.ToString();
        }

        static string FormatRivers(PersonalProfile p)
        {
            var sb = new StringBuilder(1400);
            sb.Append("<b>CANDIDATE ECONOMIC RIVERS (Jev Scored)</b>\n<size=88%><color=#9AB0C8>Scored on 2026–27 cash viability, Pareto upside, and geographic autonomy.</color></size>\n\n");
            for (int i = 0; i < Math.Min(8, p.Rivers.Count); i++)
            {
                var r = p.Rivers[i];
                string badgeColor = r.JevVerdict == "prioritize_now" ? "#F5C242" : r.JevVerdict == "build_as_option" ? "#54D2F0" : r.JevVerdict == "cap_downside_exit" ? "#F06484" : "#9AA7B8";
                sb.Append("<b>").Append(i + 1).Append(". ").Append(r.Name).Append("</b>\n");
                sb.Append("<size=86%><color=").Append(badgeColor).Append(">").Append(r.JevVerdict.Replace('_', ' ').ToUpperInvariant())
                  .Append("</color> · Composite <b>").Append(r.JevCompositeScore.ToString("0.00", Ci))
                  .Append("/4</b> (Cash ").Append(r.JevCashViability.ToString("0.0", Ci))
                  .Append(", Pareto ").Append(r.JevParetoUpside.ToString("0.0", Ci))
                  .Append(", Auto ").Append(r.JevAutonomyFit.ToString("0.0", Ci)).Append(")\n");
                sb.Append("Potential: $").Append(r.MonthlyPotentialLow.ToString("N0", Ci)).Append("–$")
                  .Append(r.MonthlyPotentialHigh.ToString("N0", Ci)).Append("/mo · ~").Append(r.TimeToCashMonths).Append(" mo to cash</size>\n");
                sb.Append("<size=86%><color=#9AB0C8>").Append(r.Why).Append("</color></size>\n\n");
            }
            return sb.ToString();
        }

        static string FormatTimeline(PersonalProfile p)
        {
            var sb = new StringBuilder(1400);
            sb.Append("<b>LIFE STORY TIMELINE &amp; CAUSAL ROLES</b>\n");
            if (p.Calendar.Count > 0)
            {
                int totalEv = 0;
                foreach (var c in p.Calendar) totalEv += c.EventCount;
                sb.Append("<size=86%><color=#54D2F0>Calendar telemetry: ").Append(totalEv.ToString("N0", Ci))
                  .Append(" events across ").Append(p.Calendar.Count).Append(" years</color></size>\n\n");
            }
            foreach (var ch in p.Timeline)
            {
                string span = ch.EndYear > ch.Year ? $"{ch.Year}–{ch.EndYear}" : ch.Year.ToString(Ci);
                sb.Append("<b>").Append(span).Append(" · ").Append(ch.Title).Append("</b>\n");
                sb.Append("<size=85%><color=#E6C15A>").Append(ch.JevCausalRole.Replace('_', ' ').ToUpperInvariant())
                  .Append("</color> · Econ ").Append(Mathf.RoundToInt(ch.EconomicLevel * 100))
                  .Append("% · Happy ").Append(Mathf.RoundToInt(ch.Happiness * 100))
                  .Append("% · Jev Leverage ").Append(ch.JevEconomicLeverage.ToString("0.0", Ci)).Append("/4</size>\n");
                sb.Append("<size=86%><color=#9AB0C8>").Append(ch.Summary).Append("</color></size>\n\n");
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ Narrate / Load Offline Tab

        void BuildNarrateTab(RectTransform parent)
        {
            float y = 0;
            Text(parent, "NarrateHint", "<b>MAP YOUR OWN LIFE STORY (100% OFFLINE)</b>\n<size=85%><color=#9AB0C8>Paste raw transcripts or load any local JSON profile. Saved strictly outside Git at ~/.why-personal/profile.json.</color></size>", 11.5f, 0, y, 422, 42);
            y += 46;

            nameInput = LabeledInput(parent, "Display Name", 0, y, 206, "Alex Mercer");
            birthInput = LabeledInput(parent, "Birth Year", 216, y, 206, "1990");
            y += 44;

            incomeInput = LabeledInput(parent, "Annual Income ($)", 0, y, 206, "85000");
            netWorthInput = LabeledInput(parent, "Net Worth ($)", 216, y, 206, "50000");
            y += 44;

            burnInput = LabeledInput(parent, "Monthly Target ($)", 0, y, 206, "4500");
            followersInput = LabeledInput(parent, "Social Followers", 216, y, 206, "5000");
            y += 48;

            Text(parent, "StoryLbl", "Life Narrative (unpunctuated transcripts OK — include years like 2016, 2023, 2026):", 10.5f, 0, y, 422, 18);
            y += 20;
            narrativeInput = CreateMultilineInput(parent, 0, y, 422, 210);
            y += 218;

            var applyBtn = UiFactory.Button(parent, "ApplyStory", "Analyze & Map to 3D", 11.5f, ApplyLiveNarrative);
            Place((RectTransform)applyBtn.transform, 0, y, 206, 28);
            var saveBtn = UiFactory.Button(parent, "SaveOffline", "Save Offline (~/.why-personal)", 11f, SaveActiveOffline);
            Place((RectTransform)saveBtn.transform, 216, y, 206, 28);
            y += 36;

            // a picture of this tab must not show where somebody's home lies
            pathInput = LabeledInput(parent, "Load Local Profile JSON Path", 0, y, 422,
                PersonalProfile.Pictured ? "~/.why-personal/profile.json" : PersonalProfile.DefaultOfflinePath());
            y += 46;

            var loadPathBtn = UiFactory.Button(parent, "LoadPath", "Load Local JSON", 11, LoadFromCustomPath);
            Place((RectTransform)loadPathBtn.transform, 0, y, 206, 26);
            var loadSampleBtn = UiFactory.Button(parent, "LoadSample", "Load Fictional Sample", 11, () =>
            {
                PersonalCausalityLayer.Instance?.SetProfile(PersonalProfile.LoadActive(forceSample: true));
                statusText.text = "Loaded fictional sample profile." + Elsewhere();
            });
            Place((RectTransform)loadSampleBtn.transform, 216, y, 206, 26);
            y += 34;

            statusText = Text(parent, "Status", "CLI for full Jev + Calendar + IG analysis:\npython3 Tools/personal/analyze.py --input <folder>", 10f, 0, y, 422, 46);
            statusText.color = new Color(.65f, .82f, .95f);
        }

        void PopulateNarrateFields(PersonalProfile p)
        {
            if (nameInput == null) return;
            nameInput.text = p.Identity.DisplayName;
            birthInput.text = p.Identity.BirthYear.ToString(Ci);
            incomeInput.text = Math.Round(p.Financial.AnnualIncome).ToString("0", Ci);
            netWorthInput.text = Math.Round(p.Financial.NetWorth).ToString("0", Ci);
            burnInput.text = Math.Round(p.Financial.MonthlyTargetBurn).ToString("0", Ci);
            followersInput.text = Math.Round(p.Fame.Followers).ToString("0", Ci);
            if (string.IsNullOrEmpty(narrativeInput.text)) narrativeInput.text = p.Identity.Bio;
            if (!p.IsSample && Path.IsPathRooted(p.SourcePath) && File.Exists(p.SourcePath)) pathInput.text = p.SourcePath;
        }

        void ApplyLiveNarrative()
        {
            int.TryParse(birthInput.text, NumberStyles.Integer, Ci, out int birth);
            if (birth < 1935 || birth > 2008) birth = 1990;
            double.TryParse(incomeInput.text, NumberStyles.Float, Ci, out double inc);
            double.TryParse(netWorthInput.text, NumberStyles.Float, Ci, out double nw);
            double.TryParse(burnInput.text, NumberStyles.Float, Ci, out double burn);
            double.TryParse(followersInput.text, NumberStyles.Float, Ci, out double fol);

            PersonalProfile p = PersonalProfile.BuildFromNarrative(nameInput.text, birth, inc, nw, burn > 0 ? burn : 4500, fol, narrativeInput.text);
            PersonalCausalityLayer.Instance?.SetProfile(p);
            statusText.text = $"Mapped '{p.Identity.DisplayName}' ({p.Timeline.Count} chapters) into 3D!" + Elsewhere();
            SelectTab(0);
        }

        void SaveActiveOffline()
        {
            PersonalProfile p = PersonalCausalityLayer.ActiveProfile;
            if (p == null) return;
            try
            {
                // the field's made-up default of a picture run is no path
                string saved = PersonalProfile.SaveOffline(p, pathInput != null && !PersonalProfile.Pictured ? pathInput.text : null);
                statusText.text = "Saved: " + saved;
            }
            catch (Exception e)
            {
                statusText.text = "Not saved: " + e.Message;
            }
        }

        /// <summary>The three pictures round the head keep the life the scene started with; the drawer says so.</summary>
        static string Elsewhere() => LifeDesk.Other ? " Only this earlier drawing changes." : "";

        void LoadFromCustomPath()
        {
            string path = pathInput != null ? pathInput.text.Trim() : "";
            PersonalProfile loaded = PersonalProfile.TryLoadFile(path);
            if (loaded == null)
            {
                statusText.text = "Could not load JSON from: " + path;
                return;
            }
            PersonalCausalityLayer.Instance?.SetProfile(loaded);
            statusText.text = "Loaded offline profile: " + loaded.Identity.DisplayName + "." + Elsewhere();
            SelectTab(0);
        }

        static TMP_InputField LabeledInput(RectTransform parent, string label, float x, float y, float w, string def)
        {
            Text(parent, label + "Lbl", label, 10f, x, y, w, 15).color = new Color(.70f, .78f, .88f);
            Image bg = UiFactory.Panel(parent, label + "Bg", new Color(.05f, .07f, .11f, .96f));
            Place(bg.rectTransform, x, y + 16, w, 24);
            RectTransform area = UiFactory.Rect(bg.transform, "Area").Fill(6, 2, 6, 2);
            TextMeshProUGUI txt = UiFactory.Text(area, "Text", def, 11.5f, GraphStyle.Text, TextAlignmentOptions.MidlineLeft);
            txt.rectTransform.Fill(); txt.textWrappingMode = TextWrappingModes.NoWrap;
            TMP_InputField input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area; input.textComponent = txt; input.fontAsset = txt.font; input.pointSize = 11.5f; input.text = def;
            return input;
        }

        static TMP_InputField CreateMultilineInput(RectTransform parent, float x, float y, float w, float h)
        {
            Image bg = UiFactory.Panel(parent, "NarrativeBg", new Color(.05f, .07f, .11f, .96f));
            Place(bg.rectTransform, x, y, w, h);
            RectTransform area = UiFactory.Rect(bg.transform, "Area").Fill(8, 6, 8, 6);
            TextMeshProUGUI txt = UiFactory.Text(area, "Text", "", 11f, GraphStyle.Text, TextAlignmentOptions.TopLeft);
            txt.rectTransform.Fill(); txt.textWrappingMode = TextWrappingModes.Normal;
            TMP_InputField input = bg.gameObject.AddComponent<TMP_InputField>();
            input.lineType = TMP_InputField.LineType.MultiLineNewline;
            input.textViewport = area; input.textComponent = txt; input.fontAsset = txt.font; input.pointSize = 11f;
            return input;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string content, float size, float x, float y, float w, float h)
        {
            TextMeshProUGUI t = UiFactory.Text(parent, name, content, size, GraphStyle.Text);
            Place(t.rectTransform, x, y, w, h);
            return t;
        }

        static void Place(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
        }
    }
}
