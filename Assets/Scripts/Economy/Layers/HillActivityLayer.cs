using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;
using Why.Economy.UI;
using Roles = Why.Economy.EconomyStyle.Roles;

namespace Why.Economy.Layers
{
    /// <summary>
    /// Who lives and works on the land, and where households' money goes: a small cut stone for each group of households on its
    /// slope, a gold stone for each large company on its ridge (as large as its market value), and the year's spending as roads
    /// from where people live to the markets that sell to them, rose for what is bought from a want and ice blue for what is
    /// bought from a fear. All of it stands still but the light on the roads; it is cut again only when the year, the program,
    /// the choice or the view changes.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillActivityLayer : GraphLayer
    {
        public override int Order => 56;
        /// <summary>Positions come in fives for each group (a group's fifths), as its readers count them.</summary>
        public const int Subgroups = 5;

        /// <summary>The emphasis keys of the layer's parts (EmphasisTable's activity rows: how bright each stands in every view).</summary>
        static class Part
        {
            public static readonly int Markers = EconomyEmphasis.Key("activity.markers"), Halos = EconomyEmphasis.Key("activity.halos"),
                HalosLit = EconomyEmphasis.Key("activity.halos.lit"), Rivers = EconomyEmphasis.Key("activity.rivers"), Ring = EconomyEmphasis.Key("activity.focus");
        }

        static readonly Color Want = new Color(1, .22f, .48f), Fear = new Color(.30f, .80f, 1), Gold = new Color(1, .66f, .16f),
            Blue = new Color(.28f, .62f, 1), White = new Color(1, .95f, .88f);
        /// <summary>The rivers' roads: at most so many pairs of a place and a market, the eight largest markets among them.</summary>
        const int Pairs = 15, NamedMarkets = 8;
        /// <summary>The home of the top 1%, who float above the hills (any number no industry has), and how far under them
        /// their roads begin (the cloud hangs 26 over the highest ground).</summary>
        const int Above = 4000;
        const float AboveLowered = 14;
        /// <summary>The camera distance (the rivers view's) at which the caption has its drawn size; it keeps that size on screen.</summary>
        const float CaptionDistance = 176;
        /// <summary>A company's stone: its radius at the largest market value, and the least.</summary>
        const float LargestStone = 3.8f, LeastStone = 1.5f;
        /// <summary>Where the camera is on its way nearer than this (a chosen company, a hill gone into), the stones are cut so
        /// much smaller, or a few of them would fill the screen. Their middles stay where the roads and the camera look.</summary>
        const float CloseDistance = 50, CloseStone = .45f;
        float DrawnStone(int f) => stoneSize[f] * (closeStones ? CloseStone : 1);

        static HillActivityLayer active;
        public static Vector3 CompanyPosition(int index) => active != null && active.firmAt != null && index >= 0 && index < active.firmAt.Length ? active.firmAt[index] : Vector3.zero;
        /// <summary>The middle of a company's stone.</summary>
        public static Vector3 CompanyHalo(int index) => active != null && active.stoneAt != null && index >= 0 && index < active.stoneAt.Length ? active.stoneAt[index] : CompanyPosition(index);
        /// <summary>A stored firm's stone and the room round it, land-local; false when the shown year has no stone for it.
        /// Matched by ticker, else name (CompanyLives.Matches).</summary>
        public static bool OwnerCircle(CompanyLives.Life life, out Vector3 center, out float radius)
        {
            center = default; radius = 0;
            if (active?.stoneAt == null || life == null) return false;
            var towers = active.snapshot.Land.Towers;
            for (int f = 0; f < towers.Length && f < active.stoneAt.Length; f++)
                if (CompanyLives.Matches(towers[f].Ticker, towers[f].Name, life)) { center = active.stoneAt[f]; radius = active.stoneSize[f] * 1.6f; return true; }
            return false;
        }
        public static Vector3[] Positions { get; private set; }
        public static CorporateCompetition Competition { get; private set; }
        public static Vector3 Position(int i) => Positions != null && i * Subgroups < Positions.Length ? Positions[i * Subgroups] : HillLandscapeLayer.Current.People[i];

        /// <summary>One place's money to one market.</summary>
        struct Flow { public int Home, Market; public double Amount; }

        readonly Cut cut = new Cut { Fill = .42f };
        readonly Bands roads = new Bands();
        CutPiece people, stones, lit, ring, rivers, bar;
        Vector3[] firmAt, stoneAt;
        float[] stoneSize;
        /// <summary>By group and market: the year's dollars and the share of them spent from a fear.</summary>
        double[][] spent;
        float[][] feared;
        double[] marketSpent, marketFear;
        readonly List<Flow> flows = new List<Flow>();
        readonly List<int> largest = new List<int>();
        readonly Dictionary<int, int> flowAt = new Dictionary<int, int>();
        readonly HashSet<int> chosenPairs = new HashSet<int>();
        /// <summary>By home: where the drawn roads' spenders live (summed, weighted by dollars).</summary>
        readonly Dictionary<int, (Vector3 At, double Weight)> homes = new Dictionary<int, (Vector3, double)>();
        readonly List<HillLabel> firmNames = new List<HillLabel>(), marketNames = new List<HillLabel>();
        readonly object marketOwner = new object();
        readonly List<HillLabel> groupNames = new List<HillLabel>(3);
        readonly object groupOwner = new object();
        /// <summary>The group whose markets are named now (-1: none).</summary>
        int groupNamed = -1;
        Transform caption;
        TextMeshPro captionText, captionNote;
        Material captionMaterial;
        CameraRig eye;
        double eliteShare;
        double[] eliteClaim;
        LandSnapshot snapshot;
        HillLandscape land;
        PlayerMindProgram programSeen;
        int version = -1, selection = -2, peopleHover = -2, peopleGroup = -2, litFirm = -2, litIndustry = -2, ringIndustry = -2, riversFor = -2;
        bool ringSelected, marketsShown, closeStones;
        /// <summary>Which companies are named now, as bits: in full, and by ticker.</summary>
        long namedFull = -1, namedTicker = -1;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            active = this;
            EconomyStage.Land().Place(transform);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (HillLandscapeLayer.Current == null || LandService.Current == null) return;
            if (snapshot != LandService.Current || land != HillLandscapeLayer.Current)
            {
                if (!HillRebuilds.Take()) return;
                Build();
            }
            if (land == null) return;
            var program = Program;
            if (program != programSeen || version != (program?.Revision ?? -1) || selection != EconomyState.SelectedPlayer)
            {
                programSeen = program; version = program?.Revision ?? -1; selection = EconomyState.SelectedPlayer;
                Competition.Update(program);
                Spending();
                peopleHover = riversFor = -2;
                namedFull = namedTicker = -1;
            }

            int hover = HillLandscapeLayer.HoverPlayer;
            int focusPlayer = selection >= 0 ? selection : hover;
            int focusIndustry = focusPlayer >= 0 ? land.IndustryOf[focusPlayer] : HillExplorer.Industry >= 0 ? HillExplorer.Industry : HillLandscapeLayer.HoverIndustry;
            int group = HillExplorer.Depth >= 3 ? HillExplorer.Group : -1;
            if (hover != peopleHover || group != peopleGroup) { peopleHover = hover; peopleGroup = group; People(); }
            bool close = rig.Goal.Distance < CloseDistance;
            if (HillExplorer.Company != litFirm || focusIndustry != litIndustry || close != closeStones)
            {
                litFirm = HillExplorer.Company; litIndustry = focusIndustry; closeStones = close;
                Stones();
                namedFull = namedTicker = -1;
            }
            bool chosenIndustry = focusIndustry >= 0 && (focusPlayer >= 0 || HillExplorer.Industry == focusIndustry);
            // a chosen company is lit itself and seen close: no ring cuts round it
            int ringed = HillExplorer.Company >= 0 && focusPlayer < 0 ? -1 : focusIndustry;
            if (ringed != ringIndustry || chosenIndustry != ringSelected) { ringIndustry = ringed; ringSelected = chosenIndustry; Ring(); }

            string view = LandView.PresetId;
            people.Follow(Part.Markers);
            stones.Follow(Part.Halos);
            lit.Follow(Part.HalosLit);
            ring.Follow(Part.Ring);
            bool shown = EconomyEmphasis.Get(Part.Rivers) > .07f;
            if (shown && riversFor != focusPlayer && HillRebuilds.Take()) { riversFor = focusPlayer; Rivers(focusPlayer); }
            rivers.Follow(Part.Rivers);

            // the year's split of household spending and the large markets' names, in the rivers' own view
            bool own = view == "rivers";
            eye = rig;
            caption.gameObject.SetActive(own);
            // every large market's name, or, with a group chosen, the three it spends most at
            bool named = own && focusPlayer < 0;
            if (named != marketsShown) { marketsShown = named; if (named) HillLabels.Set(marketOwner, marketNames); else HillLabels.Clear(marketOwner); }
            int of = own && selection >= 0 ? selection : -1;
            if (of != groupNamed) { groupNamed = of; NameGroupMarkets(of); }
            NameFirms(view, rig, focusIndustry);
        }

