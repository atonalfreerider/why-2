using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;
using Why.Economy.UI;
using Roles = Why.Economy.EconomyStyle.Roles;

namespace Why.Economy.Layers
{
    /// <summary>
    /// Companies spend too (view "strategy"; the data is <see cref="CorporatePrograms"/>): every stored firm runs the
    /// people's program at its own scale. One firm at a time, the chosen one (pinned, explored or pointed at, else the
    /// largest investor), sends its latest year's money out as broad roads of cut plates (<see cref="Bands"/>,
    /// Docs/handoff/orders/S30-economy-solid.md, part C), each as wide as its dollars: to its suppliers' markets (amber)
    /// and its own workers (blue); investment and research forward over the crest into the future, split into the fear side
    /// (ice: spending so as not to lose position) and the desire side (rose) by Jev's judgment; advertising to the attention
    /// platforms (rose); buybacks and dividends up to the owners (gold); cash taxes and lobbying down into the bedrock
    /// (steel). White arrows show which way Jev judged the money moves it in the hierarchy (climb, reach down, spread
    /// across, lean on the state, harvest). The other firms stand as gold stones (HillActivityLayer) that can be chosen.
    /// <para>The AI cascade: the five hyperscalers' AI investment pours down the hill into computers and chips and into
    /// data-centre buildings, in proportion to the year's US totals for each (BEA computers and peripherals, Census data
    /// centres).</para>
    /// <para>The trail: behind the crest the chosen firm's fiscal years 2015-2025 (<see cref="CorporatePrograms.Firm.History"/>)
    /// lie along its lifeline in the wake, one plate for each year's investment and research, as wide as its dollars and split
    /// the same way, with a gold stone as large as what its owners were paid; the panel has every year in numbers.</para>
    /// Splits of a firm's costs come from its industry's accounts; the judgments are model evidence, not measurements.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillStrategyLayer : GraphLayer
    {
        public override int Order => 63;
        public override IEnumerable<string> RequiredTexts => new[] { CorporatePrograms.Path };
        const string View = "strategy";
        enum Part { Streams, Focus, Arrows, Cascade, Trail, Count }
        /// <summary>Each part's emphasis key, by <see cref="Part"/>: its light in every view is the emphasis table's
        /// (EmphasisTable: full in this view, absent elsewhere).</summary>
        static readonly int[] Keys = EconomyEmphasis.Keys("strategy", "streams", "focus", "arrows", "cascade", "trail");
        static readonly Color Gold = EconomyStyle.Capital, Rose = EconomyStyle.Desire, Ice = EconomyStyle.Fear,
            Blue = EconomyStyle.Wages, Steel = EconomyStyle.Government, White = new Color(1, .97f, .92f), Amber = HillPresets.Amber;
        /// <summary>The tickers whose capital spending is the AI build-out (calendar or nearest fiscal year).</summary>
        static readonly string[] Hyperscalers = { "MSFT", "GOOGL", "AMZN", "META", "ORCL" };
        /// <summary>How many other firms, the largest spenders first, are named beside the chosen one.</summary>
        const int Others = 4;
        /// <summary>The firm pinned by the strategy panel (tower index; -1: follow hover, else the largest investor).</summary>
        public static int Pinned = -1;
        /// <summary>The focused firm (tower index), its readout and the US totals' readout, for the strategy panel.</summary>
        public static int Focused { get; private set; } = -1;
        public static string FocusText { get; private set; } = "";
        public static string ReadoutText { get; private set; } = "";
        /// <summary>The focused firm's years as rows (the trail in numbers), for the strategy panel.</summary>
        public static string HistoryText { get; private set; } = "";
        /// <summary>The towers with a program, largest spender first (the panel's order for previous / next).</summary>
        public static readonly List<int> Ranked = new List<int>();
        /// <summary>The view's key, which says how much of the money its supplier roads carry.</summary>
        public static HillPresets.ViewKey Key { get; private set; } = HillPresets.StrategyKey(0, 0);

        readonly CutPiece[] pieces = new CutPiece[(int)Part.Count];
        readonly Cut cut = new Cut();
        readonly Bands roads = new Bands(), suppliersRoads = new Bands(), cascade = new Bands();
        /// <summary>The roads that leave the hills: forward into the future, to the lip of the cut face and down it. They are
        /// filled apart, since they stand before the crest, where no ground is to be cleared.</summary>
        readonly Bands forward = new Bands(), lip = new Bands(), down = new Bands(), home = new Bands();
        readonly HillStateTips tips = new HillStateTips();
        readonly List<HillLabel> names = new List<HillLabel>(), tip = new List<HillLabel>(1);
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        string json;
        LandSnapshot snapshot; HillLandscape land; CorporatePrograms programs; GameObject content;
        int focused = -2;
        bool named, upright;
        Vector3 attention;
        /// <summary>What the AI build-out's name says, and where it stands (null without it).</summary>
        HillLabel buildOut;
        int clicked = -1;
        string buildOutTold;
        Vector3 buildOutAt;

        public override void Prepare(GraphContext ctx) { json = ctx.Text(CorporatePrograms.Path); }
        public override void Upload(GraphContext ctx) { EconomyStage.Land().Place(transform); }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (HillLandscapeLayer.Current == null || LandService.Current == null) return;
            if (HillLandscapeLayer.Current.Source != LandService.Current) return;
            if (snapshot != LandService.Current || land != HillLandscapeLayer.Current)
            {
                if (!HillRebuilds.Take()) return;
                Build();
            }
            if (content == null) return;
            bool on = LandView.PresetId == View;
            content.SetActive(on);
            if (!on) { Unname(); return; }
            // a firm chosen by its stone: the explorer flies close to it, but here the picture is its year's money, so the
            // view keeps its own
            if (HillExplorer.Company != clicked)
            {
                clicked = HillExplorer.Company;
                var preset = GraphRoot.Instance.CurrentPreset;
                if (clicked >= 0 && preset != null && preset.Id == View) rig.FlyTo(preset.Pose(), 1.1f);
            }
            int f = Focus(out _);
            if (f != focused || upright != ScreenLayout.IsPortrait) { focused = f; Focused = f; upright = ScreenLayout.IsPortrait; DrawFocus(); Unname(); }
            for (int i = 0; i < pieces.Length; i++) pieces[i]?.Follow(Keys[i]);
            if (tips.Look(rig.Cam, transform)) { tip.Clear(); var l = tips.Label(); if (l != null) tip.Add(l); HillLabels.Set(tips, tip); }
            if (!named) { HillLabels.Set(this, names); named = true; }
        }

