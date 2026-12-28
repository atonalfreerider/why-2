using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Director;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;

namespace Why.Economy.Layers
{
    /// <summary>
    /// One person up close (view "atom", stop 15 of the tour): their head, its neck on their place on the hillside (their
    /// household's hill at the rung of their income rank), with the mind in it half rose, half ice as fear has of the motive.
    /// Rose lines go from the brow to the markets that serve each want (assumed from psyche.json's "served by"); ice lines
    /// come from what each fear moves away from (losing the job, loneliness, violence, illness, ending without a family;
    /// debt; a thin buffer) to the back of the head, each carrying a cut blade; income comes from its source in blue (work),
    /// gold (what they own) and steel (government). At most eight of these are named, and three lines beside the head say
    /// who it is, what they earn, spend and save, and what they own and owe. The world behind is dimmed. A synthetic person;
    /// motives and places are model assumptions.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillCloseUpLayer : GraphLayer
    {
        public override int Order => 62;

        const int Points = 49, Straight = 14, MostNames = 8, MostThreats = 8;

        static readonly int HeadKey = EconomyEmphasis.Key("person.atom"), LineKey = EconomyEmphasis.Key("person.pulls");

        /// <summary>Desires and the industries assumed to serve them (psyche.json "served by"), in DesireIds order.</summary>
        static readonly string[] DesireMarkets = { "hospitality", "entertainment", "legal", "real_estate", "trade" };
        /// <summary>Fears and where their threat stands (starvation: the employer, i.e. losing the job), in FearIds order.</summary>
        static readonly string[] FearMarkets = { "", "internet", "state_local", "health", "other_services" };

        // the lines' colours (their hues as the legend's) and the words' (linear)
        static readonly Color Gold = new Color(1, .70f, .20f), Blue = new Color(.36f, .70f, 1), Steel = new Color(.55f, .66f, .80f),
            Rose = new Color(1, .22f, .46f), Ice = new Color(.42f, .80f, 1f), Blade = new Color(.20f, .58f, .95f),
            Words = new Color(.93f, .95f, .98f), Grey = new Color(.62f, .68f, .76f), RoseWords = new Color(1f, .55f, .70f), IceWords = new Color(.62f, .85f, 1f),
            GoldWords = new Color(1f, .79f, .38f), BlueWords = new Color(.55f, .75f, 1f);

        /// <summary>A line that comes to or goes from the head, seen as its points from the head outward.</summary>
        sealed class Way
        {
            public readonly Vector3[] At = new Vector3[Points];
            public readonly Vector2[] Seen = new Vector2[Points];
            public int Count;
            public string Name;
            public Color Colour;
            public float Weight;
            public bool Threat;
            /// <summary>Where it turns off to its end; 0 if it goes there at once.</summary>
            public int Knee;
        }

        ScreenStage over;
        GameObject content;
        Head head;
        MeshRenderer lines;
        CutPiece veil, plate;
        readonly CutPiece[] blade = new CutPiece[MostThreats];
        readonly TextMeshPro[] name = new TextMeshPro[MostNames], own = new TextMeshPro[3];
        readonly List<Way> ways = new List<Way>();
        readonly Rect[] taken = new Rect[MostNames + MostThreats + 10];
        readonly Cut cut = new Cut();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        LandFrame frame;
        LandSnapshot snapshot;
        int version = -1, shardsFor = -1, takenCount;
        int[] shards;
        float fear, nextLook;
        readonly Vector2[] seenAt = new Vector2[3], sizes = new Vector2[MostNames + 3];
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
                if (content != null && content.activeSelf) content.SetActive(false);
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
            float alpha = EconomyEmphasis.Get(HeadKey), pulls = EconomyEmphasis.Get(LineKey);
            head.Alpha = alpha;
            EconomyEmphasis.Apply(lines, LineKey);

            float far = 600, tall = far * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
            veil.At.SetPositionAndRotation(cam.transform.position + cam.transform.forward * far, cam.transform.rotation);
            veil.At.localScale = new Vector3(tall * Mathf.Max(1, cam.aspect) / 2.5f, tall / 2.5f, 1);
            veil.Look(pulls, 1);

            float pixel = Mathf.Max(.2f, Mathf.Min(Screen.width, Screen.height) / 1080f);
            over.Over(cam, 2, pixel);
            Rect card = default;
            var director = DirectorMode.Current;
            if (director != null && director.TourRunning) director.TryGetCardRect(out card);
            var screen = new Vector2(Screen.width, Screen.height);
            // the words are laid out anew when the picture under them has moved by a few pixels
            bool moved = !laid || card != seenCard || screen != seenScreen;
            for (int i = 0; i < seenAt.Length; i++)
            {
                Seen(cam, i == 0 ? PersonFocus.Place : i == 1 ? PersonFocus.Mind + Vector3.right * 5 : PersonFocus.Place + Vector3.forward * 30, pixel, out Vector2 at);
                if (Mathf.Abs(at.x - seenAt[i].x) + Mathf.Abs(at.y - seenAt[i].y) > 3) moved = true;
                if (moved) seenAt[i] = at;
            }

            if (moved)
            {
                laid = true;
                seenCard = card;
                seenScreen = screen;
                Lay(cam, pixel, card);
            }

            float words = Mathf.Min(alpha, pulls);
            for (int i = 0; i < MostNames; i++) name[i].alpha = words;
            for (int i = 0; i < own.Length; i++) own[i].alpha = words;
            plate.Look(words, 1);
            for (int i = 0; i < MostThreats; i++) blade[i].Look(pulls, 1.1f);

            // the person looks now at one of what they fear, now at one of what they want
            if ((float)FlowClock.Seconds >= nextLook || (float)FlowClock.Seconds < nextLook - 4)
            {
                nextLook = (float)FlowClock.Seconds + 1.8f;
                if (ways.Count > 0)
                {
                    Way way = ways[Mathf.Abs(Mathf.FloorToInt((float)FlowClock.Seconds / 1.8f) * 7) % ways.Count];
                    head.Glance(transform.TransformPoint(way.At[way.Count / 2]), 1.2f);
                }
            }

            head.Tick();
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
            Vector3 brow = transform.InverseTransformPoint(head.World(shape.Brow)),
                back = transform.InverseTransformPoint(head.World(new Vector3(0, .12f, -.095f))),
                neck = place + Vector3.up * .5f;

            var b = new LineMeshBuilder();
            Vector3 Market(string id)
            {
                var ind = data.IndustryById(id);
                return ind == null ? land.ValleyFloor(.3f, place.z - 8) : land.Market(ind.Index);
            }

            Vector3 MarketOf(int i) => i >= 0 && i < land.Hills.Length ? land.Market(i) : land.ValleyFloor(.4f, place.z - 6);

            var wants = new List<Way>();
            var fears = new List<Way>();
            var incomes = new List<Way>();
            Way debt = null;
            Vector3 forward = brow - back;
            forward.y = 0;
            forward.Normalize();
            // the screen's right in the view's own pose: a pole's lines leave the head fanned in the order of their ends, so none cross at the start
            Vector3 right = Quaternion.Euler(0, (ViewPresets.Get("atom") ?? HillPresets.Person("atom")).Pose().Yaw, 0) * Vector3.right;
            void Fan(List<(float w, Vector3 far, float width, string name)> of, Vector3 from, Vector3 ahead, Color colour, Color words, bool wish, List<Way> into)
            {
                float sign = Mathf.Sign(Vector3.Dot(ahead, right));
                // the one whose end lies furthest the way the fan points lies lowest
                of.Sort((x, y) => (sign * Vector3.Dot(y.far, right)).CompareTo(sign * Vector3.Dot(x.far, right)));
                for (int i = 0; i < of.Count; i++)
                {
                    float turn = (of.Count > 1 ? Mathf.Lerp(6, 68, i / (of.Count - 1f)) : 30) * Mathf.Deg2Rad;
                    Vector3 out_ = ahead * Mathf.Cos(turn) + Vector3.up * Mathf.Sin(turn);
                    Way way = Arc(b, land, from, of[i].far, colour, of[i].width, wish, !wish, of[i].name, words, of[i].w, out_);
                    way.Threat = !wish;
                    into.Add(way);
                }
            }

            // wants: rose, from the brow forward and over to the market that serves each
            var drawn = new List<(float, Vector3, float, string)>();
            for (int k = 0; k < 5; k++)
            {
                float w = Drives.Share(mind, false, k);
                if (w < .015f) continue;
                drawn.Add((w, Market(DesireMarkets[k]), 1 + 22 * w, Drives.Word(false, k) + " " + Of100(w)));
            }

            Fan(drawn, brow, forward, Rose, RoseWords, true, wants);

            // fears: ice, from where each threatens to the back of the head
            drawn.Clear();
            bool employed = now.Employed && now.Industry >= 0;
            for (int k = 0; k < 5; k++)
            {
                float w = Drives.Share(mind, true, k);
                if (w < .015f) continue;
                Vector3 from = k == 0 ? employed ? MarketOf(now.Industry) + Vector3.up * 1.6f : land.ValleyFloor(0, place.z - 4) : Market(FearMarkets[k]);
                drawn.Add((w, from, 1 + 16 * w, Drives.Word(true, k) + " " + Of100(w)));
            }

            // debt arrives from the future (spending drawn on income not yet earned); a thin buffer is the valley below
            string debtName = null;
            if (now.Debt > 500)
            {
                float w = Mathf.Clamp(now.DebtService * 1.6f, .05f, .2f);
                debtName = "Debt " + PersonLife.Money(now.Debt);
                drawn.Add((w, new Vector3(place.x, place.y + 6, land.CrestZ + 9), 1 + 16 * w, debtName));
            }

            if (now.Runway < .25f)
            {
                float w = Mathf.Clamp01(1 - 4 * now.Runway) * .15f;
                drawn.Add((w, land.ValleyFloor(0, place.z - 1), 1 + 16 * w, null));
            }

            Fan(drawn, back, -forward, Ice, IceWords, false, fears);
            if (debtName != null) debt = fears.Find(w => w.Name == debtName);

            // income from its source
            double income = Math.Max(1, now.Earned + now.Transfers + now.CapitalIncome);
            void Income(Vector3 from, Color colour, Color words, double share, string text)
            {
                float w = Mathf.Sqrt(Mathf.Clamp01((float)share));
                incomes.Add(Arc(b, land, neck, from, colour, 1.2f + 7 * w, false, false, text, words, (float)share));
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
                Income(from, Steel, Grey, now.Transfers / income, (now.SocialSecurity > 0 ? "Social Security " : "Government ") + PersonLife.Money(now.Transfers));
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

            Mesh mesh = b.ToMesh("Close-up lines");
            owned.Add(mesh);
            Material material = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1, 3296, false, 0, .2f));
            owned.Add(material);
            material.SetFloat("_FlowFreq", 1.6f);
            material.SetFloat("_FlowSpeed", .5f);
            lines = AddMesh("Close-up lines", mesh, material);
            lines.transform.SetParent(content.transform, false);