        // after the camera has moved, so that the caption does not trail it
        void LateUpdate()
        {
            if (eye == null || caption == null || !caption.gameObject.activeSelf) return;
            // with a group chosen it stands under the top edge, between the panels and clear of that group's roads
            bool one = EconomyState.SelectedPlayer >= 0;
            // the tour stands an upright picture higher and a wide one further right: there its words go with the roads
            bool tour = GraphRoot.Instance.TourActive;
            Stand(caption, eye, one ? .56f : tour ? .77f : .735f, one ? .84f : .65f, tour ? .9f : .78f, CaptionDistance);
        }

        /// <summary>
        /// A caption of the money views stands on one place of the screen (shares of it from the lower left, on an upright
        /// screen in the sky over the land), so that no panel and no narrow window cuts it off. It is drawn as large as it
        /// would be <paramref name="drawnAt"/> away, smaller on an upright screen, whose width is short. In a headset nothing
        /// may hang from the eyes: there it stays where it was laid in the land.
        /// </summary>
        internal static void Stand(Transform caption, CameraRig rig, float x, float y, float upright, float drawnAt)
        {
            Camera cam = rig.Cam;
            caption.rotation = cam.transform.rotation;
            if (PointerInput.IsXr)
            {
                caption.localScale = Vector3.one * Mathf.Max(.5f, Vector3.Distance(cam.transform.position, caption.position) / drawnAt);
                return;
            }
            // nearer than the land, which would else cut into the bar
            float away = rig.Pose.Distance * .35f;
            bool narrow = ScreenLayout.IsPortrait;
            caption.position = cam.ViewportToWorldPoint(new Vector3(narrow ? .5f : x, narrow ? upright : y, away));
            caption.localScale = Vector3.one * (away / drawnAt * (narrow ? .75f : 1));
        }

