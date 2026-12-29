using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;

namespace Why.Economy.Layers
{
    /// <summary>Where the viewer stands (land-local), published for the "you" view's camera.</summary>
    public static class YouFocus
    {
        public static Vector3 Place { get; internal set; } = new Vector3(60, 14, -6);
        public static bool Ready { get; internal set; }
        /// <summary>Incremented whenever the viewer's place moves.</summary>
        public static int Version { get; internal set; }
    }

    /// <summary>
    /// The viewer on the hill (view "you"; the reading is <see cref="YouModel"/>, the household is told to the "You"
    /// panel through <see cref="YouState"/>): a bright figure at the viewer's rung on the hill of the industry they work
    /// in (the valley floor without one), the same placement the simulated people get; their spending's roads of cut plates
    /// to the markets it reaches, split ice / rose by what is sold by fear; the share of all wages and owners' income that goes
    /// to people ranked above them (gold, up) and below (blue, down), the population's distribution standing in for their
    /// own money's; a cushion ring around the feet (gold for the years of spending the net worth covers, the home counted;
    /// a full turn is ten); and where people like them were a decade later, on a ruler of the fifths beside the figure: a
    /// labelled step for each fifth they reached, each joined to the figure by a white road as broad as the share who
    /// ended there, its plates coming apart toward what may come (white whichever way it went, so gold and rose keep the
    /// meanings the view's key gives them). The words stand on plates in front of the land, clear of one another. A reading
    /// of the model, not advice.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillYouLayer : GraphLayer
    {
        public override int Order => 62;
        enum Part { Figure, Rivers, Flow, Futures, Count }
        /// <summary>Each part's emphasis key, by <see cref="Part"/>: its alpha in every view is the emphasis table's
        /// (EmphasisTable: full in this view, absent elsewhere), and its meshes carry the key's highlight ids.</summary>
        static readonly int[] Keys = EconomyEmphasis.Keys("you", "figure", "rivers", "flow", "futures");
        static float Id(Part part) => EconomyEmphasis.Id(Keys[(int)part]);
        static readonly Color Gold = EconomyStyle.Capital, Rose = EconomyStyle.Desire, Ice = EconomyStyle.Fear,
            Blue = EconomyStyle.Wages, White = new Color(1, .97f, .92f), Steel = EconomyStyle.Government;
        /// <summary>How much of the way from the view's eye to its place a word is drawn: the same place on screen, in front
        /// of the land and the roads that stand before it.</summary>
        const float Near = .55f;
        readonly List<(CutPiece piece, Part part)> pieces = new List<(CutPiece, Part)>();
        /// <summary>Each word, on which side of its point it stands (-1 ends there, 0 centred, 1 starts there), and its plate.</summary>
        readonly List<(TextMeshPro text, int side, Transform plate)> labels = new List<(TextMeshPro, int, Transform)>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly Strand strand = new Strand { Plate = 2.2f, Gap = .45f, Speed = .5f, Light = .5f, Rim = .45f };
        readonly WorldLabelPlates plates = new WorldLabelPlates("You plate", .9f, 3295, 3296);
        /// <summary>The way the view's eye looks and its right and up (land-local): the roads turn their flat sides to it.</summary>
        Quaternion look = Quaternion.identity;
        LandSnapshot snapshot; HillLandscape land; YouModel model; GameObject content;
        Head viewer; CutPiece feet;
        int version = -1, mobilityYear = -1;
        /// <summary>The room the words were set for (<see cref="UI.YouPanel.Room"/>): upright, as much larger and fewer.</summary>
        Vector2 room;
        bool Upright => room.y > room.x;
        bool checkedModel;
        float clock;

        public override void Prepare(GraphContext ctx) { }
        public override void Upload(GraphContext ctx) { EconomyStage.Land().Place(transform); }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (HillLandscapeLayer.Current == null || LandService.Current == null || LandService.Model?.Lives == null) return;
            if (HillLandscapeLayer.Current.Source != LandService.Current) return;
            if (snapshot != LandService.Current || land != HillLandscapeLayer.Current)
            {
                if (!HillRebuilds.Take()) return;
                snapshot = LandService.Current; land = HillLandscapeLayer.Current;
                model = YouModel.Build(LandService.Model.Lives, snapshot.Year); version = -1; checkedModel = false;
            }
            int mobility = HillMobilityLayer.Shown?.Year ?? -1;
            if (version != YouState.Version || mobility != mobilityYear || room != UI.YouPanel.Room)
            {
                if (!HillRebuilds.Take()) return;
                version = YouState.Version; mobilityYear = mobility; room = UI.YouPanel.Room; Build();
            }
            if (content == null) return;
            bool on = LandView.PresetId == "you";
            content.SetActive(on); if (!on) return;
            foreach (var e in pieces) e.piece.Follow(Keys[(int)e.part]);
            clock = (float)FlowClock.Seconds;   // the flow clock: the figure breathes at a frozen year, alike in every capture
            // the figure breathes under the bloom: brighter, it would wash its gold cushion and the labels around it to white
            if (viewer != null)
            {
                float there = EconomyEmphasis.Get(Keys[(int)Part.Figure]);
                viewer.Alpha = there;
                viewer.Bright = 1 + .25f * Mathf.Sin(clock * 2.2f);
                viewer.Tick();
                feet.Look(there, 1, Id(Part.Figure));
            }
            // upright the opened sheet stands over the lower words, on a wide screen the tour's card over some beside it: one that
            // would be cut waits
            float sheet = UI.YouPanel.Sheet > 0 ? Screen.height - UI.YouPanel.Sheet : 0;
            bool card = !Upright && GraphRoot.Instance.TourActive;
            foreach (var (text, _, plate) in labels)
            {
                text.transform.rotation = rig.Cam.transform.rotation;
                Vector2 at = rig.Cam.WorldToScreenPoint(plate.position), half = (Vector2)plate.lossyScale * (rig.PixelsPerUnit(plate.position) * .5f);
                text.gameObject.SetActive((sheet == 0 || at.y - half.y >= sheet) && !(card && ctx.Labels.UnderHud(new Rect(at - half, 2 * half))));
            }
        }

