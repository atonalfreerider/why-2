using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Laws;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// "Show me around": the present in seventeen stops, for whoever sees it first: the tree of causes, the map of power, one person
    /// in the river of money, what may come, who wins. Each stop is one thought. It turns to where that is plain to see, asks the lens for it, and
    /// says it where the frontier always speaks (its sentence, top left), so what is learnt there stays of use. Nothing plays by
    /// itself: the viewer goes on when they like, may look around and click at every stop, and ends at their own place. A stop
    /// whose part is not there is left out. It has no narration.
    /// </summary>
    public sealed class FrontierWalk : GraphModule
    {
        sealed class Stop
        {
            public Mode Mode;
            public Lens Lens;

            /// <summary>The year it is told in; 0: today.</summary>
            public int Year;

            public Action Go;
            public Func<string> Says;

            /// <summary>Whether what it speaks of is there; null: always.</summary>
            public Func<bool> There;

            /// <summary>It shows the whole tree, the golden ring at its top.</summary>
            public bool Whole;
        }

        public static FrontierWalk Current { get; private set; }

        /// <summary>The sentence of this stop, or null while nobody is shown around.</summary>
        public static string Line { get; private set; }

        public static bool Running => Line != null;

        /// <summary>
        /// Where the row with "Next" stands, in canvas units from the top left corner: whoever prints the sentence says where
        /// it ends. Zero until then.
        /// </summary>
        public static Vector2 RowAt { get; set; }

        /// <summary>The height of the row of buttons.</summary>
        const float High = 34;

        /// <summary>Down to where the words of a stop and its buttons reach (canvas units from the top), 0 while nobody is shown around: a picture that fills the screen begins
        /// under them.</summary>
        public static float Reaches => Running && RowAt != Vector2.zero ? RowAt.y + High : 0;

        /// <summary>Over the frontier's own interface (42), under the tour's panel (50).</summary>
        const int SortingOrder = 43;

        /// <summary>On a tall screen the sentence (three lines at the most) and the row of buttons end above this share of the
        /// screen's height: the tree stands under it.</summary>
        const float UnderTheRow = 0.72f;

        /// <summary>Seconds from one way of seeing into the next.</summary>
        const float Turns = 1.8f;

        public override int Order => 76;

        GraphRoot root;
        List<Stop> stops;
        RectTransform row, back;
        TextMeshProUGUI nextName, count;
        FrontierWord leave;
        UiFade fade;
        int at = -1;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            Current = this;
            Line = null;
            RowAt = Vector2.zero;
            Canvas canvas = UiFactory.CreateCanvas("Frontier walk", SortingOrder, transform);
            row = UiFactory.Rect(canvas.transform, "Row");
            Button next = HudKit.Button(row, "Next", "Next", 16, Next);
            ((Image)next.targetGraphic).color = Color.white;
            nextName = next.GetComponentInChildren<TextMeshProUGUI>();
            nextName.color = GraphStyle.Background;
            nextName.fontStyle = FontStyles.Bold;
            back = (RectTransform)HudKit.Button(row, "Back", "Back", 15, Back).transform;
            count = FrontierUi.Bare(HudKit.Line(row, "Count", "", FrontierUi.Small, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left));
            leave = new FrontierWord(row, "Leave", "Leave", FrontierUi.Small, FrontierUi.Quiet, Leave);
            HudKit.PlaceTopLeft((RectTransform)next.transform, 0, 0, new Vector2(104, 34));
            HudKit.PlaceTopLeft(back, 114, 0, new Vector2(64, 34));
            HudKit.PlaceTopLeft(count.rectTransform, 194, 7, new Vector2(56, 20));
            leave.Place(264, 17);
            fade = new UiFade(row.gameObject, 0, 5, true);
            LabelSystem.KeepClear(row);
        }

        void OnDestroy()
        {
            Line = null;
            if (Current == this) Current = null;
        }

        /// <summary>Starts, from wherever the viewer is at the frontier; asked for once more, it stops.</summary>
        public void Begin()
        {
            if (!FrontierRoot.Ready || root.TourActive) return;
            if (Running)
            {
                Leave();
                return;
            }

            stops = Stops().FindAll(s => FrontierMode.Has(s.Mode) && (s.There == null || s.There()));
            RowAt = Vector2.zero;
            FrontierState.Placing = false;
            Show(0);
        }

        public void Next()
        {
            if (at + 1 < stops.Count)
            {
                Show(at + 1);
                return;
            }

            End();
            FrontierState.Placing = true;
        }

        public void Back()
        {
            if (at > 0) Show(at - 1);
        }

        /// <summary>The viewer has seen enough: the view stays before them, the water and the year go home.</summary>
        public void Leave()
        {
            End();
            Clear();
        }

        /// <summary>Nothing picked, nothing told, today, dry land.</summary>
        static void Clear()
        {
            FrontierShots.Do("person", "none");
            ChainLaws.Close();
            ChainShift.Drop();
            ChainScene.Begin(Scene.None);
            FrontierState.Picked = null;
            FrontierState.Year = FrontierState.Today;
            FrontierState.Sea = FrontierState.Goal = 0;
            FrontierState.TrueHeight = false;
        }

        void End()
        {
            at = -1;
            Line = null;
            fade.Show(false);
        }

        void Show(int stop)
        {
            at = stop;
            Stop s = stops[stop];
            Clear();
            Line = s.Says(); // before the question changes: it is the walk that asks, not the viewer
            FrontierMode.Set(s.Mode, Turns);
            FrontierState.Lens = s.Lens;
            if (s.Year > 0) FrontierState.Year = s.Year;
            s.Go();
            lowering = s.Whole && ScreenLayout.IsPortrait ? 3 : 0;
            nextName.text = stop + 1 < stops.Count ? "Next" : "Place me";
            back.gameObject.SetActive(stop > 0);
            count.text = (stop + 1).ToString(CultureInfo.InvariantCulture) + " of " + stops.Count.ToString(CultureInfo.InvariantCulture);
            fade.Show(true);
        }

        /// <summary>Frames still to go before the tree is set lower: it is done after the chain has flown where it wants to.</summary>
        int lowering;

        /// <summary>The whole tree under the buttons, its golden ring clear of them.</summary>
        void Lower()
        {
            List<Vector3> corners = new List<Vector3>();
            ChainForm.Now.Corners(true, corners);
            if (corners.Count == 0) return;
            Rect free = ChainRoot.Free;
            free.yMax = UnderTheRow;
            root.Rig.FlyTo(ChainRoot.Frame(corners, free, ChainRoot.Pitch, 0), Turns);
        }

        void Update()
        {
            if (root == null) return;
            float dt = GraphTime.Delta;
            fade.Tick(dt);
            leave.Tick(dt);
            if (!Running) return;
            // whoever flies off to the clock, or starts the long tour, has left
            if (root.TourActive || !FrontierRoot.Here && !root.Rig.Flying)
            {
                Leave();
                return;
            }

            if (lowering > 0 && ChainForm.Now != null && !ChainForm.Now.Busy && --lowering == 0) Lower();
            row.Place(new Vector2(0, 1), new Vector2(0, 1), RowAt == Vector2.zero ? new Vector2(-1000, 0) : new Vector2(RowAt.x, -RowAt.y), new Vector2(324, High));
            Keyboard kb = Keyboard.current;
            if (kb == null || HudKit.TypingInField()) return;
            if (kb.spaceKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Next();
            else if (kb.leftArrowKey.wasPressedThisFrame) Back();
            else if (kb.escapeKey.wasPressedThisFrame) Leave();
        }

        // ---------------------------------------------------------------- the stops

        /// <summary>What there is to know, and in white what to keep.</summary>
        static string Say(string plain, string bright) => $"{plain}\n<b><cspace=-0.04em><color=#FFFFFF>{bright}</color></cspace></b>";

        List<Stop> Stops() => new List<Stop>
        {
            new Stop { Mode = Mode.Why, Lens = Lens.People, Whole = true, Go = FrontierMode.Open, Says = () => Say("Everything we make grows on one tree.", "Each crown stands on what it needs.") },
            new Stop
            {
                Mode = Mode.Why, Lens = Lens.People, Go = () => Meet("tsmc"), There = () => Known("tsmc"),
                Says = () => Say("Most machines that think run on NVIDIA\u2019s chips.", "Those come from one firm in Taiwan.")
            },
            new Stop
            {
                Mode = Mode.Why, Lens = Lens.Money, Whole = true, Go = FrontierMode.Open, There = () => Gold(8) != null,
                Says = () => Say("Money falls from buyer to seller. What stays beyond the usual is gold.", $"Eight firms hold {Gold(8)} of 100 dollars of it.")
            },
            new Stop
            {
                Mode = Mode.Why, Lens = Lens.Power, Whole = true, Go = FrontierMode.Open, There = () => Years("tsmc") != null && Years("openai") != null,
                Says = () => Say($"By our reckoning TSMC\u2019s moat is deep: {Years("tsmc")} years for a rival.", $"OpenAI\u2019s is shallow: {Years("openai")}.")
            },
            new Stop
            {
                Mode = Mode.Why, Lens = Lens.People, There = () => FrontierShots.Knows("law"),
                Go = () =>
                {
                    FrontierMode.Open();
                    FrontierShots.Do("law", "erode");
                },
                Says = () => Say("A few laws hold in every trade.", "One of them: gold draws rivals.")
            },
            new Stop
            {
                Mode = Mode.Why, Lens = Lens.People, Whole = true, There = () => FrontierShots.Knows("push"),
                Go = () =>
                {
                    FrontierMode.Open();
                    FrontierShots.Do("push", "ai-work");
                },
                Says = () => Say("The field never stands still. Machines push from above,", "the ground moves from below.")
            },
            new Stop
            {
                Mode = Mode.Why, Lens = Lens.People, Whole = true, Go = FrontierMode.Open,
                Says = () => Say("The golden ring: those who own it all and steer it.", "One in a hundred owns 42 of every 100 dollars.")
            },
            new Stop
            {
                Mode = Mode.Why, Lens = Lens.People, Year = 1900, Go = FrontierMode.Open, There = () => ChainState.Net != null && ChainState.Net.Moments.Count > 1,
                Says = () => Say("In 1900 the top was shops: on horses, on grain, on farmers.", "The longest chain of work was shorter: some 5 to 8 steps. Today some 10 to 14.")
            },
            new Stop
            {
                Mode = Mode.Where, Lens = Lens.People, Go = FrontierPlaces.GoWorld,
                Says = () => Say("The same world as a map. Each land is as large as its power:", Largest())
            },
            new Stop
            {
                // the law's own picture: two lands, and the blow going back
                Mode = Mode.Why, Lens = Lens.People, There = () => FrontierShots.Knows("law"),
                Go = () =>
                {
                    FrontierMode.Open();
                    FrontierShots.Do("law", "return");
                },
                // counted over the moves of states (field.json, the law "return"): it holds, but weakly
                Says = () => Say("Between states a blow mostly brings a blow:", "69 times in 100. After a kindness a blow comes 50 times.")
            },
            new Stop
            {
                Mode = Mode.Why, Lens = Lens.People, Go = () => FrontierShots.Do("person", "hospital-nurse"), There = () => FrontierShots.Knows("person"),
                Says = () => Say("Money runs through every mind.", "What runs past, and who else could do it, decide what stays.")
            },
            new Stop
            {
                Mode = Mode.Next, Lens = Lens.People, Go = () => See(NextPicture.Year),
                Says = () => Say("Nobody knows next year yet, so the gates stand open.", "Turn the year back and see what came.")
            },
            new Stop
            {
                Mode = Mode.Next, Lens = Lens.People, Go = () => See(NextPicture.Clocks), There = () => NextPictures.Ready(NextPicture.Clocks),
                // counted in Tools/laws/clock/SCORES.md: how often a law was clearly nearer to what came than "as before"
                Says = () => Say("39 times the clock was set back, and our laws had to say what comes.", "For matter they beat the simple guess 9 times in 11, for people 4 in 16.")
            },
            new Stop
            {
                Mode = Mode.Next, Lens = Lens.People, Go = () => See(NextPicture.Stays), There = () => Staying() != null,
                Says = () => Say("A head is as solid as its chance to stay in office.", Staying())
            },
            new Stop
            {
                Mode = Mode.Next, Lens = Lens.People, Go = () => See(NextPicture.Months), There = () => NextPictures.Ready(NextPicture.Months),
                // the middles of Tools/laws/now/forecasts-2027-06.json: tokens 2.1 times, the longest task 1.9; programmers 0.99, call centres 0.97, electricity 1.02
                Says = () => Say("What is counted today, carried on to the end of June 2027:", "what machines do may double. Jobs and electricity hardly move.")
            },
            new Stop
            {
                Mode = Mode.Next, Lens = Lens.People, Go = () => See(NextPicture.Holds), There = () => Holding() != null,
                Says = () => Say("Who wins while all this changes?", Holding())
            },
            new Stop
            {
                Mode = Mode.Where, Lens = Lens.People, Go = FrontierPlaces.GoWorld,
                Says = () => Say("You stand in this too.", "Find your place, and the ways that lead up.")
            }
        };

        /// <summary>The lands with the most power today, two, or three where the second shares its number, and how much of every hundred each has, as their cards say it.</summary>
        static string Largest()
        {
            FrontierLand land = FrontierRoot.Land;
            int first = -1, second = -1, third = -1;
            float most = 0, next = 0, after = 0;
            for (int z = 0; z < land.Zones.Count; z++)
            {
                float share = land.Shares.Share(z, Measure.Power, FrontierState.Today);
                if (share > most)
                {
                    (third, after) = (second, next);
                    (second, next) = (first, most);
                    (first, most) = (z, share);
                }
                else if (share > next)
                {
                    (third, after) = (second, next);
                    (second, next) = (z, share);
                }
                else if (share > after) (third, after) = (z, share);
            }

            string head = $"{The(land, first)} {PowerShares.Say(most)} of 100, {The(land, second)}", both = PowerShares.Say(next);
            return third >= 0 && PowerShares.Say(after) == both ? $"{head} and {The(land, third)} {both} each." : $"{head} {both}.";
        }

        // today's name: the walk may come from a year in which a land was called otherwise
        static string The(FrontierLand land, int z) => land.Zones[z].id is "USA" or "EU27" or "MEA" ? "the " + land.Called(z) : land.Called(z);

        /// <summary>One of the pictures beside the rivers.</summary>
        static void See(NextPicture picture)
        {
            // the picture first: it says from where it is seen
            NextState.OpenPicture(picture);
            FrontierMode.Open();
        }

        /// <summary>How many of the leaders of states may still be there at the last date asked: the sum of their chances; null: nothing was forecast.</summary>
        static string Staying()
        {
            TodayBook book = LawDesk.Today;
            TodayBook.Group states = book == null ? null : Array.Find(book.groups, g => g.id == "states");
            if (states == null || states.dates.Length < 2 || !NextPictures.Ready(NextPicture.Stays)) return null;
            float still = 0;
            int all = 0;
            foreach (TodayBook.Person p in book.In(states))
            {
                if (p.chance.Length == 0) continue;
                still += p.chance[p.chance.Length - 1];
                all++;
            }

            return $"Of {all} leaders of states about {Mathf.RoundToInt(still)} may be left at the {states.dates[states.dates.Length - 1].name}.";
        }

        /// <summary>How many of the ideas on who wins stand well, and one that fell; null: the picture is not there.</summary>
        static string Holding()
        {
            WinsBook book = NextPictures.Ready(NextPicture.Holds) ? (NextPictures.Of(NextPicture.Holds) as WinsLayer)?.Book : null;
            if (book == null) return null;
            int well = Array.FindAll(book.ideas, i => i.grade == "strong").Length;
            WinsBook.Idea first = Array.Find(book.ideas, i => i.grade == "fell" && i.first && i.about == "firm");
            return $"Of {book.ideas.Length} ideas {well} are well tested." + (first != null ? $" \u201C{first.name}\u201D fell." : "");
        }

        static bool Known(string id) => ChainState.Net?.Of(id) is ChainNet.Node n && n.Here;

        /// <summary>Its chain lights up, as a click on it would have it.</summary>
        static void Meet(string id) => FrontierState.Picked = ChainLayer.PickOf(ChainState.Net.Of(id));

        /// <summary>How many of a hundred dollars that stay beyond the usual stay with so many firms; null: there is no gold.</summary>
        static string Gold(int firms)
        {
            if (ChainState.Net == null) return null;
            List<double> of = new List<double>();
            double all = 0, few = 0;
            foreach (ChainNet.Node n in ChainState.Net.Nodes)
            {
                if (!n.Here || n.gold <= 0) continue;
                all += n.gold;
                if (n.kind == "company") of.Add(n.gold);
            }

            of.Sort((a, b) => b.CompareTo(a));
            for (int i = 0; i < firms && i < of.Count; i++) few += of[i];
            return all > 0 ? Math.Round(100 * few / all).ToString("0", CultureInfo.InvariantCulture) : null;
        }

        /// <summary>How long a rival would need to take its place, in whole years; null: nobody knows.</summary>
        static string Years(string id)
        {
            ChainNet.Node n = ChainState.Net?.Of(id);
            ChainField.Moat moat = n != null ? ChainField.Now?.Of(n) : null;
            return moat == null ? null : "\u2248 " + Math.Round(moat.years).ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
