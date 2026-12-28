using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// Cooperate or cheat (view "dilemma", stops 17 and 18 of the tour): the followed person, a head in the middle, and the
    /// five they keep dealing with round them (<see cref="DilemmaArena"/>: family, coworker, neighbour, boss, the other
    /// party, each with the rule the lives model drew for them), one round every 0.6 s. A move is a cut plate flying from
    /// mind to mind, blue for cooperating and red for cheating; the mind it leaves is lit in that colour while it flies.
    /// What each has won in the match stands beside the neck as a pile of gold plates, and a small strip keeps the last
    /// moves. In round 9 the person cheats the coworker once; what follows is the coworker's rule. To the side (upright:
    /// below) the groups play the same game (<see cref="SocialSeason"/>): a ring of plates for each party with a gold arc
    /// for how often its groups cooperate among themselves, and a bridge between them in the colour of how they deal across.
    /// The picture is a <see cref="ScreenStage"/> over a darkened world. Synthetic people; strategies and payoffs are model
    /// assumptions.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillDilemmaLayer : GraphLayer
    {
        public override int Order => 60;
        const float RoundSeconds = .6f, FlightSeconds = .5f, PlatePoints = 3, ColumnPlates = 24;
        const int Seats = 5, Strip = 12;

        static class Part
        {
            public static readonly int Arena = EconomyEmphasis.Key("dilemma.arena"), Floor = EconomyEmphasis.Key("dilemma.floor"),
                Moves = EconomyEmphasis.Key("dilemma.moves"), Pulses = EconomyEmphasis.Key("dilemma.pulses");
        }

        // ------------------------------------------------------------------ the two layouts (pixels, y down)

        struct Seat
        {
            public Vector2 Neck, Words, Pile;
            public float High, Yaw, Pitch, Depth;
            public TextAlignmentOptions Align;
        }

        static Seat At(float x, float y, float high, float yaw, float pitch, float depth, float wordsX, float wordsY, float pileX,
            TextAlignmentOptions align = TextAlignmentOptions.Center) =>
            new Seat { Neck = new Vector2(x, y), High = high, Yaw = yaw, Pitch = pitch, Depth = depth, Words = new Vector2(wordsX, wordsY), Pile = new Vector2(pileX, y), Align = align };

        sealed class Layout
        {
            public Vector2 Size;
            public Rect Bounds;
            /// <summary>Family, coworker, neighbour, boss, the other party, and at last the person themself.</summary>
            public Seat[] Head;
            public Vector2 Round, Slip, Answer, Pays, Gain, Unit;
            public Vector2 GroupHead, GroupRound, Mine, Theirs, MineWords, TheirsWords, Across, AcrossWords, Classes;
            public float RingWide;
            public bool Beside;     // the two rings side by side
        }

        static Vector2 P(float x, float y) => new Vector2(x, y);

        static readonly Layout Wide = new Layout
        {
            Size = P(1920, 1080), Bounds = Rect.MinMaxRect(60, 140, 1905, 975),
            Head = new[]
            {
                At(225, 720, 178, 112, -8, -60, 225, 786, 122),
                At(1110, 430, 170, 248, 8, 60, 1222, 322, 1010, TextAlignmentOptions.Left),
                At(480, 430, 170, 112, 8, 60, 368, 322, 594, TextAlignmentOptions.Right),
                At(760, 330, 160, 180, 12, 110, 896, 190, 850, TextAlignmentOptions.Left),
                At(1310, 720, 178, 248, -8, -60, 1310, 786, 1386),
                At(760, 680, 252, 180, 4, -110, 760, 756, 872),
            },
            Round = P(330, 172), Slip = P(330, 204), Answer = P(330, 232),
            Pays = P(1010, 898), Gain = P(1010, 930), Unit = P(1010, 962),
            GroupHead = P(1692, 250), GroupRound = P(1692, 282), Mine = P(1692, 385), MineWords = P(1692, 462), Across = P(1692, 520),
            AcrossWords = P(1722, 520), Theirs = P(1692, 640), TheirsWords = P(1692, 717), Classes = P(1692, 752), RingWide = 112
        };

        // upright the groups stand under the five; the tour's arrow comes up to the bridge from the card below
        static readonly Layout Tall = new Layout
        {
            Size = P(1080, 2160), Bounds = Rect.MinMaxRect(20, 400, 1060, 1305), Beside = true,
            Head = new[]
            {
                At(180, 940, 130, 112, -8, -60, 188, 988, 98),
                At(882, 690, 124, 248, 8, 60, 882, 712, 946),
                At(198, 690, 124, 112, 8, 60, 198, 712, 100),
                At(470, 636, 118, 165, 12, 110, 566, 548, 386, TextAlignmentOptions.Left),
                At(902, 940, 130, 248, -8, -60, 892, 988, 968),
                At(540, 930, 192, 180, 4, -110, 540, 998, 630),
            },
            Round = P(540, 414), Slip = P(540, 446), Answer = P(540, 474),
            Pays = P(540, 1086), Gain = P(540, 1111), Unit = P(540, 1136), // clear of the lowest two rows of moves
            GroupHead = P(540, 1172), GroupRound = P(540, 1198), Classes = P(540, 1221), AcrossWords = P(540, 1249), Across = P(540, 1276),
            Mine = P(225, 1268), MineWords = P(250, 1342), Theirs = P(855, 1268), TheirsWords = P(830, 1342), RingWide = 92
        };

        // ------------------------------------------------------------------ colours (linear)

        static readonly Color Coop = new Color(.07f, .34f, .95f), Cheat = new Color(.88f, .055f, .075f), Gold = new Color(.90f, .50f, .045f),
            Rose = new Color(.75f, .09f, .22f), Ice = new Color(.20f, .55f, .92f), Steel = new Color(.075f, .10f, .15f),
            Words = new Color(.93f, .95f, .98f), Grey = new Color(.58f, .64f, .72f), GoldWords = new Color(1f, .77f, .34f),
            CoopWords = new Color(.52f, .74f, 1f), CheatWords = new Color(1f, .45f, .45f), RoseWords = new Color(1f, .50f, .64f), IceWords = new Color(.58f, .82f, 1f);

        /// <summary>The two colours of a lit mind, dark enough that the light of a shard does not turn them white.</summary>
        static readonly Color CoopMind = new Color(.012f, .11f, .42f), CheatMind = new Color(.38f, .008f, .02f);

        // ------------------------------------------------------------------ what is drawn

        ScreenStage stage;
        readonly Head[] heads = new Head[Seats + 1];
        readonly TextMeshPro[] names = new TextMeshPro[Seats + 1], rules = new TextMeshPro[Seats + 1];
        readonly CutPiece[,] flying = new CutPiece[Seats * 2, 2];
        CutPiece floor, veil, strips, piles, rings;
        TextMeshPro round, slip, answer, pays, gain, unit, groupHead, groupRound, mineWords, theirsWords, acrossWords, classes, yours, theirs;
        TextMeshPro[] plain;
        Transform[] texts;
        readonly Cut cut = new Cut();
        readonly List<Mesh> meshes = new List<Mesh>();

        LandSnapshot snapshot;
        DilemmaArena arena;
        PersonLife life;
        Layout layout;
        int version = -1;
        double roundStart;
        bool wasShown;
        float seenAlpha = -1;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx) { }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (LandService.Current == null) return;
            bool shown = LandView.PresetId == "dilemma";
            float alpha = EconomyEmphasis.Get(Part.Arena);
            if (version != PersonFocus.Version || snapshot != LandService.Current)
            {
                if (!HillRebuilds.Take()) return;
                // the tour looks its point up before the view is open
                version = PersonFocus.Version;
                snapshot = LandService.Current;
                life = PersonFocus.Life;
                arena = null;
                wasShown = false;
            }

            if (!shown)
            {
                wasShown = false;
                if (stage == null || !stage.Root.activeSelf) return;
                if (alpha > .25f && arena != null)
                {
                    // on the way out: what stands fades, nothing new is played
                    Alpha(alpha, false);
                    Heads();
                    return;
                }

                stage.Root.SetActive(false);
                veil.At.gameObject.SetActive(false);
                return;
            }

            // entering the view starts a fresh match, so the slip always comes a few seconds in
            if (!wasShown)
            {
                Match();
                if (arena == null) return;
                if (stage == null) Build();
                if (stage == null) return;
                wasShown = true;
                stage.Reset();
                stage.Root.SetActive(true);
                veil.At.gameObject.SetActive(true);
                layout = null;
            }

            Camera cam = rig.Cam;
            Layout want = Screen.height > Screen.width ? Tall : Wide;
            bool turned = want != layout;
            layout = want;
            if (turned) stage.Reset();
            Stand(cam);
            if (turned)
            {
                Arrange();
                Written();
            }

            // the round's clock is the flow clock's (FlowClock), so the rounds play on at a frozen year; a capture sets the flow
            // clock back to 0, and the round starts again with it
            float clock = (float)(FlowClock.Seconds - roundStart);
            if (clock < 0)
            {
                roundStart = FlowClock.Seconds;
                clock = 0;
            }

            if (clock >= RoundSeconds)
            {
                roundStart = FlowClock.Seconds;
                clock = 0;
                arena.Step();
                Written();
            }

            Fly(cam, clock / FlightSeconds);
            Alpha(alpha, turned);
            Heads();
            Quaternion facing = cam.transform.rotation;
            for (int i = 0; i < texts.Length; i++) texts[i].rotation = facing;
        }

        /// <summary>The heads turn, and take on how much of them the view has.</summary>
        void Heads()
        {
            for (int k = 0; k <= Seats; k++)
                if (heads[k].Shown) heads[k].Tick();
        }

        /// <summary>The five counterparts of the person now followed, at the start of a match.</summary>
        void Match()
        {
            arena = life == null || LandService.Model?.Lives == null ? null : DilemmaArena.Build(LandService.Model.Lives, snapshot.Players, LandService.Model.Data, life);
            roundStart = FlowClock.Seconds;
        }

        // ------------------------------------------------------------------ building, once

        void Build()
        {
            if (Cut.Material() == null || HeadShapes.Get(HeadShapes.Anyone) == null) return;
            stage = new ScreenStage(transform, "Cooperate or cheat");
            floor = new CutPiece(stage.At, "Seats");
            strips = new CutPiece(stage.At, "Last moves");
            piles = new CutPiece(stage.At, "Won");
            rings = new CutPiece(stage.At, "The groups");

            // the world behind is darkened, so that nothing of it runs through the heads and words
            veil = new CutPiece(transform, "Dark behind");
            cut.Clear();
            cut.Fill = 0;
            cut.Quiet = 0;
            cut.Quad(new Vector3(-3, -3, 0), new Vector3(3, -3, 0), new Vector3(3, 3, 0), new Vector3(-3, 3, 0), new Color(.0016f, .002f, .0036f, 1), 0);
            cut.Into(veil.Mesh, 8);
            cut.Quiet = .1f;
            meshes.Add(veil.Mesh);
            meshes.Add(floor.Mesh);
            meshes.Add(strips.Mesh);
            meshes.Add(piles.Mesh);
            meshes.Add(rings.Mesh);

            Mesh coop = Plate(Coop, "Move blue"), cheat = Plate(Cheat, "Move red");
            for (int i = 0; i < Seats * 2; i++)
            {
                flying[i, 0] = new CutPiece(stage.At, "Cooperates", coop);
                flying[i, 1] = new CutPiece(stage.At, "Cheats", cheat);
            }

            for (int k = 0; k <= Seats; k++)
            {
                heads[k] = new Head(stage.At, HeadShapes.Anyone, PeoplesData.Blue, 3300, k < Seats ? "Counterpart " + k : "The person") { Run = .5f };
                names[k] = stage.Label("Name", k < Seats ? 26 : 30, k < Seats ? Words : GoldWords);
                rules[k] = stage.Label("Rule", 21, Grey);
            }

            round = stage.Label("Round", 28, Words);
            slip = stage.Label("Slip", 22, Words);
            answer = stage.Label("Answer", 22, Words);
            pays = stage.Label("Pays", 22, Grey);
            gain = stage.Label("Gain", 22, GoldWords);
            unit = stage.Label("Plate", 21, Grey);
            groupHead = stage.Label("Groups", 28, Words);
            groupRound = stage.Label("Season", 21, Grey);
            mineWords = stage.Label("One party", 22, Words);
            theirsWords = stage.Label("The other", 22, Words);
            acrossWords = stage.Label("Across", 22, Words);
            classes = stage.Label("Classes", 21, Grey);
            // which row of a pair's last moves is whose, said once, at the first
            yours = stage.Label("Upper row", 15, Grey, TextAlignmentOptions.Right);
            theirs = stage.Label("Lower row", 15, Grey, TextAlignmentOptions.Right);
            yours.text = "you";
            theirs.text = "they";
            plain = new[] { round, slip, answer, pays, gain, unit, groupHead, groupRound, mineWords, theirsWords, acrossWords, classes, yours, theirs };
            var all = stage.Root.GetComponentsInChildren<TextMeshPro>(true);
            texts = new Transform[all.Length];
            for (int i = 0; i < all.Length; i++) texts[i] = all[i].transform;
        }

        /// <summary>A plate 1 long along x, folded.</summary>
        Mesh Plate(Color tier, string called)
        {
            cut.Clear();
            cut.Fill = .45f;
            cut.Plate(new Vector3(-.5f, -.32f, 0), new Vector3(.5f, -.22f, 0), new Vector3(.5f, .22f, 0), new Vector3(-.5f, .32f, 0), .16f, tier, 1);
            var mesh = cut.Into(new Mesh { name = called }, 1);
            meshes.Add(mesh);
            return mesh;
        }

        // ------------------------------------------------------------------ places

        static Vector3 V(Vector2 p, float z = 0) => ScreenStage.V(p, z);

        /// <summary>The stage before the view's own pose; on the tour before the camera as it stands, which frames the stop's
        /// point. The dark stands behind it, before the camera wherever that is.</summary>
        void Stand(Camera cam)
        {
            CameraPose pose = (ViewPresets.Get("dilemma") ?? HillPresets.Person("dilemma")).Pose();
            var director = DirectorMode.Current;
            if (director != null && director.TourRunning)
            {
                Vector3 turn = cam.transform.eulerAngles;
                pose.Pitch = turn.x;
                pose.Yaw = turn.y;
                pose.Target = cam.transform.position + cam.transform.forward * pose.Distance;
            }

            stage.Place(pose, layout.Size, layout.Bounds);
            float far = Vector3.Distance(cam.transform.position, pose.Target) * 1.13f, tall = far * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
            veil.At.SetPositionAndRotation(cam.transform.position + cam.transform.forward * far, cam.transform.rotation);
            var cover = new Vector3(tall * Mathf.Max(1, cam.aspect) / 2.5f, tall / 2.5f, 1);
            if (veil.At.localScale != cover) veil.At.localScale = cover;
        }

        bool There(int k) => k == Seats || k < arena.Seats.Length;

        void Arrange()
        {
            var shape = HeadShapes.Get(HeadShapes.Anyone);
            cut.Clear();
            cut.Fill = .5f;
            for (int k = 0; k <= Seats; k++)
            {
                Seat seat = layout.Head[k];
                bool there = There(k);
                float size = seat.High / (shape.Top - shape.Foot);
                heads[k].Place(V(seat.Neck, seat.Depth) + new Vector3(0, -shape.Foot * size, 0), Quaternion.Euler(seat.Pitch, seat.Yaw, 0), size);
                heads[k].Shown = there;
                ScreenStage.Align(names[k], seat.Align);
                ScreenStage.Align(rules[k], seat.Align);
                names[k].transform.localPosition = V(seat.Words);
                rules[k].transform.localPosition = V(seat.Words + new Vector2(0, Broken(seat) ? 40 : 28));
                names[k].gameObject.SetActive(there);
                rules[k].gameObject.SetActive(there);
                if (!there) continue;
                // a cut ring under the neck, seen a little from above
                float r = seat.High * (k == Seats ? .30f : .34f);
                Ring(seat.Neck + new Vector2(0, 2), seat.Depth, r - 7, r, 18, 0, 1, Steel * (k == Seats ? 2.4f : 1.5f), 5);
            }

            cut.Into(floor.Mesh, 4000);

            round.transform.localPosition = V(layout.Round);
            slip.transform.localPosition = V(layout.Slip);
            answer.transform.localPosition = V(layout.Answer);
            pays.transform.localPosition = V(layout.Pays);
            gain.transform.localPosition = V(layout.Gain);
            unit.transform.localPosition = V(layout.Unit);
            groupHead.transform.localPosition = V(layout.GroupHead);
            groupRound.transform.localPosition = V(layout.GroupRound);
            mineWords.transform.localPosition = V(layout.MineWords);
            theirsWords.transform.localPosition = V(layout.TheirsWords);
            ScreenStage.Align(acrossWords, layout.Beside ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
            acrossWords.transform.localPosition = V(layout.AcrossWords);
            classes.transform.localPosition = V(layout.Classes);
            Vector2 first = StripAt(layout.Head[0]);
            yours.transform.localPosition = V(first + new Vector2(-6, 3));
            theirs.transform.localPosition = V(first + new Vector2(-6, 19));
        }

        /// <summary>Upright, the words beside a head (the boss's) have no room for one line before the next head: their rule
        /// and points stand in two.</summary>
        bool Broken(Seat at) => layout.Beside && at.Align == TextAlignmentOptions.Left;

        /// <summary>Where a pair's last moves begin, under the name's lines.</summary>
        Vector2 StripAt(Seat at) =>
            new Vector2(at.Words.x - (at.Align == TextAlignmentOptions.Left ? 0 : at.Align == TextAlignmentOptions.Right ? Strip * 11 - 2 : Strip * 5.5f), at.Words.y + (Broken(at) ? 70 : 46));

        /// <summary>A ring of cut plates lying level, seen a little from above, cut into the piece now being made.</summary>
        void Ring(Vector2 middle, float depth, float inner, float outer, int plates, float from, float share, Color tier, float thick)
        {
            const float Tip = -.42f;   // radians: the near side lower
            float cos = Mathf.Cos(Tip), sin = Mathf.Sin(Tip);
            Vector3 centre = V(middle, depth);
            Vector3 On(float a, float r, float y) => centre + new Vector3(Mathf.Cos(a) * r, y * cos - Mathf.Sin(a) * r * sin, y * sin + Mathf.Sin(a) * r * cos);
            int n = Mathf.Max(1, Mathf.RoundToInt(plates * share));
            float span = 2 * Mathf.PI * share;
            for (int i = 0; i < n; i++)
            {
                float a = from + span * (i + .08f) / n, b = from + span * (i + .92f) / n;
                cut.Quad(On(a, inner, thick), On(a, outer, thick), On(b, outer, thick), On(b, inner, thick), tier);
                float fill = cut.Fill;
                cut.Fill = fill * .35f;
                cut.Quad(On(a, outer, 0), On(b, outer, 0), On(b, outer, thick), On(a, outer, thick), tier, .5f);
                cut.Fill = fill;
            }
        }

        // ------------------------------------------------------------------ what changes each round

        static string Rule(PdStrategy s, bool mine)
        {
            switch (s)
            {
                case PdStrategy.TitForTat: return mine ? "copies their last move" : "copies your last move";
                case PdStrategy.GenerousTitForTat: return "forgives now and then";
                case PdStrategy.WinStayLoseShift: return "keeps what paid";
                case PdStrategy.AlwaysCooperate: return "always cooperates";
                case PdStrategy.AlwaysDefect: return "always cheats";
                case PdStrategy.Grim: return "never forgives";
                default: return "flips a coin";
            }
        }

        static string Called(string role)
        {
            switch (role)
            {
                case "Neighbor": return "Neighbour";
                case "Boss / firm": return "Boss";
                case "Client firm": return "Client";
                case "Other tribe": return "The other party";
                default: return role;
            }
        }

        static string Whole(double v) => v.ToString("0", CultureInfo.InvariantCulture);

        static string Of100(float share) => Mathf.RoundToInt(100 * Mathf.Clamp01(share)).ToString(CultureInfo.InvariantCulture);

        void Written()
        {
            for (int k = 0; k <= Seats; k++)
            {
                if (!There(k)) continue;
                var seat = k < Seats ? arena.Seats[k] : null;
                names[k].text = seat != null ? Called(seat.Role) : "You";
                // theirs are one game's points, yours those of all your games
                rules[k].text = Rule(seat != null ? seat.Strategy : arena.Strategy, seat == null) + (Broken(layout.Head[k]) ? "\n" : " · ") + Whole(seat != null ? seat.TheirScore : arena.Score) + " points" +
                                (seat == null ? " in " + Count(arena.Seats.Length) + " games" : "");
            }

            round.text = "Round " + arena.Round + " of " + DilemmaArena.MatchRounds + (arena.Matches > 0 ? ", match " + (arena.Matches + 1) : "");
            Slipped();
            var pay = arena.Pay;
            pays.text = "Both cooperate " + Whole(pay.R) + " each · both cheat " + Whole(pay.P) + " each · one cheats: " + Whole(pay.T) + " and " + Whole(pay.S);
            double perPoint = DilemmaArena.PointValue * Math.Max(1000, life.Now.Disposable);
            // of this match, as the points and the piles beside it
            double more = arena.Score - arena.Pay.P * arena.Round * arena.Seats.Length;
            gain.text = "You: " + Whole(Math.Abs(more)) + (more >= 0 ? " points more" : " points fewer") +
                        " than if all had always cheated, about " + PersonLife.Money(Math.Abs(more) * perPoint) + " (assumed)";
            unit.text = "a gold plate is " + Whole(PlatePoints) + " points";
            Stripes();
            Piles();
            Groups();
        }

        static string Count(int n) => n == 5 ? "five" : n == 4 ? "four" : n == 3 ? "three" : n == 2 ? "two" : n.ToString(CultureInfo.InvariantCulture);

        void Slipped()
        {
            var seat = arena.Seats[arena.SlipSeat];
            string whom = Called(seat.Role).ToLowerInvariant();
            // where the two were not at peace before, there is no story of one mistake to tell
            if (!arena.Mistake)
            {
                slip.text = answer.text = "";
                return;
            }

            if (arena.Round <= DilemmaArena.SlipRound)
            {
                slip.text = "In round " + (DilemmaArena.SlipRound + 1) + " you cheat your " + whom + " once";
                answer.text = "";
                slip.color = Grey;
                return;
            }

            // the partner answers the slip in the next round: until that move is played there is no verdict, and the quarrel
            // goes on only while the last round played still had cheating
            int reply = DilemmaArena.SlipRound + 1, played = seat.TheirMoves.Count;
            bool replied = played > reply, struck = replied && seat.TheirMoves[reply] == PdMove.Defect, still = false;
            int feud = 0;
            for (int t = reply; t < played; t++)
            {
                still = seat.TheirMoves[t] == PdMove.Defect || seat.MyMoves[t] == PdMove.Defect;
                if (still) feud++;
            }

            slip.color = Words;
            slip.text = "Round " + (DilemmaArena.SlipRound + 1) + ": you cheated your " + whom + " once";
            answer.color = CheatWords;
            if (!replied) answer.text = "";
            else if (feud > 2 && still) answer.text = "the quarrel goes on: " + feud + " rounds with cheating";
            else if (feud > 2)
            {
                answer.text = "after " + feud + " rounds with cheating, you both cooperate again";
                answer.color = CoopWords;
            }
            else if (struck) answer.text = !still ? "cheated back, then cooperation returned" : "cheated back the next round";
            else
            {
                answer.text = "did not cheat back";
                answer.color = CoopWords;
            }
        }

        /// <summary>The last moves of each pair: the person's above, the other's below.</summary>
        void Stripes()
        {
            cut.Clear();
            cut.Fill = .55f;
            for (int k = 0; k < Seats && k < arena.Seats.Length; k++)
            {
                var seat = arena.Seats[k];
                Seat at = layout.Head[k];
                int n = seat.MyMoves.Count, first = Mathf.Max(0, n - Strip);
                float x0 = StripAt(at).x, y = StripAt(at).y;
                for (int t = first; t < n; t++)
                {
                    bool slipped = t == DilemmaArena.SlipRound && k == arena.SlipSeat;
                    float x = x0 + (t - first) * 11;
                    Tile(x, y, slipped ? 11 : 9, seat.MyMoves[t] == PdMove.Cooperate ? Coop : Cheat);
                    Tile(x, y + 16, 9, seat.TheirMoves[t] == PdMove.Cooperate ? Coop : Cheat);
                }
            }

            cut.Into(strips.Mesh, 4000);
        }

        void Tile(float x, float y, float side, Color tier)
        {
            float d = (side - 9) * .5f;
            cut.Quad(V(new Vector2(x - d, y - d)), V(new Vector2(x + side - d, y - d)), V(new Vector2(x + side - d, y + side - d)), V(new Vector2(x - d, y + side - d)), tier, .6f);
        }

        /// <summary>What each has won in the match, plates of so many points in columns beside the neck.</summary>
        void Piles()
        {
            cut.Clear();
            cut.Fill = .35f;
            for (int k = 0; k <= Seats; k++)
            {
                if (!There(k)) continue;
                Seat at = layout.Head[k];
                float plates = (k < Seats ? arena.Seats[k].TheirScore : arena.Score) / PlatePoints;
                // columns grow away from the head
                float side = at.Pile.x >= at.Neck.x ? 1 : -1;
                for (int i = 0; i < Mathf.CeilToInt(plates - .01f); i++)
                {
                    float part = Mathf.Clamp(plates - i, .2f, 1);
                    int column = i / (int)ColumnPlates, row = i % (int)ColumnPlates;
                    float x = at.Pile.x + side * column * 24 - 8, y = -at.Pile.y + row * 3.8f;
                    cut.Slab(x, x + 16 * part, y, 2.6f, 4, 2, Gold);
                }
            }

            cut.Into(piles.Mesh, 4000);
        }

        /// <summary>The group level at the season's round for this arena round: the person's party first; an independent
        /// sees the Democrats' first.</summary>
        void Groups()
        {
            var season = snapshot.Society;
            if (season?.CoPartisan == null || season.CrossPartisan == null)
            {
                groupHead.text = groupRound.text = mineWords.text = theirsWords.text = acrossWords.text = classes.text = "";
                rings.Shown = false;
                return;
            }

            rings.Shown = true;
            int r = Mathf.Clamp(arena.Total % (season.Rounds + 1), 0, Math.Min(season.CoPartisan.Length, season.CrossPartisan.Length) - 1);
            float co = season.CoPartisan[r], cross = season.CrossPartisan[r];
            float same = season.SameGroup != null && r < season.SameGroup.Length ? season.SameGroup[r] : co;
            float other = season.OtherGroup != null && r < season.OtherGroup.Length ? season.OtherGroup[r] : cross;
            float dem = season.CoDemocrat != null && r < season.CoDemocrat.Length ? season.CoDemocrat[r] : co;
            float rep = season.CoRepublican != null && r < season.CoRepublican.Length ? season.CoRepublican[r] : co;
            byte tribe = life.Now.Tribe;
            bool republican = tribe == 1;

            cut.Clear();
            float wide = layout.RingWide;
            for (int side = 0; side < 2; side++)
            {
                bool rose = side == 0 ? republican : !republican;
                Vector2 at = side == 0 ? layout.Mine : layout.Theirs;
                Color party = rose ? Rose : Ice;
                cut.Fill = .3f;
                Ring(at, 0, wide * .66f, wide * .82f, 16, 0, 1, party, 9);
                // the gold arc: how often its groups cooperate among themselves, from the far side round
                cut.Fill = .45f;
                Ring(at, 0, wide * .9f, wide, 32, Mathf.PI * .5f, Mathf.Max(.02f, rose ? rep : dem), Gold, 7);
                cut.Fill = .35f;
                for (int m = 0; m < 7; m++)
                {
                    float a = m * Mathf.PI * 2 / 7 + .4f;
                    cut.Stone(V(at + new Vector2(Mathf.Cos(a) * wide * .34f, Mathf.Sin(a) * wide * .14f - 8), Mathf.Sin(a) * wide * .3f), 8, party);
                }
            }

            // the bridge: broader the more they cooperate across, and of its ten plates as many blue as that, the rest red
            int blue = Mathf.RoundToInt(10 * cross);
            cut.Fill = .4f;
            float broad = 8 + 30 * cross;
            if (layout.Beside)
            {
                float from = layout.Mine.x + wide + 14, to = layout.Theirs.x - wide - 14;
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.Lerp(from, to, (i + .08f) / 10), b = Mathf.Lerp(from, to, (i + .92f) / 10), y = layout.Across.y;
                    cut.Plate(V(new Vector2(a, y - broad * .25f)), V(new Vector2(b, y - broad * .25f)), V(new Vector2(b, y + broad * .25f)), V(new Vector2(a, y + broad * .25f)), 6, i < blue ? Coop : Cheat);
                }
            }
            else
            {
                float from = layout.MineWords.y + 20, to = layout.Theirs.y - wide * .45f - 6;
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.Lerp(from, to, (i + .1f) / 10), b = Mathf.Lerp(from, to, (i + .9f) / 10), x = layout.Across.x;
                    cut.Plate(V(new Vector2(x - broad * .5f, a)), V(new Vector2(x + broad * .5f, a)), V(new Vector2(x + broad * .5f, b)), V(new Vector2(x - broad * .5f, b)), 4, i < blue ? Coop : Cheat);
                }
            }

            cut.Into(rings.Mesh, 4000);

            groupHead.text = "The groups";
            groupRound.text = "cooperating, of 100 · round " + r + " of " + season.Rounds;
            string Party(bool rose) => (rose ? "Republicans " : "Democrats ") + Of100(rose ? rep : dem) + (tribe != 2 && rose == republican ? ", yours" : "");
            mineWords.text = Party(republican);
            theirsWords.text = Party(!republican);
            mineWords.color = republican ? RoseWords : IceWords;
            theirsWords.color = republican ? IceWords : RoseWords;
            acrossWords.text = "between them " + Of100(cross);
            classes.text = "within a class " + Of100(same) + " · between classes " + Of100(other);
        }

        // ------------------------------------------------------------------ what moves

        Vector2 MindOf(int k)
        {
            Seat at = layout.Head[k];
            return at.Neck + new Vector2(0, -at.High * .74f);
        }

        void Lit(int head, int part, int parts, Color c, float much)
        {
            for (int s = 0; s < HeadShapes.Shards; s++)
                if (s * parts / HeadShapes.Shards == part) heads[head].Paint(s, c, much);
        }

        /// <summary>The plates of this round's moves on their way, and the minds they leave lit in their colours.</summary>
        void Fly(Camera cam, float t)
        {
            bool under = t < 1;
            float e = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t)), lit = Mathf.Clamp01(Mathf.Min(t * 5, (1.25f - t) * 3));
            int n = Mathf.Min(Seats, arena.Seats.Length);
            float glow = .72f * lit;
            for (int k = 0; k < Seats; k++)
            {
                bool played = k < n && arena.Seats[k].MyMoves.Count > 0;
                int last = played ? arena.Seats[k].MyMoves.Count - 1 : 0;
                for (int way = 0; way < 2; way++)
                {
                    bool cheats = played && (way == 0 ? arena.Seats[k].MyMoves[last] : arena.Seats[k].TheirMoves[last]) == PdMove.Defect;
                    for (int colour = 0; colour < 2; colour++) flying[k * 2 + way, colour].Shown = played && under && colour == (cheats ? 1 : 0);
                    if (!played) continue;
                    int from = way == 0 ? Seats : k, to = way == 0 ? k : Seats;
                    // the mind it leaves: the person's in as many parts as they deal with
                    if (from == Seats) Lit(Seats, k, n, cheats ? CheatMind : CoopMind, glow);
                    else Lit(k, 0, 1, cheats ? CheatMind : CoopMind, glow);
                    if (!under) continue;
                    Vector2 a = MindOf(from), b = MindOf(to), d = (b - a).normalized, aside = new Vector2(-d.y, d.x) * 13;
                    // from the edge of the one head to the edge of the other, on two ways side by side
                    a += d * layout.Head[from].High * .46f + aside;
                    b += -d * layout.Head[to].High * .46f + aside;
                    float e1 = Mathf.Min(1, e + .05f);
                    Vector2 at = Vector2.Lerp(a, b, e) + new Vector2(0, -26 * Mathf.Sin(Mathf.PI * e));
                    Vector2 ahead = e1 > e ? Vector2.Lerp(a, b, e1) + new Vector2(0, -26 * Mathf.Sin(Mathf.PI * e1)) - at : b - a;
                    bool slipped = way == 0 && k == arena.SlipSeat && last == DilemmaArena.SlipRound;
                    var plate = flying[k * 2 + way, cheats ? 1 : 0].At;
                    plate.localPosition = stage.Before(cam, at, -230);
                    plate.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-ahead.y, ahead.x) * Mathf.Rad2Deg);
                    float size = slipped ? 58 : 36;
                    plate.localScale = new Vector3(size, size, size);
                }
            }

            // the person looks at one after another; after the slip, at the one they cheated
            int watched = arena.Round > DilemmaArena.SlipRound && arena.Round <= DilemmaArena.SlipRound + 6 ? arena.SlipSeat : n > 0 ? arena.Total / 2 % n : 0;
            heads[Seats].Glance(stage.At.TransformPoint(V(MindOf(watched), -60)), .3f);
        }

        void Alpha(float alpha, bool force)
        {
            if (!force && Mathf.Approximately(alpha, seenAlpha)) return;
            seenAlpha = alpha;
            float moves = EconomyEmphasis.Get(Part.Moves), pulses = EconomyEmphasis.Get(Part.Pulses), ground = EconomyEmphasis.Get(Part.Floor);
            for (int k = 0; k <= Seats; k++)
            {
                heads[k].Alpha = alpha;
                heads[k].Id = Cut.Undimmed;
                names[k].alpha = rules[k].alpha = alpha;
            }

            floor.Look(ground, 1, Cut.Undimmed);
            veil.Look(ground, 1, Cut.Undimmed);
            strips.Look(moves, 1, Cut.Undimmed);
            piles.Look(moves, 1, Cut.Undimmed);
            rings.Look(moves, 1, Cut.Undimmed);
            foreach (var plate in flying) plate.Look(pulses, 1.2f, Cut.Undimmed);
            foreach (TextMeshPro t in plain) t.alpha = alpha;
        }

        void OnDestroy()
        {
            stage?.Destroy();
            if (veil != null && veil.At != null) Destroy(veil.At.gameObject);
            foreach (Mesh m in meshes) Destroy(m);
            meshes.Clear();
        }
    }
}