        /// <summary>The running scenario, when it was built for the shown year's cohorts (else the census stands).</summary>
        PlayerMindProgram Program => PlayerMindProgram.Active != null && snapshot != null && PlayerMindProgram.Active.Players.Length == snapshot.Players.Players.Length ? PlayerMindProgram.Active : null;

        void Build()
        {
            snapshot = LandService.Current; land = HillLandscapeLayer.Current;
            if (people == null) Make();
            Competition = new CorporateCompetition(snapshot);
            Positions = new Vector3[land.People.Length * Subgroups];
            for (int p = 0; p < Positions.Length; p++) Positions[p] = land.People[p / Subgroups];
            Seats();
            var circuit = LandService.Model.Data.Circuit;
            // The top 1%'s share of corporate equity (DFA, the shown year) of the domestic part of each firm's market value: what
            // the elite owners of it hold (a portfolio proxy, not the firm's register).
            eliteShare = Math.Max(0, Math.Min(1, Data.EconomyData.Keyed(circuit?.GroupEquityHistory, "top1").At(snapshot.Year)));
            double domestic = 1 - Math.Max(0, Math.Min(1, circuit?.ForeignEquityShare ?? 0));
            var towers = snapshot.Land.Towers;
            eliteClaim = new double[towers.Length];
            for (int f = 0; f < towers.Length; f++) eliteClaim[f] = Math.Max(0, towers[f].MarketCap) * domestic * eliteShare;
            // cut and named anew by this same frame's Tick
            programSeen = null; version = -2;
            peopleHover = peopleGroup = litFirm = litIndustry = ringIndustry = riversFor = -2;
            namedFull = namedTicker = -1;
            HillLabels.Clear(this);
            HillLabels.Clear(marketOwner);
            HillLabels.Clear(groupOwner);
            groupNamed = -1;
            marketsShown = false;
        }

