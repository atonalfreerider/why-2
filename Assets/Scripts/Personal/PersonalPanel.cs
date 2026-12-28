using System;
using System.Collections.Generic;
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

            if (activeTab == 0) bodyText.text = OverviewText(p);
            else if (activeTab == 1) bodyText.text = DecisionsText(p);
            else if (activeTab == 2) bodyText.text = WaysText(p);
            else if (activeTab == 3) bodyText.text = StoryText(p);
            else PopulateNarrateFields(p);
        }

        // ------------------------------------------------------------------ the words of the tabs

        const string NotTold = "not told";

        /// <summary>What the tabs of the ways and the decisions say where the file holds none.</summary>
        public const string NothingWorkedOut =
            "Nothing is worked out here. The three pictures ahead are worked out on this computer from your own file: Tools/personal/README.md.";

        const string ScoredByJev = "<size=88%><color=#9AB0C8>Scored by Jev</color></size>\n";

        static string Percent(float share) => Mathf.RoundToInt(share * 100).ToString(Ci) + "%";

        static string Dollars(double v) => "$" + v.ToString("N0", Ci);

        static string Score(float v) => v.ToString("0.0", Ci) + "/4";

        static string Or(float? v, Func<float, string> said) => v.HasValue ? said(v.Value) : NotTold;

        public static string OverviewText(PersonalProfile p)
        {
            var sb = new StringBuilder(1200);
            PersonalProfile.IdentityInfo who = p.Identity;
            sb.Append("<b>").Append(who.DisplayName.Length > 0 ? who.DisplayName : "Name " + NotTold).Append("</b> · ")
              .Append(who.Age.HasValue ? "age " + who.Age.Value.ToString(Ci) : who.BirthYear.HasValue ? "born " + who.BirthYear.Value.ToString(Ci) : "age " + NotTold);
            if (who.Location.Length > 0) sb.Append(" · ").Append(who.Location);
            sb.Append('\n');
            if (who.Bio.Length > 0) sb.Append("<color=#9AB0C8>").Append(who.Bio).Append("</color>\n");
            sb.Append('\n');

            // a group in which nothing is told is one line
            PersonalProfile.StrategicIntelligence ahead = p.Intelligence;
            if (ahead.ValueCaptureScore.HasValue || ahead.HappinessScore.HasValue || ahead.AutonomyScore.HasValue)
            {
                Func<float, string> of = v => "<b>" + v.ToString("0", Ci) + "/100</b>";
                sb.Append("<b>2026–2027 CAUSAL SCORES</b>\n• Value Capture ").Append(Or(ahead.ValueCaptureScore, of))
                  .Append(" · Happiness ").Append(Or(ahead.HappinessScore, of))
                  .Append(" · Autonomy ").Append(Or(ahead.AutonomyScore, of)).Append('\n');
            }
            else sb.Append("Scores: not told.\n");

            PersonalProfile.FinancialInfo money = p.Financial;
            if (money.IncomePercentile.HasValue || money.AnnualIncome.HasValue || money.NetWorth.HasValue || money.MonthlyTargetBurn.HasValue)
            {
                string income = money.IncomePercentile.HasValue ? "<b>" + Mathf.RoundToInt(money.IncomePercentile.Value * 100) + "%ile</b>"
                    : money.AnnualIncome.HasValue ? "<b>" + PersonLife.Money(money.AnnualIncome.Value) + "</b> a year" : NotTold;
                sb.Append(money.IncomePercentile.HasValue ? "• Economic Rung: Income " : "• Money: Income ").Append(income)
                  .Append(" · NW ").Append(money.NetWorth.HasValue ? "<b>" + PersonLife.Money(money.NetWorth.Value) + "</b>" : NotTold)
                  .Append(" · Target Burn ").Append(money.MonthlyTargetBurn.HasValue ? "<b>" + Dollars(money.MonthlyTargetBurn.Value) + "/mo</b>" : NotTold)
                  .Append('\n');
            }
            else sb.Append("Money: not told.\n");

            PersonalProfile.FameInfo reach = p.Fame;
            if (reach.Followers.HasValue || reach.Mutuals.HasValue || reach.CloudOverlapCount.HasValue || reach.FameTierId.Length > 0)
            {
                sb.Append("• Fame Position: ").Append(reach.Followers.HasValue
                    ? "<b>" + ActorPredictor.FormatFollowers(reach.Followers.Value) + "</b> followers" : "followers " + NotTold);
                if (reach.FameTierId.Length > 0) sb.Append(" (").Append(reach.FameTierId.Replace('_', ' ')).Append(')');
                if (reach.Mutuals.HasValue) sb.Append(" · ").Append(reach.Mutuals.Value).Append(" mutuals");
                if (reach.CloudOverlapCount.HasValue) sb.Append(" · <b>").Append(reach.CloudOverlapCount.Value).Append("</b> global cloud bridges");
                sb.Append('\n');
            }
            else sb.Append("Reach: not told.\n");

            if (p.Motives.CoreTension.Length > 0)
                sb.Append("\n<b>CORE CAUSAL TENSION</b>\n").Append(p.Motives.CoreTension).Append('\n');
            else if (!p.Motives.Told) sb.Append("What you fear and want: not told.\n");

            if (ahead.FameVsHappinessNote.Length > 0)
                sb.Append("\n<b>FAME vs. HAPPINESS</b>\n<color=#B8D4E8>").Append(ahead.FameVsHappinessNote).Append("</color>\n");

            if (ahead.Scenarios.Count > 0)
            {
                sb.Append("\n<b>2026–2027 PREDICTIVE BRANCHES</b>\n");
                foreach (var sc in ahead.Scenarios)
                {
                    sb.Append("• <b>").Append(sc.Name.Length > 0 ? sc.Name : "A future").Append("</b>");
                    if (sc.Probability.HasValue) sb.Append(" (p=").Append(Percent(sc.Probability.Value)).Append(')');
                    if (sc.EndEconomicLevel.HasValue || sc.EndHappiness.HasValue)
                        sb.Append(": Econ ").Append(Or(sc.EndEconomicLevel, Percent)).Append(", Happy ").Append(Or(sc.EndHappiness, Percent));
                    sb.Append('\n');
                    if (sc.Summary.Length > 0) sb.Append("  <size=88%><color=#9AB0C8>").Append(sc.Summary).Append("</color></size>\n");
                }
            }
            else sb.Append("Branches ahead: not told.\n");

            if (ahead.MacroSummary.Length > 0)
                sb.Append("\n<size=85%><color=#7C8FA6>").Append(ahead.MacroSummary).Append("</color></size>");
            return sb.ToString();
        }

        public static string DecisionsText(PersonalProfile p)
        {
            List<PersonalProfile.StrategicDecision> all = p.Intelligence.Decisions;
            if (all.Count == 0) return NothingWorkedOut;
            var sb = new StringBuilder(1400);
            sb.Append("<b>What to decide</b>\n");
            if (all.Exists(d => d.Judged())) sb.Append(ScoredByJev);
            sb.Append('\n');
            var meta = new List<string>();
            for (int i = 0; i < Math.Min(6, all.Count); i++)
            {
                PersonalProfile.StrategicDecision d = all[i];
                // without a score a row has its text and nothing else
                sb.Append("<b>");
                if (d.Judged() && d.Rank.HasValue) sb.Append('#').Append(d.Rank.Value).Append(' ');
                sb.Append(d.Title).Append("</b>\n");
                meta.Clear();
                if (d.Horizon.Length > 0) meta.Add(d.Horizon);
                if (d.JevPriorityScore.HasValue) meta.Add("Jev Priority " + Score(d.JevPriorityScore.Value));
                if (d.JevHappinessAlignment.HasValue) meta.Add((d.JevPriorityScore.HasValue ? "Happiness " : "Jev Happiness ") + Score(d.JevHappinessAlignment.Value));
                if (meta.Count > 0) sb.Append("<size=86%><color=#E6C15A>").Append(string.Join(" · ", meta)).Append("</color></size>\n");
                if (d.Action.Length > 0) sb.Append(d.Action).Append('\n');
                if (d.ExpectedMonthlyImpact.Length > 0)
                    sb.Append("<size=86%><color=#6CE0A0>Impact: ").Append(d.ExpectedMonthlyImpact).Append("</color></size>");
                if (d.AvoidPitfall.Length > 0)
                    sb.Append(d.ExpectedMonthlyImpact.Length > 0 ? " · " : "").Append("<size=86%><color=#F07890>Avoid: ").Append(d.AvoidPitfall).Append("</color></size>");
                sb.Append("\n\n");
            }
            return sb.ToString();
        }

        public static string WaysText(PersonalProfile p)
        {
            if (p.Rivers.Count == 0) return NothingWorkedOut;
            var sb = new StringBuilder(1400);
            sb.Append("<b>Ways to earn</b>\n");
            if (p.Rivers.Exists(r => r.Judged())) sb.Append(ScoredByJev);
            sb.Append('\n');
            var parts = new List<string>();
            for (int i = 0; i < Math.Min(8, p.Rivers.Count); i++)
            {
                PersonalProfile.EconomicRiver r = p.Rivers[i];
                sb.Append("<b>");
                if (r.Judged()) sb.Append(i + 1).Append(". ");
                sb.Append(r.Name).Append("</b>\n");

                var meta = new StringBuilder();
                if (r.JevVerdict.Length > 0)
                {
                    string colour = r.JevVerdict == "prioritize_now" ? "#F5C242" : r.JevVerdict == "build_as_option" ? "#54D2F0" : r.JevVerdict == "cap_downside_exit" ? "#F06484" : "#9AA7B8";
                    meta.Append("<color=").Append(colour).Append('>').Append(r.JevVerdict.Replace('_', ' ').ToUpperInvariant()).Append("</color>");
                }
                parts.Clear();
                if (r.JevCashViability.HasValue) parts.Add("Cash " + r.JevCashViability.Value.ToString("0.0", Ci));
                if (r.JevParetoUpside.HasValue) parts.Add("Pareto " + r.JevParetoUpside.Value.ToString("0.0", Ci));
                if (r.JevAutonomyFit.HasValue) parts.Add("Auto " + r.JevAutonomyFit.Value.ToString("0.0", Ci));
                if (r.Judged())
                {
                    if (meta.Length > 0) meta.Append(" · ");
                    if (r.JevCompositeScore.HasValue)
                    {
                        meta.Append("Jev composite <b>").Append(r.JevCompositeScore.Value.ToString("0.00", Ci)).Append("/4</b>");
                        if (parts.Count > 0) meta.Append(" (").Append(string.Join(", ", parts)).Append(')');
                    }
                    else meta.Append(parts.Count > 0 ? "Jev: " + string.Join(", ", parts) : "judged by Jev");
                }

                parts.Clear();
                double? low = r.MonthlyPotentialLow, high = r.MonthlyPotentialHigh;
                if (low.HasValue && high.HasValue) parts.Add("Potential: " + Dollars(low.Value) + "–" + Dollars(high.Value) + "/mo");
                else if (low.HasValue) parts.Add("Potential: from " + Dollars(low.Value) + "/mo");
                else if (high.HasValue) parts.Add("Potential: up to " + Dollars(high.Value) + "/mo");
                if (r.TimeToCashMonths.HasValue) parts.Add("~" + r.TimeToCashMonths.Value.ToString(Ci) + " mo to cash");
                if (parts.Count > 0) meta.Append(meta.Length > 0 ? "\n" : "").Append(string.Join(" · ", parts));

                if (meta.Length > 0) sb.Append("<size=86%>").Append(meta).Append("</size>\n");
                if (r.Why.Length > 0) sb.Append("<size=86%><color=#9AB0C8>").Append(r.Why).Append("</color></size>\n");
                sb.Append('\n');
            }
            return sb.ToString();
        }

        public static string StoryText(PersonalProfile p)
        {
            var sb = new StringBuilder(1400);
            bool roles = p.Timeline.Exists(c => c.JevCausalRole.Length > 0);
            sb.Append(roles ? "<b>LIFE STORY TIMELINE & CAUSAL ROLES</b>\n" : "<b>LIFE STORY TIMELINE</b>\n");
            int events = 0, years = 0;
            foreach (var c in p.Calendar)
            {
                if (!c.EventCount.HasValue) continue;
                events += c.EventCount.Value;
                years++;
            }
            if (years > 0)
                sb.Append("<size=86%><color=#54D2F0>Calendar telemetry: ").Append(events.ToString("N0", Ci))
                  .Append(" events across ").Append(years).Append(" years</color></size>\n\n");
            if (p.Timeline.Count == 0) sb.Append("Chapters: not told.\n");
            else if (!p.Timeline.Exists(c => c.EconomicLevel.HasValue || c.Happiness.HasValue || c.JevEconomicLeverage.HasValue))
                sb.Append("How well off and happy you were: not told.\n\n");

            var meta = new List<string>();
            foreach (var ch in p.Timeline)
            {
                string span = ch.Last() > ch.Year ? $"{ch.Year}–{ch.Last()}" : ch.Year.ToString(Ci);
                sb.Append("<b>").Append(span);
                if (ch.Title.Length > 0) sb.Append(" · ").Append(ch.Title);
                sb.Append("</b>\n");
                meta.Clear();
                if (ch.JevCausalRole.Length > 0) meta.Add("<color=#E6C15A>" + ch.JevCausalRole.Replace('_', ' ').ToUpperInvariant() + "</color>");
                if (ch.EconomicLevel.HasValue || ch.Happiness.HasValue)
                {
                    meta.Add("Econ " + Or(ch.EconomicLevel, Percent));
                    meta.Add("Happy " + Or(ch.Happiness, Percent));
                }
                if (ch.JevEconomicLeverage.HasValue) meta.Add("Jev Leverage " + Score(ch.JevEconomicLeverage.Value));
                if (meta.Count > 0) sb.Append("<size=85%>").Append(string.Join(" · ", meta)).Append("</size>\n");
                if (ch.Summary.Length > 0) sb.Append("<size=86%><color=#9AB0C8>").Append(ch.Summary).Append("</color></size>\n");
                sb.Append('\n');
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ Narrate / Load Offline Tab

        void BuildNarrateTab(RectTransform parent)
        {
            float y = 0;
            Text(parent, "NarrateHint", "<b>MAP YOUR OWN LIFE STORY (100% OFFLINE)</b>\n<size=85%><color=#9AB0C8>Paste raw transcripts or load any local JSON profile. Saved strictly outside Git at ~/.why-personal/profile.json.</color></size>", 11.5f, 0, y, 422, 42);
            y += 46;

            nameInput = LabeledInput(parent, "Display Name", 0, y, 206, "");
            birthInput = LabeledInput(parent, "Birth Year", 216, y, 206, "");
            y += 44;

            incomeInput = LabeledInput(parent, "Annual Income ($)", 0, y, 206, "");
            netWorthInput = LabeledInput(parent, "Net Worth ($)", 216, y, 206, "");
            y += 44;

            burnInput = LabeledInput(parent, "Monthly Target ($)", 0, y, 206, "");
            followersInput = LabeledInput(parent, "Social Followers", 216, y, 206, "");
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

            statusText = Text(parent, "Status", "From a folder of your own: python3 Tools/personal/analyze.py --input <folder>. Nothing leaves this computer unless you add --ask-jev.", 10f, 0, y, 422, 46);
            statusText.color = new Color(.65f, .82f, .95f);
        }

        /// <summary>A number in its box; the box of one that is not told stays empty.</summary>
        static string Box(double? v) => v.HasValue ? Math.Round(v.Value).ToString("0", Ci) : "";

        /// <summary>What was typed into a box as a number, also as "$95,000"; nothing where it is empty or no number.</summary>
        static double? Typed(TMP_InputField box) =>
            double.TryParse(box.text.Replace("$", ""), NumberStyles.Float | NumberStyles.AllowThousands, Ci, out double v) && !double.IsNaN(v) &&
            !double.IsInfinity(v) ? v : (double?)null;

        /// <summary>The same for what cannot lie below nothing: a net worth may.</summary>
        static double? Amount(TMP_InputField box) => Typed(box) is double v ? Math.Max(0, v) : (double?)null;

        void PopulateNarrateFields(PersonalProfile p)
        {
            if (nameInput == null) return;
            nameInput.text = p.Identity.DisplayName;
            birthInput.text = p.Identity.BirthYear?.ToString(Ci) ?? "";
            incomeInput.text = Box(p.Financial.AnnualIncome);
            netWorthInput.text = Box(p.Financial.NetWorth);
            burnInput.text = Box(p.Financial.MonthlyTargetBurn);
            followersInput.text = Box(p.Fame.Followers);
            if (string.IsNullOrEmpty(narrativeInput.text)) narrativeInput.text = p.Identity.Bio;
            if (!p.IsSample && Path.IsPathRooted(p.SourcePath) && File.Exists(p.SourcePath)) pathInput.text = p.SourcePath;
        }

        void ApplyLiveNarrative()
        {
            int? birth = int.TryParse(birthInput.text, NumberStyles.Integer, Ci, out int year) ? year : (int?)null;
            PersonalProfile p = PersonalProfile.BuildFromNarrative(nameInput.text, birth, Amount(incomeInput), Typed(netWorthInput),
                Amount(burnInput), Amount(followersInput), narrativeInput.text);
            PersonalCausalityLayer.Instance?.SetProfile(p);
            string whose = p.Identity.DisplayName.Length > 0 ? $"'{p.Identity.DisplayName}'" : "your story";
            statusText.text = $"Mapped {whose} ({p.Timeline.Count} chapters) into 3D!" + Elsewhere();
            SelectTab(0);
        }

        void SaveActiveOffline()
        {
            PersonalProfile p = PersonalCausalityLayer.ActiveProfile;
            if (p == null) return;
            try
            {
                // the field's made-up default of a picture run is no path
                string saved = PersonalProfile.SaveOffline(p, pathInput != null && !PersonalProfile.Pictured ? pathInput.text : null, out string kept);
                statusText.text = "Saved: " + saved + (kept == null ? "" : ". The file that lay there is kept beside it: " + Path.GetFileName(kept));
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
            statusText.text = (loaded.Identity.DisplayName.Length > 0 ? "Loaded offline profile: " + loaded.Identity.DisplayName + "." : "Loaded the offline profile.") + Elsewhere();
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
