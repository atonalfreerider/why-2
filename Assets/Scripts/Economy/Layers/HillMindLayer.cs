using System;
using System.Globalization;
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
    /// Inside one decision (view "mind", stop 16 of the tour): a head in the middle, looking ahead and a little toward the
    /// viewer. What they want stands ahead, five cut bowls in rose as large as their share, each at the end of a road of
    /// cut plates from the brow as broad as the share; what they fear presses from behind, five blades in ice as large as
    /// theirs. Half the mind belongs to each pole, as fear has of the motive (the only place where the shards take these
    /// two colours). Money comes in at the nape as a flat stream and runs on under the chin (spent); what is saved bends
    /// down at the neck, in gold, to the pile of what they own; what they take out of it comes up the same way, and what is
    /// borrowed comes from ahead, in rose. Two piles of
    /// plates on one scale say what is owned and owed.
    /// <para>The picture is laid out in the pixels of a 1920 x 1080 screen (upright: 1080 x 2160) on a stage that faces the
    /// view's pose, fitted beside the tour's card when that is up. Nothing is built while the view is closed; while it is
    /// open only what changes is cut again (a change of group glides for half a second), and nothing is allocated in a
    /// frame in which nothing changes.</para>
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillMindLayer : GraphLayer
    {
        public override int Order => 61;

        const float Glide = .5f, Turn = 108, EventEvery = 1.4f, Flight = .9f;

        static readonly int Key = EconomyEmphasis.Key("hills.mind");

        // ------------------------------------------------------------------ the two layouts (pixels, y down)

        sealed class Layout
        {
            public Vector2 Size, Title, Small, WantHead, FearHead, Head;    // Head: across, and the neck's cut
            public float SentenceWide;
            public float HeadHigh, Bowl, Blade, Stream, StreamAt, PlateWide, Words;
            public Vector2[] Want, Tip, Toward;                             // toward: from the point of a blade to its foot
            public Vector2[] Spend, Borrowed;
            public Vector2[] Saved;
            public Vector2 Owns, Owes, OwnsWord, OwesWord, Unit, SavesAt, SpendsAt, BorrowsAt;
            public Rect Bounds;
            public float TitleWide;
        }

        static Vector2 P(float x, float y) => new Vector2(x, y);

        static Vector2 Way(float degrees) => new Vector2(-Mathf.Cos(degrees * Mathf.Deg2Rad), -Mathf.Sin(degrees * Mathf.Deg2Rad));

        static readonly Layout Wide = new Layout
        {
            Size = P(1920, 1080), Title = P(960, 174), Small = P(960, 211), TitleWide = 940, SentenceWide = 1100,
            FearHead = P(250, 250), WantHead = P(1690, 250),
            Head = P(950, 795), HeadHigh = 500, Bowl = 1.35f, Blade = 1.3f, Words = 1,
            // food, company, law, shelter, sex
            Want = new[] { P(1630, 660), P(1735, 500), P(1460, 800), P(1580, 345), P(1340, 290) },
            // hunger, being alone, murder, cold and illness, no child
            Tip = new[] { P(748, 626), P(800, 392), P(778, 674), P(768, 462), P(796, 778) },
            Toward = new[] { Way(-9), Way(31), Way(-27), Way(16), Way(-44) },
            Stream = 74, StreamAt = 537,
            Spend = new[] { P(815, 537), P(930, 590), P(1070, 700), P(1215, 790), P(1320, 885), P(1372, 975) },
            Saved = new[] { P(815, 560), P(808, 700), P(840, 790), P(940, 800), P(975, 824) },
            Borrowed = new[] { P(1940, 900), P(1700, 900), P(1500, 900), P(1270, 780), P(1070, 700) },
            Owes = P(850, 952), Owns = P(975, 952), PlateWide = 98, Unit = P(948, 975), OwesWord = P(789, 934), OwnsWord = P(1046, 934),
            SavesAt = P(1062, 884), SpendsAt = P(1406, 940), BorrowsAt = P(1690, 852),
            Bounds = Rect.MinMaxRect(105, 160, 1865, 990)
        };

        static readonly Layout Tall = new Layout
        {
            Size = P(1080, 2160), Title = P(540, 455), Small = P(540, 500), TitleWide = 1030, SentenceWide = 1030,
            FearHead = P(119, 512), WantHead = P(955, 512),
            Head = P(535, 1055), HeadHigh = 390, Bowl = .9f, Blade = .9f, Words = 1,
            Want = new[] { P(930, 985), P(950, 850), P(840, 1100), P(905, 715), P(775, 640) },
            Tip = new[] { P(378, 940), P(420, 705), P(386, 982), P(392, 790), P(418, 1050) },
            Toward = new[] { Way(-12), Way(33), Way(-31), Way(15), Way(-50) },
            Stream = 70, StreamAt = 852,
            Spend = new[] { P(430, 852), P(520, 890), P(630, 975), P(700, 1075), P(738, 1190), P(755, 1350) },
            Saved = new[] { P(430, 870), P(422, 990), P(428, 1070), P(455, 1112), P(472, 1135) },
            Borrowed = new[] { P(1095, 1215), P(980, 1215), P(860, 1200), P(720, 1040), P(630, 965) },
            Owes = P(370, 1262), Owns = P(470, 1262), PlateWide = 80, Unit = P(420, 1352), OwesWord = P(410, 1318), OwnsWord = P(430, 1318),
            SavesAt = P(525, 1180), SpendsAt = P(802, 1300), BorrowsAt = P(955, 1180),
            Bounds = Rect.MinMaxRect(20, 430, 1060, 1370)
        };

        /// <summary>A want of the whole motive's share s is a bowl of radius BowlSize * sqrt(s), a fear a blade of length
        /// BladeSize * sqrt(s): the two have the same area for the same share (a bowl of radius 1 covers about 1.45, a blade
        /// of length 1 about .16).</summary>
        const float Area = 30000, RoadWide = 230;
        static readonly float BowlSize = Mathf.Sqrt(Area / 1.45f), BladeSize = Mathf.Sqrt(Area / .16f);

        // ------------------------------------------------------------------ colours (linear)

        static readonly Color Rose = new Color(.80f, .10f, .22f), Ice = new Color(.20f, .58f, .95f), Gold = new Color(.90f, .50f, .045f),
            Words = new Color(.93f, .95f, .98f), Grey = new Color(.56f, .62f, .70f), RoseWords = new Color(1f, .47f, .62f), IceWords = new Color(.55f, .80f, 1f),
            GoldWords = new Color(1f, .77f, .34f);

        // ------------------------------------------------------------------ what is drawn

        /// <summary>The numbers on screen: ten shares of the motive (wants first), the fear share, the year's shares of
        /// income and what is owned and owed, in plates.</summary>
        struct Shown
        {
            public float S0, S1, S2, S3, S4, S5, S6, S7, S8, S9, Fear, Spend, Save, Borrow, Owns, Owes;

            public float this[int i]
            {
                readonly get => i switch { 0 => S0, 1 => S1, 2 => S2, 3 => S3, 4 => S4, 5 => S5, 6 => S6, 7 => S7, 8 => S8, 9 => S9, 10 => Fear, 11 => Spend, 12 => Save, 13 => Borrow, 14 => Owns, _ => Owes };
                set
                {
                    switch (i)
                    {
                        case 0: S0 = value; break;
                        case 1: S1 = value; break;
                        case 2: S2 = value; break;
                        case 3: S3 = value; break;
                        case 4: S4 = value; break;
                        case 5: S5 = value; break;
                        case 6: S6 = value; break;
                        case 7: S7 = value; break;
                        case 8: S8 = value; break;
                        case 9: S9 = value; break;
                        case 10: Fear = value; break;
                        case 11: Spend = value; break;
                        case 12: Save = value; break;
                        case 13: Borrow = value; break;
                        case 14: Owns = value; break;
                        default: Owes = value; break;
                    }
                }
            }
        }

        const int Numbers = 16;

        /// <summary>How far the head turns by itself toward what it looks at, degrees across and up (Head), and how far a
        /// blade's point stays off its outline at rest, of which the hand's breadth it comes closer is <see cref="Reach"/>.</summary>
        static readonly float[] SwingAcross = { -14, -7, 0, 7, 14 }, SwingUp = { -6, 0, 6 };
        const float Off = 62, Reach = 42, PileStep = 10.6f, FadeOver = 150;
        const int PileHigh = 12;

        ScreenStage stage;
        GameObject content;
        Head head;
        HeadShape shape;
        readonly CutPiece[] bowl = new CutPiece[5], road = new CutPiece[5], blade = new CutPiece[5];
        CutPiece splinterRose, splinterIce, money, piles;
        readonly Cut cut = new Cut();
        readonly TextMeshPro[] item = new TextMeshPro[10];
        TextMeshPro title, small, what, sentence, wantHead, fearHead, saves, spends, borrows, owns, owes, unit;
        readonly Vector2[] tip = new Vector2[5], savedWay = new Vector2[5];
        readonly int[] parts = new int[10];
        Vector3 tipsEye;
        Vector2 brow;
        float openLeft, openRight, heldPer;
        int heldPlayer = -1;
        bool paysBack;
        int[] shards;
        readonly float[] flash = new float[HeadShapes.Shards];
        Transform[] texts;

        Shown from, now, to;
        float glide = 1;
        MindState mind;
        Layout layout;
        Camera cam;
        ViewPreset preset;

        // what the picture was made from
        LandSnapshot seenLand;
        int seenPerson = -2, seenPlayer = -2, seenRevision = -2, iceShown = -1;
        bool seenFront;
        float seenAlpha = -1;
        int hover = -1, hoverShown = -2, lastEvent = -1, event_ = -1;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx) { }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            bool open = LandView.PresetId == "mind";
            float alpha = EconomyEmphasis.Get(Key);
            if (!open && alpha <= .001f)
            {
                if (content != null && content.activeSelf) content.SetActive(false);
                stage?.Reset();
                return;
            }

            LandSnapshot snapshot = LandService.Current;
            if (snapshot?.Players?.Players == null || LandService.Model?.Lives == null) return;
            if (content == null) Build();
            if (content == null || head == null) return;
            bool first = !content.activeSelf;
            content.SetActive(true);
            cam = rig.Cam;

            int revision = PlayerMindProgram.Active?.Revision ?? -1;
            PlayerPanel.TrackFront();
            bool front = PlayerPanel.Covers;
            if (snapshot != seenLand || seenPerson != EconomyState.Person || seenPlayer != EconomyState.SelectedPlayer || seenFront != front || seenRevision != revision)
            {
                seenLand = snapshot;
                seenFront = front;
                seenPerson = EconomyState.Person;
                seenPlayer = EconomyState.SelectedPlayer;
                seenRevision = revision;
                Read(snapshot, first);
            }

            if (mind == null) return;
            Layout want = Screen.height > Screen.width ? Tall : Wide;
            bool turned = want != layout;
            layout = want;
            preset ??= ViewPresets.Get("mind");
            if (first || turned) stage.Reset();
            stage.Place(preset.Pose(), layout.Size, layout.Bounds);
            if (turned)
            {
                PlaceHead();
                PlaceWords();
                glide = Mathf.Min(glide, .999f);
            }

            // the blades' points keep off the head wherever it turns, as it is seen from the view's pose
            if (turned || (stage.Eye - tipsEye).sqrMagnitude > 400)
            {
                Tips();
                glide = Mathf.Min(glide, .999f);
            }

            // the streams begin and end inside what is open of the screen
            float left = stage.Open.xMin, right = stage.Open.xMax;
            if (Mathf.Abs(left - openLeft) > 4 || Mathf.Abs(right - openRight) > 4)
            {
                openLeft = left;
                openRight = right;
                glide = Mathf.Min(glide, .999f);
            }

            if (glide < 1 || turned || first)
            {
                glide = first ? 1 : Mathf.Min(1, glide + GraphTime.Delta / Glide);
                float e = glide * glide * (3 - 2 * glide);
                for (int i = 0; i < Numbers; i++) now[i] = Mathf.Lerp(from[i], to[i], e);
                Shape();
            }

            Hover();
            Live();
            Alpha(alpha, first || turned);
        }

        // ------------------------------------------------------------------ what it shows

        /// <summary>Takes the numbers of who is picked now: the picture glides there from what it shows.</summary>
        void Read(LandSnapshot snapshot, bool first)
        {
            var lives = LandService.Model.Lives;
            var players = snapshot.Players.Players;
            // a person and a group are both picked: the one picked last, as their two cards stand
            MindState m = EconomyState.Person >= 0 && !PlayerPanel.Covers ? MindState.Of(lives, EconomyState.Person, snapshot.Year) : null;
            bool running = false;
            int player = -1;
            if (m != null) m.Title = "Synthetic person #" + EconomyState.Person + ", " + snapshot.Year;
            else
            {
                int index = Mathf.Clamp(Group(snapshot), 0, players.Length - 1);
                Player p = players[index];
                var scenario = PlayerMindProgram.Active;
                var state = scenario != null && scenario.Players.Length == players.Length ? scenario.Players[index] : null;
                m = MindState.Of(lives, p, snapshot.Year, state);
                running = state != null && scenario.Steps > 0;
                // a fear or a reason tried but not yet run is already not what was measured
                bool tried = state != null && scenario.Tried(index);
                m.Title = Who(p) + ", " + (tried ? "what if, " : "") + (running ? scenario.Year : snapshot.Year).ToString(CultureInfo.InvariantCulture);
                player = index;
            }

            mind = m;
            from = now;
            for (int k = 0; k < 5; k++)
            {
                to[k] = Drives.Share(m, false, k);
                to[5 + k] = Drives.Share(m, true, k);
            }

            to[10] = m.FearShare;
            to[11] = m.Spend;
            // below zero: it comes out of the pile
            to[12] = m.Save - m.Draw;
            to[13] = m.Borrow;
            // while the same group's scenario runs, a plate keeps its worth: a second pile stands beside the first
            double most = Math.Max(m.Assets, m.Debt), per = PerPlate(most);
            if (running && player == heldPlayer && heldPer > 0 && most / heldPer <= 2 * PileHigh) per = heldPer;
            heldPer = (float)per;
            heldPlayer = player;
            // what a scenario saves while something is still owed has all gone to what is owed (PlayerMindProgram.Step)
            paysBack = running && m.Saving > 0 && m.Debt > .0005;
            to[14] = (float)(m.Assets / per);
            to[15] = (float)(m.Debt / per);
            if (first) from = to;
            glide = first ? 1 : 0;

            title.text = m.Title;
            Fit(title, 32, layout ?? Wide);
            small.text = "reason ≈" + Of100(m.Reason) + " · the future ≈" + Of100(m.Future) + " · dreams ≈" + Of100(m.Fantasy) + ", of 100";
            Drives.Parts(m, parts);
            for (int k = 0; k < 10; k++) item[k].text = Drives.Word(k >= 5, k % 5) + " " + parts[k].ToString(CultureInfo.InvariantCulture);
            borrows.text = m.Borrowed > 0 ? "Borrows ≈" + Money(m, m.Borrowed) : "";
            owns.text = "Owns ≈" + Money(m, m.Assets);
            owes.text = "Owes ≈" + Money(m, m.Debt);
            unit.text = most > 0 ? "one plate is " + Money(m, per) : "";
            if (layout != null) PlaceWords();
            hoverShown = -2;
        }

        /// <summary>The group this view and the scenario's panel speak of: the one picked, else that of the person the person views follow.</summary>
        internal static int Group(LandSnapshot snapshot) => EconomyState.SelectedPlayer >= 0 ? EconomyState.SelectedPlayer : Followed(snapshot);

        /// <summary>The group of the person picked (of a child: that of the household it lives in), else of the one the person views follow.</summary>
        static int Followed(LandSnapshot snapshot)
        {
            var of = snapshot.Players.PlayerOfPerson;
            int Of(int person) => person >= 0 && of != null && person < of.Length ? of[person] : -1;
            int group = Of(EconomyState.Person);
            return group >= 0 ? group : Mathf.Max(0, Of(PersonLife.Choose(LandService.Model?.Lives, snapshot.Year, -1, out _)));
        }

        /// <summary>Who a group is, in words: "Public servants in health care &amp; social assistance".</summary>
        static string Who(Player p)
        {
            var data = LandService.Model.Data;
            var groups = data.GroupsFile?.Groups;
            string who = groups != null && (int)p.Group < groups.Count ? groups[(int)p.Group].Name : p.Group.ToString();
            if (p.Anchor < 0) return who;
            string where = data.Industries[p.Anchor].Name;
            return who + " in " + char.ToLowerInvariant(where[0]) + where.Substring(1);
        }

        static string Of100(float share) => Mathf.RoundToInt(100 * Mathf.Clamp01(share)).ToString(CultureInfo.InvariantCulture);

        /// <summary>A group's money (the model's billions) in the unit that reads best.</summary>
        static string Money(MindState m, double v)
        {
            if (!m.Group) return PersonLife.Money(v);
            if (v >= 999.5) return "$" + (v / 1000).ToString(v >= 9995 ? "N1" : "0.00", LandFacts.Ci) + " trillion";
            if (v >= .9995) return "$" + v.ToString(v >= 9.95 ? "N0" : "0.0", LandFacts.Ci) + " billion";
            return v >= .0005 ? "$" + (1000 * v).ToString("N0", LandFacts.Ci) + " million" : "$0";
        }

        /// <summary>What one plate of the piles is: the least of 1, 2 or 5 times a power of ten with at most twelve plates
        /// in the higher pile.</summary>
        static double PerPlate(double most)
        {
            if (!(most > 0)) return 1;
            double power = Math.Pow(10, Math.Floor(Math.Log10(most / 12)));
            foreach (double step in new[] { 1.0, 2, 5, 10 })
                if (most / (step * power) <= 12) return step * power;
            return 10 * power;
        }

        // ------------------------------------------------------------------ building, once

        void Build()
        {
            shape = HeadShapes.Get(HeadShapes.Anyone);
            if (shape == null || Cut.Material() == null) return;
            stage = new ScreenStage(transform, "The mind that decides");
            content = stage.Root;
            head = new Head(content.transform, HeadShapes.Anyone, PeoplesData.Blue, 3300, "Mind head") { Run = .7f };

            // the shards behind belong to fear, those ahead to the wants
            shards = Drives.ShardsBackFirst();

            Mesh bowlMesh = Unit(c => c.Bowl(Rose), "Bowl");
            cut.Fill = .42f;
            Mesh bladeMesh = Unit(c => c.Blade(Ice), "Blade");
            for (int k = 0; k < 5; k++)
            {
                road[k] = new CutPiece(content.transform, "Road " + k);
                bowl[k] = new CutPiece(content.transform, "Want " + k, bowlMesh);
                blade[k] = new CutPiece(content.transform, "Fear " + k, bladeMesh);
            }

            splinterRose = new CutPiece(content.transform, "Wish", Unit(c => c.Splinter(Rose), "Splinter rose"));
            splinterIce = new CutPiece(content.transform, "Threat", Unit(c => c.Splinter(Ice), "Splinter ice"));
            money = new CutPiece(content.transform, "Money");
            money.Mesh.MarkDynamic();
            piles = new CutPiece(content.transform, "Owned and owed");
            for (int k = 0; k < 5; k++) meshes.Add(road[k].Mesh);
            meshes.Add(money.Mesh);
            meshes.Add(piles.Mesh);

            for (int k = 0; k < 10; k++) item[k] = stage.Label(k < 5 ? "Want words" : "Fear words", 26, Words, TextAlignmentOptions.Center);
            title = stage.Label("Who", 32, Words, TextAlignmentOptions.Center);
            small = stage.Label("Reason", 23, Grey, TextAlignmentOptions.Center);
            what = stage.Label("What the numbers are", 21, Grey, TextAlignmentOptions.Center);
            what.text = "wants and fears in parts of 100: by our model, not measured";
            sentence = stage.Label("Sentence", 22, Words, TextAlignmentOptions.Top);
            sentence.textWrappingMode = TextWrappingModes.Normal;
            sentence.rectTransform.pivot = new Vector2(.5f, 1);
            wantHead = stage.Label("What they want", 30, RoseWords, TextAlignmentOptions.Center);
            fearHead = stage.Label("What they fear", 30, IceWords, TextAlignmentOptions.Center);
            wantHead.text = "What they want";
            fearHead.text = "What they fear";
            saves = stage.Label("Saves", 23, GoldWords, TextAlignmentOptions.Left);
            spends = stage.Label("Spends", 23, Words, TextAlignmentOptions.Left);
            borrows = stage.Label("Borrows", 23, RoseWords, TextAlignmentOptions.Center);
            owns = stage.Label("Owns", 23, GoldWords, TextAlignmentOptions.Left);
            owes = stage.Label("Owes", 23, RoseWords, TextAlignmentOptions.Right);
            unit = stage.Label("Plate", 21, Grey, TextAlignmentOptions.Center);
            var all = content.GetComponentsInChildren<TextMeshPro>(true);
            texts = new Transform[all.Length];
            for (int i = 0; i < all.Length; i++) texts[i] = all[i].transform;
        }

        readonly System.Collections.Generic.List<Mesh> meshes = new System.Collections.Generic.List<Mesh>();

        Mesh Unit(Action<Cut> make, string name)
        {
            cut.Clear();
            make(cut);
            var mesh = cut.Into(new Mesh { name = name }, 3);
            meshes.Add(mesh);
            return mesh;
        }

        /// <summary>A line that would be wider than its room is set smaller, never under 21 pixels.</summary>
        static void Fit(TextMeshPro t, float pixels, Layout l)
        {
            t.fontSize = pixels * 10;
            float wide = t.GetPreferredValues(t.text).x;
            if (wide > l.TitleWide) t.fontSize = Mathf.Max(21, pixels * l.TitleWide / wide) * 10;
        }

        // ------------------------------------------------------------------ places

        static Vector3 V(Vector2 p, float z = 0) => ScreenStage.V(p, z);

        float headSize;

        void PlaceHead()
        {
            headSize = layout.HeadHigh / (shape.Top - shape.Foot);
            head.Place(V(layout.Head) + new Vector3(0, -shape.Foot * headSize, 0), Quaternion.Euler(0, Turn, 0), headSize);
            head.Shown = true;
        }

        /// <summary>A point of the head at rest, in the layout's pixels.</summary>
        Vector2 Mark(Vector3 local)
        {
            Vector3 p = Quaternion.Euler(0, Turn, 0) * local * headSize;
            return new Vector2(layout.Head.x + p.x, layout.Head.y - (local.y - shape.Foot) * headSize);
        }

        void Put(TextMeshPro t, Vector2 at) => t.transform.localPosition = V(at);

        /// <summary>A blade's point, pushed out along its own way until it is clear of the head wherever the head turns.</summary>
        void Tips()
        {
            tipsEye = stage.Eye;
            Vector3 at = V(layout.Head) + new Vector3(0, -shape.Foot * headSize, 0);
            for (int k = 0; k < 5; k++) tip[k] = layout.Tip[k];
            var push = new float[5];
            foreach (float across in SwingAcross)
            foreach (float up in SwingUp)
            {
                Quaternion turned = Quaternion.Euler(0, Turn, 0) * Quaternion.Euler(-up, across, 0);
                foreach (int[] f in shape.Facets)
                    for (int e = 0; e < 6; e++)
                    {
                        // the corners and the middles of the sides
                        Vector3 local = e < 3 ? shape.Points[f[e]] : .5f * (shape.Points[f[e - 3]] + shape.Points[f[(e - 2) % 3]]);
                        Vector2 on = stage.Seen(at + turned * local * headSize);
                        for (int k = 0; k < 5; k++)
                        {
                            Vector2 d = on - layout.Tip[k];
                            float along = Vector2.Dot(d, layout.Toward[k]), aside = d.sqrMagnitude - along * along;
                            if (aside < Off * Off) push[k] = Mathf.Max(push[k], along + Mathf.Sqrt(Off * Off - aside));
                        }
                    }
            }

            for (int k = 0; k < 5; k++) tip[k] += layout.Toward[k] * push[k];
            brow = Mark(shape.Brow);
        }

        void PlaceWords()
        {
            // upright there is little room between the pile and what is spent, and between that and the frame's side
            if (mind != null)
            {
                string about = layout == Tall ? "\n≈" : " ≈";
                saves.text = mind.Saving > 0 ? (paysBack ? "Pays back" : "Saves") + about + Money(mind, mind.Saving) :
                    mind.Drawn > 0 ? "From savings\n≈" + Money(mind, mind.Drawn) : "";
                spends.text = "Spends" + about + Money(mind, mind.Spending) + " a year";
            }

            Put(title, layout.Title);
            Put(small, layout.Small);
            Put(what, layout.Small + new Vector2(0, 30));
            Put(sentence, layout.Small + new Vector2(0, -14));
            sentence.rectTransform.sizeDelta = new Vector2(layout.SentenceWide, 80);
            Put(wantHead, layout.WantHead);
            Put(fearHead, layout.FearHead);
            Put(saves, layout.SavesAt);
            Put(spends, layout.SpendsAt);
            Put(borrows, layout.BorrowsAt);
            // past twelve plates a second pile stands beside the first, outward
            float beside = layout.PlateWide + 10;
            Put(owns, layout.OwnsWord + new Vector2(to[14] > PileHigh + .02f ? beside : 0, 0));
            Put(owes, layout.OwesWord - new Vector2(to[15] > PileHigh + .02f ? beside : 0, 0));
            Put(unit, layout.Unit);
            if (mind != null) Fit(title, 32, layout);
        }

        // ------------------------------------------------------------------ cut anew while it changes

        float BowlRadius(int k) => BowlSize * layout.Bowl * Mathf.Sqrt(Mathf.Max(0, now[k]));

        float BladeLength(int k) => BladeSize * layout.Blade * Mathf.Sqrt(Mathf.Max(0, now[5 + k]));

        /// <summary>The road from the brow to a bowl: t from 0 (brow) to 1.</summary>
        Vector2 Road(int k, float t)
        {
            Vector2 a = brow + new Vector2(10, (layout.Want[k].y - brow.y) * .05f);
            Vector2 c = layout.Want[k] + new Vector2(-BowlRadius(k) - 10, 4);
            Vector2 b = new Vector2(Mathf.Lerp(a.x, c.x, .42f), Mathf.Lerp(a.y, c.y, .80f));
            float u = 1 - t;
            return u * u * a + 2 * u * t * b + t * t * c;
        }

        void Shape()
        {
                for (int k = 0; k < 5; k++)
            {
                float r = Mathf.Max(3, BowlRadius(k));
                bowl[k].At.localPosition = V(layout.Want[k]);
                bowl[k].At.localScale = new Vector3(r, r, r);
                Put(item[k], layout.Want[k] + new Vector2(0, -.34f * r - 22));
                CutRoad(k);

                float length = Mathf.Max(8, BladeLength(k));
                Vector2 toward = layout.Toward[k];
                blade[k].At.localScale = new Vector3(length, length, length);
                // the blade's point looks along +x: turned to look back at the head
                blade[k].At.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(toward.y, -toward.x) * Mathf.Rad2Deg);
                blade[k].At.localPosition = V(tip[k]);
                Vector2 foot = tip[k] + toward * (length + 12);
                bool above = layout == Tall;
                TextMeshPro word = item[5 + k];
                ScreenStage.Align(word, above ? TextAlignmentOptions.Center : TextAlignmentOptions.Right);

                Vector2 at = above ? foot + new Vector2(0, toward.y > .1f ? .16f * length + 8 : -.16f * length - 8) : foot;
                if (above)
                {
                    float half = .5f * word.GetPreferredValues(word.text).x;
                    at.x = Mathf.Max(at.x, half + 16);
                }

                Put(word, at);
            }

            CutMoney();
            CutPiles();
            int ice = Mathf.RoundToInt(HeadShapes.Shards * Mathf.Clamp01(now[10]));
            if (ice != iceShown)
            {
                iceShown = ice;
                for (int i = 0; i < HeadShapes.Shards; i++) PaintShard(i);
            }
        }

        void PaintShard(int rank)
        {
            Color c = rank < iceShown ? Drives.ShardIce : Drives.ShardRose;
            float f = flash[rank];
            if (f > 0) c = Color.Lerp(c, rank < iceShown ? new Color(.55f, .85f, 1f) : new Color(1f, .45f, .55f), f);
            head.Paint(shards[rank], c, 1);
        }

        void CutRoad(int k)
        {
            cut.Clear();
            cut.Fill = .16f;
            float share = now[k], wide = Mathf.Max(3, RoadWide * share);
            const int Steps = 40;
            float length = 0;
            Vector2 last = Road(k, 0);
            for (int i = 1; i <= Steps; i++)
            {
                Vector2 p = Road(k, i / (float)Steps);
                length += Vector2.Distance(last, p);
                last = p;
            }

            int plates = Mathf.Max(2, Mathf.RoundToInt(length / 44));
            for (int i = 0; i < plates; i++)
            {
                float t0 = (i + .14f) / plates, t1 = (i + .86f) / plates;
                Vector2 a = Road(k, t0), b = Road(k, t1), d = (b - a).normalized, n = new Vector2(-d.y, d.x);
                // broader as it comes out of the brow, so that five do not lie on one another there
                float w0 = wide * Mathf.Lerp(.35f, 1, Mathf.Min(1, 2.2f * t0)) * .5f, w1 = wide * Mathf.Lerp(.35f, 1, Mathf.Min(1, 2.2f * t1)) * .5f;
                float from = t0 * length / 230, till = t1 * length / 230;
                cut.Plate(V(a - n * w0), V(a + n * w0), V(b + n * w1), V(b - n * w1), Mathf.Min(8, wide * .3f), Rose, .55f, from, till, .8f, 1.1f);
            }

            cut.Into(road[k].Mesh, 4000);
        }

        // the streams: a path through the layout's points, cut into strands side by side
        const int Samples = 48;
        readonly Vector2[] path = new Vector2[Samples + 1];
        readonly float[] run = new float[Samples + 1];

        static Vector2 Spline(Vector2[] p, float t)
        {
            float u = Mathf.Clamp01(t) * (p.Length - 1);
            int i = Mathf.Min((int)u, p.Length - 2);
            float s = u - i;
            Vector2 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
            return .5f * (2 * b + (c - a) * s + (2 * a - 5 * b + 4 * c - d) * s * s + (3 * b - a - 3 * c + d) * s * s * s);
        }

        /// <summary>A flat stream of cut strands, <paramref name="wide"/> across, along the path sampled into <see cref="path"/>;
        /// of its strands <paramref name="ice"/> are ice and the others <paramref name="tier"/>. <paramref name="aside"/>
        /// moves it across its own way; at an end that would be cut in the air it thins out over a few strands.</summary>
        void Strands(float wide, float ice, Color tier, float aside, bool fadeIn = false, bool fadeOut = false)
        {
            if (wide < 1) return;
            run[0] = 0;
            for (int i = 1; i <= Samples; i++) run[i] = run[i - 1] + Vector2.Distance(path[i - 1], path[i]);
            int n = Mathf.Max(1, Mathf.RoundToInt(wide / 8));
            float each = wide / n, broad = Mathf.Max(1.6f, each * .66f);
            const int Piece = 4;
            for (int s = 0; s < n; s++)
            {
                bool isIce = Mathf.FloorToInt((s + 1) * ice + .5f) > Mathf.FloorToInt(s * ice + .5f);
                Color c = (isIce ? Ice : tier) * (!isIce && tier == Gold ? 1f : .85f);
                c.a = 1;
                float across = aside - .5f * wide + (s + .5f) * each;
                // the joints of one strand are not those of its neighbour
                int shiftBy = s * 3 % Piece;
                for (int i0 = -shiftBy; i0 < Samples; i0 += Piece)
                {
                    int i = Mathf.Max(0, i0), j = Mathf.Min(Samples, i0 + Piece);
                    if (j <= i) continue;
                    Vector2 a = path[i], b = path[j], da = Tangent(i), db = Tangent(j), na = new Vector2(-da.y, da.x), nb = new Vector2(-db.y, db.x);
                    Vector2 along = (b - a).normalized * 1.5f;
                    float lean = ((s + i / Piece) & 1) == 0 ? 2.5f : -2.5f, middle = .5f * (run[i] + run[j]), there = 1;
                    if (fadeIn) there = Mathf.Min(there, middle / FadeOver);
                    if (fadeOut) there = Mathf.Min(there, (run[Samples] - middle) / FadeOver);
                    there = Mathf.Clamp(there, .08f, 1);
                    c.a = there;
                    float half = .5f * broad * Mathf.Lerp(.4f, 1, there);
                    Vector3 p0 = V(a + na * (across - half) + along, lean), p1 = V(a + na * (across + half) + along, -lean),
                        p2 = V(b + nb * (across + half) - along, -lean), p3 = V(b + nb * (across - half) - along, lean);
                    float f0 = run[i] / 330 + s * .13f, f1 = run[j] / 330 + s * .13f;
                    cut.Tri(p0, p1, p2, c, new Vector3(.25f, 0, 0), new Vector3(f0, f0, f1), .45f, .9f * there);
                    cut.Tri(p0, p2, p3, c, new Vector3(.25f, 0, 0), new Vector3(f0, f1, f1), .45f, .9f * there);
                }
            }
        }

        Vector2 Tangent(int i) => (path[Mathf.Min(Samples, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;

        void Sample(Vector2[] through)
        {
            for (int i = 0; i <= Samples; i++) path[i] = Spline(through, i / (float)Samples);
        }

        void CutMoney()
        {
            cut.Clear();
            cut.Fill = .1f;
            float w = layout.Stream, ice = now[10], spend = now[11], save = now[12], borrow = now[13];
            // income comes in level at the nape, from where the screen (or the panel at its side) begins
            Vector2 nape = new Vector2(layout.Spend[0].x, layout.StreamAt), from = new Vector2(Mathf.Clamp(openLeft - 10, -40, nape.x - 200), layout.StreamAt);
            for (int i = 0; i <= Samples; i++) path[i] = Vector2.Lerp(from, nape, i / (float)Samples);
            Strands(w, ice, Rose, 0, true);
            // spent: on through the head and out under the chin
            Sample(layout.Spend);
            Strands(w * spend, ice, Rose, 0, false, true);
            // saved: down at the back of the neck, to the top of the pile it feeds: what they own, or what they pay back
            Vector2 foot = paysBack ? layout.Owes : layout.Owns;
            int high = Mathf.CeilToInt(Mathf.Min(PileHigh, paysBack ? now[15] : now[14]) - .02f);
            Vector2 onTop = foot - new Vector2(0, high > 0 ? (high - 1) * PileStep + 10 : 0);
            Array.Copy(layout.Saved, savedWay, savedWay.Length);
            savedWay[3] = new Vector2(Mathf.Lerp(savedWay[2].x, onTop.x, .7f), Mathf.Min(onTop.y - 26, savedWay[2].y + 16));
            savedWay[4] = onTop;
            Sample(savedWay);
            // taken out of what they own: the same way up, a strand at least where there is any
            if (save < 0) Array.Reverse(path);
            cut.Fill = .35f;
            Strands(save < -.0005f ? Mathf.Max(5, -w * save) : w * save, 0, Gold, 0);
            cut.Fill = .1f;
            // borrowed: from ahead, a strand at least where there is any
            Array.Copy(layout.Borrowed, savedWay, savedWay.Length);
            savedWay[0].x = Mathf.Min(savedWay[0].x, openRight + 10);
            Sample(savedWay);
            Strands(borrow > .0005f ? Mathf.Max(5, w * borrow) : 0, 0, Rose, 0, true);
            cut.Into(money.Mesh, 4000);
        }

        void CutPiles()
        {
            cut.Clear();
            cut.Fill = .3f;
            Pile(layout.Owns, now[14], Gold, 1);
            Pile(layout.Owes, now[15], Rose, -1);
            cut.Into(piles.Mesh, 4000);
        }

        /// <summary>So many plates, the last one as broad as what is left of one; past twelve a second pile beside the first,
        /// on the side <paramref name="outward"/> (-1 left, 1 right).</summary>
        void Pile(Vector2 foot, float plates, Color tier, float outward)
        {
            float wide = layout.PlateWide;
            for (int i = 0; i < Mathf.CeilToInt(plates - .02f); i++)
            {
                float part = Mathf.Clamp(plates - i, .04f, 1);
                float x = foot.x - .5f * wide + (i / PileHigh) * outward * (wide + 10), y = -foot.y + i % PileHigh * PileStep;
                cut.Slab(x, x + wide * part, y, 6.5f, 9, 5, tier);
            }
        }

        // ------------------------------------------------------------------ what lives

        void Live()
        {
            float time = (float)FlowClock.Seconds;
            int n = Mathf.FloorToInt(time / EventEvery);
            if (n != lastEvent)
            {
                lastEvent = n;
                // which drive speaks next: each as often as it is large
                float u = Mathf.Repeat(n * .6180339f + .13f, 1), sum = 0, all = 0;
                for (int k = 0; k < 10; k++) all += now[k];
                event_ = 0;
                for (int k = 0; k < 10; k++)
                {
                    sum += now[k] / Mathf.Max(1e-5f, all);
                    if (u > sum) continue;
                    event_ = k;
                    break;
                }

                bool fear = event_ >= 5;
                Vector2 source = fear ? tip[event_ - 5] : layout.Want[event_];
                head.Glance(content.transform.TransformPoint(V(source, -40)), 1.1f);
            }

            float since = time - n * EventEvery;
            bool afraid = event_ >= 5;
            int drive = event_ % 5;
            // a blade comes closer by a hand and draws back
            for (int k = 0; k < 5; k++)
            {
                float reach = afraid && drive == k ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(since / .7f)) : 0;
                blade[k].At.localPosition = V(tip[k] - layout.Toward[k] * (Reach * reach));
            }

            float t = Mathf.Clamp01((since - (afraid ? .28f : 0)) / Flight);
            CutPiece flying = afraid ? splinterIce : splinterRose, other = afraid ? splinterRose : splinterIce;
            other.Shown = false;
            bool inFlight = t > 0 && t < 1;
            flying.Shown = inFlight;
            Vector2 mindAt = Mark(shape.MindAt);
            if (inFlight)
            {
                float e = t * t * (3 - 2 * t);
                Vector2 at, ahead;
                if (afraid)
                {
                    // up to the height of the brain behind the head, and into it from there: never over neck or face
                    Vector2 point = tip[drive] - layout.Toward[drive] * Reach, hind = mindAt + new Vector2(-46, 6),
                        bend = new Vector2(Mathf.Min(point.x, hind.x) - 24, hind.y);
                    at = Bend(point, bend, hind, e);
                    ahead = Bend(point, bend, hind, Mathf.Min(1, e + .05f)) - Bend(point, bend, hind, Mathf.Max(0, e - .05f));
                }
                else if (e < .72f)
                {
                    float back = 1 - e / .72f;
                    at = Road(drive, back);
                    ahead = Road(drive, Mathf.Max(0, back - .05f)) - Road(drive, Mathf.Min(1, back + .05f));
                }
                else
                {
                    // from the brow over the brain, not over the brow or the eye
                    Vector2 start = Road(drive, 0), fore = mindAt + new Vector2(40, -8), bend = new Vector2(start.x, fore.y - 30);
                    float t2 = (e - .72f) / .28f;
                    at = Bend(start, bend, fore, t2);
                    ahead = Bend(start, bend, fore, Mathf.Min(1, t2 + .1f)) - Bend(start, bend, fore, Mathf.Max(0, t2 - .1f));
                }

                // inside the head it flies in the middle of it, where the mind is
                // before the face, where the same place on the screen is
                flying.At.localPosition = stage.Before(cam, at, -240);
                flying.At.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-ahead.y, ahead.x) * Mathf.Rad2Deg);
                flying.At.localScale = new Vector3(48, 48, 48);
            }

            // a shard brightens where it has gone in
            bool arrived = since > (afraid ? .28f : 0) + Flight * .8f && since < EventEvery;
            int struck = iceShown <= 0 || iceShown >= HeadShapes.Shards ? drive * 5 : afraid ? drive * iceShown / 5 : iceShown + drive * (HeadShapes.Shards - iceShown) / 5;
            for (int i = 0; i < HeadShapes.Shards; i++)
            {
                float want = arrived && (i == struck || i == (struck + 1) % HeadShapes.Shards && i < iceShown == struck < iceShown) ? 1 : 0;
                if (flash[i] == want) continue;
                flash[i] = Mathf.MoveTowards(flash[i], want, GraphTime.Delta / .35f);
                PaintShard(i);
            }

            head.Tick();
            // the roads begin at the brow as it is now
            Vector2 seen = stage.Seen(content.transform.InverseTransformPoint(head.World(shape.Brow)));
            if ((seen - brow).sqrMagnitude > .6f)
            {
                brow = seen;
                for (int k = 0; k < 5; k++) CutRoad(k);
            }

            Quaternion facing = cam.transform.rotation;
            for (int i = 0; i < texts.Length; i++) texts[i].rotation = facing;
        }

        static Vector2 Bend(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float u = 1 - t;
            return u * u * a + 2 * u * t * b + t * t * c;
        }

        // ------------------------------------------------------------------ pointing

        /// <summary>The want or fear under the pointer gives its sentence and the others step back.</summary>
        void Hover()
        {
            int on = -1;
            if (PointerInput.Available && (DirectorMode.Current == null || !DirectorMode.Current.TourRunning))
            {
                if (stage.Pointed(PointerInput.WorldRay(cam), out Vector2 p))
                {
                    for (int k = 0; k < 10 && on < 0; k++)
                    {
                        Vector3 word = item[k].transform.localPosition;
                        float pivot = item[k].rectTransform.pivot.x;
                        float across = p.x - word.x + (pivot - .5f) * 180;
                        bool onWord = Mathf.Abs(across) < 90 && Mathf.Abs(p.y + word.y) < 18;
                        bool onForm;
                        if (k < 5) onForm = Vector2.Distance(p, layout.Want[k]) < BowlRadius(k) + 6;
                        else
                        {
                            Vector2 a = tip[k - 5], ab = layout.Toward[k - 5] * BladeLength(k - 5);
                            float along = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1, ab.sqrMagnitude));
                            onForm = Vector2.Distance(p, a + ab * along) < 6 + .16f * BladeLength(k - 5) * along;
                        }

                        if (onWord || onForm) on = k;
                    }
                }
            }

            hover = on;
        }

        void Alpha(float alpha, bool force)
        {
            float id = Cut.Undimmed;
            bool words = force || hover != hoverShown || !Mathf.Approximately(alpha, seenAlpha);
            head.Alpha = alpha;
            head.Id = id;
            for (int k = 0; k < 10; k++)
            {
                float there = alpha * (hover < 0 || hover == k ? 1 : .28f), bright = hover == k ? 1.35f : 1;
                if (k < 5)
                {
                    bowl[k].Look(there, bright, id);
                    road[k].Look(there, bright, id);
                }
                else blade[k - 5].Look(there, bright, id);

                if (words) item[k].alpha = there;
            }

            splinterRose.Look(alpha, 1.3f, id);
            splinterIce.Look(alpha, 1.3f, id);
            float rest = alpha * (hover < 0 ? 1 : .45f);
            money.Look(rest, 1, id);
            piles.Look(rest, 1, id);
            if (!words) return;
            seenAlpha = alpha;
            hoverShown = hover;
            if (hover >= 0)
            {
                sentence.text = Drives.Sentence(hover >= 5, hover % 5);
                sentence.fontSize = 220;
            }

            // a sentence stands where the two grey lines were; whose mind it is stays written
            sentence.alpha = hover >= 0 ? alpha : 0;
            small.alpha = what.alpha = hover >= 0 ? 0 : alpha;
            title.alpha = alpha;
            wantHead.alpha = fearHead.alpha = alpha;
            saves.alpha = spends.alpha = borrows.alpha = owns.alpha = owes.alpha = unit.alpha = rest;
        }

        void OnDestroy()
        {
            stage?.Destroy();
            foreach (Mesh m in meshes) Destroy(m);
            meshes.Clear();
        }
    }
}