        void Unname()
        {
            if (!named) return;
            HillLabels.Clear(this); HillLabels.Clear(tips); named = false; tips.Leave();
        }

        /// <summary>The firm drawn in full (tower index): the pinned or explorer's firm, else the hovered or selected company
        /// line's tower (<paramref name="chosen"/>), else the largest investor.</summary>
        int Focus(out bool chosen)
        {
            chosen = true;
            if (programs == null) return -1;
            if (Pinned >= 0 && Pinned < snapshot.Land.Towers.Length && programs.OfTower(Tower(Pinned)) != null) return Pinned;
            if (HillExplorer.Company >= 0 && programs.OfTower(Tower(HillExplorer.Company)) != null) return HillExplorer.Company;
            int life = HillWaveLayer.HoverCompany >= 0 ? HillWaveLayer.HoverCompany : HillWaveLayer.SelectedCompany;
            var lives = CompanyLives.Get();
            if (life >= 0 && lives != null && life < lives.Lives.Length)
            {
                var towers = snapshot.Land.Towers;
                for (int t = 0; t < towers.Length; t++) if (CompanyLives.Matches(towers[t].Ticker, towers[t].Name, lives.Lives[life])) return t;
            }
            chosen = false;
            int best = -1; double most = 0;
            for (int t = 0; t < snapshot.Land.Towers.Length; t++) { var p = programs.OfTower(Tower(t)); if (p != null && p.Invest > most) { most = p.Invest; best = t; } }
            return best;
        }

        /// <summary>The capture index of a tower.</summary>
        int Tower(int t) => t >= 0 && t < snapshot.Land.Towers.Length ? snapshot.Land.Towers[t].Company : -1;

        void Build()
        {
            Clear();
            snapshot = LandService.Current; land = HillLandscapeLayer.Current;
            CorporatePrograms.Provide(LandService.Model.Data, json); programs = CorporatePrograms.Get();
            if (programs == null || snapshot.Land.Towers.Length == 0)
            {
                // no firm in this year: nothing of another year's may stay in the panel or the key
                Ranked.Clear(); Focused = -1; focused = -2; FocusText = HistoryText = ReadoutText = "";
                Key = new HillPresets.ViewKey(Array.Empty<(string, Color)>(), "Firms' accounts are drawn from 2024 on.");
                return;
            }
            foreach (string problem in programs.Problems(snapshot.Land.Towers.Length)) Debug.LogError("[Why] Strategy check failed: " + problem);
            content = new GameObject("Corporate programs"); content.transform.SetParent(transform, false);
            var data = LandService.Model.Data;
            // Where attention is sold (the internet platforms' firms, else the internet hill).
            attention = Vector3.zero; int n = 0; var towers = snapshot.Land.Towers;
            var internet = data.IndustryById("internet");
            for (int t = 0; t < towers.Length; t++) if (internet != null && towers[t].Industry == internet.Index) { attention += HillActivityLayer.CompanyHalo(t); n++; }
            attention = n > 0 ? attention / n + Vector3.up * 3 : internet != null ? land.Halo(internet.Index) + Vector3.up * 3 : land.CloudCenter;
            double invest = 0, owners = 0, ads = 0, lobbying = 0, research = 0, deals = 0, taxes = 0, operations = 0; int years = 0;
            Ranked.Clear();
            for (int t = 0; t < towers.Length; t++)
            {
                var p = programs.OfTower(Tower(t)); if (p == null) continue;
                Ranked.Add(t); years += p.History.Length;
                invest += p.Invest; owners += p.Owners; ads += p.Attention; lobbying += double.IsNaN(p.Lobbying) ? 0 : p.Lobbying; research += p.Research;
                deals += p.Deals; taxes += p.State; operations += p.Operations;
            }
            Ranked.Sort((a, c) => programs.OfTower(Tower(c)).Total.CompareTo(programs.OfTower(Tower(a)).Total));
            Cascade();
            focused = -2;
            Readout(invest, research, owners, ads, deals, taxes, lobbying, operations);
            Debug.Log("[Why] Strategy " + snapshot.Year + ": " + programs.Firms.Length + " firms (judgments " + (programs.Model ?? "absent") + "); they spent " +
                LandFacts.Money(operations) + " running the business, invested " + LandFacts.Money(invest) + " + research " + LandFacts.Money(research) +
                ", paid owners " + LandFacts.Money(owners) + ", advertising " + LandFacts.Money(ads) + ", deals " + LandFacts.Money(deals) + ", cash taxes " +
                LandFacts.Money(taxes) + ", lobbying $" + lobbying.ToString("0", LandFacts.Ci) + "M; hyperscalers " + LandFacts.Money(programs.Hyperscalers().y2025) +
                " in 2025, guiding " + LandFacts.Money(programs.Hyperscalers().y2026) + " for 2026.");
            Debug.Log("[Why] Strategy trail: " + years + " firm-years " + CorporatePrograms.FirstYear + "-" + CorporatePrograms.LastYear + " (collected " +
                (programs.HistoryCollected ?? "?") + ", " + programs.HistoryGaps.Length + " gaps named by the collector); a year spans " +
                (HillLandscape.Z(2025) - HillLandscape.Z(2024)).ToString("0.00", LandFacts.Ci) + " units along the wake; " + TrailSummary());
        }

