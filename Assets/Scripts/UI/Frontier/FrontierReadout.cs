using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    using Lens = Why.Frontier.Lens;

    /// <summary>How near the viewer has come.</summary>
    internal enum Reach
    {
        World,
        Land,
        City,
        Street,
        Person
    }

    /// <summary>
    /// What one is looking at, and where. Top left the way back to the clock, one sentence, the path from everyone alive down to
    /// here, and a few places to jump to; bottom left what one light stands for and the colours that matter under this lens.
    /// At the start the sentence teaches the three things there are to know, and then asks.
    /// </summary>
    internal sealed class FrontierReadout
    {
        const float Width = 440f, OpeningSize = 25f, SentenceSize = 22f, PathSize = 15f;

        /// <summary>The water rises once by itself when the frontier opens; the words wait that long before they follow it.</summary>
        const float DemoSeconds = 9f;

        /// <summary>The camera distances at which a nearer reach begins, and how far past one the old reach holds.</summary>
        static readonly float[] Ends = { 4.6f, 0.9f, 0.05f, 0.006f };

        const float Hold = 1.08f;

        /// <summary>A land is reached a little before it fills the picture, be it as wide as India.</summary>
        const float LandFrom = 1.12f;

        const string Soldiery = "The lights on the wall are soldiers.";

        /// <summary>
        /// So far down the shade behind the words reaches on a screen held upright; over the map further, for there the clock's strands
        /// run under the sentence. Elsewhere the deeper shade would dim what stands at the top, as the tree's ring.
        /// </summary>
        const float PortraitShade = 236, MapShade = 380;

        static readonly string[] Jumps = { "USA", "EU27", "CHN", "IND", "AFR" };

        /// <summary>A word in the colour it is about: the wealth that spikes.</summary>
        static readonly string Gold = FrontierLaw.In(FrontierLaw.Gilt, "Gold");

        /// <summary>One sentence for each lens (down) and reach (across), at most sixteen words.</summary>
        static readonly string[,] Sentences =
        {
            {
                "Each land is as large as its power and as high as what its people own.",
                "The more one owns, the brighter the light.\n" + Gold + " starts at $1 million.",
                "Everyone along one line owns the same.\nUphill, they own more.",
                "Keep going down.\nEvery light becomes one person.",
                "Every light is one person.\nClick one to meet them."
            },
            {
                "Every dollar runs toward a desire or away from a fear. A few cents stay.",
                "What stays lifts you. What you spend pays workers first, then owners.",
                "Two rivers leave every crowd. One leaps toward desires, one keeps low, away from fears.",
                "Two rivers leave every crowd. One leaps toward desires, one keeps low, away from fears.",
                "Two rivers leave every person. One opens toward desires, one ends at a wall."
            },
            {
                "Walls are as high as what each state spends per person. Moving lights are goods.",
                "Gates open wide where people vote.\n" + Soldiery,
                "Everyone here lives behind their state's wall, and pays for it.",
                "Everyone here lives behind their state's wall, and pays for it.",
                "Everyone here lives behind their state's wall, and pays for it."
            },
            {
                "Each star is one person.\nThe higher it hangs, the more people watch.",
                "Light rises from the crowd\nto the few it watches.",
                "Down here people watch.\nThe stars above are watched.",
                "Everyone here looks up to someone.\nThat is what makes a star.",
                "Everyone here looks up to someone.\nThat is what makes a star."
            },
            {
                "Solid land stays in 19 of 20 futures.\nLoose grain may come or go.",
                "The thicker the grain, the less is known.\nClick a bright knot: what if?",
                "No grain is a promise.\nEach is one possible world.",
                "Ahead of everyone\nlies a cloud, not a line.",
                "Ahead of everyone\nlies a cloud, not a line."
            }
        };

        /// <summary>The tutorial, all of it: the three things there are to know. What to do stands at the ring of the ruler, the key to the lights at the foot.</summary>
        static readonly string First = "Land is " + Clear("power") + ". Lights are " + Clear("people") + ".\nHeight is " + Clear("money") + ".";

        /// <summary>What stands there once the first words have been read: who is gold.</summary>
        static readonly string Colors = Gold + " owns most,\nor is watched by millions.";

        /// <summary>So long the first words stand alone.</summary>
        const float FirstSeconds = 6f;

        static readonly string Second = "Everyone still dry owns more than this.\n" + Now("Where do you stand?");
        static readonly string Third = "Pull the ring again:\n" + Now("where do you want to stand?");

        /// <summary>What there is to say among single people beside the table's lines.</summary>
        const string Nearer = "Every light is one person.\nCome closer to meet one.",
            Whose = "Every light is one person.\nClick one: where does their money go?",
            Imagined = "This person is imagined.\nTogether they add up to everyone alive.",
            Neighbours = "The people around you own\nabout as much as you do.",
            Nobody = "Nobody stands here.\nMove on.";

        /// <summary>While the viewer says what they own, once they want more, and with every dollar at its true height.</summary>
        static readonly string Asked = "Say what you own, less what you owe.\n" + Now("The sea will rise to your feet."),
            Feet = "The sea stands at your feet.\nEveryone still dry owns " + Now("more than you.");

        const string Beyond = "Everyone above the white shore already owns that much.",
            TrueHeight = "Now every dollar is as high as the next.\nOnly companies and their owners stand out.";

        static readonly Color Green = FrontierTiers.Color(Tier.Life), Red = FrontierTiers.Color(Tier.Matter), Blue = FrontierTiers.Color(Tier.Mind);

        /// <summary>One bar from grey to gold, under every lens that colours a light by what its height says; the figures stand under it.</summary>
        static (string word, Color color, FrontierMark mark) Ramp(string figures) => (figures, Color.white, FrontierMark.Ramp);

        static readonly (string word, Color color, FrontierMark mark)
            Owned = Ramp("$1,000  \u00b7  $100,000  \u00b7  $1 million"),
            Holds = Ramp("holds little  \u00b7  much  \u00b7  most"),
            States = ("states, soldiers", FrontierLaw.State, FrontierMark.Disc),
            Possible = ("could happen", FrontierUi.Plain, FrontierMark.Grain);

        /// <summary>
        /// What the colours mean under each lens. The lights go from grey to gold; red, green and blue are left to what is made of them and
        /// moves: the goods at sea, and what an opened company works on.
        /// </summary>
        static readonly (string word, Color color, FrontierMark mark)[][] Keys =
        {
            new[] { Owned },
            new[]
            {
                ("profit above 10%", FrontierLaw.Capital, FrontierMark.Disc), ("owns over $1 million", FrontierLaw.Capital, FrontierMark.Disc),
                ("all other money", FrontierLaw.Wealth(1.6f), FrontierMark.Disc)
            },
            new[]
            {
                Holds, States,
                ("goods: food", Green, FrontierMark.Disc), ("fuel, machines, arms", Red, FrontierMark.Disc), ("software", Blue, FrontierMark.Disc)
            },
            new[] { Ramp("4  \u00b7  40  \u00b7  150 million followers") },
            // what is solid the sentence says
            new[] { Owned, Possible, States }
        };

        /// <summary>
        /// The same where the Power lens has no walls or goods to show, among single people under the Future lens, and in an opened company,
        /// whose layers are what it works on, as its card says.
        /// </summary>
        static readonly (string word, Color color, FrontierMark mark)[]
            Unwalled = { Holds },
            NearFuture = { Owned, Possible },
            NearPeople = Keys[0],
            InCompany = { ("knowledge", Blue, FrontierMark.Disc), ("living things", Green, FrontierMark.Disc), ("matter", Red, FrontierMark.Disc), Keys[1][0] };

        /// <summary>The sea has to rest this long under the viewer's feet before the next question comes.</summary>
        const float FeetSeconds = 6f;

        /// <summary>How far down the sea's ruler begins, on a wide screen and on a phone's.</summary>
        const float RulerWide = 196f, RulerTall = 188f;

        readonly GraphRoot root;
        readonly RectTransform head, path, foot, places;
        readonly Image shade;
        // where every light is one person the words at the foot and at the head of the screen need more dark
        readonly Image footBand, headBand;
        float crowded;
        readonly FrontierWord back, sentence;
        ChainNet.Node backTo;
        readonly FrontierWord[] crumbs = new FrontierWord[4], jumps;
        readonly TextMeshProUGUI[] arrows = new TextMeshProUGUI[3];
        readonly TextMeshProUGUI crowd, light;
        const int MostKeys = 5;
        const float KeyRow = 22, BarRoom = 10;

        readonly Image[] keyMarks = new Image[MostKeys];
        readonly TextMeshProUGUI[] keyWords = new TextMeshProUGUI[MostKeys];

        /// <summary>How wide the legend may be, how wide the screen is between its margins, how far down it ends, and since when no year is written beside it.</summary>
        float footWidth = 330, across, footEnd, alone = 10;
        Vector2 footAt;
        float footTall, lifted;
        readonly UiFade pathFade, placesFade, footFade;

        /// <summary>On a tall screen the top of it, from edge to edge down to the last word: with a card open the farther lands lie there, and their names would stand among the ways to see.</summary>
        readonly RectTransform lintel;

        /// <summary>How near the viewer has come.</summary>
        public Reach Reach { get; private set; }

        string said, wanted;

        /// <summary>The way back to the clock: at the other end of its row stands what rules here, on an upright screen.</summary>
        public static RectTransform BackRow { get; private set; }

        /// <summary>On an upright screen: how far down from the top of it the sentence and the line under it reach (canvas units).</summary>
        public static float HeadFoot { get; private set; }

        static FrontierReadout only;

        /// <summary>The same with other words in the headline: whoever sets a view knows what it will say later.</summary>
        internal static float FootOf(string words) => only == null ? 0 : HeadFoot + Mathf.Max(only.block, HudKit.Measure(only.sentence.Text, words, only.width).y) - only.tall;

        /// <summary>The headline as it stands on the screen now.</summary>
        public static string Saying { get; private set; }
        Action ask, wantedAsk;
        float saying, opened, nextLook, seaMoved;
        bool peopled = true;
        bool portrait, over, seaDrawn, laid, carded, pathFits = true, placesFit = true;
        float width = Width, block, tall;

        // the land the camera looks at, and from how far off it is reached
        int facing = -2;
        float facingTall, landEnd = Ends[0];
        int facingVersion = -1;

        // what the path shows
        int zone = -2, city = -2, crowdKey = -1, lightLevel = -1;
        string who, headed, person, called;
        (string word, Color color, FrontierMark mark)[] keyed;

        // what is picked, and where one looked when it was
        Pick held;
        Vector3 heldFrom;

        public FrontierReadout(RectTransform parent, RectTransform shades, GraphRoot graphRoot)
        {
            root = graphRoot;
            only = this;
            footBand = FrontierUi.Band(shades, false);
            headBand = FrontierUi.Band(shades, true);
            shade = FrontierUi.CornerShade(shades);
            head = UiFactory.Rect(parent, "Where");
            back = new FrontierWord(head, "Back", "\u2039  Back to the clock", FrontierUi.Small, FrontierUi.Quiet, () =>
            {
                if (ChainLandLayer.From != null) ChainLandLayer.Return();
                else root.Back();
            });
            BackRow = back.Rect;

            sentence = new FrontierWord(head, "Sentence", "", SentenceSize, FrontierUi.Plain, null);
            sentence.Text.textWrappingMode = TextWrappingModes.Normal;
            sentence.Text.alignment = TextAlignmentOptions.TopLeft;
            sentence.Text.lineSpacing = 2;

            path = UiFactory.Rect(head, "Path");
            for (int i = 0; i < crumbs.Length; i++) crumbs[i] = new FrontierWord(path, "Crumb " + i, "", PathSize, FrontierUi.Quiet, null) { Shields = true };
            for (int i = 0; i < arrows.Length; i++)
                arrows[i] = FrontierUi.Bare(HudKit.Line(path, "Arrow " + i, "\u203A", PathSize, GraphStyle.TextDim, FontStyles.Normal, TextAlignmentOptions.Center));
            crowd = FrontierUi.Bare(HudKit.Line(path, "Crowd", "", PathSize, GraphStyle.TextDim, FontStyles.Normal, TextAlignmentOptions.Left));

            places = UiFactory.Rect(head, "Places");
            jumps = new FrontierWord[Jumps.Length + 1];
            jumps[0] = new FrontierWord(places, "World", "World", FrontierUi.Small, FrontierUi.Quiet, World);
            for (int i = 0; i < Jumps.Length; i++)
            {
                string id = Jumps[i];
                jumps[i + 1] = new FrontierWord(places, id, id, FrontierUi.Small, FrontierUi.Quiet, () => Land(FrontierRoot.Land.ZoneOf(id)));
            }

            foot = UiFactory.Rect(parent, "Light and colours");
            light = FrontierUi.Bare(HudKit.Line(foot, "Light", "", FrontierUi.Small + 1, FrontierUi.Plain));
            for (int i = 0; i < keyMarks.Length; i++)
            {
                keyMarks[i] = FrontierUi.Picture(foot, "Mark " + i, FrontierMark.Disc, Color.white, 11);
                keyWords[i] = FrontierUi.Bare(HudKit.Line(foot, "Word " + i, "", FrontierUi.Small, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left));
            }

            pathFade = new UiFade(path.gameObject, 1, 6, true);
            placesFade = new UiFade(places.gameObject, 1, 4, true);
            footFade = new UiFade(foot.gameObject, 1, 5, false);
            LabelSystem.KeepClear(head);
            LabelSystem.KeepClear(lintel = UiFactory.Rect(parent, "Lintel"));
            LabelSystem.KeepClear(foot);
            LabelSystem.KeepClear(light.rectTransform);
        }

        /// <summary>Hears the sea move, once the shared state is in place.</summary>
        public void Listen()
        {
            FrontierLand land = FrontierRoot.Land;
            for (int i = 0; i < Jumps.Length; i++) jumps[i + 1].Text.text = land.Zones[land.ZoneOf(Jumps[i])].name;
            FrontierState.SeaChanged += _ =>
            {
                seaDrawn |= PointerInput.Pressed || PointerInput.ReleasedThisFrame;
                seaMoved = Time.unscaledTime;
            };
        }

        public void Layout(Vector2 size, bool isPortrait, float safeTop, float safeBottom)
        {
            portrait = isPortrait;
            float m = portrait ? HudKit.PortraitMargin : HudKit.Margin;
            // on a phone the search box and the two buttons take the first row
            float top = portrait ? m + safeTop + 76 : m - 4; // and on a phone the ways to see take the second row
            width = portrait ? size.x - 2 * m : Width;
            HudKit.PlaceTopLeft(head, m, top, new Vector2(width, 10));
            shade.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, portrait ? new Vector2(size.x * 1.5f, PortraitShade) : new Vector2(900, 330));
            footBand.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(size.x, portrait ? safeBottom + 320 : 200));
            headBand.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(size.x, portrait ? safeTop + 230 : 140));
            float bottom = portrait ? safeBottom + 148 : size.x < 1640 ? 142 : HudKit.Margin;
            across = size.x - 2 * m;
            over = !portrait && bottom > HudKit.Margin;
            footEnd = size.y - bottom;
            footAt = new Vector2(m, bottom);
            footTall = size.y;
            lifted = 0;
            foot.Place(Vector2.zero, Vector2.zero, footAt, new Vector2(330, KeyRow));
            StandLight(light.text);
            // two lines of the larger size, however long the sentence: the path under it is there to be clicked and must not move with the lens
            sentence.Text.fontSize = portrait ? 20 : OpeningSize;
            block = HudKit.Measure(sentence.Text, "Ag\nAg").y;
            sentence.Text.fontSize = Size(said);
            laid = false;
            keyed = null;
        }

        /// <param name="title">What the open card is headed, or null.</param>
        public void Tick(float dt, string title)
        {
            if (FrontierHud.Shown) opened += dt;
            bool cardOpen = carded = title != null;
            if (title != headed)
            {
                headed = title;
                person = string.IsNullOrEmpty(title) ? null : char.ToLowerInvariant(title[0]) + title.Substring(1);
            }

            // under "What next" the row at the foot may stand on two lines: what lies over it moves up with it
            float lift = portrait && FrontierMode.Now == Mode.Next ? NextBar.RowExtra : 0;
            if (lift != lifted)
            {
                lifted = lift;
                footEnd = footTall - footAt.y - lift;
                foot.Place(Vector2.zero, Vector2.zero, footAt + new Vector2(0, lift), new Vector2(330, KeyRow));
                laid = false;
            }

            Come();
            Say(dt);
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 0.15f;
                Look();
                peopled = FrontierRoot.Peopled(root.Rig.Cam);
            }

            bool whole = portrait && FrontierMode.Now == Mode.Where;
            if (lintel.gameObject.activeSelf != whole) lintel.gameObject.SetActive(whole);
            Light();
            Key(dt);
            Crowded(dt);
            placesFade.Show(!FrontierWalk.Running && FrontierMode.Now == Mode.Where && !portrait && Reach <= Reach.Land && placesFit);
            placesFade.Tick(dt);
            pathFade.Show(!FrontierWalk.Running && pathFits);
            pathFade.Tick(dt);
            // on a phone a card, or the panel for placing, lies over them
            // (the next year has no keys: an empty block would still take a name's place on a phone)
            footFade.Show(!(portrait && (cardOpen || FrontierState.Placing || ChainScene.Now == Scene.Push || FrontierMode.Now == Mode.Next && NextState.Away)));
            footFade.Tick(dt);
            shade.enabled = !(FrontierMode.Now == Mode.Next && NextState.Away); // nothing lies under the words there, and the top lane runs through the corner
            // under a card or the panel for placing the map is drawn up into the upper half: the deep shade would lie on it
            float deep = FrontierMode.Now == Mode.Where && !cardOpen && !FrontierState.Placing ? MapShade : PortraitShade;
            // among the heads the sentence and the path lie on bright faces: the shade reaches a little past them
            if (FrontierMode.Now == Mode.Where && cardOpen && FrontierRoot.HeadsStand) deep = PortraitShade + 60;
            Vector2 cover = shade.rectTransform.sizeDelta;
            if (portrait && cover.y != deep) shade.rectTransform.sizeDelta = new Vector2(cover.x, deep);
            // from the land under a firm the way back leads to that firm
            if (backTo != ChainLandLayer.From)
            {
                backTo = ChainLandLayer.From;
                back.Text.text = "\u2039  " + (backTo != null ? ChainWords.Label(backTo) : "Back to the clock");
                laid = false;
            }

            back.Tick(dt);
            sentence.Tick(dt);
            foreach (FrontierWord c in crumbs) c.Tick(dt);
            foreach (FrontierWord j in jumps) j.Tick(dt);
        }

        /// <summary>The dark behind the words comes where every light is one person, as dots or as heads.</summary>
        void Crowded(float dt)
        {
            float to = FrontierMode.Now == Mode.Where && (FrontierRoot.HeadsStand || lightLevel == 0) ? 1 : 0;
            if (crowded == to) return;
            crowded = Mathf.MoveTowards(crowded, to, 3 * dt);
            foreach (Image band in new[] { footBand, headBand })
            {
                band.enabled = crowded > 0;
                Color c = band.color;
                c.a = 0.94f * crowded;
                band.color = c;
            }
        }

        // ------------------------------------------------------------------ the sentence

        void Come()
        {
            // a tall screen looks at the same land from further off
            float tall = portrait ? 0.45f : 1, d = FrontierRoot.Distance * tall;
            int tile = FrontierRoot.FocusTile, land = tile >= 0 ? FrontierRoot.Land.Tiles[tile].Zone : -1;
            if (land != facing || tall != facingTall || facingVersion != FrontierRoot.Version)
            {
                facingVersion = FrontierRoot.Version;
                facing = land;
                facingTall = tall;
                landEnd = land < 0 ? Ends[0] : Mathf.Max(Ends[0], LandFrom * tall * FrontierPlaces.Frame(land, out _));
            }

            int now = (int)Reach;
            while (now < Ends.Length && d < End(now) / Hold) now++;
            while (now > 0 && d > End(now - 1) * Hold) now--;
            Reach = (Reach)now;
        }

        float End(int reach) => reach == 0 ? landEnd : Ends[reach];

        /// <summary>The words this moment needs: first the three things to know, then the two questions, then what the lens shows here.</summary>
        string Words(out Action act)
        {
            act = null;
            if (FrontierWalk.Running) return FrontierWalk.Line;
            if (FrontierMode.Now != Mode.Where) return Mine?.Sentence?.Invoke() ?? "";
            // (laid flat the camera comes so low that it counts as being at a city: nothing is uphill there)
            if (FrontierState.TrueHeight && Reach <= Reach.City) return TrueHeight;
            bool placed = FrontierState.You != null, wants = placed && FrontierState.Goal > 0, seen = Reach <= Reach.City;
            if (FrontierState.Placing && !(wants && seen))
            {
                if (FrontierState.Sea <= 0.02f) return Asked;
                return placed && seen && Time.unscaledTime - seaMoved > FeetSeconds ? Third : Feet;
            }

            if (FrontierState.Lens == Lens.People)
            {
                if (placed)
                {
                    if (seen) return wants ? Beyond : Third;
                }
                else if (FrontierState.Sea > 0.02f && (seaDrawn || opened > DemoSeconds))
                {
                    act = () => FrontierState.Placing = true;
                    return Second;
                }
                else if (Reach == Reach.World)
                {
                    return PowerWords.Later ? PowerWords.Coming(-1) : First;
                }
            }

            // how large the lands are, or may be
            if (Reach <= Reach.Land && FrontierState.Lens <= Lens.Power && FrontierState.Lens != Lens.Money)
            {
                if (PowerWords.Later && zone >= 0) return PowerWords.Coming(zone);
                if (FrontierState.Lens == Lens.Power && (Reach == Reach.World || FrontierRoot.Measure != Measure.Power)) return PowerWords.Later ? PowerWords.Coming(-1) : PowerWords.Law;
            }

            Pick picked = FrontierState.Picked;
            bool someone = picked != null && picked.Kind == "person", oneself = picked != null && picked.Kind == "you";
            if (FrontierState.Lens == Lens.People && Reach >= Reach.Street)
            {
                if (someone) return Imagined;
                if (oneself) return Neighbours;
                if (Reach == Reach.Street && (lightLevel == 0 || lightLevel == -2)) return Nearer;
            }

            // the two rivers run from whoever is picked
            if (FrontierState.Lens == Lens.Money && Reach == Reach.Person && !someone && !oneself) return Whose;
            // how the gates stand is counted near today only: in other years they fade away, and what is said of them with them
            if (FrontierState.Lens == Lens.Power && Reach == Reach.Land && FrontierRoot.Known < 0.5f) return Soldiery;
            return Sentences[(int)FrontierState.Lens, (int)Reach];
        }

        /// <summary>
        /// What is said of lights only while there are some in the picture, and of heads once that is what the lights have become.
        /// </summary>
        string Seen(string words)
        {
            if (FrontierWalk.Running || FrontierMode.Now != Mode.Where) return words;
            // (the sea's own questions, and what a picked one is told of, stand also over water)
            if (!peopled && Reach >= Reach.City && FrontierState.Lens != Lens.Future && !FrontierState.Placing && FrontierState.Picked == null) return Nobody;
            return FrontierRoot.HeadsStand ? words.Replace("Every light is one person", "Each head is one person") : words;
        }

        /// <summary>What the mode one is in writes in place of the map's words; null on the map.</summary>
        static ModeWords Mine => FrontierMode.Words[(int)FrontierMode.Now];

        /// <summary>One of the three things to know.</summary>
        static string Clear(string word) => "<color=#" + UiFactory.Hex(FrontierUi.Bright) + ">" + word + "</color>";

        /// <summary>The part of a sentence that asks for a hand.</summary>
        static string Now(string words) => "<b><cspace=-0.04em><color=#FFFFFF>" + words + "</color></cspace></b>";

        void Say(float dt)
        {
            string now = Words(out Action act);
            if (now == First && opened > FirstSeconds) now = Colors;
            now = Seen(now);
            if (now != wanted)
            {
                wanted = now;
                wantedAsk = act;
            }

            if (said == wanted)
            {
                saying = Mathf.MoveTowards(saying, 1, dt * 2.5f);
            }
            else
            {
                saying = Mathf.MoveTowards(saying, 0, dt * 7);
                if (saying <= 0 || said == null)
                {
                    said = Saying = wanted;
                    ask = wantedAsk;
                    sentence.Text.text = said;
                    sentence.Text.fontSize = Size(said);
                    sentence.Act = ask;
                    laid = false;
                }
            }

            sentence.Rest.a = saying;
            if (!laid) Stack();
        }

        /// <summary>The lines that ask for a hand are the larger ones.</summary>
        float Size(string words) => portrait ? 20 : words != null && words.IndexOf('<') >= 0 ? OpeningSize : SentenceSize;

        /// <summary>One under the other, from the way back down to the places.</summary>
        void Stack()
        {
            laid = true;
            float y = 0;
            // on a phone the sea's ruler begins right below
            back.Place(0, y + (portrait ? 11 : 13));
            y += portrait ? 25 : 32;
            Vector2 s = FrontierUi.Balanced(sentence.Text, width);
            HudKit.PlaceTopLeft(sentence.Rect, 0, y, s);
            // on a wide screen nothing stands under the next year's one line but its grey words: they come close. So on a phone under the
            // answer of a page of "Six months", which is often one line and needs the room for its picture
            if (!(FrontierMode.Now == Mode.Next && NextState.Away && (!portrait || NextState.Picture == NextPicture.Months) && !FrontierWalk.Running)) s.y = Mathf.Max(s.y, block);
            tall = s.y;
            y += s.y + (portrait ? 12 : 18);
            // (the path, or how many people there are, stands on that line)
            HeadFoot = -head.anchoredPosition.y + y + 11;
            // the walk's buttons stand under its sentence, in the path's place
            FrontierWalk.RowAt = new Vector2(head.anchoredPosition.x, s.y + 14 - head.anchoredPosition.y - sentence.Rect.anchoredPosition.y);
            HudKit.PlaceTopLeft(path, 0, 0, new Vector2(width, y));
            // under a long sentence the ruler leaves less room: the places go first
            float end = (portrait ? RulerTall : RulerWide) + head.anchoredPosition.y;
            pathFits = y + 10 <= end;
            placesFit = y + 38 <= end;

            float x = 0;
            for (int i = 0; i < crumbs.Length; i++)
            {
                bool on = crumbs[i].Rect.gameObject.activeSelf;
                if (i > 0)
                {
                    arrows[i - 1].gameObject.SetActive(on);
                    if (on) HudKit.PlaceTopLeft(arrows[i - 1].rectTransform, x + 6, y - 11, new Vector2(12, 20));
                }

                if (on) x = crumbs[i].Place(i > 0 ? x + 24 : 0, y);
            }

            HudKit.PlaceTopLeft(crowd.rectTransform, x > 0 ? x + 18 : 0, y - 11, new Vector2(300, 22));
            y += 28;
            HudKit.PlaceTopLeft(places, 0, y - 13, new Vector2(width, 26));
            float px = 0;
            foreach (FrontierWord j in jumps) px = j.Place(px, 13) + 18;
            y += 14;
            // no name of the picture goes under these words; where no path is shown they end with the sentence,
            // and an unseen line that only holds the path away from another part's words is none of them
            int unseen = said == null ? -1 : said.IndexOf("<alpha=#00>", System.StringComparison.Ordinal), line = unseen < 0 ? -1 : said.LastIndexOf('\n', unseen);
            float seen = unseen < 0 ? s.y : line > 0 ? HudKit.Measure(sentence.Text, said.Substring(0, line), s.x).y : 0;
            bool row = pathFits && (crumbs[0].Rect.gameObject.activeSelf || crowd.text.Length > 0);
            head.sizeDelta = new Vector2(Mathf.Max(width, x + 60), !portrait ? y : row ? y - 28 : 25 + seen);
            HudKit.PlaceTopLeft(lintel, 0, 0, new Vector2(across + 2 * head.anchoredPosition.x, head.sizeDelta.y - head.anchoredPosition.y));
        }

        // ------------------------------------------------------------------ the path

        void Look()
        {
            FrontierLand land = FrontierRoot.Land;
            Vector3 at = FrontierRoot.Focus;
            float d = FrontierRoot.Distance;
            Pick picked = FrontierState.Picked;
            if (FrontierMode.Now != Mode.Where)
            {
                Path(picked);
                return;
            }

            int z = Reach >= Reach.Land && FrontierRoot.FocusTile >= 0 ? land.Tiles[FrontierRoot.FocusTile].Zone : -1;
            int c = z >= 0 && Reach >= Reach.City ? FrontierPlaces.CityNear(new Vector2(at.x, at.z), z, 0.10f + 0.35f * d) : -1;
            // the land the camera looks at, whatever the path says below
            int looked = z;
            // on a phone the middle of the screen lies under the card: the path says the land the card does
            if (portrait && carded && z >= 0 && picked != null && picked.Kind == "zone")
            {
                z = picked.Zone;
                c = -1;
            }

            // laid flat, no land and no city stands out under one
            if (FrontierState.TrueHeight && Reach <= Reach.City) z = c = -1;
            string w = null;
            // what is picked ends the path while it is in sight
            if (z >= 0 && picked != null && (picked.World - FrontierRoot.ToWorld(at)).magnitude < 1.2f * d)
            {
                if (ReferenceEquals(picked, FrontierPlaces.Called)) w = FrontierPlaces.CalledName;
                else if (picked.Kind != "zone" && picked.Kind != "city") w = picked.Name;
                // in another year someone else stands there: the path says who the card does
                if (picked.Kind == "person" && person != null) w = person;
                if (w != null && FrontierPlaces.Aloft(picked))
                {
                    // it hangs over the sea as often as over its land, and a strait has none
                    z = picked.Zone;
                    c = -1;
                }
            }

            if (z != zone || c != city || w != who || z >= 0 && land.Zones[z].name != called)
            {
                zone = z;
                city = c;
                who = w;
                called = z >= 0 ? land.Zones[z].name : null;
                Crumb(0, z < 0 && w == null ? null : "Now", World, false);
                Crumb(1, z >= 0 ? land.Zones[z].name : null, () => Land(zone), c < 0 && w == null);
                Crumb(2, c >= 0 ? land.Cities[c].name : null, () => City(city), w == null);
                Crumb(3, w, null, true);
                if (c < 0 && w != null)
                {
                    // no city near: the name follows the land
                    Crumb(2, w, null, true);
                    Crumb(3, null, null, true);
                }

                // the path says where one is; the places step back once one has gone to one
                for (int i = 0; i < jumps.Length; i++) jumps[i].Rest = z >= 0 || w != null ? GraphStyle.TextDim : i == 0 ? FrontierUi.Bright : FrontierUi.Quiet;
                laid = false;
                crowdKey = -1;
            }

            if (!ReferenceEquals(picked, held))
            {
                held = picked;
                heldFrom = at;
            }

            // once one has gone on to the cities of another land, what was picked before is let go
            if (picked != null && picked.Kind != "you" && looked >= 0 && looked != picked.Zone && Reach >= Reach.City && !root.Rig.Flying)
            {
                // over the ground: a company or a star hangs high above it
                Vector3 off = FrontierRoot.ToFrontier(picked.World) - at, gone = at - heldFrom;
                if (new Vector2(off.x, off.z).magnitude > 4 * d && new Vector2(gone.x, gone.z).magnitude > d) FrontierState.Picked = null;
            }

            // how many people stand here, in the year shown; a land's own card says it already
            bool told = carded && picked != null && picked.Kind == "zone" && picked.Zone == z && FrontierState.Lens == Lens.People;
            bool counted = c < 0 && w == null && !told;
            // the year asked for, as the large figure says it: the land is a moment behind while it runs
            int key = counted ? FrontierState.YearOf(FrontierState.Year) : 0;
            if (key == crowdKey) return;
            crowdKey = key;
            laid &= counted == crowd.text.Length > 0; // the words end lower with it
            crowd.text = counted ? Crowd(land, z, FrontierState.Year) : "";
        }

        /// <summary>Off the map the path is short: all of it, and the picked thing.</summary>
        void Path(Pick picked)
        {
            string w = picked?.Name;
            // whoever stands in the river of money stands in the one of a crown
            ChainNet.Node under = picked != null && picked.Kind == PersonState.Kind ? PersonRoot.Crown() : null;
            if (zone == Off && w == who && under == riverOf) return;
            zone = Off;
            riverOf = under;
            city = -1;
            who = w;
            held = picked;
            Pick crown = under != null ? PersonRoot.CrownPick : null;
            Crumb(0, w == null ? null : "All", World, false);
            // a person looked up from a past year of the Tree is one of today, and the path says so
            string named = w != null && picked.Kind == PersonState.Kind && !float.IsNaN(FrontierSearch.CameFrom) ? w + ", today" : w;
            Crumb(1, crown != null ? crown.Name : named, () =>
            {
                // to the trade as it is today, not back to the year they were looked up from
                FrontierSearch.Stay();
                FrontierState.Picked = crown;
            }, crown == null);
            Crumb(2, crown != null ? named : null, null, true);
            Crumb(3, null, null, true);
            crowd.text = "";
            crowdKey = -1;
            laid = false;
        }

        /// <summary>In the place of a land's number while the present is not seen as a map.</summary>
        const int Off = -3;

        /// <summary>The crown in whose river the picked person stands, as the path says it.</summary>
        ChainNet.Node riverOf;

        // the ways a word leads
        public static void World()
        {
            Leave(null);
            if (FrontierMode.Now != Mode.Where)
            {
                FrontierState.Picked = null;
                FrontierMode.Open();
                return;
            }

            FrontierPlaces.GoWorld();
        }

        static void Land(int zone)
        {
            Leave(FrontierRoot.Land.Zones[zone].name);
            FrontierPlaces.GoLand(zone);
        }

        static void City(int city)
        {
            Leave(FrontierRoot.Land.Cities[city].name);
            FrontierPlaces.GoCity(city);
        }

        /// <summary>One goes elsewhere: the card of what was picked goes, unless it is of the place itself or the viewer's own.</summary>
        static void Leave(string to)
        {
            Pick picked = FrontierState.Picked;
            if (picked != null && picked.Kind != "you" && picked.Name != to) FrontierState.Picked = null;
        }

        void Crumb(int i, string text, Action act, bool last)
        {
            FrontierWord c = crumbs[i];
            c.Show(text != null);
            if (text == null) return;
            c.Text.text = text;
            c.Act = last ? null : act;
            c.Rest = last ? FrontierUi.Bright : FrontierUi.Quiet;
        }

        /// <summary>How many people a land is, or with no land everyone, in a year; counted up to 2025, a projection from there.</summary>
        public static string Crowd(FrontierLand land, int zone, float year)
        {
            double n = 0;
            if (zone >= 0) n = land.Population(zone, year);
            else
                for (int i = 0; i < land.Zones.Count; i++) n += land.Population(i, year);
            n *= 1000;
            string count = n >= 1e9 ? (n / 1e9).ToString("0.0", CultureInfo.InvariantCulture) + " billion" : (n / 1e6).ToString("0", CultureInfo.InvariantCulture) + " million";
            bool now = Mathf.Abs(year - FrontierState.Today) < 0.6f;
            return (year > FrontierLand.BaseYear + 0.5f ? "\u2248" : "") + count + " people" +
                   (zone >= 0 ? "" : now ? " alive now" : " in " + FrontierState.YearOf(year).ToString(CultureInfo.InvariantCulture));
        }

        // ------------------------------------------------------------------ one light, and the colours

        const int Soldiers = 1000; // no level of people

        /// <summary>
        /// The lands lie as they do by power or by arms, and are near enough: only then do walls, soldiers and goods stand between them.
        /// What has not happened yet has none, nor has the flat land of true height (FrontierPowerLayer): then the key says nothing of them.
        /// </summary>
        static bool Walled => (FrontierRoot.Measure == Measure.Power || FrontierRoot.Measure == Measure.Fight) && FrontierRoot.Between > 0.5f &&
                              FrontierRoot.Firm * (1 - FrontierRoot.True) > 0.5f;

        void Light()
        {
            if (FrontierMode.Now != Mode.Where)
            {
                string says = Mine?.Light?.Invoke() ?? "";
                if (light.text != says) StandLight(says);
                lightLevel = -1;
                return;
            }

            if (FrontierState.Lens == Lens.Power && Reach < Reach.City && Walled)
            {
                // seen from afar the lights on the walls and off the coasts are what one looks at here
                if (lightLevel == Soldiers) return;
                lightLevel = Soldiers;
                StandLight("One grey light is $1 billion a year for soldiers");
                return;
            }

            double n = FrontierRoot.PeoplePerLight;
            int level = Mathf.RoundToInt((float)Math.Log(Math.Max(1, n), 4));
            if (level == 0 && FrontierRoot.HeadsStand) level = -2;
            if (level == lightLevel) return;
            lightLevel = level;
            StandLight(level == -2 ? "One head is one person" : "One light is " + (level == 0 ? "one person" : "about " + Rounded(n) + " people"));
        }

        /// <summary>The words over the colours. A second line grows upward: the colours under it stay where they are.</summary>
        void StandLight(string says)
        {
            light.text = says;
            bool two = says != null && says.IndexOf('\n') >= 0;
            // as wide as its letters: names and years of the picture keep out from under them, and only from there
            HudKit.PlaceTopLeft(light.rectTransform, 0, two ? -19 : 0, new Vector2(string.IsNullOrEmpty(says) ? 0 : HudKit.Measure(light, says).x, two ? 39 : 20));
        }

        /// <summary>Two figures are enough for a power of four: 65,000, 260,000, 1 million.</summary>
        static string Rounded(double n)
        {
            if (n >= 1e6) return (n / 1e6).ToString("0", CultureInfo.InvariantCulture) + " million";
            double p = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(n)) - 1));
            return (Math.Floor(n / p) * p).ToString("N0", CultureInfo.InvariantCulture);
        }

        (string word, Color color, bool loose)[] own;
        (string word, Color color, FrontierMark mark)[] ownKeys = Array.Empty<(string, Color, FrontierMark)>();

        /// <summary>The colours that matter in the mode one is in, as it names them.</summary>
        (string word, Color color, FrontierMark mark)[] Own()
        {
            (string word, Color color, bool loose)[] now = Mine?.Key?.Invoke();
            if (now == own) return ownKeys;
            own = now;
            ownKeys = new (string, Color, FrontierMark)[Mathf.Min(keyMarks.Length, now?.Length ?? 0)];
            for (int i = 0; i < ownKeys.Length; i++) ownKeys[i] = (now[i].word, now[i].color, now[i].loose ? FrontierMark.Grain : FrontierMark.Disc);
            return ownKeys;
        }

        /// <summary>
        /// The room for the legend: on a phone from edge to edge, less while the year is written on its right; on a narrow screen, where
        /// it stands over the questions, one long row.
        /// </summary>
        float Room(float dt)
        {
            alone = Mathf.Abs(FrontierState.Year - FrontierState.Today) < 0.6f ? alone + dt : 0;
            if (FrontierMode.Now != Mode.Where) return portrait ? across - 104 : 400;
            return portrait ? alone > 1.2f ? across : across - 104 : over ? Mathf.Min(across, 900) : 400;
        }

        void Key(float dt)
        {
            Lens lens = FrontierState.Lens;
            (string word, Color color, FrontierMark mark)[] keys = FrontierMode.Now != Mode.Where ? Own() :
                FrontierCompaniesLayer.Within ? InCompany : lens == Lens.Power && !Walled ? Unwalled : lens == Lens.People && (Reach >= Reach.City || FrontierSky.Today < 0.5f) || lens == Lens.Money && Reach == Reach.Person && FrontierState.Picked == null ? NearPeople
                : lens == Lens.Future && Reach >= Reach.City ? NearFuture : Keys[(int)lens];
            float room = Room(dt);
            if (keyed == keys && room == footWidth) return;
            keyed = keys;
            footWidth = room;
            float x = 0, y = 23, wide = 330;
            for (int i = 0; i < keyMarks.Length; i++)
            {
                bool on = i < keys.Length;
                keyMarks[i].gameObject.SetActive(on);
                keyWords[i].gameObject.SetActive(on);
                if (!on) continue;
                keyWords[i].text = keys[i].word;
                float w = HudKit.Measure(keyWords[i], keys[i].word).x;
                bool bar = keys[i].mark == FrontierMark.Ramp;
                float lead = bar ? 0 : 18;
                // what does not fit goes on in the next row; the foot grows up from where it stands
                if (x > 0 && x + lead + w > footWidth)
                {
                    x = 0;
                    y += KeyRow;
                }

                keyMarks[i].sprite = FrontierUi.Mark(keys[i].mark);
                keyMarks[i].color = keys[i].color;
                float side = keys[i].mark == FrontierMark.Grain ? 15 : 11;
                // the bar lies as wide as its figures, over them, and has its row to itself
                if (bar) y += BarRoom;
                HudKit.PlaceTopLeft(keyMarks[i].rectTransform, x, bar ? y - BarRoom + 3 : y + 10 - side * 0.5f, bar ? new Vector2(w, 6) : new Vector2(side, side));
                HudKit.PlaceTopLeft(keyWords[i].rectTransform, x + lead, y, new Vector2(w, 20));
                x = bar ? footWidth : x + lead + w + 18;
                wide = Mathf.Max(wide, bar ? w : x - 18);
            }

            foot.sizeDelta = new Vector2(wide, y + KeyRow - 1);
            FrontierRuler.Floor = footEnd - foot.sizeDelta.y;
        }
    }

    /// <summary>Flights to lands and cities that show them whole.</summary>
    internal static class FrontierPlaces
    {
        /// <summary>The share of the picture a land may fill, across and down.</summary>
        const float AcrossShare = 0.58f, DownShare = 0.52f, LandPitch = 42f;

        /// <summary>It hangs in the air or lies between the lands: a company, an owner, someone famous, a strait.</summary>
        public static bool Aloft(Pick pick) => pick.Kind != "zone" && pick.Kind != "city" && pick.Kind != "person" && pick.Kind != "you";

        /// <summary>A place that was looked up by a name of its own inside a land, a country of the European Union for one: the pick, and that name.</summary>
        public static Pick Called { get; private set; }

        public static string CalledName { get; private set; }

        public static Pick Call(Pick pick, string name)
        {
            Called = pick;
            CalledName = name;
            return pick;
        }

        static bool flown;

        /// <summary>How often the interface has sent the camera somewhere: after each time the card looks anew whether it covers its thing.</summary>
        public static int Flights { get; private set; }

        /// <summary>
        /// The viewer has the camera: whoever else steers it (the panel for placing keeps their figure in sight) lets go, as when
        /// they drag. A turn by nothing is the one way to tell the rig so.
        /// </summary>
        public static void Take()
        {
            GraphRoot.Instance.Rig.XrTurn(0);
            flown = true;
            Flights++;
        }

        public static void Go(Vector3 world, float distance, float seconds = 1.8f, float pitch = float.NaN, float yaw = float.NaN)
        {
            Take();
            FrontierState.FlyTo(world, distance, seconds, pitch, yaw);
        }

        /// <summary>Picks a thing and goes there; what hangs in the air is seen from a little way off.</summary>
        public static void Meet(Pick pick)
        {
            FrontierState.Picked = pick;
            if (pick.Kind == PersonState.Kind) return; // whoever stands in the river has a stage of their own, and it takes the camera
            if (FrontierMode.Now != Mode.Where)
            {
                if (FrontierMode.Words[(int)FrontierMode.Now]?.Find?.Invoke(pick) is (Vector3 at, float distance))
                {
                    Go(at, distance);
                    return;
                }

                // a trade stands in the tree alone, and the tree flies by itself to what is picked there
                if (pick.Stand != null && (pick.Data is ChainNet.Node || pick.Data is ChainNet.Holder))
                {
                    FrontierMode.Now = Mode.Why;
                    FrontierState.Picked = pick;
                    return;
                }

                FrontierMode.Now = Mode.Where; // it has a place only on the map
            }

            // a strait lies between mountains: one looks down on it
            Go(pick.World, float.IsNaN(pick.Steps) ? 0.32f : 0.9f, 1.8f, pick.Kind == "strait" ? 84 : 26);
        }

        /// <summary>
        /// Where to look so that a thing stands at a height of the screen (its slope from the middle): the camera steps back or on
        /// over the ground, however steep that is, and keeps its angle.
        /// </summary>
        public static Vector3 Lift(CameraRig rig, CameraPose pose, Vector3 thing, float height)
        {
            Quaternion level = Quaternion.Inverse(Quaternion.Euler(pose.Pitch, pose.Yaw, 0));
            Vector3 ahead = Quaternion.Euler(0, pose.Yaw, 0) * Vector3.forward, target = pose.Target;
            // close up the rig sets its target on the ground, from afar it leaves it hanging
            float landed = Mathf.InverseLerp(3f, 0.6f, pose.Distance), back = -1.5f, on = 1.5f;
            for (int i = 0; i < 16; i++)
            {
                float step = 0.5f * (back + on);
                target = pose.Target + ahead * (step * pose.Distance);
                float ground = rig.Floor != null ? rig.Floor(target) : float.NaN;
                if (!float.IsNaN(ground)) target.y = Mathf.Lerp(pose.Target.y, ground, landed);
                Vector3 seen = level * (thing - target) + Vector3.forward * pose.Distance;
                // the further back, the higher it stands
                if (seen.z > 0 && seen.y > height * seen.z) back = step;
                else on = step;
            }

            return target;
        }

        /// <summary>Back to all the lands.</summary>
        public static void GoWorld()
        {
            Take();
            GraphRoot.Instance.Focus("frontier");
        }

        /// <summary>The camera is sent to another way of seeing: that flight is not one of these, and nobody is told where it ends.</summary>
        internal static void Drop() => flown = false;

        /// <summary>Told once more where a flight ends, whoever steers on does so from there.</summary>
        public static void Arrive()
        {
            CameraRig rig = GraphRoot.Instance.Rig;
            if (!flown || rig.Flying) return;
            flown = false;
            rig.XrTurn(0);
        }

        public static void GoLand(int zone, float seconds = 1.8f)
        {
            if (zone < 0) return;
            float d = Frame(zone, out Vector2 c);
            Go(FrontierRoot.ToWorld(new Vector3(c.x, 0.08f, c.y)), d, seconds, LandPitch, FrontierView.Yaw);
        }

        /// <summary>From how far off a land fills its share of the picture, and the middle it is looked at from there.</summary>
        public static float Frame(int zone, out Vector2 middle)
        {
            FrontierLand land = FrontierRoot.Land;
            int tile = Bounds(land, zone, out Vector2 min, out Vector2 max);
            FrontierRoot.Arrival(tile, 2, out float grown);
            Vector2 mid = (min + max) * 0.5f * land.Grow(tile), size = (max - min) * grown;
            float tall = 2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad), wide = tall * ScreenLayout.Aspect;
            middle = land.Centre(tile) + mid;
            // across and into the picture as the map is looked at: on a tall screen from the south-west
            float yaw = FrontierView.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(yaw), s = Mathf.Sin(yaw);
            size = new Vector2(c * size.x + s * size.y, s * size.x + c * size.y);
            return Mathf.Max(size.x / ((ScreenLayout.IsPortrait ? 0.9f : AcrossShare) * wide), size.y * Mathf.Sin(LandPitch * Mathf.Deg2Rad) / (DownShare * tall), 0.9f);
        }

        public static void GoCity(int city, float seconds = 1.8f)
        {
            if (city < 0) return;
            FrontierLand.City c = FrontierRoot.Land.Cities[city];
            Vector2 top = FrontierNamesLayer.Summit(c); // where its name stands, not the hollow beside it
            Go(FrontierRoot.WorldGround(c.tile, top.x, top.y), 0.32f, seconds, 32);
        }

        /// <summary>The nearest city of a land to a place, or -1 when none lies within reach.</summary>
        public static int CityNear(Vector2 at, int zone, float within)
        {
            FrontierLand land = FrontierRoot.Land;
            int best = -1;
            float near = within * within;
            for (int i = 0; i < land.Cities.Count; i++)
            {
                FrontierLand.City c = land.Cities[i];
                if (land.Tiles[c.tile].Zone != zone) continue;
                Vector2 top = FrontierNamesLayer.Summit(c);
                float off = (land.Centre(c.tile) + land.Scaled(c.tile, top.x, top.y) - at).sqrMagnitude;
                if (off >= near) continue;
                near = off;
                best = i;
            }

            return best;
        }

        /// <summary>The dry part of a land's largest tile (u, v at the 2025 size); returns the tile.</summary>
        public static int Bounds(FrontierLand land, int zone, out Vector2 min, out Vector2 max)
        {
            const int step = 8;
            int best = land.Zones[zone].Tiles[0];
            foreach (int t in land.Zones[zone].Tiles)
                if (land.Tiles[t].half > land.Tiles[best].half) best = t;
            if (bounded[best] != default)
            {
                min = new Vector2(bounded[best].x, bounded[best].y);
                max = new Vector2(bounded[best].z, bounded[best].w);
                return best;
            }

            float half = land.Tiles[best].half, cell = 2 * half / land.Size;
            int o = best * land.Size * land.Size;
            min = new Vector2(half, half);
            max = -min;
            for (int j = step / 2; j < land.Size; j += step)
            {
                for (int i = step / 2; i < land.Size; i += step)
                {
                    if (land.Field[o + j * land.Size + i].y <= 0) continue;
                    Vector2 p = new Vector2((i + 0.5f) * cell - half, (j + 0.5f) * cell - half);
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
            }

            bounded[best] = new Vector4(min.x, min.y, max.x, max.y);
            return best;
        }

        static readonly Vector4[] bounded = new Vector4[32];

        /// <summary>
        /// The dry place of a land nearest a longitude and latitude (u, v at the 2025 size): the lands are cut from equal-area maps round
        /// their tile's centre (Tools/frontier/land.py).
        /// </summary>
        public static bool At(int zone, float lon, float lat, out int tile, out Vector2 uv)
        {
            FrontierLand land = FrontierRoot.Land;
            tile = -1;
            uv = default;
            float best = float.PositiveInfinity;
            foreach (int k in land.Zones[zone].Tiles)
            {
                FrontierLand.Tile q = land.Tiles[k];
                Vector2 at = land.Place(k, lon, lat);
                float cell = 2 * q.half / land.Size;
                int o = k * land.Size * land.Size;
                for (int j = 2; j < land.Size; j += 4)
                {
                    for (int i = 2; i < land.Size; i += 4)
                    {
                        if (land.Field[o + j * land.Size + i].y < 0.008f) continue;
                        Vector2 dry = new Vector2((i + 0.5f) * cell - q.half, (j + 0.5f) * cell - q.half);
                        float off = (dry - at).sqrMagnitude;
                        if (off >= best) continue;
                        best = off;
                        tile = k;
                        uv = dry;
                    }
                }
            }

            return tile >= 0;
        }

        /// <summary>A land as something to pick: its most weighty city's place stands for it.</summary>
        public static Pick Land(int zone)
        {
            FrontierLand land = FrontierRoot.Land;
            FrontierLand.ZoneFacts z = land.Zones[zone];
            int tile = Bounds(land, zone, out Vector2 min, out Vector2 max);
            Vector2 at = (min + max) * 0.5f;
            Pick pick = new Pick { Kind = "zone", Name = z.name, Zone = zone, Tile = tile, U = at.x, V = at.y, Data = z };
            float most = 0;
            foreach (FrontierLand.City c in land.Cities)
            {
                if (c.tile != tile || c.weight <= most) continue;
                most = c.weight;
                pick.U = c.u;
                pick.V = c.v;
            }

            return pick;
        }

        public static Pick City(int city)
        {
            FrontierLand land = FrontierRoot.Land;
            FrontierLand.City c = land.Cities[city];
            Vector2 top = FrontierNamesLayer.Summit(c);
            return new Pick { Kind = "city", Name = c.name, Zone = land.Tiles[c.tile].Zone, Tile = c.tile, U = top.x, V = top.y, Data = c };
        }
    }
}
