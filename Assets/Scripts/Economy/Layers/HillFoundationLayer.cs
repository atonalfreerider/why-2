using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;
using Why.Humans;
using Why.Humans.Social;
using Roles = Why.Economy.EconomyStyle.Roles;

namespace Why.Economy.Layers
{
    /// <summary>
    /// The government: a solid block of cut stone under the land (Docs/handoff/orders/S30-economy-solid.md, part C). Its
    /// depth is the year's federal outlays as a share of GDP (federal only: state and local spending stands as a pillar) and
    /// its four slabs are what they buy, from the top: social programs, the military, interest (dull gold) and the rest (OMB
    /// historical tables, via Data/government.json). A white rail marks the receipts: what lies under it is borrowed. The
    /// years before lie behind, three to a step. At the shown year the block meets the economy:
    /// <list type="bullet">
    /// <item>taxes fall into it, at most eight steel roads down from the hills: households' income and payroll taxes and
    /// each industry's corporate tax (in proportion to its operating surplus);</item>
    /// <item>programmes go out, at most fourteen roads from cut pillars as high as their outlays to those they serve (ice
    /// blue pensions and health, blue schools, police and roads, gold interest);</item>
    /// <item>the rules stand at the foot of each hill on the cut face: a steel plate as high as Jev judged the industry
    /// regulated and a gold one beside it as high as it shapes its own rules;</item>
    /// <item>the political actors of the year stand on the block's edge (<see cref="Seats"/>; the social layer draws their
    /// white stars there).</item>
    /// </list>
    /// Years without the file scale FY2025 (circuit.json) by GDP.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillFoundationLayer : GraphLayer
    {
        public override int Order => 58;
        public override IEnumerable<string> RequiredTexts => new[] { GovernmentHistory.Path };
        const string View = "foundation";
        enum Part { Block, Strata, Pillars, Benefits, Taxes, Regulation, Seats, Selected, Count }
        /// <summary>Each part's emphasis key, by <see cref="Part"/>: its light in every view is the emphasis table's.</summary>
        static readonly int[] Keys = EconomyEmphasis.Keys("foundation", "block", "strata", "pillars", "benefits", "taxes", "regulation", "seats", "selected");
        static readonly Color Steel = EconomyStyle.Government, Ice = EconomyStyle.Fear, Gold = EconomyStyle.Capital, Blue = EconomyStyle.Wages;
        /// <summary>The block's slabs, top down: social programs, military, interest, other. Steel tones, interest dull gold.</summary>
        static readonly Color[] StratumColor = { new Color(.44f, .53f, .68f), new Color(.22f, .28f, .40f), new Color(.58f, .42f, .13f), new Color(.34f, .41f, .54f) };
        static readonly string[] StratumName = { "Social programs", "Military", "Interest on the debt", "Everything else" };
        /// <summary>Block depth per share of GDP (world units): 20% of GDP is 14 units deep.</summary>
        const float DepthPerShare = 70;
        /// <summary>Years from one step of the block to the next, as the land's rows.</summary>
        const int Step = 3;
        /// <summary>Where each pillar stands across the cut face (0 the valley's end, 1 the far end), in the order they are
        /// made; left of the name of the bedrock.</summary>
        static readonly float[] PillarAt = { .93f, .84f, .49f, .75f, .66f, .57f };
        /// <summary>Where on the face a road to the public servants and pensioners ends: they stand on the bedrock.</summary>
        const float BedrockPeople = 14;
        const int ToCloud = 4000, ToBedrock = 4001;

        /// <summary>One public program: its outlays ($B) and where its pillar stands.</summary>
        public sealed class Pillar { public string Name, Title, Note; public double Dollars; public Vector3 Base, Top; public Color Color; public readonly List<(int player, double dollars)> Serves = new List<(int, double)>(); }
        /// <summary>A political actor standing on the block's edge in the shown year.</summary>
        public sealed class Seat { public string Name, Office; public bool Executive, National; public int Person = -1; public Vector3 At; }
        public static IReadOnlyList<Pillar> Pillars => pillars;
        public static IReadOnlyList<Seat> Seats => seats;
        /// <summary>Incremented whenever the seats are rebuilt (a new year or land).</summary>
        public static int SeatsVersion { get; private set; }
        /// <summary>The parsed government history (null without the file).</summary>
        public static GovernmentHistory History { get; private set; }
        /// <summary>The view's key, which says how much of the money its roads carry.</summary>
        public static HillPresets.ViewKey Key { get; private set; } = HillPresets.FoundationKey(0, 0);
        static readonly List<Pillar> pillars = new List<Pillar>();
        static readonly List<Seat> seats = new List<Seat>();

        readonly CutPiece[] pieces = new CutPiece[(int)Part.Count];
        readonly Cut cut = new Cut();
        readonly Bands programmes = new Bands(), taxes = new Bands();
        readonly HillStateTips tips = new HillStateTips();
        readonly List<HillLabel> names = new List<HillLabel>(), tip = new List<HillLabel>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        LandSnapshot snapshot; HillLandscape land; GameObject content;
        int selection = -2;
        bool named;
        HillLandscape seatedFor;
        /// <summary>The cut face of the bedrock, which the block continues downward: its two ends and the block's depth.</summary>
        float x0, x1, depth;

        public override void Prepare(GraphContext ctx) { History = GovernmentHistory.Parse(ctx.Text(GovernmentHistory.Path)); }
        public override void Upload(GraphContext ctx) { EconomyStage.Land().Place(transform); }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (HillLandscapeLayer.Current == null || LandService.Current == null) return;
            if (snapshot != LandService.Current || land != HillLandscapeLayer.Current || selection != EconomyState.SelectedPlayer)
            {
                if (!HillRebuilds.Take()) return;
                Build();
            }
            if (content == null) return;
            string view = LandView.PresetId; bool hidden = view == "mind" || view == "section";
            content.SetActive(!hidden);
            if (!hidden) for (int i = 0; i < pieces.Length; i++) pieces[i]?.Follow(Keys[i]);
            if (view != View) { Unname(); return; }
            bool other = tips.Look(rig.Cam, transform);
            int road = RoadUnder(rig.Cam, out bool tax);
            if (other || road != roadUnder || road >= 0 && tax != roadTax)
            {
                roadUnder = road; roadTax = road >= 0 && tax;
                tip.Clear();
                var l = road >= 0 ? RoadWords(road, roadTax) : tips.Label();
                if (l != null) tip.Add(l);
                HillLabels.Set(tips, tip);
            }
            if (!named) { HillLabels.Set(this, names); named = true; }
        }