        /// <summary>The trail's story for the log: how the firms' investment and payouts moved from the first year to the last
        /// (the firms with both years), and which firms turned direction.</summary>
        string TrailSummary()
        {
            double invest0 = 0, invest1 = 0, owners0 = 0, owners1 = 0; int both = 0; var turned = new List<string>();
            foreach (var f in programs.Firms)
            {
                if (f.History.Length < 2) continue;
                var a = f.History[0]; var z = f.History[f.History.Length - 1];
                if (a.Year == CorporatePrograms.FirstYear && z.Year == CorporatePrograms.LastYear)
                { both++; invest0 += a.Invest + a.Research; invest1 += z.Invest + z.Research; owners0 += a.Owners; owners1 += z.Owners; }
                if (a.Judged && z.Judged && a.Main != z.Main) turned.Add(f.Name + " " + CorporatePrograms.DirectionShort[a.Main] + " → " + CorporatePrograms.DirectionShort[z.Main]);
            }
            return both + " firms with both ends invested and researched " + LandFacts.Money(invest0) + " in " + CorporatePrograms.FirstYear + " and " +
                LandFacts.Money(invest1) + " in " + CorporatePrograms.LastYear + ", paid owners " + LandFacts.Money(owners0) + " and " + LandFacts.Money(owners1) +
                "; turned: " + (turned.Count == 0 ? "none" : string.Join(", ", turned));
        }

        /// <summary>Cuts what the builder holds into a part's piece, drawn with the ground: before every name, and hiding
        /// what lies behind it. A part's piece is filled again when the firm changes.</summary>
        void Piece(Part part)
        {
            var piece = pieces[(int)part];
            if (piece == null)
            {
                pieces[(int)part] = piece = new CutPiece(content.transform, "Strategy " + part, null, Cut.Ground());
                owned.Add(piece.Mesh);
            }
            cut.Into(piece.Mesh, 2000);
            cut.Clear();
        }

        // ------------------------------------------------------------------ one firm's roads

