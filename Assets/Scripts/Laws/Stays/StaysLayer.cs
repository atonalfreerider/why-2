using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Why.Frontier;

namespace Why.Laws
{
    /// <summary>
    /// "Who stays", a picture of "What next" (Docs/handoff/orders/S25, part C): a head for every leader, chief and richest
    /// person of the forecasts locked today (<see cref="LawDesk.Today"/>), each as solid as its chance to be there still at
    /// the date the line of time stands at. The large ones stand in front with their seat and their chance, the rest dim
    /// behind. The order is that of the last date and does not change while the line moves. The line, the three words over
    /// the row and the names are <see cref="StaysBar"/>'s; the card is <see cref="StaysCard"/>'s.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class StaysLayer : GraphLayer, INextView
    {
        /// <summary>The kind of a pick made here.</summary>
        public const string Kind = "stays";

        /// <summary>As many heads as one mesh of a group holds (LwStays.shader).</summary>
        const int Most = 48;

        /// <summary>Seconds after the picture has the screen before the line moves by itself, and for each step of it then.</summary>
        const float Waits = 2f, Step = 1.35f;

        /// <summary>Where the middle of the picture stands on the stage, and how far the eye is from it.</summary>
        const float Middle = 3.7f;

        static readonly int PlaceId = Shader.PropertyToID("_StPlace"), TurnId = Shader.PropertyToID("_StTurn"), TintId = Shader.PropertyToID("_StTint"),
            LightId = Shader.PropertyToID("_StLight");

        /// <summary>After the river, whose stage this stands on, and the next year.</summary>
        public override int Order => 58;

        /// <summary>One head: who, and where it stands.</summary>
        internal sealed class Seat
        {
            public TodayBook.Person Who;

            /// <summary>Its place in the uniforms of its group.</summary>
            public int Index;

            /// <summary>The seat's short name ("Brazil").</summary>
            public string Short;

            /// <summary>What stands under it at each date.</summary>
            public string[] Says;

            public Pick Pick;

            /// <summary>The foot of its neck on the stage, its height there, how it is turned; whether it is drawn at all.</summary>
            public Vector3 Foot;

            public float High, Yaw;
            public bool Stands;
        }

        internal sealed class Kin
        {
            public TodayBook.Group Data;

            /// <summary>In the order of the chance at the last date, the most solid first: the large ones, then the rest.</summary>
            public Seat[] Seats;

            public int Front;
            public Color Tier;
            public string Score;
            public MeshRenderer Heads;
            public readonly Vector4[] Place = new Vector4[Most], Turn = new Vector4[Most], Tint = new Vector4[Most];
            public float Alpha, Told = -1;
        }

        internal static StaysLayer Now { get; private set; }

        internal Kin[] Kins { get; private set; } = Array.Empty<Kin>();

        /// <summary>The group shown.</summary>
        internal int Chosen { get; private set; }


        /// <summary>Where the line of time stands: 0 today, 1 the first date after it, and so on; between two while it moves.</summary>
        internal float Pos { get; private set; }

        internal int Dates => Kins[Chosen].Data.dates.Length;

        /// <summary>The date nearest to where the line stands: the numbers are always one of the data's.</summary>
        internal int Date => Mathf.Clamp(Mathf.RoundToInt(Pos), 0, Dates - 1);

        /// <summary>It is open and has the stage.</summary>
        internal bool Open { get; private set; }

        /// <summary>How much of it has come in, 0 to 1.</summary>
        internal float Appear { get; private set; }

        /// <summary>Goes up when the heads stand elsewhere, or others are shown.</summary>
        internal int Version { get; private set; }

        /// <summary>The head the pointer rests on by its name.</summary>
        internal Seat Named;

        /// <summary>The distance of the eye at which the picture fills the screen as it is laid out.</summary>
        static float Distance => Middle / Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f);

        static readonly CultureInfo plain = CultureInfo.InvariantCulture;

        StaysMesh shape;
        Material solid, glass;
        MaterialPropertyBlock block;
        TodayBook book;
        float goal, waited, run = -1, carded, carding;
        bool auto, dragged, wasOpen, everOpen, dirty = true;
        int screen = -1, hovered = -1;

