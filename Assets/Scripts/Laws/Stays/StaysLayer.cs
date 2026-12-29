using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Why.Frontier;
using Why.UI;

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

        /// <summary>
        /// Seconds after the picture has the screen before the line moves by itself, for each step of it then, and for the rest at
        /// each date between, where the numbers can be read.
        /// </summary>
        const float Waits = 2f, Step = 1f, Rest = 0.8f;

        /// <summary>
        /// What a facet takes to leave is this share of a head at rest; while a head falls fast the share is wider, so that no
        /// facet takes less than about a fifth of a second and none pops.
        /// </summary>
        const float Narrow = 0.04f, Widest = 0.25f, Transit = 0.2f;

        /// <summary>Where the middle of the picture stands on the stage, and how far the eye is from it.</summary>
        const float Middle = 3.7f;

        static readonly int PlaceId = Shader.PropertyToID("_StPlace"), TurnId = Shader.PropertyToID("_StTurn"), TintId = Shader.PropertyToID("_StTint"),
            MoreId = Shader.PropertyToID("_StMore"), LightId = Shader.PropertyToID("_StLight"), RingId = Shader.PropertyToID("_StRing");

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

            /// <summary>What stands under it at each date, and what the pointer says on it then.</summary>
            public string[] Says, Called;

            public Pick Pick;

            /// <summary>The foot of its neck on the stage, its height there, how it is turned; whether it is drawn at all.</summary>
            public Vector3 Foot;

            public float High, Yaw;
            public bool Stands;

            /// <summary>The share of it that is gone as it was last drawn, and how wide the share is in which its facets leave.</summary>
            public float Gone = 1, Wide = Narrow;

            /// <summary>How much of it is there beside the others: below 1 while another is shown alone above its card.</summary>
            public float Shows = 1;

            /// <summary>
            /// Where its name stands from the foot of its neck, in units of the canvas: the middle of the words, or their left end
            /// by the share <see cref="Left"/> (beside the head on a narrow screen).
            /// </summary>
            public float NameX, NameY, Left;
        }

        internal sealed class Kin
        {
            public TodayBook.Group Data;

            /// <summary>In the order of the chance at the last date, the most solid first: the large ones, then the rest.</summary>
            public Seat[] Seats;

            public int Front;

            /// <summary>
            /// The colour of what the heads of this group hold: steel a state's seat, gold one of the ten richest places, and
            /// the blue of a person where it is neither. It is the colour of the ring round the neck and of the card, never of
            /// the head: that is blue.
            /// </summary>
            public Color Tier;

            /// <summary>Whether a ring lies round the neck of each.</summary>
            public bool Ringed;

            public string Score;
            public MeshRenderer Heads;
            public readonly Vector4[] Place = new Vector4[Most], Turn = new Vector4[Most], Tint = new Vector4[Most], More = new Vector4[Most];

            /// <summary>Where the line stood when the group was left; how much of its heads has come together (0 to 1).</summary>
            public float Pos, Gather, Alpha, Told = -1;
        }

        internal static StaysLayer Now { get; private set; }

        internal Kin[] Kins { get; private set; } = Array.Empty<Kin>();

        /// <summary>The group shown.</summary>
        internal int Chosen { get; private set; }


        /// <summary>Where the line of time stands: 0 today, 1 the first date after it, and so on; between two while it moves.</summary>
        internal float Pos { get; private set; }

        internal int Dates => Kins[Chosen].Data.dates.Length;

        /// <summary>The line rests at a date, or is held close to one: only then the numbers under the heads say what they show.</summary>
        internal bool Settled => Mathf.Abs(Pos - Mathf.Round(Pos)) < 0.08f && (dragged || Mathf.Abs(Pos - goal) < 0.08f);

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
        float goal, waited, run = -1, carded, carding, since, cardTop, topped, extra;
        float runFrom, runTo;
        bool auto, dragged, wasOpen, dirty = true;

        /// <summary>Whether the walk through the present led here when the camera was last sent.</summary>
        bool walked;
        int screen = -1, hovered = -1, called = -1;

        // the head whose card is open, or was until a moment ago
        Seat read;

        // one head alone and large, with a chance told by a list of pictures
        Seat alone;
        float aloneAt;
        Pick picked;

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
            read = null;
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
            FrontierShots.Setting("date", v =>
            {
                // the same word names a date of "Six months"
                if (!MonthsLayer.TakeDate(v)) Stand(float.Parse(v, NumberStyles.Float, plain));
            });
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

        /// <summary>The steel of states, a little more blue than in words, so that a lit facet does not read as dull.</summary>
        static readonly Color Steel = Light(new Color(0.60f, 0.68f, 0.80f));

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
                Ringed = g.steel || rich,
                Score = (book.title + " " + g.counted).Trim() + "\n" + g.foot,
                Seats = new Seat[all.Length]
            };
            for (int i = 0; i < all.Length; i++)
            {
                TodayBook.Person p = all[i];
                Seat s = new Seat { Who = p, Index = i, Short = Short(p.seat), Says = new string[g.dates.Length], Called = new string[g.dates.Length] };
                // today everybody is there: it has no number, only what that means
                s.Says[0] = rich ? "among the ten" : "in office";
                // a number somebody judged is marked as such wherever it stands
                string judged = p.judged ? "\u2248 " : "";
                for (int d = 1; d < g.dates.Length; d++)
                    s.Says[d] = d - 1 < p.chance.Length ? judged + Mathf.RoundToInt(100 * p.chance[d - 1]).ToString(plain) + " in 100" : "";
                for (int d = 0; d < g.dates.Length; d++) s.Called[d] = s.Short + ", " + s.Says[d];
                kin.Seats[i] = s;
                if (p.front) kin.Front++;
                s.Pick = new Pick
                {
                    // a head is named by its seat, as everywhere in the picture; the person stands on the card
                    Kind = Kind, Id = "stays:" + p.id, Name = s.Called[0], Data = s, Stand = () => Heart(s), Reach = () => 0.45f * s.High,
                    Named = () => s.Who.front,
                    // on a wide screen no line is drawn to it: it would lie across other heads, and the head itself lights. Upright it stands
                    // alone over its card, and a hairline leads down from it to there
                    AtName = () => ScreenLayout.IsPortrait ? (UnderWords(s), UnderWords(s)) : (Behind(), Behind())
                };
                Seat seat = s;
                Kin own = kin;
                FrontierPicks.Add(this, s.Pick, 16, 0, float.PositiveInfinity, () => Open && Kins[Chosen] == own && seat.Stands && seat.Shows > 0.5f && NextStage.Alone, Mode.Next);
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

        /// <summary>Upright, just under the name and the number that stand under a head shown alone.</summary>
        Vector3 UnderWords(Seat s) => NextStage.ToWorld(s.Foot + new Vector3(0, -(s.Says[Date].Length > 11 ? 56 : 46) * World(), 0));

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
        // the words about the picture come with its heads, not over what was there before
        // upright, while one person is read, the count's own words make way, so that the picked head can stand large
        string INextView.Score => Appear > 0 && !(picked != null && ScreenLayout.IsPortrait) ? Kins[Chosen].Score : "";

        /// <summary>The years of the lands: the year the river was left at stays as it was.</summary>
        (int first, int last) INextView.Years => (FrontierState.First, FrontierState.Last);

        int INextView.Pace => 1;
        bool INextView.OwnLine => true;

        CameraPose INextView.Pose() => Pose();

        /// <summary>In the walk through the present the heads stand a little lower: the walk's own words need more room above them.</summary>
        static CameraPose Pose() => new CameraPose
        {
            Target = NextStage.ToWorld(new Vector3(0, Middle + (FrontierWalk.Running && !ScreenLayout.IsPortrait ? 0.34f : 0), 0)), Yaw = 0, Pitch = 0, Distance = Distance
        };

        // ------------------------------------------------------------------ what one can do

        internal void Choose(int k)
        {
            if (k < 0 || k >= Kins.Length || k == Chosen) return;
            // the group that is left keeps its date while its heads go
            Kins[Chosen].Pos = Pos;
            // at the last date one stays at the last date, else at the same step; before the line was ever touched or had run
            // to its end, the new group too opens today and runs once
            bool atLast = Pos > Dates - 1.5f;
            int step = Date;
            Chosen = k;
            run = -1;
            dragged = false;
            if (auto) Pos = goal = atLast ? Dates - 1 : Mathf.Min(step, Dates - 1);
            else Pos = goal = waited = 0;
            Named = null;
            if (FrontierState.Picked?.Kind == Kind) FrontierState.Picked = null;
            carding = 0;
            read = null;
            screen = called = -1;
            dirty = true;
        }

        /// <summary>The line is taken to a date; it moves there, or is there at once where motion is switched off.</summary>
        internal void Go(int date)
        {
            auto = true;
            run = -1;
            dragged = false;
            goal = Mathf.Clamp(date, 0, Dates - 1);
            if (Passage.Still) Pos = goal;
            dirty = true;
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
            if (picked?.Data is Seat s) read = s;
            screen = -1;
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
                if (Open) Close();
                if (NextState.Picture != NextPicture.Stays && FrontierState.Picked?.Kind == Kind) FrontierState.Picked = null;
                return;
            }

            Open = true;
            bool here = FrontierMode.Now == Mode.Next && FrontierRoot.Here, still = Passage.Still;
            if (!wasOpen)
            {
                wasOpen = true;
                since = 0;
                if (here) NextStage.Look(rig, Pose());
                screen = called = -1;
                dirty = true;
            }

            if (walked != FrontierWalk.Running)
            {
                walked = FrontierWalk.Running;
                if (here && since > 0) rig.FlyTo(Pose(), still ? 0 : 0.8f);
            }

            // the camera is there, and the words of what stood here before are gone, before the heads come
            since += dt;
            bool arrived = still || since >= 0.6f && !rig.Flying;
            float appear = still ? 1 : Mathf.MoveTowards(Appear, arrived || Appear > 0 ? 1 : 0, dt / 0.3f);
            if (appear != Appear) dirty = true;
            Appear = appear;

            float to = picked != null ? 1 : 0;
            float was = carding;
            carding = still ? to : Mathf.MoveTowards(carding, to, dt / 0.45f);
            if (carding != was) dirty = true;
            float eased = carding * carding * (3 - 2 * carding);
            bool tall = ScreenLayout.IsPortrait;
            // upright the card comes up from below and grows when more is asked of it
            float top = FrontierCardPanel.Reaches;
            if (tall && picked != null && top > 0) cardTop = still || cardTop <= 0 ? top : Mathf.MoveTowards(cardTop, top, dt * 1600);
            if (carding <= 0 && picked == null) cardTop = 0;
            float row = NextBar.RowExtra;
            if (screen != ScreenLayout.Version || eased != carded || cardTop != topped || row != extra)
            {
                screen = ScreenLayout.Version;
                carded = eased;
                topped = cardTop;
                extra = row;
                Arrange();
                dirty = true;
            }

            Move(dt, here);

            Kin kin = Kins[Chosen];
            if (kin.Heads == null) Build(kin);
            if (called != Date)
            {
                called = Date;
                foreach (Seat s in kin.Seats) s.Pick.Name = s.Called[called];
            }

            int under = Named != null ? Named.Index : FrontierPicks.Hovered?.Data is Seat h && Array.IndexOf(kin.Seats, h) >= 0 ? h.Index : -1;
            if (under != hovered)
            {
                hovered = under;
                dirty = true;
            }

            // one group goes before the next comes: no head of one stands through a head of the other
            bool others = false;
            foreach (Kin k in Kins) others |= k != kin && k.Alpha > 0.002f;
            foreach (Kin k in Kins)
            {
                bool mine = k == kin, waits = mine && others && k.Alpha <= 0.002f;
                float alphaTo = mine && !waits ? Appear : 0, gatherTo = mine && !waits && Appear > 0 ? 1 : 0;
                float alpha = still ? alphaTo : Mathf.MoveTowards(k.Alpha, alphaTo, dt / (mine ? 0.25f : 0.35f));
                float gather = still ? mine ? gatherTo : k.Gather : Mathf.MoveTowards(k.Gather, gatherTo, dt / (mine ? 0.9f : 0.7f));
                if (k.Heads == null) continue;
                bool seen = alpha > 0.002f && NextStage.Shown > 0.002f;
                if (k.Heads.enabled != seen) k.Heads.enabled = seen;
                float shown = alpha * Mathf.Clamp01(NextStage.Shown * NextStage.Shown);
                bool tell = dirty || shown != k.Told || alpha != k.Alpha || gather != k.Gather;
                k.Alpha = alpha;
                k.Gather = gather;
                if (!seen) continue;
                tell |= Loosen(k, dt, still);
                if (tell) Tell(k, shown);
            }

            dirty = false;
        }

        /// <summary>The picture has lost the screen.</summary>
        void Close()
        {
            Open = false;
            wasOpen = false;
            Named = null;
            Appear = carding = cardTop = 0;
            read = null;
            // the picture was left by a key while the line was held: it is let go
            Release();
            foreach (Kin k in Kins)
            {
                k.Alpha = k.Gather = 0;
                foreach (Seat s in k.Seats)
                {
                    s.Gone = 1;
                    s.Wide = Narrow;
                }

                if (k.Heads != null) k.Heads.enabled = false;
            }

            // a run that was not seen to its end starts again from today
            if (auto) return;
            Pos = goal = waited = 0;
            run = -1;
        }

        /// <summary>How much of a group's heads has come together, eased.</summary>
        static float Together(Kin k) => k.Gather * k.Gather * (3 - 2 * k.Gather);

        /// <summary>How much of a head's name is there: it comes once the head is nearly whole.</summary>
        internal float NameShows(Seat s) => Kins[Chosen].Alpha * Mathf.Clamp01(2.2f * Kins[Chosen].Gather - 1.2f) * s.Shows;

        /// <summary>What is gone of each head now, and how wide the share is in which its facets leave. True when either has changed.</summary>
        bool Loosen(Kin k, float dt, bool still)
        {
            bool changed = false;
            float together = Together(k);
            foreach (Seat s in k.Seats)
            {
                float gone = 1 - Chance(k, s) * together;
                float want = still || dt <= 0 ? Narrow : Mathf.Clamp(Mathf.Abs(gone - s.Gone) / dt * Transit, Narrow, Widest);
                float wide = still ? Narrow : Mathf.MoveTowards(s.Wide, want, dt * (want > s.Wide ? 3 : 0.5f));
                changed |= gone != s.Gone || wide != s.Wide;
                s.Gone = gone;
                s.Wide = wide;
            }

            return changed;
        }

        /// <summary>The line of time: by itself once, date by date, then where it is left.</summary>
        void Move(float dt, bool here)
        {
            float was = Pos;
            if (!auto)
            {
                bool quiet = GraphRoot.Instance.TourActive;
                if (quiet || !here || !NextStage.Alone || Appear < 1 || Kins[Chosen].Gather < 1)
                {
                    // it goes on from where it stood
                    run = -1;
                    waited = Mathf.Min(waited, 1);
                }
                // while a card is read nothing moves under it
                else if (picked == null) Run(dt);
            }
            else if (Pos != goal)
            {
                float speed = dragged ? Mathf.Max(3, Mathf.Abs(goal - Pos) * 14) : Mathf.Max(1.1f, Mathf.Abs(goal - Pos) * 2.2f);
                Pos = Mathf.MoveTowards(Pos, goal, dt * speed);
            }

            if (Pos != was) dirty = true;
        }

        void Run(float dt)
        {
            int last = Dates - 1;
            if (run < 0)
            {
                waited += dt;
                if (waited < Waits) return;
                if (Passage.Still)
                {
                    Pos = goal = last;
                    auto = true;
                    return;
                }

                run = 0;
                runFrom = Pos;
                runTo = Mathf.Min(last, Mathf.Floor(Pos + 0.001f) + 1);
            }

            run += dt / Step;
            float t = Mathf.Clamp01(run);
            Pos = goal = Mathf.Lerp(runFrom, runTo, t * t * (3 - 2 * t));
            if (run < 1) return;
            if (runTo >= last)
            {
                auto = true;
                run = -1;
            }
            else if (run >= 1 + Rest / Step)
            {
                run = 0;
                runFrom = runTo;
                runTo += 1;
            }
        }

        /// <summary>The chance of a head where its group's line stands: whole today, straight between two dates.</summary>
        float Chance(Kin k, Seat s)
        {
            if (s == alone) return aloneAt;
            float pos = k == Kins[Chosen] ? Pos : k.Pos;
            int dates = k.Data.dates.Length, a = Mathf.Clamp((int)pos, 0, dates - 1), b = Mathf.Min(a + 1, dates - 1);
            float At(int d) => d == 0 ? 1 : d - 1 < s.Who.chance.Length ? s.Who.chance[d - 1] : 0;
            return Mathf.Lerp(At(a), At(b), pos - a);
        }

        void Build(Kin kin)
        {
            string[] ids = Array.ConvertAll(kin.Seats, s => s.Who.id);
            // the heads are placed by the shader: the mesh reaches over all of the stage
            Mesh mesh = shape.Make("Stays " + kin.Data.id, ids, new Bounds(new Vector3(0, Middle, 0), new Vector3(60, 30, 20)), kin.Ringed);
            MeshRenderer r = AddMesh("Stays " + kin.Data.id, mesh, solid);
            r.sharedMaterials = new[] { solid, glass, solid };
            r.transform.SetParent(NextStage.Transform, false);
            r.enabled = false;
            kin.Heads = r;
        }

        void Tell(Kin kin, float shown)
        {
            kin.Told = shown;
            bool mine = kin == Kins[Chosen], any = mine && picked != null;
            for (int i = 0; i < kin.Seats.Length; i++)
            {
                Seat s = kin.Seats[i];
                bool this_ = any && picked.Data == s, pointed = mine && i == hovered;
                float lit = this_ ? 1 : pointed ? 0.8f : 0;
                float behind = s.Who.front ? 0 : 1;
                // while one head's card is open the others stand back
                if (any && !this_) behind = Mathf.Max(behind, 0.6f * carding);
                // and the one pointed at comes forward in light
                if (this_ || pointed) behind = 0;
                kin.Place[i] = new Vector4(s.Foot.x, s.Foot.y, s.Foot.z, s.High);
                kin.Turn[i] = new Vector4(s.Yaw, s.Gone, behind, lit);
                kin.Tint[i] = new Vector4(PeoplesData.Blue.r, PeoplesData.Blue.g, PeoplesData.Blue.b, s.Stands ? shown * s.Shows : 0);
                kin.More[i] = new Vector4(s.Wide, 0, 0, 0);
            }

            block.SetVectorArray(PlaceId, kin.Place);
            block.SetVectorArray(TurnId, kin.Turn);
            block.SetVectorArray(TintId, kin.Tint);
            block.SetVectorArray(MoreId, kin.More);
            float half = 0.5f * UiFactory.CanvasSize.x * World();
            block.SetVector(RingId, kin.Tier);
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
            foreach (Seat s in kin.Seats)
            {
                s.Stands = false;
                s.Shows = 1;
                // under the neck, and under the ring round it where one lies
                s.NameX = s.Left = 0;
                s.NameY = (tall ? -13 : -25) - (kin.Ringed ? 15 : 0);
            }

            if (alone != null)
            {
                Set(alone, 0.5f * page.x, 0.5f * page.y - 0.3f * page.y, Mathf.Min(0.6f * page.y, 0.7f * page.x), 0, page.x);
                return;
            }

            if (tall)
            {
                ArrangeTall(kin, page);
                return;
            }

            {
                int rows = front > 7 ? 2 : 1, per = (front + rows - 1) / rows;
                bool few = back == 0 && kin.Front == kin.Seats.Length;
                float cell = (width - 2 * 40) / per;
                float high = Mathf.Min(few ? 270 : 222, cell * (few ? 0.80f : 0.94f));
                float gap = few ? 118 : 72;
                // room under the lowest numbers, so that the three words are not read as a third line of names
                const float Low = 215;
                float foot = few ? Mathf.Max(Low, 0.5f * (page.y - 170 - (rows * high + (rows - 1) * gap)) + 50) : Low;
                for (int i = 0; i < front; i++)
                {
                    int row = i / per, inRow = Mathf.Min(per, front - row * per);
                    float x = 0.5f * width + (i % per - 0.5f * (inRow - 1)) * cell;
                    Set(kin.Seats[i], x, foot + (rows - 1 - row) * (high + gap), high, 0, width);
                }

                if (back == 0) return;
                // the rest behind, smaller: one row, or two that stand in each other's gaps
                int deep = back > 18 ? 2 : 1, wide = (back + deep - 1) / deep;
                float room = (width - 2 * 40) / wide, under = foot + rows * high + (rows - 1) * gap + 30;
                float small = Mathf.Min(deep == 1 ? 130 : 92, room * 1.12f);
                for (int i = 0; i < back; i++)
                {
                    int row = i % deep, col = i / deep;
                    float x = 0.5f * width + (col - 0.5f * (wide - 1) + (deep == 1 ? 0 : 0.5f * row - 0.25f)) * room;
                    Set(kin.Seats[front + i], x, under + 60 * row, small, 0.7f + 0.9f * row, width);
                }
            }
        }

        /// <summary>
        /// Upright: three to a row, each with its seat and number beside it, so that the head has the whole height of its row.
        /// With a card open the head it speaks of goes up, large, between the heading and the card, and the others go.
        /// </summary>
        void ArrangeTall(Kin kin, Vector2 page)
        {
            const int Per = 3;
            const float Side = 8, Words = 70;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float below, out float above);
            int front = kin.Front, rows = (front + Per - 1) / Per;
            float bottom = 150 + below + extra, top = page.y - 262 - above, pitch = (top - bottom) / rows, cell = (page.x - 2 * Side) / Per;
            float high = Mathf.Max(48, Mathf.Min(pitch - 8, (cell - Words - 4) / 0.78f, 220));
            float e = carded;
            // between the path under the heading and the top of the card, with its name under it and room for the hairline to the card
            const float Under = 70;
            float over = page.y - Mathf.Lerp(268, 186, e) - above, low = Mathf.Max(cardTop, bottom) + 4;
            float large = Mathf.Clamp(over - low - Under, 48, 0.6f * page.x);
            float largeFoot = low + Under + 0.5f * Mathf.Max(0, over - low - Under - large);
            for (int i = 0; i < kin.Seats.Length; i++)
            {
                Seat s = kin.Seats[i];
                bool one = e > 0 && s == read;
                if (i >= front && !one) continue;
                float x = 0.5f * page.x, y = largeFoot, h = large;
                if (i < front)
                {
                    int row = i / Per, inRow = Mathf.Min(Per, front - row * Per);
                    float left = 0.5f * page.x + (i % Per - 0.5f * inRow) * cell;
                    float headAt = left + 0.5f * (cell - Words - 4), footAt = bottom + (rows - 1 - row) * pitch + 0.5f * (pitch - high);
                    float t = one ? e : 0;
                    x = Mathf.Lerp(headAt, x, t);
                    y = Mathf.Lerp(footAt, y, t);
                    h = Mathf.Lerp(high, h, t);
                    s.NameX = Mathf.Lerp(0.38f * high, 0, t);
                    s.NameY = Mathf.Lerp(0.55f * high, kin.Ringed ? -26 : -13, t);
                    s.Left = 1 - t;
                }

                // one that stood in no row comes where it is shown
                s.Shows = one ? i < front ? 1 : e : 1 - e;
                Set(s, x, y, h, 0, page.x);
                // beside its name a head looks toward it
                if (s.Left > 0.5f) s.Yaw = Mathf.Atan2(-s.Foot.x, -Distance) - (27 + 12 * (Mathf.Repeat(s.Index * 0.6180339f + 0.13f, 1) - 0.5f)) * Mathf.Deg2Rad;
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
