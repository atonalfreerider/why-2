using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Why.Causes;
using Why.Frontier;
using Why.Laws;
using Why.UI;

namespace Why.CauseGraph
{
    /// <summary>
    /// The frame of the graph: the switch between clock and graph, the groups and years at the foot, the card of what is chosen, the title, the
    /// key K and Escape. (Order S41.)
    /// </summary>
    public sealed class CgScreen : ICgPart
    {
        /// <summary>
        /// Who fills the card of a kind of body: <c>CgScreen.Fill[CgKind.Good] = (node, page) =&gt; ...</c>, set in a part's Build. A kind with no entry
        /// is filled by the frame itself. Emptied when the scene goes.
        /// </summary>
        public static readonly Dictionary<CgKind, Action<CgNode, CgPage>> Fill = new Dictionary<CgKind, Action<CgNode, CgPage>>();

        /// <summary>The same for one body alone; it comes before the entry of its kind.</summary>
        static readonly Dictionary<string, Action<CgNode, CgPage>> own = new Dictionary<string, Action<CgNode, CgPage>>();

        public static void Say(CgNode node, Action<CgNode, CgPage> build) => own[node.id] = build;

        static Action<CgNode, CgPage> Filler(CgNode n) =>
            own.TryGetValue(n.id, out Action<CgNode, CgPage> f) || Fill.TryGetValue(n.Kind, out f) ? f : CgScreenPages.Write;

        /// <summary>Above the other words of the clock, under the law's card (46) and the search (48).</summary>
        const int SortingOrder = 41;

        const string Home = "overview";

        /// <summary>How far right the title and its sentence may reach on a wide screen.</summary>
        const float Titles = HudKit.Margin + 650f;

        public static CgScreen Current { get; private set; }

        CgLayer graph;
        GraphRoot root;
        CgScreenSwitch across;
        CgScreenFoot foot;
        CgScreenCard card, list;
        /// <summary>What lights each row of the list, and how the list stands written.</summary>
        readonly List<(int node, Action<bool> light)> lights = new List<(int, Action<bool>)>();
        (int layout, int low) listWritten = (-1, 0);
        int lit = -1;
        readonly EscapeShield escape = new EscapeShield();

        /// <summary>For pictures: the card is not shown though something is chosen; where its page stands; what it pushes is written out.</summary>
        bool cardHidden, pushes;

        float scrollTo = -1;
        bool wasOn, footShown;
        int stage, seenVersion = -1;
        (int chosen, bool without, int when, bool pushes, int layout, int low) written = (-1, false, 0, false, -1, 0);
        (int layout, float width, int lines, int card, bool foot, int key) laid = (-1, 0, 0, 0, false, 0);
        string counts;

        /// <summary>On an upright screen with a card open: how much of its height the title takes, and the sheet.</summary>
        static float titleShare = 0.13f, sheetShare = CgScreenCard.SheetShare + 0.04f;

        public void Build(CgLayer of)
        {
            Current = this;
            (titleShare, sheetShare) = (0.13f, CgScreenCard.SheetShare + 0.04f);
            graph = of;
            root = of.Root;
            var canvas = UiFactory.CreateCanvas("Graph", SortingOrder, of.transform);
            RectTransform content = UiFactory.Rect(canvas.transform, "Content").Fill();
            across = new CgScreenSwitch(content);
            foot = new CgScreenFoot(content, of.Book);
            card = new CgScreenCard(content, "Card", () => CgState.Choose(-1));
            list = new CgScreenCard(content, "List", () => CgState.ShowList(false));
            (listWritten, lit) = ((-1, 0), -1);
            CgState.ListGroup = of.Book.GroupOf("streams");
            int laws = 0, players = 0;
            foreach (CgNode n in of.Book.nodes)
            {
                if (n.IsLaw) laws++;
                if (n.Kind == CgKind.Player) players++;
            }

            counts = laws + " laws, " + players + " kinds of players";
            CgState.Changed += Rooms;
            Rooms();
        }

        public void Drop()
        {
            CgState.Changed -= Rooms;
            escape.Drop();
            if (stage != 0) Words(0);
            if (Current == this) Current = null;
            Fill.Clear();
            own.Clear();
        }

        /// <summary>The room the camera leaves to the frame's own panels. Said as soon as something is asked for: the camera frames by it at once.</summary>
        static void Rooms()
        {
            CgBook book = CgBook.Current;
            bool chosen = CgState.Chosen >= 0, named = CgScreenFoot.Asked("names"), streams = CgScreenFoot.Asked("streams");
            // (the list of proposals stands where a card does and takes the same room)
            bool open = chosen || CgScreenList.Shows(book, false), sheet = chosen || CgScreenList.Shows(book, true);
            // (the lines over the row of groups: two with the names, one with the streams)
            float lines = (named ? 0.05f : 0) + (streams ? 0.024f : 0);
            float offered = streams && CgScreenList.Count(book) > 0 ? 0.034f : 0;
            CgLayer.Room = new Vector4(0.04f, open ? (CgScreenCard.Wide + 2 * HudKit.Margin) / UiFactory.LandscapeReference.x : 0.04f, 0.11f + lines, 0.11f);
            CgLayer.RoomTall = new Vector4(0.05f, 0.05f, sheet ? sheetShare : 0.20f + 1.4f * lines + offered, sheet ? titleShare : named ? 0.26f : 0.23f);
        }