        /// <summary>The chosen firm: a white mark at its stone, its money's roads and white arrows, its years behind the
        /// crest, the words at their ends and what the pointer is told. Filled only when the firm changes.</summary>
        void DrawFocus()
        {
            var p = focused >= 0 ? programs.OfTower(Tower(focused)) : null;
            names.Clear(); tips.Clear();
            if (buildOut != null)
            {
                names.Add(buildOut);
                tips.Add(buildOutAt - new Vector3(4, 3, 0), buildOutAt + new Vector3(4, 3, 0), buildOutTold);
            }
            roads.Clear(); suppliersRoads.Clear(); forward.Clear(); lip.Clear(); down.Clear(); home.Clear(); cut.Clear(); cut.Fill = .3f;
            if (p == null)
            {
                FocusText = HistoryText = "";
                Key = HillPresets.StrategyKey(0, 0);
                for (int i = 0; i < pieces.Length; i++) if (i != (int)Part.Cascade) Piece((Part)i);
                TipOthers();
                return;
            }
            var data = LandService.Model.Data;
            Vector3 stone = HillActivityLayer.CompanyHalo(focused), foot = HillActivityLayer.CompanyPosition(focused);
            double most = 1; foreach (var t in snapshot.Land.Towers) most = Math.Max(most, t.MarketCap);
            float size = Mathf.Max(2.4f, 6 * Mathf.Sqrt((float)(Math.Max(0, snapshot.Land.Towers[focused].MarketCap) / most)));

            // the white stone at the firm chosen
            cut.Stone(stone, size, White);
            Piece(Part.Focus);
            tips.Add(stone - new Vector3(size, size, 0), stone + new Vector3(size, size, 0), "<b>" + p.Name + "</b>\n" + p.Period +
                (double.IsNaN(p.Revenue) ? "" : " · revenue " + LandFacts.Money(p.Revenue)));
            // upright its name alone: with more words it lay over its own stone, its roads and the white arrow, which the panel
            // puts into words. Under the "What if?" button it moves up to the right, clear of the road to the owners
            Name("<b>" + p.Name + "</b>" + (p.Judged && !upright ? "\n≈ " + Goes[p.Main] + ", " + LandFacts.Percent(p.Direction[p.Main]) : ""),
                stone + Vector3.up * (size + 1), White, upright ? 34 : 46, 18, 1000);
            if (upright) names[names.Count - 1].Fallbacks = new[] { new Vector2(134, 62), new Vector2(110, 0) };

            var bySupplier = new double[land.Hills.Length];
            CorporatePrograms.SplitOperations(p, ValueCapture.Get(), out double suppliers, out double workers, bySupplier);
            var order = new List<int>(); for (int i = 0; i < bySupplier.Length; i++) if (bySupplier[i] > 0) order.Add(i);
            order.Sort((a, c) => bySupplier[c].CompareTo(bySupplier[a]));
            double mostOf = 0, shown = 0;
            for (int k = 0; k < order.Count; k++)
            {
                int j = order[k];
                suppliersRoads.Add(Bands.Pair(1, j), 0, stone, land.Market(j) + Vector3.up * .6f, bySupplier[j], Amber);
                mostOf = Math.Max(mostOf, bySupplier[j]);
            }

            // where its own workers stand: the households of its hill
            Vector3 staff = Vector3.zero; int folk = 0;
            for (int i = 0; i < land.People.Length; i++) if (land.IndustryOf[i] == p.Industry && !land.Cloud[i]) { staff += land.People[i]; folk++; }
            if (folk > 0) staff /= folk; else if (p.Industry >= 0) staff = land.Market(p.Industry);
            if (workers > 0 && p.Industry >= 0) home.Add(Bands.Pair(2, 0), 0, stone, staff + Vector3.up * .8f, workers, Blue);

            double future = p.Invest + p.Research;
            Vector3 ahead = new Vector3(stone.x + 8, stone.y + 2, land.CrestZ + 30);
            if (future > 0)
            {
                forward.Add(Bands.Pair(3, 0), 0, stone, ahead, future * p.Defensive, Ice);
                forward.Add(Bands.Pair(3, 0), 1, stone, ahead, future * (1 - p.Defensive), Rose);
            }
            if (p.Owners > 0) roads.Add(Bands.Pair(4, 0), 0, stone, land.CloudCenter, p.Owners, Gold);
            if (p.Attention > 0) roads.Add(Bands.Pair(5, 0), 0, stone, attention, p.Attention, Rose);
            if (p.Deals > 0 && p.Industry >= 0) roads.Add(Bands.Pair(6, 0), 0, stone, land.Halo(p.Industry) + new Vector3(0, 1.5f, -2), p.Deals, Color.Lerp(Gold, White, .6f));
            double state = p.State + (double.IsNaN(p.Lobbying) ? 0 : p.Lobbying / 1000);
            // over the hill's edge to the lip of the cut face and down it into the bedrock
            float over = stone.x - 16;
            Vector3 edge = new Vector3(over, land.Ground(over, land.CrestZ) + 2, land.CrestZ + 2), bottom = new Vector3(over - 3, HillLandscape.Bedrock + 1.5f, land.CrestZ + 2.5f);
            if (state > 0)
            {
                lip.Add(Bands.Pair(7, 0), 0, stone, edge, state, Steel);
                down.Add(Bands.Pair(7, 0), 0, edge, bottom, state, Steel);
            }

            // the roads of one year's money, each as wide as its dollars in all the pictures they are filled in
            double widest = Math.Max(Math.Max(workers, mostOf), Math.Max(Math.Max(future * p.Defensive, future * (1 - p.Defensive)), Math.Max(p.Owners, state)));
            var look = Bands.Look.Usual; look.Widest = 8; look.Narrowest = 1.8f; look.Rise = 2; look.Arch = .06f; look.Of = widest;
            var few = look; few.Most = 4;
            var level = look; level.Rise = 3; level.Arch = .08f;
            var join = look; join.Points = false;
            var fall = look; fall.Rise = 0; fall.Arch = 0;
            // its workers stand on its own hill: a high arch, so that so short a road is seen beside the stone
            var high = look; high.Rise = 9; high.Arch = 0;
            roads.Fill(cut, land, look);
            suppliersRoads.Fill(cut, land, few);
            shown = suppliersRoads.Drawn;
            forward.Fill(cut, null, level);
            lip.Fill(cut, null, join);
            down.Fill(cut, null, fall);
            home.Fill(cut, null, high);
            Piece(Part.Streams);
            Key = HillPresets.StrategyKey(suppliersRoads.Count, (float)shown);

            // the words where the roads end, and what the pointer is told there; upright a road that ends beside the stone has
            // its number in the panel and under the pointer alone, there is no free place for its words
            void End(Vector3 at, string words, string told, Color colour, float lift, bool beside = false)
            {
                if (!(beside && upright)) Name(words, at, Color.Lerp(colour, White, .35f), lift, 15, 500);
                tips.Add(at - new Vector3(3.5f, 2.5f, 0), at + new Vector3(3.5f, 2.5f, 0), told);
            }
            if (order.Count > 0)
                End(land.Market(order[0]), "suppliers ≈ " + LandFacts.Money(suppliers), "<b>Suppliers</b> ≈ " + LandFacts.Money(suppliers) +
                    "\nthe largest: " + data.Industries[order[0]].Name + " (from its industry's accounts)", Amber, 26);
            if (workers > 0 && p.Industry >= 0)
                End(staff, "workers ≈ " + LandFacts.Money(workers), "<b>Workers</b> ≈ " + LandFacts.Money(workers) + "\nits own, from its industry's accounts", Blue, -26, true);
            if (future > 0)
                End(ahead, "invests " + LandFacts.Money(future) + "\n≈ " + LandFacts.Percent(p.Defensive) + " so as not to fall behind",
                    "<b>Invests " + LandFacts.Money(p.Invest) + (p.Research > 0 ? " and researches " + LandFacts.Money(p.Research) : "") + "</b>\n≈ " +
                    LandFacts.Percent(p.Defensive) + " so as not to fall behind, " + LandFacts.Percent(1 - p.Defensive) + " for new demand (Jev)", Ice, -34, true);
            if (p.Owners > 0)
                End(land.CloudCenter, "owners " + LandFacts.Money(p.Owners), "<b>Owners</b> " + LandFacts.Money(p.Owners) + "\nbuybacks and dividends", Gold, 24);
            if (state > 0)
                End(bottom, "the state " + LandFacts.Money(state), "<b>Taxes " + LandFacts.Money(p.State) + "</b>" +
                    (double.IsNaN(p.Lobbying) ? "" : "\nlobbying $" + p.Lobbying.ToString("0.0", LandFacts.Ci) + "M"), Steel, -24);
            if (p.Attention > 0)
                tips.Add(attention - new Vector3(3.5f, 2.5f, 0), attention + new Vector3(3.5f, 2.5f, 0), "<b>Advertising</b> " + LandFacts.Money(p.Attention));

            Arrows(p, stone, size);
            Trail(p);
            TipOthers();
            string D(int d) => CorporatePrograms.DirectionShort[d] + " " + LandFacts.Percent(p.Direction[d]);
            var dirs = new List<int>(); for (int d = 0; d < CorporatePrograms.Directions; d++) dirs.Add(d);
            dirs.Sort((a, c) => p.Direction[c].CompareTo(p.Direction[a]));
            // the investment's split is Jev's judgment, named as such with its confidence (at most one half for every firm),
            // so it is not read as the year readout's model fear share of household spending. The line wraps in the panel
            // (for every firm in landscape): the bracket, the demand share and the lobbying each stay whole (<nobr>), never split
            string text = "<b>" + p.Name + "</b> · " + p.Period + (double.IsNaN(p.Revenue) ? "" : " · revenue " + LandFacts.Money(p.Revenue)) +
                "\n<color=#FFCC85>runs the business " + LandFacts.Money(p.Operations) + "</color> (suppliers ≈ " + LandFacts.Money(suppliers) + " · <color=#6FB6FF>workers ≈ " + LandFacts.Money(workers) + "</color>)" +
                "\ninvests " + LandFacts.Money(p.Invest) + (p.Research > 0 ? " + research " + LandFacts.Money(p.Research) : "") + ": <color=#4FB8FF>defensive " + LandFacts.Percent(p.Defensive) +
                "</color>" + (p.Judged ? " <nobr>(Jev, confidence " + p.DefensiveConfidence.ToString("0.00", LandFacts.Ci) + " of 1)</nobr>" : "") +
                " · <nobr><color=#FF5C8A>for new demand " + LandFacts.Percent(1 - p.Defensive) + "</color></nobr> · AI " + LandFacts.Percent(p.Ai) +
                "\n" + (p.Attention > 0 ? "<color=#FF5C8A>advertising " + LandFacts.Money(p.Attention) + "</color> · " : "") + (p.Deals > 0 ? "deals " + LandFacts.Money(p.Deals) + " · " : "") +
                "<color=#FFB347>owners " + LandFacts.Money(p.Owners) + "</color> · taxes " + LandFacts.Money(p.State) +
                (double.IsNaN(p.Lobbying) ? "" : " · <nobr>lobbying $" + p.Lobbying.ToString("0.0", LandFacts.Ci) + "M</nobr>") +
                "\n<b>which way its money moves it</b> (Jev): " + D(dirs[0]) + " · " + D(dirs[1]) + " · " + D(dirs[2]) +
                (string.IsNullOrEmpty(p.Strategy) ? "" : "\n\n<size=90%><i>What it says: " + p.Strategy + "</i></size>");
            FocusText = text;
            HistoryText = HistoryRows(p);
        }

