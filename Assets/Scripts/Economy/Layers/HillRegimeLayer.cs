using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;
using Roles = Why.Economy.EconomyStyle.Roles;

namespace Why.Economy.Layers
{
    /// <summary>
    /// Other governments as model changes (view "regimes"; the data is <see cref="Regimes"/>): a thought experiment that
    /// stands the same hills - the United States' industries as BEA measures them - on another state's foundation, drawn
    /// from that state's measured structure. Only the foundation and its reach change; the hills, the people and the money
    /// they make stay the US's, so the title asks "what if" and the caption sets the country's own economy beside them.
    /// Everything is cut from facets (<see cref="Cut"/>):
    /// <list type="bullet">
    /// <item><b>The bedrock</b> under the crest is a solid block as deep as the regime's government spending at all levels
    /// (IMF general government; the same scale as the federal block of the other views: 20% of GDP is 14 units), in slabs
    /// of what it lives on (its revenue mix), a white bar at its revenue, a steel bar at its spending, the gap between
    /// them borrowed. White dashes mark the United States' depth for comparison.</item>
    /// <item><b>Summits.</b> Each hill's summit wears a crown split steel and gold: steel is the state's share of the
    /// leading firm ranked there, gold the private owners'; in the Soviet Union every summit was the state's by law. A
    /// summit no firm is ranked for has only a small grey stone. A steel bar above gives the state's share of the value of
    /// the country's listed firms. The six summits the tour speaks of carry their firm's name; the pointer names the rest.</item>
    /// <item><b>Rules.</b> At the foot of each hill a steel plate as high as the state's rules bind it and a gold one as
    /// high as the industry shapes them (Jev's judgments for the regime; the US keeps the foundation view's own).</item>
    /// <item><b>What the state lives on</b> falls into it from where it comes, at most one road for each part, in its slab's colour.</item>
    /// <item><b>Votes</b> run down from the people into the state as wide as the electoral democracy index (V-Dem);
    /// <b>trade</b> crosses the far border as wide as exports plus imports over GDP (World Bank); the top 1%'s gold ring
    /// above the hills is as large as their share of wealth, a white ring inside it their share of income (WID).</item>
    /// </list>
    /// The regime shown is pinned by <see cref="UI.RegimePanel"/>, or by the tour stop's cues as its card names each state
    /// (through <see cref="ViewVariants"/>); unpinned, the view steps through them (faster during a tour stop without
    /// cues, holding the last). Every number on screen is measured (with its year in the panel) except the rules' plates
    /// (Jev) and the drawing's own choices, which the panel lists under its sources and method.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillRegimeLayer : GraphLayer
    {
        public const string View = "regimes";
        public override int Order => 65;
        public override IEnumerable<string> RequiredTexts => new[] { Regimes.Path };
        enum Part { Bedrock, Strata, Summits, Strands, Taxes, Votes, Trade, Cloud, Count }
        /// <summary>Each part's emphasis key, by <see cref="Part"/>: how bright it stands in every view and state is the
        /// emphasis table's (EmphasisTable: full in this view, absent elsewhere; the trade lanes step aside while the tour
        /// runs).</summary>
        static readonly int[] Keys = EconomyEmphasis.Keys("regime", "bedrock", "strata", "summits", "strands", "taxes", "votes", "trade", "cloud");
        static readonly Color Gold = EconomyStyle.Capital, Steel = EconomyStyle.Government, White = new Color(1, .97f, .92f),
            Ice = new Color(.45f, .80f, 1), Grey = new Color(.80f, .78f, .74f);
        /// <summary>The bedrock's strata by <see cref="Regimes.Part"/>: stone tinted toward where each part comes from.</summary>
        static readonly Color[] PartColor =
        {
            new Color(.46f, .60f, .80f), new Color(.80f, .66f, .38f), new Color(.52f, .70f, .84f), new Color(.80f, .50f, .60f),
            new Color(.62f, .58f, .50f), new Color(.86f, .56f, .20f), new Color(.60f, .70f, .84f), new Color(.46f, .48f, .52f)
        };
        /// <summary>Bedrock depth per share of GDP (world units): the federal block's scale (20% of GDP is 14 units deep).</summary>
        public const float DepthPerShare = 70;
        /// <summary>How far back along the wake the regime's bedrock reaches (its numbers are one year's).</summary>
        const float Run = 22;
        /// <summary>Seconds each regime stays on screen when none is pinned. The tour's stop pins each regime with its cues
        /// as the card names it, the Soviet Union last; a tour stop without cues falls back to shorter steps that stop on
        /// the last regime.</summary>
        const float CycleSeconds = 9, TourCycleSeconds = 5;
        /// <summary>The firm names' scale (about 15 px from the view's 300 units).</summary>
        const float FirmLabelScale = 1.35f;
        /// <summary>The summits the tour speaks of, which carry their firm's name.</summary>
        static readonly string[] Named = { "banking", "oil_gas", "utilities", "media_telecom", "internet", "trade" };
        /// <summary>Where the title, the gauge and the votes stand (land-local x): toward the hills' side, which the view
        /// frames on the left, clear of the panel on the right.</summary>
        const float LabelX = 150;
        /// <summary>Where the bedrock's names and caption stand (land-local x): a little toward the valley from the middle of
        /// its face, so the tour's card, docked at the left bottom over the face's left quarter, leaves the start of every
        /// line in view.</summary>
        const float BedrockLabelX = 104;

        /// <summary>The regime pinned by the panel or a tour cue (index into <see cref="Regimes.All"/>; -1: step through them).</summary>
        public static int Pinned = -1;
        /// <summary>The regime on screen (index), its readout for the panel (three plain lines, then what is measured and
        /// judged), and its sources and method (the drawing's choices, files, model versions, links), which the panel
        /// keeps folded.</summary>
        public static int Shown { get; private set; } = -1;
        public static string ReadoutText { get; private set; } = "";
        public static string DrawingText { get; private set; } = "";
        /// <summary>The key of the view, with what the regime on screen leaves unranked (HillPresets).</summary>
        public static HillPresets.ViewKey Key { get; private set; }

        readonly CutPiece[] pieces = new CutPiece[(int)Part.Count];
        readonly Cut cut = new Cut();
        readonly Bands bands = new Bands();
        readonly HillStateTips tips = new HillStateTips();
        readonly List<HillLabel> tip = new List<HillLabel>(1);
        Renderer leaders;
        CutPiece gauge;
        readonly List<TextMeshPro> labels = new List<TextMeshPro>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        string json;
        LandSnapshot snapshot; HillLandscape land; Regimes regimes; GameObject content;
        readonly WorldLabelPlates plates = new WorldLabelPlates("Regime plate", .9f, 3250, 3252);
        /// <summary>The trade gauge's name, which steps aside with its lanes while the tour's card covers the far border.</summary>
        TextMeshPro tradeLabel;
        /// <summary>Upright the picture is a third as wide: its world names would be some 10 px high, so it says fewer
        /// things, as screen labels of a fixed size, with the gauge and the rings one over the other above the hill and the
        /// border's lanes left out.</summary>
        bool upright, worded;
        readonly List<HillLabel> words = new List<HillLabel>();
        readonly object wordNames = new object();
        /// <summary>The names written on the bedrock's face, which lie in it instead of turning to the camera, and whether they
        /// are read from its front (the future's side, where the view stands) or from behind, the camera gone round.</summary>
        readonly List<TextMeshPro> inFace = new List<TextMeshPro>();
        bool faceFront = true;
        int built = -2;
        bool checkedOnce, wasOn;
        float enteredAt;

        public override void Prepare(GraphContext ctx) { json = ctx.Text(Regimes.Path); }
        public override void Upload(GraphContext ctx)
        {
            EconomyStage.Land().Place(transform);
            // the smoke test captures every regime (pinned in turn, then back to stepping through them), and the tour's
            // cues pin each by its id as the card names it
            ViewVariants.Register(View, () => Regimes.Get()?.All.Length ?? 0, k => Pinned = k, k => Regimes.Get()?.All[k].Id ?? k.ToString());
            EconomyEmphasis.Multiplier("regime.trade", "the tour's card", () => EmphasisTable.RegimeTourCard(GraphRoot.Instance != null && GraphRoot.Instance.TourActive));
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (HillLandscapeLayer.Current == null || LandService.Current == null) return;
            if (HillLandscapeLayer.Current.Source != LandService.Current) return;
            bool on = LandView.PresetId == View;
            if (!on)
            {
                if (wasOn) { wasOn = false; tips.Leave(); HillLabels.Clear(tips); }
                if (content) content.SetActive(false);
                if (worded) { HillLabels.Clear(wordNames); worded = false; }
                return;
            }
            // stepping through starts at the baseline each time the view opens, in the order the tour's card names the states
            if (!wasOn) { wasOn = true; enteredAt = GraphTime.Now; }
            if (regimes == null)
            {
                Regimes.Provide(LandService.Model.Data, json); regimes = Regimes.Get();
                if (regimes == null) return;
                if (!checkedOnce)
                {
                    checkedOnce = true;
                    foreach (string problem in regimes.Problems(LandService.Model.Data)) Debug.LogError("[Why] Regimes check failed: " + problem);
                }
            }
            int n = regimes.All.Length; if (n == 0) return;
            // on the graph's clock (GraphTime): real time, and in a capture the recording's own, so the tour's steps land on the same frames
            // (a capture's clock can run ahead of real time, so GraphTime.Now may step back when it ends: start the cycle again
            // rather than step to a negative state)
            float stepped = GraphTime.Now - enteredAt; if (stepped < 0) { enteredAt = GraphTime.Now; stepped = 0; } bool tour = GraphRoot.Instance != null && GraphRoot.Instance.TourActive;
            int shown = Pinned >= 0 && Pinned < n ? Pinned : tour ? Mathf.Min(n - 1, (int)(stepped / TourCycleSeconds)) : (int)(stepped / CycleSeconds) % n;
            if (snapshot != LandService.Current || land != HillLandscapeLayer.Current || shown != built || upright != ScreenLayout.IsPortrait)
            {
                if (!HillRebuilds.Take()) return;
                Build(shown);
            }
            if (content == null) return;
            content.SetActive(true);
            if (!worded && words.Count > 0) { HillLabels.Set(wordNames, words); worded = true; }
            // the tour docks its card at the left bottom, over the far border where the trade lanes run: seen through the
            // card their words read as the card's own (the panel gives the same share), so they step aside (their
            // multiplier, EmphasisTable.RegimeTourCard)
            for (int i = 0; i < pieces.Length; i++) pieces[i]?.Follow(Keys[i]);
            gauge?.Follow(Keys[(int)Part.Summits]);
            if (leaders) EconomyEmphasis.Apply(leaders, Keys[(int)Part.Summits]);
            if (tradeLabel) tradeLabel.gameObject.SetActive(!tour);
            if (tips.Look(rig.Cam, transform)) { tip.Clear(); var l = tips.Label(); if (l != null) tip.Add(l); HillLabels.Set(tips, tip); }
            foreach (var t in labels) t.transform.rotation = rig.Cam.transform.rotation;
            // the names written on the bedrock's face lie in it (Bedrock), read from the side of it the camera stands on
            bool front = content.transform.InverseTransformPoint(rig.Cam.transform.position).z >= land.CrestZ;
            if (front != faceFront) { faceFront = front; foreach (var t in inFace) t.transform.localRotation = Facing(front); }
        }

        // ------------------------------------------------------------------ build

        void Build(int index)
        {
            Clear();
            snapshot = LandService.Current; land = HillLandscapeLayer.Current; built = index; Shown = index;
            upright = ScreenLayout.IsPortrait;
            var data = LandService.Model.Data; var r = regimes.All[index]; var us = regimes.Baseline;
            content = new GameObject("Regime: " + r.Name); content.transform.SetParent(transform, false);
            double gdp = snapshot.Land.Gdp;
            float g = r.Spending.Has ? (float)r.Spending.Value : 0, rev = r.Revenue.Has ? (float)r.Revenue.Value : 0;
            float x0 = land.XMin, x1 = land.XMax, top = HillLandscape.Bedrock, cz = land.CrestZ;

            // The household rivers are not drawn here: split by spending over GDP they repeated the bedrock's depth and
            // claimed every purchase passes through the state.
            var mid = Bedrock(r, us, g, rev, gdp, x0, x1, top, cz);
            var steel = Summits(r, data);
            Gauge(r);
            Rules(r);
            Taxes(r, rev, gdp, steel, mid);
            Votes(r);
            if (!upright) Trade(r);
            Cloud(r);

            // the title above the crest: a thought experiment, not the country (its own economy is in the caption)
            string title = r.Baseline ? "<b>THE US ECONOMY ON ITS OWN STATE</b>" : "<b>WHAT IF: THE US ECONOMY ON " + Possessive(r).ToUpperInvariant() + " STATE</b>";
            Label(title, new Vector3(LabelX, land.CloudY + 30, cz + 4), 2.1f, White);
            // upright everything written in the land gives way to the screen's labels (the header gives the title)
            if (upright) { foreach (var t in labels) t.gameObject.SetActive(false); foreach (var t in inFace) t.gameObject.SetActive(false); }
            ReadoutText = Readout(r, us, data, gdp);
            DrawingText = Drawing(r);
            Key = new HillPresets.ViewKey(new (string, Color)[] { ("Owned by the state", Steel), ("Privately owned", Gold), ("Votes", White) },
                "The US hills on another country's government, as a what-if; the block is as deep as all its levels of government spend." +
                (unrankedShown > 0 ? " Grey stones: " + unrankedShown + " summits no firm is ranked for." : "") + " Plates: rules, ≈ judged by Jev, an AI." +
                (r.Mix != null ? " Roads into the block: what the state lives on." : ""));
            Debug.Log("[Why] Regime " + r.Name + " (" + r.Era + "): spending " + Pct(r.Spending) + ", revenue " + Pct(r.Revenue) + ", " +
                      CountSteel(r, data) + " of " + Production(data) + " summits the state's, " + unrankedShown + " not ranked, regulation and capture " + (r.Judged != null ? "judged" : "not judged") + ".");
        }

        static string Possessive(Regimes.Regime r) => r.Id == "su" ? "the Soviet" : r.Name.EndsWith("s") ? r.Name + "'" : r.Name + "'s";

        /// <summary>Cuts what the builder holds into a part's piece, drawn with the ground: before every name, and hiding
        /// what lies behind it.</summary>
        void Piece(Part part)
        {
            var piece = new CutPiece(content.transform, "Regime " + part, null, Cut.Ground());
            owned.Add(piece.Mesh);
            cut.Into(piece.Mesh, 2000);
            pieces[(int)part] = piece;
            cut.Clear();
        }

        /// <summary>A flat rectangle of the x-y plane.</summary>
        void Face(float a, float b, float low, float high, float z, Color color, float rim = .5f)
        {
            if (high - low < .01f) return;
            color.a = 1;
            cut.Quad(new Vector3(a, low, z), new Vector3(b, low, z), new Vector3(b, high, z), new Vector3(a, high, z), color, rim);
        }

        /// <summary>The regime's bedrock under the crest: a solid block as deep as its spending, in slabs of its revenue
        /// mix, the revenue and spending bars and the borrowed gap between them, the US depth for comparison. Returns the
        /// middle of each part's slab (NaN: not drawn), where its road ends.</summary>
        float[] Bedrock(Regimes.Regime r, Regimes.Regime us, float g, float rev, double gdp, float x0, float x1, float top, float cz)
        {
            float zb = cz - Run, depth = Mathf.Max(g, rev) * DepthPerShare, bottom = top - depth;
            var mid = new float[Regimes.Parts];
            for (int k = 0; k < mid.Length; k++) mid[k] = float.NaN;

            // a slab's front in blocks of two tones, and its two ends running back along the wake
            void Slab(float high, float low, Color color)
            {
                const int Blocks = 6;
                for (int i = 0; i < Blocks; i++)
                    Face(Mathf.Lerp(x0, x1, i / (float)Blocks), Mathf.Lerp(x0, x1, (i + 1f) / Blocks), low, high, cz, color * (i % 2 == 0 ? 1 : .9f));
                foreach (float x in new[] { x0, x1 })
                {
                    Color side = color * .6f; side.a = 1;
                    cut.Quad(new Vector3(x, low, cz), new Vector3(x, low, zb), new Vector3(x, high, zb), new Vector3(x, high, cz), side, .5f);
                }
            }
            // A name written on the face lies in it (Facing) instead of turning to the camera: the face is seen in
            // perspective, its bars sloping some 4 px in 100, and a level name ran out of its slab at its ends.
            void FaceName(string text, float at, Color color)
            {
                var t = Label(text, new Vector3(BedrockLabelX, at, cz + 1), 1.5f, color);
                labels.Remove(t); inFace.Add(t); t.transform.localRotation = Facing(faceFront);
                if (upright) { int cut = text.IndexOf(" · ", StringComparison.Ordinal); Say(cut < 0 ? text : text.Substring(0, cut), new Vector3(BedrockLabelX, at, cz + 1), color, 700); }
            }

            cut.Clear(); cut.Fill = .24f;
            float y = top; int thickest = -1;
            if (r.Mix != null)
            {
                for (int k = 0; k < Regimes.Parts; k++) if (thickest < 0 || r.Mix[k] > r.Mix[thickest]) thickest = k;
                for (int k = 0; k < Regimes.Parts; k++)
                {
                    float d = (float)r.Mix[k] * rev * DepthPerShare; if (d <= .01f) continue;
                    Slab(y, y - d, PartColor[k] * .6f);
                    // the line between two slabs, a narrow step of the lighter stone
                    Face(x0, x1, y - d, y - d + Mathf.Min(.35f, d * .2f), cz + .2f, PartColor[k] * .85f, 1);
                    mid[k] = y - d * .5f;
                    string words = PartName(k) + "</b>  " + LandFacts.Percent(r.Mix[k] * rev, 1) + " of GDP · " + LandFacts.Percent(r.Mix[k]) + " of revenue";
                    tips.Add(new Vector3(x0, y - d, cz), new Vector3(x1, y, cz), "<b>" + char.ToUpperInvariant(words[0]) + words.Substring(1) +
                        (k == (int)Regimes.Part.Resources && r.Mix[k] >= .4 ? "\nthe state lives on the ground more than on its people" : ""));
                    // the largest slab names itself; the pointer and the panel name the others
                    if (k == thickest && d >= 3.6f) FaceName("<b>" + words.ToUpperInvariant().Replace("</B>", "</b>").Replace(" OF GDP", " of GDP").Replace(" OF REVENUE", " of revenue"), mid[k], White);
                    y -= d;
                }
            }
            else
            {
                Slab(top, top - rev * DepthPerShare, PartColor[(int)Regimes.Part.Other] * .5f);
                FaceName("revenue " + LandFacts.Percent(rev, 1) + " of GDP (its sources not found)", top - rev * DepthPerShare * .5f, White);
                y = top - rev * DepthPerShare;
            }
            // the revenue bar, and what lies beneath it: borrowed (spending above revenue) or a surplus
            float yr = top - rev * DepthPerShare, yg = top - g * DepthPerShare;
            if (g > rev + .001f)
            {
                Slab(yr, yg, new Color(.07f, .075f, .11f));
                if (yr - yg >= 3.6f) FaceName("<b>BORROWED</b>  " + LandFacts.Percent(g - rev, 1) + " of GDP", (yr + yg) * .5f, Grey);
                tips.Add(new Vector3(x0, yg, cz), new Vector3(x1, yr, cz), "<b>Borrowed</b>  " + LandFacts.Percent(g - rev, 1) + " of GDP: spending above revenue");
            }
            else if (rev > g + .001f && yg - yr >= 3.6f)
                FaceName("<b>SURPLUS</b>  " + LandFacts.Percent(rev - g, 1) + " of GDP", (yr + yg) * .5f, White);
            Piece(Part.Bedrock);

            Face(x0, x1, yr - .4f, yr + .4f, cz + .4f, White, 1);
            Face(x0, x1, yg - .5f, yg + .5f, cz + .4f, Steel, 1);
            tips.Add(new Vector3(x0, yr - 1, cz), new Vector3(x1, yr + 1, cz), "<b>Revenue</b>  " + LandFacts.Percent(rev, 1) + " of " + r.Spending.Of);
            tips.Add(new Vector3(x0, yg - 1, cz), new Vector3(x1, yg + 1, cz), "<b>Spending</b>  " + LandFacts.Percent(g, 1) + " of " + r.Spending.Of);
            // the US for comparison: white dashes across the face
            if (!r.Baseline && us != null && us.Spending.Has)
            {
                float yu = top - (float)us.Spending.Value * DepthPerShare;
                for (float x = x0 + 1; x < x1 - 3; x += 7) Face(x, x + 4, yu - .4f, yu + .4f, cz + .6f, Grey, 1);
                tips.Add(new Vector3(x0, yu - 1, cz), new Vector3(x1, yu + 1, cz), "<b>The United States</b>  " + LandFacts.Percent(us.Spending.Value, 1) + " of GDP");
                bottom = Mathf.Min(bottom, yu);
            }
            Piece(Part.Strata);
            // The US's own bedrock is general government; the block of the other views is federal outlays alone (the
            // foundation view's crest year): the pointer on the block's first slabs says so.
            string block = "All levels of government: " + LandFacts.Percent(g, 1) + " of GDP";
            if (r.Baseline && HillFoundationLayer.History != null)
            {
                var federal = default(Why.Humans.GovernmentHistory.UsYear);
                foreach (var row in HillFoundationLayer.History.us) if (row.year <= land.Year && (federal == null || row.year > federal.year)) federal = row;
                if (federal != null && federal.Outlays > 0)
                    block += "\nfederal outlays alone, the block of the other views: " + LandFacts.Percent(federal.Outlays, 1) + " (" + federal.year + ")";
            }
            tips.Add(new Vector3(x0, top - depth, zb), new Vector3(x1, top, cz), block);

            // the depth in words beneath the bedrock: every level of government, and for another state a counterfactual in
            // dollars set beside the country's own economy; the bars' key takes a line of its own
            string economy = "$" + (gdp / 1000).ToString("0.0", LandFacts.Ci) + "T";
            // moved to an earlier year, the share is still of its own year: what it comes to there is an estimate, and says so
            bool earlier = r.Spending.Has && land.Year < r.Spending.Year;
            string comes = (earlier ? "≈ " : "") + LandFacts.Money(g * gdp, 1), atShare = earlier ? " at the share of " + r.Spending.Year : "";
            string caption = r.Baseline
                ? "<b>ALL LEVELS OF US GOVERNMENT SPEND " + LandFacts.Percent(g, 1) + " OF " + r.Spending.Of + "</b> and take in " + LandFacts.Percent(rev, 1) +
                  "\n<size=80%>federal, state and local: " + comes + " of " + economy + atShare + "\nwhite bar: revenue · steel bar: spending</size>"
                : "<b>IF THE US SPENT LIKE " + Called(r).ToUpperInvariant() + ": " + LandFacts.Percent(g, 1) + " OF " + r.Spending.Of + ", " + comes + "</b>" +
                  "\n<size=80%>of the US's " + economy + atShare + " · " + OwnEconomy(r) + "\nwhite bar: revenue · steel bar: spending · dashes: the US, " +
                  (us != null && us.Spending.Has ? LandFacts.Percent(us.Spending.Value, 1) : "not found") + "</size>";
            Label(caption, new Vector3(BedrockLabelX, bottom - 8, cz + .8f), 1.5f, Color.Lerp(Steel, White, .5f));
            if (upright)
                Say(r.Baseline
                        ? "<b>ALL LEVELS OF US GOVERNMENT\nSPEND " + LandFacts.Percent(g, 1) + " OF GDP</b>, take in " + LandFacts.Percent(rev, 1) + "\nwhite bar: revenue · steel: spending"
                        : "<b>IF THE US SPENT LIKE " + Called(r).ToUpperInvariant() + ":\n" + LandFacts.Percent(g, 1) + " OF GDP, " + comes + "</b>" + atShare + "\ndashes: the US, " +
                          (us != null && us.Spending.Has ? LandFacts.Percent(us.Spending.Value, 1) : "not found"),
                    new Vector3(BedrockLabelX, bottom - 4, cz + .8f), Color.Lerp(Steel, White, .5f), 850, 14, -45);
            return mid;
        }

        /// <summary>A crown on a summit, facing the crest's front: its band and four points, steel for the state's share and
        /// gold for the rest.</summary>
        void Crown(Vector3 c, float radius, float share)
        {
            float w = radius * 1.15f, band = Mathf.Max(.9f, radius * .55f), point = Mathf.Max(1.1f, radius * .85f), low = c.y - band;
            // from the future +x runs to the left: the state's share is read from the left, as the gauge's
            float split = c.x + w - 2 * w * share;
            void Band(float a, float b, Color color)
            {
                if (b - a < .05f) return;
                cut.Plate(new Vector3(a, low, c.z), new Vector3(a, c.y, c.z), new Vector3(b, c.y, c.z), new Vector3(b, low, c.z), -.5f, color, .9f);
            }
            Band(c.x - w, split, Gold * .85f);
            Band(split, c.x + w, Steel * .9f);
            const int Points = 4;
            for (int i = 0; i < Points; i++)
            {
                float a = c.x - w + 2 * w * i / Points, b = c.x - w + 2 * w * (i + 1) / Points, at = (a + b) * .5f;
                Color color = at > split ? Steel : Gold * .95f; color.a = 1;
                float high = i == 0 || i == Points - 1 ? point : point * .75f, tip = i == 0 ? a : i == Points - 1 ? b : at;
                cut.Tri(new Vector3(a, c.y, c.z), new Vector3(b, c.y, c.z), new Vector3(tip, c.y + high, c.z), color, new Vector3(1, 1, 0));
            }
        }

        /// <summary>Summits drawn not ranked in the regime on screen (the view's key counts them).</summary>
        int unrankedShown;

        /// <summary>Each hill's summit crowned steel (the state's share of the leading firm ranked there) and gold; a summit
        /// nothing decides (no ranked firm, no law) has only a small grey stone, never a guessed "private". The names of the
        /// summits the tour speaks of stand above their crowns on leaders and on plates, raised until they clear each other
        /// and the crowns under their letters. Returns each industry's steel share.</summary>
        double[] Summits(Regimes.Regime r, Data.EconomyData data)
        {
            var lines = new LineMeshBuilder();
            int n = land.Hills.Length; var steel = new double[n];
            var names = new List<(TextMeshPro text, Vector3 ring, float top, float width)>();
            var drawn = new List<(Vector3 center, float radius)>();
            var crowned = new List<(string words, Vector3 ring, float radius, Color color)>();
            unrankedShown = 0;
            cut.Clear(); cut.Fill = .42f;
            for (int j = 0; j < n; j++)
            {
                var hill = land.Hills[j]; if (hill.Tier == 0) continue;
                double s = steel[j] = r.StateShare(j);
                double owners = Math.Max(0, snapshot.Land.Sectors[j].Owners);
                float radius = 1.5f + Mathf.Sqrt((float)owners) * .16f;
                Vector3 h = land.Halo(j); drawn.Add((h, radius * 1.15f));
                var firm = r.SummitFirm(j);
                string industry = data.Industries[j].Name;
                // the US firms named are today's: in an earlier year its crowns go unnamed
                bool named = Array.IndexOf(Named, data.Industries[j].Id) >= 0 && !(r.Baseline && land.Year < LandStyle.TowersFromYear);
                Vector3 a = h - new Vector3(radius * 1.2f, radius * .7f, 0), b = h + new Vector3(radius * 1.2f, radius, 0);
                if (!r.Decided(j))
                {
                    // steel where the largest firm the research names here is the state's, though none was ranked
                    var mark = r.UnrankedMark(j); unrankedShown++;
                    Color grey = (mark != null && mark.Controlled ? Steel : Grey) * .5f; grey.a = 1;
                    cut.Stone(h - Vector3.up * .3f, Mathf.Max(.9f, radius * .5f), grey);
                    string words = mark == null ? "no firm ranked here" : Short(mark.Firm) + " · " + (mark.Controlled ? "state" : "private") + ", not ranked";
                    tips.Add(a, b, "<b>" + industry + "</b>\n" + words);
                    if (mark != null && named)
                        names.Add(Name("<b>" + Short(mark.Firm) + "</b> · " + (mark.Controlled ? "state" : "private") + ", not ranked", h, radius, Color.Lerp(Steel, White, .45f)));
                    continue;
                }
                Crown(h, radius, (float)s);
                tips.Add(a, b, "<b>" + industry + "</b>\n" + (firm == null ? "the state's, by law" : r.Baseline && land.Year < LandStyle.TowersFromYear ? Owner(firm) : Short(firm.Name) + " · " + Owner(firm)));
                if (firm != null && named)
                {
                    names.Add(Name("<b>" + Short(firm.Name) + "</b> · " + Owner(firm), h, radius, s >= .5 ? Color.Lerp(Steel, White, .45f) : Color.Lerp(Gold, White, .45f)));
                    crowned.Add(("<b>" + Short(firm.Name) + "</b> · " + Owner(firm), h, radius, s >= .5 ? Color.Lerp(Steel, White, .45f) : Color.Lerp(Gold, White, .45f)));
                }
            }
            Piece(Part.Summits);
            // before the rules' plates on the hills' feet, which would cover a name
            Stack(names, drawn, lines, land.CrestZ + 6);
            Mesh mesh = lines.ToMesh("Regime leaders"); owned.Add(mesh);
            Material m = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1, 3251, false, 0, 0)); owned.Add(m);
            leaders = AddMesh("Regime leaders", mesh, m); leaders.transform.SetParent(content.transform, false);
            if (upright)
            {
                // the three largest crowns name their firms; the pointer names the others
                leaders.gameObject.SetActive(false);
                crowned.Sort((a, b) => b.radius.CompareTo(a.radius));
                for (int k = 0; k < crowned.Count && k < 3; k++)
                    Say(crowned[k].words, crowned[k].ring + Vector3.up * crowned[k].radius, crowned[k].color, 600 - k, 14, 26);
            }
            return steel;
        }

        /// <summary>A firm's name for a summit, measured (world width) so <see cref="Stack"/> can keep names apart. It stands on
        /// a plate: the names sit on gold, the wave's ridges running back from the clusters (HillWaveLayer), where gold
        /// letters, and the grey of a state's, keep little contrast.</summary>
        (TextMeshPro text, Vector3 ring, float top, float width) Name(string text, Vector3 ring, float radius, Color color)
        {
            var t = Plate(Label(text, ring + Vector3.up * (radius + 2.4f), FirmLabelScale, color));
            return (t, ring, ring.y + radius, t.GetPreferredValues(text).x * FirmLabelScale);
        }

        /// <summary>Stands each name above its ring, the lowest rings first, raised a line at a time until it clears every
        /// name placed before it, with a leader down to its ring (the view
        /// looks along z, so x and y are the screen's). It starts clear of every ring under its letters where it first
        /// stands, not only its own (<paramref name="rings"/>: every summit's): a cluster's rings stand side by side at
        /// about one height, and a name started at its own ring's top stood on the higher ones beside it, gold letters on
        /// gold arcs. Only those: a ring that meets only its plate's margin, or one the clearing raises it into further up,
        /// is drawn over the plate and moves nothing (clearing those too threw names over the summits beside them).</summary>
        static void Stack(List<(TextMeshPro text, Vector3 ring, float top, float width)> names, List<(Vector3 center, float radius)> rings,
            LineMeshBuilder leaders, float front)
        {
            // a line: the font's line height (1.15 em of 2.4 units, 2.76) and a little air; at 2.7 stacked names touched. A
            // name stands that far above a ring's top: its plate's half height (1.67), the ring's line and a little air
            const float Line = 3.2f * FirmLabelScale, Gap = 1.5f, Above = 2.2f;
            names.Sort((a, b) => a.top.CompareTo(b.top));
            var placed = new List<(float x0, float x1, float y, float foot)>();
            foreach (var (text, ring, top, width) in names)
            {
                float start = top + Above, y = start, half = width * .5f + Gap;
                foreach (var (center, radius) in rings)
                {
                    // the ring's highest and lowest points under the name's letters, against the name where it first stands
                    float dx = Mathf.Max(0, Mathf.Abs(center.x - ring.x) - width * .5f);
                    if (dx >= radius) continue;
                    float arc = Mathf.Sqrt(radius * radius - dx * dx);
                    if (center.y + arc > start - Above && center.y - arc < start + Above) y = Mathf.Max(y, center.y + arc + Above);
                }
                // a name raised to p.y + Line can land a rounding error short of a full line above p, so the test leaves
                // that much slack: without it the same name was raised to the same height forever (the regimes view hung)
                float foot = float.MaxValue;
                for (bool moved = true; moved;)
                {
                    moved = false;
                    foreach (var p in placed)
                        if (ring.x + half > p.x0 && ring.x - half < p.x1 && Mathf.Abs(y - p.y) < Line * .999f) { y = p.y + Line; foot = Mathf.Min(foot, p.foot); moved = true; }
                }
                foot = Mathf.Min(foot, y);
                placed.Add((ring.x - half, ring.x + half, y, foot));
                text.transform.localPosition = new Vector3(ring.x, y, front);
                leaders.AddSegment(new Vector3(ring.x, top + .3f, ring.z), new Vector3(ring.x, Mathf.Max(top + .3f, foot - Line * .45f), front), WithAlpha(text.color, .55f), 1.2f, 0, EconomyEmphasis.Id(Keys[(int)Part.Summits]), 1);
            }
        }

        /// <summary>A steel bar of the state's share of the value of the country's listed firms (OECD; the USSR's: all of
        /// it, by law), above the summits on the hills' side: what crowns of one firm each cannot say about the whole market.</summary>
        void Gauge(Regimes.Regime r)
        {
            var m = r.StateFirms;
            // from the future +x runs to the left: the bar fills from its left end (x0) toward x1; upright that end stands
            // right of the heading, whose shade lay over a small share
            float x0 = upright ? BedrockLabelX + 16 : LabelX + 88, x1 = upright ? BedrockLabelX - 124 : LabelX + 18, y = land.CloudY + (upright ? 36 : 6), z = land.CrestZ + 4;
            float share = m.Has ? Mathf.Clamp01((float)m.Value) : 0, filled = Mathf.Lerp(x0, x1, share);
            cut.Clear(); cut.Fill = .3f;
            Face(filled, x1, y - 1, y + 1, z, Grey * .22f);
            if (share > 0) Face(x0, filled, y - 1.2f, y + 1.2f, z, Steel, 1);
            gauge = new CutPiece(content.transform, "Regime gauge", null, Cut.Ground());
            owned.Add(gauge.Mesh); cut.Into(gauge.Mesh, 2000); cut.Clear();
            string head = !m.Has ? "<b>THE STATE'S SHARE OF ITS LISTED FIRMS</b>: not found"
                : m.Basis == "by law" ? "<b>EVERY SUMMIT THE STATE'S</b> · " + (r.DefaultNote ?? "state property by law")
                : "<b>THE STATE HOLDS " + LandFacts.Percent(m.Value) + " OF THE VALUE OF " + (r.Baseline ? "US" : Possessive(r).ToUpperInvariant()) + " LISTED FIRMS</b> (" + m.Year + ")";
            tips.Add(new Vector3(x1, y - 2, z), new Vector3(x0, y + 2, z), "The steel part of the bar: the state's share of the value of the country's listed firms");
            Label(head, new Vector3((x0 + x1) * .5f, y + 4f, z), 1.35f, Color.Lerp(Steel, White, .5f));
            // under the bar, from its left end: over it they met, in the tour, the screen's head
            if (upright) SayBeside(!m.Has ? "<b>THE STATE'S SHARE</b> of its\nlisted firms: not found" : m.Basis == "by law" ? "<b>EVERY SUMMIT\nTHE STATE'S</b> by law"
                : "<b>THE STATE HOLDS " + LandFacts.Percent(m.Value) + "</b>\nof the value of listed firms", new Vector3(x0, y - 1.2f, z), Color.Lerp(Steel, White, .5f), 800, -26);
        }

        /// <summary>At the foot of each hill on the cut face: a steel plate as high as the state's rules bind it, a gold one
        /// as high as the industry shapes them, as the regime's judgments say.</summary>
        void Rules(Regimes.Regime r)
        {
            cut.Clear(); cut.Fill = .3f;
            var data = LandService.Model.Data;
            for (int j = 0; j < land.Hills.Length; j++)
            {
                var hill = land.Hills[j]; if (hill.Tier == 0) continue;
                float reg = r.Regulation[j], cap = r.Capture[j];
                if (float.IsNaN(reg)) continue;
                float x = hill.Center.x, z = land.CrestZ + 1, foot = land.SliceStrata(land.Year, x);
                Face(x + .2f, x + 2.1f, foot, foot + .8f + 8 * reg, z, Steel * .62f);
                bool shapes = !float.IsNaN(cap) && cap > .05f;
                if (shapes) Face(x - 2.1f, x - .2f, foot, foot + .8f + 8 * cap, z, Gold * .62f);
                tips.Add(new Vector3(x - 2.1f, foot, z), new Vector3(x + 2.1f, foot + .8f + 8 * Mathf.Max(reg, shapes ? cap : 0), z),
                    "<b>" + data.Industries[j].Name + "</b>  ≈ judged by Jev\nrules bind it " + Mathf.RoundToInt(10 * reg) + " of 10" +
                    (float.IsNaN(cap) ? "" : " · it shapes them " + Mathf.RoundToInt(10 * cap) + " of 10"));
            }
            Piece(Part.Strands);
        }

        /// <summary>The middle of the people, where their taxes and votes set out.</summary>
        Vector3 Crowd()
        {
            Vector3 sum = Vector3.zero; int n = 0;
            for (int p = 0; p < land.People.Length; p++) if (!land.Cloud[p]) { sum += land.People[p]; n++; }
            return n > 0 ? sum / n : land.CloudCenter;
        }

        /// <summary>What the state lives on, falling into the bedrock from where it comes: one road for each part of the
        /// revenue mix, in its slab's colour, as wide as its dollars on this economy.</summary>
        void Taxes(Regimes.Regime r, float rev, double gdp, double[] steel, float[] mid)
        {
            if (r.Mix == null) return;
            var data = LandService.Model.Data; int n = land.Hills.Length;
            float z = land.CrestZ;
            bands.Clear();
            void Drop(Regimes.Part part, Vector3 from)
            {
                double dollars = r.Mix[(int)part] * rev * gdp;   // $B on this economy
                if (dollars < 1 || float.IsNaN(mid[(int)part])) return;
                from.z = z + 1.6f;   // in front of the hills, which would hide them
                var to = new Vector3(from.x, HillLandscape.Bedrock + .6f, z + 1.6f);
                Color color = PartColor[(int)part] * .8f; color.a = 1;
                bands.Add(Bands.Pair(0, (int)part + 1), 0, from, to, dollars, color);
                string words = PartName((int)part);
                tips.Add(to - new Vector3(2.5f, 0, 0), new Vector3(from.x + 2.5f, to.y + 12, from.z), "<b>" + char.ToUpperInvariant(words[0]) + words.Substring(1) +
                    "</b>  " + LandFacts.Money(dollars) + "\nfrom " + Regimes.PartFrom[(int)part]);
            }
            int goods = -1, owned0 = -1, state = -1;
            for (int j = 0; j < n; j++)
            {
                if (land.Hills[j].Tier == 0) continue;
                var sector = snapshot.Land.Sectors[j];
                double o = Math.Max(0, sector.Owners);
                if (goods < 0 || sector.ValueAdded > snapshot.Land.Sectors[goods].ValueAdded) goods = j;
                if (owned0 < 0 || o * (1 - steel[j]) > Math.Max(0, snapshot.Land.Sectors[owned0].Owners) * (1 - steel[owned0])) owned0 = j;
                if (steel[j] > 0 && (state < 0 || o * steel[j] > Math.Max(0, snapshot.Land.Sectors[state].Owners) * steel[state])) state = j;
            }
            Vector3 crowd = Crowd();
            Drop(Regimes.Part.Personal, crowd + new Vector3(34, 0, 0));
            Drop(Regimes.Part.Social, crowd + new Vector3(16, 0, 0));
            if (goods >= 0) Drop(Regimes.Part.Goods, land.Market(goods));
            if (owned0 >= 0) Drop(Regimes.Part.Corporate, land.Halo(owned0));
            if (state >= 0) Drop(Regimes.Part.Enterprises, land.Halo(state) + new Vector3(8, 0, 0));
            var estate = data.IndustryById("real_estate");
            if (estate != null) Drop(Regimes.Part.Property, land.Market(estate.Index) + new Vector3(-9, 0, 0));
            var oil = data.IndustryById("oil_gas");
            if (oil != null)
            {
                var hill = land.Hills[oil.Index];
                Drop(Regimes.Part.Resources, new Vector3(hill.Center.x, land.Ground(hill.Center.x, z - 2) - 1, z - 2));
            }
            cut.Clear();
            var look = Bands.Look.Usual; look.Most = 8; look.Widest = 4; look.Narrowest = 1.2f; look.Rise = .2f; look.Arch = 0; look.Light = .5f;
            bands.Fill(cut, null, look);
            Piece(Part.Taxes);
        }

        /// <summary>Votes: one white road from the people down into the state, as wide and as bright as the electoral
        /// democracy index.</summary>
        void Votes(Regimes.Regime r)
        {
            if (!r.Democracy.Has) return;
            float v = (float)r.Democracy.Value;
            // down the right of the cut face, clear of the names of the summits
            float x = 60, z = land.CrestZ + 1.6f;
            Vector3 from = new Vector3(x + 3, land.SliceStrata(land.Year, x) + 6, z), to = new Vector3(x, HillLandscape.Bedrock + .5f, z);
            bands.Clear();
            Color color = White * (.3f + .6f * v); color.a = 1;
            bands.Add(Bands.Pair(0, 1), 0, from, to, 1, color);
            cut.Clear();
            var look = Bands.Look.Usual; look.Widest = .8f + 4 * v; look.Narrowest = .8f; look.Rise = .5f; look.Arch = .08f; look.Light = .7f;
            bands.Fill(cut, null, look);
            Piece(Part.Votes);
            string prev = double.IsNaN(r.Democracy.Previous) ? "" : " (" + r.Democracy.Previous.ToString("0.00", LandFacts.Ci) + " in " + r.Democracy.PreviousYear + ")";
            string words = "<b>VOTES</b> · democracy " + r.Democracy.Value.ToString("0.00", LandFacts.Ci) + " of 1";
            Plate(Label(words, new Vector3(x - 13, HillLandscape.Bedrock + 9, z + 5), 1.35f, White));
            if (upright) Say(words, new Vector3(x - 13, HillLandscape.Bedrock + 6, z + 5), White, 750, 14);
            tips.Add(from - new Vector3(5, 3, 0), from + new Vector3(5, 3, 0), words + " in " + r.Democracy.Year + prev +
                "\nthe people's say in the state, as strong as their choice reaches it (V-Dem)");
        }

        /// <summary>Trade across the far border: a road out above (gold) and one in below (ice), each as wide as half of
        /// exports plus imports over GDP. Its name stands over them and steps aside with them during the tour.</summary>
        void Trade(Regimes.Regime r)
        {
            float x = land.XMax + 6, z = land.CrestZ - 4, h = HillLandscape.Bedrock + 10;
            cut.Clear(); cut.Fill = .3f;
            Face(x - .5f, x + .5f, HillLandscape.Bedrock, h + 22, z - .5f, Steel * .5f, 1);
            if (r.Trade.Has)
            {
                float t = (float)r.Trade.Value;
                var look = Bands.Look.Usual; look.Widest = .8f + 5 * t; look.Narrowest = .8f; look.Rise = .2f; look.Arch = .1f;
                for (int dir = 0; dir < 2; dir++)
                {
                    float y = h + (dir == 0 ? 15 : 5);
                    Color color = (dir == 0 ? Gold : Ice) * .9f; color.a = 1;
                    bands.Clear();
                    bands.Add(Bands.Pair(0, 1), 0, new Vector3(dir == 0 ? x - 18 : x + 18, y, z), new Vector3(dir == 0 ? x + 18 : x - 18, y, z), 1, color);
                    bands.Fill(cut, null, look);
                }
                tradeLabel = Plate(Label("<b>TRADE</b> · " + LandFacts.Percent(t) + " of GDP", new Vector3(x, h + 27, z + 10), 1.35f, Color.Lerp(Steel, White, .5f)));
                tips.Add(new Vector3(x - 18, h, z), new Vector3(x + 18, h + 22, z), "<b>Trade</b>  exports + imports " + LandFacts.Percent(t) + " of GDP in " + r.Trade.Year +
                    "\nout above (gold), in below (ice), across the border");
            }
            else tradeLabel = Plate(Label("<b>TRADE</b> · no single defensible share (why: the panel)", new Vector3(x, h + 27, z + 10), 1.35f, Grey));
            Piece(Part.Trade);
        }

        /// <summary>The top 1%: a gold ring as large as their share of wealth, a white ring inside as large as their share
        /// of income (both: area proportional to the share).</summary>
        void Cloud(Regimes.Regime r)
        {
            Vector3 c = upright ? new Vector3(BedrockLabelX, land.CloudY + 2, land.CrestZ + 4) : land.CloudCenter + new Vector3(-40, 4, 26);
            const float Scale = 22;
            cut.Clear(); cut.Fill = .45f;
            void Annulus(float radius, float thick, Color color, int gap = 0)
            {
                const int Plates = 40;
                color.a = 1;
                for (int i = 0; i < Plates; i++)
                {
                    if (gap > 0 && i % gap != 0) continue;
                    float a = i * Mathf.PI * 2 / Plates, b = (i + 1) * Mathf.PI * 2 / Plates;
                    Vector3 p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0), q = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                    cut.Quad(c + p * (radius - thick), c + p * radius, c + q * radius, c + q * (radius - thick), color, .7f);
                }
            }
            float outer = Mathf.Sqrt(r.Top1Wealth.Has ? (float)r.Top1Wealth.Value : .3f) * Scale;
            if (r.Top1Wealth.Has) Annulus(outer, 1.8f, Gold);
            else Annulus(outer, 1, Grey * .5f, 2);
            if (r.Top1Income.Has) Annulus(Mathf.Sqrt((float)r.Top1Income.Value) * Scale, 1.1f, White);
            Piece(Part.Cloud);
            string wealth = r.Top1Wealth.Has ? LandFacts.Percent(r.Top1Wealth.Value) + " of wealth" : "wealth not measured";
            string income = r.Top1Income.Has ? LandFacts.Percent(r.Top1Income.Value) + " of income" : "income not measured";
            Label("<b>THE TOP 1%</b> · " + wealth + " · " + income, c + Vector3.up * (Scale * .62f + 5), 1.35f, Color.Lerp(Gold, White, .45f));
            if (upright) SayBeside("<b>THE TOP 1%</b>\n" + wealth + " · " + income, c - Vector3.right * outer, Color.Lerp(Gold, White, .45f), 780);
            tips.Add(c - new Vector3(outer, outer, 0), c + new Vector3(outer, outer, 0), "<b>The top 1%</b>\ngold ring: their share of wealth" +
                (r.Top1Wealth.Has ? " (" + r.Top1Wealth.Year + ")" : "") + " · white: of income" + (r.Top1Income.Has ? " (" + r.Top1Income.Year + ")" : "") + " (area)");
        }

        // ------------------------------------------------------------------ text

        static string PartName(int k) => k switch
        {
            0 => "personal income taxes", 1 => "taxes on profits", 2 => "social contributions", 3 => "taxes on goods & services",
            4 => "property taxes", 5 => "oil & resource revenue", 6 => "state enterprises' profits", _ => "other revenue"
        };

        /// <summary>A revenue part in plain words, for the panel's opening lines.</summary>
        static string Plain(int k) => k switch
        {
            0 => "taxes on people's income", 1 => "taxes on company profits", 2 => "social insurance contributions from pay", 3 => "taxes on what people buy",
            4 => "property taxes", 5 => "selling oil and other resources", 6 => "the profits of state-owned firms", _ => "fees, interest and other revenue"
        };

        static string Pct(Regimes.Measure m) => m.Has ? LandFacts.Percent(m.Value, 1) : "not found";

        /// <summary>Who owns a firm, in a word or two: the state (with its stake when known), a minority stake, or private.</summary>
        static string Owner(Regimes.Firm f) => f.Controlled ? "state" + (double.IsNaN(f.StateShare) ? "" : " " + LandFacts.Percent(f.StateShare))
            : !double.IsNaN(f.StateShare) && f.StateShare > 0 ? LandFacts.Percent(f.StateShare) + " state" : "private";

        /// <summary>The regime as a sentence names it ("the Soviet Union", "Sweden").</summary>
        static string Called(Regimes.Regime r) => r.Id == "su" ? "the Soviet Union" : r.Name;

        /// <summary>The country's own economy in a few words ("Sweden's own economy: $610B (2024)").</summary>
        static string OwnEconomy(Regimes.Regime r)
        {
            string whose = r.Id == "su" ? "the Soviet Union's" : Possessive(r);
            var e = r.Economy; if (e == null || !e.Has) return whose + " own economy: not found";
            string size = e.Unit == "billion US dollars" ? LandFacts.Money(e.Value) : e.Value.ToString("0", LandFacts.Ci) + " " + e.Unit;
            return whose + " own economy: " + size + " (" + e.Year + ")";
        }

        /// <summary>How many of the country's firms the Fortune tally counts ("79 of 116": 116; 0 when absent).</summary>
        static int Listed(Regimes.Measure fortune)
        {
            if (fortune == null || string.IsNullOrEmpty(fortune.Count)) return 0;
            int of = fortune.Count.LastIndexOf(" of ", StringComparison.Ordinal);
            return of >= 0 && int.TryParse(fortune.Count.Substring(of + 4), out int n) ? n : 0;
        }

        static readonly System.Text.RegularExpressions.Regex Link = new System.Text.RegularExpressions.Regex(@",?\s*https?://[^\s;)]+");

        /// <summary>A note without its links, which go to the sources.</summary>
        static string WithoutLinks(string text, List<string> links)
        {
            foreach (System.Text.RegularExpressions.Match m in Link.Matches(text)) links.Add(m.Value.TrimStart(',', ' '));
            return Link.Replace(text, "");
        }

        /// <summary>The regime in three plain lines: who owns the biggest firms, who pays for the state, who chooses the
        /// government (the first two from the measures, the last in the drawing's words beside V-Dem's index).</summary>
        static string Opening(Regimes.Regime r)
        {
            var s = new StringBuilder(); var m = r.StateFirms;
            // the biggest firms: the Fortune tally where the country has enough firms on it to count, else its stock market
            bool tally = r.Fortune.Has && Listed(r.Fortune) >= 10;
            double share = tally ? r.Fortune.Value : m.Has ? m.Value : double.NaN;
            s.Append("<b>Who owns the biggest firms?</b> ");
            if (m.Has && m.Basis == "by law") s.Append("The state: the basic means of production were ").Append(r.DefaultNote ?? "state property by law").Append('.');
            else if (double.IsNaN(share)) s.Append("Not found.");
            else
            {
                s.Append(share > .5 ? "Mostly the state: it " : "Mostly private owners: the state ");
                if (tally) s.Append("controls ").Append(r.Fortune.Count.Replace(" of ", " of its ")).Append(" firms among the world's 500 largest");
                if (tally && m.Has) s.Append(" and ");
                if (m.Has) s.Append("holds ").Append(LandFacts.Percent(m.Value)).Append(" of the value of the country's listed firms");
                s.Append('.');
            }
            s.Append("\n<b>Who pays for the state?</b> ");
            if (r.Mix == null) s.Append("Where its revenue comes from was not found.");
            else
            {
                var order = new List<int>(); for (int k = 0; k < Regimes.Parts; k++) if (r.Mix[k] >= .02) order.Add(k);
                order.Sort((a, b) => r.Mix[b].CompareTo(r.Mix[a]));
                var parts = new List<string>(); double sum = 0;
                foreach (int k in order)
                {
                    parts.Add(Plain(k) + " (" + LandFacts.Percent(r.Mix[k]) + (parts.Count == 0 ? " of its revenue)" : ")"));
                    sum += r.Mix[k]; if (sum >= .5 || parts.Count == 3) break;
                }
                string last = parts[parts.Count - 1]; parts.RemoveAt(parts.Count - 1);
                s.Append("Above all ").Append(parts.Count > 0 ? string.Join(", ", parts) + " and " + last : last);
                if (r.Revenue.Has) s.Append("; it takes in ").Append(LandFacts.Percent(r.Revenue.Value, 1)).Append(" of ").Append(r.Revenue.Of);
                s.Append('.');
            }
            string chooser = string.IsNullOrEmpty(r.Chooses) ? "not said" : char.ToUpperInvariant(r.Chooses[0]) + r.Chooses.Substring(1);
            s.Append("\n<b>Who chooses the government?</b> ").Append(chooser);
            if (r.Democracy.Has) s.Append(" (electoral democracy ").Append(r.Democracy.Value.ToString("0.00", LandFacts.Ci)).Append(" of 1, V-Dem)");
            s.Append('.');
            return s.ToString();
        }

        /// <summary>A firm's name without its legal tail, for a label on a summit.</summary>
        static readonly Dictionary<string, string> ShortNames = new Dictionary<string, string>
        {
            { "Industrial & Commercial Bank of China", "ICBC" }, { "China State Construction Engineering", "CSCEC" },
            { "China National Petroleum", "CNPC" }, { "Exxon Mobil Holdings", "ExxonMobil" }, { "Verizon Communications", "Verizon" },
            { "Huawei Investment & Holding", "Huawei" }, { "China Mobile Communications", "China Mobile" }, { "United Parcel Service", "UPS" },
        };

        static string Short(string name)
        {
            if (ShortNames.TryGetValue(name, out string s)) return s;
            foreach (string tail in new[] { " Investment & Holding", " Holdings", " Holding Group", " Group", " Communications", " Corporation", " Co." })
                if (name.EndsWith(tail)) return name.Substring(0, name.Length - tail.Length);
            return name;
        }

        static int Production(Data.EconomyData data) { int n = 0; foreach (var i in data.Industries) if (i.TierIndex > 0) n++; return n; }

        static int CountSteel(Regimes.Regime r, Data.EconomyData data)
        {
            int n = 0; for (int j = 0; j < data.Industries.Count; j++) if (data.Industries[j].TierIndex > 0 && r.StateShare(j) >= .5) n++;
            return n;
        }

        /// <summary>The panel's account of the regime: three plain lines, then what is measured (each with its year) and
        /// what Jev judged. Files, model versions and links stay in <see cref="Drawing"/>, the sources and method.</summary>
        static string Readout(Regimes.Regime r, Regimes.Regime us, Data.EconomyData data, double gdp)
        {
            var s = new StringBuilder();
            string Year(Regimes.Measure m) => m.Has ? " <color=#8A93A0>(" + m.Year + ")</color>" : "";
            string Vs(Regimes.Measure m, Regimes.Measure u, bool pct = true) => r.Baseline || u == null || !u.Has ? "" : " <color=#8A93A0>· US " + (pct ? LandFacts.Percent(u.Value, 1) : u.Value.ToString("0.00", LandFacts.Ci)) + "</color>";
            s.Append("<b>").Append(r.Name).Append("</b> · ").Append(r.Form).Append(" · ").Append(r.Era).Append('\n');
            s.Append(Opening(r)).Append("\n\n");
            s.Append("<color=#B9C7DA><b>MEASURED</b></color>\n");
            string own = OwnEconomy(r);
            s.Append(char.ToUpperInvariant(own[0])).Append(own.Substring(1)).Append(r.Baseline ? "" : " <color=#8A93A0>· the US hills drawn here: " + LandFacts.Money(gdp, 1) + "</color>").Append('\n');
            if (r.Spending.Has) s.Append("Government spending <b>").Append(Pct(r.Spending)).Append("</b> of ").Append(r.Spending.Of).Append(Year(r.Spending)).Append(Vs(r.Spending, us?.Spending)).Append('\n');
            else s.Append("Government spending: not found\n");
            s.Append("Revenue <b>").Append(Pct(r.Revenue)).Append("</b>").Append(Year(r.Revenue)).Append(Vs(r.Revenue, us?.Revenue)).Append('\n');
            if (r.Mix != null)
            {
                s.Append("It lives on: ");
                var order = new List<int>(); for (int k = 0; k < Regimes.Parts; k++) if (r.Mix[k] >= .02) order.Add(k);
                order.Sort((a, b) => r.Mix[b].CompareTo(r.Mix[a]));
                // each source keyed by a dot in its stratum's colour on the face, where the thin strata carry no name
                for (int i = 0; i < order.Count; i++)
                    s.Append(i > 0 ? " · " : "").Append("<nobr><color=#").Append(ColorUtility.ToHtmlStringRGB((PartColor[order[i]] * .72f).gamma))
                     .Append(">\u25CF</color> ").Append(PartName(order[i])).Append(' ').Append(LandFacts.Percent(r.Mix[order[i]])).Append("</nobr>");
                s.Append(" <color=#8A93A0>(").Append(r.MixYear).Append(r.MixBasis == "tax" ? ", tax shares scaled to revenue" : "").Append(")</color>\n");
            }
            else s.Append("Its revenue mix: not found\n");
            if (r.StateFirms.Has && r.StateFirms.Basis == "by law")
                s.Append("The state's share of the means of production: <b>all of it, by law</b>").Append(Year(r.StateFirms)).Append('\n');
            else if (r.StateFirms.Has)
                s.Append("The state's share of listed firms' value <b>").Append(LandFacts.Percent(r.StateFirms.Value)).Append("</b>").Append(Year(r.StateFirms))
                 .Append(r.Baseline || us == null || !us.StateFirms.Has ? "" : " <color=#8A93A0>· US " + LandFacts.Percent(us.StateFirms.Value) + "</color>").Append('\n');
            else s.Append("The state's share of listed firms' value: not found\n");
            // a tally of one or two firms says little; it is given where the country has ten or more on the list
            if (r.Fortune.Has && Listed(r.Fortune) >= 10)
                s.Append("Of its firms among the world's 500 largest (Fortune), <b>").Append(r.Fortune.Count).Append("</b> are state-controlled").Append(Year(r.Fortune)).Append('\n');
            // the summits are each industry's largest firm; the state's other holdings do not color a summit
            var steel = new List<string>(); var part = new List<string>(); var gold = new List<string>(); var holdings = new List<string>();
            foreach (var f in r.Firms)
            {
                if (f.Industry < 0) continue;
                string where = Short(f.Name) + " (" + data.Industries[f.Industry].Name.ToLowerInvariant() + ")";
                if (f.Leads) (f.Controlled ? steel : f.Share > 0 ? part : gold).Add(f.Controlled || f.Share <= 0 ? where : where.TrimEnd(')') + ", " + LandFacts.Percent(f.StateShare) + ")");
                else if (f.Share > 0 && r.UnrankedMark(f.Industry)?.Firm != f.Name) holdings.Add(Short(f.Name) + " " + (f.Controlled ? (double.IsNaN(f.StateShare) ? "controlled" : LandFacts.Percent(f.StateShare)) : LandFacts.Percent(f.StateShare)));
            }
            if (steel.Count > 0) s.Append("<color=#B9C7DA>Steel summits</color> (the state controls the industry's largest firm): ").Append(string.Join(" · ", steel)).Append('\n');
            if (part.Count > 0) s.Append("Partly the state's: ").Append(string.Join(" · ", part)).Append('\n');
            if (gold.Count > 0) s.Append("<color=#FFC266>Gold summits</color> (private): ").Append(string.Join(" · ", gold)).Append('\n');
            if (r.DefaultOwnership >= .5) s.Append("Every summit: the state's (").Append(r.DefaultNote).Append(")\n");
            // summits no firm is ranked for are drawn as such; a mark names the largest firm the research found there
            var open = new List<string>(); var marked = new List<string>();
            for (int j = 0; j < data.Industries.Count; j++)
            {
                if (data.Industries[j].TierIndex == 0 || r.Decided(j)) continue;
                var mark = r.UnrankedMark(j); string name = data.Industries[j].Name.ToLowerInvariant();
                if (mark == null) open.Add(name);
                else marked.Add(name + " (its largest firm named, " + Short(mark.Firm) + ", is " + (mark.Controlled ? "the state's" : "private") + ")");
            }
            if (open.Count + marked.Count > 0)
                s.Append("<color=#A9B0BA>Not ranked</color> (grey stones: no firm compared there").Append(marked.Count > 0 ? ", or the comparison was lost" : "").Append("): ")
                 .Append(string.Join(" · ", marked)).Append(marked.Count > 0 && open.Count > 0 ? " · " : "")
                 .Append(open.Count > 6 ? open.Count + (marked.Count > 0 ? " more" : "") + " summits" : string.Join(", ", open)).Append('\n');
            if (holdings.Count > 0) s.Append("The state's other holdings: ").Append(string.Join(" · ", holdings)).Append('\n');
            if (r.Trade.Has) s.Append("Trade <b>").Append(Pct(r.Trade)).Append("</b> of ").Append(r.Trade.Of).Append(Year(r.Trade)).Append(Vs(r.Trade, us?.Trade)).Append('\n');
            else s.Append("Trade: ").Append(string.IsNullOrEmpty(r.Trade.Note) ? "no single defensible share" : char.ToLowerInvariant(r.Trade.Note[0]) + r.Trade.Note.Substring(1)).Append('\n');
            string modelled = r.Top1Wealth.Has || double.IsNaN(r.Top1Wealth.Modelled) ? "" : " <color=#8A93A0>(WID models " + LandFacts.Percent(r.Top1Wealth.Modelled, 1) + " for " + r.Top1Wealth.ModelledYear + "; not drawn)</color>";
            s.Append("Top 1%: <b>").Append(r.Top1Wealth.Has ? LandFacts.Percent(r.Top1Wealth.Value, 1) : "not measured").Append("</b> of wealth").Append(Year(r.Top1Wealth)).Append(modelled)
             .Append(" · <b>").Append(Pct(r.Top1Income)).Append("</b> of income").Append(Year(r.Top1Income)).Append('\n');
            if (r.Democracy.Has)
                s.Append("Electoral democracy <b>").Append(r.Democracy.Value.ToString("0.00", LandFacts.Ci)).Append("</b> of 1").Append(Year(r.Democracy))
                 .Append(double.IsNaN(r.Democracy.Previous) ? "" : " <color=#8A93A0>· " + r.Democracy.Previous.ToString("0.00", LandFacts.Ci) + " in " + r.Democracy.PreviousYear + "</color>").Append(Vs(r.Democracy, us?.Democracy, false)).Append('\n');
            s.Append("\n<color=#B9C7DA><b>JUDGED</b></color>\n");
            s.Append(r.Judged != null ? "Regulation (steel plates) and capture (gold plates): judged industry by industry by Jev, an AI model; judgments, not measurement\n"
                : "Regulation and capture: not judged for this regime\n");
            if (!string.IsNullOrEmpty(r.Notes)) s.Append("\n<color=#8A93A0>").Append(WithoutLinks(r.Notes, new List<string>())).Append("</color>\n");
            return s.ToString();
        }

        /// <summary>The panel's folded sources and method: the drawing's own choices (what is not data), then where the
        /// numbers and judgments come from, with files, model versions and links.</summary>
        static string Drawing(Regimes.Regime r)
        {
            var links = new List<string>(); if (!string.IsNullOrEmpty(r.Notes)) WithoutLinks(r.Notes, links);
            var regimes = Regimes.Get();
            return "<color=#B9C7DA><b>THE DRAWING'S CHOICES</b></color>\n" +
                "A thought experiment: the hills, people and money are the United States' (BEA); only the foundation changes.\n" +
                "Bedrock depth = spending by all levels of government (20% of GDP = 14 units, the federal block's scale); slabs = the revenue mix; white bar = revenue" +
                (r.Baseline ? "" : "; dashes = the United States' depth") + ".\n" +
                "Summit crowns: each industry's largest firm (Fortune Global 500 2026, else its national leader), steel where the state controls it, a steel part for a minority stake; " +
                (r.DefaultOwnership >= .5 ? "every summit is drawn the state's by law" : "small grey stones: no firm ranked there (steel: the largest firm named there is the state's)") + ".\n" +
                "The steel bar above: the state's share of the value of the country's listed firms (OECD).\n" +
                "What it lives on falls in from where it comes: " + string.Join(", ", Regimes.PartFrom, 0, 7) + ".\n" +
                "Votes, trade, the 1% rings: widths and areas from the measures above. A road for each part of the revenue ends in its slab.\n\n" +
                "<color=#B9C7DA><b>SOURCES</b></color>\n" +
                "Each measure with its source, link and the text it was read from: Tools/regimes/sources.json (built " + regimes?.Built + " by Tools/regimes/build.py).\n" +
                (r.Judged != null ? "Plates: " + r.Judged + (regimes?.JevModel != null && !r.Judged.Contains(regimes.JevModel) ? " (" + regimes.JevModel + ")" : "") + ".\n" : "") +
                (r.Economy.Has && !string.IsNullOrEmpty(r.Economy.Source) ? "Own economy: " + r.Economy.Source + ".\n" : "") +
                (links.Count > 0 ? "Links in the note: " + string.Join(" · ", links) + "\n" : "");
        }

        // ------------------------------------------------------------------ drawing helpers

        TextMeshPro Label(string text, Vector3 at, float size, Color color)
        {
            var go = new GameObject("Regime label"); go.transform.SetParent(content.transform, false); go.transform.localPosition = at;
            var t = go.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = 24; t.alignment = TextAlignmentOptions.Center; t.color = color;
            t.textWrappingMode = TextWrappingModes.NoWrap; t.rectTransform.sizeDelta = new Vector2(90, 8);
            // the names are read over everything cut: they take a copy of the font's material drawn last
            plates.Raise(t);
            go.transform.localScale = Vector3.one * size; labels.Add(t); return t;
        }

        /// <summary>One thing said upright: a label of its own size over its point, on a plate.</summary>
        void Say(string text, Vector3 at, Color color, float rank, float px = 15, float lift = 0) => words.Add(new HillLabel
        {
            Text = text, At = at, Color = color, Role = LabelRole.Title, SizePx = px, Rank = rank, Plate = Roles.Encoded(Roles.InkBacking),
            OnTop = true, Undimmed = true, Edge = 20, PixelOffset = new Vector2(0, lift),
            Fallbacks = new[] { new Vector2(0, lift + 30), new Vector2(0, lift - 30), new Vector2(0, lift + 56) }
        });

        /// <summary>One thing said upright at the right of its point (on the screen, the land's -x), on a plate;
        /// <paramref name="lift"/> pixels above it (below when negative).</summary>
        void SayBeside(string text, Vector3 at, Color color, float rank, float lift = 0) => words.Add(new HillLabel
        {
            Text = text, At = at, Color = color, Role = LabelRole.Title, SizePx = 14, Rank = rank, Plate = Roles.Encoded(Roles.InkBacking),
            Align = TextAlignmentOptions.Left, OnTop = true, Undimmed = true, PixelOffset = new Vector2(10, lift), Fallbacks = new[] { new Vector2(10, lift - 20), new Vector2(10, lift + 20) }
        });

        TextMeshPro Plate(TextMeshPro t)
        {
            plates.AttachPlate(t, AddMesh);
            return t;
        }

        /// <summary>The turn that lays a name in the bedrock's face (the x-y plane), read from its front (+z, the future's side,
        /// where the view stands) or from behind. TextMeshPro is read from its -z side, so from the front a name turns half
        /// round: its +x then runs along the land's -x, left to right on the screen from there.</summary>
        static Quaternion Facing(bool front) => front ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;

        static Color WithAlpha(Color c, float a) => c.WithAlpha(a);

        void Clear()
        {
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            plates.Clear();
            owned.Clear(); labels.Clear(); inFace.Clear(); content = null; tradeLabel = null; leaders = null; gauge = null;
            Array.Clear(pieces, 0, pieces.Length); tips.Clear(); HillLabels.Clear(tips);
            words.Clear(); HillLabels.Clear(wordNames); worded = false;
        }

        void OnDestroy() { Clear(); Shown = -1; ReadoutText = DrawingText = ""; Key = null; }
    }
}
