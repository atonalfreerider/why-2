using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// "Show me around": the present in ten stops, for whoever sees it first. Each stop is one thought. It flies to where that is
    /// plain to see, asks the lens for it, and says it where the frontier always speaks (its sentence, top left), so what is learnt
    /// there stays of use. Nothing plays by itself: the viewer goes on when they like, may look around and click at every stop, and
    /// ends at their own place. It has no narration.
    /// </summary>
    public sealed class FrontierWalk : GraphModule
    {
        sealed class Stop
        {
            public Lens Lens;
            public Action Go;
            public Func<string> Says;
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

        /// <summary>Over the frontier's own interface (42), under the tour's panel (50).</summary>
        const int SortingOrder = 43;

        /// <summary>Where the sea stands at the stop about height: a round sum near what the middle American adult owns.</summary>
        const double Water = 100_000;

        public override int Order => 76;

        GraphRoot root;
        FrontierLand land;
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
            leave.Place(250, 17);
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

            land = FrontierRoot.Land;
            stops ??= Stops();
            RowAt = Vector2.zero;
            FrontierState.Placing = false;
            FrontierMode.Set(Mode.Where, 1);
            Show(0);
        }

        void Next()
        {
            if (at + 1 < stops.Count)
            {
                Show(at + 1);
                return;
            }

            End();
            FrontierState.Placing = true;
        }

        void Back()
        {
            if (at > 0) Show(at - 1);
        }

        /// <summary>The viewer has seen enough: the view stays before them, the water and the year go home.</summary>
        void Leave()
        {
            End();
            FrontierState.Sea = 0;
            FrontierState.Year = FrontierState.Today;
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
            FrontierState.Picked = null;
            FrontierState.Year = FrontierState.Today;
            FrontierState.Sea = FrontierState.Goal = 0;
            FrontierState.TrueHeight = false;
            FrontierState.Lens = s.Lens;
            s.Go();
            Line = s.Says();
            nextName.text = stop + 1 < stops.Count ? "Next" : "Place me";
            back.gameObject.SetActive(stop > 0);
            count.text = (stop + 1).ToString(CultureInfo.InvariantCulture) + " of " + stops.Count.ToString(CultureInfo.InvariantCulture);
            fade.Show(true);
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

            row.Place(new Vector2(0, 1), new Vector2(0, 1), RowAt == Vector2.zero ? new Vector2(-1000, 0) : new Vector2(RowAt.x, -RowAt.y), new Vector2(310, 34));
            Keyboard kb = Keyboard.current;
            if (kb == null || HudKit.TypingInField()) return;
            if (kb.spaceKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Next();
            else if (kb.leftArrowKey.wasPressedThisFrame) Back();
            else if (kb.escapeKey.wasPressedThisFrame) Leave();
        }

        // ---------------------------------------------------------------- the stops

        List<Stop> Stops() => new List<Stop>
        {
            new Stop { Lens = Lens.People, Go = FrontierPlaces.GoWorld, Says = () => "Everyone alive stands on this land, each on the same small patch. Where people are many, land is wide." },
            new Stop
            {
                Lens = Lens.People,
                Go = () =>
                {
                    FrontierPlaces.GoWorld();
                    FrontierState.Sea = FrontierLaw.Money(Water);
                },
                Says = () => $"Height is what one owns. The sea stands at $100,000: {Dry("USA")} of adults in the United States are still dry, {Dry("IND")} in India."
            },
            new Stop { Lens = Lens.People, Go = Someone, Says = () => "Every light is one person. Money leaves them in two rivers: toward what they want, away from what they fear." },
            new Stop { Lens = Lens.Money, Go = America, Says = () => "What people spend runs through companies and comes back as wages. What is left over lifts the owners." },
            new Stop
            {
                Lens = Lens.People, Go = Company,
                Says = () => "A company is a body of its own. Its people come and go, a chief and a board steer it, and it lives on what they know."
            },
            new Stop { Lens = Lens.Power, Go = America, Says = () => "States have the same two rivers: ice for the wall, against fears; rose for the cities, toward desires." },
            new Stop { Lens = Lens.Power, Go = FrontierPlaces.GoWorld, Says = () => "Between states like answers like: a favour is returned, and so is a blow." },
            new Stop { Lens = Lens.Attention, Go = FrontierPlaces.GoWorld, Says = () => "Being seen is another way up. The more people watch someone, the higher their star." },
            new Stop
            {
                Lens = Lens.Future,
                Go = () =>
                {
                    FrontierPlaces.GoWorld();
                    FrontierState.Year = 2040;
                },
                Says = () => "Ahead lies a cloud, not a line. Every grain is a world that could come, and brighter ones are likelier."
            },
            new Stop { Lens = Lens.People, Go = FrontierPlaces.GoWorld, Says = () => "You stand on this land too. Find your place, then see which ways lead up from it." }
        };

        void America() => FrontierPlaces.GoLand(land.ZoneOf("USA"), 3f);

        /// <summary>Down to a grown-up with an income, in the middle of the most peopled land.</summary>
        void Someone()
        {
            if (!land.Find(land.ZoneOf("IND"), 0.35f, -1, Vector2.zero, out int tile, out Vector2 uv)) return;
            FrontierPerson.Cell(land, uv * land.Grow(tile), out int x, out int y);
            FrontierPerson who = FrontierPerson.At(land, tile, x, y);
            for (int i = 1; i < 64 && (who.Child || who.Income <= 0 || who.Age > 55); i++) who = FrontierPerson.At(land, tile, x + i % 8, y + i / 8);
            Pick pick = FrontierPointer.Of(who);
            FrontierState.Picked = pick;
            FrontierPlaces.Go(pick.World, 0.0022f, 5f, 24);
        }

        /// <summary>To the company worth the most.</summary>
        static void Company()
        {
            if (!FrontierSearchables.Lists.TryGetValue("company", out Func<IEnumerable<Pick>> all)) return;
            foreach (Pick pick in all())
            {
                FrontierPlaces.Meet(pick);
                return;
            }
        }

        /// <summary>The share of a land's adults who own more than the water's height.</summary>
        string Dry(string zone)
        {
            double share = 100 * Math.Pow(10, -land.RankOf(land.ZoneOf(zone), Water));
            return "≈" + share.ToString(share < 1 ? "0.0" : "0", CultureInfo.InvariantCulture) + "%";
        }
    }
}