        /// <summary>The next largest spenders by name with the way their money moves them, and every firm's stone says so to
        /// the pointer (a click on it follows it).</summary>
        void TipOthers()
        {
            int left = Others;
            Vector3 chosen = HillActivityLayer.CompanyHalo(focused);
            foreach (int t in Ranked)
            {
                if (t == focused) continue;
                var p = programs.OfTower(Tower(t));
                Vector3 at = HillActivityLayer.CompanyHalo(t);
                string way = p.Judged ? "≈ " + CorporatePrograms.DirectionShort[p.Main] + " " + LandFacts.Percent(p.Direction[p.Main]) : "not judged";
                tips.Add(at - new Vector3(2.5f, 2.5f, 0), at + new Vector3(2.5f, 2.5f, 0), "<b>" + p.Name + "</b>\n" + way + "\nclick to follow it");
                // a name close by the chosen firm's would knot with its own: the pointer names that one
                if (left <= 0 || new Vector2(at.x - chosen.x, at.y - chosen.y).magnitude < NameRoom) continue;
                left--;
                Name(p.Name, at + Vector3.up * 2.5f, Color.Lerp(Gold, White, .5f), 18, 14, 100 - Others + left);
            }
        }

        /// <summary>How far from the chosen firm's stone, across and up, another firm has to stand to be named (land units).</summary>
        const float NameRoom = 30;

