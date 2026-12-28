using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The words round a law at play. At rest one word at the foot, "Laws of survival" (key L). While a law plays: its sentence at the
    /// top left, the number that proves it, how well it holds; words at what happens on the stage; the five things in which it is at
    /// work today by name, each with why; nine marks at the foot to go from law to law (arrows, a swipe, on a phone a slider); behind
    /// "What was counted?" where the number comes from and what speaks against it. A click into the dark or Escape leads back to the
    /// calm tree; a click on a word never does.
    /// </summary>
    public sealed class ChainLawPanel : GraphModule
    {
        /// <summary>Under the frontier's own interface.</summary>
        const int SortingOrder = 41;

        /// <summary>How many laws the row at the foot has a mark for.</summary>
        const int Most = 9;

        /// <summary>How wide the words at the top left run, and the page behind "What was counted?".</summary>
        const float Wide = 430, PageWide = 400;

        const float ProofSize = 17, MarkStep = 26, TallStep = 18;

        /// <summary>How close to a word one is still at the word; and how far in the words of the button begin, after its ring.</summary>
        const float Close_ = 24, InfoIn = 38;

        static readonly int WordsId = Shader.PropertyToID("_ClWords");

        /// <summary>The mark at the word that opens the laws, and that of the one that plays: young leaves, before they have a colour.</summary>
        internal static readonly Color Young = new Color(0.80f, 0.94f, 0.52f);

        /// <summary>The mark of a law that has played already.</summary>
        static readonly Color Seen_ = Color.Lerp(FrontierUi.Quiet, Young, 0.6f);

        public override int Order => 79;

        /// <summary>One of the things in which a law is at work today.</summary>
        sealed class Seen
        {
            public FrontierWord Word;
            public ChainNet.Node Node;
            public string Why;
            public Vector2 At;

            /// <summary>Its thing lies beyond the edge of the screen.</summary>
            public bool Out;

            /// <summary>Which of the places round its thing its name has.</summary>
            public int Spot;
        }

        /// <summary>A word on the stage.</summary>
        sealed class Said
        {
            public TextMeshProUGUI Text;
            public Vector2 Size;
            public float Alpha;
            public bool Large, Quiet;

            /// <summary>Which of the places beside its own it has now, and how far it has gone there.</summary>
            public int Step;

            public Vector2 Off;
        }

        GraphRoot root;
        LawFacts facts;
        RectTransform canvas, head, row, tree, stage, door, told;
        UiFade headFade, rowFade, treeFade, stageFade, doorFade, pageFade, toldFade;
        TextMeshProUGUI proof, holds, today, why, infoLetter, pageText, sizer, toldText;
        FrontierWord enter, before, after, back, info, close, over;
        Image enterMark, infoRing, slide;
        readonly Image[] marks = new Image[Most];
        readonly FrontierWord[] markWords = new FrontierWord[Most];
        readonly Action[] opens = new Action[Most];
        int many;
        Seen[] seen;
        Said[] said;
        RectTransform page;
        string[] sentences;
        string shownWhy;
        ModeWords words;
        string[] questions;
        /// <summary>The word at the foot; and with a thing picked in which a law is at work, that law.</summary>
        const string All = "Laws of survival";

        /// <summary>The law the word at the foot opens, and the thing for which it was looked up.</summary>
        int leads;

        ChainNet.Node leadsFrom;
        bool loaded, was, open, pressedHere, besideCard, shielding, shut, stale = true;
        int chosen = -1, touched = -1, hoveredMark = -1, slid = -1, laidFor = -2, laidVersion = -1, laidRound = -1;
        Vector2 pressed, laidRow;
        float pressedAt, sinceLaw;

        /// <summary>Which laws one has seen play.</summary>
        readonly bool[] known = new bool[Most];

        /// <summary>Where the words stand, in canvas units from the lower left corner: at the top left, at the foot, beside the tree, and the key at the lower left.</summary>
        Rect headBox, rowBox, treeBox, keyBox;

        static bool Playing => ChainLaws.Now >= 0 && ChainScene.Now == Scene.Law && FrontierMode.Now == Mode.Why;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = (RectTransform)UiFactory.CreateCanvas("The laws", SortingOrder, transform).transform;

            stage = FrontierUi.Sheet(canvas, "On the stage");
            said = new Said[LawPlay.MostWords];
            for (int i = 0; i < said.Length; i++)
            {
                said[i] = new Said { Text = FrontierUi.Bare(HudKit.Line(stage, "Word " + i, "", 15, FrontierUi.Plain, FontStyles.Normal, TextAlignmentOptions.Center)) };
                said[i].Text.gameObject.SetActive(false);
            }

            tree = UiFactory.Rect(canvas, "At work today").Fill();
            today = FrontierUi.Bare(HudKit.Line(tree, "Today", "At work today", FrontierUi.Small, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Center));
            why = FrontierUi.Bare(HudKit.Line(tree, "Why", "", 15, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Top));
            why.textWrappingMode = TextWrappingModes.Normal;
            why.lineSpacing = 4;
            seen = new Seen[5];
            for (int i = 0; i < seen.Length; i++)
            {
                int k = i;
                seen[i] = new Seen { Word = new FrontierWord(tree, "Thing " + i, "", 15, FrontierUi.Plain, () => Touch(k)) { Reach = 6 } };
            }

            head = UiFactory.Rect(canvas, "Proof");
            proof = FrontierUi.Bare(HudKit.Line(head, "Number", "", ProofSize, FrontierUi.Plain));
            holds = FrontierUi.Bare(HudKit.Line(head, "Holds", "", 15, FrontierUi.Quiet));
            foreach (TextMeshProUGUI t in new[] { proof, holds })
            {
                t.textWrappingMode = TextWrappingModes.Normal;
                t.lineSpacing = 4;
            }

            // ring and words are one button
            info = new FrontierWord(head, "What was counted", "What was counted?", FrontierUi.Small, FrontierUi.Quiet, () => open = !open);
            info.Text.rectTransform.Fill(InfoIn);
            info.Text.alignment = TextAlignmentOptions.Left;
            infoRing = FrontierUi.Picture(info.Rect, "Ring", FrontierMark.Ring, FrontierUi.Quiet, 24);
            infoLetter = FrontierUi.Bare(HudKit.Line(info.Rect, "Letter", "i", 15, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Center));

            row = UiFactory.Rect(canvas, "Nine");
            // on a phone the marks are too small for a finger each: there a finger glides over all of them
            slide = UiFactory.Rect(row, "Slide").gameObject.AddComponent<Image>();
            slide.color = Color.clear;
            slide.canvasRenderer.cullTransparentMesh = true;
            over = new FrontierWord(row, "Sentence", "", 15, FrontierUi.Bright, null);
            before = new FrontierWord(row, "Before", "\u2039", 32, FrontierUi.Plain, () => ChainLaws.Go(-1));
            after = new FrontierWord(row, "After", "\u203A", 32, FrontierUi.Plain, () => ChainLaws.Go(1));
            back = new FrontierWord(row, "Back", "Back to the tree", FrontierUi.Small + 1, FrontierUi.Quiet, ChainLaws.Close) { Reach = 8 };

            // built while active, so every text can be measured
            for (int i = 0; i < Most; i++)
            {
                int k = i;
                opens[i] = () => ChainLaws.Open(k);
                markWords[i] = new FrontierWord(row, "Law " + (i + 1), " ", 18, Color.clear, opens[i]);
                marks[i] = FrontierUi.Picture(row, "Mark " + (i + 1), FrontierMark.Disc, FrontierUi.Quiet, 9);
            }

            page = FrontierUi.Glass(canvas, "What was counted");
            pageText = HudKit.Line(page, "Text", "", 15, FrontierUi.Plain);
            pageText.textWrappingMode = TextWrappingModes.Normal;
            pageText.lineSpacing = 6;
            close = new FrontierWord(page, "Close", "Close", FrontierUi.Small, FrontierUi.Quiet, () => open = false) { Reach = 8 };

            told = UiFactory.Rect(FrontierUi.Sheet(canvas, "The law's stone"), "Told");
            FrontierUi.Patch(told).rectTransform.Fill(-22, -12, -22, -12);
            toldText = FrontierUi.Bare(HudKit.Line(told, "Law", "", 16, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Center));
            toldText.rectTransform.Fill();
            toldFade = new UiFade(told.gameObject, 0, 9, false);

            // the reasons of a picked thing lie on a ground of their own: the way in stands over it
            door = UiFactory.Rect(UiFactory.CreateCanvas("The way to the laws", SortingOrder + 1, transform).transform, "Door");
            enterMark = FrontierUi.Picture(door, "Light", FrontierMark.Disc, Young, 11);
            enter = new FrontierWord(door, "The laws", All, 18, FrontierUi.Plain, () => ChainLaws.Open(leads)) { Reach = 9 };
            sizer = HudKit.Line(canvas, "Sizer", "", 25, Color.clear, FontStyles.Bold);

            headFade = new UiFade(head.gameObject, 0, 3, true);
            rowFade = new UiFade(row.gameObject, 0, 4, true);
            treeFade = new UiFade(tree.gameObject, 0, 3, true);
            stageFade = new UiFade(stage.gameObject, 0, 4, false);
            pageFade = new UiFade(page.gameObject, 0, 6, true);
            doorFade = new UiFade(door.gameObject, 0, 4, true);
            fades = new[] { headFade, rowFade, treeFade, stageFade, pageFade, doorFade, toldFade };
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            facts = ChainLawStage.Facts;
            words = FrontierMode.Words[(int)Mode.Why];
            if (facts == null || words == null || ChainLaws.All.Count == 0) return;
            loaded = true;
            IReadOnlyList<ChainField.Law> all = ChainLaws.All;
            sentences = new string[all.Count];
            for (int i = 0; i < all.Count; i++) sentences[i] = $"<b><cspace=-0.04em><color=#FFFFFF>{all[i].says}</color></cspace></b>";
            many = Mathf.Min(Most, all.Count);
            for (int i = 0; i < Most; i++)
            {
                markWords[i].Show(i < many);
                marks[i].enabled = i < many;
            }

            // while a law plays its sentence stands where all sentences stand, and the rows at the foot make room for the nine
            ChainWords.Before.Insert(0, () => Playing ? sentences[ChainLaws.Now] : null);
            questions = words.Questions;
            Func<bool> aside = words.Aside;
            words.Aside = () => Playing || aside != null && aside();
            Func<string> light = words.Light;
            words.Light = () => !Playing ? light?.Invoke() : ScreenLayout.IsPortrait ? "" : ChainLawStage.Play?.Light ?? "";
            Func<(string word, Color color, bool loose)[]> key = words.Key;
            words.Key = () => Playing && ScreenLayout.IsPortrait ? none : key?.Invoke();
            ChainLaws.Changed += () =>
            {
                sinceLaw = 0;
                chosen = touched = -1;
                // whoever comes back finds the law that played last
                stale = true;
                if (ChainLaws.Now < 0) open = false;
                else if (ChainLaws.Now < Most) known[ChainLaws.Now] = true;
            };
            FrontierState.PickedChanged += p =>
            {
                // whoever picks a thing wants to see that
                if (p != null && Playing) ChainLaws.Close();
            };
            FrontierShots.Setting("lawpage", v => open = v == "1");
        }

        static readonly (string, Color, bool)[] none = Array.Empty<(string, Color, bool)>();
        void OnDestroy() => Shield(false);

        // ---- hands

        void Update()
        {
            if (!loaded) return;
            Hands();
        }

        /// <summary>
        /// While one reads what was counted, Escape belongs to that page: it closes it, and the law, which would hear the same key, goes
        /// on. The key is taken out of the keyboard's events on their way, as the search field does it.
        /// </summary>
        void Shield(bool on)
        {
            if (on == shielding) return;
            shielding = on;
            if (on) InputSystem.onEvent += Overhear;
            else InputSystem.onEvent -= Overhear;
        }

        static bool Carded => Why.Laws.LawCard.Current != null && Why.Laws.LawCard.Current.Open;

        void Overhear(InputEventPtr e, InputDevice device)
        {
            if (!(device is Keyboard kb) || !e.IsA<StateEvent>() && !e.IsA<DeltaStateEvent>() || !kb.escapeKey.ReadValueFromEvent(e, out float down) || down < 0.5f) return;
            shut = true;
            kb.escapeKey.WriteValueIntoEvent(0f, e);
        }

        void Hands()
        {
            bool playing = Playing;
            if (shut) open = shut = false;
            // the key belongs to a law's card while one stands over the page, and to the search while one types
            Shield(playing && open && FrontierHud.Shown && !root.TourActive && !Hud.SheetUp && !HudKit.TypingInField() && !Carded);
            if (playing != was)
            {
                was = playing;
                words.Questions = playing ? null : questions;
                if (playing) ChainLentNames.Take(this, nobody);
                else ChainLentNames.GiveBack(this);
            }

            if (!FrontierHud.Shown || FrontierMode.Now != Mode.Why || root.TourActive || HudKit.TypingInField()) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.lKey.wasPressedThisFrame && !kb.ctrlKey.isPressed)
            {
                if (playing) ChainLaws.Close();
                else if (ChainScene.Now != Scene.Stop) ChainLaws.Open(ChainLaws.Last);
            }

            if (!playing) return;
            if (kb != null)
            {
                if (kb.rightArrowKey.wasPressedThisFrame) ChainLaws.Go(1);
                else if (kb.leftArrowKey.wasPressedThisFrame) ChainLaws.Go(-1);
            }

            Hand();
        }

        static readonly List<(int node, string line)> nobody = new List<(int, string)>();

        /// <summary>
        /// On a phone a finger glides over the nine marks: over them stands the sentence of the one under it, and the one on which it lets
        /// go plays. Whoever leaves the row with it wanted something else.
        /// </summary>
        void Slide(Vector2 at)
        {
            if (!ScreenLayout.IsPortrait) return;
            Vector2 on = at / UiFactory.CanvasScale - rowBox.min;
            float first = marks[0].rectTransform.anchoredPosition.x;
            int near = Mathf.Clamp(Mathf.RoundToInt((on.x - first) / TallStep), 0, many - 1);
            if (PointerInput.PressedThisFrame && on.y > 0 && on.y < rowBox.height && Mathf.Abs(on.x - first - near * TallStep) < TallStep) slid = near;
            if (slid < 0) return;
            bool stays = on.y > -20 && on.y < rowBox.height + 60;
            slid = near;
            if (!PointerInput.ReleasedThisFrame && PointerInput.Pressed && stays) return;
            if (stays) ChainLaws.Open(slid);
            slid = -1;
        }

        static bool Near(Rect box, Vector2 at) => at.x > box.xMin - Close_ && at.x < box.xMax + Close_ && at.y > box.yMin - Close_ && at.y < box.yMax + Close_;

        bool OnWord(Vector2 at)
        {
            foreach (Rect r in taken)
            {
                if (Near(r, at)) return true;
            }

            return false;
        }

        /// <summary>
        /// A swipe goes to the next law. A click on the play begins it again, one on the words that prove it opens what was counted; only one
        /// into the dark leaves: whoever aims at a word and misses it by a little is still here.
        /// </summary>
        void Hand()
        {
            Vector2 at = PointerInput.Position;
            Slide(at);
            if (PointerInput.PressedThisFrame)
            {
                pressedHere = !HudKit.PointerOverUi();
                besideCard = Carded;
                pressed = at;
                pressedAt = Time.unscaledTime;
                if (pressedHere) ChainLawStage.Take(at);
            }

            if (!PointerInput.ReleasedThisFrame || !pressedHere) return;
            pressedHere = false;
            Vector2 way = (at - pressed) / LabelSystem.UiScale;
            if (way.magnitude > 6)
            {
                bool aside = Mathf.Abs(way.x) > 60 && Mathf.Abs(way.x) > 1.8f * Mathf.Abs(way.y);
                if (aside && Time.unscaledTime - pressedAt < (ScreenLayout.IsPortrait ? 1.5f : 0.6f) && !ChainLawStage.LookedAt) ChainLaws.Go(way.x < 0 ? 1 : -1);
                else ChainLawStage.SwingBack();
                return;
            }

            // (a click beside a law's card closes the card and nothing else)
            if (besideCard || HudKit.PointerOverUi() || FrontierPicks.Hovered != null) return;
            Vector2 on = at / UiFactory.CanvasScale;
            if (open) open = false;
            else if (Near(headBox, on)) open = true;
            else if (ChainLawStage.Covers(at) || OnWord(on)) ChainLaws.Again();
            else if (!Near(rowBox, on) && !Near(treeBox, on) && !Near(keyBox, on)) ChainLaws.Close();
        }

        /// <summary>A click on one of the five picks it; a finger, which cannot point, first hears why.</summary>
        void Touch(int k)
        {
            if (ScreenLayout.IsPortrait && touched != k)
            {
                touched = k;
                return;
            }

            Pick pick = ChainLayer.PickOf(seen[k].Node);
            if (pick != null) FrontierState.Picked = pick;
        }

        // ---- the picture

        void LateUpdate()
        {
            if (!loaded) return;
            Words();
        }

        void Words()
        {
            float dt = GraphTime.Delta;
            bool here = FrontierHud.Shown && FrontierMode.Now == Mode.Why, playing = here && Playing;
            // the ring over the tree is another story
            if (playing) ChainRing.Staged = new RingStage { Closed = 2, Ring = ScreenLayout.IsPortrait ? 0 : 0.045f, Hands = 0, Rising = 0, Raining = 0 };
            else if (was && ChainRing.Staged != null) ChainRing.Staged = null;

            sinceLaw += dt;
            bool stands = playing && ChainLawStage.Play != null && ChainLawStage.Shown > 0.3f;
            if (stale || ChainState.Picked != leadsFrom) From(ChainState.Picked);
            bool leaves = ChainScene.Resting || ChainScene.Now == Scene.None && ChainState.Net.Today && leadsFrom != null && !ReferenceEquals(enter.Text.text, All);
            // (on a wide screen the line under the land's name has this place while a new land is being said)
            doorFade.Show(here && leaves && !(ChainCrossing.On && !ScreenLayout.IsPortrait) && !FrontierWalk.Running && !FrontierState.Placing && !ChainGuide.Running && !ChainRing.Near && ChainRoot.Shown > 0.97f);
            // what was said of the last law, or of the tree, goes before anything is said of the next one
            bool turns = playing && laidFor >= 0 && laidFor != ChainLaws.Now && (headFade.Alpha > 0 || treeFade.Alpha > 0);
            headFade.Speed = treeFade.Speed = turns ? 10 : 3;
            headFade.Show(playing && !FrontierWalk.Running && !turns && ChainScene.Since > 0.15f);
            rowFade.Show(playing && !FrontierWalk.Running && ChainScene.Since > 0.15f);
            // whoever reads what was counted reads that alone
            // the walk says its own words and lays none of these out: their heading stood alone on a crown and the ring
            treeFade.Show(stands && sinceLaw > 0.9f && !open && !FrontierWalk.Running);
            // a word stands still when it comes: not before the camera has as good as arrived
            stageFade.Show(stands && ChainScene.Since > 1.15f && !(open && ScreenLayout.IsPortrait));
            pageFade.Show(playing && open);
            (string says, Vector2 at, float shown) spoken = ChainLawLight.Told;
            toldFade.Show(here && spoken.shown > 0);
            foreach (UiFade f in fades) f.Tick(dt);
            if (spoken.shown > 0) Told(spoken.says, spoken.at);
            if (doorFade.Alpha > 0) Door(dt);
            if (headFade.Alpha <= 0 && rowFade.Alpha <= 0) return;
            if (playing && !turns) Fill();
            Lay();
            Row(dt);
            Tree(dt);
            if (stands) OnStage();
        }

        UiFade[] fades;
        float doorSize;
        string doorSays;

        /// <summary>A word whose size is known goes to a place: its first letter at x, its middle y under the top left corner.</summary>
        static void Put(FrontierWord w, float x, float y)
        {
            Vector2 at = new Vector2(Mathf.Round(x) - 6, 13 - Mathf.Round(y));
            if ((w.Rect.anchoredPosition - at).sqrMagnitude > 0.1f) HudKit.PlaceTopLeft(w.Rect, at.x, -at.y, w.Rect.sizeDelta);
        }

        /// <summary>The law's own words; on a phone, where the question beside it leaves little room, only that there is one.</summary>
        string Says(ChainField.Law law)
        {
            string all = law.says.TrimEnd('.') + " \u203A";
            if (!ScreenLayout.IsPortrait) return all;
            enter.Text.fontSize = doorSize = 15;
            return HudKit.Measure(enter.Text, all).x > 138 ? "A law at work \u203A" : all;
        }

        /// <summary>A picked thing in which a law is at work leads to that law, else the word leads to the first of all.</summary>
        void From(ChainNet.Node node)
        {
            leadsFrom = node;
            stale = false;
            (ChainField.Law law, string why)? at = ChainLaws.In(node);
            leads = at.HasValue ? ChainLaws.IndexOf(at.Value.law.id) : ChainLaws.Last;
            enter.Text.text = at.HasValue ? Says(at.Value.law) : All;
        }

        /// <summary>What the stone says when a finger has touched it, over it.</summary>
        void Told(string says, Vector2 at)
        {
            Vector2 size = UiFactory.CanvasSize;
            at /= UiFactory.CanvasScale;
            if (toldText.text != says) toldText.text = says;
            Vector2 box = HudKit.Measure(toldText, says);
            float x = Mathf.Clamp(at.x, 0.5f * box.x + 16, size.x - 0.5f * box.x - 16);
            told.Place(Vector2.zero, new Vector2(0.5f, 0), new Vector2(Mathf.Round(x), Mathf.Round(at.y + 20)), box);
        }

        void Door(float dt)
        {
            bool tall = ScreenLayout.IsPortrait;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float _);
            float large = leadsFrom != null ? 15 : tall ? 16 : 18;
            if (doorSize != large || !ReferenceEquals(doorSays, enter.Text.text))
            {
                enter.Text.fontSize = doorSize = large;
                doorSays = enter.Text.text;
                enter.Place(18, 13);
            }

            float wide = enter.Rect.sizeDelta.x + 6;
            // beside the row of the five words, past "Place me": left of them it lay against the name of the land. On a phone in the row of their question
            if (tall) door.Place(new Vector2(1, 0), new Vector2(1, 0.5f), new Vector2(-HudKit.PortraitMargin - 118, bottom + 115), new Vector2(wide, 26));
            else door.Place(new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(432, 68), new Vector2(wide, 26));
            HudKit.PlaceTopLeft(enterMark.rectTransform, 0, 13 - 5.5f, new Vector2(11, 11));
            enter.Tick(dt);
            enterMark.color = new Color(Young.r, Young.g, Young.b, enter.Hovered ? 1 : 0.62f + 0.25f * Mathf.Sin(Time.unscaledTime * 1.6f));
        }

        static readonly Dictionary<string, string> Firmly = new Dictionary<string, string>
        {
            ["firmly"] = "Holds firmly", ["mostly"] = "Mostly holds", ["half"] = "Holds half", ["weakly"] = "Holds weakly"
        };

        static string Cut(string s) => s.StartsWith("but ", StringComparison.Ordinal) ? s.Substring(4) : s;
        static string Big(string s) => string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>A sentence that stands alone: a capital letter first, a full stop at the end.</summary>
        static string Whole(string s) => string.IsNullOrEmpty(s) ? "" : Big(s) + (s.EndsWith(".", StringComparison.Ordinal) ? "" : ".");

        /// <summary>Another law, or another of its cases: its words.</summary>
        void Fill()
        {
            int round = ChainLawStage.Play != null && sinceLaw > 0.3f ? ChainLawStage.Play.Round : 0;
            if (laidFor == ChainLaws.Now && laidRound == round) return;
            bool same = laidFor == ChainLaws.Now;
            laidRound = round;
            ChainField.Law law = ChainLaws.Law;
            proof.text = facts.ProofOf(law, round);
            laidVersion = -1;
            // one of several cases says what was counted for itself
            string counted = law.id == "replace" && facts.swaps.Length > 0 ? facts.swaps[round % facts.swaps.Length].counted : null;
            StringBuilder b = new StringBuilder();
            void Part(string name, string text)
            {
                if (string.IsNullOrEmpty(text)) return;
                if (b.Length > 0) b.Append("\n<size=8>\n</size>");
                b.Append("<size=14><color=#").Append(UiFactory.Hex(FrontierUi.Quiet)).Append('>').Append(name).Append("</color></size>\n").Append(text);
            }

            Part("What was counted", Whole(counted ?? law.what));
            Part("What speaks against it", facts.AgainstOf(law));
            Part("What would prove it wrong", law.wrongIf);
            Part("Another case", law.example);
            Part(law.from?.basis == "measured" ? "Measured by" : "Counted from", counted != null ? facts.swaps[round % facts.swaps.Length].source : law.from?.source);
            pageText.text = b.ToString();
            if (same) return;
            laidFor = ChainLaws.Now;
            holds.text = $"{(Firmly.TryGetValue(law.holds, out string f) ? f : "Holds")}: {Cut(law.but)}.";

            int k = 0;
            for (; k < seen.Length && k < law.seen.Length; k++)
            {
                seen[k].Node = facts.Of(law.seen[k].id);
                seen[k].Why = Whole(facts.WhyOf(law, law.seen[k]));
                seen[k].Word.Text.text = seen[k].Node == null ? "" : ChainWords.Title(seen[k].Node);
                seen[k].Word.Fit();
                seen[k].Word.Show(seen[k].Node != null);
                seen[k].Out = false;
                seen[k].Spot = 0;
            }

            for (; k < seen.Length; k++)
            {
                seen[k].Node = null;
                seen[k].Word.Show(false);
            }
        }

        /// <summary>A word that takes a finger as far round it as the box is large.</summary>
        static void Zone(FrontierWord w, float x, float y, float wide, float high)
        {
            w.Fit();
            HudKit.PlaceTopLeft(w.Rect, x - 0.5f * wide, y - 0.5f * high, new Vector2(wide, high));
        }

        void Lay()
        {
            Vector2 at = FrontierWalk.RowAt;
            if (at == Vector2.zero || laidVersion == ScreenLayout.Version && at == laidRow) return;
            laidVersion = ScreenLayout.Version;
            laidRow = at;
            shownWhy = null;
            bool tall = ScreenLayout.IsPortrait;
            Vector2 size = UiFactory.CanvasSize;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float top);
            float wide = tall ? size.x - 2 * HudKit.PortraitMargin : Wide;
            proof.fontSize = tall ? 16 : ProofSize;
            holds.fontSize = tall ? FrontierUi.Small : 15;
            // a law of one line leaves no gap under it
            sizer.fontSize = tall ? 20 : 25;
            float line = HudKit.Measure(sizer, "Ag").y, lift = HudKit.Measure(sizer, ChainLaws.Law?.says ?? "").x < (tall ? wide + 8 : 438) ? line : 0;
            Vector2 p = FrontierUi.Balanced(proof, wide), h = FrontierUi.Balanced(holds, wide);
            head.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(at.x, -at.y + lift + (tall ? 6 : 0)), new Vector2(wide, p.y + h.y + 50));
            HudKit.PlaceTopLeft(proof.rectTransform, 0, 0, p);
            HudKit.PlaceTopLeft(holds.rectTransform, 0, p.y + 8, h);
            float y = p.y + h.y + 28, high = tall ? 44 : 34;
            HudKit.PlaceTopLeft(info.Rect, -6, y - 0.5f * high, new Vector2(HudKit.Measure(info.Text, info.Text.text).x + InfoIn + 8, high));
            HudKit.PlaceTopLeft(infoRing.rectTransform, 6, 0.5f * high - 12, new Vector2(24, 24));
            HudKit.PlaceTopLeft(infoLetter.rectTransform, 6, 0.5f * high - 10, new Vector2(24, 20));

            float inner = (tall ? size.x - 2 * HudKit.PortraitMargin : PageWide) - 40;
            pageText.fontSize = tall ? FrontierUi.Small : 15;
            float pageHigh = HudKit.Measure(pageText, pageText.text, inner).y;
            if (tall) page.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottom + 66), new Vector2(inner + 40, pageHigh + 60));
            else page.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-HudKit.Margin, -76), new Vector2(PageWide, pageHigh + 60));
            HudKit.PlaceTopLeft(pageText.rectTransform, 20, 18, new Vector2(inner, pageHigh));
            HudKit.PlaceTopLeft(close.Rect, inner + 26 - close.Fit(), pageHigh + 28, close.Rect.sizeDelta);

            int n = many;
            // the nine in the middle and the way back beside them; on a phone from the left margin to the right one
            float step = tall ? TallStep : MarkStep, half = 0.5f * (n - 1) * step + (tall ? 30 : 34), rowHigh = tall ? 48 : 60;
            row.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottom + (tall ? 10 : 20)), new Vector2(tall ? size.x - 2 * HudKit.PortraitMargin : 2 * half + 60, rowHigh));
            float mid = tall ? half + 14 : 0.5f * row.sizeDelta.x, my = tall ? 24 : 34;
            for (int i = 0; i < n; i++)
            {
                float x = mid + (i - 0.5f * (n - 1)) * step;
                marks[i].rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x, -my), new Vector2(12, 12));
                HudKit.PlaceTopLeft(markWords[i].Rect, x - 0.5f * step, my - 22, new Vector2(step, 44));
                markWords[i].Act = tall ? null : opens[i];
            }

            slide.raycastTarget = tall;
            HudKit.PlaceTopLeft(slide.rectTransform, mid - half + 14, 0, new Vector2(2 * half - 28, rowHigh));
            Zone(before, mid - half, my - 3, 44, rowHigh);
            Zone(after, mid + half, my - 3, 44, rowHigh);
            float last = back.Fit();
            Zone(back, (tall ? row.sizeDelta.x - 0.5f * last : mid + half + 40 + 0.5f * last), my, last + 16, tall ? rowHigh : 40);
            hoveredMark = -2;

            // nothing falls over the words; and what lies in these places is no dark one could click to be let out
            float right = at.x + Mathf.Min(Mathf.Max(HudKit.Measure(sizer, ChainLaws.Law?.says ?? "").x, Mathf.Max(p.x, h.x)), wide), under = at.y - lift + y + 0.5f * high;
            headBox = new Rect(0, size.y - under, tall ? size.x : right, under);
            Shader.SetGlobalVector(WordsId, new Vector4(tall ? 1.1f : (right + 14) / size.x, 1 - (under + 4) / size.y, 0, 0));
            float left = 0.5f * (size.x - row.sizeDelta.x), foot = row.anchoredPosition.y;
            rowBox = new Rect(left, foot, tall ? row.sizeDelta.x : mid + half + 40 + last, rowHigh);
            keyBox = tall ? new Rect(-1000, -1000, 0, 0) : new Rect(0, 0, 330, 74);
        }

        void Row(float dt)
        {
            info.Tick(dt);
            infoRing.color = infoLetter.color = info.Text.color;
            close.Tick(dt);
            before.Tick(dt);
            after.Tick(dt);
            back.Tick(dt);
            int h = slid;
            for (int i = 0; i < many; i++)
            {
                bool now = i == ChainLaws.Now, on = i == slid || markWords[i].Hovered;
                if (on) h = i;
                Color c = now ? Young : on ? FrontierUi.Bright : known[i] ? Seen_ : FrontierUi.Quiet;
                c.a = now || on ? 1 : known[i] ? 0.80f : 0.50f;
                if (marks[i].color != c) marks[i].color = c;
                float s = on && slid >= 0 ? 1.5f : now ? 1.15f : on ? 1 : 0.72f;
                if (marks[i].rectTransform.localScale.x != s) marks[i].rectTransform.localScale = new Vector3(s, s, 1);
            }

            if (h == hoveredMark) return;
            hoveredMark = h;
            bool tall = ScreenLayout.IsPortrait;
            over.Show(h >= 0);
            if (h < 0) return;
            over.Text.text = ChainLaws.All[h].says;
            over.Text.fontSize = tall ? 16 : 15;
            // under a finger nothing can be read: on a phone the sentence stands over it, in the middle of the screen
            float broad = over.Fit();
            over.Place(tall ? 0.5f * (row.sizeDelta.x - broad) : marks[h].rectTransform.anchoredPosition.x - 0.5f * broad, tall ? -16 : 4);
        }

        // ---- the five things at the tree

        void Tree(float dt)
        {
            bool tall = ScreenLayout.IsPortrait;
            Vector2 size = UiFactory.CanvasSize;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float _);
            int on = -1;
            for (int i = 0; i < seen.Length; i++)
            {
                Seen s = seen[i];
                if (s.Node == null) continue;
                if (s.Word.Hovered || FrontierPicks.Hovered != null && ReferenceEquals(FrontierPicks.Hovered, ChainLayer.PickOf(s.Node))) on = i;
            }

            if (tall) on = touched;
            chosen = on;
            for (int i = 0; i < seen.Length; i++)
            {
                seen[i].Word.Rest = i == chosen ? FrontierUi.Bright : FrontierUi.Plain;
                seen[i].Word.Tick(dt);
            }

            // no thing pointed at: the first one speaks, in which the law is seen best
            int speaks = chosen >= 0 ? chosen : 0;
            string says = seen[speaks].Node == null ? "" : seen[speaks].Why;
            if (!ReferenceEquals(says, shownWhy))
            {
                shownWhy = says;
                why.text = says.Length == 0 ? "" : $"<b><cspace=-0.04em><color=#FFFFFF>{seen[speaks].Word.Text.text}</color></cspace></b>\n{says}";
                whyBox = FrontierUi.Balanced(why, tall ? size.x - 2 * HudKit.PortraitMargin : 360);
            }

            if (tall) Under(size, bottom);
            else Beside(size);
        }

        Vector2 whyBox;

        /// <summary>On a phone the names stand in a row or two under the stage.</summary>
        void Under(Vector2 size, float bottom)
        {
            today.enabled = why.enabled = true;
            const float gap = 20;
            float room = size.x - 2 * HudKit.PortraitMargin, least = Along(0, seen.Length, gap);
            int split = seen.Length, first = 0;
            if (least > room)
            {
                // two rows, as even as can be
                for (int i = 1; i < seen.Length; i++)
                {
                    float wider = Mathf.Max(Along(0, i, gap), Along(i, seen.Length, gap));
                    if (wider < least) (least, split) = (wider, i);
                }
            }

            float y = bottom + (split < seen.Length ? 162 : 150);
            today.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f * size.x, y + 24), new Vector2(200, 20));
            while (first < seen.Length)
            {
                int last = first < split ? split : seen.Length;
                float x = 0.5f * (size.x - Along(first, last, gap));
                for (int i = first; i < last; i++)
                {
                    if (Width(i) <= 0) continue;
                    if (seen[i].Out) seen[i].Word.Show(!(seen[i].Out = false));
                    Put(seen[i].Word, x, size.y - y);
                    x += Width(i) + gap;
                }

                first = last;
                y -= 25;
            }

            why.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, bottom + 121), whyBox);
            treeBox = new Rect(0, bottom, size.x, (split < seen.Length ? 162 : 150) + 36);
        }

        float Width(int i) => seen[i].Node == null ? 0 : seen[i].Word.Rect.sizeDelta.x - 12;

        /// <summary>How wide a row of some of the names is.</summary>
        float Along(int from, int to, float gap)
        {
            float w = 0;
            for (int i = from; i < to; i++) w += Width(i) > 0 ? (w > 0 ? gap : 0) + Width(i) : 0;
            return w;
        }

        /// <summary>Where a name can stand at its thing: over it, beside it, under it; else a line further off.</summary>
        static Vector2 Spot(int k, float half) => k switch
        {
            0 => new Vector2(0, 19), 1 => new Vector2(half + 13, 3), 2 => new Vector2(-half - 13, 3), 3 => new Vector2(0, -15), 4 => new Vector2(half + 9, 20), 5 => new Vector2(-half - 9, 20), 6 => new Vector2(half + 9, -15),
            7 => new Vector2(-half - 9, -15), 8 => new Vector2(0, 38), 9 => new Vector2(0, -34), _ => new Vector2(0, 57)
        };

        const int Spots = 11;

        /// <summary>On a wide screen each stands at its thing in the tree: over it, beside it or under it, and none over another, or over what another one means.</summary>
        void Beside(Vector2 size)
        {
            Camera cam = root.Rig.Cam;
            float k = 1 / UiFactory.CanvasScale;
            taken.Clear();
            for (int i = 0; i < seen.Length; i++)
            {
                if (seen[i].Node == null) continue;
                int of = seen[i].Node.Index;
                Vector3 p = cam.WorldToScreenPoint(ChainRoot.ToWorld(ChainGpu.Now.At[of])), high = cam.WorldToScreenPoint(ChainRoot.ToWorld(ChainGpu.Now.At[of] + new Vector3(0, ChainGpu.Now.Tall[of], 0)));
                seen[i].At = new Vector2(p.x, Mathf.Max(p.y, high.y - 6 / k)) * k;
                // whoever came nearer to something else does not see it
                bool gone = p.x < 0 || p.x > Screen.width || p.y < 0 || p.y > Screen.height;
                if (gone != seen[i].Out) seen[i].Word.Show(!(seen[i].Out = gone));
                if (!gone) taken.Add(new Rect(seen[i].At.x - 7, seen[i].At.y - 7, 14, 14));
            }

            // over it what is said about the one that is pointed at, or about the first
            Vector2 top = ChainLawStage.TreeTop;
            float middle = Mathf.Min(top.x * size.x, size.x - 0.5f * whyBox.x - 14), y = top.y * size.y + 102;
            bool near = ChainLawStage.LookedAt;
            if (!near) taken.Add(new Rect(middle - 0.5f * whyBox.x, y - 15 - whyBox.y, whyBox.x, whyBox.y + 28));
            for (int i = 0; i < seen.Length; i++)
            {
                Seen s = seen[i];
                if (s.Node == null || s.Out) continue;
                float half = 0.5f * Width(i);
                int best = 0;
                for (int c = -1; c < Spots; c++)
                {
                    // where it stands it stays, as long as nobody is in its way
                    int at = c < 0 ? s.Spot : c;
                    Vector2 q = s.At + Spot(at, half);
                    Rect box = new Rect(q.x - half - 4, q.y - 9, 2 * half + 8, 18);
                    bool free = box.xMin > 8 && box.xMax < size.x - 8;
                    foreach (Rect r in taken) free &= !r.Overlaps(box);
                    if (!free) continue;
                    best = at;
                    taken.Add(box);
                    break;
                }

                s.Spot = best;
                Vector2 on = s.At + Spot(best, half);
                on.x = Mathf.Clamp(on.x, half + 10, size.x - half - 14);
                Put(s.Word, on.x - half, size.y - on.y);
            }

            today.enabled = !near;
            why.enabled = !near || chosen >= 0 && !seen[chosen].Out;
            if (near && chosen >= 0) (middle, y) = (Mathf.Clamp(seen[chosen].At.x, 0.5f * whyBox.x + 14, size.x - 0.5f * whyBox.x - 14), seen[chosen].At.y + whyBox.y + 52);
            today.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(middle, y), new Vector2(200, 20));
            why.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 1), new Vector2(middle, y - 15), whyBox);
            treeBox = near ? new Rect(-1000, -1000, 0, 0) : new Rect(middle - 0.5f * whyBox.x, y - 15 - whyBox.y, whyBox.x, whyBox.y + 28);
        }

        // ---- words at what happens on the stage

        /// <summary>What is written there already, in canvas units from the lower left corner.</summary>
        readonly List<Rect> taken = new List<Rect>();

        /// <summary>The crowns that stand on the stage, there too: a name on leaves is hard to read.</summary>
        readonly List<Rect> crowns = new List<Rect>();

        /// <summary>Where a name goes that stands too close to another: up by half a line and more, or a little to the side.</summary>
        static readonly Vector2[] Places = AllPlaces();

        static Vector2[] AllPlaces()
        {
            List<Vector2> all = new List<Vector2>();
            foreach (float y in new[] { 0f, 9, 18, 27, 36, 46, 58, 70, -8 })
            {
                foreach (float x in new[] { 0f, -9, 9, -18, 18, -28, 28 }) all.Add(new Vector2(x, y));
            }

            return all.ToArray();
        }

        /// <summary>How far a name is from its own place: one that stands aside is taken for that of another, one that stands higher is not.</summary>
        static float Away(Vector2 off) => 2 * Mathf.Abs(off.x) + 0.8f * Mathf.Abs(off.y);

        /// <summary>What it costs a name to stand there, by the words and the leaves it would lie on; no number: another word stands there.</summary>
        float Costs(Rect box, Vector2 off, float wide, out Rect there)
        {
            there = box;
            there.position += off;
            there.x = Mathf.Clamp(there.x, 2, wide - there.width - 2);
            foreach (Rect r in taken)
            {
                if (r.Overlaps(there)) return float.PositiveInfinity;
            }

            float costs = Away(off);
            foreach (Rect r in crowns)
            {
                float x = Mathf.Min(r.xMax, there.xMax) - Mathf.Max(r.xMin, there.xMin), y = Mathf.Min(r.yMax, there.yMax) - Mathf.Max(r.yMin, there.yMin);
                if (x > 0 && y > 0) costs += 60 * x * y / (there.width * there.height);
            }

            return costs;
        }

        /// <summary>
        /// Finds the place for a name: over no other word, over as few leaves as can be, and near its own. It leaves the one it has only for
        /// one that is clearly better, and looks for that only now and then. False: there is none.
        /// </summary>
        bool Aside(Said s, bool looks, ref Rect box, float wide)
        {
            float least = Costs(box, Places[s.Step], wide, out Rect best) - 12;
            if (looks || float.IsInfinity(least))
            {
                for (int k = 0; k < Places.Length; k++)
                {
                    // nearer places come first in most rows: what is too far already need not be looked at
                    if (Away(Places[k]) >= least) continue;
                    float costs = Costs(box, Places[k], wide, out Rect there);
                    if (costs < least) (best, s.Step, least) = (there, k, costs);
                }
            }

            if (float.IsInfinity(least)) return false;
            box = best;
            return true;
        }

        readonly int[] order = new int[LawPlay.MostWords];

        /// <summary>The order in which the words get their places: those that stand still first, then the names from the lowest to the highest, for over a high one there is always room.</summary>
        void InOrder(LawPlay play)
        {
            for (int i = 0; i < order.Length; i++)
            {
                int k = i;
                float high = High(play.Words[i]);
                for (; k > 0 && High(play.Words[order[k - 1]]) > high; k--) order[k] = order[k - 1];
                order[k] = i;
            }
        }

        static float High(in LawWord w) => w.Moves ? w.At.y : float.NegativeInfinity;

        /// <summary>Where the crowns are that stand before a name could.</summary>
        void Crowns(LawPlay play, float k)
        {
            crowns.Clear();
            bool any = false;
            foreach (LawWord w in play.Words) any |= w.Moves;
            if (!any || !ChainLawStage.OnScreen(Vector3.zero, out Vector2 zero) || !ChainLawStage.OnScreen(new Vector3(0, 1, 0), out Vector2 one)) return;
            float unit = (one - zero).magnitude * k;
            for (int i = 0; i < play.PlantCount; i++)
            {
                ref LawPlant p = ref play.Plants[i];
                if (p.There < 0.5f || p.Light < 0.5f || p.Wide <= 0 || !ChainLawStage.OnScreen(p.Top + new Vector3(0, p.Lift, 0), out Vector2 at)) continue;
                float x = 0.94f * p.Wide * unit, y = 0.94f * p.High * unit;
                crowns.Add(new Rect(at.x * k - x, at.y * k - y, 2 * x, 2 * y));
            }
        }

        void OnStage()
        {
            LawPlay play = ChainLawStage.Play;
            float k = 1 / UiFactory.CanvasScale, dt = GraphTime.Delta;
            bool tall = ScreenLayout.IsPortrait;
            Vector2 size = UiFactory.CanvasSize;
            taken.Clear();
            taken.Add(headBox);
            Crowns(play, k);
            InOrder(play);
            // the quiet names make room for the others
            for (int n = 0; n < 2 * said.Length; n++)
            {
                int i = order[n % said.Length];
                LawWord w = play.Words[i];
                Said s = said[i];
                bool second = w.Quiet && !w.Moves && !(i > 0 && (play.Words[i - 1].At - w.At).sqrMagnitude < 1e-6f);
                if (second != n >= said.Length) continue;
                bool there = !string.IsNullOrEmpty(w.Text) && w.Shown > 0.004f && ChainLawStage.OnScreen(w.At, out Vector2 at);
                if (!there)
                {
                    s.Alpha = s.Step = 0;
                    if (s.Text.gameObject.activeSelf) s.Text.gameObject.SetActive(false);
                    continue;
                }

                ChainLawStage.OnScreen(w.At, out at);
                at *= k;
                if (at.x < 0 || at.x > size.x || at.y < 0 || at.y > size.y)
                {
                    s.Alpha = 0;
                    s.Text.gameObject.SetActive(false);
                    continue;
                }

                if (!ReferenceEquals(s.Text.text, w.Text) || s.Large != w.Large || s.Quiet != w.Quiet || !s.Text.gameObject.activeSelf)
                {
                    s.Large = w.Large;
                    s.Quiet = w.Quiet;
                    s.Text.fontSize = w.Large ? tall ? 21 : 23 : tall ? FrontierUi.Small : 15;
                    s.Text.fontStyle = w.Large ? FontStyles.Bold : FontStyles.Normal;
                    s.Text.alignment = w.Side < 0 ? TextAlignmentOptions.Right : w.Side > 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
                    s.Text.text = w.Text;
                    s.Size = HudKit.Measure(s.Text, w.Text);
                    if (!s.Text.gameObject.activeSelf) s.Text.gameObject.SetActive(true);
                }

                // two words at one place stand one under the other, the large one over the quiet one
                bool upper = i + 1 < said.Length && play.Words[i + 1].Quiet && play.Words[i + 1].Shown > 0.004f && !w.Quiet && (play.Words[i + 1].At - w.At).sqrMagnitude < 1e-6f;
                bool lower = w.Quiet && i > 0 && (play.Words[i - 1].At - w.At).sqrMagnitude < 1e-6f;
                float y = at.y + (upper ? 11 : lower ? -2 - 0.5f * s.Size.y : 0), x = w.Side == 0 ? at.x - 0.5f * s.Size.x : w.Side > 0 ? at.x : at.x - s.Size.x;
                x = Mathf.Clamp(x, 8, size.x - s.Size.x - 8);
                // on a phone they stand close: a quiet one needs more dark round it
                float more = tall && second ? 7 : 0;
                Rect box = new Rect(x - 6 - more, y - 0.5f * s.Size.y - more, s.Size.x + 12 + 2 * more, s.Size.y - 2 + 2 * more);
                bool free = true;
                if (w.Moves) free = Aside(s, s.Alpha <= 0 || (Time.frameCount + i) % 8 == 0, ref box, size.x);
                else
                {
                    foreach (Rect r in taken) free &= !r.Overlaps(box);
                }

                if (free) taken.Add(box);
                // it goes to its new place as something that is pushed there
                Vector2 off = w.Moves ? Places[s.Step] : Vector2.zero;
                s.Off = s.Alpha <= 0 || ChainLaws.Held >= 0 ? off : Vector2.MoveTowards(s.Off, off, 150 * dt);
                (x, y) = (Mathf.Clamp(x + s.Off.x, 8, size.x - s.Size.x - 8), y + s.Off.y);
                // who has to make room is gone before the two can be read through each other
                s.Alpha = Mathf.MoveTowards(s.Alpha, free ? w.Shown : 0, (free ? 5 : 16) * dt);
                if (ChainLaws.Held >= 0) s.Alpha = free ? w.Shown : 0;
                if (w.Level != 0 && ChainLawStage.OnScreen(new Vector3(0, w.Level, LawPlay.Edge), out Vector2 on)) y = on.y * k;
                Color c = w.Large ? FrontierUi.Bright : w.Quiet ? FrontierUi.Quiet : FrontierUi.Plain;
                c.a = s.Alpha * ChainLawStage.Lit;
                if (s.Text.color != c) s.Text.color = c;
                s.Text.rectTransform.Place(Vector2.zero, new Vector2(0, 0.5f), new Vector2(Mathf.Round(x), Mathf.Round(y)), s.Size);
            }
        }
    }
}
