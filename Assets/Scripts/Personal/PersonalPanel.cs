using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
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
        ScrollRect read;
        Image thumb;
        TMP_InputField nameInput, birthInput, incomeInput, netWorthInput, burnInput, followersInput, narrativeInput, pathInput;
        readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[5];

        int activeTab; // 0 Overview, 1 Decisions, 2 Rivers, 3 Timeline, 4 Narrate/Load
        /// <summary>The profile the boxes were last filled from: what is typed stays until another one comes.</summary>
        PersonalProfile filledFrom;

        /// <summary>The boxes, and what stood in them when they were last filled or mapped.</summary>
        TMP_InputField[] boxes;
        string filled = "";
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
            var hide = UiFactory.Button(panel, "Hide", "Hide", 11, () => SetExpanded(false));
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
            readContainer.gameObject.AddComponent<RectMask2D>();
            readContainer.gameObject.AddComponent<Image>().color = Color.clear; // so that the wheel moves it between its lines too
            bodyText = UiFactory.Text(readContainer, "Body", "", 11.5f, GraphStyle.Text);
            RectTransform body = bodyText.rectTransform;
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = body.pivot = Vector2.one;
            body.offsetMin = body.offsetMax = Vector2.zero;
            bodyText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            read = readContainer.gameObject.AddComponent<ScrollRect>();
            read.viewport = readContainer;
            read.content = body;
            read.horizontal = false;
            read.scrollSensitivity = 30;
            read.movementType = ScrollRect.MovementType.Clamped;
            thumb = UiFactory.Rect(panel, "Thumb").gameObject.AddComponent<Image>();
            thumb.color = new Color(.55f, .65f, .78f, .6f);
            thumb.raycastTarget = false;
            read.onValueChanged.AddListener(_ => Thumb());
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
            thumb.gameObject.SetActive(tab < 4);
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
                  (p.Unreadable ? "your profile.json could not be read" : p.NotFound ? "no profile.json of your own found" : "made up, not yours") +
                  ")</color>"
                : "<color=#38D98A>● OFFLINE PRIVATE PROFILE</color>  <color=#8EA0B5>(local only · gitignored · never in Git)</color>";

            if (activeTab == 0) bodyText.text = OverviewText(p);
            else if (activeTab == 1) bodyText.text = DecisionsText(p);
            else if (activeTab == 2) bodyText.text = WaysText(p);
            else if (activeTab == 3) bodyText.text = StoryText(p);
            else PopulateNarrateFields(p);
            if (activeTab == 4) return;
            // every text begins at its top
            LayoutRebuilder.ForceRebuildLayoutImmediate(bodyText.rectTransform);
            read.verticalNormalizedPosition = 1;
            Thumb();
        }

        /// <summary>How much of the text is seen, and where: a short bar at the drawer's edge while there is more than fits.</summary>
        void Thumb()
        {
            float seen = readContainer.rect.height, all = bodyText.rectTransform.rect.height;
            thumb.enabled = all > seen + 1;
            if (!thumb.enabled) return;
            float high = Mathf.Max(24, seen * seen / all), along = Mathf.Clamp01(bodyText.rectTransform.anchoredPosition.y / (all - seen));
            Place(thumb.rectTransform, PanelWidth - 7, 90 + along * (seen - high), 3, high);
        }

        // ------------------------------------------------------------------ the words of the tabs

        const string NotTold = "not told";

        /// <summary>What the tabs of the ways and the decisions say where the file holds none.</summary>
        public const string NothingWorkedOut =
            "Nothing is worked out here. The three pictures ahead are worked out on this computer from your own file: Tools/personal/README.md.";

        const string ScoredByJev = "<size=88%><color=#9AB0C8>Scored by Jev</color></size>\n";

        /// <summary>A share somebody or something judged.</summary>
        static string Percent(float share) => "\u2248" + Mathf.RoundToInt(share * 100).ToString(Ci) + "%";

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
            if (who.Bio.Length > 0)
            {
                string shown = PersonalProfile.Words(who.Bio, 340);
                sb.Append("<color=#9AB0C8>").Append(shown).Append(shown.Length < who.Bio.Length ? "..." : "").Append("</color>\n");
            }
            sb.Append('\n');

            // a group in which nothing is told is one line
            PersonalProfile.StrategicIntelligence ahead = p.Intelligence;
            if (ahead.ValueCaptureScore.HasValue || ahead.HappinessScore.HasValue || ahead.AutonomyScore.HasValue)
            {
                Func<float, string> of = v => "<b>\u2248" + v.ToString("0", Ci) + "/100</b>";
                sb.Append("<b>2026–2027 CAUSAL SCORES</b>\n• Value Capture ").Append(Or(ahead.ValueCaptureScore, of))
                  .Append(" · Happiness ").Append(Or(ahead.HappinessScore, of))
                  .Append(" · Autonomy ").Append(Or(ahead.AutonomyScore, of)).Append('\n');
            }
            else if (ahead.ProsperityScore is float prosperity)
                sb.Append("• Scores: Prosperity <b>\u2248").Append(prosperity.ToString("0", Ci)).Append("/100</b>\n");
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
            else
            {
                // never "not told" over money the file does tell of
                List<string> other = OtherMoney(money);
                if (other.Count == 0) sb.Append("Money: not told.\n");
                else sb.Append("Income, worth and monthly cost: not told.\n• Money: ").Append(string.Join(" · ", other)).Append('\n');
            }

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
            else
            {
                List<string> other = OtherReach(reach);
                if (other.Count == 0) sb.Append("Reach: not told.\n");
                else sb.Append("Followers: not told.\n• Reach: ").Append(string.Join(" · ", other)).Append('\n');
            }

            if (p.Motives.CoreTension.Length > 0)
                sb.Append("\n<b>CORE CAUSAL TENSION</b>\n").Append(p.Motives.CoreTension).Append('\n');
            else if (!p.Motives.Told) sb.Append("What you fear and want: not told.\n");
            else AppendMotives(sb, p.Motives);

            if (ahead.FameVsHappinessNote.Length > 0)
                sb.Append("\n<b>FAME vs. HAPPINESS</b>\n<color=#B8D4E8>").Append(ahead.FameVsHappinessNote).Append("</color>\n");

            if (ahead.Scenarios.Count > 0)
            {
                sb.Append("\n<b>2026–2027 PREDICTIVE BRANCHES</b>\n");
                foreach (var sc in ahead.Scenarios)
                {
                    sb.Append("• <b>").Append(sc.Name.Length > 0 ? sc.Name : "A future").Append("</b>");
                    if (sc.Probability.HasValue) sb.Append(" (p ").Append(Percent(sc.Probability.Value)).Append(')');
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

        /// <summary>What is told of money beside income, net worth and monthly cost.</summary>
        internal static List<string> OtherMoney(PersonalProfile.FinancialInfo money)
        {
            var said = new List<string>();
            if (money.LiquidAssets is double liquid) said.Add("liquid " + PersonLife.Money(liquid));
            if (money.Debt is double debt) said.Add("debt " + PersonLife.Money(debt));
            if (money.RunwayMonths is float runway) said.Add("runway " + runway.ToString("0.#", Ci) + " months");
            if (money.WealthPercentile is float wealth) said.Add("wealth " + Mathf.RoundToInt(wealth * 100) + "%ile");
            if (money.FinancialAutonomy is float free) said.Add("financial autonomy " + Percent(free));
            if (money.MonthlySocialBudget is double social) said.Add("social budget " + Dollars(social) + "/mo");
            if (money.LivingSituation.Length > 0) said.Add(money.LivingSituation);
            return said;
        }

        /// <summary>What is told of reach where neither followers, mutuals, cloud bridges nor a tier are.</summary>
        static List<string> OtherReach(PersonalProfile.FameInfo reach)
        {
            var said = new List<string>();
            if (reach.Handle.Length > 0) said.Add("@" + reach.Handle.TrimStart('@'));
            if (reach.Following.HasValue) said.Add("follows " + reach.Following.Value.ToString("N0", Ci));
            if (reach.SecondDegreeReach.HasValue) said.Add(reach.SecondDegreeReach.Value.ToString("N0", Ci) + " at second degree");
            if (reach.Communities.HasValue) said.Add("communities: " + reach.Communities.Value.ToString("N0", Ci));
            if (reach.DmThreads.HasValue) said.Add("message threads: " + reach.DmThreads.Value.ToString("N0", Ci));
            if (reach.InteractionEvents.HasValue) said.Add("interactions: " + reach.InteractionEvents.Value.ToString("N0", Ci));
            if (reach.FamePercentileInCloud is float fame) said.Add("fame " + Mathf.RoundToInt(fame * 100) + "%ile");
            if (reach.TopTies.Count > 0) said.Add("closest ties: " + reach.TopTies.Count);
            if (reach.CloudBridges.Count > 0) said.Add("cloud bridges: " + reach.CloudBridges.Count);
            return said;
        }

        /// <summary>Fears and wishes told without a sentence on the tension between them.</summary>
        static void AppendMotives(StringBuilder sb, PersonalProfile.MotivesInfo mind)
        {
            sb.Append("\n<b>WHAT YOU FEAR AND WANT</b>\n");
            var said = new List<string>();
            if (mind.FearShare is float fear) said.Add("Fear " + Percent(fear));
            if (mind.DesireShare is float wish) said.Add("Wish " + Percent(wish));
            if (mind.Reason is float reason) said.Add("Reason " + Percent(reason));
            if (mind.Agency is float agency) said.Add("Agency " + Percent(agency));
            if (mind.Cooperation is float together) said.Add("Cooperation " + Percent(together));
            if (mind.AutonomyDesire is float own) said.Add("Wish for autonomy " + Percent(own));
            if (said.Count > 0) sb.Append(string.Join(" · ", said)).Append('\n');
            if (mind.DominantFears.Count > 0) sb.Append("• Fear: ").Append(string.Join(", ", mind.DominantFears)).Append('\n');
            if (mind.DominantDesires.Count > 0) sb.Append("• Wish: ").Append(string.Join(", ", mind.DominantDesires)).Append('\n');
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
            if (p.Rivers.Exists(r => r.Scored())) sb.Append(ScoredByJev);
            sb.Append('\n');
            var parts = new List<string>();
            for (int i = 0; i < Math.Min(8, p.Rivers.Count); i++)
            {
                PersonalProfile.EconomicRiver r = p.Rivers[i];
                sb.Append("<b>");
                int rank = p.WayRank(r);
                if (rank > 0) sb.Append(rank).Append(". ");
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
            boxes = new[] { nameInput, birthInput, incomeInput, netWorthInput, burnInput, followersInput, narrativeInput };
            filled = Typed();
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
                statusText.text = "Loaded fictional sample profile." + (Unmapped ? " The boxes keep what you typed." : "") + YearsAhead();
            });
            Place((RectTransform)loadSampleBtn.transform, 216, y, 206, 26);
            y += 34;

            statusText = Text(parent, "Status", "From a folder of your own: python3 Tools/personal/analyze.py --input <folder>. Nothing leaves this computer unless you add --ask-jev.", 10f, 0, y, 422, 46);
            statusText.color = new Color(.65f, .82f, .95f);
        }

        /// <summary>A number in its box; the box of one that is not told stays empty.</summary>
        static string Box(double? v) => v.HasValue ? Math.Round(v.Value).ToString("0", Ci) : "";

        /// <summary>
        /// A number as somebody types it: "95000", "$95,000", "95k", "1.2m". Null where it is empty, and where it cannot be read for sure
        /// ("1,2m" and "95.000" mean other things elsewhere).
        /// </summary>
        public static double? ReadNumber(string typed)
        {
            string text = (typed ?? "").Replace("$", "").Replace(" ", "");
            double times = 1;
            if (text.EndsWith("k", StringComparison.OrdinalIgnoreCase)) times = 1e3;
            else if (text.EndsWith("m", StringComparison.OrdinalIgnoreCase)) times = 1e6;
            if (times > 1) text = text.Substring(0, text.Length - 1);
            if (!Regex.IsMatch(text, @"^-?(\d{1,3}(,\d{3})+|\d+)(\.\d+)?$") || times == 1 && Regex.IsMatch(text, @"\.\d{3}$")) return null;
            return double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, Ci, out double v) && !double.IsInfinity(v)
                ? v * times : (double?)null;
        }

        /// <summary>
        /// What the six boxes and the story show for a profile, in their order on the tab: all empty for the made-up person, whose numbers
        /// must never become somebody's own.
        /// </summary>
        public static string[] BoxTexts(PersonalProfile p) => p.IsSample
            ? new[] { "", "", "", "", "", "", "" }
            : new[]
            {
                p.Identity.DisplayName, p.Identity.BirthYear?.ToString(Ci) ?? "", Box(p.Financial.AnnualIncome), Box(p.Financial.NetWorth),
                Box(p.Financial.MonthlyTargetBurn), Box(p.Fame.Followers), p.Identity.Bio,
            };

        string Typed() => string.Join("\n", Array.ConvertAll(boxes, box => box.text));

        /// <summary>Somebody typed something that is neither drawn nor saved yet.</summary>
        bool Unmapped => Typed() != filled;

        void PopulateNarrateFields(PersonalProfile p)
        {
            if (nameInput == null || p == filledFrom) return;
            filledFrom = p;
            if (!p.IsSample && Path.IsPathRooted(p.SourcePath) && File.Exists(p.SourcePath)) pathInput.text = p.SourcePath;
            // another life was opened over what somebody was typing: that is not thrown away
            if (Unmapped) return;
            string[] texts = BoxTexts(p);
            for (int i = 0; i < boxes.Length; i++) boxes[i].text = texts[i];
            filled = Typed();
        }

        void ApplyLiveNarrative()
        {
            var unread = new List<string>();
            // what cannot be read is named, and stays in its box
            double? Read(TMP_InputField box, string name, bool below = false)
            {
                if (box.text.Trim().Length == 0) return null;
                double? v = ReadNumber(box.text);
                if (v == null || v < 0 && !below) unread.Add(name);
                return below || v >= 0 ? v : null;
            }

            int? birth = null;
            if (birthInput.text.Trim().Length > 0)
            {
                if (int.TryParse(birthInput.text, NumberStyles.Integer, Ci, out int year) && year >= 1900 && year <= PersonalProfile.ThisYear)
                    birth = year;
                else unread.Add("Birth Year");
            }

            PersonalProfile p = PersonalProfile.BuildFromNarrative(nameInput.text, birth, Read(incomeInput, "Annual Income"),
                Read(netWorthInput, "Net Worth", true), Read(burnInput, "Monthly Target"), Read(followersInput, "Social Followers"),
                narrativeInput.text);
            // the boxes keep what was typed into them
            filledFrom = p;
            filled = Typed();
            PersonalCausalityLayer.Instance?.SetProfile(p);
            string whose = p.Identity.DisplayName.Length > 0 ? $"'{p.Identity.DisplayName}'" : "your story";
            statusText.text = $"Mapped {whose} ({p.Timeline.Count} chapters) into 3D!" +
                              (unread.Count > 0 ? " Not read: " + string.Join(", ", unread) + ". Write 95000, 95k or 1.2m." : "") + YearsAhead();
            // what could not be read is said here, beside its box
            if (unread.Count == 0) SelectTab(0);
        }

        void SaveActiveOffline()
        {
            PersonalProfile p = PersonalCausalityLayer.ActiveProfile;
            if (p == null) return;
            // the life that is drawn is saved, never something that only looks saved
            if (Unmapped)
            {
                statusText.text = "Not saved: what you typed is not mapped yet. Press \"Analyze & Map to 3D\" first.";
                return;
            }

            try
            {
                // the field's made-up default of a picture run is no path
                string saved = PersonalProfile.SaveOffline(p, pathInput != null && !PersonalProfile.Pictured ? pathInput.text : null, out string kept);
                statusText.text = "Saved: " + saved + (kept == null ? "" : ". The file that lay there is kept beside it: " + Path.GetFileName(kept) +
                                  (p.Typed ? ". The new one holds only the boxes and the story." : ""));
            }
            catch (Exception e)
            {
                statusText.text = "Not saved: " + e.Message;
            }
        }

        /// <summary>Of a life without a book of the years ahead two of the pictures have nothing to show: that is said where it is opened.</summary>
        static string YearsAhead() => LifeDesk.AheadUnreadable ? " Its ahead.json could not be read."
            : LifeDesk.Ahead == null ? " Its years ahead are not worked out yet." : "";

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
            statusText.text = (loaded.Identity.DisplayName.Length > 0 ? "Loaded offline profile: " + loaded.Identity.DisplayName + "." : "Loaded the offline profile.") +
                              (Unmapped ? " The boxes keep what you typed." : "") + YearsAhead();
            SelectTab(0);
        }

        static TMP_InputField LabeledInput(RectTransform parent, string label, float x, float y, float w, string def)
        {
            Text(parent, label + "Lbl", label, 10f, x, y, w, 15).color = new Color(.70f, .78f, .88f);
            Image bg = UiFactory.Panel(parent, label + "Bg", new Color(.05f, .07f, .11f, .96f));
            Place(bg.rectTransform, x, y + 16, w, 24);
            RectTransform area = UiFactory.Rect(bg.transform, "Area").Fill(6, 2, 6, 2);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI txt = UiFactory.Text(area, "Text", def, 11.5f, GraphStyle.Text, TextAlignmentOptions.MidlineLeft);
            txt.rectTransform.Fill(); txt.textWrappingMode = TextWrappingModes.NoWrap;
            TMP_InputField input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area; input.textComponent = txt; input.fontAsset = txt.font; input.pointSize = 11.5f; input.text = def;
            input.restoreOriginalTextOnEscape = false; // Escape leaves the box and keeps what was typed
            return input;
        }

        static TMP_InputField CreateMultilineInput(RectTransform parent, float x, float y, float w, float h)
        {
            Image bg = UiFactory.Panel(parent, "NarrativeBg", new Color(.05f, .07f, .11f, .96f));
            Place(bg.rectTransform, x, y, w, h);
            RectTransform area = UiFactory.Rect(bg.transform, "Area").Fill(8, 6, 8, 6);
            area.gameObject.AddComponent<RectMask2D>(); // a long story moves under the box's edge, with the wheel or as one types
            TextMeshProUGUI txt = UiFactory.Text(area, "Text", "", 11f, GraphStyle.Text, TextAlignmentOptions.TopLeft);
            txt.rectTransform.Fill(); txt.textWrappingMode = TextWrappingModes.Normal;
            TMP_InputField input = bg.gameObject.AddComponent<TMP_InputField>();
            input.lineType = TMP_InputField.LineType.MultiLineNewline;
            input.textViewport = area; input.textComponent = txt; input.fontAsset = txt.font; input.pointSize = 11f;
            input.restoreOriginalTextOnEscape = false;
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