        /// <summary>Jev's directions in the words of the hill (<see cref="CorporatePrograms.DirectionShort"/>'s order).</summary>
        static readonly string[] Goes = { "its money goes up the hill", "its money goes down the hill", "its money spreads across", "its money leans on the state", "its money is taken out" };

        /// <summary>Which way the money moves the firm: a white arrow of cut stone for each direction Jev gave at least a
        /// fifth of its weight, as long as its probability (spreading across: a ring around the firm). Judgments, not
        /// dollars.</summary>
        void Arrows(CorporatePrograms.Firm p, Vector3 stone, float size)
        {
            cut.Clear(); cut.Fill = .42f;
            if (p.Judged)
            {
                for (int d = 0; d < CorporatePrograms.Directions; d++)
                {
                    float w = p.Direction[d]; if (w < .2f) continue;
                    Color colour = White * (.55f + .45f * w); colour.a = 1;
                    Vector3 way = Way(d, stone, snapshot.Year); way.z = 0;
                    if (way == Vector3.zero) { cut.Ring(stone, size + 1, size + 1.8f + 1.4f * w, 14, 0, Mathf.PI * 2, .08f, .5f, colour); continue; }
                    way.Normalize();
                    Vector3 side = new Vector3(-way.y, way.x, 0), from = stone + way * (size + .8f) + new Vector3(0, 3, 3);
                    float length = 9 + 15 * w, half = .7f + 1.4f * w, head = 4 + 2.5f * w;
                    Vector3 neck = from + way * (length - head), tip = from + way * length;
                    cut.Plate(from - side * half, neck - side * half, neck + side * half, from + side * half, .3f, colour, .9f);
                    cut.Tri(neck - side * (half * 2.4f), tip, neck + side * (half * 2.4f), colour, Vector3.one * .9f);
                    tips.Add(Vector3.Min(from, tip) - new Vector3(1, 1, 0), Vector3.Max(from, tip) + new Vector3(1, 1, 0),
                        "<b>" + p.Name + "</b>: which way its money moves it\n≈ " + CorporatePrograms.DirectionShort[d] + " " + LandFacts.Percent(w) + " (Jev)");
                }
            }
            Piece(Part.Arrows);
        }

        // ------------------------------------------------------------------ the trail behind the crest

