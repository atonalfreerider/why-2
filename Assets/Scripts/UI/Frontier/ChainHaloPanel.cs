using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// What the golden ring says to whoever has come up to it (<see cref="ChainRing.Near"/>). On a wide screen the words stand beside
    /// what they speak of: first the four classes, each at the stretch of the ring it owns, then what rises and what rains back, and
    /// quietly inside the ring the five who steer most, each with what they do; the others are named when somebody points at them. On a
    /// screen held upright the words are one column under the ring, and the row one touches is the one that is written out. All
    /// numbers come from the file (<see cref="ChainOwners"/>).
    /// </summary>
    public sealed class ChainHaloPanel : GraphModule
    {
        /// <summary>Under the frontier's own interface: its cards and its search lie over this.</summary>
        const int SortingOrder = 41;

        /// <summary>Type on a wide screen (canvas units): of the classes, of the two sums, of those who steer; and on a screen held upright.</summary>
        const float Head = 22f, Body = 17f, HeadSum = 18f, BodySum = 15f, HeadHand = 15.5f, BodyHand = 14f, HeadTall = 16f, BodyTall = 14.5f;

        /// <summary>How much light those who steer have beside the words of the classes.</summary>
        const float Quieter = 0.66f;

        /// <summary>How many of those who steer are named on a screen held upright.</summary>
        const int LargestTall = 4;

        /// <summary>How far down under the ring words stand, and how broad a crown must be that they stand clear of it, and of its stalks too (canvas units).</summary>
        const float Deep = 420, Tip = 6, Fan = 90;

        /// <summary>The height of a row that a finger can hit.</summary>
        const float RowTall = 44f;

        public override int Order => 77;

        GraphRoot root;
        Canvas canvas;
        RectTransform canvasRect, sheet;
        UiFade fade;
        Image ground;
        Note[] classes = Array.Empty<Note>(), steer = Array.Empty<Note>();
        Note rises, rains;

        ChainOwners told;
        bool upright, open;
        int row;
        float wait, away;

        // ---- a few words

        /// <summary>A head and what is said under it; a click may pick what it speaks of.</summary>
        sealed class Note
        {
            public readonly RectTransform Rect;
            readonly TextMeshProUGUI head, body, value;
            readonly Image hit;
            readonly CanvasGroup group;
            float alpha, asked;
            bool over;

            /// <summary>For which words and which width the sizes below were measured: that costs too much to do each frame.</summary>
            string measured, called;
            float room = -1;
            Vector2 headSize, bodySize;

            /// <summary>For which size and which edge its lines were set: then only it itself is moved.</summary>
            (Vector2, Vector2) set;

            public string Name, Short, Whole;

            /// <summary>The size of what stands under its head.</summary>
            public float Small = Body;

            /// <summary>Where it stands on a wide screen.</summary>
            public Rect Stands;

            /// <summary>How the name may be written, tried in this order: in one line, in two, on a narrow screen in three.</summary>
            public string[] Ways;

            /// <summary>How much of it shows when the panel is open.</summary>
            public float Want;

            /// <summary>Which of the places it may have it had last: it keeps that as long as it is free.</summary>
            public int Place;

            /// <summary>It found no place: so many times it is not tried again while the picture moves, for that takes longest.</summary>
            public int Rests;

            /// <summary>The pointer is on it.</summary>
            public bool Over => over && alpha > 0.2f;

            public Note(Transform parent, string name, Color colour, Action act)
            {
                Rect = UiFactory.Rect(parent, name);
                hit = Rect.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.canvasRenderer.cullTransparentMesh = true;
                group = Rect.gameObject.AddComponent<CanvasGroup>();
                head = FrontierUi.Bare(HudKit.Line(Rect, "Head", "", Head, colour));
                body = FrontierUi.Bare(HudKit.Line(Rect, "Body", "", Body, FrontierUi.Quiet));
                value = FrontierUi.Bare(HudKit.Line(Rect, "Value", "", Head, FrontierUi.Quiet));
                body.textWrappingMode = TextWrappingModes.Normal;
                body.lineSpacing = 2;
                Button button = Rect.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() =>
                {
                    HudKit.ReleaseSelection();
                    act?.Invoke();
                });
                hit.raycastTarget = act != null;
                if (act != null) FrontierUi.Clickable(Rect.gameObject, on => over = on);
            }

            /// <summary>
            /// Where it would stand beside something. The hold says which place of the words lies there: across them from their left edge
            /// (0) to their right (1), down them from their head (0) to their last line (1).
            /// </summary>
            public Rect Where(Vector2 at, Vector2 hold, string says, float width, float size)
            {
                Set(head, Name, size);
                Set(body, says, Small);
                if (measured != says || called != Name || room != width)
                {
                    (measured, called, room) = (says, Name, width);
                    headSize = HudKit.Measure(head, Name);
                    bodySize = string.IsNullOrEmpty(says) ? Vector2.zero : FrontierUi.Balanced(body, width);
                }

                float w = Mathf.Max(headSize.x, bodySize.x) + 2, tall = headSize.y + (bodySize.y > 0 ? bodySize.y + 1 : 0);
                return new Rect(Mathf.Round(at.x - hold.x * w), Mathf.Round(at.y - hold.y * tall), w, tall);
            }

            /// <summary>It stands there, set toward the edge that is held.</summary>
            public void Put(Rect r, Vector2 hold)
            {
                Stands = r;
                if (set == (r.size, hold))
                {
                    Rect.anchoredPosition = new Vector2(r.x, -r.y);
                    return;
                }

                set = (r.size, hold);
                value.gameObject.SetActive(false);
                HorizontalAlignmentOptions way = hold.x < 0.3f ? HorizontalAlignmentOptions.Left : hold.x > 0.7f ? HorizontalAlignmentOptions.Right : HorizontalAlignmentOptions.Center;
                head.horizontalAlignment = body.horizontalAlignment = way;
                head.verticalAlignment = body.verticalAlignment = VerticalAlignmentOptions.Top;
                HudKit.PlaceTopLeft(Rect, r.x, r.y, r.size);
                HudKit.PlaceTopLeft(head.rectTransform, 0, 0, new Vector2(r.width, headSize.y));
                HudKit.PlaceTopLeft(body.rectTransform, 0, headSize.y + 1, new Vector2(r.width, bodySize.y));
            }

            /// <summary>A row of a column: the name, at the end of the row its number, and when it is written out the rest below. Returns its height.</summary>
            public float Row(float x, float y, float width, bool written)
            {
                Set(head, Name, HeadTall);
                Set(value, Short, HeadTall);
                Set(body, written ? Whole : "", BodyTall);
                value.gameObject.SetActive(true);
                head.horizontalAlignment = body.horizontalAlignment = HorizontalAlignmentOptions.Left;
                value.horizontalAlignment = HorizontalAlignmentOptions.Right;
                head.verticalAlignment = value.verticalAlignment = VerticalAlignmentOptions.Middle;
                body.verticalAlignment = VerticalAlignmentOptions.Top;
                if (written && (measured != Whole || room != width))
                {
                    (measured, called, room) = (Whole, null, width);
                    bodySize = HudKit.Measure(body, Whole, width);
                }

                float more = written ? bodySize.y + 6 : 0;
                HudKit.PlaceTopLeft(Rect, x, y, new Vector2(width, RowTall + more));
                HudKit.PlaceTopLeft(head.rectTransform, 0, 0, new Vector2(width, RowTall));
                HudKit.PlaceTopLeft(value.rectTransform, 0, 0, new Vector2(width, RowTall));
                HudKit.PlaceTopLeft(body.rectTransform, 0, RowTall - 5, new Vector2(width, more));
                return RowTall + more;
            }

            static void Set(TextMeshProUGUI t, string text, float size)
            {
                if (t.text != text) t.text = text ?? "";
                if (t.fontSize != size) t.fontSize = size;
            }

            public void Tick(float dt, Vector2 canvas)
            {
                Vector2 low = new Vector2(Rect.anchoredPosition.x, -Rect.anchoredPosition.y), high = low + Rect.sizeDelta;
                bool fits = low.x > 6 && high.x < canvas.x - 6 && low.y > 44 && high.y < canvas.y - 20;
                float want = !fits ? 0 : over && Want > 0 ? Mathf.Max(Want, 0.92f) : Want;
                // whatever stood there before is gone first
                asked = want > 0 ? asked + dt : 0;
                if (want < alpha) alpha = Mathf.MoveTowards(alpha, want, 9 * dt);
                else if (asked > 0.12f) alpha = Mathf.MoveTowards(alpha, want, 3.5f * dt);
                group.alpha = alpha;
                group.blocksRaycasts = alpha > 0.2f;
                if (Rect.gameObject.activeSelf != alpha > 0.001f) Rect.gameObject.SetActive(alpha > 0.001f || Want > 0);
            }
        }

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("The ring", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;
            sheet = FrontierUi.Sheet(canvasRect, "Words");
            sheet.gameObject.AddComponent<GraphicRaycaster>();
            ground = FrontierUi.Patch(sheet);
            fade = new UiFade(sheet.gameObject, 0, 2.6f, true);
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            told = null;
            row = 3;
            fade.Snap(0);
        }

        /// <summary>The words, once for each ring there is: that of another year has others.</summary>
        void Tell()
        {
            told = ChainRing.Owners;
            foreach (Transform t in sheet)
            {
                if (t != ground.transform) Destroy(t.gameObject);
            }

            classes = new Note[told.Parts.Length];
            for (int i = 0; i < classes.Length; i++)
            {
                ChainOwners.Part p = told.Parts[i];
                int k = i;
                classes[i] = new Note(sheet, p.Name, FrontierUi.Bright, () => Take(k)) { Name = p.Name, Short = $"{p.Dollars} of $100", Whole = Row(p) };
            }

            for (int k = 0; k < Round; k++) thick[k] = told.Thick(Mathf.Max(0.015f, Mathf.Abs(2f * k / Round - 1)));
            steer = new Note[told.Beads.Length];
            seen = default;
            for (int i = 0; i < steer.Length; i++)
            {
                ChainOwners.Bead b = told.Beads[i];
                // where few sit there is room for two lines straight over each; on a narrow screen also a short name is broken if it must be
                string one = ChainOwners.Called(b.Holder), two = ChainLetters.InTwo(one, upright ? 12 : 17), three = upright ? ChainLetters.InThree(one) : null;
                string[] ways = two == one ? new[] { one } : three != null ? new[] { two, three } : told.Today || one.Length < 17 ? new[] { one, two } : upright ? new[] { two } : new[] { two, one };
                steer[i] = new Note(sheet, one, FrontierUi.Plain, () => FrontierState.Picked = ChainRingLayer.BeadPick(b)) { Name = ways[0], Ways = ways, Whole = ChainOwnerWords.Line(b.Holder), Small = BodyHand };
            }

            Color gold = new Color(1f, 0.84f, 0.51f);
            (double up, string from) = ChainRing.Risen();
            bool today = told.Today;
            int year = told.Year;
            rises = new Note(sheet, "What rises", gold, upright ? () => Take(classes.Length) : (Action)null)
            {
                Name = today ? "What rises" : "What rose", Short = $"\u2248 {ChainOwners.Nice(up)} {(today ? "a year" : $"in {year}")}", Small = BodySum,
                Whole = $"\u2248 {ChainOwners.Nice(up)} {(today ? "a year" : $"in {year}")} beyond the ordinary, {from}. {(today ? "It belongs to those who own the firms." : "It belonged to those who owned the firms.")}"
            };
            // what was poured back is known for today only
            (double down, string whom) = today ? ChainRing.Given() : (0, "");
            rains = new Note(sheet, "What rains back", today ? FrontierUi.Bright : FrontierUi.Quiet, upright ? () => Take(classes.Length + 1) : (Action)null)
            {
                Name = today ? "What rains back" : "What rained back", Short = today ? $"\u2248 {ChainOwners.Nice(down)} in {year}" : "not looked up", Small = BodySum,
                Whole = today ? $"\u2248 {ChainOwners.Nice(down)} of loans and new shares in {year}{(whom == "" ? "" : ": " + whom)}.\n<alpha=#90>Which cloud got how much is judged."
                    : upright ? $"Which loans and new shares came in {year} was not looked up." : "was not looked up."
            };
        }

        /// <summary>What is written out under the row of a class: what it owns stands in the row already, so only what else there is to say.</summary>
        string Row(ChainOwners.Part p) => p.To < 1 ? told.Today ? p.More : "" : ChainOwners.Nothing(p) ? p.Whole : told.Today && p.More != "" ? "This thread is theirs, " + p.More : "This thread is theirs.";

        /// <summary>A class, or on an upright screen a row, was touched: once more lets go of it.</summary>
        void Take(int k)
        {
            bool again = upright ? row == k && (k >= classes.Length || ChainRing.Part == k) : ChainRing.Part == k;
            row = k;
            FrontierState.Picked = again || k >= classes.Length ? ChainRingLayer.Whole : ChainRingLayer.PartPick(k);
        }

        /// <summary>From chain space to where the camera draws it this frame: some hundred places are asked for while it moves.</summary>
        Matrix4x4 drawn;

        /// <summary>Where a place of the chain lies on the canvas, from its upper left corner.</summary>
        Vector2 On(Vector3 chain)
        {
            Vector4 p = drawn * new Vector4(chain.x, chain.y, chain.z, 1);
            return p.w > 0 ? new Vector2((0.5f + 0.5f * p.x / p.w) * screen.x, (0.5f - 0.5f * p.y / p.w) * screen.y) : new Vector2(-9999, -9999);
        }

        void LateUpdate()
        {
            if (root == null || !root.IsLoaded || !ChainRoot.Ready) return;
            bool near = FrontierHud.Shown && FrontierMode.Now == Mode.Why && ChainRing.Near && ChainRing.Bead == null && ChainRing.Known && ChainState.Shock == null
                        && ChainRoot.Shown > 0.9f && !FrontierWalk.Running && !root.TourActive;
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            // a step back from one class lets go of all of it for a moment: the words stay
            away = near ? 0 : away + dt;
            bool here = near || open && away < 0.12f;
            // the words come when one has arrived
            bool still = !root.Rig.Flying && ChainState.Running01 > 0.98f && ChainState.Settled01 >= 1;
            wait = here && ChainState.Running01 > 0.98f ? still ? Mathf.Max(0, wait - dt) : Mathf.Min(wait, 0.2f) : 0.2f;
            if (here && !open) row = ChainRing.Part >= 0 ? ChainRing.Part : 3;
            open = here;
            fade.Show(here && wait <= 0);
            fade.Tick(dt);
            ChainRing.Worded = fade.Shown;
            ChainRing.Pointed = null;
            if (fade.Alpha <= 0 && !fade.Shown)
            {
                Array.Clear(ChainPlumesLayer.Words, 0, Clear);
                return;
            }

            if (told != ChainRing.Owners || upright != ScreenLayout.IsPortrait)
            {
                upright = ScreenLayout.IsPortrait;
                Tell();
            }

            Vector2 size = screen = canvasRect.rect.size;
            Camera cam = root.Rig.Cam;
            drawn = cam.projectionMatrix * cam.worldToCameraMatrix * ChainRoot.Transform.localToWorldMatrix;
            if (here && ChainRing.Part >= 0) row = ChainRing.Part;
            if (upright) Tall(size);
            else Wide(size);
            for (int i = 0; i < classes.Length; i++)
            {
                classes[i].Tick(dt, size);
                if (here && classes[i].Over) ChainRing.Pointed = told.Parts[i];
            }

            for (int i = 0; i < steer.Length; i++)
            {
                steer[i].Tick(dt, size);
                if (here && steer[i].Over) ChainRing.Pointed = told.Beads[i];
            }

            rises.Tick(dt, size);
            rains.Tick(dt, size);
        }

        /// <summary>Who of those who steer the pointer is on, by the light or by the name; -1: nobody.</summary>
        int Touched()
        {
            for (int i = 0; i < steer.Length; i++)
            {
                if (steer[i].Over) return i;
            }

            return FrontierPicks.Hovered?.Data is ChainNet.Holder h && told.BeadOf(h.id) is ChainOwners.Bead b ? b.Index : -1;
        }

        // ---- where the words stand

        /// <summary>A part of the screen by its edges: while the camera moves some ten thousand pairs of them are compared each frame.</summary>
        readonly struct Box
        {
            readonly float left, top, right, bottom;

            public Box(float left, float top, float right, float bottom) => (this.left, this.top, this.right, this.bottom) = (left, top, right, bottom);

            public Box(Rect r, float more = 0, float down = 0) : this(r.xMin - more, r.yMin - down, r.xMax + more, r.yMax + down) { }

            /// <summary>The same, broader to both sides.</summary>
            public Box Broader(float by) => new Box(left - by, top, right + by, bottom);

            /// <summary>How much of another it covers.</summary>
            public float Over(in Box o)
            {
                if (left >= o.right || right <= o.left || top >= o.bottom || bottom <= o.top) return 0;
                return ((right < o.right ? right : o.right) - (left > o.left ? left : o.left)) * ((bottom < o.bottom ? bottom : o.bottom) - (top > o.top ? top : o.top));
            }
        }

        /// <summary>
        /// What is taken on the screen: the interface, the ring, those who sit in it, and the words that stand already; and the crowns.
        /// </summary>
        readonly List<Box> taken = new List<Box>(), crowns = new List<Box>();

        /// <summary>Where those who steer sit on the screen, and how large each is there.</summary>
        readonly List<Vector3> seats = new List<Vector3>();

        /// <summary>By how much a name is nearer to its own than to any other, how far others keep off to its sides, and how far other words stay away from what is said of a class (canvas units).</summary>
        const float Nearer = 6, Sides = 16, Apart = 44;

        /// <summary>Where the ring lay, and the tip of its flame, when the words were last laid out: they are laid out again when that changes.</summary>
        (Vector2 rich, Vector2 side, Vector2 poor, Vector2 tip, Vector2 size, int part) seen;

        /// <summary>Whom the pointer was on then.</summary>
        int touched = -1;

        bool Moved(Vector2 size)
        {
            (Vector2 rich, Vector2 side, Vector2 poor, Vector2 tip, Vector2 size, int part) now =
                (On(ChainRing.At(0)), On(ChainRing.At(0.5f)), On(ChainRing.At(1)), On(ChainRing.At(0, 0, ChainRing.High)), size, ChainRing.Part);
            int on = Touched();
            if (on != touched) seen = default;
            touched = on;
            float by = (now.rich - seen.rich).sqrMagnitude + (now.side - seen.side).sqrMagnitude + (now.poor - seen.poor).sqrMagnitude + (now.tip - seen.tip).sqrMagnitude;
            if (by <= 1 && now.size == seen.size && now.part == seen.part) return false;
            seen = now;
            return true;
        }

        /// <summary>The best place found so far for the words that are being placed, how they are held there, and how much of the crowns they would cover.</summary>
        Rect best;
        Vector2 held;
        float covers = float.PositiveInfinity;

        /// <summary>Tries a place for some words, which may be the name of one who steers: true when nothing at all is there, so that no other need be tried.</summary>
        bool Free(Note n, Vector2 at, Vector2 hold, string says, float width, float type, int whose = -1)
        {
            Rect r = n.Where(at, hold, says, width, type);
            if (r.xMin < 10 || r.yMin < 50 || r.xMax > screen.x - 10 || r.yMax > screen.y - 24) return false;
            Box b = new Box(r);
            for (int i = taken.Count - 1; i >= 0; i--)
            {
                if (taken[i].Over(b) > 0) return false;
            }

            // on a narrow screen the third and the fourth are named under the ring, away from all of them
            if (whose >= 0 && !(upright && whose > 1) && !Theirs(r, whose)) return false;
            float on = 0;
            for (int i = 0; i < crowns.Count; i++) on += crowns[i].Over(b);
            if (on < covers) (best, held, covers) = (r, hold, on);
            return on <= 0;
        }

        /// <summary>Whoever reads a name takes it for that of the light next to it: a place nearer to another's, or right beside one, is none.</summary>
        bool Theirs(Rect r, int whose)
        {
            float Off(Vector3 seat)
            {
                float x = Mathf.Max(0, Mathf.Max(r.xMin - seat.x, seat.x - r.xMax)), y = Mathf.Max(0, Mathf.Max(r.yMin - seat.y, seat.y - r.yMax));
                return Mathf.Sqrt(x * x + y * y) - seat.z;
            }

            float own = Off(seats[whose]);
            for (int i = 0; i < seats.Count; i++)
            {
                if (i == whose) continue;
                Vector3 s = seats[i];
                if (Off(s) < own + Nearer || s.y > r.yMin && s.y < r.yMax && s.x > r.xMin - s.z - Sides && s.x < r.xMax + s.z + Sides) return false;
            }

            return true;
        }

        /// <summary>The words stand at the best place that was tried; not at all if there was none, or, when they need not be said, if they would lie on leaves.</summary>
        /// <param name="space">How far others stay above and below: two names close together would be read as one.</param>
        bool Stands(Note n, bool must, float space = 1)
        {
            bool stands = covers <= (must ? float.MaxValue : 0);
            covers = float.PositiveInfinity;
            if (!stands) return false;
            taken.Add(new Box(best, 6, space));
            n.Put(best, held);
            return true;
        }

        /// <summary>How thick the ring is at so many places all the way round.</summary>
        const int Round = 72;
        readonly float[] thick = new float[Round];

        /// <summary>The ring itself, the flame, and those who sit in it: no word stands on them.</summary>
        void Take()
        {
            (float left, float right) = (float.PositiveInfinity, float.NegativeInfinity);
            for (int k = 0; k < Round; k++)
            {
                Vector3 at = ChainRing.At(2f * k / Round - 1);
                float tall = thick[k] * ChainRing.Large;
                Vector2 low = On(at - new Vector3(0, 0.35f * tall, 0)), high = On(at + new Vector3(0, 1.6f * tall, 0));
                float r = 4 + 0.4f * Mathf.Abs(low.y - high.y);
                taken.Add(new Box(low.x - r, high.y - 3, low.x + r, low.y + 3));
                (left, right) = (Mathf.Min(left, low.x), Mathf.Max(right, low.x));
            }

            reach.x = 0.5f * (right - left);
            // the last grains of the flame fly higher than it stands
            Vector2 foot = On(ChainRing.At(0)), tip = On(ChainRing.At(0, 0, ChainRing.High));
            float wide = upright ? 8 : 18;
            taken.Add(new Box(foot.x - wide, tip.y - 0.2f * Mathf.Abs(foot.y - tip.y), foot.x + wide, foot.y + (upright ? 12 : 30)));
            seats.Clear();
            foreach (ChainOwners.Bead b in told.Beads)
            {
                Vector2 at = On(ChainRing.Seat(b));
                float r = Reach(b);
                taken.Add(new Box(at.x - r, at.y - r, at.x + r, at.y + r));
                seats.Add(new Vector3(at.x, at.y, r));
            }
        }

        /// <summary>The leaves of a crown on the screen: they lie on the upper part of it.</summary>
        Rect On(ChainForm.Body b) => On(b, On(b.At));

        Rect On(ChainForm.Body b, Vector2 p)
        {
            float unit = Mathf.Abs(On(b.At + Vector3.up).y - p.y), wide = b.Broad * unit, tall = b.Tall * unit;
            return new Rect(p.x - wide, p.y - tall, 2 * wide, 1.3f * tall);
        }

        /// <summary>The crowns that words round the ring could lie on; over the tip of a twig they may stand.</summary>
        void Crowns()
        {
            crowns.Clear();
            float deep = Mathf.Max(On(ChainRing.At(0)).y, On(ChainRing.At(1)).y) + Deep;
            foreach (ChainNet.Node n in ChainState.Net.Nodes)
            {
                if (!n.Here) continue;
                ChainForm.Body b = ChainForm.Now.Of(n);
                Vector2 p = On(b.At);
                if (p.y < -Deep || p.y > deep) continue;
                Rect r = On(b, p);
                if (r.width <= Tip) continue;
                crowns.Add(new Box(r, 5 + 0.04f * r.width, 3));
                // the stalks run together below the leaves
                if (r.width > Fan) crowns.Add(new Box(p.x - 0.25f * r.width, r.yMax, p.x + 0.25f * r.width, r.yMax + 0.3f * r.width));
            }
        }

        /// <summary>The screen, and the ring on it: its middle and half its breadth and height there.</summary>
        Vector2 screen, middle, reach;

        void Measure()
        {
            Vector2 rich = On(ChainRing.At(0)), poor = On(ChainRing.At(1));
            middle = 0.5f * (rich + poor);
            reach.y = 0.5f * Mathf.Abs(rich.y - poor.y);
        }

        /// <summary>Whether a place on the screen is inside the ring; one seen from its edge has no inside, and the names stand round it.</summary>
        bool Inside(Vector2 p)
        {
            Vector2 d = p - middle;
            return reach.y < 60 || d.x * d.x / (reach.x * reach.x) + d.y * d.y / (reach.y * reach.y) < 1;
        }

        /// <summary>Half the breadth of one who steers, on the screen.</summary>
        float Reach(ChainOwners.Bead b) => Vector2.Distance(On(ChainRing.Seat(b)), On(ChainRing.Seat(b, 0, b.Size * ChainRing.Large)));

        /// <summary>
        /// Beside what they speak of: the poorer half at the thread, which passes in front of whoever looks, the richest at the flame,
        /// the others between, to both sides; those who steer are named inside, as many as there is room for, the largest first.
        /// </summary>
        void Wide(Vector2 size)
        {
            ground.gameObject.SetActive(false);
            bool moves = Moved(size);
            if (!moves && !rested) return;
            taken.Clear();
            taken.Add(new Box(0, 0, 0.235f * size.x, 170));
            taken.Add(new Box(0, 0, size.x, 60));
            taken.Add(new Box(0.34f * size.x, size.y - 130, 0.73f * size.x, size.y));
            Take();
            Crowns();
            Measure();
            int part = ChainRing.Part, first = taken.Count;
            for (int i = 0; i < classes.Length; i++)
            {
                bool stands = Class(i);
                classes[i].Want = !stands ? 0 : part < 0 || part == i ? 1 : 0.45f;
                told.Parts[i].Named = stands;
            }

            // two blocks of words side by side would be read as one
            int words = taken.Count;
            for (int i = first; i < words; i++) taken.Add(taken[i].Broader(Apart));

            // what rises stands beside the crowns it comes from, what rains back on the other side
            Vector2 low = On(ChainRing.At(0, 0, -1.2f));
            bool right = ChainPlumesLayer.Risen.Count == 0 || On(ChainForm.Now.Of(ChainPlumesLayer.Risen[0]).At).x >= low.x;
            rises.Want = part < 0 && Side(rises, right ? 1 : -1, new Vector2(low.x, low.y + 60), reach.x + 66, 260) ? 1 : 0;
            rains.Want = part < 0 && Side(rains, right ? -1 : 1, new Vector2(low.x, low.y + 60), reach.x + 34, 250) ? 1 : 0;
            taken.RemoveRange(words, words - first);
            Names(part < 0 ? ChainOwners.Spoken : 0, HeadHand, moves);
            for (int i = 0; i < Clear; i++)
            {
                Note n = i < classes.Length ? classes[i] : i - classes.Length < steer.Length ? steer[i - classes.Length] : null;
                Rect r = n != null && n.Want > 0 ? n.Stands : default;
                ChainPlumesLayer.Words[i] = new Vector4(r.center.x / size.x, 1 - r.center.y / size.y, 0.5f * r.width / size.x, 0.5f * r.height / size.y);
            }
        }

        /// <summary>Behind so many of its words, the four classes and the names, nothing golden passes.</summary>
        const int Clear = 9;

        /// <summary>
        /// Words to one side of the tree, so far from its middle or a little further, and higher where leaves are; if they are everywhere
        /// there, to the other side, but well apart from what stands there: two blocks one under the other would be read as one.
        /// </summary>
        bool Side(Note n, int hand, Vector2 from, float far, float width)
        {
            for (int k = 0; k < 40; k++)
            {
                int way = k < 20 ? hand : -hand;
                if (Free(n, from + new Vector2(way * (far + 24 * (k % 4)), -60 * (k % 20 / 4)), new Vector2(way > 0 ? 0 : 1, 0), n.Whole, width, HeadSum)) break;
            }

            return Stands(n, true, 80);
        }

        /// <summary>
        /// Where along the ring a class may be named: the poorer half where the thread passes in front of whoever looks, or further along
        /// it, the next few to the right of the flame, the many after them to its left.
        /// </summary>
        static readonly float[] Thread = { 1, 0.95f, -0.95f, 0.90f, -0.90f, 0.82f, -0.82f, 0.74f, -0.74f, 0.66f, -0.66f }, Next = { 0.10f, 0.085f, 0.07f, 0.055f, 0.12f, 0.14f, 0.16f, 0.18f, 0.20f, 0.22f, 0.24f },
            Many = { -0.36f, -0.38f, -0.40f, -0.42f, -0.44f, -0.46f, -0.48f, -0.50f };

        /// <summary>The words of a class beside its stretch of the ring, whether one looks at that from below or from above.</summary>
        bool Class(int i)
        {
            ChainOwners.Part p = told.Parts[i];
            string says = ChainRing.Part == i ? p.Whole : p.Brief;
            if (i == 0)
            {
                // beside a low flame they stand over its tip, for the names of those who sit next to it need the room; where there is
                // none, further down, and then on its other side
                Vector2 tip = On(ChainRing.At(0, 0, ChainRing.High)), foot = On(ChainRing.At(0));
                float high = Mathf.Max(Mathf.Min(Mathf.Lerp(tip.y, foot.y, 0.08f), foot.y - 100), tip.y - 28), step = Mathf.Max(14, 0.12f * (foot.y - tip.y));
                for (int k = 0; k < 28; k++)
                {
                    int n = k % 14, hand = k < 14 ? 1 : -1;
                    if (Free(classes[i], new Vector2(tip.x + 26 * hand, high + step * (n < 6 ? -n : n - 5)), new Vector2(hand > 0 ? 0 : 1, 0.5f), says, 300, Head)) break;
                }

                return Stands(classes[i], true);
            }

            // outside the ring; if there is no room, or a crown in front of it, inside, where it is wide and dark
            bool thread = p.To >= 1, free = false;
            for (int side = 1; side >= -1 && !free; side -= 2)
            {
                if (side < 0 && covers < 0.15f * best.width * best.height) break;
                foreach (float place in thread ? Thread : i % 2 == 1 ? Next : Many)
                {
                    Vector2 at = On(ChainRing.At(place));
                    float way = at.y < middle.y ? -side : side, hand = thread && Mathf.Abs(place) > 0.86f ? 0 : Mathf.Sign(place);
                    for (int k = 0; k < (side > 0 ? 4 : 13) && !free; k++)
                    {
                        Vector2 off = new Vector2(side * hand * (4 + 3 * k), way * (thread ? 9 + 7 * k : 12 + 3 * k));
                        free = Free(classes[i], at + off, new Vector2(0.5f - 0.5f * side * hand, way < 0 ? 1 : 0), says, 300, Head);
                    }

                    if (free) break;
                }
            }

            return Stands(classes[i], true);
        }

        /// <summary>
        /// The places a name may have: inward beside it (0), over it, under it, over and inward, under and inward, outward beside it, over
        /// it and running outward (6), under it and running outward, under and outward, over it but more of it outward (9). In which order
        /// they are tried, by those next to the flame, and on a narrow screen, where the two next to the flame are named over them and the
        /// next two under the ring.
        /// </summary>
        static readonly int[] Far = { 0, 1, 2, 3, 4, 5, 6, 9 }, Close = { 1, 6, 9, 3, 0, 2, 4, 5 }, Over = { 1, 9, 6 }, Under = { 2, 7, 8 };

        /// <summary>
        /// The names of the largest who steer, each with what they do: inside the ring beside them, else over or under them; else nowhere.
        /// Whoever the pointer is on is named in any case, and whom that name covers steps back.
        /// </summary>
        void Names(int most, float type, bool moves)
        {
            rested = false;
            int before = taken.Count;
            for (int i = 0; i < steer.Length; i++)
            {
                Note n = steer[i];
                bool tried = i < most && (!moves || n.Rests-- <= 0), stands = tried && Name(i, type);
                if (tried) n.Rests = stands ? 0 : 5;
                else rested |= i < most;
                n.Want = !stands ? 0 : i == touched ? 1 : upright ? 0.85f : Quieter;
                told.Beads[i].Named = stands;
            }

            if (touched < 0 || most == 0 || steer[touched].Want > 0) return;
            taken.RemoveRange(before, taken.Count - before);
            if (!Name(touched, type)) return;
            steer[touched].Want = 1;
            told.Beads[touched].Named = true;
            Box over = new Box(steer[touched].Stands, 4, 2);
            for (int i = 0; i < steer.Length; i++)
            {
                if (i != touched && steer[i].Want > 0 && over.Over(new Box(steer[i].Stands)) > 0) steer[i].Want = 0;
            }
        }

        /// <summary>Some names were not tried when the words were last laid out: they are when the picture stands still.</summary>
        bool rested;

        bool Name(int i, float type)
        {
            ChainOwners.Bead b = told.Beads[i];
            Note n = steer[i];
            Vector2 at = On(ChainRing.Seat(b));
            float near = Reach(b) + 8, inward = b.Place < 0 ? 1 : -1;
            // next to the flame there is more room over them than beside them
            int[] ways = upright ? i < 2 ? Over : Under : Mathf.Abs(b.Place) < 0.22f ? Close : Far;
            int each = (upright ? 8 : 3) * ways.Length, all = n.Ways.Length * each;
            for (int k = -1; k < (upright ? 1 : 3) * all; k++)
            {
                // where it stood before is tried first; each time round it stands a little further off; then the same written otherwise;
                // then all of that once more with what they do in shorter lines, and at last the name alone
                int place = k < 0 ? n.Place : k, way = ways[place % ways.Length];
                float room = place < all ? 170 : 116;
                n.Name = n.Ways[place % all / each];
                float r = near + (upright ? 3 : 9) * (place % each / ways.Length);
                float side = way == 0 || way == 3 || way == 4 ? inward : way >= 5 && way < 9 ? -inward : 0;
                float down = way == 1 || way == 3 || way == 6 || way == 9 ? -1 : way == 2 || way == 4 || way == 7 || way == 8 ? 1 : 0;
                float off = down == 0 ? r : way == 6 || way == 7 ? -0.5f * r : 0.72f * r;
                Vector2 to = at + new Vector2(side * off, down * (side == 0 || way >= 6 ? r - 3 : 0.55f * r));
                Vector2 hold = new Vector2(way == 9 ? 0.5f + 0.25f * inward : side == 0 ? 0.5f : side > 0 ? 0 : 1, down == 0 ? 0.5f : down < 0 ? 1 : 0);
                string does = upright || place >= 2 * all ? null : n.Whole;
                if (!upright && !Inside(n.Where(to, hold, does, room, type).center) || !Free(n, to, hold, does, room, type, i)) continue;
                n.Place = place;
                break;
            }

            return Stands(n, false, upright ? 1 : 5);
        }

        /// <summary>One column under the ring; one row is written out.</summary>
        void Tall(Vector2 size)
        {
            float x = HudKit.PortraitMargin + 10, width = size.x - 2 * x, foot = size.y * 0.79f;
            float y = Mathf.Min(On(ChainRing.Middle - new Vector3(0, 1.75f, 0)).y, foot - 6 * RowTall - 56), top = y;
            for (int i = 0; i < classes.Length; i++)
            {
                y += classes[i].Row(x, y, width, row == i);
                classes[i].Want = row == i ? 1 : 0.8f;
            }

            y += 6;
            y += rises.Row(x, y, width, row == classes.Length);
            y += rains.Row(x, y, width, row == classes.Length + 1);
            rises.Want = row == classes.Length ? 1 : 0.8f;
            rains.Want = row == classes.Length + 1 ? 1 : 0.8f;
            bool moves = Moved(size);
            if (moves || rested)
            {
                taken.Clear();
                taken.Add(new Box(0, top - 6, size.x, size.y));
                Take();
                Crowns();
                Measure();
                Names(LargestTall, BodyTall, moves);
            }

            ground.gameObject.SetActive(true);
            HudKit.PlaceTopLeft(ground.rectTransform, -40, top - 26, new Vector2(size.x + 80, size.y - top + 80));
        }
    }
}
