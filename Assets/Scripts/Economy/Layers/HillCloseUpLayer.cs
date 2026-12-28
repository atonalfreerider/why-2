using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Director;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;
using Why.Economy.UI;

namespace Why.Economy.Layers
{
    /// <summary>
    /// One person up close (view "atom", stop 15 of the tour): their head, its neck on their place on the hillside (their
    /// household's hill at the rung of their income rank), with the mind in it half rose, half ice as fear has of the motive.
    /// Around the head, drawn on the screen's plane so that nothing lies across it: rose lines go out ahead from the brow,
    /// toward the markets that serve each want (assumed from psyche.json's "served by"); ice lines come in to the back of the
    /// head from what each fear moves away from (losing the job, loneliness, violence, illness, ending without a family;
    /// debt; a thin buffer), those that are named carrying a cut blade; income comes up into the neck from behind, in blue
    /// (work), gold (what they own) and steel (government). A line leaves toward its place where that lies on its side of the
    /// head, and fades out where it does not. At most eight are named, each at its far end, and three lines beside the head
    /// say who it is, what they earn, spend and save, and what they own and owe. The world behind is dimmed. A synthetic
    /// person; motives and places are model assumptions.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillCloseUpLayer : GraphLayer
    {
        public override int Order => 62;

        const int Points = 33, MostNames = 8, MostThreats = 8;
        /// <summary>How long a line is, and how long it may grow to end at its place (pixels of the screen at 1080 high).</summary>
        const float Long = 330, Longest = 470;

        static readonly int HeadKey = EconomyEmphasis.Key("person.atom"), LineKey = EconomyEmphasis.Key("person.pulls");

        /// <summary>Desires and the industries assumed to serve them (psyche.json "served by"), in DesireIds order.</summary>
        static readonly string[] DesireMarkets = { "hospitality", "entertainment", "legal", "real_estate", "trade" };
        /// <summary>Fears and where their threat stands (starvation: the employer, i.e. losing the job), in FearIds order.</summary>
        static readonly string[] FearMarkets = { "", "internet", "state_local", "health", "other_services" };

        // the lines' colours (their hues as the legend's; work's blue deep enough not to be taken for the ice of fears) and the words'
        static readonly Color Gold = new Color(1, .70f, .20f), Blue = new Color(.20f, .38f, 1), Steel = new Color(.55f, .66f, .80f),
            Rose = new Color(1, .22f, .46f), Ice = new Color(.42f, .80f, 1f), Blade = new Color(.20f, .58f, .95f),
            Words = new Color(.93f, .95f, .98f), Grey = new Color(.62f, .68f, .76f), RoseWords = new Color(1f, .55f, .70f), IceWords = new Color(.62f, .85f, 1f),
            GoldWords = new Color(1f, .79f, .38f), BlueWords = new Color(.48f, .62f, 1f);

        const int Wanted = 0, Feared = 1, Earned = 2;

        /// <summary>A line that comes to or goes from the head, seen as its points from the head outward.</summary>
        sealed class Way
        {
            public readonly Vector2[] Seen = new Vector2[Points];
            public int Count, Kind;
            /// <summary>The place it goes to or comes from (this land's own space).</summary>
            public Vector3 Far;
            public string Name;
            public Color Colour, Words;
            public float Weight, Width, Lean;
        }

        ScreenStage over;
        GameObject content;
        Head head;
        MeshRenderer lines;
        CutPiece veil, plate;
        readonly CutPiece[] blade = new CutPiece[MostThreats];
        readonly TextMeshPro[] titles = new TextMeshPro[MostNames], own = new TextMeshPro[3];
        readonly List<Way> ways = new List<Way>(), fan = new List<Way>(), byWeight = new List<Way>();
        readonly Rect[] taken = new Rect[MostNames + MostThreats + 30];
        readonly Cut cut = new Cut();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly List<Rect> panels = new List<Rect>(16);
        readonly LinePoint[] points = new LinePoint[Points];
        HudBlocks blocks;
        Material ink;
        Mesh drawn;
        LandFrame frame;
        LandSnapshot snapshot;
        int version = -1, shardsFor = -1, takenCount;
        int[] shards;
        float fear, nextLook, nextPanels, panelsAt;
        /// <summary>How much of the lines, blades and words is there: they come when the camera stands, and go before it moves on.</summary>
        float come;
        readonly Vector2[] seenAt = new Vector2[3], sizes = new Vector2[MostNames + 3];
        readonly bool[] stands = new bool[MostNames];
        bool laid;
        Rect seenCard, held;
        Vector2 seenScreen;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            frame = EconomyStage.Land();
            frame.Place(transform);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (LandView.PresetId != "atom")
            {
                if (content == null || !content.activeSelf) return;
                // on the way out it fades, down to what the game of encounters keeps of the head (the table's .22), and is not
                // laid out anew
                if (head != null && EconomyEmphasis.Get(HeadKey) > .25f)
                {
                    come = Mathf.MoveTowards(come, 0, GraphTime.Delta * 10);
                    Looks(rig.Cam);
                    head.Tick();
                }
                else content.SetActive(false);
                return;
            }

            if (HillLandscapeLayer.Current == null || LandService.Current == null || !PersonFocus.Ready) return;
            if (HillLandscapeLayer.Current.Source != LandService.Current) return;
            if (content == null || version != PersonFocus.Version || snapshot != LandService.Current)
            {
                if (!HillRebuilds.Take()) return;
                Build();
            }

            if (content == null) return;
            content.SetActive(true);
            Camera cam = rig.Cam;
            // on a flight the head runs away from what is laid out round it: that waits until the camera stands
            come = Mathf.MoveTowards(come, rig.Flying ? 0 : 1, GraphTime.Delta * (rig.Flying ? 10 : 4));
            float pixel = Looks(cam);
            Rect card = default;
            var director = DirectorMode.Current;
            if (director != null && director.TourRunning) director.TryGetCardRect(out card);
            var screen = new Vector2(Screen.width, Screen.height);
            // the words and lines are laid out anew when the picture under them has moved by a few pixels, or a panel has
            if (Time.unscaledTime >= nextPanels)
            {
                nextPanels = Time.unscaledTime + .2f;
                panels.Clear();
                blocks ??= new HudBlocks(GraphRoot.Instance);
                blocks.ScreenRects(panels, cam);
                float sum = 0;
                for (int i = 0; i < panels.Count; i++) sum += panels[i].x + 3 * panels[i].y + 7 * panels[i].width + 13 * panels[i].height;
                if (Mathf.Abs(sum - panelsAt) > 8)
                {
                    panelsAt = sum;
                    laid = false;
                }
            }

            bool moved = !laid || card != seenCard || screen != seenScreen;
            for (int i = 0; i < seenAt.Length; i++)
            {
                Seen(cam, i == 0 ? PersonFocus.Place : i == 1 ? PersonFocus.Mind + Vector3.right * 5 : PersonFocus.Place + Vector3.forward * 30, pixel, out Vector2 at);
                if (Mathf.Abs(at.x - seenAt[i].x) + Mathf.Abs(at.y - seenAt[i].y) > 3) moved = true;
                if (moved) seenAt[i] = at;
            }

            if (moved && come <= 0) laid = false;
            else if (moved)
            {
                laid = true;
                seenCard = card;
                seenScreen = screen;
                Lay(cam, pixel, card);
            }

            // the person looks now at one of what they fear, now at one of what they want
            if ((float)FlowClock.Seconds >= nextLook || (float)FlowClock.Seconds < nextLook - 4)
            {
                nextLook = (float)FlowClock.Seconds + 1.8f;
                if (ways.Count > 0)
                {
                    Way way = ways[Mathf.Abs(Mathf.FloorToInt((float)FlowClock.Seconds / 1.8f) * 7) % ways.Count];
                    head.Glance(transform.TransformPoint(way.Far), 1.2f);
                }
            }

            head.Tick();
        }

