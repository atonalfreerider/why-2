using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The picture "What we said", the last word in the row under "What next" (order C; package D of S31): a wall of every
    /// forecast this project has locked. Each is one cut plate over the month in which it can be read, the plates of a month
    /// stacked. What has not been read is loose, hollow, and drifts by a hair; what has is solid with a white rim
    /// and stands left of the curtain of today, split only where the simple guess was nearer. Upright the years lie in rows,
    /// one below the other. The words are <see cref="SaidBar"/>'s, the card's rail is <see cref="SaidRail"/>'s.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class SaidLayer : GraphLayer, INextView
    {
        /// <summary>The kind of a pick made here.</summary>
        public const string Kind = "said";

        /// <summary>At most so many names stand at rest: the next to be read.</summary>
        internal const int MostNamed = 8;

        const int NamedUpright = 3;

        /// <summary>So long after the wall stands, untouched, the next to be read shows its card by itself, once.</summary>
        const float Offers = 6f;

        /// <summary>A group with no more plates than this is cut larger, each plate with its name.</summary>
        const int Few = 14;

        /// <summary>The picture faces the viewer; so high is the screen in units of the stage.</summary>
        const float StageHigh = 6.6f;

        static readonly Vector3 Middle = new Vector3(0, 3.7f, 0);

        static readonly int ShowId = Shader.PropertyToID("_Show"), TimeId = Shader.PropertyToID("_T"), HotId = Shader.PropertyToID("_Hot"), UnitId = Shader.PropertyToID("_Unit");

        /// <summary>After the river, whose stage this stands on.</summary>
        public override int Order => 58;

        public override string[] Needs => Nothing;

        public override IEnumerable<string> RequiredTexts => new[] { SaidBook.Path };

        /// <summary>One forecast and where its plate stands now.</summary>
        internal sealed class Item
        {
            public SaidBook.Plate Data;
            public int Index;

            /// <summary>Its middle in canvas units from the top left, its size; whether it is in the group shown.</summary>
            public Vector2 At, Size;

            public bool Stands;
            public Pick Pick;
        }

        /// <summary>A word that belongs to a place of the wall: a year, today, a span of years with nothing to read, the name of a plate.</summary>
        internal struct Mark
        {
            public string Text;
            public Vector2 At;
            public bool Quiet, Left;
        }

        internal static SaidLayer Now { get; private set; }

        internal SaidBook Book { get; private set; }

        /// <summary>The group shown; 0 is all of them.</summary>
        internal int Chosen { get; private set; }

        /// <summary>It is open and has the stage.</summary>
        internal bool Open { get; private set; }

        /// <summary>How much of it has come in, 0 to 1.</summary>
        internal float Appear { get; private set; }

        /// <summary>Goes up when the plates stand elsewhere, or others are shown.</summary>
        internal int Version { get; private set; }

        internal readonly List<Mark> Marks = new List<Mark>();

        /// <summary>The next to be read in the group shown, the words over them and the few words that stand for each.</summary>
        internal readonly List<Item> Next = new List<Item>();

        internal readonly List<string> NextNames = new List<string>();

        internal string NextHead { get; private set; } = "";

        /// <summary>
        /// Wide: the right end of the list of names, in canvas units from the top left, and whether the list stands up from
        /// there (from the ground, beside today) or hangs down (at the top right).
        /// </summary>
        internal Vector2 ListAt { get; private set; }

        internal bool ListStands { get; private set; }

        /// <summary>The plate whose name the pointer rests on in the list.</summary>
        internal Item Pointed;

        Item[] items;
        string sentence;
        readonly ClockMesh mesh = new ClockMesh();
        readonly List<Item> order = new List<Item>(), row = new List<Item>();
        SaidRail rail;
        Transform picture;
        Mesh cut;
        MeshRenderer wall;
        Material look;
        float time, since, idle, carded, cardTop, extra, shownWas = -1, timeWas = -1;
        Vector2 mouseWas, restsAt;
        bool slid;
        int screen = -1, hot = -2;
        float wasCarded = -1, wasTop = -1;

        /// <summary>The plates are to glide from where they stand to where they go.</summary>
        bool glide, dirty = true, wasOpen, offered;

        static float Distance => StageHigh / (2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f));

        // ------------------------------------------------------------------ made once

        public override void Prepare(GraphContext ctx) => Book = SaidBook.Load(ctx.Text(SaidBook.Path));

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (Book == null || Book.plates.Length == 0 || NextStage.Transform == null) return;
            if (Shader.Find("Why/LwClock") == null) return;
            rail = new SaidRail();
            Take(Book);
            Now = this;
            NextPictures.Stand(NextPicture.Said, this);
            FrontierCards.Register(Kind, p => p.Data is Item i ? Write(i) : null);
            FrontierState.PickedChanged += Picked;
            FrontierShots.Setting("said", v =>
            {
                int k = Array.FindIndex(Book.groups, g => g.id == v);
                if (k < 0) Debug.LogError($"[Why] frontier shots: nobody knows a group of forecasts '{v}'");
                else Choose(k);
            });
            FrontierShots.Setting("plate", v =>
            {
                offered = true;
                if (v == "none")
                {
                    FrontierState.Picked = null;
                    return;
                }

                Item it = Array.Find(items, x => x.Data.id == v);
                if (it == null) Debug.LogError($"[Why] frontier shots: nobody knows a forecast '{v}'");
                else
                {
                    if (!In(it)) Choose(0);
                    Build();
                    FrontierState.Picked = it.Pick;
                }
            });
            // made-up truths, to look at the picture as it will be once some are read (export.py --try): in a list of pictures only
            FrontierShots.Setting("truth", v =>
            {
                FrontierState.Picked = null;
                Book = SaidBook.Load(File.ReadAllText(v));
                Take(Book);
                dirty = true;
            });
        }

        /// <summary>The two lines over the wall, for the group shown.</summary>
        void Say()
        {
            SaidBook.Group g = Book.groups[Chosen];
            sentence = "<b><cspace=-0.04em><color=#FFFFFF>" + g.count + "</color></cspace></b>\n" + g.state;
        }

        void Take(SaidBook book)
        {
            Say();
            FrontierPicks.Clear(this);
            items = new Item[book.plates.Length];
            for (int i = 0; i < items.Length; i++)
            {
                SaidBook.Plate p = book.plates[i];
                Item it = new Item { Data = p, Index = i };
                it.Pick = new Pick
                {
                    Kind = Kind, Id = "said:" + p.id, Name = p.name,
                    Data = it, Stand = () => World(it.At), Reach = () => 0.75f * Mathf.Min(it.Size.x, it.Size.y + 2) * Unit,
                    // no line is drawn from the card: it would lie across other plates, and the plate itself stands out
                    AtName = () => (Behind(), Behind())
                };
                items[i] = it;
                // while the wall slides under a resting pointer, and until the pointer moves again, nothing is pointed at
                FrontierPicks.Add(this, it.Pick, 6, 0, float.PositiveInfinity, () => Open && it.Stands && !slid && NextStage.Alone, Mode.Next);
            }

            // bottom to top within a month: states, mind, life, matter; else as the files have them
            order.Clear();
            order.AddRange(items);
            order.Sort((a, b) => a.Data.month != b.Data.month ? a.Data.month.CompareTo(b.Data.month) : a.Data.tier != b.Data.tier ? b.Data.tier.CompareTo(a.Data.tier) : a.Index.CompareTo(b.Index));
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
            FrontierState.PickedChanged -= Picked;
            if (cut != null) Destroy(cut);
            if (look != null) Destroy(look);
        }

        /// <summary>The mesh and its material: made when the picture is first opened.</summary>
        void Make()
        {
            picture = new GameObject("What we said").transform;
            picture.SetParent(NextStage.Transform, false);
            picture.localPosition = Middle;
            cut = new Mesh { name = "What we said" };
            cut.MarkDynamic();
            look = new Material(Shader.Find("Why/LwClock")) { name = "What we said", renderQueue = 2110 };
            wall = AddMesh("Wall", cut, look);
            wall.transform.SetParent(picture, false);
            wall.enabled = false;
        }

        // ------------------------------------------------------------------ the picture's face to the frame

        bool INextView.Ready => Now == this;
        string INextView.Word => "What we said";
        CameraPose INextView.Pose() => Pose();
        string INextView.Sentence => sentence;
        // once one is asked about, the path to it stands where the line about them all stood
        string INextView.Score => Appear > 0 && FrontierState.Picked?.Kind != Kind ? Book.about : "";

        /// <summary>The years of the lands: the year the river was left at stays as it was.</summary>
        (int first, int last) INextView.Years => (FrontierState.First, FrontierState.Last);

        int INextView.Pace => 1;
        bool INextView.OwnLine => true;

        static CameraPose Pose() => new CameraPose { Target = NextStage.ToWorld(Middle), Yaw = 0, Pitch = 0, Distance = Distance };

        // ------------------------------------------------------------------ what one can do

        internal bool In(Item it) => Chosen == 0 || it.Data.group == Book.groups[Chosen].id;

        internal void Choose(int k)
        {
            if (k < 0 || k >= Book.groups.Length || k == Chosen) return;
            Chosen = k;
            Say();
            offered = true;
            if (FrontierState.Picked?.Data is Item it && !In(it)) FrontierState.Picked = null;
            glide = true;
            dirty = true;
        }

        void Picked(Pick p)
        {
            if (p?.Kind == Kind) offered = true;
            hot = -2;
            // the one asked about is cut larger
            dirty = true;
        }

        /// <summary>A point no screen shows: behind the eye.</summary>
        static Vector3 Behind()
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            return cam.transform.position - cam.transform.forward;
        }

        internal Vector3 World(Vector2 at) => picture != null ? picture.TransformPoint(mesh.Place(at.x, at.y)) : NextStage.ToWorld(Middle);

        static float Unit => StageHigh / Mathf.Max(1, UiFactory.CanvasSize.y);

        Card Write(Item it)
        {
            SaidBook.Plate p = it.Data;
            Card card = new Card
            {
                Title = p.name, Subtitle = "Locked " + p.locked + " \u00B7 read " + p.read, Text = p.ask, Accent = SaidRail.Ink(p.tier), Whole = true, Part = rail,
                Source = "Closes " + p.closes + ". Told by: " + p.who + "." + (p.note.Length > 0 ? "\n" + p.note : "")
            };
            rail.Show(p);
            return card;
        }

        // ------------------------------------------------------------------ a frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now != this || !NextStage.Ready) return;
            bool open = NextState.Picture == NextPicture.Said && NextStage.Shown > 0.002f;
            if (!open)
            {
                if (Open) Close();
                if (NextState.Picture != NextPicture.Said && FrontierState.Picked?.Kind == Kind) FrontierState.Picked = null;
                return;
            }

            float dt = GraphTime.Delta;
            Open = true;
            bool here = FrontierMode.Now == Mode.Next && FrontierRoot.Here, still = Passage.Still;
            if (!wasOpen)
            {
                if (wall == null) Make();
                wasOpen = true;
                since = time = idle = 0;
                if (here) NextStage.Look(rig, Pose());
                dirty = true;
                glide = false;
            }

            // the camera is there, and the words of what stood here before are gone, before the plates come
            since += dt;
            bool arrived = still || since >= 0.6f && !rig.Flying;
            Appear = still ? 1 : Mathf.MoveTowards(Appear, arrived || Appear > 0 ? 1 : 0, dt / 0.3f);
            if (Appear > 0) time = still ? 100 : time + dt;

            Item picked = FrontierState.Picked?.Data as Item;
            Mouse mouse = Mouse.current;
            Vector2 pointer = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool touched = (pointer - mouseWas).sqrMagnitude > 1 || mouse != null && (mouse.leftButton.isPressed || mouse.scroll.ReadValue().sqrMagnitude > 0)
                           || Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
            mouseWas = pointer;
            idle = touched ? 0 : idle + dt;
            Offer(here && picked == null && arrived);

            float to = picked != null ? 1 : 0;
            if (carded != to && !still) (slid, restsAt) = (true, pointer);
            else if (slid && (pointer - restsAt).sqrMagnitude > 16) slid = false;
            carded = still ? to : Mathf.MoveTowards(carded, to, dt / 0.45f);
            bool tall = ScreenLayout.IsPortrait;
            // upright the card comes up from below and grows when more is asked of it
            float top = FrontierCardPanel.Reaches;
            if (tall && picked != null && top > 0) cardTop = still || cardTop <= 0 ? top : Mathf.MoveTowards(cardTop, top, dt * 1600);
            if (carded <= 0 && picked == null) cardTop = 0;
            float above = NextBar.RowExtra;
            if (screen != ScreenLayout.Version || above != extra) dirty = true;
            if (dirty || carded != wasCarded || cardTop != wasTop)
            {
                screen = ScreenLayout.Version;
                extra = above;
                wasCarded = carded;
                wasTop = cardTop;
                Build();
            }

            Draw(picked);
        }

        /// <summary>Once, after the wall has stood untouched for a while, the next to be read opens its card by itself.</summary>
        void Offer(bool may)
        {
            if (offered) return;
            if (!may || FrontierWalk.Running || GraphRoot.Instance.TourActive || FrontierPicks.Hovered != null || Pointed != null || Next.Count == 0 || !NextStage.Alone) return;
            if (idle < Offers) return;
            offered = true;
            FrontierState.Picked = Next[0].Pick;
        }

        void Draw(Item picked)
        {
            int on = Pointed != null ? Pointed.Index : !slid && FrontierPicks.Hovered?.Data is Item h ? h.Index : picked != null ? picked.Index : -1;
            float shown = Appear * Mathf.Clamp01(NextStage.Shown * NextStage.Shown);
            bool seen = shown > 0.002f;
            if (wall.enabled != seen) wall.enabled = seen;
            if (on != hot)
            {
                hot = on;
                look.SetFloat(HotId, hot);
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
        }

        void Close()
        {
            Open = false;
            wasOpen = false;
            Pointed = null;
            Appear = carded = cardTop = 0;
            if (wall != null) wall.enabled = false;
            // the next time it opens on all of them
            Chosen = 0;
            slid = false;
            Say();
            foreach (Item it in items) it.Stands = false;
        }

        // ------------------------------------------------------------------ where each stands

        /// <summary>Lays the plates out in canvas units (from the top left, 1080 high on a wide screen) and cuts them anew.</summary>
        void Build()
        {
            if (wall == null) Make();
            dirty = false;
            Version++;
            Vector2 page = UiFactory.CanvasSize;
            bool tall = ScreenLayout.IsPortrait;
            mesh.Begin(page, StageHigh);
            Marks.Clear();
            look.SetFloat(UnitId, 0.5f * Unit);

            Item[] from = glide && items.Length > 0 ? items : null;
            Vector2[] was = null;
            if (from != null)
            {
                was = new Vector2[items.Length];
                for (int i = 0; i < items.Length; i++) was[i] = items[i].Stands ? items[i].At : new Vector2(float.NaN, 0);
            }

            foreach (Item it in items) it.Stands = false;
            float e = carded * carded * (3 - 2 * carded);
            Upcoming(tall);
            if (tall) Rows(page, e);
            else Wall(page, e);

            float t = time;
            Item picked = FrontierState.Picked?.Data as Item;
            foreach (Item it in order)
            {
                if (!it.Stands || it == picked) continue;
                Vector2 off = Vector2.zero;
                float at = -10, lasts = 0.5f;
                if (was != null)
                {
                    // from where it stood; one that was not there comes up out of the ground
                    off = float.IsNaN(was[it.Index].x) ? new Vector2(0, 26) : was[it.Index] - it.At;
                    at = t;
                    lasts = 0.6f;
                }
                else if (t < 2)
                {
                    off = new Vector2(0, 26);
                    at = 0.1f + 0.008f * (it.Data.month + 2) + (tall ? 0 : 0.002f * Mathf.Max(0, (page.y - 205 - it.At.y) / Mathf.Max(1, it.Size.y)));
                }

                Plate(it, off, at, lasts, Next.Contains(it) ? 1.55f : 1);
            }

            // the one asked about stands out of the wall, larger, with the white rim of what is looked at
            if (picked != null && picked.Stands) Plate(picked, Vector2.zero, -10, 0.5f, 1.6f, true);
            glide = false;
            mesh.Write(cut);
        }

        /// <summary>One plate. What is still to come is loose and hollow; what has been read is solid with a white rim, split where the simple guess was nearer.</summary>
        void Plate(Item it, Vector2 off, float at, float lasts, float light, bool asked = false)
        {
            SaidBook.Plate p = it.Data;
            bool read = p.came != null;
            ClockMesh.Style s = ClockMesh.Style.Of(p.tier, light * (read ? 1.4f : p.tier == ClockMesh.Steel ? 1.3f : 1.12f));
            s.Move = read ? ClockMesh.Move.Grow : ClockMesh.Move.Loose;
            s.Id = it.Index;
            s.At = at;
            s.Lasts = lasts;
            s.From = off;
            s.Edge = read || asked ? 1 : 0;
            Vector2 c = it.At, size = it.Size;
            if (asked)
            {
                size = new Vector2(Mathf.Max(16, 1.7f * size.x), Mathf.Max(13, 1.7f * size.y));
                s.Near = 10;
            }
            if (read && p.nearer == false)
            {
                Split(c, size, s);
                return;
            }

            if (size.y >= 8)
            {
                if (read) mesh.Plate(c, size.x, size.y, s);
                else mesh.Frame(c, size.x, size.y, Mathf.Max(1.3f, 0.15f * size.y), s);
                return;
            }

            if (!read) s.Bright *= 0.65f;
            Slice(c, size, s);
        }

        /// <summary>A plate cracked through: two pieces, the right one slipped down.</summary>
        void Split(Vector2 c, Vector2 size, in ClockMesh.Style s)
        {
            float x = 0.5f * size.x, y = 0.5f * size.y, gap = Mathf.Max(0.7f, 0.07f * size.x), slant = 0.3f * x, slip = Mathf.Max(1.2f, 0.13f * size.y);
            mesh.Quad(c + new Vector2(-x, -y), 0, c + new Vector2(slant - gap, -y), 0, c + new Vector2(-slant - gap, y), 1.5f, c + new Vector2(-x, y), 1.5f, true, true, true, true, s);
            Vector2 down = c + new Vector2(0, slip);
            mesh.Quad(down + new Vector2(slant + gap, -y), 0, down + new Vector2(x, -y), 0, down + new Vector2(x, y), 1.5f, down + new Vector2(-slant + gap, y), 1.5f, true, true, true, true, s);
        }

        /// <summary>A thin plate: its ends cut slantwise, its upper edge lit.</summary>
        void Slice(Vector2 c, Vector2 size, in ClockMesh.Style s)
        {
            float x = 0.5f * size.x, y = 0.5f * size.y, skew = Mathf.Min(1.6f, 0.2f * size.x);
            mesh.Quad(c + new Vector2(-x + skew, -y), 0, c + new Vector2(x, -y), 0, c + new Vector2(x - skew, y), 1.5f, c + new Vector2(-x, y), 1.5f, true, false, false, false, s);
        }

        void Curtain(Vector2 top, Vector2 foot)
        {
            ClockMesh.Style s = ClockMesh.Style.Of(ClockMesh.Steel, 1.7f);
            s.Move = ClockMesh.Move.Glint;
            const float Piece = 120;
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(top, foot) / Piece));
            for (int i = 0; i < n; i++) mesh.Plank(Vector2.Lerp(top, foot, i / (float)n), Vector2.Lerp(top, foot, (i + 0.985f) / n), 6, s);
        }

        /// <summary>
        /// Wide: one ground line, the years from left to right, over every month in which something can be read its plates in a
        /// stack. A stack is as many plates wide as it needs so that none is higher than the others may be; the stacks of one year
        /// move apart where they would touch, and stay within their year. Years with nothing to read share a short stretch.
        /// </summary>
        void Wall(Vector2 page, float e)
        {
            const float Side = 84, Ceiling = 215, Foot = 212, Apart = 2.5f, Beside = 262, Nothing = 9;
            int last = 0;
            foreach (Item it in items) last = Mathf.Max(last, it.Data.month);
            int end = (last / 12 + 1) * 12, start = Mathf.Min(-3, Book.asof - 2), years = end / 12;
            bool[] any = new bool[years];
            foreach (Item it in items) any[it.Data.month / 12] = true;
            // where each month begins, in months from January 2027
            float[] begins = new float[end + 1];
            List<(int from, int to)> spans = new List<(int, int)>();
            for (int y = 0; y < years; y = spans[spans.Count - 1].to + 1)
            {
                int to = y;
                while (!any[y] && to + 1 < years && !any[to + 1]) to++;
                spans.Add((y, to));
                float each = any[y] ? 1 : Nothing / (12 * (to - y + 1));
                for (int m = 12 * y; m < 12 * (to + 1); m++) begins[m + 1] = begins[m] + each;
            }

            // while nothing is read the names stand left of today, where one day what was read will lie
            float near = Book.asof < 0 ? Mathf.Lerp(Beside, Side, e) : Side;
            float right = page.x - Side - 440 * e, month = (right - near) / (begins[end] - start), ground = page.y - Foot, room = ground - 8 - Ceiling;
            float Edge(int m) => near + ((m < 0 ? m : begins[Mathf.Min(m, end)]) - start) * month;

            int[] count = new int[end];
            foreach (Item it in items)
            {
                if (In(it)) count[it.Data.month]++;
            }

            int shown = 0;
            foreach (int c in count) shown += c;
            bool few = shown <= Few;

            // the largest plates with which every year's stacks still fit into the year, and the lowest stacks that go with them
            float side = few ? 32 : 20;
            int rows;
            while (true)
            {
                int most = Mathf.FloorToInt(room / side);
                rows = 1;
                while (rows < most && !Fits(count, rows, side, 12 * month, Apart)) rows++;
                if (Fits(count, rows, side, 12 * month, Apart) || side <= 5) break;
                side -= 0.5f;
            }

            float[] left = new float[end], wide = new float[end];
            int[] cols = new int[end];
            for (int y = 0; y < years; y++)
            {
                // from the left each takes its place over its month, or the next free one; from the right they then give way to the year's end
                float free = Edge(12 * y) + 2;
                for (int m = 12 * y; m < 12 * y + 12; m++)
                {
                    if (count[m] == 0) continue;
                    cols[m] = (count[m] + rows - 1) / rows;
                    wide[m] = cols[m] * side;
                    left[m] = Mathf.Max(0.5f * (Edge(m) + Edge(m + 1) - wide[m]), free);
                    free = left[m] + wide[m] + Apart;
                }

                float most = Edge(12 * y + 12) - 2;
                for (int m = 12 * y + 11; m >= 12 * y; m--)
                {
                    if (count[m] == 0) continue;
                    left[m] = Mathf.Min(left[m], most - wide[m]);
                    most = left[m] - Apart;
                }
            }

            int k = 0, at = int.MinValue, first = Next.Count > 0 ? Next[0].Data.month : -1, others = 0;
            foreach (Item it in order)
            {
                if (!In(it)) continue;
                int m = it.Data.month;
                if (m != at)
                {
                    at = m;
                    k = 0;
                }

                int column = k % cols[m], level = k / cols[m];
                k++;
                if (m == first)
                {
                    // the named ones stand in the first column, from the ground up in the order of their names
                    int high = (count[m] + cols[m] - 1) / cols[m], named = Next.IndexOf(it), place = named >= 0 ? named : Next.Count + others++;
                    (column, level) = (place / high, place % high);
                }

                it.At = new Vector2(left[m] + (column + 0.5f) * side, ground - 8 - (level + 0.5f) * side);
                it.Size = new Vector2(side - Mathf.Max(1.3f, 0.14f * side), side - Mathf.Max(1.5f, 0.18f * side));
                it.Stands = true;
            }

            if (few) Name(page);

            float now = Edge(Book.asof + 1);
            ClockMesh.Style line = ClockMesh.Style.Of(ClockMesh.Steel, 1);
            line.Move = ClockMesh.Move.Glint;
            foreach ((int from, int to) in spans)
            {
                float a = Edge(12 * from), b = Edge(12 * to + 12);
                mesh.Plank(new Vector2(a + 3, ground), new Vector2(b - 3, ground), 6, line);
                Marks.Add(new Mark { Text = Years(from, to), At = new Vector2(0.5f * (a + b), ground + 24) });
                if (!any[from]) Marks.Add(new Mark { Text = "nothing to read", At = new Vector2(0.5f * (a + b), ground - 18), Quiet = true });
            }

            float top = ground - 440;
            Curtain(new Vector2(now, top), new Vector2(now, ground + 6));
            Marks.Add(new Mark { Text = "today", At = new Vector2(now, top - 14) });
            // the names: beside today and down to the ground; once something lies there, at the top right
            ListStands = Book.asof < 0;
            ListAt = ListStands ? new Vector2(now - 20, ground + 6) : new Vector2(page.x - HudKit.Margin, 208);
        }

        string Years(int from, int to) =>
            (Book.first + from).ToString(CultureInfo.InvariantCulture) + (to > from ? "\u2013" + ((Book.first + to) % 100).ToString("00", CultureInfo.InvariantCulture) : "");

        /// <summary>
        /// Where there are few plates each has its name over its stack. A name begins at its plate and runs to the right, and goes
        /// higher than every name whose hairline it would otherwise lie on: so no hairline crosses a word.
        /// </summary>
        void Name(Vector2 page)
        {
            const float Letter = 7.6f, High = 24;
            row.Clear();
            foreach (Item it in order)
            {
                if (it.Stands) row.Add(it);
            }

            // from the right: what a name may lie on is known by then; of one column the lowest plate first
            row.Sort((a, b) => a.At.x != b.At.x ? b.At.x.CompareTo(a.At.x) : b.At.y.CompareTo(a.At.y));
            List<(float x, float y)> placed = new List<(float, float)>();
            ClockMesh.Style hair = ClockMesh.Style.Of(ClockMesh.Steel, 0.8f);
            foreach (Item it in row)
            {
                // the top of its stack
                float top = it.At.y;
                foreach (Item other in row)
                {
                    if (other.Data.month == it.Data.month) top = Mathf.Min(top, other.At.y);
                }

                // just right of the hairline, so that one over the same column runs past it
                float wide = Letter * it.Data.name.Length, x = Mathf.Min(it.At.x + 4, page.x - 12 - wide);
                float low = top - 0.5f * it.Size.y - 18, y = low;
                foreach ((float left, float at) in placed)
                {
                    if (left < x + wide + 10) y = Mathf.Min(y, at - High);
                }

                placed.Add((x, y));
                if (y < low) mesh.Plank(new Vector2(it.At.x, top - 0.5f * it.Size.y - 2), new Vector2(it.At.x, y + 10), 1.6f, hair);
                Marks.Add(new Mark { Text = it.Data.name, At = new Vector2(x, y), Left = true });
            }
        }

        static bool Fits(int[] count, int rows, float side, float year, float apart)
        {
            for (int y = 0; y < count.Length; y += 12)
            {
                float need = 4 - apart;
                for (int m = y; m < y + 12; m++)
                {
                    if (count[m] > 0) need += (count[m] + rows - 1) / rows * side + apart;
                }

                if (need > year) return false;
            }

            return true;
        }

        /// <summary>Upright: the years lie in rows, one below the other, and in a row the months run from left to right. Years with nothing to read share a row.</summary>
        void Rows(Vector2 page, float e)
        {
            HudKit.SafeInsets(UiFactory.CanvasScale, out float below, out float above);
            const float Left = 62, Right = 14;
            float top = 240 + above, foot = page.y - (150 + below + extra + 100);
            if (e > 0 && cardTop > 0) foot = Mathf.Lerp(foot, Mathf.Min(foot, page.y - cardTop - 10), e);
            float room = Mathf.Max(80, foot - top), wide = page.x - Left - Right;

            int last = 0;
            foreach (Item it in items) last = Mathf.Max(last, it.Data.month);
            int years = last / 12 + 1;
            int[] count = new int[years];
            foreach (Item it in items)
            {
                if (In(it)) count[it.Data.month / 12]++;
            }

            int shown = 0;
            foreach (int c in count) shown += c;
            if (shown <= Few)
            {
                List(top, room);
                return;
            }

            // rows: a year with something in it, or a run of years with nothing
            List<(int from, int to)> lines = new List<(int, int)>();
            for (int y = 0; y < years; y++)
            {
                if (count[y] == 0 && lines.Count > 0 && count[lines[lines.Count - 1].from] == 0) lines[lines.Count - 1] = (lines[lines.Count - 1].from, y);
                else lines.Add((y, y));
            }

            // no plate under this pitch and no row lower than its year's word; where the card leaves too little room for all, the
            // years farthest from the one asked about step out
            const float Smallest = 11, Word = 18;
            int about = (FrontierState.Picked?.Data as Item)?.Data.month / 12 ?? 0;
            float head = Book.asof >= 0 ? 14 : 0, pitch = 17, high;
            while (true)
            {
                int cols = Mathf.FloorToInt(wide / pitch);
                high = 0;
                foreach ((int from, int _) in lines) high += Mathf.Max(Word, Mathf.Max(1, (count[from] + cols - 1) / cols) * pitch);
                if (high + 4 * (lines.Count - 1) <= room - head) break;
                if (pitch > Smallest) pitch -= 0.5f;
                else if (lines.Count <= 1) break;
                else if (about - lines[0].from > lines[lines.Count - 1].from - about) lines.RemoveAt(0);
                else lines.RemoveAt(lines.Count - 1);
            }

            float gap = lines.Count > 1 ? Mathf.Clamp((room - high - head) / (lines.Count - 1), 4, 22) : 0;
            float at = top;
            int per = Mathf.FloorToInt(wide / pitch);
            float size = pitch - Mathf.Max(1.4f, 0.18f * pitch);
            bool drawn = false;
            foreach ((int from, int to) in lines)
            {
                row.Clear();
                foreach (Item it in order)
                {
                    if (In(it) && it.Data.month / 12 == from) row.Add(it);
                }

                int tall = Mathf.Max(1, (row.Count + per - 1) / per);
                int read = 0;
                foreach (Item it in row)
                {
                    if (it.Data.month <= Book.asof) read++;
                }

                // today runs through this row: the plates behind it move aside, and its name has a line of its own
                bool here = !drawn && Book.asof >= 0 && Book.asof < (to + 1) * 12;
                int behind = Mathf.CeilToInt(read / (float)tall);
                if (here) at += 14;
                for (int i = 0; i < row.Count; i++)
                {
                    Item it = row[i];
                    int column = i / tall;
                    it.At = new Vector2(Left + (column + 0.5f) * pitch + (here && column >= behind ? 9 : 0), at + (i % tall + 0.5f) * pitch);
                    it.Size = new Vector2(size, size);
                    it.Stands = true;
                }

                Marks.Add(new Mark { Text = Years(from, to), At = new Vector2(14, at + 0.5f * tall * pitch), Left = true });
                if (row.Count == 0) Marks.Add(new Mark { Text = "nothing to read", At = new Vector2(Left + 24, at + 0.5f * pitch), Left = true, Quiet = true });
                // the curtain of today: over the first row while nothing is read, else behind the last that is
                if (!drawn && Book.asof < 0)
                {
                    // high enough that the plate asked about, cut larger, stays under it
                    Curtain(new Vector2(Left - 2, top - 13), new Vector2(page.x - Right, top - 13));
                    Marks.Add(new Mark { Text = "today", At = new Vector2(14, top - 13), Left = true });
                    drawn = true;
                }
                else if (here)
                {
                    float x = Left + behind * pitch + 4;
                    Curtain(new Vector2(x, at - 6), new Vector2(x, at + tall * pitch + 6));
                    Marks.Add(new Mark { Text = "today", At = new Vector2(x, at - 14) });
                    drawn = true;
                }

                at += Mathf.Max(Word, tall * pitch) + gap;
            }
        }

        /// <summary>Upright, where there are few plates: one under the other, each with its year before it and its name beside it.</summary>
        void List(float top, float room)
        {
            const float Left = 62;
            int plates = 0;
            foreach (Item it in order)
            {
                if (In(it)) plates++;
            }

            float High = Mathf.Clamp(room / Mathf.Max(1, plates), 19, 30);
            float at = top;
            int year = -1;
            foreach (Item it in order)
            {
                if (!In(it)) continue;
                int y = it.Data.month / 12;
                if (y != year) Marks.Add(new Mark { Text = Years(y, y), At = new Vector2(14, at + 0.5f * High), Left = true });
                year = y;
                it.At = new Vector2(Left + 9, at + 0.5f * High);
                it.Size = new Vector2(18, 18);
                it.Stands = true;
                Marks.Add(new Mark { Text = it.Data.name, At = new Vector2(Left + 26, at + 0.5f * High), Left = true });
                at += High;
            }

            Curtain(new Vector2(Left - 2, top - 13), new Vector2(UiFactory.CanvasSize.x - 14, top - 13));
            Marks.Add(new Mark { Text = "today", At = new Vector2(14, top - 13), Left = true });
        }

        /// <summary>The next to be read, and as few words for each as say which it is: what they all say stands once over them.</summary>
        void Upcoming(bool tall)
        {
            Next.Clear();
            NextNames.Clear();
            int most = tall ? NamedUpright : MostNamed;
            foreach (Item it in order)
            {
                if (In(it) && it.Data.came == null && (Next.Count == 0 || it.Data.month == Next[0].Data.month)) Next.Add(it);
            }

            // within one month as the files have them: the largest first
            Next.Sort((a, b) => a.Index.CompareTo(b.Index));
            if (Next.Count > most) Next.RemoveRange(most, Next.Count - most);
            // where every plate wears its name there is no list
            int shown = 0;
            foreach (Item it in order)
            {
                if (In(it)) shown++;
            }

            if (shown <= Few)
            {
                NextHead = "";
                return;
            }

            NextHead = Next.Count == 0 ? "" : "Next to be read, " + Next[0].Data.read;
            string tail = Next.Count > 1 ? Next[0].Data.name : "";
            foreach (Item it in Next) tail = Tail(tail, it.Data.name);
            foreach (Item it in Next) NextNames.Add(it.Data.name.Substring(0, it.Data.name.Length - tail.Length));
            // "among the richest, 2027": the year is said by the line above
            int comma = tail.LastIndexOf(',');
            if (tail.Length > 0) NextHead += "\n" + (comma > 0 ? tail.Substring(0, comma) : tail).Trim() + ":";
        }

        /// <summary>The words two names end on alike, with the blank before them; none where they are fewer than three.</summary>
        static string Tail(string a, string b)
        {
            int n = 0;
            while (n < a.Length && n < b.Length && a[a.Length - 1 - n] == b[b.Length - 1 - n]) n++;
            string tail = a.Substring(a.Length - n);
            int blank = tail.IndexOf(' ');
            tail = blank < 0 ? "" : tail.Substring(blank);
            int words = 0;
            foreach (char c in tail)
            {
                if (c == ' ') words++;
            }

            return words >= 3 && tail.Length < b.Length ? tail : "";
        }
    }
}