        void Make()
        {
            people = new CutPiece(transform, "Groups of households");
            stones = new CutPiece(transform, "Companies");
            lit = new CutPiece(transform, "Companies looked at");
            ring = new CutPiece(transform, "Hill looked at");
            rivers = new CutPiece(transform, "Spending");
            caption = new GameObject("Rivers caption").transform; caption.SetParent(transform, false);
            bar = new CutPiece(caption, "Rivers caption bar");
            captionText = Words(Vector3.up * 3.4f, 1.1f, new Color(.95f, .97f, 1));
            captionNote = Words(Vector3.down * 3.8f, .85f, new Color(.84f, .88f, .94f));
            caption.gameObject.SetActive(false);
        }

        /// <summary>A line of the caption, drawn over the land it stands in front of.</summary>
        TextMeshPro Words(Vector3 at, float size, Color color)
        {
            var t = new GameObject("Rivers caption words").AddComponent<TextMeshPro>();
            t.transform.SetParent(caption, false);
            t.transform.localPosition = at; t.transform.localScale = Vector3.one * size;
            t.fontSize = 24; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(60, 10); t.color = color; t.text = " ";
            if (captionMaterial == null && t.fontSharedMaterial != null)
            {
                captionMaterial = new Material(t.fontSharedMaterial) { renderQueue = 3320 };
                captionMaterial.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            }
            if (captionMaterial != null) t.fontSharedMaterial = captionMaterial;
            return t;
        }

        /// <summary>The companies' places: each hill's in a row along its ridge, the most valuable nearest the year shown.</summary>
        void Seats()
        {
            var towers = snapshot.Land.Towers;
            firmAt = new Vector3[towers.Length]; stoneAt = new Vector3[towers.Length]; stoneSize = new float[towers.Length];
            double most = 1;
            foreach (var t in towers) most = Math.Max(most, t.MarketCap);
            var order = new List<int>();
            for (int f = 0; f < towers.Length; f++) order.Add(f);
            order.Sort((a, b) => towers[b].MarketCap.CompareTo(towers[a].MarketCap));
            var back = new float[land.Hills.Length];
            var count = new int[land.Hills.Length];
            foreach (int f in order)
            {
                int j = towers[f].Industry; var hill = land.Hills[j];
                float r = Mathf.Max(LeastStone, LargestStone * Mathf.Sqrt((float)(Math.Max(0, towers[f].MarketCap) / most)));
                int k = count[j]++;
                back[j] += k == 0 ? r + .6f : r * 1.5f + .6f;
                float x = hill.Center.x + (k == 0 ? 0 : (k % 2 == 1 ? -1 : 1) * r * .7f), z = land.CrestZ - back[j];
                firmAt[f] = new Vector3(x, land.Footing(j, x, z), z);
                stoneAt[f] = firmAt[f] + Vector3.up * r * 1.15f;
                stoneSize[f] = r;
            }
        }

