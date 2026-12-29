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
    /// Value creation and capture on the landscape (<see cref="ValueCapture"/>): the household dollar splits at every market.
    /// The owners' surplus climbs as a gold road to a ring of cut gold plates over the summit, as wide as the surplus; wages run
    /// back down to where the workers stand as blue roads; the taxes on production fall down the cut face into the government's
    /// bedrock as steel roads. The roads of one hill are one bundle; the small hills of a layer share one, drawn at the largest
    /// of them. All three kinds share one measure of breadth, so a road is as broad as what it carries. A chosen household's own
    /// money is shown by itself: rose roads of what it pays into the rings, gold ones of what they pay back to it.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillCaptureLayer : GraphLayer
    {
        public override int Order => 57;
        public override IEnumerable<string> RequiredTexts => new[] { ValueCapture.JudgmentsPath };
        /// <summary>The ledger drawn (the scenario's when one runs).</summary>
        public static ValueCapture.Ledger Shown { get; private set; }
        enum Part { Climb, Halo, Wages, Taxes, Selected, Count }
        /// <summary>Each part's emphasis key, by <see cref="Part"/>: its light in every view and state is the emphasis table's.</summary>
        static readonly int[] Keys = EconomyEmphasis.Keys("capture", "climb", "halo", "wages", "taxes", "selected");
        static readonly Color Gold = new Color(1, .68f, .20f), Blue = new Color(.30f, .66f, 1), Rose = new Color(1, .25f, .50f),
            Steel = new Color(.74f, .84f, 1), Upkeep = new Color(.62f, .66f, .72f), Imports = new Color(.40f, .43f, .48f), White = new Color(1, .95f, .88f);
        /// <summary>A hill whose wages, surplus and taxes are less than this share of all of them goes with its layer.</summary>
        const double SmallShare = .04;
        /// <summary>Breadth of the broadest road, of the narrowest (never a hair), and the thickness of a ring's plates.</summary>
        const float Widest = 6.5f, Narrowest = 1.2f, RingThick = 1.1f;
        /// <summary>The names of the industries at first sight: at most so many.</summary>
        const int Named = 8;
        /// <summary>The camera distance (the capture view's) at which the caption has its drawn size; it keeps that size on screen.</summary>
        const float CaptionDistance = 170;

        /// <summary>One bundle of the dollar: a hill, or the small hills of a layer together.</summary>
        struct Bundle
        {
            public int Lead;
            public bool Single;
            public double Wages, Owners, Taxes, LeadTotal;
        }

        readonly List<Bundle> bundles = new List<Bundle>();
        readonly Bands climbs = new Bands(), wages = new Bands(), taxes = new Bands(), paid = new Bands(), got = new Bands();
        readonly Cut cut = new Cut { Fill = .62f };
        CutPiece climbPiece, ringPiece, wagePiece, taxPiece, paidPiece, gotPiece, barPiece;
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly List<HillLabel> names = new List<HillLabel>();
        /// <summary>Where the blue roads end: there stand those who are paid.</summary>
        readonly List<Vector3> workers = new List<Vector3>();
        LandSnapshot snapshot;
        HillLandscape land;
        ValueCapture model;
        ValueCapture.Ledger ledger;
        /// <summary>The capture view's caption: the year's split of a household dollar in words over a bar of its parts.</summary>
        Transform caption;
        TextMeshPro captionHead, captionParts;
        Material captionText;
        CameraRig eye;
        int revision = -1, selection = -2;
        /// <summary>What the names now say: which hill is pointed at, whether all are named, and whether any show; -2: not yet set.</summary>
        int namedFocus = -2;
        bool namedAll, namedCapture, namedAny;

        public override void Prepare(GraphContext ctx) { ValueCapture.Provide(ctx.Text(ValueCapture.JudgmentsPath)); }
        public override void Upload(GraphContext ctx)
        {
            EconomyStage.Land().Place(transform);
            // a selected household dims the dollar's other flows (its own roads read; EmphasisTable.CaptureSelection)
            foreach (string key in new[] { "capture.climb", "capture.wages", "capture.taxes" })
                EconomyEmphasis.Multiplier(key, "a household selected", () => EmphasisTable.CaptureSelection(key, EconomyEmphasis.View, EconomyState.SelectedPlayer >= 0));
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (HillLandscapeLayer.Current == null || LandService.Current == null) return;
            var program = PlayerMindProgram.Active;
            if (snapshot != LandService.Current || land != HillLandscapeLayer.Current || revision != (program?.Revision ?? -1) || selection != EconomyState.SelectedPlayer)
            {
                if (!HillRebuilds.Take()) return;
                Build();
            }
            if (ledger == null) return;
            string view = LandView.PresetId;
            climbPiece.Follow(Keys[(int)Part.Climb]);
            ringPiece.Follow(Keys[(int)Part.Halo]);
            wagePiece.Follow(Keys[(int)Part.Wages]);
            taxPiece.Follow(Keys[(int)Part.Taxes]);
            paidPiece.Follow(Keys[(int)Part.Selected]);
            gotPiece.Follow(Keys[(int)Part.Selected]);
            // The dollar's split, named once, where the view is about it; it keeps its size on screen. With a group chosen
            // the view shows that group's money and its panel stands here: the split of all households' money steps aside.
            bool capture = view == "capture";
            eye = rig;
            caption.gameObject.SetActive(capture && EconomyState.SelectedPlayer < 0);
            Names(view, capture, rig.Pose.Distance < 100);
        }

        // after the camera has moved, so that the caption does not trail it
        void LateUpdate()
        {
            if (eye != null && caption != null && caption.gameObject.activeSelf)
                // the tour stands an upright picture higher: there the words stand higher with it
                HillActivityLayer.Stand(caption, eye, .77f, .52f, GraphRoot.Instance.TourActive ? .9f : .74f, CaptionDistance);
        }

        /// <summary>The names on the rings, and the pointed or explored industry's words; set only when they change.</summary>
        void Names(string view, bool capture, bool near)
        {
            // an industry chosen in the explorer, and every name from close by, belong to who keeps the money and to the
            // layers; elsewhere their captions lay over that view's own subject: only the hill under the pointer speaks
            bool own = capture || view == "landscape";
            int focus = own && HillExplorer.Industry >= 0 ? HillExplorer.Industry : HillLandscapeLayer.HoverIndustry;
            // a chosen company's own words stand alone, without its industry's beside them
            if (EconomyViews.Focused(view) || PersonFocus.IsView(view) || HillExplorer.Company >= 0) focus = -1;
            bool all = near && own;
            bool any = capture || all || focus >= 0;
            if (focus == namedFocus && all == namedAll && capture == namedCapture && any == namedAny) return;
            namedFocus = focus;
            namedAll = all;
            namedCapture = capture;
            namedAny = any;
            names.Clear();
            if (any)
            {
                if (focus >= 0 && land.Hills[focus].Tier > 0 && ledger.Owners[focus] > .5) names.Add(Words(focus));
                int rank = 0;
                if (capture || all)
                    foreach (Bundle b in bundles)
                    {
                        if (!b.Single || b.Lead == focus || b.Owners <= .5 || land.Hills[b.Lead].Tier == 0) continue;
                        if (++rank > (all ? 99 : Named)) break;
                        names.Add(all ? Words(b.Lead) : Name(b, rank));
                    }
            }
            HillLabels.Set(this, names);
        }

        /// <summary>About how far a ring reaches to the side from its middle, px: its radius from the view's own distance.</summary>
        static float Beside(double owners) => 8.7f * (.9f + Mathf.Sqrt((float)owners) * .12f) + 60;

        HillLabel Name(Bundle b, int rank) => new HillLabel
        {
            Text = LandService.Model.Data.Industries[b.Lead].Name,
            At = land.Halo(b.Lead) + Vector3.up * 1.2f,
            Role = LabelRole.Name,
            Rank = 100 - rank,
            OnTop = true,
            Plate = Roles.Encoded(Roles.InkBacking),
            PixelOffset = new Vector2(0, 14),
            Edge = 20,
            // over or under its ring, else beside it, so that it lies on no neighbour's
            Fallbacks = new[] { new Vector2(0, 36), new Vector2(0, -40), new Vector2(Beside(b.Owners), 0), new Vector2(-Beside(b.Owners), 0), new Vector2(0, 58), new Vector2(0, -62) }
        };

        /// <summary>What the industry under the pointer keeps of households' spending, in words.</summary>
        HillLabel Words(int j)
        {
            double cents = ledger.Output[j] > 0 ? 100 * ledger.Owners[j] / ledger.Output[j] : 0;
            return new HillLabel
            {
                Text = "<b>" + LandService.Model.Data.Industries[j].Name + "</b>\nowners keep " + LandFacts.Money(ledger.Owners[j]) +
                    " a year from household spending\n" + cents.ToString("F0", LandFacts.Ci) + "¢ of each $ it produces · persuaded " +
                    LandFacts.Percent(model.IndustryPersuaded(j)) + " · locked in " + LandFacts.Percent(model.IndustryLockedIn(j)),
                At = land.Halo(j) + Vector3.up * 1.2f,
                // a name's rank, not a number's: among the names a number's words found no place, and the ring lost its own
                Role = LabelRole.Name,
                SizePx = 14,
                Rank = 1000,
                OnTop = true,
                Plate = Roles.Encoded(Roles.InkBacking),
                PixelOffset = new Vector2(0, 30),
                Fallbacks = new[] { new Vector2(0, -60), new Vector2(0, 70), new Vector2(190, 0), new Vector2(-190, 0), new Vector2(0, -100) }
            };
        }

        void Build()
        {
            snapshot = LandService.Current; land = HillLandscapeLayer.Current; model = ValueCapture.Get();
            var program = PlayerMindProgram.Active;
            revision = program?.Revision ?? -1; selection = EconomyState.SelectedPlayer;
            ledger = null; namedFocus = -2;
            HillLabels.Clear(this);
            if (model == null || land == null || snapshot?.Players?.Players == null) return;
            if (program != null && program.Players.Length != snapshot.Players.Players.Length) program = null;
            ledger = model.Account(snapshot, program); Shown = ledger;
            if (climbPiece == null) Make();
            Bundles();
            Flows();
            Selected(program);
            Caption();
            double owners = ledger.OwnersTotal, spent = 0; foreach (double v in ledger.Spent) spent += v;
            Debug.Log("[Why] Capture " + snapshot.Year + ": households spend " + LandFacts.Money(spent) + "; wages " +
                LandFacts.Money(ledger.Total[0]) + ", taxes " + LandFacts.Money(ledger.Total[1]) + ", upkeep " + LandFacts.Money(ledger.Total[2]) +
                ", owners " + LandFacts.Money(owners) + " (abroad " + LandFacts.Money(ledger.Abroad) + "), imports " + LandFacts.Money(ledger.Imports) +
                "; Leontief residual " + model.MaxInverseResidual.ToString("G3", LandFacts.Ci) + "; judgments " +
                (model.Judged ? model.Judgments.Count + " by " + model.Model + " (" + model.JudgedOn + ")" : "absent, category motives used") +
                "; drawn in " + bundles.Count + " bundles.");
        }

        void Make()
        {
            climbPiece = new CutPiece(transform, "Capture: to owners");
            ringPiece = new CutPiece(transform, "Capture: owners' rings");
            wagePiece = new CutPiece(transform, "Capture: to wages");
            taxPiece = new CutPiece(transform, "Capture: to taxes");
            paidPiece = new CutPiece(transform, "Capture: the chosen household pays");
            gotPiece = new CutPiece(transform, "Capture: the chosen household is paid");
            caption = new GameObject("Capture caption").transform; caption.SetParent(transform, false); caption.gameObject.SetActive(false);
            barPiece = new CutPiece(caption, "Capture caption bar");
            captionHead = Text(Vector3.up * 3.2f, 1f, new Color(.95f, .97f, 1));
            captionParts = Text(Vector3.down * 3f, .9f, Color.white);
        }

        /// <summary>The hills' flows gathered: the large hills each by itself, the small ones with their layer; the largest first.</summary>
        void Bundles()
        {
            bundles.Clear();
            int n = land.Hills.Length;
            double all = 0;
            for (int j = 0; j < n; j++) all += ledger.Wages[j] + Math.Max(0, ledger.Owners[j]) + ledger.Taxes[j];
            var at = new Dictionary<int, int>();
            for (int j = 0; j < n; j++)
            {
                var hill = land.Hills[j];
                double own = hill.Tier == 0 ? 0 : Math.Max(0, ledger.Owners[j]), total = ledger.Wages[j] + own + ledger.Taxes[j];
                bool small = total < SmallShare * all;
                int key = small ? n + hill.Tier : j;
                if (!at.TryGetValue(key, out int k))
                {
                    at[key] = k = bundles.Count;
                    bundles.Add(new Bundle { Lead = j, Single = !small, LeadTotal = -1 });
                }
                Bundle b = bundles[k];
                b.Wages += ledger.Wages[j];
                b.Owners += own;
                b.Taxes += ledger.Taxes[j];
                if (total > b.LeadTotal) { b.Lead = j; b.LeadTotal = total; }
                bundles[k] = b;
            }
            bundles.Sort((a, b) => b.LeadTotal.CompareTo(a.LeadTotal));
        }

        /// <summary>Where the dollar of a hill's market splits, as it is drawn: low on the valley side of the hill, near the face of the cut, where
        /// all three roads out of it can be seen.</summary>
        Vector3 Split(int j)
        {
            var hill = land.Hills[j];
            float x = hill.Tier == 0 ? land.Market(j).x : hill.Center.x - hill.Width * .5f, z = land.CrestZ - 1.5f;
            return new Vector3(x, land.Ground(x, z) + .8f, z);
        }

        void Flows()
        {
            double most = 0;
            foreach (Bundle b in bundles) most = Math.Max(most, Math.Max(b.Wages, Math.Max(b.Owners, b.Taxes)));
            climbs.Clear(); wages.Clear(); taxes.Clear(); workers.Clear();
            cut.Clear();
            float lip = land.CrestZ + .6f;
            for (int i = 0; i < bundles.Count; i++)
            {
                Bundle b = bundles[i];
                Vector3 split = Split(b.Lead);
                if (b.Owners > .5)
                {
                    Vector3 halo = land.Halo(b.Lead);
                    float r = .9f + Mathf.Sqrt((float)b.Owners) * .12f;
                    climbs.Add(Bands.Pair(i, 0), 0, split, halo + new Vector3(0, -.3f, r * .6f), b.Owners, Gold);
                    cut.Ring(halo, r * .55f, r, 10, 0, Mathf.PI * 2, .07f, RingThick, Gold);
                }
                if (b.Wages > .5)
                {
                    // back down the valley side, where those it pays stand, as far as the hill is broad
                    float x = split.x - Mathf.Clamp(land.Hills[b.Lead].Width * 1.2f, 13, 20), z = land.CrestZ - .8f;
                    var end = new Vector3(x, land.Ground(x, z) + .8f, z);
                    wages.Add(Bands.Pair(i, 1), 0, split, end, b.Wages, Blue);
                    workers.Add(end);
                }
                if (b.Taxes > .5)
                    taxes.Add(Bands.Pair(i, 2), 0, new Vector3(split.x, split.y, lip), new Vector3(split.x, -11, lip + .3f), b.Taxes, Steel);
            }
            climbPiece.Look(1, 0);
            Mesh rings = ringPiece.Mesh;
            cut.Into(rings, 2000);
            var look = Bands.Look.Usual;
            look.Widest = Widest; look.Narrowest = Narrowest; look.Of = most;
            look.Rise = .6f; look.Arch = .05f;
            Fill(climbs, climbPiece, look, land);
            look.Rise = 1.6f; look.Arch = .1f;
            cut.Clear();
            wages.Fill(cut, land, look);
            foreach (Vector3 end in workers)
            {
                cut.Stone(end + new Vector3(-1.6f, .9f, 0), 1.15f, Blue);
                cut.Stone(end + new Vector3(.3f, .7f, -1.8f), .9f, Blue);
                cut.Stone(end + new Vector3(1.4f, .7f, .2f), .8f, Blue);
            }
            cut.Into(wagePiece.Mesh, 2000);
            look.Rise = .2f; look.Arch = 0;
            // down the face of the cut, where no ground is to be cleared
            Fill(taxes, taxPiece, look, null);
        }

        void Fill(Bands roads, CutPiece piece, in Bands.Look look, HillLandscape over)
        {
            cut.Clear();
            roads.Fill(cut, over, look);
            cut.Into(piece.Mesh, 2000);
        }

        /// <summary>The chosen household's own money: what it pays into each ring (rose) and what each ring pays back to it (gold).</summary>
        void Selected(PlayerMindProgram program)
        {
            paid.Clear(); got.Clear();
            int p = EconomyState.SelectedPlayer; var players = snapshot.Players.Players;
            if (p >= 0 && p < players.Length)
            {
                var spend = program != null ? program.Players[p].Category : players[p].Category;
                Vector3 home = land.People[p] + Vector3.up * 1.2f;
                double most = 0;
                for (int j = 0; j < land.Hills.Length; j++)
                {
                    if (land.Hills[j].Tier == 0) continue;
                    double into = 0; for (int c = 0; c < 6; c++) into += Math.Max(0, spend[c]) * (model.CategoryOwnersBy[c][j] - model.CategorySelfOwnedBy[c][j]);
                    double back = ledger.ReceivedFrom[p][j] - ledger.SelfOwnedBy[p][j];
                    Vector3 halo = land.Halo(j);
                    if (into > .02) paid.Add(Bands.Pair(j, 0), 0, home, halo, into, Rose);
                    if (back > .02) got.Add(Bands.Pair(j, 1), 0, halo, home, back, Gold);
                    most = Math.Max(most, Math.Max(into, back));
                }
                var look = Bands.Look.Usual;
                look.Most = 12; look.Widest = 3; look.Narrowest = .7f; look.Of = most;
                look.Rise = 2; look.Arch = .08f;
                Fill(paid, paidPiece, look, land);
                look.Rise = 4; look.Arch = .12f;
                cut.Clear();
                got.Fill(cut, land, look);
                // where the household lives, white as all that is looked at
                cut.Stone(home, 2.2f, White);
                cut.Into(gotPiece.Mesh, 2000);
            }
            else
            {
                cut.Clear();
                cut.Into(paidPiece.Mesh, 2000);
                cut.Into(gotPiece.Mesh, 2000);
            }
        }

        /// <summary>
        /// The capture view's caption, from the ledger's totals: of each household dollar in the shown year (before income
        /// taxes), the cents that pay wages, the owners, upkeep, imports and the taxes on production (sales, excise and
        /// property taxes), over a bar of the same parts in the colours the view draws them in (upkeep and imports, which it
        /// does not draw, in greys). In the scene, so it shows during the tour too, when the HUD's subtitle is hidden.
        /// </summary>
        void Caption()
        {
            // where it lies in a headset: over the wake on the valley side
            caption.localPosition = new Vector3(60, 32, land.CrestZ - 70);
            double sum = 0; for (int k = 0; k < ValueCapture.Parts; k++) sum += Math.Max(0, ledger.Total[k]);
            var order = new[] { ValueCapture.Part.Wages, ValueCapture.Part.Owners, ValueCapture.Part.Upkeep, ValueCapture.Part.Imports, ValueCapture.Part.Taxes };
            string[] words = { "wages", "owners", "upkeep", "imports", "sales and property taxes" };
            Color[] colors = { Blue, Gold, Upkeep, Imports, Steel };
            var shares = new double[order.Length];
            for (int k = 0; k < order.Length; k++) shares[k] = sum > 0 ? Math.Max(0, ledger.Total[(int)order[k]]) / sum : 0;
            // whole cents that add up to 100, as the one-year view's bar prints them (largest remainders): each part rounded
            // alone can print 101 (41/27/15/11/7 for 2025's 41.39/27.07/14.51/10.51/6.52)
            int[] cents = InstantModel.WholeCents(shares);
            var parts = new string[order.Length];
            cut.Clear();
            float fill = cut.Fill, x = -28, length = 56;
            cut.Fill = .8f;
            for (int k = 0; k < order.Length; k++)
            {
                float w = length * (float)shares[k];
                if (w > .5f) cut.Quad(new Vector3(x + .15f, -1, 0), new Vector3(x + w - .15f, -1, 0), new Vector3(x + w - .15f, 1, 0), new Vector3(x + .15f, 1, 0), colors[k], .5f);
                x += w;
                parts[k] = "<color=#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(colors[k], Color.white, .25f)) + ">" + cents[k].ToString(LandFacts.Ci) + "¢ " + words[k] + "</color>";
            }
            cut.Fill = fill;
            cut.Into(barPiece.Mesh, 2000);
            barPiece.Look(1, 1, Cut.Undimmed);
            captionHead.text = "<b>OF EACH HOUSEHOLD DOLLAR IN " + snapshot.Year + "</b>, before income taxes";
            captionParts.text = string.Join(" · ", parts);
        }

        /// <summary>A line of the caption, drawn over the land it stands in front of.</summary>
        TextMeshPro Text(Vector3 at, float size, Color color)
        {
            var t = new GameObject("Capture caption words").AddComponent<TextMeshPro>();
            t.transform.SetParent(caption, false);
            t.transform.localPosition = at; t.transform.localScale = Vector3.one * size;
            t.fontSize = 24; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(60, 8); t.color = color; t.text = " ";
            // the label has woken only under an active parent: the material is taken on the first showing (Raise)
            caption.gameObject.SetActive(true);
            if (captionText == null && t.fontSharedMaterial != null)
            {
                captionText = new Material(t.fontSharedMaterial) { renderQueue = 3320 };
                captionText.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
                owned.Add(captionText);
            }
            if (captionText != null) t.fontSharedMaterial = captionText;
            caption.gameObject.SetActive(false);
            return t;
        }

        void OnDestroy()
        {
            HillLabels.Clear(this);
            foreach (var piece in new[] { climbPiece, ringPiece, wagePiece, taxPiece, paidPiece, gotPiece, barPiece })
                if (piece != null) Destroy(piece.Mesh);
            foreach (var o in owned) if (o) Destroy(o);
            Shown = null;
        }
    }
}