        void Build()
        {
            Clear();
            if (model == null || land == null) return;
            var data = LandService.Model.Data; var you = YouState.Inputs; var capture = ValueCapture.Get(); var mobility = HillMobilityLayer.Shown;
            if (mobility != null && mobility.Year != snapshot.Year) mobility = null;
            if (!checkedModel && mobility != null)
            {
                checkedModel = true;
                foreach (string problem in model.Problems(data, capture, mobility)) Debug.LogError("[Why] You check failed: " + problem);
            }
            var r = model.Read(you, data, capture, mobility);
            YouState.ReadingInputs = you; YouState.Reading = r;
            content = new GameObject("You"); content.transform.SetParent(transform, false);
            int hill = you.Industry >= 0 && you.Industry < land.Hills.Length ? you.Industry : -1;
            // at the height of its rung, just before the crest's face: on the hill itself, the crest's bulge stood before the head
            // and before the roads that leave it
            Vector3 at = land.Rung(snapshot.Year, hill, (float)r.IncomeRank, you.Owner, land.CrestZ, .7f);
            at.z = land.CrestZ + 1.5f;
            YouFocus.Place = at; YouFocus.Ready = true; YouFocus.Version++;
            HillPresets.RefreshYouView();
            // the view looks back from the future: its screen right, so the ruler stands beside the figure, not toward the eye
            var pose = HillPresets.You().Pose();
            look = Quaternion.Euler(pose.Pitch, pose.Yaw - EconomyStage.Land().Yaw, 0);
            Vector3 right = Quaternion.Euler(0, pose.Yaw - EconomyStage.Land().Yaw, 0) * Vector3.right;
            strand.Face = Vector3.up * .3f - look * Vector3.forward;
            Figure(at, r, hill >= 0 && land.Hills[hill].Tier > 0, you.Owner, right); Futures(at, r, right); Flow(at, r); Rivers(at, r, capture, data);
            Arrange(EconomyStage.Land().Local(pose.Target) - look * Vector3.forward * pose.Distance);
        }