        /// <summary>A small stone for each group of households; the one chosen or pointed at is white.</summary>
        void People()
        {
            cut.Clear();
            var players = snapshot.Players.Players;
            for (int p = 0; p < players.Length; p++)
            {
                // the group the explorer has opened shows its members in its place
                if (p == peopleGroup) continue;
                bool chosen = p == selection || p == peopleHover;
                Color c = land.Cloud[p] || players[p].Group == Group.Owners ? Gold : Blue;
                if (chosen) c = White;
                else if (selection >= 0) c *= .55f;
                c.a = 1;
                float r = Mathf.Min(2.1f, .75f + .16f * Mathf.Sqrt(Mathf.Max(1, players[p].Adults.Length)));
                if (chosen) r *= 1.5f;
                // the chosen one rises over its neighbours, which would else stand before it
                cut.Stone(land.People[p] + Vector3.up * r * (chosen ? 2.4f : 1.15f), r, c);
            }
            cut.Into(people.Mesh, 2000);
        }

        /// <summary>The companies' stones: those of the chosen company and of the sector looked at stand apart, lit.</summary>
        void Stones()
        {
            var towers = snapshot.Land.Towers;
            for (int pass = 0; pass < 2; pass++)
            {
                cut.Clear();
                for (int f = 0; f < towers.Length; f++)
                {
                    bool chosen = f == litFirm, related = towers[f].Industry == litIndustry;
                    if ((chosen || related) != (pass == 1)) continue;
                    cut.Stone(stoneAt[f], DrawnStone(f), chosen ? Color.Lerp(Gold, White, .7f) : pass == 1 ? Color.Lerp(Gold, White, .3f) : Gold);
                }
                cut.Into(pass == 0 ? stones.Mesh : lit.Mesh, 2000);
            }
        }

        /// <summary>A white ring of cut plates over the summit of the sector looked at.</summary>
        void Ring()
        {
            cut.Clear();
            if (ringIndustry >= 0 && land.Hills[ringIndustry].Tier > 0)
            {
                var hill = land.Hills[ringIndustry];
                float r = 2 + hill.Width * .3f;
                cut.Ring(hill.Summit + Vector3.up * .8f, r * .82f, r, 14, 0, Mathf.PI * 2, .12f, ringSelected ? .7f : .35f, White);
            }
            cut.Into(ring.Mesh, 2000);
        }

        /// <summary>The year's spending by group and market, and how much of each purchase is made from a fear.</summary>
        void Spending()
        {
            var capture = ValueCapture.Get(); var data = LandService.Model.Data; var players = snapshot.Players.Players; int n = land.Hills.Length;
            spent = new double[players.Length][]; feared = new float[players.Length][];
            marketSpent = new double[n]; marketFear = new double[n];
            for (int i = 0; i < players.Length; i++)
            {
                var state = programSeen?.Players[i];
                spent[i] = (double[])Competition.Budget(i, state).Clone();
                var spend = (IReadOnlyList<double>)state?.Category ?? players[i].Category;
                feared[i] = new float[n];
                for (int h = 0; h < n; h++)
                {
                    if (spent[i][h] <= 0) continue;
                    feared[i][h] = Mathf.Clamp01((float)(capture != null ? capture.FearOfPurchase(spend, h, data) : state?.Fear ?? players[i].Fear));
                    marketSpent[h] += spent[i][h];
                    marketFear[h] += spent[i][h] * feared[i][h];
                }
            }
            largest.Clear();
            for (int h = 0; h < n; h++) if (land.Hills[h].Tier > 0 && marketSpent[h] > 0) largest.Add(h);
            largest.Sort((a, b) => marketSpent[b].CompareTo(marketSpent[a]));
            marketNames.Clear();
            for (int k = 0; k < largest.Count && k < NamedMarkets; k++)
            {
                int h = largest[k];
                marketNames.Add(MarketName(h, data.Industries[h].Name, marketSpent[h] - marketFear[h], marketFear[h], k));
            }
            marketsShown = false;
            HillLabels.Clear(marketOwner);
            groupNamed = -1;
            HillLabels.Clear(groupOwner);
        }