        void Unname()
        {
            if (!named) return;
            HillLabels.Clear(this); HillLabels.Clear(tips); named = false; tips.Leave(); roadUnder = -1;
        }

        int roadUnder = -1; bool roadTax;

        /// <summary>The road under the pointer, a programme's before a tax's (they lie over it), or -1.</summary>
        int RoadUnder(Camera cam, out bool tax)
        {
            tax = false;
            if (!PointerInput.Available || EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return -1;
            float reach = 10 * cam.pixelHeight / 1080f;
            var frame = EconomyStage.Land();
            int found = programmes.Nearest(cam, frame, PointerInput.Position, reach);
            if (found >= 0) return found;
            found = taxes.Nearest(cam, frame, PointerInput.Position, reach);
            tax = found >= 0;
            return found;
        }

        /// <summary>What a road carries, in words, over its middle.</summary>
        HillLabel RoadWords(int pair, bool tax)
        {
            if (!(tax ? taxes : programmes).Told(pair, out Vector3 at, out double dollars)) return null;
            var data = LandService.Model.Data;
            int place = pair % 4096;
            string where = place == ToCloud ? "the top 1%" : place == ToBedrock ? "those the government pays" : data.Industries[place].Name;
            string words = tax ? "<b>Taxes from " + where + "</b>\n" + LandFacts.Money(dollars) + " a year"
                : "<b>" + pillars[pair / 4096].Title + " to " + where + "</b>\n" + LandFacts.Money(dollars) + " a year";
            return new HillLabel { Text = words, At = at, Role = LabelRole.Title, SizePx = 15, Rank = 1000, PixelOffset = new Vector2(0, 24),
                Plate = Roles.Encoded(Roles.InkBacking), OnTop = true, Undimmed = true };
        }

        void Build()
        {
            Clear(); snapshot = LandService.Current; land = HillLandscapeLayer.Current; selection = EconomyState.SelectedPlayer;
            if (land == null || snapshot?.Players?.Players == null) return;
            content = new GameObject("Government"); content.transform.SetParent(transform, false);
            x0 = HillLandscape.FootX - 10; x1 = land.TierBand(land.Year, 4).y + 20;
            var data = LandService.Model.Data; var circuit = data.Circuit; var players = snapshot.Players.Players;
            double gdp = snapshot.Land.Gdp, scale = circuit != null && circuit.IncomeOf("gdp") > 0 ? gdp / circuit.IncomeOf("gdp") : 1;
            var us = History?.Us(land.Year);
            pillars.Clear();
            // The year's budget from the history when there is one, else FY2025 scaled by GDP.
            double G(string key, Func<GovernmentHistory.UsYear, float> share) => us != null ? share(us) * gdp : (circuit?.GovernmentOf(key) ?? 0) * scale;
            var ss = Add("SOCIAL SECURITY", "Social Security", "retirement and disability pensions, federal", G("socialSecurity", u => u.socialSecurity), Ice);
            var health = Add("MEDICARE + MEDICAID", "Medicare and Medicaid", "federal health programmes; hospitals and insurers are paid", G("health", u => u.health), Ice);
            Add("MILITARY", "Military", "national defense, federal", G("defense", u => u.defense), new Color(.40f, .48f, .62f));
            var local = Add("SCHOOLS · POLICE · ROADS · COURTS", "Schools, police, roads", "state and local purchases", G("stateLocalPurchases", u => u.stateLocal), Blue);
            var other = Add("INCOME SUPPORT AND OTHER", "Income support and other", "federal agencies, food and income support, veterans", G("otherOutlays", u => u.incomeSecurity + u.otherOutlays), Steel);
            var bonds = Add("INTEREST TO BONDHOLDERS", "Interest on the debt", "net interest on the federal debt: taxes paid to lenders", G("netInterest", u => u.netInterest), Gold);
            double topCapital = 0; foreach (var p in players) if (p.Group == Group.Top1) topCapital += Math.Max(0, p.Capital);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i]; double otherBenefits = Math.Max(0, p.Transfers - p.SocialSecurity);
                if (p.SocialSecurity > .05) ss.Serves.Add((i, p.SocialSecurity));
                if (otherBenefits > .05) { health.Serves.Add((i, otherBenefits * .6)); other.Serves.Add((i, otherBenefits * .4)); }
                if (p.Rung <= 1 && p.Group != Group.Top1) local.Serves.Add((i, 0));
                if (p.Group == Group.Top1 && topCapital > 0) bonds.Serves.Add((i, bonds.Dollars * Math.Max(0, p.Capital) / topCapital));
            }
            Block(us, circuit, scale, gdp);
            Columns();
            Roads(us, gdp);
            Rules();
            SeatActors();
            for (int i = 0; i < pieces.Length; i++) pieces[i]?.Follow(Keys[i]);
        }

        Pillar Add(string name, string title, string note, double dollars, Color color)
        {
            var pillar = new Pillar { Name = name, Title = title, Note = note, Dollars = dollars, Color = color };
            pillars.Add(pillar); return pillar;
        }

        /// <summary>Cuts what the builder holds into a part's piece.</summary>
        void Piece(Part part)
        {
            // drawn with the ground, before every name, so that no road or plate runs over the letters of one
            var piece = new CutPiece(content.transform, "Government " + part, null, Cut.Ground());
            owned.Add(piece.Mesh);
            cut.Into(piece.Mesh, 2000);
            pieces[(int)part] = piece;
            cut.Clear();
        }

        /// <summary>A flat rectangle facing the viewer.</summary>
        void Face(float a, float b, float low, float high, float z, Color color, float rim)
        {
            if (high - low < .01f) return;
            color.a = 1;
            cut.Quad(new Vector3(a, low, z), new Vector3(b, low, z), new Vector3(b, high, z), new Vector3(a, high, z), color, rim);
        }

        /// <summary>The block through time: at the shown year its face, under it the receipts' rail and what is borrowed;
        /// behind it the years before, a step for every three, seen at its ends.</summary>
        void Block(GovernmentHistory.UsYear us, Why.Economy.Data.CircuitFile circuit, double scale, double gdp)
        {
            float top = HillLandscape.Bedrock, z = land.CrestZ;
            cut.Clear(); cut.Fill = .24f;
            if (us == null)
            {
                // No history: a flat slab with the FY2025 figures scaled to the year.
                depth = 14;
                Face(x0, x1, top - depth, top, z, StratumColor[3], .5f);
                Piece(Part.Block);
                double fy = (circuit?.GovernmentOf("receipts") ?? 0) * scale;
                Name("<b>FEDERAL GOVERNMENT " + land.Year + "</b> (FY2025 scaled by GDP)\nreceipts " + LandFacts.Money(fy), new Vector3((x0 + x1) * .5f, top - depth, z + 1), Steel, -34, 16);
                return;
            }

            var years = new List<GovernmentHistory.UsYear>();
            for (int y = land.Year; y > land.FirstYear; y -= Step) { var row = History.Us(y); if (row != null) years.Add(row); }
            float newer = 0;
            for (int r = 0; r < years.Count; r++)
            {
                var row = years[r];
                float[] share = { row.Social, row.defense, row.netInterest, row.otherOutlays };
                float near = r == 0 ? z : HillLandscape.Z(land.Year - r * Step), far = HillLandscape.Z(Mathf.Max(land.FirstYear, land.Year - (r + 1) * Step));
                float bright = Mathf.Lerp(1, .5f, Mathf.InverseLerp(z, land.TailZ, near)), y = top, whole = 0;
                for (int k = 0; k < 4; k++) whole += share[k] * DepthPerShare;
                float receipts = top - row.receipts * DepthPerShare;
                // its top, seen beside the land, which was narrower then
                Color lid = StratumColor[0] * (bright * .7f);
                lid.a = 1;
                cut.Quad(new Vector3(x0, top, near), new Vector3(x1, top, near), new Vector3(x1, top, far), new Vector3(x0, top, far), lid, .5f);
                for (int k = 0; k < 4; k++)
                {
                    float low = y - share[k] * DepthPerShare;
                    Color c = StratumColor[k] * bright;
                    // the two ends of this step
                    foreach (float x in new[] { x0, x1 })
                    {
                        c.a = 1;
                        cut.Quad(new Vector3(x, low, far), new Vector3(x, low, near), new Vector3(x, y, near), new Vector3(x, y, far), c * (x == x0 ? .8f : .6f) + new Color(0, 0, 0, 1), .5f);
                    }

                    if (r == 0)
                    {
                        // what lies under the receipts is borrowed, and darker
                        float split = Mathf.Clamp(receipts, low, y);
                        for (int b = 0; b < 6; b++)
                        {
                            float a0 = Mathf.Lerp(x0, x1, b / 6f), a1 = Mathf.Lerp(x0, x1, (b + 1) / 6f);
                            Face(a0, a1, split, y, z, c, .45f);
                            Face(a0, a1, low, split, z, c * .7f, .45f);
                        }
                        tips.Add(new Vector3(x0, low, z), new Vector3(x1, y, z), "<b>" + StratumName[k] + "</b>  " + LandFacts.Money(share[k] * gdp) + " · " + LandFacts.Percent(share[k], 1) + " of GDP");
                    }
                    else if (low < top - newer)
                        // a step deeper than the one before it shows its face under that
                        Face(x0, x1, low, Mathf.Min(y, top - newer), near, c * .7f, .4f);
                    y = low;
                }
                if (r == 0) depth = whole;
                else tips.Add(new Vector3(x0, top - whole, far), new Vector3(x0, top, near), "<b>" + row.year + "</b>  federal outlays " + LandFacts.Percent(row.Outlays, 1) + " of GDP");
                newer = whole;
            }
            Piece(Part.Block);

            // the receipts: a white rail across the face
            var now = years[0];
            float rail = top - now.receipts * DepthPerShare;
            cut.Fill = .55f;
            Face(x0, x1, rail - .35f, rail + .35f, z + .2f, new Color(.80f, .82f, .86f), .3f);
            Piece(Part.Strata);
            double corp = now.corporate * gdp, dividends = (circuit?.IncomeOf("dividends") ?? 0) * scale, buybacks = (circuit?.IncomeOf("buybacks") ?? 0) * scale;
            tips.Add(new Vector3(x0, rail - 1, z + .2f), new Vector3(x1, rail + 1, z + .2f),
                "<b>Receipts</b> " + LandFacts.Money(now.receipts * gdp) + " · " + LandFacts.Percent(now.receipts, 1) + " of GDP\nincome tax " + LandFacts.Percent(now.individual, 1) +
                " · payroll " + LandFacts.Percent(now.payroll, 1) + " · corporate " + LandFacts.Percent(now.corporate, 1) +
                "\ncorporate tax " + LandFacts.Money(corp) + ", dividends " + LandFacts.Money(dividends) + " and buybacks " + LandFacts.Money(buybacks) + (land.Year != 2025 ? " (scaled from 2025)" : ""));
            Name("<b>FEDERAL OUTLAYS " + now.year + "  " + LandFacts.Money(now.Outlays * gdp) + " · " + LandFacts.Percent(now.Outlays, 1) + " of GDP</b>" +
                "\nsocial programs " + LandFacts.Money(now.Social * gdp) + " · military " + LandFacts.Money(now.defense * gdp) + " · interest " + LandFacts.Money(now.netInterest * gdp) +
                " · other " + LandFacts.Money(now.otherOutlays * gdp) +
                "\n" + (now.receipts < now.Outlays ? "white rail: receipts " + LandFacts.Money(now.receipts * gdp) + "; under it, borrowed" : "white rail: receipts " + LandFacts.Money(now.receipts * gdp) + ", more than went out") +
                "\nstates and towns (schools, police, roads) are not in this block",
                new Vector3(Mathf.Lerp(x0, x1, .5f), top - depth, z + 1), Steel, -40, 16);
        }

        /// <summary>The programmes' pillars: cut columns standing on the block's edge, each as high as its outlays.</summary>
        void Columns()
        {
            double most = 1; foreach (var p in pillars) most = Math.Max(most, p.Dollars);
            float z = land.CrestZ;
            cut.Clear(); cut.Fill = .3f;
            for (int k = 0; k < pillars.Count; k++)
            {
                var p = pillars[k];
                float x = Mathf.Lerp(x0, x1, PillarAt[k]), h = Mathf.Max(.3f, 18.5f * (float)(Math.Max(0, p.Dollars) / most)), y = HillLandscape.Bedrock;
                p.Base = new Vector3(x, y, z + 4); p.Top = new Vector3(x, y + h, z + 4);
                Color body = p.Color * .78f; body.a = 1;
                const float W = 3.4f;
                Vector3 a = new Vector3(x - W, y, z + 5), b = new Vector3(x + W, y, z + 5), c = new Vector3(x + W, y + h, z + 5), d = new Vector3(x - W, y + h, z + 5);
                Vector3 back = new Vector3(0, 0, -4.6f);
                cut.Plate(a, b, c, d, -1.4f, body, .9f);
                cut.Quad(d, c, c + back, d + back, body * 1.5f + new Color(0, 0, 0, 1));
                cut.Quad(a, d, d + back, a + back, body * .5f + new Color(0, 0, 0, 1), .5f);
                cut.Quad(c, b, b + back, c + back, body * .5f + new Color(0, 0, 0, 1), .5f);
                string words = "<b>" + p.Title + "</b> " + LandFacts.Money(p.Dollars);
                tips.Add(a, c, words + "\n" + p.Note);
                // where the pillars stand close together (a narrow screen) a name goes higher up, on a leader
                Name(p.Title + "\n<b>" + LandFacts.Money(p.Dollars) + "</b>", new Vector3(x, y + h, z + 5), Color.Lerp(p.Color, Color.white, .45f), 24, 15).Fallbacks =
                    new[] { new Vector2(0, 74), new Vector2(0, 124), new Vector2(0, 174), new Vector2(0, -130) };
            }
            Piece(Part.Pillars);
        }

        /// <summary>Taxes down into the block and programmes out of the pillars, as roads; a chosen household's alone when one
        /// is chosen.</summary>
        void Roads(GovernmentHistory.UsYear us, double gdp)
        {
            var players = snapshot.Players.Players; var data = LandService.Model.Data;
            int chosen = selection >= 0 && selection < players.Length ? selection : -1;
            float z = land.CrestZ + 1.6f;
            Vector3 bedrock = new Vector3(x0 + BedrockPeople, -8, z), cloud = new Vector3(land.CloudCenter.x, Mathf.Min(land.CloudY, 62), z);
            // where those a road serves are: their industry's hill, the bedrock for the public servants and pensioners, above
            // for those who own
            int Place(int i) => land.Cloud[i] ? ToCloud : land.Hills[land.IndustryOf[i]].Tier == 0 ? ToBedrock : land.IndustryOf[i];
            Vector3 At(int place) => place == ToCloud ? cloud : place == ToBedrock ? bedrock :
                new Vector3(land.Hills[place].Center.x, land.SliceHeight(land.Year, land.Hills[place].Center.x) - .6f, z);

            programmes.Clear(); taxes.Clear();
            bool toBedrock = false, toCloud = false;
            void Road(int k, int place, double dollars)
            {
                var p = pillars[k];
                programmes.Add(Bands.Pair(k, place), 0, p.Top + Vector3.forward, At(place), dollars, p.Color);
                if (place == ToBedrock) toBedrock = true;
                if (place == ToCloud) toCloud = true;
            }
            for (int k = 0; k < pillars.Count; k++)
            {
                var p = pillars[k];
                double sum = 0; foreach (var s in p.Serves) sum += s.dollars;
                foreach (var s in p.Serves)
                    if (chosen < 0 || s.player == chosen)
                        Road(k, Place(s.player), p.Dollars * (sum > 0 ? s.dollars / sum : 1.0 / p.Serves.Count));
                // the military pays industry, not households
                if (p.Serves.Count == 0 && chosen < 0)
                    foreach (string id in new[] { "manufacturing", "hardware" }) { var ind = data.IndustryById(id); if (ind != null) Road(k, ind.Index, p.Dollars * .5); }
            }

            // taxes in: households' by where they are paid, and each industry's corporate tax by its operating surplus
            double corporate = us != null ? us.corporate * gdp : (data.Circuit?.GovernmentOf("corporateTax") ?? 0);
            double surplus = 0; foreach (var s in snapshot.Land.Sectors) if (s.Tier != Tier.Gov) surplus += Math.Max(0, s.Owners);
            void Fall(int hill, double dollars)
            {
                Vector3 from = At(land.Hills[hill].Tier == 0 ? ToBedrock : hill);
                // drawn together on their way down, so that they read as falling into one thing
                taxes.Add(Bands.Pair(0, hill), 0, from, new Vector3(Mathf.Lerp(from.x, (x0 + x1) * .5f, .3f), HillLandscape.Bedrock - 2.5f, z), dollars, Steel * .5f + new Color(0, 0, 0, 1));
            }
            for (int i = 0; i < players.Length; i++)
                if (chosen < 0 || i == chosen) Fall(land.IndustryOf[i], Math.Max(0, players[i].Taxes));
            if (chosen < 0 && surplus > 0)
                for (int j = 0; j < land.Hills.Length; j++)
                    if (land.Hills[j].Tier > 0) Fall(j, corporate * Math.Max(0, snapshot.Land.Sectors[j].Owners) / surplus);

            var look = Bands.Look.Usual; look.Most = 14; look.Widest = 3.6f; look.Narrowest = .7f; look.Rise = 2; look.Arch = .05f;
            var fall = look; fall.Most = 4; fall.Widest = 2.8f; fall.Rise = .6f; fall.Arch = 0; fall.Light = .25f;
            cut.Clear(); cut.Fill = .3f;
            // those at the ends of the roads who are not on a hill: a few cut stones, of one piece with the roads to them
            void Stones(Vector3 at, Color colour)
            {
                for (int i = 0; i < 5; i++) cut.Stone(at + new Vector3((i - 2) * 2.1f, (i % 2) * 1.2f - .6f, .4f), 1.1f, colour);
            }
            if (toBedrock) { Stones(bedrock, Blue); tips.Add(bedrock + new Vector3(-5, -2, 0), bedrock + new Vector3(5, 2, 0), "<b>Paid through the government</b>\npublic servants, pensioners, those out of work"); }
            if (toCloud) { Stones(cloud, Gold); tips.Add(cloud + new Vector3(-5, -2, 0), cloud + new Vector3(5, 2, 0), "<b>The top 1%</b>, who hold the debt"); }
            programmes.Fill(cut, null, look);
            Piece(chosen < 0 ? Part.Benefits : Part.Selected);
            float out_ = programmes.Drawn; int roads = programmes.Count;
            taxes.Fill(cut, null, fall);
            Piece(Part.Taxes);
            Key = HillPresets.FoundationKey(chosen < 0 ? roads : 0, out_);
        }

        /// <summary>The rules as ground: at each hill's foot on the cut face a steel plate as high as Jev judged it
        /// regulated, and a gold one beside it as high as it shapes its own rules.</summary>
        void Rules()
        {
            if (History?.industries == null) return;
            var data = LandService.Model.Data;
            float z = land.CrestZ + 1;
            cut.Clear(); cut.Fill = .34f;
            for (int j = 0; j < land.Hills.Length; j++)
            {
                var hill = land.Hills[j];
                if (hill.Tier == 0 || !History.industries.TryGetValue(data.Industries[j].Id, out var r)) continue;
                float x = hill.Center.x, foot = land.SliceStrata(land.Year, x), tall = 0;
                void Bar(float a, float b, float score, Color colour)
                {
                    float h = .8f + 8 * Mathf.Clamp01(score);
                    tall = Mathf.Max(tall, h);
                    cut.Plate(new Vector3(a, foot, z), new Vector3(b, foot, z), new Vector3(b, foot + h, z), new Vector3(a, foot + h, z), .5f, colour, .8f);
                }
                // from the future the land's x runs to the left: steel first, gold beside it
                Bar(x + .2f, x + 2.1f, r.regulation, Steel * .62f + new Color(0, 0, 0, 1));
                if (r.capture > .05f) Bar(x - 2.1f, x - .2f, r.capture, Gold * .62f + new Color(0, 0, 0, 1));
                tips.Add(new Vector3(x - 2.1f, foot, z), new Vector3(x + 2.1f, foot + tall, z),
                    "<b>" + data.Industries[j].Name + "</b>  ≈ judged by Jev\nrules bind it " + Tenths(r.regulation) + " · it shapes them " + Tenths(r.capture));
            }
            Piece(Part.Regulation);
        }

        /// <summary>A Jev score (0..1) in plain words: "8 of 10".</summary>
        static string Tenths(float score) => Mathf.RoundToInt(10 * Mathf.Clamp01(score)) + " of 10";

        /// <summary>The year's political actors at the block's edge: the government file's officeholders (presidents) and
        /// the popular people in office, deduplicated by name; heads of state first, then the executive, then the national
        /// legislature, then state and local offices and those who press from outside.</summary>
        void SeatActors()
        {
            seats.Clear(); int year = land.Year;
            var byName = new Dictionary<string, Seat>(StringComparer.OrdinalIgnoreCase);
            if (History != null)
                foreach (var a in History.InOffice("united_states", year))
                    if (!byName.ContainsKey(a.name)) byName[a.name] = new Seat { Name = a.name, Office = a.office, Executive = !a.office.Contains("legislat"), National = true };
            var people = HillSocialLayer.People;
            if (people != null)
                foreach (var p in people.people)
                {
                    if (p.region != "us" || !p.InOffice(year, out var o)) continue;
                    if (!byName.TryGetValue(p.name, out var seat)) byName[p.name] = seat = new Seat { Name = p.name, Office = o.Name, Executive = o.Executive, National = o.National };
                    seat.Person = p.Index;
                }
            var list = new List<Seat>(byName.Values);
            int Rank(Seat s) => s.Office.Contains("reform") ? 5 : s.Office.Contains("head of state") || s.Office.StartsWith("President of") ? 0 : s.Office.StartsWith("Vice President") ? 1 : s.National && s.Executive ? 2 : s.National ? 3 : 4;
            list.Sort((a, c) => Rank(a).CompareTo(Rank(c)));
            HeadShape shape = HeadShapes.Get(HeadShapes.Anyone);
            float size = 3.6f / (shape.Top - shape.Foot);
            // three quarters to the view, looking in along the crest
            var facing = Quaternion.Euler(0, (ViewPresets.Get(View)?.Pose().Yaw ?? 168) - EconomyStage.Land().Yaw + 180 + 62, 0);
            float step = Mathf.Min(5, 30f / Math.Max(1, list.Count));
            cut.Clear(); cut.Fill = .3f;
            for (int k = 0; k < list.Count; k++)
            {
                var s = list[k];
                s.At = new Vector3(x0 + 5 + k * step, HillLandscape.Bedrock, land.CrestZ + 3);
                cut.Head(shape, s.At + Vector3.up * (.12f - shape.Foot * size), facing, size, PeoplesData.Blue);
                tips.Add(s.At + new Vector3(-step * .5f, 0, 0), s.At + new Vector3(step * .5f, 4, 0), "<b>" + s.Name + "</b>\n" + s.Office);
                seats.Add(s);
            }
            Piece(Part.Seats);
            if (seatedFor != land) { seatedFor = land; SeatsVersion++; }
        }

        /// <summary>A name over the view's marks: <paramref name="lift"/> pixels above its point (below when negative).</summary>
        HillLabel Name(string text, Vector3 at, Color color, float lift, float px)
        {
            var label = new HillLabel
            {
                Text = text,
                At = at,
                Role = LabelRole.Name,
                SizePx = px,
                Rank = 100 - names.Count,
                Color = Roles.Encoded(color),
                Plate = Roles.Encoded(Roles.InkBacking),
                PixelOffset = new Vector2(0, lift),
                OnTop = true
            };
            names.Add(label);
            return label;
        }

        void Clear()
        {
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            owned.Clear(); Array.Clear(pieces, 0, pieces.Length); tips.Clear(); names.Clear(); content = null;
            Unname();
        }

        void OnDestroy() { Clear(); pillars.Clear(); seats.Clear(); History = null; }
    }
}