        /// <summary>
        /// The chosen firm's years behind the crest along its lifeline (past the line's end at its tower, carried on at the
        /// tower's height): a plate over each year's stretch of the time axis (the crest's year up to the crest), as wide as
        /// its investment and research, split into the fear side (ice) and the desire side (rose) by that year's judgment,
        /// and over its fiscal year's midpoint a gold stone as large as what its owners were paid. One name says from
        /// which year on; the pointer and the panel tell every year.
        /// </summary>
        void Trail(CorporatePrograms.Firm p)
        {
            cut.Clear(); cut.Fill = .24f;
            int life = LifeOf(focused);
            for (int k = 0; k < p.History.Length; k++)
            {
                var y = p.History[k];
                if (!Stretch(y, out double from, out double to, out double mid)) continue;
                Vector3 a = TrailAt(life, p, from) + Vector3.up * 2, b = TrailAt(life, p, to) + Vector3.up * 2;
                double future = y.Invest + y.Research;
                float width = 2.4f + Mathf.Sqrt((float)Math.Max(0, future)) * .36f;
                if (future > 0)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, b - a); side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
                    float split = -width * .5f + width * y.Defensive;
                    void Lane(float e0, float e1, Color colour)
                    {
                        if (e1 - e0 < .05f) return;
                        colour = colour * .7f; colour.a = 1;
                        cut.Plate(a + side * e0, b + side * e0, b + side * e1, a + side * e1, -.2f, colour, .7f);
                    }
                    Lane(-width * .5f, split, Ice);
                    Lane(split, width * .5f, Rose);
                }
                Vector3 c = TrailAt(life, p, mid) + Vector3.up * 2;
                float gold = .6f + Mathf.Sqrt((float)Math.Max(0, y.Owners)) * .14f;
                if (y.Owners > 0) cut.Stone(c + Vector3.up * (gold + .5f), gold, Gold * .85f + new Color(0, 0, 0, 1));
                string words = "<b>" + y.Year + "</b>" + (y.Judged ? " " + CorporatePrograms.DirectionShort[y.Main] : "");
                tips.Add(c - new Vector3(width * .5f, .5f, .5f), c + new Vector3(width * .5f, 2 * gold + 1.5f, .5f), words + "\ninvests " + LandFacts.Money(future) +
                    " · owners " + LandFacts.Money(y.Owners) + (y.Judged ? "\n≈ defensive " + LandFacts.Percent(y.Defensive) + " · AI " + LandFacts.Percent(y.Ai) + " (Jev)" : ""));
                if (k > 0) continue;
                Name("its years since " + y.Year, c + Vector3.up * (2 * gold + 1), Color.Lerp(White, Steel, .3f), 14, 14, 50);
                // (upright under the road to the owners, not on it)
                if (upright) names[names.Count - 1].PixelOffset = new Vector2(110, 0);
            }
            Piece(Part.Trail);
        }

        /// <summary>A history year's stretch of the time axis: its calendar year (less a small gap on each side, so the years
        /// read apart), cut at the crest; and the fiscal year's midpoint within it. False when nothing of it lies before the crest.</summary>
        bool Stretch(CorporatePrograms.Firm y, out double from, out double to, out double mid)
        {
            from = y.Year - .46; to = Math.Min(y.Year + .46, snapshot.Year);
            mid = Math.Max(from, Math.Min(y.Position, to));
            return to - from > .05;
        }

        /// <summary>A firm's place on its lifeline at a (fractional) year (<see cref="HillWaveLayer.CompanyAtYear"/>); without
        /// a line, above its industry's ridge.</summary>
        Vector3 TrailAt(int life, CorporatePrograms.Firm p, double year)
        {
            if (life >= 0 && HillWaveLayer.CompanyAtYear(life, year, out Vector3 at)) return at;
            float z = Mathf.Min(HillLandscape.Z(year), land.CrestZ - .4f);
            if (p.Industry < 0) return new Vector3(HillLandscape.FootX, 4, z);
            Vector2 ridge = land.RidgeAt(year, p.Industry);
            return new Vector3(ridge.x, land.RidgeTopAt(year, p.Industry) + 4, z);
        }

        /// <summary>The company life (<see cref="CompanyLives"/>) of a tower, or -1.</summary>
        int LifeOf(int t)
        {
            var lives = CompanyLives.Get(); var towers = snapshot.Land.Towers;
            return lives == null || t < 0 || t >= towers.Length ? -1 : lives.OfTower(towers[t].Ticker, towers[t].Name);
        }

        /// <summary>Which way a direction points from a place in a year: climbing toward the tech tier, reaching down toward
        /// raw materials, leaning down into the state's bedrock, harvesting up to the owners' cloud; zero for spreading
        /// across (drawn as a ring).</summary>
        Vector3 Way(int d, Vector3 at, int year)
        {
            switch ((CorporatePrograms.Direction)d)
            {
                case CorporatePrograms.Direction.Climb: { var tech = land.TierBand(year, 4); return new Vector3((tech.x + tech.y) * .5f - at.x, 18, 0); }
                case CorporatePrograms.Direction.IntegrateDown: { var raw = land.TierBand(year, 1); return new Vector3((raw.x + raw.y) * .5f - at.x, -18, 0); }
                case CorporatePrograms.Direction.LeanOnState: return Vector3.down;
                case CorporatePrograms.Direction.Harvest: return land.CloudCenter - at;
                default: return Vector3.zero;
            }
        }

        /// <summary>The focused firm's years as rows for the panel: investment and research, owners' payout, the defensive
        /// share of its investment, the AI share and the main way its money moved it, each judged on the year's numbers alone.</summary>
        static string HistoryRows(CorporatePrograms.Firm p)
        {
            if (p.History.Length == 0) return "";
            var h = p.History; var sb = new System.Text.StringBuilder();
            // "defensive" is the tightest header for its column: from 51% it ends about two letters (10 units at 10.5 pt) before
            // the AI column at 65%
            sb.Append("<b>THE TRAIL</b> · ").Append(h[0].Year).Append('-').Append(h[h.Length - 1].Year)
              .Append(" from its 10-Ks (SEC XBRL); Jev judged each year on its numbers alone\n")
              .Append("<color=#9AA8B8>year<pos=17%>invest + R&D<pos=39%>owners<pos=51%>defensive<pos=65%>AI<pos=74%>way</color>\n");
            foreach (var y in h)
            {
                sb.Append(y.Year);
                if (!string.IsNullOrEmpty(y.FiscalYear) && y.FiscalYear != "FY" + y.Year) sb.Append(" <size=75%>").Append(y.FiscalYear).Append("</size>");
                sb.Append("<pos=17%>").Append(LandFacts.Money(y.Invest + y.Research)).Append("<pos=39%><color=#FFB347>").Append(LandFacts.Money(y.Owners))
                  .Append("</color><pos=51%><color=#4FB8FF>").Append(y.Judged ? LandFacts.Percent(y.Defensive) : "-").Append("</color><pos=65%>")
                  .Append(y.Judged ? LandFacts.Percent(y.Ai) : "-").Append("<pos=74%>").Append(y.Judged ? CorporatePrograms.DirectionShort[y.Main] : "-").Append('\n');
            }
            var last = h[h.Length - 1];
            if (last.Judged && p.Judged && last.Main != p.Main)
                sb.Append("<size=85%><color=#9AA8B8>With its own words (above) Jev reads ").Append(last.Year).Append(" as ")
                  .Append(CorporatePrograms.DirectionShort[p.Main]).Append(", on the numbers alone as ").Append(CorporatePrograms.DirectionShort[last.Main]).Append(".</color></size>");
            return sb.ToString();
        }

        /// <summary>The AI build-out pouring down the hill: each hyperscaler's AI investment (its investment times Jev's AI
        /// share) to computers and chips and to data-centre construction, split by the year's US totals for the two: the five
        /// firms' money as one road to each.</summary>
        void Cascade()
        {
            buildOut = null;
            var data = LandService.Model.Data; var hardware = data.IndustryById("hardware"); var construction = data.IndustryById("construction");
            if (hardware == null || construction == null) return;
            double computers = programs.Total("privateFixedInvestment2025.computersAndPeripherals"), centers = programs.Total("dataCenterConstruction2025.annual2025");
            if (double.IsNaN(computers) || double.IsNaN(centers) || computers + centers <= 0) return;
            double toChips = computers / (computers + centers), total = 0;
            var towers = snapshot.Land.Towers;
            cascade.Clear();
            Color colour = Amber * .5f; colour.a = 1;
            for (int t = 0; t < towers.Length; t++)
            {
                var p = programs.OfTower(Tower(t)); if (p == null || Array.IndexOf(Hyperscalers, p.Ticker) < 0) continue;
                double ai = p.Invest * p.Ai; if (ai <= 0) continue; total += ai;
                Vector3 stone = HillActivityLayer.CompanyHalo(t) + Vector3.up * 4;
                cascade.Add(Bands.Pair(0, hardware.Index), 0, stone, land.Market(hardware.Index) + Vector3.up * 1.2f, ai * toChips, colour);
                cascade.Add(Bands.Pair(0, construction.Index), 0, stone, land.Market(construction.Index) + Vector3.up * 1.2f, ai * (1 - toChips), colour);
            }
            var look = Bands.Look.Usual; look.Widest = 7; look.Narrowest = 1.6f; look.Rise = 1; look.Arch = .02f; look.Light = .5f;
            cut.Clear(); cut.Fill = .24f;
            cascade.Fill(cut, land, look);
            Piece(Part.Cascade);
            if (total <= 0) return;
            buildOutAt = land.Market(hardware.Index) + Vector3.up * 2;
            buildOut = new HillLabel
            {
                Text = "<b>AI build-out ≈ " + LandFacts.Money(total) + "</b>\n" + LandFacts.Percent(toChips) + " chips · " + LandFacts.Percent(1 - toChips) + " data centres",
                At = buildOutAt, Role = LabelRole.Name, SizePx = 15, Rank = 700,
                Color = Roles.Encoded(Color.Lerp(Amber, White, .4f)), Plate = Roles.Encoded(Roles.InkBacking), PixelOffset = new Vector2(0, -34), OnTop = true,
                // under the tour's card it stands beside it
                Fallbacks = new[] { new Vector2(280, 30), new Vector2(280, -90) }
            };
            buildOutTold = "<b>The AI build-out pours down the hill</b>\nthe hyperscalers' investment × the AI share Jev judged\nUS 2025: computers $" +
                computers.ToString("0", LandFacts.Ci) + "B, data centres $" + centers.ToString("0", LandFacts.Ci) + "B";
        }

        /// <summary>The firms set against the US totals, floating above the summit.</summary>
        void Readout(double invest, double research, double owners, double ads, double deals, double taxes, double lobbying, double operations)
        {
            string M(double b) => double.IsNaN(b) ? "n/a" : LandFacts.Money(b);
            var h = programs.Hyperscalers();
            double nonres = programs.Total("privateFixedInvestment2025.nonresidential"), adsAll = programs.Total("totalAdSpend"), digital = programs.Total("digitalAdRevenue.total"),
                social = programs.Total("digitalAdRevenue.socialMedia"), buybacks = programs.Total("sp500Buybacks2025.ttmSep2025"), dividends = programs.Total("sp500Dividends2025.ttmSep2025"),
                lobbyAll = programs.Total("federalLobbying2025.total"), ma = programs.Total("usMergersAcquisitions2025");
            string text = "<b>COMPANIES SPEND TOO</b> · the " + programs.Firms.Length + " largest firms in their latest fiscal year" +
                "\nran their businesses on " + M(operations) + " · invested " + M(invest) + " + research " + M(research) + " · paid owners " + M(owners) +
                "\nadvertised " + M(ads) + " (disclosed) · bought " + M(deals) + " of companies and stakes · paid " + M(taxes) + " in cash taxes · lobbied $" + lobbying.ToString("0", LandFacts.Ci) + "M" +
                "\n<color=#9AA8B8>All US business in 2025: invested " + M(nonres) + " (BEA) · advertising " + M(adsAll) + ", digital " + M(digital) + ", social " + M(social) +
                " · S&P 500 buybacks " + M(buybacks) + " + dividends " + M(dividends) + " (12 months to Sep 2025) · lobbying " + M(lobbyAll) + " · M&A $" +
                (double.IsNaN(ma) ? "n/a" : ma.ToString("0.0", LandFacts.Ci) + "T") + "</color>" +
                "\n<color=#FFC04A>AI: the hyperscalers spent " + M(h.y2025) + " on capital in 2025 and guide " + M(h.y2026) + " for 2026</color>";
            ReadoutText = text;
        }

        // ------------------------------------------------------------------ plumbing

        /// <summary>A name over the view's marks: <paramref name="lift"/> pixels above its point (below when negative).</summary>
        void Name(string text, Vector3 at, Color color, float lift, float px, float rank)
        {
            names.Add(new HillLabel
            {
                Text = text,
                At = at,
                Role = LabelRole.Name,
                SizePx = px,
                Rank = rank,
                Color = Roles.Encoded(color),
                Plate = Roles.Encoded(Roles.InkBacking),
                PixelOffset = new Vector2(0, lift),
                Fallbacks = new[] { new Vector2(0, -lift), new Vector2(110, 0), new Vector2(-110, 0) },
                OnTop = true
            });
        }

        void Clear()
        {
            Unname();
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            owned.Clear(); Array.Clear(pieces, 0, pieces.Length); names.Clear(); tips.Clear(); content = null; buildOut = null;
        }

        void OnDestroy() { Clear(); Focused = -1; FocusText = ReadoutText = HistoryText = ""; Ranked.Clear(); }
    }
}