        /// <summary>How high the viewer's head stands (land units); the cushion ring under it is as wide.</summary>
        const float HeadHigh = 6;

        /// <summary>How far right of the brow the ruler of what may come stands.</summary>
        const float RulerAway = 7.5f;

        /// <summary>The cushion ring's full turn, in years of spending.</summary>
        const int CushionYears = 10;

        /// <summary>The viewer: a bright figure with the cushion ring at the feet and their place in words, stacked above
        /// and to the left of the figure (the ruler of futures stands to its right).</summary>
        void Figure(Vector3 at, YouModel.Result r, bool onHill, bool owner, Vector3 right)
        {
            // a head, looking toward the ruler of what may come, a little toward whoever looks
            HeadShape shape = HeadShapes.Get(HeadShapes.Anyone);
            float size = HeadHigh / (shape.Top - shape.Foot);
            Vector3 faces = right * .85f + Vector3.Cross(Vector3.up, right) * .55f;
            viewer = new Head(content.transform, HeadShapes.Anyone, PeoplesData.Blue, 3300, "You") { Run = .6f, MindBright = .6f };
            viewer.Place(at + Vector3.up * (.2f - shape.Foot * size), Quaternion.LookRotation(faces), size);
            viewer.Shown = true;
            // The cushion: ten plates round the feet, one a year of spending (net worth with the home, so it is not held to
            // the model's three years of financial assets); as much of them gold as is there.
            float share = Mathf.Clamp01((float)(r.Cushion / CushionYears));
            var cut = new Cut();
            Vector3 on = at + Vector3.up * .06f;
            for (int k = 0; k < CushionYears; k++)
            {
                float a = -Mathf.PI * .5f + k * Mathf.PI * 2 / CushionYears, step = Mathf.PI * 2 / CushionYears;
                float full = Mathf.Clamp01(share * CushionYears - k);
                cut.Ring(on, HeadHigh * .4f, HeadHigh * .5f, 1, a, a + step, .06f, .08f, new Color(.17f, .22f, .30f));
                if (full > 0) cut.Ring(on + Vector3.up * .05f, HeadHigh * .4f, HeadHigh * .5f, 1, a + .06f * step, a + step * (.06f + .88f * full), 0, .12f, new Color(.62f, .34f, .03f));
            }

            feet = new CutPiece(content.transform, "Cushion");
            owned.Add(feet.Mesh);
            cut.Into(feet.Mesh, 600);
            // upright in two short lines, which end under the ruler: the steps' words beside it have their column to themselves;
            // the panel's reading has the rest
            if (Upright)
            {
                Vector3 under = Brow() + right * RulerAway; under.y = at.y - 4;
                Label("<b>YOU</b> · " + Ordinal(r.IncomeRank) + " percentile of income\ngold ring: cushion " + r.Cushion.ToString("0.0", LandFacts.Ci) + " years",
                      under, .25f, White, -1);
                return;
            }

            string years = r.YearsToIndependence == 0 ? "already there" : double.IsNaN(r.YearsToIndependence) ? "not within a century" : "about " + r.YearsToIndependence.ToString("0", LandFacts.Ci) + " years away";
            // under the head: above, it lay over the ends of the roads that leave the brow; beside it, under the tour's card
            Label("<b>YOU</b> · " + Ordinal(r.IncomeRank) + " percentile of household income · " + Ordinal(r.WealthRank) + " of net worth" +
                  "\n<size=90%>" + Rung(r.IncomeRank, onHill, owner) + " · cushion: " + r.Cushion.ToString("0.0", LandFacts.Ci) + " years of spending, home included" +
                  "\nthe gold ring under your head: one turn is ten years" +
                  "\nindependence: " + PersonLife.Money(r.Independence) + ", " + years + "</size>",
                  at + Vector3.down * 7, .25f, White);
        }

        /// <summary>The viewer's brow, where what leaves their mind begins.</summary>
        Vector3 Brow() => transform.InverseTransformPoint(viewer.World(HeadShapes.Get(HeadShapes.Anyone).Brow));