        /// <summary>What is drawn, as much of it as the view has, before the camera; the overlay's pixel.</summary>
        float Looks(Camera cam)
        {
            float alpha = EconomyEmphasis.Get(HeadKey), pulls = EconomyEmphasis.Get(LineKey), words = Mathf.Min(alpha, pulls) * come;
            head.Alpha = alpha;

            float far = 600, tall = far * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
            veil.At.SetPositionAndRotation(cam.transform.position + cam.transform.forward * far, cam.transform.rotation);
            veil.At.localScale = new Vector3(tall * Mathf.Max(1, cam.aspect) / 2.5f, tall / 2.5f, 1);
            veil.Look(pulls, 1, Cut.Undimmed);
            pulls *= come;
            if (lines != null) EconomyEmphasis.Set(lines, pulls);

            float pixel = Mathf.Max(.2f, Mathf.Min(Screen.width, Screen.height) / 1080f);
            over.Over(cam, 2, pixel);
            for (int i = 0; i < MostNames; i++) titles[i].alpha = words;
            for (int i = 0; i < own.Length; i++) own[i].alpha = words;
            plate.Look(words, 1, Cut.Undimmed);
            for (int i = 0; i < MostThreats; i++) blade[i].Look(pulls, 1.1f, Cut.Undimmed);
            return pixel;
        }