        // one head alone and large, with a chance told by a list of pictures
        Seat alone;
        float aloneAt;
        Pick picked;
        float pickedFor;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            book = LawDesk.Today;
            if (book == null || book.groups.Length == 0 || NextStage.Transform == null) return;
            shape = StaysMesh.Neutral();
            Shader shader = Shader.Find("Why/LwStays");
            if (shape == null || shader == null)
            {
                Debug.LogError("[Why] StaysLayer: no heads or no shader Why/LwStays");
                return;
            }

            solid = new Material(shader) { name = "Stays heads", renderQueue = 3100 };
            solid.SetFloat("_Part", 0);
            solid.SetFloat("_ZWrite", 1);
            glass = new Material(shader) { name = "Stays glass", renderQueue = 3101 };
            glass.SetFloat("_Part", 1);
            glass.SetFloat("_ZWrite", 0);
            block = new MaterialPropertyBlock();

            List<Kin> kins = new List<Kin>();
            foreach (TodayBook.Group g in book.groups)
            {
                Kin kin = Make(g);
                if (kin != null) kins.Add(kin);
            }

            Kins = kins.ToArray();
            if (Kins.Length == 0) return;
            Chosen = 0;
            Pos = goal = 0;
            auto = false;
            Now = this;
            NextPictures.Stand(NextPicture.Stays, this);
            FrontierCards.Register(Kind, p => p.Data is Seat s ? StaysCard.Write(book, KinOf(s), s) : null);
            FrontierState.PickedChanged += Picked;
            FrontierShots.Setting("stays", v =>
            {
                int k = Array.FindIndex(Kins, x => x.Data.id == v);
                if (k < 0) Debug.LogError($"[Why] frontier shots: nobody knows a group '{v}'");
                else Choose(k);
            });
            FrontierShots.Setting("date", v => Stand(float.Parse(v, NumberStyles.Float, plain)));
            FrontierShots.Setting("solo", v =>
            {
                string[] p = v.Split(',');
                alone = null;
                screen = -1;
                if (p.Length < 2) return;
                for (int k = 0; k < Kins.Length; k++)
                {
                    Seat s = Array.Find(Kins[k].Seats, x => x.Who.id == p[0]);
                    if (s == null) continue;
                    Choose(k);
                    alone = s;
                    aloneAt = float.Parse(p[1], NumberStyles.Float, plain);
                    return;
                }

                Debug.LogError($"[Why] frontier shots: nobody knows a head '{p[0]}'");
            });
            FrontierShots.Setting("head", v =>
            {
                if (v == "none")
                {
                    FrontierState.Picked = null;
                    return;
                }

                for (int k = 0; k < Kins.Length; k++)
                {
                    Seat s = Array.Find(Kins[k].Seats, x => x.Who.id == v);
                    if (s == null) continue;
                    Choose(k);
                    FrontierState.Picked = s.Pick;
                    return;
                }

                Debug.LogError($"[Why] frontier shots: nobody knows a head '{v}'");
            });
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
            FrontierState.PickedChanged -= Picked;
        }

        Kin KinOf(Seat s) => Array.Find(Kins, k => Array.IndexOf(k.Seats, s) >= 0);

        // ------------------------------------------------------------------ who is there

        static Color Light(Color shown) => Color.Lerp(shown, shown.linear, 0.6f);

        /// <summary>The steel of states, a little more blue than in words, so that a lit facet does not read as grey.</summary>
        static readonly Color Steel = Light(new Color(0.52f, 0.66f, 0.86f));

        Kin Make(TodayBook.Group g)
        {
            TodayBook.Person[] all = book.In(g);
            if (all.Length == 0 || g.dates.Length < 2) return null;
            if (all.Length > Most)
            {
                Debug.LogError($"[Why] StaysLayer: more than {Most} heads in '{g.id}', the rest are not shown");
                Array.Resize(ref all, Most);
            }

            int last = g.dates.Length - 2;
            float At(TodayBook.Person p) => p.chance.Length > last ? p.chance[last] : 0;
            Array.Sort(all, (a, b) =>
            {
                int front = b.front.CompareTo(a.front);
                if (front != 0) return front;
                int chance = At(b).CompareTo(At(a));
                if (chance != 0) return chance;
                int size = b.size.CompareTo(a.size);
                return size != 0 ? size : string.CompareOrdinal(a.id, b.id);
            });

            bool rich = g.id == "richest";
            Kin kin = new Kin
            {
                Data = g,
                Tier = g.steel ? Steel : rich ? Light(FrontierLaw.Capital) : PeoplesData.Blue,
                Score = (book.title + " " + g.counted).Trim() + "\n" + g.foot,
                Seats = new Seat[all.Length]
            };
            for (int i = 0; i < all.Length; i++)
            {
                TodayBook.Person p = all[i];
                Seat s = new Seat { Who = p, Index = i, Short = Short(p.seat), Says = new string[g.dates.Length] };
                // today everybody is there: it has no number, only what that means
                s.Says[0] = rich ? "among the ten" : "in office";
                for (int d = 1; d < g.dates.Length; d++)
                    s.Says[d] = d - 1 < p.chance.Length ? Mathf.RoundToInt(100 * p.chance[d - 1]).ToString(plain) + " in 100" : "";
                kin.Seats[i] = s;
                if (p.front) kin.Front++;
                s.Pick = new Pick
                {
                    Kind = Kind, Id = "stays:" + p.id, Name = p.name, Data = s, Stand = () => Heart(s), Reach = () => 0.45f * s.High,
                    Named = () => s.Who.front,
                    // no line is drawn to it: it would lie across other heads, and the head itself lights
                    AtName = () => (Behind(), Behind())
                };
                Seat seat = s;
                Kin own = kin;
                FrontierPicks.Add(this, s.Pick, 16, 0, float.PositiveInfinity, () => Open && Kins[Chosen] == own && seat.Stands && NextStage.Alone, Mode.Next);
            }

            return kin;
        }

        /// <summary>A point no screen shows: behind the eye.</summary>
        static Vector3 Behind()
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            return cam.transform.position - cam.transform.forward;
        }

        Vector3 Heart(Seat s) => NextStage.ToWorld(s.Foot + new Vector3(0, 0.55f * s.High, 0));

        /// <summary>"Leader of the United States" is "United States" under its head; "Chief of Alphabet (Google)" is "Alphabet".</summary>
        static string Short(string seat)
        {
            string s = seat;
            foreach (string before in new[] { "Leader of ", "Chief of " })
            {
                if (s.StartsWith(before, StringComparison.Ordinal)) s = s.Substring(before.Length);
            }

            if (s.StartsWith("the ", StringComparison.Ordinal)) s = s.Substring(4);
            int at = s.IndexOf(" of the richest", StringComparison.Ordinal);
            if (at > 0) s = s.Substring(0, at);
            at = s.IndexOf(" (", StringComparison.Ordinal);
            return at > 0 ? s.Substring(0, at) : s;
        }

        // ------------------------------------------------------------------ the picture's face to the frame

        bool INextView.Ready => Now == this;
        string INextView.Word => "Who stays";
        string INextView.Sentence => Kins[Chosen].Data.id == "richest" ? "Who will still be among the ten?" : "Who will still be in office?";
        string INextView.Score => Kins[Chosen].Score;

        /// <summary>The years of the lands: the year the river was left at stays as it was.</summary>
        (int first, int last) INextView.Years => (FrontierState.First, FrontierState.Last);

        int INextView.Pace => 1;
        bool INextView.OwnLine => true;

        CameraPose INextView.Pose() => Pose();

        static CameraPose Pose() => new CameraPose { Target = NextStage.ToWorld(new Vector3(0, Middle, 0)), Yaw = 0, Pitch = 0, Distance = Distance };

        // ------------------------------------------------------------------ what one can do

        internal void Choose(int k)
        {
            if (k < 0 || k >= Kins.Length || k == Chosen) return;
            // at the last date one stays at the last date, else at the same step
            bool atLast = Pos > Dates - 1.5f;
            int step = Date;
            Chosen = k;
            Pos = goal = atLast ? Dates - 1 : Mathf.Min(step, Dates - 1);
            run = -1;
            Named = null;
            if (FrontierState.Picked?.Kind == Kind) FrontierState.Picked = null;
            screen = -1;
            dirty = true;
        }

        /// <summary>The line is taken to a date; it moves there.</summary>
        internal void Go(int date)
        {
            auto = true;
            run = -1;
            dragged = false;
            goal = Mathf.Clamp(date, 0, Dates - 1);
        }

        /// <summary>The line is held by a hand, anywhere between two dates.</summary>
        internal void Drag(float pos)
        {
            auto = true;
            run = -1;
            dragged = true;
            goal = Mathf.Clamp(pos, 0, Dates - 1);
        }

        internal void Release()
        {
            if (!dragged) return;
            dragged = false;
            goal = Mathf.Round(goal);
        }

        /// <summary>The line is at a date at once (a list of pictures).</summary>
        void Stand(float date)
        {
            auto = true;
            run = -1;
            dragged = false;
            Pos = goal = Mathf.Clamp(date, 0, Dates - 1);
            dirty = true;
        }

        void Picked(Pick p)
        {
            if (p == picked) return;
            picked = p?.Kind == Kind ? p : null;
            pickedFor = 0;
            dirty = true;
        }

        // ------------------------------------------------------------------ a frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now != this || !NextStage.Ready) return;
            bool open = NextState.Picture == NextPicture.Stays && NextStage.Shown > 0.002f;
            float dt = GraphTime.Delta;
            if (!open)
            {
                if (Open)
                {
                    Open = false;
                    wasOpen = false;
                    Named = null;
                    Appear = 0;
                    foreach (Kin k in Kins)
                    {
                        k.Alpha = 0;
                        if (k.Heads != null) k.Heads.enabled = false;
                    }
                }

                if (NextState.Picture != NextPicture.Stays && FrontierState.Picked?.Kind == Kind) FrontierState.Picked = null;
                return;
            }

            Open = true;
            Appear = Mathf.MoveTowards(Appear, 1, dt / 0.7f);
            bool here = FrontierMode.Now == Mode.Next && FrontierRoot.Here;
            if (!wasOpen)
            {
                wasOpen = true;
                if (here) rig.FlyTo(Pose(), everOpen ? 1.1f : 0.8f);
                everOpen = true;
                screen = -1;
                dirty = true;
            }

            float to = picked != null ? 1 : 0;
            if (picked != null) pickedFor += dt;
            carding = Mathf.MoveTowards(carding, to, dt / 0.45f);
            float eased = ScreenLayout.IsPortrait ? 0 : carding * carding * (3 - 2 * carding);
            if (screen != ScreenLayout.Version || eased != carded)
            {
                screen = ScreenLayout.Version;
                carded = eased;
                Arrange();
                dirty = true;
            }

            Move(dt, here);

            Kin kin = Kins[Chosen];
            if (kin.Heads == null) Build(kin);
            int under = Named != null ? Named.Index : FrontierPicks.Hovered?.Data is Seat s && Array.IndexOf(kin.Seats, s) >= 0 ? s.Index : -1;
            if (under != hovered)
            {
                hovered = under;
                dirty = true;
            }

            foreach (Kin k in Kins)
            {
                float alpha = Mathf.MoveTowards(k.Alpha, k == kin ? Appear : 0, dt / (k == kin ? 0.5f : 0.3f));
                if (k.Heads == null) continue;
                bool seen = alpha > 0.002f && NextStage.Shown > 0.002f;
                if (k.Heads.enabled != seen) k.Heads.enabled = seen;
                float shown = alpha * Mathf.Clamp01(NextStage.Shown * NextStage.Shown);
                if (!dirty && shown == k.Told && alpha == k.Alpha) continue;
                k.Alpha = alpha;
                if (seen) Tell(k, shown);
            }

            dirty = false;
        }

        /// <summary>The line of time: by itself once, then where it is left.</summary>
        void Move(float dt, bool here)
        {
            float was = Pos;
            bool quiet = FrontierWalk.Running || GraphRoot.Instance.TourActive;
            if (!auto && !quiet && here && NextStage.Alone && Appear >= 1)
            {
                waited += dt;
                if (waited >= Waits && run < 0) run = 0;
                if (run >= 0)
                {
                    run = Mathf.Min(1, run + dt / (Step * (Dates - 1)));
                    Pos = goal = (Dates - 1) * run * run * (3 - 2 * run);
                    if (run >= 1)
                    {
                        auto = true;
                        run = -1;
                    }
                }
            }
            else if (!auto) run = -1;
            else if (Pos != goal)
            {
                float speed = dragged ? Mathf.Max(3, Mathf.Abs(goal - Pos) * 14) : Mathf.Max(1.1f, Mathf.Abs(goal - Pos) * 2.2f);
                Pos = Mathf.MoveTowards(Pos, goal, dt * speed);
            }

            if (Pos != was) dirty = true;
        }

        /// <summary>The chance of a head where the line stands: whole today, straight between two dates.</summary>
        float Chance(Seat s)
        {
            if (s == alone) return aloneAt;
            int a = Mathf.Clamp((int)Pos, 0, Dates - 1), b = Mathf.Min(a + 1, Dates - 1);
            float At(int d) => d == 0 ? 1 : d - 1 < s.Who.chance.Length ? s.Who.chance[d - 1] : 0;
            return Mathf.Lerp(At(a), At(b), Pos - a);
        }

        void Build(Kin kin)
        {
            string[] ids = Array.ConvertAll(kin.Seats, s => s.Who.id);
            // the heads are placed by the shader: the mesh reaches over all of the stage
            Mesh mesh = shape.Make("Stays " + kin.Data.id, ids, new Bounds(new Vector3(0, Middle, 0), new Vector3(60, 30, 20)));
            MeshRenderer r = AddMesh("Stays " + kin.Data.id, mesh, solid);
            r.sharedMaterials = new[] { solid, glass };
            r.transform.SetParent(NextStage.Transform, false);
            r.enabled = false;
            kin.Heads = r;
        }

        void Tell(Kin kin, float shown)
        {
            kin.Told = shown;
            bool any = picked != null;
            for (int i = 0; i < kin.Seats.Length; i++)
            {
                Seat s = kin.Seats[i];
                bool this_ = picked != null && picked.Data == s;
                float lit = this_ ? 1 : i == hovered ? 0.8f : 0;
                float behind = s.Who.front ? 0 : 1;
                // while one head's card is open the others stand back
                if (any && !this_) behind = Mathf.Max(behind, 0.6f * carding);
                if (this_) behind = 0;
                kin.Place[i] = new Vector4(s.Foot.x, s.Foot.y, s.Foot.z, s.High);
                kin.Turn[i] = new Vector4(s.Yaw, 1 - Chance(s), behind, lit);
                kin.Tint[i] = new Vector4(kin.Tier.r, kin.Tier.g, kin.Tier.b, s.Stands ? shown : 0);
            }

            block.SetVectorArray(PlaceId, kin.Place);
            block.SetVectorArray(TurnId, kin.Turn);
            block.SetVectorArray(TintId, kin.Tint);
            float half = 0.5f * UiFactory.CanvasSize.x * World();
            block.SetVector(LightId, new Vector4(0, 0.16f * half, 0.55f, 1.5f * half));
            kin.Heads.SetPropertyBlock(block);
        }

        /// <summary>Units of the stage for one of the canvas, in the plane the front heads stand in.</summary>
        static float World() => 2 * Middle / Mathf.Max(1, UiFactory.CanvasSize.y);

        // ------------------------------------------------------------------ where each stands

        /// <summary>
        /// The heads are laid out as on a page, in units of the canvas (1080 high on a wide screen), and then set on the stage
        /// where the eye sees them there. Heads farther back are set out as much larger, so that they are the size meant.
        /// </summary>
        void Arrange()
        {
            Version++;
            Kin kin = Kins[Chosen];
            Vector2 page = UiFactory.CanvasSize;
            bool tall = ScreenLayout.IsPortrait, phone = SystemInfo.deviceType == DeviceType.Handheld;
            float width = page.x - (tall ? 0 : 400 * carded);
            int front = kin.Front, back = tall || phone ? 0 : kin.Seats.Length - front;
            foreach (Seat s in kin.Seats) s.Stands = false;
            if (alone != null)
            {
                Set(alone, 0.5f * page.x, 0.5f * page.y - 0.3f * page.y, Mathf.Min(0.6f * page.y, 0.7f * page.x), 0, page.x);
                return;
            }

            if (tall)
            {
                int per = front > 10 ? 3 : 2, rows = (front + per - 1) / per;
                // between the lines under the heading and the three words; a name and its chance take `Block` under a head
                Why.UI.HudKit.SafeInsets(UiFactory.CanvasScale, out float under_, out float over);
                const float Block = 42;
                float bottom = 146 + under_, top = page.y - 272 - over, pitch = (top - bottom) / rows, cell = (width - 2 * 20) / per;
                float high = Mathf.Max(48, Mathf.Min(pitch - Block - 6, cell * 0.80f, 280));
                float foot = bottom + 0.5f * (pitch - high - Block) + Block;
                for (int i = 0; i < front; i++)
                {
                    int row = i / per, inRow = Mathf.Min(per, front - row * per);
                    float x = 0.5f * width + (i % per - 0.5f * (inRow - 1)) * cell;
                    Set(kin.Seats[i], x, foot + (rows - 1 - row) * pitch, high, 0, width);
                }

                return;
            }

            {
                int rows = front > 7 ? 2 : 1, per = (front + rows - 1) / rows;
                bool few = back == 0 && kin.Front == kin.Seats.Length;
                float cell = (width - 2 * 40) / per;
                float high = Mathf.Min(few ? 270 : 222, cell * (few ? 0.80f : 0.94f));
                float gap = few ? 118 : 72;
                float foot = few ? Mathf.Max(190, 0.5f * (page.y - 170 - (rows * high + (rows - 1) * gap)) + 40) : 190;
                for (int i = 0; i < front; i++)
                {
                    int row = i / per, inRow = Mathf.Min(per, front - row * per);
                    float x = 0.5f * width + (i % per - 0.5f * (inRow - 1)) * cell;
                    Set(kin.Seats[i], x, foot + (rows - 1 - row) * (high + gap), high, 0, width);
                }

                if (back == 0) return;
                // the rest behind, smaller: one row, or two that stand in each other's gaps
                int deep = back > 18 ? 2 : 1, wide = (back + deep - 1) / deep;
                float room = (width - 2 * 40) / wide, under = foot + rows * high + (rows - 1) * gap + 40;
                float small = Mathf.Min(deep == 1 ? 130 : 96, room * 1.12f);
                for (int i = 0; i < back; i++)
                {
                    int row = i % deep, col = i / deep;
                    float x = 0.5f * width + (col - 0.5f * (wide - 1) + (deep == 1 ? 0 : 0.5f * row - 0.25f)) * room;
                    Set(kin.Seats[front + i], x, under + 66 * row, small, 0.7f + 0.9f * row, width);
                }
            }
        }

        void Set(Seat s, float x, float y, float high, float z, float width)
        {
            float d = Distance, far = (d + z) / d, unit = World() * far;
            Vector2 page = UiFactory.CanvasSize;
            s.Foot = new Vector3((x - 0.5f * page.x) * unit, Middle + (y - 0.5f * page.y) * unit, z);
            s.High = high * unit;
            s.Stands = true;
            // toward the eye, and a little toward the middle, no two quite alike
            float toEye = Mathf.Atan2(-s.Foot.x, -(d + z));
            float own = Mathf.Repeat(s.Index * 0.6180339f + 0.13f, 1);
            float side = Mathf.Clamp((x - 0.5f * width) / (0.5f * width), -1, 1);
            float off = (27 + 12 * Mathf.Abs(side) + 12 * (own - 0.5f)) * Mathf.Deg2Rad;
            s.Yaw = toEye + (side < -0.02f || Mathf.Abs(side) <= 0.02f && s.Index % 2 == 0 ? -off : off);
        }

        /// <summary>Where the foot of a head's neck is, in the world.</summary>
        internal static Vector3 FootOf(Seat s) => NextStage.ToWorld(s.Foot);
    }
}