            veil = new CutPiece(content.transform, "Dimmed behind");
            cut.Clear();
            cut.Fill = 0;
            cut.Quiet = 0;
            cut.Quad(new Vector3(-3, -3, 0), new Vector3(3, -3, 0), new Vector3(3, 3, 0), new Vector3(-3, 3, 0), new Color(.0016f, .002f, .0036f, .7f), 0);
            cut.Into(veil.Mesh, 8);
            cut.Quiet = .1f;
            owned.Add(veil.Mesh);

            over = new ScreenStage(content.transform, "Close-up words");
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
                name[i] = over.Label("Name", 23, Words);
                name[i].text = i < named.Count ? named[i].Name : "";
                if (i < named.Count) name[i].color = named[i].Colour;
            }

            string who = "Synthetic person #" + life.Person + ", " + (int)now.Age + " years old";
            string money = "takes home " + PersonLife.Money(now.Disposable) + " · spends " + PersonLife.Money(now.Spending) +
                           (now.Saving >= 0 ? " · saves " + PersonLife.Money(now.Saving) : " · borrows " + PersonLife.Money(-now.Saving));
            string memory = "owns " + PersonLife.Money(Math.Max(0, now.Wealth + now.Debt)) + " · owes " + PersonLife.Money(now.Debt);
            string[] said = { who, money, memory };
            for (int i = 0; i < own.Length; i++)
            {
                own[i] = over.Label("Who", i == 0 ? 25 : 22, i == 0 ? Words : i == 1 ? Grey : GoldWords, TextAlignmentOptions.Left);
                own[i].text = said[i];
            }

            foreach (var t in name) t.transform.localRotation = Quaternion.identity;
            for (int i = 0; i < MostNames; i++) sizes[i] = name[i].GetPreferredValues(name[i].text);
            for (int i = 0; i < own.Length; i++) sizes[MostNames + i] = own[i].GetPreferredValues(own[i].text);
            laid = false;
        }

        static string Of100(float share) => Mathf.RoundToInt(100 * share).ToString(System.Globalization.CultureInfo.InvariantCulture);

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

        /// <summary>A line over the ground between the head and a place, its points kept from the head outward; an arrowhead at
        /// the far end if it pulls there. <paramref name="inward"/>: it flows toward the head.</summary>
        Way Arc(LineMeshBuilder b, HillLandscape land, Vector3 head, Vector3 far, Color colour, float width, bool arrow, bool inward, string name, Color words, float weight, Vector3 out_ = default)
        {
            var way = new Way { Name = name, Colour = words, Weight = weight, Count = Points };
            float lift = 1.5f + Vector3.Distance(head, far) * .14f;
            // one that leaves the head its own way goes straight out so far and then over to its end
            const float Reach = 4.2f;
            int straight = out_ == default ? 0 : Straight;
            Vector3 q0 = head + out_ * Reach, q1 = q0 + out_ * (Reach * .5f), q2 = Vector3.Lerp(q0, far, .5f) + Vector3.up * lift;
            for (int s = 0; s < Points; s++)
            {
                Vector3 p;
                if (s < straight) p = Vector3.Lerp(head, q0, s / (float)straight);
                else
                {
                    float t = (s - straight) / (Points - 1f - straight), u = 1 - t;
                    p = straight == 0
                        ? Vector3.Lerp(head, far, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * lift
                        : q0 * (u * u * u) + q1 * (3 * u * u * t) + q2 * (3 * u * t * t) + far * (t * t * t);
                }

                if (s > straight) p.y = Mathf.Max(p.y, land.Ground(p.x, p.z) + .4f);
                way.At[s] = p;
            }

            way.Knee = straight;

            // the flow runs as the points do: to the head for what comes in
            bool toHead = inward || !arrow;
            var pts = new LinePoint[Points];
            for (int s = 0; s < Points; s++) pts[s] = new LinePoint(way.At[toHead ? Points - 1 - s : s], colour, width, .006f * width, 1);
            b.AddFlowPath(pts, EconomyEmphasis.Id(LineKey), .6f);
            if (arrow)
            {
                Vector3 a = way.At[Points - 4], z = way.At[Points - 1], d = (z - a).normalized, side = Vector3.Cross(d, Vector3.up).normalized;
                float l = .35f + width * .02f;
                b.AddPolyline(new[] { z - d * l + side * l * .5f, z, z - d * l - side * l * .5f }, colour, Mathf.Max(1.5f, width * .5f), .03f, EconomyEmphasis.Id(LineKey), 1);
            }

            ways.Add(way);
            return way;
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

        /// <summary>Whether a box stands nearer to this line than to any other.</summary>
        bool Own(Rect box, Way mine)
        {
            float own = Apart(box, mine);
            foreach (Way way in ways)
                if (way != mine && Apart(box, way) < own + 12) return false;
            return true;
        }

        static float Apart(Rect box, Way way)
        {
            float best = float.MaxValue;
            for (int k = 0; k < 9; k++)
            {
                var p = new Vector2(Mathf.Lerp(box.xMin, box.xMax, k % 3 * .5f), Mathf.Lerp(box.yMin, box.yMax, k / 3 * .5f));
                for (int s = 1; s < way.Count; s++)
                {
                    Vector2 a = way.Seen[s - 1], d = way.Seen[s] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude));
                    best = Mathf.Min(best, (p - a - d * t).sqrMagnitude);
                }
            }

            return Mathf.Sqrt(best);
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

        /// <summary>Where on a way, from the head, it first is so far from the middle of the head.</summary>
        static bool Knot(Way way, Vector2 middle, float far, out Vector2 at, out Vector2 toward)
        {
            for (int s = 1; s < way.Count; s++)
            {
                float d = Vector2.Distance(way.Seen[s], middle);
                if (d < far) continue;
                float before = Vector2.Distance(way.Seen[s - 1], middle);
                at = Vector2.Lerp(way.Seen[s - 1], way.Seen[s], d > before ? (far - before) / (d - before) : 1);
                toward = (way.Seen[s - 1] - way.Seen[s]).normalized;
                return true;
            }

            at = way.Seen[Mathf.Max(0, way.Count - 1)];
            toward = (middle - at).normalized;
            return false;
        }

        void Lay(Camera cam, float pixel, Rect card)
        {
            var screen = new Vector2(Screen.width, Screen.height) / pixel;
            bool tall = screen.y > screen.x;
            takenCount = 0;
            // the HUD's own places
            Take(tall ? new Rect(0, 0, screen.x, 395) : new Rect(0, 0, 665, 172));
            if (!tall) Take(new Rect(screen.x - 490, 0, 490, 200));
            Take(tall ? new Rect(0, 1375, screen.x, screen.y - 1375) : new Rect(0, screen.y - 100, screen.x, 100));
            if (!tall) Take(new Rect(0, screen.y - 185, 640, 90));
            held = default;
            if (card.width > 0)
            {
                float k = UiFactory.CanvasScale / pixel;
                held = Rect.MinMaxRect(card.xMin * k, screen.y - card.yMax * k, card.xMax * k, screen.y - card.yMin * k);
                Take(held);
            }

            // the tour's ring stands under the neck, its caption beside it
            if (card.width > 0 && Seen(cam, PersonFocus.Place + Vector3.down * 1.2f, pixel, out Vector2 marker))
                Take(tall ? new Rect(marker.x - 60, marker.y - 60, 460, 120) : new Rect(marker.x - 200, marker.y - 50, 260, 100));

            // the head's place on the screen
            HeadShape shape = HeadShapes.Get(HeadShapes.Anyone);
            Vector2 low = new Vector2(float.MaxValue, float.MaxValue), high = -low;
            void Include(Vector3 local)
            {
                if (!Seen(cam, transform.InverseTransformPoint(head.World(local)), pixel, out Vector2 at)) return;
                low = Vector2.Min(low, at);
                high = Vector2.Max(high, at);
            }

            Include(new Vector3(0, shape.Top, 0));
            Include(new Vector3(0, shape.Foot, 0));
            Include(shape.Brow);
            Include(shape.Chin);
            Include(new Vector3(0, .12f, -.1f));
            Include(new Vector3(.085f, .1f, 0));
            Include(new Vector3(-.085f, .1f, 0));
            if (low.x > high.x) low = high = screen * .5f;
            Rect of = Rect.MinMaxRect(low.x - 8, low.y - 8, high.x + 8, high.y + 8);
            Take(of);
            Vector2 middle = of.center;

            // who they are: right of the face, or left of the head where the card or the edge is in the way
            float wide = 0;
            for (int i = 0; i < own.Length; i++) wide = Mathf.Max(wide, sizes[MostNames + i].x);
            float height = 3 * 30 + 12;
            Rect said = default;
            bool found = false;
            for (int t = 0; t < 16 && !found; t++)
            {
                bool right = t % 2 == 0;
                float drop = (t % 8 / 2) switch { 0 => .62f, 1 => 1f, 2 => .3f, _ => 1.4f };
                said = new Rect(right ? of.xMax + 26 : of.xMin - 26 - wide, of.yMin + of.height * drop - height * .5f, wide, height);
                found = Free(said, screen) && (t >= 8 || !Crossed(said));
            }

            for (int t = 0; t < 8 && !found; t++)
            {
                said = new Rect((screen.x - wide) * .5f, of.yMax + 30 + 45 * t, wide, height);
                found = Free(said, screen);
            }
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

            foreach (Way way in ways)
            {
                way.Count = 0;
                for (int s = 0; s < Points; s++)
                {
                    if (!Seen(cam, way.At[s], pixel, out way.Seen[s])) break;
                    way.Count = s + 1;
                }
            }

            // the blades: on their ways, a little out from the head, their points toward it
            int threat = 0;
            foreach (Way way in ways)
            {
                if (!way.Threat || threat >= MostThreats || way.Count < 2) continue;
                float length = Mathf.Max(30, 190 * Mathf.Sqrt(way.Weight));
                Vector2 at = default, toward = default;
                float out_ = Mathf.Max(of.width, of.height) * .5f + 46;
                bool free = false;
                for (int t = 0; t < 10 && !free; t++)
                {
                    if (!Knot(way, middle, out_ + t * 40, out at, out toward)) break;
                    var box = new Rect(at - Vector2.one * (length * .35f), Vector2.one * (length * .7f));
                    free = Free(box, screen);
                    if (free) Take(box);
                }

                if (!free) continue;
                CutPiece piece = blade[threat++];
                piece.Shown = true;
                piece.At.localPosition = ScreenStage.V(at);
                piece.At.localScale = Vector3.one * length;
                piece.At.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-toward.y, toward.x) * Mathf.Rad2Deg);
            }

            for (int i = threat; i < MostThreats; i++) blade[i].Shown = false;

            // the names: each on its own way, where it crosses nothing taken
            int n = 0;
            foreach (Way way in ways)
            {
                if (way.Name == null || n >= MostNames || way.Count < 2) continue;
                int slot = -1;
                for (int i = 0; i < MostNames; i++)
                    if (name[i].text == way.Name) slot = i;
                if (slot < 0) continue;
                n++;
                Vector2 need = sizes[slot];
                Rect box = default;
                bool placed = false;
                float near = Mathf.Max(of.width, of.height) * .5f + (way.Threat ? 70 : 40);
                // beyond the point where it turns off, on the far side from the head
                if (way.Knee > 0 && way.Count > way.Knee && !held.Contains(way.Seen[way.Knee]))
                {
                    Vector2 knee = way.Seen[way.Knee];
                    float side = knee.x < middle.x ? -1 : 1;
                    for (int t = 0; t < 12 && !placed; t++)
                    {
                        float aside = (t / 4) * 24 + 12, up = (t % 4) switch { 0 => -10, 1 => 14, 2 => -34, _ => 38 };
                        Vector2 c = knee + new Vector2(side * (aside + need.x * .5f), up);
                        box = new Rect(c.x - need.x * .5f - 4, c.y - need.y * .5f - 1, need.x + 8, need.y + 2);
                        placed = Free(box, screen) && !Crossed(box);
                    }
                }

                // close beside its own line first; then a little further; at last anywhere free near its farthest point
                for (int t = 0; t < 3 * 18 * 2 && !placed; t++)
                {
                    int away = t / 36, ring = t % 36 / 2;
                    if (!Knot(way, middle, near + ring * 36, out Vector2 at, out Vector2 toward) || held.Contains(at)) continue;
                    var aside = new Vector2(-toward.y, toward.x) * (t % 2 == 0 ? 1 : -1);
                    float extent = .5f * (Mathf.Abs(aside.x) * need.x + Mathf.Abs(aside.y) * need.y) + 10 + 22 * away;
                    Vector2 c = at + aside * extent;
                    box = new Rect(c.x - need.x * .5f - 4, c.y - need.y * .5f - 1, need.x + 8, need.y + 2);
                    placed = Free(box, screen) && !Crossed(box) && (away == 2 ? Apart(box, way) < 70 : Own(box, way));
                }

                // beside any point of its line, from the head outward
                for (int t = 0; t < 40 * 8 && !placed; t++)
                {
                    if (!Knot(way, middle, near + t / 8 * 16, out Vector2 at, out Vector2 toward) || held.Contains(at)) continue;
                    var aside = new Vector2(-toward.y, toward.x) * (t % 2 == 0 ? 1 : -1);
                    float extent = .5f * (Mathf.Abs(aside.x) * need.x + Mathf.Abs(aside.y) * need.y) + 10 + 30 * (t % 8 / 2);
                    Vector2 c = at + aside * extent;
                    box = new Rect(c.x - need.x * .5f - 4, c.y - need.y * .5f - 1, need.x + 8, need.y + 2);
                    placed = Free(box, screen) && !Crossed(box) && Apart(box, way) < 90;
                }

                // at last anywhere free around where its line turns
                Vector2 turn_ = way.Seen[Mathf.Min(way.Count - 1, way.Knee > 0 ? way.Knee : 2)];
                for (int t = 0; t < 16 * 7 && !placed && !held.Contains(turn_); t++)
                {
                    float angle = t % 16 * Mathf.PI / 8, reach = 30 + 26 * (t / 16);
                    Vector2 c = turn_ + new Vector2(Mathf.Cos(angle) * (reach + need.x * .5f), Mathf.Sin(angle) * reach);
                    box = new Rect(c.x - need.x * .5f - 4, c.y - need.y * .5f - 1, need.x + 8, need.y + 2);
                    placed = Free(box, screen) && !Crossed(box) && Apart(box, way) < 90;
                }

                name[slot].gameObject.SetActive(placed);
                if (!placed) continue;
                Take(box);
                name[slot].transform.localPosition = ScreenStage.V(box.center);
            }
        }

        void Clear()
        {
            foreach (var o in owned)
                if (o) Destroy(o);
            owned.Clear();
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