        // ------------------------------------------------------------------ building

        void Build()
        {
            Clear();
            version = PersonFocus.Version;
            snapshot = LandService.Current;
            var life = PersonFocus.Life;
            var land = HillLandscapeLayer.Current;
            var lives = LandService.Model?.Lives;
            if (life == null || land == null || lives == null || Cut.Material() == null || HeadShapes.Get(HeadShapes.Anyone) == null) return;
            var mind = MindState.Of(lives, life.Person, life.Year);
            if (mind == null) return;
            var data = LandService.Model.Data;
            var now = life.Now;
            int industry = life.IndustryAt(life.Records.Length - 1);
            Vector3 place = PersonFocus.Place;

            content = new GameObject("One person up close");
            content.transform.SetParent(transform, false);

            // the head: its neck on the person's place, looking to the right of the view's pose and a little toward it
            HeadShape shape = HeadShapes.Get(HeadShapes.Anyone);
            float size = PersonFocus.HeadHigh / (shape.Top - shape.Foot);
            head = new Head(content.transform, HeadShapes.Anyone, PeoplesData.Blue, 3300, "Followed person") { Run = .6f };
            head.Place(place + Vector3.up * (-shape.Foot * size), Quaternion.Euler(0, 258, 0), size);
            head.Shown = true;
            shards ??= Drives.ShardsBackFirst();
            Drives.Paint(head, shards, mind.FearShare);
            head.Id = Cut.Undimmed;

            Vector3 Market(string id)
            {
                var ind = data.IndustryById(id);
                return ind == null ? land.ValleyFloor(.3f, place.z - 8) : land.Market(ind.Index);
            }

            Vector3 MarketOf(int i) => i >= 0 && i < land.Hills.Length ? land.Market(i) : land.ValleyFloor(.4f, place.z - 6);

            // the same whole parts as on the person's card and in "Inside one decision"
            var part = new int[10];
            Drives.Parts(mind, part);
            string Named(bool fear, int k) => Drives.Word(fear, k) + " " + part[(fear ? 5 : 0) + k].ToString(System.Globalization.CultureInfo.InvariantCulture);
            var wants = new List<Way>();
            var fears = new List<Way>();
            var incomes = new List<Way>();
            Way debt = null;
            Way Add(int kind, Vector3 far, Color colour, float width, string text, Color words, float weight, List<Way> into)
            {
                var way = new Way { Kind = kind, Far = far, Colour = colour, Width = width, Name = text, Words = words, Weight = weight };
                ways.Add(way);
                into.Add(way);
                return way;
            }

            // wants: rose, ahead from the brow toward the market that serves each
            for (int k = 0; k < 5; k++)
            {
                float w = Drives.Share(mind, false, k);
                if (w >= .015f) Add(Wanted, Market(DesireMarkets[k]), Rose, 1 + 22 * w, Named(false, k), RoseWords, w, wants);
            }

            // fears: ice, from where each threatens to the back of the head
            bool employed = now.Employed && now.Industry >= 0;
            for (int k = 0; k < 5; k++)
            {
                float w = Drives.Share(mind, true, k);
                if (w < .015f) continue;
                Vector3 from = k == 0 ? employed ? MarketOf(now.Industry) + Vector3.up * 1.6f : land.ValleyFloor(0, place.z - 4) : Market(FearMarkets[k]);
                Add(Feared, from, Ice, 1 + 16 * w, Named(true, k), IceWords, w, fears);
            }

            // debt arrives from the future (spending drawn on income not yet earned); a thin buffer is the valley below
            if (now.Debt > 500)
            {
                float w = Mathf.Clamp(now.DebtService * 1.6f, .05f, .2f);
                debt = Add(Feared, new Vector3(place.x, place.y + 6, land.CrestZ + 9), Ice, 1 + 16 * w, "Debt " + PersonLife.Money(now.Debt), IceWords, w, fears);
            }

            if (now.Runway < .25f)
            {
                float w = Mathf.Clamp01(1 - 4 * now.Runway) * .15f;
                Add(Feared, land.ValleyFloor(0, place.z - 1), Ice, 1 + 16 * w, null, IceWords, w, fears);
            }

            // income from its source
            double income = Math.Max(1, now.Earned + now.Transfers + now.CapitalIncome);
            void Income(Vector3 from, Color colour, Color words, double share, string text)
            {
                float w = Mathf.Sqrt(Mathf.Clamp01((float)share));
                Add(Earned, from, colour, 1.2f + 7 * w, text, words, (float)share, incomes);
            }

            if (now.Earned > 100)
            {
                int ind = industry >= 0 ? industry : now.Industry;
                Vector3 from = ind >= 0 ? Employer(land, ind, place) : land.ValleyFloor(.5f, place.z - 6);
                Income(from, now.SelfEmployed ? Gold : Blue, now.SelfEmployed ? GoldWords : BlueWords, now.Earned / income,
                    (now.SelfEmployed ? "Own business " : "Wages ") + PersonLife.Money(now.Earned));
            }

            if (now.Transfers > 100)
            {
                string pillar = now.SocialSecurity > 0 ? "SOCIAL SECURITY" : "OTHER FEDERAL";
                Vector3 from = new Vector3(place.x, HillLandscape.Bedrock, place.z);
                foreach (var p in HillFoundationLayer.Pillars)
                    if (p.Name == pillar) from = p.Base;
                // all of it: pension, health care and other help
                Income(from, Steel, Grey, now.Transfers / income, "From the state " + PersonLife.Money(now.Transfers));
            }

            if (now.CapitalIncome > 100)
                Income(land.CloudCenter, Gold, GoldWords, now.CapitalIncome / income, "From owning " + PersonLife.Money(now.CapitalIncome));
            var playerOf = snapshot.Players.PlayerOfPerson;
            if (now.FamilyDependent && now.SupportParent >= 0 && playerOf != null && now.SupportParent < playerOf.Length && playerOf[now.SupportParent] >= 0)
                Income(land.People[playerOf[now.SupportParent]], Blue, BlueWords, .3, "A parent's help");
            if (now.Inherited > 1000) Income(place + Vector3.up * 14 + Vector3.back * 4, Gold, GoldWords, .5, "Inherited " + PersonLife.Money(now.Inherited));

            // at most eight names: the three strongest of each pole, the chief income and debt, then whatever is next
            Comparison<Way> heavier = (x, y) => y.Weight.CompareTo(x.Weight);
            wants.Sort(heavier);
            fears.Sort(heavier);
            incomes.Sort(heavier);
            var named = new List<Way>();
            void Name(Way way)
            {
                if (way != null && way.Name != null && named.Count < MostNames && !named.Contains(way)) named.Add(way);
            }

            for (int i = 0; i < 3; i++)
            {
                if (i < wants.Count) Name(wants[i]);
                if (i < fears.Count) Name(fears[i]);
            }

            if (incomes.Count > 0) Name(incomes[0]);
            Name(debt);
            if (incomes.Count > 1) Name(incomes[1]);
            foreach (Way way in ways)
                if (!named.Contains(way)) way.Name = null;
            byWeight.Clear();
            byWeight.AddRange(named);
            byWeight.Sort(heavier);

            veil = new CutPiece(content.transform, "Dimmed behind");
            cut.Clear();
            cut.Fill = 0;
            cut.Quiet = 0;
            cut.Quad(new Vector3(-3, -3, 0), new Vector3(3, -3, 0), new Vector3(3, 3, 0), new Vector3(-3, 3, 0), new Color(.0016f, .002f, .0036f, .7f), 0);
            cut.Into(veil.Mesh, 8);
            cut.Quiet = .1f;
            owned.Add(veil.Mesh);

            over = new ScreenStage(content.transform, "Close-up words");
            ink = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1, 3296, false, 0, .2f));
            owned.Add(ink);
            ink.SetFloat("_FlowFreq", 1.6f);
            ink.SetFloat("_FlowSpeed", .5f);
            drawn = null;
            lines = null;
            plate = new CutPiece(over.At, "Plate");
            owned.Add(plate.Mesh);
            cut.Clear();
            cut.Fill = .42f;
            cut.Blade(Blade);
            Mesh bladeMesh = cut.Into(new Mesh { name = "Blade" }, 2);
            owned.Add(bladeMesh);
            for (int i = 0; i < MostThreats; i++) blade[i] = new CutPiece(over.At, "Threat", bladeMesh);
            for (int i = 0; i < MostNames; i++)
            {
                titles[i] = over.Label("Name", 23, Words);
                titles[i].text = i < named.Count ? named[i].Name : "";
                if (i < named.Count) titles[i].color = named[i].Words;
            }

            string who = "Synthetic person #" + life.Person + ", " + (int)now.Age + " years old, by our model";
            string money = "takes home " + PersonLife.Money(now.Disposable) + " · spends " + PersonLife.Money(now.Spending) +
                           (now.Saving >= 0 ? " · saves " + PersonLife.Money(now.Saving) : "") +
                           (mind.Drawn > 0 ? " · from savings " + PersonLife.Money(mind.Drawn) : "") + (mind.Borrowed > 0 ? " · borrows " + PersonLife.Money(mind.Borrowed) : "");
            string memory = "owns " + PersonLife.Money(Math.Max(0, now.Wealth + now.Debt)) + " · owes " + PersonLife.Money(now.Debt);
            string[] said = { who, money, memory };
            for (int i = 0; i < own.Length; i++)
            {
                own[i] = over.Label("Who", i == 0 ? 25 : 22, i == 0 ? Words : i == 1 ? Grey : GoldWords, TextAlignmentOptions.Left);
                own[i].text = said[i];
            }

            come = 0;
            foreach (var t in titles) t.transform.localRotation = Quaternion.identity;
            panelsAt = -1;
            nextPanels = 0;
            for (int i = 0; i < MostNames; i++) sizes[i] = titles[i].GetPreferredValues(titles[i].text);
            for (int i = 0; i < own.Length; i++) sizes[MostNames + i] = own[i].GetPreferredValues(own[i].text);
            laid = false;
        }

        /// <summary>The employer: the nearest named firm seat on the industry's hill, else its market.</summary>
        Vector3 Employer(HillLandscape land, int industry, Vector3 place)
        {
            var towers = snapshot.Land.Towers;
            Vector3 best = industry < land.Hills.Length ? land.Market(industry) : land.ValleyFloor(.4f, place.z - 6);
            float d = float.MaxValue;
            for (int t = 0; t < towers.Length; t++)
            {
                if (towers[t].Industry != industry) continue;
                Vector3 at = HillActivityLayer.CompanyPosition(t);
                if (at == Vector3.zero) continue;
                float e = Vector3.Distance(at, place);
                if (e < d)
                {
                    d = e;
                    best = at;
                }
            }

            return best;
        }

        // ------------------------------------------------------------------ where the names and blades stand on the screen

        /// <summary>A world point of this land in the overlay's units from the top left; false behind the camera.</summary>
        bool Seen(Camera cam, Vector3 local, float pixel, out Vector2 at)
        {
            Vector3 p = cam.WorldToScreenPoint(transform.TransformPoint(local));
            at = new Vector2(p.x / pixel, (Screen.height - p.y) / pixel);
            return p.z > .1f;
        }

        bool Free(Rect box, Vector2 screen)
        {
            if (box.xMin < 14 || box.yMin < 14 || box.xMax > screen.x - 14 || box.yMax > screen.y - 14) return false;
            for (int i = 0; i < takenCount; i++)
                if (taken[i].Overlaps(box)) return false;
            return true;
        }

        void Take(Rect box) => taken[takenCount++] = box;

        /// <summary>Whether any of the lines runs through a box of the screen.</summary>
        bool Crossed(Rect box)
        {
            foreach (Way way in ways)
                for (int s = 1; s < way.Count; s++)
                {
                    Vector2 a = way.Seen[s - 1], d = way.Seen[s] - a;
                    float from = 0, to = 1;
                    if (Clip(-d.x, a.x - box.xMin, ref from, ref to) && Clip(d.x, box.xMax - a.x, ref from, ref to) &&
                        Clip(-d.y, a.y - box.yMin, ref from, ref to) && Clip(d.y, box.yMax - a.y, ref from, ref to))
                        return true;
                }

            return false;
        }

        static bool Clip(float p, float q, ref float from, ref float to)
        {
            if (Mathf.Abs(p) < 1e-6f) return q >= 0;
            float r = q / p;
            if (p < 0)
            {
                if (r > to) return false;
                if (r > from) from = r;
            }
            else
            {
                if (r < from) return false;
                if (r < to) to = r;
            }

            return true;
        }

        static Vector2 Toward(float side, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(side * Mathf.Cos(a), -Mathf.Sin(a));
        }

        /// <summary>The lines of one kind from their root on the head, fanned over an arc in the order in which their places lie
        /// from high to low, so that none cross. One whose place lies in its own part of the arc, near enough, ends there.</summary>
        void Fan(Camera cam, float pixel, Vector2 screen, int kind, Vector2 root, float side, float high, float low, float longer)
        {
            fan.Clear();
            foreach (Way way in ways)
            {
                if (way.Kind != kind) continue;
                Seen(cam, way.Far, pixel, out Vector2 at);
                way.Lean = Mathf.Atan2(root.y - at.y, side * (at.x - root.x));
                int k = fan.Count;
                while (k > 0 && fan[k - 1].Lean < way.Lean) k--;
                fan.Insert(k, way);
            }

            for (int i = 0; i < fan.Count; i++)
            {
                Way way = fan[i];
                float degrees = fan.Count > 1 ? Mathf.Lerp(high, low, i / (fan.Count - 1f)) : .5f * (high + low);
                // the unnamed are the slight ones: short
                Vector2 out_ = Toward(side, degrees), end = root + out_ * (longer * (way.Name == null ? .55f : i % 2 == 0 ? 1 : .92f));
                Seen(cam, way.Far, pixel, out Vector2 place);
                Vector2 to = place - root;
                float off = Vector2.Angle(to, out_), far = to.magnitude;
                bool arrives = way.Name != null && off < 14 && far > .6f * longer && far < longer * Longest / Long && place.x > 40 && place.y > 40 &&
                               place.x < screen.x - 40 && place.y < screen.y - 40;
                if (arrives) end = place;
                // it curves: out of the head level, and then up or down to its end; what comes into the neck, from below
                Vector2 span = end - root, bend = root + (kind == Earned ? new Vector2(span.x * .12f, span.y * .66f) : new Vector2(span.x * .52f, span.y * .12f));
                way.Count = 0;
                for (int s = 0; s < Points; s++)
                {
                    float t = s / (Points - 1f), u = 1 - t;
                    Vector2 p = u * u * root + 2 * u * t * bend + t * t * end;
                    // it stops at the screen's edge and under no panel
                    if (p.x < 10 || p.y < 10 || p.x > screen.x - 10 || p.y > screen.y - 10 || s > 2 && Under(p)) break;
                    way.Seen[s] = p;
                    way.Count = s + 1;
                }

                way.Lean = arrives && way.Count == Points ? 1 : 0;
            }
        }

        /// <summary>Whether a point of the screen lies under a panel.</summary>
        bool Under(Vector2 p)
        {
            for (int i = 0; i < takenCount; i++)
                if (taken[i].Contains(p)) return true;
            return false;
        }

        /// <summary>All the lines into one mesh on the screen's plane; an end that reaches no place fades out.</summary>
        void Draw(float pixel)
        {
            var b = new LineMeshBuilder();
            foreach (Way way in ways)
            {
                if (way.Count < 2) continue;
                int n = way.Count;
                // what flows to the head runs from its far end
                bool inward = way.Kind != Wanted, arrives = way.Lean > .5f;
                for (int s = 0; s < n; s++)
                {
                    int k = inward ? n - 1 - s : s;
                    float t = k / (n - 1f), there = arrives ? 1 : Mathf.Lerp(1, .12f, Mathf.InverseLerp(.62f, 1, t));
                    Color c = way.Colour;
                    c.a = there;
                    float width = way.Width * pixel * Mathf.Lerp(.5f, 1, there);
                    points[s] = new LinePoint(ScreenStage.V(way.Seen[k], .5f), c, width, 0, 1);
                }

                if (n == Points) b.AddFlowPath(points, Cut.Undimmed, .012f);
                else
                {
                    var part = new LinePoint[n];
                    Array.Copy(points, part, n);
                    b.AddFlowPath(part, Cut.Undimmed, .012f);
                }

                // an arrowhead where a want reaches its market
                if (!arrives || way.Kind != Wanted) continue;
                Vector2 z = way.Seen[n - 1], d = (z - way.Seen[n - 3]).normalized, aside = new Vector2(-d.y, d.x);
                float l = 9 + way.Width * .6f;
                Vector3 first = ScreenStage.V(z - d * l + aside * (l * .55f), .5f), tip = ScreenStage.V(z, .5f), last = ScreenStage.V(z - d * l - aside * (l * .55f), .5f);
                b.AddSegment(first, tip, way.Colour, Mathf.Max(1.5f, way.Width * .5f) * pixel, 0, Cut.Undimmed);
                b.AddSegment(tip, last, way.Colour, Mathf.Max(1.5f, way.Width * .5f) * pixel, 0, Cut.Undimmed);
            }

            if (drawn != null) Destroy(drawn);
            drawn = b.ToMesh("Close-up lines");
            if (lines == null)
            {
                lines = AddMesh("Close-up lines", drawn, ink);
                lines.transform.SetParent(over.At, false);
            }
            else lines.GetComponent<MeshFilter>().sharedMesh = drawn;
        }

        static Rect Box(Vector2 centre, Vector2 need) => new Rect(centre.x - need.x * .5f - 4, centre.y - need.y * .5f - 1, need.x + 8, need.y + 2);

        void Lay(Camera cam, float pixel, Rect card)
        {
            var screen = new Vector2(Screen.width, Screen.height) / pixel;
            bool tall = screen.y > screen.x;
            takenCount = 0;
            // the HUD's own places
            foreach (Rect panel in panels)
                if (takenCount < 14)
                    Take(Rect.MinMaxRect(panel.xMin / pixel, screen.y - panel.yMax / pixel, panel.xMax / pixel, screen.y - panel.yMin / pixel));
            Take(tall ? new Rect(0, 1375, screen.x, screen.y - 1375) : new Rect(0, screen.y - 100, screen.x, 100));
            if (!tall) Take(new Rect(0, screen.y - 185, 640, 90));
            held = default;
            if (card.width > 0)
            {
                float k = UiFactory.CanvasScale / pixel;
                held = Rect.MinMaxRect(card.xMin * k, screen.y - card.yMax * k, card.xMax * k, screen.y - card.yMin * k);
                Take(held);
            }

            // the head's place on the screen
            HeadShape shape = HeadShapes.Get(HeadShapes.Anyone);
            Vector2 low = new Vector2(float.MaxValue, float.MaxValue), high = -low;
            foreach (Vector3 local in shape.Points)
            {
                if (!Seen(cam, transform.InverseTransformPoint(head.World(local)), pixel, out Vector2 at)) continue;
                low = Vector2.Min(low, at);
                high = Vector2.Max(high, at);
            }

            Rect of = Rect.MinMaxRect(low.x - 8, low.y - 8, high.x + 8, high.y + 8);

            // the roots lie just inside the outline: the head is drawn over the lines, so they come out from under it
            bool ahead = Seen(cam, transform.InverseTransformPoint(head.World(shape.Brow)), pixel, out Vector2 brow) &
                         Seen(cam, transform.InverseTransformPoint(head.World(new Vector3(0, .12f, -.095f))), pixel, out Vector2 back) &
                         Seen(cam, transform.InverseTransformPoint(head.World(new Vector3(0, shape.Foot + .04f, -.035f))), pixel, out Vector2 nape);
            // lines, blades and words belong to a head: while it is behind the camera or beside the picture there are none
            bool there = ahead && of.Overlaps(new Rect(0, 0, screen.x, screen.y));
            if (lines != null) lines.gameObject.SetActive(there);
            plate.Shown = there;
            for (int i = 0; i < own.Length; i++) own[i].gameObject.SetActive(there);
            Array.Clear(stands, 0, stands.Length);
            if (!there)
            {
                for (int i = 0; i < MostThreats; i++) blade[i].Shown = false;
                for (int i = 0; i < MostNames; i++) titles[i].gameObject.SetActive(false);
                return;
            }

            float face = brow.x >= back.x ? 1 : -1;
            float longer = tall ? Long * .9f : Long;
            Fan(cam, pixel, screen, Wanted, brow + new Vector2(-9 * face, 2), face, 62, -24, longer);
            Fan(cam, pixel, screen, Feared, back + new Vector2(12 * face, 0), -face, 58, -16, longer);
            Fan(cam, pixel, screen, Earned, nape, -face, -34, -74, longer * .85f);
            Draw(pixel);
            Take(of);

            // the blades on the named fears, their points toward the head, before the names take their room
            int threat = 0;
            foreach (Way way in byWeight)
            {
                if (way.Kind != Feared || threat >= MostThreats || way.Count < 12) continue;
                float length = Mathf.Max(30, 170 * Mathf.Sqrt(way.Weight));
                int s = Mathf.RoundToInt(.5f * (Points - 1));
                s = Mathf.Min(s, way.Count - 2);
                Vector2 at = way.Seen[s], toward = (way.Seen[s - 1] - way.Seen[s + 1]).normalized;
                Take(new Rect(at - Vector2.one * (length * .25f), Vector2.one * (length * .5f)));
                CutPiece piece = blade[threat++];
                piece.Shown = true;
                piece.At.localPosition = ScreenStage.V(at);
                piece.At.localScale = Vector3.one * length;
                piece.At.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-toward.y, toward.x) * Mathf.Rad2Deg);
            }

            for (int i = threat; i < MostThreats; i++) blade[i].Shown = false;

            // the names: each at the far end of its own line, the weightiest first
            int n = 0;
            foreach (Way way in byWeight)
            {
                if (n >= MostNames || way.Count < 2) continue;
                int slot = -1;
                for (int i = 0; i < MostNames; i++)
                    if (titles[i].text == way.Name) slot = i;
                if (slot < 0) continue;
                n++;
                Vector2 need = sizes[slot], end = way.Seen[way.Count - 1], on = (end - way.Seen[Mathf.Max(0, way.Count - 4)]).normalized,
                    aside = new Vector2(-on.y, on.x);
                Rect box = default;
                bool placed = false;
                float past = .5f * (Mathf.Abs(on.x) * need.x + Mathf.Abs(on.y) * need.y) + 8;
                for (int t = 0; t < 5 * 4 && !placed; t++)
                {
                    float shift = (t % 5) switch { 0 => 0, 1 => 1, 2 => -1, 3 => 2, _ => -2 } * (need.y + 4);
                    box = Box(end + on * (past + 14 * (t / 5)) + aside * shift, need);
                    placed = Free(box, screen) && !Crossed(box);
                }

                // no room past the end: beside the line, from the end back toward the head
                for (int t = 0; t < 2 * (Points - 6) && !placed; t++)
                {
                    int s = way.Count - 1 - t / 2;
                    if (s < 6) break;
                    Vector2 along = (way.Seen[s] - way.Seen[s - 1]).normalized, over_ = new Vector2(-along.y, along.x) * (t % 2 == 0 ? 1 : -1);
                    float extent = .5f * (Mathf.Abs(over_.x) * need.x + Mathf.Abs(over_.y) * need.y) + 12;
                    box = Box(way.Seen[s] + over_ * extent, need);
                    placed = Free(box, screen) && !Crossed(box);
                }

                stands[slot] = placed;
                if (!placed) continue;
                Take(box);
                titles[slot].transform.localPosition = ScreenStage.V(box.center);
            }

            // a name whose line does not reach the picture has no place
            for (int i = 0; i < MostNames; i++) titles[i].gameObject.SetActive(stands[i]);

            // who they are: under the chin where no line runs, or else lower, or beside the head
            float wide = 0;
            for (int i = 0; i < own.Length; i++) wide = Mathf.Max(wide, sizes[MostNames + i].x);
            float height = 3 * 30 + 12;
            Rect said = default;
            bool found = false;
            for (int t = 0; t < 3 * 9 && !found; t++)
            {
                float y = of.yMax + 8 + 34 * (t / 3);
                float x = (t % 3) switch { 0 => face > 0 ? nape.x + 40 : nape.x - 40 - wide, 1 => of.center.x - wide * .5f, _ => face > 0 ? of.xMax + 26 : of.xMin - 26 - wide };
                said = new Rect(x, y, wide, height);
                found = Free(said, screen) && !Crossed(said);
            }

            for (int t = 0; t < 40 && !found; t++)
            {
                said = new Rect(of.center.x - wide * .5f + (t % 5 - 2) * 130, of.yMin - height - 20 - 40 * (t / 5), wide, height);
                found = Free(said, screen) && !Crossed(said);
            }

            if (!found) said = new Rect((screen.x - wide) * .5f, of.yMax + 30, wide, height);
            Take(said);
            for (int i = 0; i < own.Length; i++) own[i].transform.localPosition = ScreenStage.V(new Vector2(said.x, said.y + 21 + 30 * i));
            cut.Clear();
            cut.Fill = 0;
            cut.Quiet = 0;
            var dark = new Color(.002f, .003f, .006f, .82f);
            cut.Quad(ScreenStage.V(new Vector2(said.x - 14, said.y - 2)), ScreenStage.V(new Vector2(said.xMax + 14, said.y - 2)),
                ScreenStage.V(new Vector2(said.xMax + 14, said.yMax + 2)), ScreenStage.V(new Vector2(said.x - 14, said.yMax + 2)), dark, 0);
            cut.Quiet = .1f;
            cut.Into(plate.Mesh, 4000);
            plate.At.localPosition = new Vector3(0, 0, 3);
        }

        void Clear()
        {
            foreach (var o in owned)
                if (o) Destroy(o);
            owned.Clear();
            if (drawn) Destroy(drawn);
            drawn = null;
            lines = null;
            over?.Destroy();
            over = null;
            if (content) Destroy(content);
            content = null;
            ways.Clear();
            head = null;
        }

        void OnDestroy() => Clear();
    }
}