        /// <summary>How far a spending road runs toward its market.</summary>
        const float RoadReach = 17;

        /// <summary>The spending's roads: toward the markets of the industries the neighbors' mix first pays, split by fear.</summary>
        void Rivers(Vector3 at, YouModel.Result r, ValueCapture capture, Data.EconomyData data)
        {
            if (capture == null || r.Spending <= 0) return;
            var cut = new Cut { Fill = .45f }; int n = land.Hills.Length;
            var spend = new double[n]; var fear = new double[n];
            for (int c = 0; c < 6; c++)
                for (int j = 0; j < n; j++)
                {
                    double d = r.Spending * r.Mix[c] * capture.CategorySeller[c][j];
                    spend[j] += d; fear[j] += d * capture.SoldFear[c][j];
                }
            var order = new List<int>(); for (int j = 0; j < n; j++) if (spend[j] > r.Spending * .03) order.Add(j);
            order.Sort((a, c) => spend[c].CompareTo(spend[a]));
            for (int k = 0; k < order.Count && k < 5; k++)
            {
                int j = order[k]; float f = (float)(fear[j] / Math.Max(1e-9, spend[j]));
                // an arc through the air to the market (hugging the ground, roads zigzag over every ridge between)
                Vector3 start = Brow(), end = land.Market(j) + Vector3.up * .4f;
                // a road points its way and ends in the picture: run to a far market it passed close by the eye, as broad as a house,
                // and took its name under the title
                end = start + Vector3.ClampMagnitude(end - start, RoadReach);
                float lift = 2 + Vector3.Distance(start, end) * .18f;
                Vector3 On(float t) => Vector3.Lerp(start, end, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * lift;
                float width = .35f + Mathf.Sqrt((float)(spend[j] / Math.Max(1, r.Spending))) * 1.8f;
                Vector3 across = Vector3.Cross(Vector3.up, end - start).normalized;
                // two lanes side by side, ice the part sold by fear, rose the rest
                for (int lane = 0; lane < 2; lane++)
                {
                    float share = lane == 0 ? f : 1 - f, mid = lane == 0 ? -.5f + f * .5f : .5f - share * .5f;
                    if (width * share < .15f) continue;
                    strand.Clear();
                    for (int s = 0; s <= 28; s++) strand.Add(On(s / 28f) + across * (width * mid), width * share, (lane == 0 ? Ice : Rose).linear);
                    strand.Lay(cut, point: true);
                }

                if (k < 3)
                    Label(Upright ? PersonLife.Money(spend[j]) + " a year →\n" + data.Industries[j].Name
                            : PersonLife.Money(spend[j]) + " a year → " + data.Industries[j].Name + " · " + LandFacts.Percent(f) + " sold by fear" + (capture.Judged ? " (Jev)" : ""),
                        // past the road's point, on the side it runs to: the words lie on no road
                        end + (end - start).normalized * .8f, .22f, Color.Lerp(Color.Lerp(Rose, Ice, f), White, .4f),
                        Vector3.Dot(end - start, look * Vector3.right) >= 0 ? 1 : -1);
            }
            Piece(cut, Part.Rivers);
        }

        /// <summary>Of all wages and owners' income in the simulated population, the share that goes to people ranked above
        /// the viewer (gold, uphill toward the summit and the clouds) and below (blue, downhill), as long as their shares;
        /// the viewer's spending is assumed to pay people the way everyone's does.</summary>
        void Flow(Vector3 at, YouModel.Result r)
        {
            var cut = new Cut { Fill = .45f };
            float up = (float)r.Uphill, down = 1 - up;
            // both toward the screen's left (the view looks back from the future), clear of what may come on the right
            Vector3 top = at + new Vector3(3 + 6 * up, 3 + 9 * up, 0), low = at + new Vector3(4 + 6 * down, -3 - 5 * down, 0);
            void Stream(Vector3 a, Vector3 z, Color tone, float width)
            {
                strand.Clear();
                for (int s = 0; s <= 20; s++) { float t = s / 20f; strand.Add(Vector3.Lerp(a, z, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.2f, width, tone.linear); }
                strand.Lay(cut, point: true);
            }
            Stream(at + Vector3.up * 1.2f, top, Gold, .3f + 1.3f * up);
            Stream(at + Vector3.up * .8f, low, Blue, .3f + 1.3f * down);
            Piece(cut, Part.Flow);
            // over the gold stream's head, but never down in the YOU block: near the top of the ladder little goes uphill, the
            // head sinks, and the label printed across the block's lines
            // (how each dollar splits stands in the panel)
            Label("<color=#FFC04A>↑ " + LandFacts.Percent(up) + "</color>" + (Upright ? " of simulated income\ngoes to people above you"
                      : " of all wages and owners' income in the simulated population" +
                        "\ngoes to households ranked above you; your spending is assumed to pay as everyone's does"),
                  new Vector3(top.x, Mathf.Max(top.y + 1.6f, at.y + 8), top.z), .22f, Color.Lerp(Gold, White, .4f));
            Label("<color=#6FB6FF>↓ " + LandFacts.Percent(down) + " downhill</color>", low + Vector3.up * 1.2f, .22f, Color.Lerp(Blue, White, .4f));
        }

        /// <summary>Where adults like the viewer were a decade later, on a local ruler beside the figure (to its right on
        /// screen, at its depth, so the steps read up and down rather than toward the eye): a fifth per step, the viewer's
        /// own level with the chest, and a labelled step for each fifth they reached, joined to the figure by a ribbon as
        /// wide as the share who ended there at one brightness, each share with its 95% range (a climb of two fifths is not
        /// drawn as one; a share under half a percent reads "&lt;1%", without one); the heading above names whom the odds
        /// rest on.</summary>
        void Futures(Vector3 at, YouModel.Result r, Vector3 right)
        {
            if (r.OddsLines == 0) return;
            var cut = new Cut { Fill = .45f };
            // upright the heading is set before the steps, so that they give way to it where the room is short
            if (Upright) Label("<b>TEN YEARS LATER</b>\n" + r.OddsLines + " simulated · ± 95% range", at + right * RulerAway + Vector3.up * 16, .23f, White);
            // the roads leave from the brow, the own fifth level with it
            Vector3 chest = Brow(), ruler = chest + right * RulerAway;
            // the fifths reached, counted from the viewer's own; the steps close up when they span all five fifths
            int low = 0, high = 0;
            for (int q = 0; q < Mobility.Quintiles; q++) if (r.Reached[q] > 0) { low = Mathf.Min(low, q - r.Quintile); high = Mathf.Max(high, q - r.Quintile); }
            float step = Mathf.Min(3.4f, 10.5f / Mathf.Max(1, high - low));
            // a step of the ruler: a short bar across it
            void Bar(Vector3 at_, float half, float thick, Color tone)
            {
                Vector3 x = right * half, y = Vector3.up * thick;
                cut.Quad(at_ - x - y, at_ + x - y, at_ + x + y, at_ - x + y, tone.linear);
            }
            for (int k = 0; k < Mobility.Quintiles; k++)
            {
                // upright the steps' words are set from the top down, so that one that must give way keeps the order
                int q = Upright ? Mobility.Quintiles - 1 - k : k;
                int dq = q - r.Quintile; if (dq < low || dq > high) continue;
                double share = r.Reached[q]; Vector3 to = ruler + Vector3.up * (step * dq);
                // a fifth between those reached that nobody ended in keeps a faint tick, unlabelled
                if (share <= 0) { Bar(to, .3f, .08f, Steel * .7f); continue; }
                // every step white, the figure's own hue, whichever way it went (its label says): gold (the income uphill,
                // the cushion) and rose (the spending on wants) keep the one meaning the view's key gives them
                strand.Clear();
                for (int s = 0; s <= 16; s++)
                {
                    float t = s / 16f, e = t * t * (3 - 2 * t);
                    Vector3 p = Vector3.Lerp(chest, to, t); p.y = Mathf.Lerp(chest.y, to.y, e);
                    strand.Add(p, .3f + 1.8f * (float)share, (White * .85f).linear);
                }
                // what may come lies loose
                strand.Lay(cut, loose: .6f);
                Bar(to, .55f, .13f, White);
                string where = (dq > 0 ? "climbed to the " : dq < 0 ? "fell to the " : "stayed in the ") + Mobility.QuintileNames[q];
                // under half a percent (a line or two of hundreds) would print "0% ±0": a few did end there, so "<1%", and
                // no range, which whole percents cannot give for so few lines
                string odds = share < .005 ? "<1%" : LandFacts.Percent(share) + " ±" + (100 * r.Margin(share)).ToString("0", LandFacts.Ci);
                if (Upright) odds += "</b>\n<b>" + (dq == 0 ? "stayed" : (dq > 0 ? "up " : "down ") + (Math.Abs(dq) == 1 ? "a fifth" : Math.Abs(dq) + " fifths"));
                Label("<b>" + odds + "</b> " + (Upright ? "" : where), to + right * .9f, .22f, White, 1);
            }
            // the ruler: a fifth per step, the viewer's own fifth level with the chest
            strand.Clear();
            strand.Add(ruler + Vector3.up * (step * low - .8f), .22f, (Steel * .8f).linear);
            strand.Add(ruler + Vector3.up * (step * high + .8f), .22f, (Steel * .8f).linear);
            strand.Lay(cut);
            // in short lines, so the heading ends before the panel on the right
            string who = r.OddsAllAges ? "adults of every age in your fifth ten years ago\ntoo few were " + Mobility.AgeBandNames[r.AgeBand] + " · "
                : "adults in your fifth aged " + Mobility.AgeBandNames[r.AgeBand] + " ten years ago\n";
            if (!Upright) Label("<b>TEN YEARS LATER</b>\n<size=92%>" + who + r.OddsLines + " simulated · ± a 95% range</size>",
                  ruler + Vector3.up * (step * high + 2.1f), .23f, White);
            Piece(cut, Part.Futures);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>The rung the figure stands on, in the hill's own names (its strata, valley floor to under the summit):
        /// the rank times four, owners one up, rounded, as <see cref="HillLandscape.Rung"/> places it; without a paying hill
        /// the valley floor.</summary>
        static string Rung(double rank, bool onHill, bool owner)
        {
            if (!onHill) return "on the valley floor";
            int k = Mathf.Clamp(Mathf.RoundToInt((float)rank * 4 + (owner ? 1 : 0)), 0, 5);
            return new[] { "on the valley floor", "in the lower valley", "on the foothills", "on the slopes", "on the upper slopes", "under the summit" }[k];
        }
        static string Ordinal(double share)
        {
            int p = Mathf.Clamp(Mathf.RoundToInt((float)share * 100), 1, 99);
            string suffix = p % 100 >= 11 && p % 100 <= 13 ? "th" : p % 10 == 1 ? "st" : p % 10 == 2 ? "nd" : p % 10 == 3 ? "rd" : "th";
            return p.ToString(LandFacts.Ci) + suffix;
        }

        void Piece(Cut cut, Part part)
        {
            var piece = new CutPiece(content.transform, "You " + part);
            cut.Into(piece.Mesh, 2000);
            owned.Add(piece.Mesh); pieces.Add((piece, part));
        }

        /// <summary>A word facing the camera, on a dark plate (placed by <see cref="Arrange"/>).</summary>
        void Label(string text, Vector3 at, float size, Color color, int side = 0)
        {
            var go = new GameObject("You label"); go.transform.SetParent(content.transform, false); go.transform.localPosition = at;
            var t = go.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = 24; t.alignment = TextAlignmentOptions.Center;
            t.color = color; t.textWrappingMode = TextWrappingModes.NoWrap; t.rectTransform.sizeDelta = new Vector2(60, 6);
            // upright the letters are 24 pixels of a screen 1080 wide at the figure's depth (the headings a little more)
            if (Upright)
            {
                var pose = HillPresets.You().Pose();
                size *= 24f * Screen.width / 1080f * 2 * pose.Distance * Mathf.Tan(CameraRig.FieldOfView * .5f * Mathf.Deg2Rad) / (2.4f * .22f * Screen.height);
            }

            go.transform.localScale = Vector3.one * size;
            plates.Raise(t);
            labels.Add((t, side, plates.AttachPlate(t, AddMesh)));
        }

        /// <summary>
        /// Sets the words as the view's eye sees them: each on its side of its point, then, in the order they were made, moved
        /// up or down, whichever is the shorter way, until its plate clears every plate set before it; then drawn
        /// <see cref="Near"/> of the way from the eye, in front of the land and the roads.
        /// </summary>
        void Arrange(Vector3 eye)
        {
            Vector3 across = look * Vector3.right, up = look * Vector3.up, ahead = look * Vector3.forward;
            var placed = new List<(float x, float y, float halfX, float halfY)>();
            // the panel stands over the right of a wide screen: no word reaches under it
            float tall = Mathf.Tan(CameraRig.FieldOfView * .5f * Mathf.Deg2Rad);
            // upright 20 pixels of a screen 1080 wide stay free at either side
            const float Within = 1 - 20f / 540;
            float right = tall * ScreenLayout.Aspect * (Upright ? Within : .55f);
            // the heights the words may have: upright the room between the heading and the panel, wide clear of the title above
            // and of the key and the bar below
            float highest = Upright ? tall * (1 - 2 * room.x / Screen.height) : tall * .68f;
            float lowest = Upright ? tall * (1 - 2 * room.y / Screen.height) : -tall * .6f;
            Vector3 head = YouFocus.Place + Vector3.up * (HeadHigh * .5f) - eye; float far = Mathf.Max(1, Vector3.Dot(head, ahead));
            Vector2 face = new Vector2(Vector3.Dot(head, across), Vector3.Dot(head, up)) / far, broad = new Vector2(HeadHigh * .35f, HeadHigh * .55f) / far;
            foreach (var (t, side, _) in labels)
            {
                Vector3 at = t.transform.localPosition, v = at - eye; float depth = Mathf.Max(1, Vector3.Dot(v, ahead));
                Vector3 half = WorldLabelPlates.PlateSize(t) * (t.transform.localScale.x * .5f / depth);
                float stands = Vector3.Dot(v, across) / depth, x = Mathf.Min(stands + side * half.x, right - half.x);
                float aimed = Vector3.Dot(v, up) / depth, start = Mathf.Clamp(aimed, lowest + (Upright ? half.y : 0), highest - (Upright ? half.y : 0));
                // a word that would lie over the head steps aside at its own height (up or down it met the roads)
                if (Mathf.Abs(x - face.x) < half.x + broad.x && Mathf.Abs(start - face.y) < half.y + broad.y)
                    x = face.x + (side != 0 ? side : stands < face.x ? -1 : 1) * (half.x + broad.x);
                // upright no word runs out at the left of the screen
                if (Upright) x = Mathf.Max(x, half.x - right);
                float Free(float way)
                {
                    float y = start;
                    // a slack, so a word moved to just beside another is not moved to the same place forever
                    for (bool moved = true; moved;)
                    {
                        moved = false;
                        foreach (var q in placed)
                            if (Mathf.Abs(x - q.x) < half.x + q.halfX && Mathf.Abs(y - q.y) < (half.y + q.halfY) * .999f) { y = q.y + way * (half.y + q.halfY); moved = true; }
                    }
                    return y;
                }
                float higher = Free(1), lower = Free(-1), to = higher - start <= start - lower ? higher : lower;
                if (Upright && to + half.y > highest) to = lower;
                else if (Upright && to - half.y < lowest) to = higher;
                placed.Add((x, to, half.x, half.y));
                at += across * ((x - stands) * depth) + up * ((to - aimed) * depth);
                t.transform.localPosition = Vector3.Lerp(eye, at, Near);
                t.transform.localScale *= Near;
            }
        }

        void Clear()
        {
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            plates.Clear();
            owned.Clear(); pieces.Clear(); labels.Clear(); content = null; viewer = null; feet = null;
        }

        void OnDestroy() { Clear(); YouFocus.Ready = false; }
    }
}