        /// <summary>The names of the three markets a chosen group spends most at, away from its own hill, with what it spends
        /// there toward a want and from a fear; none for no group (-1).</summary>
        void NameGroupMarkets(int group)
        {
            groupNames.Clear();
            if (group >= 0 && group < spent.Length)
            {
                var data = LandService.Model.Data;
                int home = land.Cloud[group] ? Above : land.IndustryOf[group];
                var order = new List<int>();
                for (int h = 0; h < land.Hills.Length; h++) if (h != home && land.Hills[h].Tier > 0 && spent[group][h] > 0) order.Add(h);
                order.Sort((a, b) => spent[group][b].CompareTo(spent[group][a]));
                for (int k = 0; k < order.Count && k < 3; k++)
                {
                    int h = order[k];
                    double fear = spent[group][h] * feared[group][h];
                    groupNames.Add(MarketName(h, data.Industries[h].Name, spent[group][h] - fear, fear, k));
                }
            }
            if (groupNames.Count > 0) HillLabels.Set(groupOwner, groupNames);
            else HillLabels.Clear(groupOwner);
        }

        HillLabel MarketName(int h, string name, double want, double fear, int k) => new HillLabel
        {
            Text = name + "\n<color=#FF6A9A>" + LandFacts.Money(want) + " want</color> · <color=#6FD0FF>" + LandFacts.Money(fear) + " fear</color>",
            At = land.Market(h) + Vector3.up * 1.2f,
            Role = LabelRole.Name,
            Rank = 100 - k,
            OnTop = true,
            Plate = Roles.Encoded(Roles.InkBacking),
            PixelOffset = new Vector2(0, -34),
            Fallbacks = new[] { new Vector2(0, 40), new Vector2(0, -74), new Vector2(0, 80), new Vector2(110, 0), new Vector2(-110, 0) }
        };

        /// <summary>Where a group's roads begin. The top 1% float so high that their roads would leave the picture: theirs
        /// begin lower, still above every hill.</summary>
        Vector3 Home(int i)
        {
            Vector3 p = land.People[i];
            if (land.Cloud[i]) p.y -= AboveLowered;
            return p;
        }