        // ------------------------------------------------------------------ words for pictures

        public void HideCard(bool hide) => cardHidden = hide;

        public void ShowPushes(bool show)
        {
            pushes = show;
            written.layout = -1;
        }

        public void ScrollCard(float along) => scrollTo = along;

        // ------------------------------------------------------------------ every frame

        public void Tick(CgLayer of, CameraRig rig, float seconds, bool on)
        {
            if (root == null || !root.IsLoaded) return;
            bool quiet = LawUi.Quiet || FrontierShots.Bared || FrontierShots.CleanHud || Hud.FrontierShown;
            bool xr = Xr.XrSession.Active;
            bool home = root.CurrentPreset != null && root.CurrentPreset.Id == Home;
            if (on && !wasOn)
            {
                // the clock's own cards go: they are about what stands behind
                CausesLayer.Current?.Select(null);
                LawDesk.Show(null);
            }

            wasOn = on;
            Keys(quiet || xr);
            // by where the picture is, not by where it is going: the words are true of what is seen
            Words(!on || quiet || xr || CgState.Blend < 0.25f ? 0 : CgState.Blend <= 0.75f ? 1 : 2);

            bool portrait = ScreenLayout.IsPortrait;
            int chosen = CgState.Chosen;
            // Keep the node/law definition card visible in VR so pinching any node defines its law immediately
            bool showCard = chosen >= 0 && on && !quiet && !cardHidden && LawDesk.Shown == null && !Hud.SheetUp;
            bool showList = on && !quiet && !xr && CgState.Blend > 0.75f && LawDesk.Shown == null && !Hud.SheetUp && CgScreenList.Shows(graph.Book, portrait);
            bool panel = showCard || showList;
            bool switchShown = !quiet && !xr && home && !(portrait && panel);
            footShown = on && !quiet && !xr && CgState.Blend > 0.75f && !(portrait && panel);
            across.Fade.Show(switchShown);
            foot.Fade.Show(footShown);
            if (!showCard)
            {
                card.Fade.Show(false);
                written.chosen = -1;
            }

            if (seenVersion != CgState.Version)
            {
                seenVersion = CgState.Version;
                foot.Show();
            }

            Lay(panel);
            if (showCard) Card(chosen);
            if (showList) List();
            else
            {
                list.Fade.Show(false);
                if (CgState.Listed >= 0) CgState.PointRow(-1);
            }

            if (portrait && panel) Measure(showCard ? card.Rect : list.Rect);
            float dt = GraphTime.Delta;
            across.Tick(dt);
            foot.Tick(dt);
            card.Fade.Tick(dt);
            list.Fade.Tick(dt);
        }

        void Keys(bool quiet)
        {
            bool mine = !quiet && !Hud.SheetUp && !HudKit.TypingInField();
            bool back = mine && CgState.Want > 0 && !(LawCard.Current != null && LawCard.Current.Open);
            escape.Stand(back);
            if (escape.Pressed)
            {
                // one step back: the card, on an upright screen the list, then the open groups, then the clock
                if (CgState.Chosen >= 0) CgState.Choose(-1);
                else if (ScreenLayout.IsPortrait && CgScreenList.Shows(graph.Book, true)) CgState.ShowList(false);
                else if (Array.IndexOf(CgState.Asked, true) >= 0) CgState.ShutAll();
                else CgState.Go(CgState.Clock);
            }

            Keyboard kb = Keyboard.current;
            if (mine && kb != null && kb.kKey.wasPressedThisFrame) CgState.Go(CgState.Want >= 1 ? CgState.Clock : CgState.Graph);
        }

        /// <summary>The title, the sentence under it and the key's second line: 0 the view's own, 1 the stair, 2 the graph.</summary>
        void Words(int now)
        {
            if (now == stage) return;
            stage = now;
            if (now == 0)
            {
                Hud.Head(null, null);
                Hud.Say(this, null);
                Hud.Key(null);
                return;
            }

            Hud.Head("What rests on what", counts);
            Hud.Say(this, now == 1 ? "Every law over the moment it began to rule." : "Each thing stands on what it cannot do without. The larger, the more rests on it.");
            // (no want or fear is drawn at the stair)
            Hud.Key(now == 1 ? "Around: time. Up: rests on." : "Up: rests on. Dark with a rim: a fear. Bright: a want.");
        }

