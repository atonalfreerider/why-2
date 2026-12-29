using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The picture "Six months", the first word in the row under "What next" (order S34): what runs today and what stands still. At a
    /// glance fourteen lines run as roads of cut plates into the back of a head, where each stands at "today", and out of its forehead come
    /// their futures as loose shards. The groups lay their lines out in lanes; a line asked about stands alone, large, with what the same law
    /// said before; the dates of the half year are plates over their week; and the questions that end with yes or no are plates over their chance. This file holds what they share: the state, the
    /// stage, the pointer. Each picture has a file of its own; the words on the screen are <see cref="MonthsBar"/>'s, the card <see cref="MonthsCard"/>'s.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed partial class MonthsLayer : GraphLayer, INextView
    {
        /// <summary>The kinds of the picks made here: a line, a question.</summary>
        public const string Kind = "month-line", AskKind = "month-ask", DueKind = "month-date";

        /// <summary>The picture faces the viewer; so high is the screen in units of the stage.</summary>
        const float StageHigh = 6.6f;

        static readonly Vector3 Middle = new Vector3(0, 3.7f, 0);

        static readonly int ShowId = Shader.PropertyToID("_Show"), TimeId = Shader.PropertyToID("_T"), HotId = Shader.PropertyToID("_Hot"), UnitId = Shader.PropertyToID("_Unit"),
            OthersId = Shader.PropertyToID("_Others");

        /// <summary>After the river, whose stage this stands on, and after the others in the row: of all of them it is the one that is open first.</summary>
        public override int Order => 59;

        public override string[] Needs => Nothing;

        public override IEnumerable<string> RequiredTexts => new[] { MonthsBook.Path };

        /// <summary>What is seen: fourteen lines at a glance, a group in lanes, one line alone, the questions, the dates.</summary>
        internal enum Page { Glance, Lanes, One, Asks, Dates }

        /// <summary>A line, and where its road lies in the picture that is shown.</summary>
        internal sealed class Road
        {
            public MonthsBook.Line Data;
            public int Index, Tier;
            public Pick Pick, Found;

            /// <summary>What answers to the pointer: the road from its start to today, and the shards, in canvas units from the top left.</summary>
            public readonly List<Vector2> Way = new List<Vector2>(), Loose = new List<Vector2>();

            public bool Stands;
        }

        /// <summary>A question and its plate.</summary>
        internal sealed class Plate
        {
            public MonthsBook.Ask Data;
            public int Index, Tier;
            public Pick Pick, Found;
            public Vector2 At, Size;
            public bool Stands;
        }

        /// <summary>One word of the picture, over the place it names.</summary>
        internal struct Say
        {
            public string Text;
            public float Size, Wrap;
            public Color Tone;

            /// <summary>So large is its target, where that is more than its letters take; nought: as large as they are.</summary>
            public Vector2 Room;

            /// <summary>In canvas units from the top left; which point of its letters lies there (0 0 the lower left).</summary>
            public Vector2 At, Pivot;

            public TextAlignmentOptions Align;

            /// <summary>What it belongs to: it steps back while the pointer is on another; -1 to nothing.</summary>
            public int Id;

            /// <summary>1: it is there only while the pointer is on what it belongs to; 2: only while it is not; 3: as 2, and no <see cref="Tip"/> stands; 4: while no tip stands.</summary>
            public int When;

            public Action Act;
        }

        internal static MonthsLayer Now { get; private set; }

        /// <summary>It is what "What next" opens, and nobody has seen it yet: then the way there leads straight to it, from wherever.</summary>
        internal static bool Unseen => Now != null && !Now.seen && NextState.Picture == NextPicture.Months;

        internal MonthsBook Book { get; private set; }

        /// <summary>The words of the row over the pictures: at a glance, the groups, the dates, yes or no.</summary>
        internal string[] Groups { get; private set; }

        internal int Chosen { get; private set; }

        /// <summary>The word of the row that is lit: a question that was opened from the card of a line stands among the questions.</summary>
        internal int Lit => FrontierState.Picked != null ? PageOf(FrontierState.Picked.Data) : Chosen;

        /// <summary>The page of the row that something belongs to: a question and a date theirs, a line that of its group.</summary>
        int PageOf(object of) => of is Plate ? Groups.Length - 1 : of is Due ? Groups.Length - 2 : of is Road r ? Mathf.Max(0, Array.IndexOf(Groups, r.Data.group)) : Chosen;

        /// <summary>Words on a card that lead on: the page goes along, so that closing what was opened leaves one on it.</summary>
        internal void Lead(Pick to)
        {
            Chosen = PageOf(to.Data);
            sheet = to.Data is Road r ? SheetOf(r) : 0;
            FrontierState.Picked = to;
        }

        /// <summary>The sheet of its group on which a line stands.</summary>
        int SheetOf(Road r) => Chosen > 0 ? Array.FindAll(roads, x => x.Data.group == r.Data.group && x.Index < r.Index).Length / Most : 0;

        internal bool Open { get; private set; }

        /// <summary>How much of it is there, 0 to 1: it comes in once, and goes and comes again when another of its pictures is asked for.</summary>
        internal float Appear { get; private set; }

        float turn = 1;

        internal float Shown => Appear * turn;

        /// <summary>Seconds since the picture that is shown began to come.</summary>
        internal float Clock => time;

        /// <summary>Goes up when the words stand elsewhere or are others.</summary>
        internal int Version { get; private set; }

        internal readonly List<Say> Says = new List<Say>();

        /// <summary>What the pointer is on, by the number the facets and words carry; -1 nothing.</summary>
        internal int Hot { get; private set; } = -1;

        /// <summary>How much light the others keep while the pointer is on one.</summary>
        internal float Others { get; private set; } = 0.25f;

        /// <summary>The word whose name the pointer rests on: it lights what it belongs to.</summary>
        internal int Pointed = -1;

        /// <summary>Words that stand beside what the pointer is on: a point of a road, a question.</summary>
        internal Say Tip;

        internal int Tips { get; private set; }

        Road[] roads;
        Plate[] plates;
        Page page;
        Road one;
        int sheet, shownChosen, shownSheet;
        readonly ClockMesh mesh = new ClockMesh();
        Transform picture;
        Mesh cut;
        MeshRenderer body;
        Material look;
        MonthsCard card;
        float time, since, carded, cardTop, extra, walked, shownWas = -1, timeWas = -1, wasCarded = -1, wasTop = -1;
        int screen = -1, hot = -2;
        bool dirty = true, wasOpen, seen;

        static float Distance => StageHigh / (2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f));

        /// <summary>One canvas unit on the stage.</summary>
        static float Unit => StageHigh / Mathf.Max(1, UiFactory.CanvasSize.y);

        // ------------------------------------------------------------------ made once

        public override void Prepare(GraphContext ctx) => Book = MonthsBook.Load(ctx.Text(MonthsBook.Path));

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (Book == null || Book.lines.Length == 0 || NextStage.Transform == null || Shader.Find("Why/LwClock") == null) return;
            Groups = new string[Book.groups.Length + 3];
            Groups[0] = "At a glance";
            Array.Copy(Book.groups, 0, Groups, 1, Book.groups.Length);
            Groups[Groups.Length - 2] = "Dates";
            Groups[Groups.Length - 1] = "Yes or no";
            card = new MonthsCard();
            FrontierPicks.Clear(this);
            roads = new Road[Book.lines.Length];
            for (int i = 0; i < roads.Length; i++)
            {
                Road r = new Road { Data = Book.lines[i], Index = i, Tier = MonthsBook.Tier(Book.lines[i].made) };
                r.Pick = new Pick { Kind = Kind, Id = "month:" + r.Data.id, Name = r.Data.name, Data = r, Stand = () => World(Near(r)), Named = () => true, AtName = Nowhere };
                // found by its name it opens this picture first, from wherever one is
                r.Found = new Pick { Kind = Kind, Name = r.Data.name, Clicked = () => Go(r) };
                roads[i] = r;
                FrontierPicks.Add(this, r.Pick, 12, 0, float.PositiveInfinity, () => Open && r.Stands && NextStage.Alone, Mode.Next);
            }

            plates = new Plate[Book.asks.Length];
            for (int i = 0; i < plates.Length; i++)
            {
                Plate p = new Plate { Data = Book.asks[i], Index = i, Tier = MonthsBook.Tier(Book.asks[i].made) };
                p.Pick = new Pick
                {
                    Kind = AskKind, Id = "month:" + p.Data.id, Name = MonthsNumbers.Raised(Short(p.Data.text)), Data = p, Named = () => true, AtName = Nowhere,
                    // the pointer is on the plate, not near its middle: the plates are wide and low
                    Stand = () => World(Inside(p))
                };
                p.Found = new Pick { Kind = AskKind, Name = Short(p.Data.text), Also = p.Data.text, Clicked = () => Go(p) };
                plates[i] = p;
                FrontierPicks.Add(this, p.Pick, 3, 0, float.PositiveInfinity, () => Open && p.Stands && NextStage.Alone, Mode.Next);
            }

            dues = new Due[Book.dates.Length];
            for (int i = 0; i < dues.Length; i++)
            {
                Due d = new Due { Data = Book.dates[i], Index = i, Tier = MonthsBook.Tier(Book.dates[i].made) };
                d.Pick = new Pick { Kind = DueKind, Id = "month:" + d.Data.id, Name = d.Data.name, Data = d, Named = () => true, AtName = Nowhere, Stand = () => World(Inside(d)) };
                d.Found = new Pick { Kind = DueKind, Name = MonthsNumbers.WhenFirst(d.Data) + ": " + d.Data.name, Clicked = () => Go(d) };
                dues[i] = d;
                FrontierPicks.Add(this, d.Pick, 3, 0, float.PositiveInfinity, () => Open && d.Stands && NextStage.Alone, Mode.Next);
            }

            Now = this;
            NextPictures.Stand(NextPicture.Months, this);
            NextState.OpenPicture(NextPicture.Months);
            FrontierCards.Register(Kind, p => p.Data is Road r ? card.Line(Book, r) : null);
            FrontierCards.Register(AskKind, p => p.Data is Plate a ? card.Question(Book, a) : null);
            FrontierCards.Register(DueKind, p => p.Data is Due d ? card.Date(Book, d) : null);
            FrontierSearchables.Register("six months", () =>
            {
                Pick[] all = new Pick[roads.Length + dues.Length];
                for (int i = 0; i < all.Length; i++) all[i] = i < roads.Length ? roads[i].Found : dues[i - roads.Length].Found;
                return all;
            });
            FrontierSearchables.Register("yes or no", () => Array.ConvertAll(plates, p => p.Found));
            FrontierState.PickedChanged += Picked;
            Settings();
        }

        /// <summary>As much of a question as finds room in the path over the picture, and in the search, which writes every letter as it stands.</summary>
        static string Short(string text)
        {
            const int Most = 46;
            return text.Length <= Most ? text.TrimEnd('.') : text.Substring(0, text.LastIndexOf(' ', Most)).TrimEnd(',') + "\u2026";
        }

        /// <summary>What a list of pictures can ask for (Docs/FRONTIER.md).</summary>
        void Settings()
        {
            FrontierShots.Setting("months", v =>
            {
                int k = Array.FindIndex(Groups, g => g.Replace(' ', '-').ToLowerInvariant() == v);
                if (k < 0) Debug.LogError($"[Why] frontier shots: 'Six months' knows no '{v}'");
                else
                {
                    FrontierState.Picked = null;
                    Choose(k);
                }
            });
            FrontierShots.Setting("sheet", v => sheet = int.Parse(v, System.Globalization.CultureInfo.InvariantCulture) - 1);
            FrontierShots.Setting("trend", v =>
            {
                Road r = Array.Find(roads, x => x.Data.id == v);
                if (r == null && v != "none") Debug.LogError($"[Why] frontier shots: 'Six months' knows no line '{v}'");
                else FrontierState.Picked = r?.Pick;
            });
            FrontierShots.Setting("question", v =>
            {
                Plate p = Array.Find(plates, x => x.Data.id == v);
                if (p == null && v != "none") Debug.LogError($"[Why] frontier shots: 'Six months' knows no question '{v}'");
                else FrontierState.Picked = p?.Pick;
            });
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
            FrontierState.PickedChanged -= Picked;
            if (cut != null) Destroy(cut);
            if (look != null) Destroy(look);
        }

        /// <summary>The mesh, its material and the head: made when the picture is first opened.</summary>
        void Make()
        {
            picture = new GameObject("Six months").transform;
            picture.SetParent(NextStage.Transform, false);
            picture.localPosition = Middle;
            cut = new Mesh { name = "Six months", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            cut.MarkDynamic();
            look = new Material(Shader.Find("Why/LwClock")) { name = "Six months", renderQueue = 2110 };
            body = AddMesh("Roads", cut, look);
            body.transform.SetParent(picture, false);
            body.enabled = false;
            MakeHead();
        }

        // ------------------------------------------------------------------ the picture's face to the frame

        bool INextView.Ready => Now == this;
        string INextView.Word => "Six months";
        CameraPose INextView.Pose() => Pose();

        const string Head0 = "<b><cspace=-0.04em><color=#FFFFFF>", Head1 = "</color></cspace></b>";

        /// <summary>What the page that is asked for says at its top: white, and grey under it.</summary>
        string[] Title()
        {
            (Page page, Road one) = Wanted();
            // a line that stands alone says its own name: the answer of its group may be about another line
            if (page == Page.One) return OwnTitle(one);
            string key = page == Page.Asks ? Groups[Groups.Length - 1] : page == Page.Dates ? Groups[Groups.Length - 2] : Groups[Chosen];
            return Book.titles.TryGetValue(key, out string[] t) && t.Length > 1 ? t : NoTitle;
        }

        static readonly string[] NoTitle = { "", "" };

        readonly Dictionary<Road, string[]> own = new Dictionary<Road, string[]>();

        string[] OwnTitle(Road r)
        {
            if (!own.TryGetValue(r, out string[] t)) own[r] = t = new[] { r.Data.name + ".", "" };
            return t;
        }

        string[] titled;
        string sentence, score;

        string INextView.Sentence
        {
            get
            {
                Tells();
                return sentence;
            }
        }

        /// <summary>The grey line under the title. Once one is asked about, the path to it stands there.</summary>
        string INextView.Score
        {
            get
            {
                // upright the name of a date that is pointed at takes the place of the grey words
                if (Appear <= 0 || Its(FrontierState.Picked) || page == Page.Dates && ScreenLayout.IsPortrait && Tip.Text != null) return "";
                Tells();
                return score;
            }
        }

        void Tells()
        {
            string[] t = Title();
            if (t == titled) return;
            titled = t;
            sentence = Head0 + t[0] + Head1;
            score = (Book.trial ? "Trial numbers. " : "") + t[1];
        }

        /// <summary>The years of the lands: the year the river was left at stays as it was.</summary>
        (int first, int last) INextView.Years => (FrontierState.First, FrontierState.Last);

        int INextView.Pace => 1;
        bool INextView.OwnLine => true;

        /// <summary>The camera stands before the picture, or as good as: the first way there is a long swing that ends slowly.</summary>
        static bool Faces(CameraRig rig)
        {
            if (rig.XrOrigin != null) return !rig.Flying;
            CameraPose at = rig.Pose, to = Pose();
            return Mathf.Abs(Mathf.DeltaAngle(at.Yaw, to.Yaw)) + Mathf.Abs(at.Pitch - to.Pitch) < 6 && Mathf.Abs(at.Distance / to.Distance - 1) < 0.1f && (at.Target - to.Target).magnitude < 0.08f * to.Distance;
        }

        static CameraPose Pose() => new CameraPose { Target = NextStage.ToWorld(Middle), Yaw = 0, Pitch = 0, Distance = Distance };

        // ------------------------------------------------------------------ what one can do

        /// <summary>A pick that belongs to this picture: the river need not look for it, and no camera flies to it.</summary>
        public static bool Its(Pick p) => p != null && (p.Kind == Kind || p.Kind == AskKind || p.Kind == DueKind);

        internal Road RoadOf(string id) => Array.Find(roads, r => r.Data.id == id);

        internal Plate PlateOf(string id) => Array.Find(plates, p => p.Data.id == id);

        internal void Choose(int k)
        {
            if (k < 0 || k >= Groups.Length) return;
            if (FrontierState.Picked != null) FrontierState.Picked = null;
            Chosen = k;
            sheet = 0;
        }

        /// <summary>This picture has the screen, from wherever one is.</summary>
        static void Arrive()
        {
            FrontierMode.Now = Mode.Next;
            if (!FrontierRoot.Here) GraphRoot.Instance.Focus(GraphRoot.Frontier, 3f);
            NextState.OpenPicture(NextPicture.Months);
        }

        /// <summary>Opens this picture and one line in it.</summary>
        void Go(Road r)
        {
            Arrive();
            // its card closed, one stands in the group it belongs to
            Lead(r.Pick);
        }

        /// <summary>Opens this picture, its questions, and one of them.</summary>
        void Go(Plate p)
        {
            Arrive();
            (Chosen, sheet) = (Groups.Length - 1, 0);
            FrontierState.Picked = p.Pick;
        }

        /// <summary>What is asked for: a line that is picked stands alone, a question among the questions, else the group that is chosen.</summary>
        (Page page, Road one) Wanted()
        {
            object of = FrontierState.Picked?.Data;
            if (of is Road r) return (Page.One, r);
            if (of is Plate || !(of is Due) && Chosen == Groups.Length - 1) return (Page.Asks, null);
            if (of is Due || Chosen == Groups.Length - 2) return (Page.Dates, null);
            return (Chosen == 0 ? Page.Glance : Page.Lanes, null);
        }

        void Picked(Pick p)
        {
            Pointed = -1;
            // the plate that is asked about is cut larger; every other pick brings another picture
            if (page == Page.Asks || page == Page.Dates) dirty = true;
        }

        // ------------------------------------------------------------------ the pointer

        /// <summary>A point no screen shows: behind the eye. No line is drawn from the card, it would lie across the others.</summary>
        static (Vector3, Vector3) Nowhere()
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Vector3 behind = cam.transform.position - cam.transform.forward;
            return (behind, behind);
        }

        internal Vector3 World(Vector2 at) => picture != null ? picture.TransformPoint(mesh.Place(at.x, at.y)) : NextStage.ToWorld(Middle);

        Vector2 pointer;
        int pointerAt = -1;

        /// <summary>Where the pointer is on the picture, in canvas units from the top left.</summary>
        Vector2 Pointer()
        {
            if (pointerAt == Time.frameCount) return pointer;
            pointerAt = Time.frameCount;
            pointer = new Vector2(-4000, -4000);
            Camera cam = GraphRoot.Instance != null ? GraphRoot.Instance.Rig.Cam : null;
            UnityEngine.InputSystem.Pointer hand = UnityEngine.InputSystem.Pointer.current;
            if (cam == null || hand == null || picture == null) return pointer;
            Ray ray = cam.ScreenPointToRay(hand.position.ReadValue());
            if (!new Plane(picture.forward, picture.position).Raycast(ray, out float far)) return pointer;
            Vector3 at = picture.InverseTransformPoint(ray.GetPoint(far));
            Vector2 canvas = UiFactory.CanvasSize;
            return pointer = new Vector2(at.x / Unit + 0.5f * canvas.x, 0.5f * canvas.y - at.y / Unit);
        }

        /// <summary>The place of a road, or of its shards, that lies nearest to the pointer.</summary>
        Vector2 Near(Road r)
        {
            Vector2 p = Pointer(), best = new Vector2(-9000, -9000);
            float least = float.PositiveInfinity;
            for (int i = 0; i + 1 < r.Way.Count; i++)
            {
                Vector2 a = r.Way[i], ab = r.Way[i + 1] - a, q = a + Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)) * ab;
                float d = (q - p).sqrMagnitude;
                if (d < least) (least, best) = (d, q);
            }

            for (int i = 0; i < r.Loose.Count; i++)
            {
                float d = (r.Loose[i] - p).sqrMagnitude;
                if (d < least) (least, best) = (d, r.Loose[i]);
            }

            return best;
        }

        /// <summary>Where the pointer is while it is on the plate; else the plate's nearest edge.</summary>
        Vector2 Inside(Plate p)
        {
            Vector2 at = Pointer(), half = 0.5f * p.Size;
            return new Vector2(Mathf.Clamp(at.x, p.At.x - half.x, p.At.x + half.x), Mathf.Clamp(at.y, p.At.y - half.y, p.At.y + half.y));
        }

        // ------------------------------------------------------------------ a frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now != this || !NextStage.Ready) return;
            bool open = NextState.Picture == NextPicture.Months && NextStage.Shown > 0.002f;
            if (!open)
            {
                if (Open) Close();
                if (NextState.Picture != NextPicture.Months && Its(FrontierState.Picked)) FrontierState.Picked = null;
                return;
            }

            float dt = GraphTime.Delta;
            Open = true;
            bool here = FrontierMode.Now == Mode.Next && FrontierRoot.Here, still = Passage.Still;
            if (here) seen = true;
            (Page want, Road road) = Wanted();
            if (!wasOpen)
            {
                if (body == null) Make();
                wasOpen = true;
                since = time = 0;
                turn = 1;
                if (here) NextStage.Look(rig, Pose());
                (page, one, shownChosen, shownSheet) = (want, road, Chosen, sheet);
                dirty = true;
            }

            // the camera is there, and the words of what stood here before are gone, before the roads come
            since += dt;
            bool arrived = still || since >= 0.6f && (Faces(rig) || since > 5);
            // left for another place it goes at once: nothing of a page may fly past over the lands
            Appear = still ? here ? 1 : 0 : Mathf.MoveTowards(Appear, here && (arrived || Appear > 0) ? 1 : 0, dt / (here ? 0.3f : 0.2f));

            // another of its pictures: the one that is there goes, then the other comes
            bool other = want != page || road != one || Chosen != shownChosen && want != Page.One && want != Page.Asks && want != Page.Dates || sheet != shownSheet;
            turn = still ? 1 : Mathf.MoveTowards(turn, other ? 0 : 1, dt / (other ? 0.14f : 0.2f));
            if (other && (still || turn <= 0 || Appear <= 0))
            {
                (page, one, shownChosen, shownSheet) = (want, road, Chosen, sheet);
                time = 0;
                carded = (page == Page.Asks || page == Page.Dates) && FrontierState.Picked != null ? 1 : 0;
                dirty = true;
            }
            else if (!other) shownChosen = Chosen;

            time = Appear <= 0 ? 0 : still ? 100 : time + dt;

            // the questions step aside for the card; a line that stands alone has kept its place from the start
            Pick picked = Its(FrontierState.Picked) ? FrontierState.Picked : null;
            float to = picked != null && (page == Page.Asks || page == Page.Dates) ? 1 : 0;
            carded = still ? to : Mathf.MoveTowards(carded, to, dt / 0.45f);
            bool tall = ScreenLayout.IsPortrait;
            // upright the card comes up from below and grows when more is asked of it
            float top = FrontierCardPanel.Reaches;
            if (tall && picked != null && top > 0) cardTop = still || cardTop <= 0 ? top : Mathf.MoveTowards(cardTop, top, dt * 1600);
            if (picked == null && carded <= 0) cardTop = 0;
            float above = NextBar.RowExtra;
            if (screen != ScreenLayout.Version || above != extra || walked != FrontierWalk.Reaches) dirty = true;
            if (dirty || carded != wasCarded || cardTop != wasTop)
            {
                screen = ScreenLayout.Version;
                extra = above;
                walked = FrontierWalk.Reaches;
                wasCarded = carded;
                wasTop = cardTop;
                Build();
            }

            Draw();
        }

        void Draw()
        {
            // a line that stands alone is all there is: nothing steps back for it
            object on = FrontierPicks.Hovered?.Data;
            object held = FrontierState.Picked?.Data;
            int of = page == Page.One ? -1 : Pointed >= 0 ? Pointed : on is Road r ? r.Index : on is Plate p ? p.Index : on is Due d ? d.Index : held is Plate q ? q.Index : held is Due h ? h.Index : -1;
            if (page == Page.One) PointOf();
            float shown = Shown * Mathf.Clamp01(NextStage.Shown * NextStage.Shown);
            bool any = shown > 0.002f;
            if (body.enabled != any) body.enabled = any;
            if (of != hot)
            {
                Hot = hot = of;
                look.SetFloat(HotId, hot);
                if (page == Page.Asks) Ask(of);
                else if (page == Page.Dates) PointDate(of);
            }

            if (shown != shownWas)
            {
                shownWas = shown;
                look.SetFloat(ShowId, shown);
            }

            if (time != timeWas)
            {
                timeWas = time;
                look.SetFloat(TimeId, time);
            }

            DrawHead(any && page == Page.Glance, shown);
        }

        void Close()
        {
            Open = false;
            wasOpen = false;
            Pointed = -1;
            Appear = carded = cardTop = 0;
            turn = 1;
            if (body != null) body.enabled = false;
            DrawHead(false, 0);
            // the next time it opens at a glance
            Chosen = sheet = 0;
            Clear();
        }

        // ------------------------------------------------------------------ where everything stands

        void Clear()
        {
            foreach (Road r in roads)
            {
                r.Stands = false;
                r.Way.Clear();
                r.Loose.Clear();
            }

            foreach (Plate p in plates) p.Stands = false;
            foreach (Due d in dues) d.Stands = false;
        }

        /// <summary>Lays the picture out in canvas units (from the top left, 1080 high on a wide screen) and cuts it anew.</summary>
        void Build()
        {
            dirty = false;
            Version++;
            Vector2 canvas = UiFactory.CanvasSize;
            bool tall = ScreenLayout.IsPortrait;
            mesh.Begin(canvas, StageHigh);
            Says.Clear();
            Clear();
            Tell(default);
            hot = -2;
            look.SetFloat(UnitId, 0.5f * Unit);
            Others = page == Page.Glance ? 0.25f : page == Page.Asks || page == Page.Dates ? 0.45f : 0.4f;
            look.SetFloat(OthersId, Others);
            HudKit.SafeInsets(UiFactory.CanvasScale, out float below, out float above);
            // under the heading, over the groups and the row
            // upright the grey lines give way to the path once one is asked about
            // at a glance on a wide screen the second grey line needs air over the roads
            float top = tall ? (page == Page.One || (page == Page.Asks || page == Page.Dates) && Its(FrontierState.Picked) ? 198 : 224) + above : page == Page.Glance ? 184 : 166, foot = canvas.y - (tall ? 150 + below + extra + 34 : 176);
            // and under the words of who is shown around
            if (FrontierWalk.Reaches > 0) top = Mathf.Max(top, FrontierWalk.Reaches + (tall ? 12 : 16));
            switch (page)
            {
                case Page.Glance: Glance(canvas, tall, top, foot); break;
                case Page.Lanes: Lanes(canvas, tall, top, foot); break;
                case Page.One: One(canvas, tall, top, tall && cardTop > 0 ? Mathf.Min(foot, canvas.y - cardTop - 12) : foot); break;
                // upright its list may reach a little nearer to the row of pages
                case Page.Dates: Dates(canvas, tall, top, tall ? cardTop > 0 ? Mathf.Lerp(foot + 14, Mathf.Min(foot, canvas.y - cardTop - 12), carded) : foot + 14 : foot); break;
                default: Asks(canvas, tall, top, tall && cardTop > 0 ? Mathf.Lerp(foot, Mathf.Min(foot, canvas.y - cardTop - 12), carded) : foot); break;
            }

            mesh.Write(cut);
        }

        /// <summary>The words beside what the pointer is on; none while it has no text.</summary>
        void Tell(Say say)
        {
            if (say.Text == null && Tip.Text == null) return;
            Tip = say;
            Tips++;
        }
    }
}