        /// <summary>
        /// The rivers: the year's spending from where people live (their hill) to the markets that sell to them, the widest pairs
        /// of a place and a market, each a rose road for what is wanted beside an ice blue one for what is feared, as broad as the
        /// dollars; the large markets have at least one road each. With a group chosen or pointed at, its own roads only, from a
        /// white stone where it lives.
        /// </summary>
        void Rivers(int focused)
        {
            var players = snapshot.Players.Players;
            flows.Clear(); flowAt.Clear(); chosenPairs.Clear();
            double total = 0, fear = 0;
            for (int i = 0; i < players.Length; i++)
            {
                if (focused >= 0 && i != focused) continue;
                int home = land.Cloud[i] ? Above : land.IndustryOf[i];
                for (int h = 0; h < land.Hills.Length; h++)
                {
                    double d = spent[i][h];
                    if (d <= 0) continue;
                    total += d; fear += d * feared[i][h];
                    // a purchase on one's own hill is a step, not a road: it is counted but not drawn
                    if (home == h || land.Hills[h].Tier == 0) continue;
                    int key = Bands.Pair(home, h);
                    if (!flowAt.TryGetValue(key, out int k)) { flowAt[key] = k = flows.Count; flows.Add(new Flow { Home = home, Market = h }); }
                    Flow flow = flows[k]; flow.Amount += d; flows[k] = flow;
                }
            }
            flows.Sort((a, b) => b.Amount.CompareTo(a.Amount));
            for (int k = 0; k < largest.Count && k < NamedMarkets; k++)
                foreach (Flow f in flows)
                    if (f.Market == largest[k]) { chosenPairs.Add(Bands.Pair(f.Home, f.Market)); break; }
            foreach (Flow f in flows)
            {
                if (chosenPairs.Count >= Pairs) break;
                chosenPairs.Add(Bands.Pair(f.Home, f.Market));
            }
            double drawn = 0, most = 0;
            foreach (Flow f in flows)
            {
                if (!chosenPairs.Contains(Bands.Pair(f.Home, f.Market))) continue;
                drawn += f.Amount; most = Math.Max(most, f.Amount);
            }

            roads.Clear();
            homes.Clear();
            for (int i = 0; i < players.Length; i++)
            {
                if (focused >= 0 && i != focused) continue;
                int home = land.Cloud[i] ? Above : land.IndustryOf[i];
                for (int h = 0; h < land.Hills.Length; h++)
                {
                    double d = spent[i][h];
                    int key = Bands.Pair(home, h);
                    if (d <= 0 || !chosenPairs.Contains(key)) continue;
                    Vector3 from = Home(i) + Vector3.up * 1.2f, to = land.Market(h) + Vector3.up * .8f;
                    roads.Add(key, 0, from, to, d * (1 - feared[i][h]), Want);
                    roads.Add(key, 1, from, to, d * feared[i][h], Fear);
                    homes.TryGetValue(home, out (Vector3 At, double Weight) lived);
                    homes[home] = (lived.At + Home(i) * (float)d, lived.Weight + d);
                }
            }

            var look = Bands.Look.Usual;
            look.Most = 2 * Pairs; look.Widest = 4.2f; look.Narrowest = .8f; look.Rise = 2; look.Arch = .08f;
            // a pair's two roads together are as broad as the widest may be
            look.Of = most * .7;
            cut.Clear();
            roads.Fill(cut, land, look);
            // where the roads begin: the people who spend
            if (focused >= 0) cut.Stone(Home(focused) + Vector3.up * 2, 1.6f, White);
            else
                foreach (var lived in homes.Values)
                    cut.Stone(lived.At / (float)lived.Weight + Vector3.up * 2, 1.7f, Blue);
            cut.Into(rivers.Mesh, 2000);

            int desire = total > 0 ? (int)Math.Round(100 * (1 - fear / total)) : 50;
            var capture = ValueCapture.Get();
            captionText.text = "<color=#FF6A9A>want " + desire + "%</color> · <color=#6FD0FF>fear " + (100 - desire) + "%</color>";
            captionNote.text = (focused >= 0 ? "of this group's spending in " : "of household spending in ") + snapshot.Year + ", " + LandFacts.Money(total) + " a year, " +
                (capture != null && capture.Judged ? "judged by the AI model Jev" : "by spending category, assumed") +
                "\nthe " + chosenPairs.Count + " widest roads carry " + (total > 0 ? (int)Math.Round(100 * drawn / total) : 0) + " of 100 dollars";
            cut.Clear();
            float half = 16, split = -half + 2 * half * desire / 100f;
            cut.Quad(new Vector3(-half, -.9f, 0), new Vector3(split - .2f, -.9f, 0), new Vector3(split - .2f, .9f, 0), new Vector3(-half, .9f, 0), Want, .5f);
            cut.Quad(new Vector3(split + .2f, -.9f, 0), new Vector3(half, -.9f, 0), new Vector3(half, .9f, 0), new Vector3(split + .2f, .9f, 0), Fear, .5f);
            cut.Into(bar.Mesh, 2000);
            bar.Look(1, 1.3f, Cut.Undimmed);
            // where it lies in a headset: over the wake on the valley side
            caption.localPosition = new Vector3(60, 40, land.CrestZ - 60);
        }

