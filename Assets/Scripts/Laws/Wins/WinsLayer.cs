using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The picture "What holds", the word after "Six months" under "What next" (order S36): what is praised, and what holds. At a glance a
    /// sieve: every idea on why states, firms and persons win is a thin cut plate on the floor of its kind, in the room of how well it was
    /// tested; three stone gates part the rooms, the fallen lie broken at the foot of the first, and a head looks at what came through. The
    /// groups lay the ideas out in rows with their tests, "In times of change" says what one would do, "Who was right" those who foretell with
    /// their records. This file holds what they share: the state, the stage, the pointer. Each picture has a file of its own; the words on
    /// the screen are written by <see cref="WinsBar"/>, the card by <see cref="WinsCard"/>.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed partial class WinsLayer : GraphLayer, INextView, ITold
    {
        /// <summary>The kinds of the picks made here: an idea, somebody who foretells.</summary>
        public const string Kind = "holds-idea", VoiceKind = "holds-voice";

        /// <summary>The picture faces the viewer; so high is the screen in units of the stage.</summary>
        const float StageHigh = 6.6f;

        static readonly Vector3 Middle = new Vector3(0, 3.7f, 0);

        static readonly int ShowId = Shader.PropertyToID("_Show"), TimeId = Shader.PropertyToID("_T"), HotId = Shader.PropertyToID("_Hot"), UnitId = Shader.PropertyToID("_Unit"),
            OthersId = Shader.PropertyToID("_Others");

        /// <summary>After the river, whose stage this stands on, and before "Six months", which is the one that is open first.</summary>
        public override int Order => 58;

        public override string[] Needs => Nothing;

        public override IEnumerable<string> RequiredTexts => new[] { WinsBook.Path };

        internal enum Page { Glance, Rows, Change, Voices }

        /// <summary>An idea or somebody who foretells, and where it stands in the picture that is shown.</summary>
        internal sealed class Thing
        {
            public WinsBook.Idea Idea;
            public WinsBook.Voice Voice;
            public int Index;
            public Pick Pick, Found;
            public bool Stands;

            /// <summary>What answers to the pointer, in canvas units from the top left: all that lies so near to a line, or a whole row.</summary>
            public Vector2 A, B;

            public float Reach;
            public Rect Row;

            public string Name => Idea != null ? Idea.name : Voice.name;
        }

        internal static WinsLayer Now { get; private set; }

        internal WinsBook Book { get; private set; }

        public string[] Groups { get; private set; }

        int chosen;

        public int Lit => chosen;
        public bool Open { get; private set; }

        /// <summary>How much of it is there, 0 to 1: it comes in once, and goes and comes again when another of its pictures is asked for.</summary>
        public float Appear { get; private set; }

        float turn = 1;

        public float Shown => Appear * turn;
        public float Clock => time;
        public int Version { get; private set; }

        readonly List<MonthsLayer.Say> says = new List<MonthsLayer.Say>();

        List<MonthsLayer.Say> ITold.Says => says;
        public int Hot { get; private set; } = -1;
        public float Others => page == Page.Glance ? 0.3f : 0.45f;

        /// <summary>What the pointer rests on by its name: it lights what it belongs to.</summary>
        public int Pointed { get; set; } = -1;

        MonthsLayer.Say tip;

        MonthsLayer.Say ITold.Tip => tip;
        public int Tips { get; private set; }

        Thing[] things;
        Page page;

        /// <summary>Which sheet of the rows is asked for, and which of each kind in times of change; what is shown.</summary>
        int sheet, shownChosen, shownSheet;

        readonly int[] turned = new int[3];

        /// <summary>The first row that is shown, of the rows and of each kind in times of change; -1 before anything was laid out.</summary>
        int foremost = -1;

        readonly int[] foremostOf = { -1, -1, -1 };

        /// <summary>Upright, with the card of an idea up, the sieve gives way to the one room the idea stands in: its grade, else -1.</summary>
        int alone = -1;

        /// <summary>The columns begin with their first sheet when the page that is asked for comes.</summary>
        bool afresh;
        readonly ClockMesh mesh = new ClockMesh();
        Transform picture;
        Mesh cut;
        MeshRenderer body;
        Material look;
        WinsCard card;
        float time, since, carded, cardTop, extra, walked, shownWas = -1, timeWas = -1, wasCarded = -1, wasTop = -1;
        int screen = -1, hot = -2;
        bool dirty = true, wasOpen, reshaped;

        static float Distance => StageHigh / (2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f));

        /// <summary>One canvas unit on the stage.</summary>
        static float Unit => StageHigh / Mathf.Max(1, UiFactory.CanvasSize.y);

        // ------------------------------------------------------------------ made once

        public override void Prepare(GraphContext ctx) => Book = WinsBook.Load(ctx.Text(WinsBook.Path));

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (Book == null || Book.ideas.Length == 0 || NextStage.Transform == null || Shader.Find("Why/LwClock") == null) return;
            Groups = new string[Book.Kinds.Length + 3];
            Groups[0] = "At a glance";
            for (int k = 0; k < Book.Kinds.Length; k++) Groups[k + 1] = Book.kinds[Book.Kinds[k]];
            Groups[Groups.Length - 2] = "In times of change";
            Groups[Groups.Length - 1] = "Who was right";
            card = new WinsCard();
            FrontierPicks.Clear(this);
            things = new Thing[Book.ideas.Length + Book.voices.Length];
            for (int i = 0; i < things.Length; i++)
            {
                int own = i - Book.ideas.Length;
                Thing t = new Thing { Index = i, Idea = own < 0 ? Book.ideas[i] : null, Voice = own < 0 ? null : Book.voices[own] };
                string kind = own < 0 ? Kind : VoiceKind, id = "holds:" + (own < 0 ? t.Idea.id : t.Voice.id);
                t.Pick = new Pick { Kind = kind, Id = id, Name = t.Name, Data = t, Stand = () => World(Under(t)), Named = () => true, AtName = Nowhere };
                // found by its name, by how it is called elsewhere, by its subject or by whose it is, it opens this picture first, from wherever one is
                t.Found = new Pick { Kind = kind, Name = t.Name, Also = t.Idea?.Also, Clicked = () => Go(t) };
                things[i] = t;
                FrontierPicks.Add(this, t.Pick, 3, 0, float.PositiveInfinity, () => Open && t.Stands && NextStage.Alone, Mode.Next);
            }

            Now = this;
            NextPictures.Stand(NextPicture.Holds, this);
            FrontierCards.Register(Kind, p => p.Data is Thing t && t.Idea != null ? card.Of(Book, t.Idea) : null);
            FrontierCards.Register(VoiceKind, p => p.Data is Thing t && t.Voice != null ? card.Of(Book, t.Voice) : null);
            FrontierSearchables.Register("what holds", Ideas);
            FrontierSearchables.Register("who was right", () => Array.ConvertAll(Array.FindAll(things, t => t.Voice != null), t => t.Found));
            Settings();
        }

        /// <summary>The ideas by their names, and the pages by theirs.</summary>
        IEnumerable<Pick> Ideas()
        {
            for (int k = 1; k < Groups.Length; k++)
            {
                int to = k;
                if (k > Book.Kinds.Length) yield return new Pick { Kind = Kind, Name = Groups[k], Clicked = () => Go(to) };
            }

            yield return new Pick { Kind = Kind, Name = Name, Clicked = () => Go(0) };
            foreach (Thing t in things)
            {
                if (t.Idea != null) yield return t.Found;
            }
        }

        /// <summary>What a list of pictures can ask for (Docs/FRONTIER.md).</summary>
        void Settings()
        {
            FrontierShots.Setting("wins", v =>
            {
                int k = v == "at-a-glance" ? 0 : v == "change" ? Groups.Length - 2 : v == "record" ? Groups.Length - 1 : Array.FindIndex(Groups, g => g.ToLowerInvariant() == v);
                if (k < 0) Debug.LogError($"[Why] frontier shots: 'What holds' knows no '{v}'");
                else
                {
                    FrontierState.Picked = null;
                    Choose(k);
                }
            });
            FrontierShots.Setting("winsheet", v =>
            {
                sheet = Mathf.Max(0, int.Parse(v, System.Globalization.CultureInfo.InvariantCulture) - 1);
                for (int k = 0; k < turned.Length; k++) turned[k] = sheet;
                afresh = false;
                dirty = true;
            });
            FrontierShots.Setting("idea", v => Ask(v, true));
            FrontierShots.Setting("voice", v => Ask(v, false));
            FrontierShots.Setting("winscroll", v => card.Scroll(float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)));
        }

        void Ask(string id, bool idea)
        {
            Thing t = Array.Find(things, x => idea ? x.Idea?.id == id : x.Voice?.id == id);
            if (t == null && id != "none") Debug.LogError($"[Why] frontier shots: 'What holds' knows no '{id}'");
            else if (t == null) FrontierState.Picked = null;
            else Go(t);
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
            if (cut != null) Destroy(cut);
            if (look != null) Destroy(look);
            Unspark();
        }

        /// <summary>The mesh, its material and the head: made when the picture is first opened.</summary>
        void Make()
        {
            picture = new GameObject("What holds").transform;
            picture.SetParent(NextStage.Transform, false);
            picture.localPosition = Middle;
            cut = new Mesh { name = "What holds", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            cut.MarkDynamic();
            look = new Material(Shader.Find("Why/LwClock")) { name = "What holds", renderQueue = 2110 };
            body = AddMesh("Plates", cut, look);
            body.transform.SetParent(picture, false);
            body.enabled = false;
            MakeHead();
        }

        // ------------------------------------------------------------------ the picture's face to the frame

        const string Name = "What holds", Head0 = "<b><cspace=-0.04em><color=#FFFFFF>", Head1 = "</color></cspace></b>";

        bool INextView.Ready => Now == this;
        string INextView.Word => Name;
        CameraPose INextView.Pose() => Pose();

        const string Praised = Head0 + "What is praised, and what holds." + Head1, Changing = Head0 + "In times of change." + Head1, Right = Head0 + "Who was right." + Head1;

        string INextView.Sentence => Wanted() switch { Page.Change => Changing, Page.Voices => Right, _ => Praised };

        string score;
        Page scored = (Page)(-1);
        bool scoredTall;

        /// <summary>The grey line under the title. Once one is asked about, the path to it stands there.</summary>
        string INextView.Score
        {
            get
            {
                if (Appear <= 0 || Its(FrontierState.Picked)) return "";
                Page now = Wanted();
                bool tall = ScreenLayout.IsPortrait;
                if (now == scored && tall == scoredTall) return score;
                (scored, scoredTall) = (now, tall);
                // one line on a wide screen, for the words of the rooms stand close under it, and two upright
                return score = now switch
                {
                    Page.Glance => "Of " + Book.ideas.Length + " ideas on why states, firms and persons win, " + Many(0) + " are well tested. Some of the best known fell.",
                    Page.Rows => tall ? "White plates are tests that speak for the idea, dark ones against it. The word at the right was judged from them."
                        : "Each plate is a test, the oldest first. White speaks for the idea, dark against it. The word at the right was judged from them, not counted.",
                    Page.Change => "What one would do while techniques, markets and rules change. The whiter, the better tested.",
                    _ => Book.voices.Length + " who foretell. Each plate is one check of their record, hollow where they made it themselves."
                };
            }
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
        public static bool Its(Pick p) => p != null && (p.Kind == Kind || p.Kind == VoiceKind);

        public void Choose(int k)
        {
            if (k < 0 || k >= Groups.Length) return;
            if (FrontierState.Picked != null) FrontierState.Picked = null;
            chosen = k;
            sheet = 0;
            // the page that is still there goes as it stands; only one that stays is laid out anew here
            afresh = k != shownChosen;
            if (afresh) return;
            Array.Clear(turned, 0, turned.Length);
            dirty = true;
        }

        /// <summary>Opens this picture at one of its pages.</summary>
        void Go(int k)
        {
            FrontierMode.Now = Mode.Next;
            if (!FrontierRoot.Here) GraphRoot.Instance.Focus(GraphRoot.Frontier, 3f);
            NextState.OpenPicture(NextPicture.Holds);
            if (chosen != k) Choose(k);
        }

        /// <summary>Opens this picture and one idea or voice in it, on the page one is on where that shows it.</summary>
        void Go(Thing t)
        {
            bool open = Open && NextState.Picture == NextPicture.Holds, voices = chosen == Groups.Length - 1;
            Go(t.Voice != null ? Groups.Length - 1 : open && !voices && (chosen == 0 || t.Stands) ? chosen : 0);
            if (t.Voice != null) sheet = SheetOf(t);
            FrontierState.Picked = t.Pick;
        }

        Page Wanted() => chosen == 0 ? Page.Glance : chosen == Groups.Length - 1 ? Page.Voices : chosen == Groups.Length - 2 ? Page.Change : Page.Rows;

        // ------------------------------------------------------------------ the pointer

        /// <summary>A point no screen shows: behind the eye. No line is drawn from the card, it would lie across the others.</summary>
        static (Vector3, Vector3) Nowhere()
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Vector3 behind = cam.transform.position - cam.transform.forward;
            return (behind, behind);
        }

        static readonly Vector2 Away = new Vector2(-9000, -9000);

        public Vector3 World(Vector2 at) => picture != null ? picture.TransformPoint(mesh.Place(at.x, at.y)) : NextStage.ToWorld(Middle);

        Vector2 pointer, rests;
        Pick askedAt;
        int pointerAt = -1, over = -1;

        /// <summary>Where the pointer is on the picture, in canvas units from the top left; and, once a frame, what lies under it.</summary>
        Vector2 Pointer()
        {
            if (pointerAt == Time.frameCount) return pointer;
            pointerAt = Time.frameCount;
            pointer = new Vector2(-4000, -4000);
            over = -1;
            Camera cam = GraphRoot.Instance != null ? GraphRoot.Instance.Rig.Cam : null;
            UnityEngine.InputSystem.Pointer hand = UnityEngine.InputSystem.Pointer.current;
            if (cam == null || hand == null || picture == null) return pointer;
            Vector2 on = hand.position.ReadValue();
            if (FrontierState.Picked != askedAt)
            {
                askedAt = FrontierState.Picked;
                rests = on;
            }

            // the picture steps aside for a card: what then comes to lie under a pointer that rests is not pointed at
            if (askedAt != null && (on - rests).sqrMagnitude < 16) return pointer;
            Ray ray = cam.ScreenPointToRay(on);
            if (!new Plane(picture.forward, picture.position).Raycast(ray, out float far)) return pointer;
            Vector3 at = picture.InverseTransformPoint(ray.GetPoint(far));
            Vector2 canvas = UiFactory.CanvasSize;
            pointer = new Vector2(at.x / Unit + 0.5f * canvas.x, 0.5f * canvas.y - at.y / Unit);
            float best = 1;
            foreach (Thing t in things)
            {
                if (!t.Stands) continue;
                float d = t.Row.width > 0 ? t.Row.Contains(pointer) ? 0 : 1 : Off(pointer, t.A, t.B) / t.Reach;
                if (d < best) (best, over) = (d, t.Index);
            }

            return pointer;
        }

        /// <summary>A pick stands where the pointer is if the pointer is on it, or else where nothing reaches it: thin plates stand too close for a point each.</summary>
        Vector2 Under(Thing t)
        {
            Vector2 at = Pointer();
            return over == t.Index ? at : Away;
        }

        /// <summary>How far a point lies from a line between two.</summary>
        static float Off(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            return (a + Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)) * ab - p).magnitude;
        }

        // ------------------------------------------------------------------ a frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now != this || !NextStage.Ready) return;
            if (NextState.Picture != NextPicture.Holds || NextStage.Shown <= 0.002f)
            {
                if (Open) Close();
                if (NextState.Picture != NextPicture.Holds && Its(FrontierState.Picked)) FrontierState.Picked = null;
                return;
            }

            float dt = GraphTime.Delta;
            Open = true;
            bool here = FrontierMode.Now == Mode.Next && FrontierRoot.Here, still = Passage.Still;
            Page want = Wanted();
            if (!wasOpen)
            {
                if (body == null) Make();
                wasOpen = true;
                since = time = 0;
                turn = 1;
                if (here) NextStage.Look(rig, Pose());
                (page, shownChosen, shownSheet, afresh) = (want, chosen, sheet, false);
                dirty = true;
            }

            // the camera is there, and the words of what stood here before are gone, before the plates come
            since += dt;
            bool arrived = still || since >= 0.6f && (Faces(rig) || since > 5);
            // left for another place it goes at once: nothing of a page may fly past over the lands
            Appear = still ? here ? 1 : 0 : Mathf.MoveTowards(Appear, here && (arrived || Appear > 0) ? 1 : 0, dt / (here ? 0.3f : 0.2f));

            // another of its pictures: the one that is there goes, then the other comes
            int room = want == Page.Glance && ScreenLayout.IsPortrait && FrontierState.Picked?.Data is Thing { Idea: not null } of ? Book.Grade(of.Idea) : -1;
            bool anew = chosen != shownChosen || sheet != shownSheet, other = anew || room != alone;
            turn = still ? 1 : Mathf.MoveTowards(turn, other ? 0 : 1, dt / (other ? 0.14f : 0.2f));
            if (other && (still || turn <= 0 || Appear <= 0))
            {
                if (afresh) Array.Clear(turned, 0, turned.Length);
                afresh = false;
                if (anew) (foremost, foremostOf[0], foremostOf[1], foremostOf[2]) = (-1, -1, -1, -1);
                (page, shownChosen, shownSheet, alone) = (want, chosen, sheet, room);
                // from the sieve to one of its rooms and back nothing is built up again
                if (anew) time = 0;
                carded = Its(FrontierState.Picked) ? 1 : 0;
                dirty = true;
            }

            time = Appear <= 0 ? 0 : still ? 100 : time + dt;

            // the picture steps aside for the card
            Pick picked = Its(FrontierState.Picked) ? FrontierState.Picked : null;
            carded = still ? picked != null ? 1 : 0 : Mathf.MoveTowards(carded, picked != null ? 1 : 0, dt / 0.45f);
            // upright the card comes up from below
            float top = FrontierCardPanel.Reaches;
            if (ScreenLayout.IsPortrait && picked != null && top > 0) cardTop = still || cardTop <= 0 ? top : Mathf.MoveTowards(cardTop, top, dt * 1600);
            if (picked == null && carded <= 0) cardTop = 0;
            float above = NextBar.RowExtra;
            if (screen != ScreenLayout.Version || above != extra) dirty = reshaped = true;
            if (walked != FrontierWalk.Reaches) dirty = true;
            if (dirty || carded != wasCarded || cardTop != wasTop)
            {
                screen = ScreenLayout.Version;
                extra = above;
                wasCarded = carded;
                wasTop = cardTop;
                walked = FrontierWalk.Reaches;
                Build();
            }

            Draw();
        }

        void Draw()
        {
            int of = Pointed >= 0 ? Pointed : FrontierPicks.Hovered?.Data is Thing on ? on.Index : FrontierState.Picked?.Data is Thing asked ? asked.Index : -1;
            float shown = Shown * Mathf.Clamp01(NextStage.Shown * NextStage.Shown);
            bool any = shown > 0.002f;
            if (body.enabled != any) body.enabled = any;
            if (of != hot)
            {
                Hot = hot = of;
                look.SetFloat(HotId, hot);
                Named(of >= 0 && FrontierState.Picked?.Data != things[of] ? things[of] : null);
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
            chosen = sheet = 0;
            alone = foremost = foremostOf[0] = foremostOf[1] = foremostOf[2] = -1;
            Array.Clear(turned, 0, turned.Length);
            foreach (Thing t in things) t.Stands = false;
        }

        // ------------------------------------------------------------------ where everything stands

        /// <summary>Lays the picture out in canvas units (from the top left, 1080 high on a wide screen) and cuts it anew.</summary>
        void Build()
        {
            dirty = false;
            Version++;
            Vector2 canvas = UiFactory.CanvasSize;
            bool tall = ScreenLayout.IsPortrait, asked = Its(FrontierState.Picked);
            mesh.Begin(canvas, StageHigh);
            says.Clear();
            fourteen.Clear();
            Array.Fill(roomSay, -1);
            foreach (Thing t in things)
            {
                t.Stands = false;
                t.Row = default;
            }

            Tell(default);
            hot = -2;
            look.SetFloat(UnitId, 0.5f * Unit);
            look.SetFloat(OthersId, Others);
            float e = carded * carded * (3 - 2 * carded);
            Rect free = Free(tall), room = free;
            if (!tall) room.width -= e * (card.Wide + 34);
            else
            {
                // the grey lines give way to the path once one is asked about, and the card comes up from below
                if (asked) room.yMin -= 26;
                if (cardTop > 0) room.yMax = Mathf.Lerp(room.yMax, Mathf.Min(room.yMax, canvas.y - cardTop - 12), carded);
            }

            switch (page)
            {
                case Page.Glance when tall && alone >= 0: RoomUpright(room, alone); break;
                case Page.Glance: Glance(tall ? free : room, tall, e); break;
                case Page.Rows: Rows(room, tall); break;
                case Page.Change: Change(room, tall); break;
                default: Voices(room, tall); break;
            }

            mesh.Write(cut);
            reshaped = false;
        }

        /// <summary>The room under the heading, over the groups and the row, while no card is up.</summary>
        Rect Free(bool tall)
        {
            Vector2 canvas = UiFactory.CanvasSize;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float below, out float above);
            float side = tall ? 14 : HudKit.Margin, top = tall ? 224 + above : 166, foot = canvas.y - (tall ? 150 + below + NextBar.RowExtra + 34 : 176);
            // under the words and the buttons of who is shown around
            if (FrontierWalk.Reaches > 0) top = Mathf.Max(top, FrontierWalk.Reaches + (tall ? 40 : 46));
            return new Rect(side, top, canvas.x - 2 * side, foot - top);
        }

        /// <summary>On a window that was turned another number of rows stands on a sheet: the one that is asked about, or else the first that was shown, stays there.</summary>
        int Kept(int at, int asked, int most, int first) => !reshaped ? at : asked >= 0 ? asked / most : first >= 0 ? first / most : at;

        /// <summary>The first that was shown stays the first as long as it is on the sheet: a window turned and turned back shows what it showed.</summary>
        static int Held(int first, int begin, int many) => first >= begin && first < begin + many ? first : begin;

        /// <summary>This sheet is shown now, and unless another was asked for meanwhile it is the one that is asked for.</summary>
        void Turned(int at)
        {
            if (chosen == shownChosen && sheet == shownSheet) sheet = at;
            shownSheet = at;
        }

        /// <summary>The words beside what the pointer is on; none while it has no text.</summary>
        void Tell(MonthsLayer.Say say)
        {
            if (say.Text == null && tip.Text == null) return;
            tip = say;
            Tips++;
        }
    }
}