        void Lay(bool panel)
        {
            Vector2 size = UiFactory.CanvasSize;
            bool portrait = ScreenLayout.IsPortrait;
            int key = Mathf.RoundToInt(portrait ? Director.PanelPlacement.LegendTop + 1000 * Hud.TitleFoot : Hud.KeyReach);
            var now = (ScreenLayout.Version, size.x, (CgScreenFoot.Asked("names") ? 1 : 0) + (CgScreenFoot.Asked("streams") ? 2 : 0), panel ? 1 : 0, foot.Fade.Shown, key);
            if (now == laid || (!across.Fade.Shown && !foot.Fade.Shown)) return;
            laid = now;

            var top = new Vector2(0.5f, 1);
            if (portrait)
            {
                across.Rect.Place(top, top, new Vector2(0, -(Hud.TitleFoot + 2)), across.Rect.sizeDelta);
            }
            else if (0.5f * size.x - 0.5f * across.Width < Titles)
            {
                across.Rect.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(HudKit.Margin, -(Hud.TitleFoot + 8)), across.Rect.sizeDelta);
            }
            else across.Rect.Place(top, top, new Vector2(0, -19), across.Rect.sizeDelta);

            if (!foot.Fade.Shown) return;
            // wide: between the key at the left and the card at the right, in the middle of the screen where that fits
            float cardRoom = !portrait && panel ? CgScreenCard.Wide + HudKit.Margin : 0;
            float left = portrait ? HudKit.PortraitMargin : Hud.KeyReach + 30, right = size.x - cardRoom - (portrait ? HudKit.PortraitMargin : HudKit.Margin);
            Vector2 row = foot.Lay(right - left, portrait);
            float middle = portrait ? 0.5f * size.x : Mathf.Clamp(0.5f * (size.x - cardRoom), left + 0.5f * row.x, Mathf.Max(left + 0.5f * row.x, right - 0.5f * row.x));
            float low = portrait ? Director.PanelPlacement.LegendTop + 14 : HudKit.Margin;
            foot.Rect.Place(Vector2.zero, new Vector2(0.5f, 0), new Vector2(Mathf.Round(middle), Mathf.Round(low)), row);
        }

        // ------------------------------------------------------------------ the card

        void Card(int chosen)
        {
            CgNode n = graph.Book.nodes[chosen];
            if (written.chosen != chosen) pushes = false;
            float low = Low();
            var now = (chosen, CgState.Without, CgState.When, pushes, ScreenLayout.Version, Mathf.RoundToInt(low));
            if (now != written)
            {
                bool anew = written.chosen != chosen;
                written = now;
                WriteCard(n, low, anew);
            }

            if (scrollTo >= 0)
            {
                card.Scroll(scrollTo);
                scrollTo = -1;
            }
        }

        /// <summary>A method of its own: what it hands to the card is made only when the card is written, not every frame.</summary>
        void WriteCard(CgNode n, float low, bool anew)
        {
            float pushed = -1;
            card.Write(n, graph.Book, Filler(n), p => Foot(n, p, ref pushed), low, anew);
            if (pushed >= 0) card.ScrollTo(pushed);
        }

        // ------------------------------------------------------------------ the list of proposals

        /// <summary>Written once, and again only for another screen; a change of what is asked for lights another row.</summary>
        void List()
        {
            float low = Low();
            var now = (ScreenLayout.Version, Mathf.RoundToInt(low));
            if (now != listWritten)
            {
                listWritten = now;
                WriteList(low);
                lit = -1;
            }

            list.Fade.Show(true);
            if (lit == CgState.Version) return;
            lit = CgState.Version;
            foreach ((int node, Action<bool> light) in lights) light(CgScreenList.Lit(node));
        }

        void WriteList(float low)
        {
            lights.Clear();
            list.Write(null, graph.Book, (_, p) => CgScreenList.Fill(p, lights), null, low, false);
        }

        /// <summary>A sheet is as high as what it says: the camera takes the room that the title and the sheet truly leave.</summary>
        void Measure(RectTransform shown)
        {
            float high = UiFactory.CanvasSize.y;
            float title = Hud.TitleFoot / high + 0.012f, sheet = (shown.sizeDelta.y + Low()) / high + 0.012f;
            if (Mathf.Abs(title - titleShare) < 0.015f && Mathf.Abs(sheet - sheetShare) < 0.02f) return;
            (titleShare, sheetShare) = (title, sheet);
            Rooms();
            graph.Reframe();
        }

        static float Low()
        {
            if (ScreenLayout.IsPortrait)
            {
                HudKit.SafeInsets(UiFactory.CanvasScale, out float safe, out _);
                return safe + 8;
            }

            // over the bar of time while that shows
            return CgState.Blend > 0.5f ? HudKit.Margin : 102;
        }

        /// <summary>What every card ends with: that the body is taken away, and the two buttons.</summary>
        void Foot(CgNode n, CgPage p, ref float pushed)
        {
            if (CgState.Without)
            {
                p.Notice(CgScreenPages.Falls(n, p.Book));
            }

            if (pushes)
            {
                pushed = p.BodyHigh;
                CgScreenPages.Pushes(n, p);
            }

            if (n.Above.Length > 0) p.Button(CgState.Without ? "Put it back" : "Without it", () => CgState.TakeAway(!CgState.Without), CgState.Without);
            if (n.Kind == CgKind.Outcome || n.Kind == CgKind.Cause)
            {
                p.Button("What it pushes", () =>
                {
                    pushes = !pushes;
                }, pushes);
            }
        }
    }
}