        /// <summary>
        /// The companies' words: the chosen one's in full and no other's; with none chosen, those of the sector looked at by
        /// their ticker, or in full from close up, as those the camera stands near. Named only where their stones show; set only
        /// when who is named changes.
        /// </summary>
        void NameFirms(string view, CameraRig rig, int focusIndustry)
        {
            long full = 0, ticker = 0;
            bool quiet = EconomyViews.Focused(view) || PersonFocus.IsView(view) || Mathf.Max(EconomyEmphasis.Get(Part.Halos), EconomyEmphasis.Get(Part.HalosLit)) <= .07f;
            var towers = snapshot.Land.Towers;
            int lod = rig.Pose.Distance < 100 ? 1 : 0;
            if (!quiet)
                for (int f = 0; f < towers.Length && f < 63; f++)
                {
                    bool chosen = HillExplorer.Company == f, related = towers[f].Industry == focusIndustry;
                    // with a company chosen, its words stand alone: a neighbour's ticker would seem to be its name
                    if (HillExplorer.Company >= 0 && !chosen) continue;
                    bool near = lod >= 1 && Vector3.Distance(rig.Pose.Target, EconomyStage.Land().World(firmAt[f])) < 60;
                    if (chosen || near || related && lod >= 1) full |= 1L << f;
                    else if (related) ticker |= 1L << f;
                }
            if (full == namedFull && ticker == namedTicker) return;
            namedFull = full; namedTicker = ticker;
            firmNames.Clear();
            for (int f = 0; f < towers.Length && f < 63; f++)
            {
                bool words = (full & 1L << f) != 0;
                if (!words && (ticker & 1L << f) == 0) continue;
                var t = towers[f];
                string symbol = string.IsNullOrWhiteSpace(t.Ticker) ? t.Name.Substring(0, Math.Min(3, t.Name.Length)).ToUpperInvariant() : t.Ticker;
                bool chosen = f == HillExplorer.Company;
                firmNames.Add(new HillLabel
                {
                    Text = words ? FirmText(f) : "<b>" + symbol + "</b>",
                    At = stoneAt[f] + Vector3.up * DrawnStone(f) * 1.3f,
                    // the chosen company's words are placed before any other, so they are never dropped in a crowd
                    Role = chosen ? LabelRole.Title : words ? LabelRole.Value : LabelRole.Name,
                    SizePx = 14,
                    Rank = (float)t.MarketCap + (chosen ? 1e7f : 0),
                    OnTop = true,
                    Plate = Roles.Encoded(Roles.InkBacking),
                    PixelOffset = new Vector2(0, words ? 40 : 12),
                    // a ticker moves a little or not at all: farther away it stands on another hill
                    Fallbacks = words ? new[] { new Vector2(0, -60), new Vector2(190, 0), new Vector2(-190, 0), new Vector2(0, 110), new Vector2(0, -130) }
                        : new[] { new Vector2(0, -26), new Vector2(28, 0), new Vector2(-28, 0) }
                });
            }
            HillLabels.Set(this, firmNames);
        }

        string FirmText(int f)
        {
            var t = snapshot.Land.Towers[f];
            string s = "<b>" + t.Name + "</b>";
            if (t.Revenue > 0) s += "\nrevenue " + LandFacts.Money(t.Revenue) + " · profit " + LandFacts.Money(t.NetIncome) + " (" + LandFacts.Percent(t.NetIncome / t.Revenue) + ")";
            if (t.NetIncome > 0) s += "\nmarket value " + LandFacts.Money(t.MarketCap) + " = " + (t.MarketCap / t.NetIncome).ToString("F0", LandFacts.Ci) + " years of today's profit";
            else s += "\nmarket value " + LandFacts.Money(t.MarketCap);
            if (eliteClaim != null && f < eliteClaim.Length && eliteClaim[f] > 0)
                s += "\ninner circle: the top 1% hold ≈ " + LandFacts.Money(eliteClaim[f]) + " (" + LandFacts.Percent(eliteShare) + " of US-held equity)";
            return s + "\nscenario household demand " + LandFacts.Money(Competition.FirmReceipts[f]);
        }

        void OnDestroy()
        {
            HillLabels.Clear(this);
            HillLabels.Clear(marketOwner);
            HillLabels.Clear(groupOwner);
            groupNamed = -1;
            foreach (var piece in new[] { people, stones, lit, ring, rivers, bar })
                if (piece != null) Destroy(piece.Mesh);
            if (captionMaterial) Destroy(captionMaterial);
            Positions = null; Competition = null; active = null;
        }
    }
}
