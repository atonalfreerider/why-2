using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// One picture becomes the next: nothing the viewer knows is faded out and drawn again elsewhere, it goes there. From the Tree
    /// to "What next" the crowns that have a strand of their own come loose as cut plates, fly in one bow to the west and lie down
    /// as that strand; back the same way. Between the tabs the known plates regroup at the edge. Where the motion of the system is
    /// switched off there is a cut.
    /// How: a plate that flies is computed twice, where it starts and where it ends (<see cref="Plate"/>), and one mesh of them is
    /// drawn with one call (Passage.shader). Where it ends it is drawn as NxPlate.shader draws the river (<see cref="River"/> has
    /// the same geometry), so that the river can take its place from one frame to the next. Main thread.
    /// </summary>
    public sealed class Passage : GraphLayer
    {
        // after the parts whose pictures it takes over have done their frame (NextLayer 56, NextYear 57)
        public override int Order => 58;

        enum Kind { None, FromTree, ToTree, Regroup, FromYear, ToYear, FromPerson, ToPerson }

        /// <summary>
        /// Crowns of the Tree (ids of chain.json) that have a strand of their own in the river of work (ids of predict.json). A crown
        /// stands for a kind of work all over the world, its strand for that work in the United States: the name flies along and
        /// stands beside the strand's own. Tools/frontier/check_passage.py reads this table and checks it against the data.
        /// </summary>
        static readonly (string node, string strand)[] Pairs =
        {
            ("farmers", "industry.agriculture"), ("oil", "industry.oil_gas"), ("coal", "industry.mining_metals"), ("electricity", "industry.utilities"),
            ("builders", "industry.construction"), ("carmakers", "industry.manufacturing"), ("airlines", "industry.transport"), ("shops", "industry.trade"),
            ("banks", "industry.banking"), ("insurers", "industry.insurance"), ("landlords", "industry.real_estate"), ("hospitals", "industry.health"),
            ("schools", "industry.education"), ("restaurants", "industry.hospitality"), ("telecoms", "industry.media_telecom")
        };

        /// <summary>The river whose strands the crowns become.</summary>
        const string Work = "industry";

        static Passage now;

        /// <summary>Seconds the roads take to run back into the edge before the river goes back to the Tree.</summary>
        const float Draws = 0.25f;

        Kind kind;
        float t, lands, ends;
        Material material;
        MeshRenderer mesh;
        Transform holder;
        LabelSystem labels;
        Mode last;
        NextPicture picture;
        bool turned, shaped;
        NextBook.Group regroupFrom;

        // ------------------------------------------------------------------ what others ask

        static bool Active => now != null && now.kind != Kind.None;

        /// <summary>The river, its streams and what stands on them wait: the plates that fly stand in for them.</summary>
        internal static bool HidesRiver => Active && !Retracting && (Back || (now.kind == Kind.Regroup ? now.turned : true) && now.t < now.lands);

        /// <summary>On the way back to the Tree, or to whoever stands before it.</summary>
        static bool Back => now.kind == Kind.ToTree || now.kind == Kind.ToPerson;

        /// <summary>The person one left comes back with their roads already on the way: their stage does not begin with the Tree.</summary>
        internal static bool Returns => Active && now.kind == Kind.ToPerson;

        /// <summary>The old picture still draws itself in: its roads run back into the edge.</summary>
        internal static bool Retracting => Active && (now.kind == Kind.ToYear && !now.turned || Back && now.t < Draws);

        /// <summary>Words of both pictures wait: the names that fly are the passage's own.</summary>
        internal static bool HidesNames => Active && now.t < now.lands + (now.kind == Kind.FromTree || now.kind == Kind.FromPerson ? Ride : 0);

        /// <summary>The curtain is moved and kept in sight by the passage.</summary>
        internal static bool Carries => Active && (now.kind == Kind.FromYear || now.kind == Kind.ToYear);

        /// <summary>The Tree is held where it stands while it sinks or rises.</summary>
        internal static bool HoldsTree => Active && (now.kind == Kind.FromTree || now.kind == Kind.ToTree);

        /// <summary>The lanes of the next year have not yet left: nothing of the river's is written over them.</summary>
        internal static bool OverLanes => Active && now.kind == Kind.FromYear && now.t < 0.7f;

        /// <summary>How much of the Tree may still stand: behind a person who is left for "What next" it draws back at once, not in their long leaving.</summary>
        internal static float TreeMost => Active && now.kind == Kind.FromPerson ? 1 - Smooth(0.15f, 0.9f, now.t) : 1;

        /// <summary>How deep the Tree has sunk into the ground, 0 to 1.</summary>
        internal static float Sunk => !HoldsTree ? 0 : now.kind == Kind.FromTree ? Smooth(0.15f, 1.6f, now.t) : 1 - Smooth(0.55f, 2.1f, now.t);

        /// <summary>How far the river has come in as far as the passage says, or -1 where it says nothing.</summary>
        internal static float Come => Active ? now.ComeNow() : -1;

        /// <summary>This node's crown has come loose and is under way.</summary>
        internal static bool Took(int node) => HoldsTree && now.t < now.lands && now.taken.Contains(node);

        /// <summary>The name of the crown a strand was made of, while the river of work one came to from the Tree is shown.</summary>
        internal static string With(NextBook.Strand s) =>
            Telling && s != null && now.words.TryGetValue(s.id, out string word) && !string.Equals(word, s.Word, StringComparison.OrdinalIgnoreCase) ? word : null;

        /// <summary>Names more than usual that the river may carry: those that flew there.</summary>
        internal static int MoreNames => Telling ? 6 : 0;

        /// <summary>Such a strand keeps its name on the picture.</summary>
        internal static bool Named(NextBook.Strand s) => Telling && s != null && now.words.ContainsKey(s.id);

        readonly HashSet<int> taken = new HashSet<int>();
        readonly Dictionary<string, string> words = new Dictionary<string, string>();
        bool came;

        /// <summary>So long after one has landed the crowns' names stand beside the strands they became; then the river has its few names again.</summary>
        const float Rest = 6;
        float rested;
        static bool Telling => now != null && now.came && now.rested < Rest;

        // ------------------------------------------------------------------ the system's wish for stillness

        static bool? still;

        /// <summary>Set by a list of pictures (motion=0), to see what somebody sees who has switched motion off.</summary>
        static bool forced;

        /// <summary>Motion is switched off in the system: passages are cuts.</summary>
        internal static bool Still => forced || (still ??= AskSystem());

        static bool AskSystem()
        {
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                using AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                using AndroidJavaClass global = new AndroidJavaClass("android.provider.Settings$Global");
                return global.CallStatic<float>("getFloat", resolver, "animator_duration_scale", 1f) == 0f;
#elif UNITY_STANDALONE_WIN
                int on = 1;
                return SystemParametersInfo(0x1042, 0, ref on, 0) && on == 0;   // SPI_GETCLIENTAREAANIMATION
#elif UNITY_STANDALONE_LINUX
                // GNOME and GTK write it here; a desktop that keeps it elsewhere keeps the motion
                string home = Environment.GetEnvironmentVariable("HOME") ?? "";
                foreach (string file in new[] { "/.config/gtk-4.0/settings.ini", "/.config/gtk-3.0/settings.ini" })
                {
                    if (!System.IO.File.Exists(home + file)) continue;
                    foreach (string line in System.IO.File.ReadAllLines(home + file))
                    {
                        string[] p = line.Split('=');
                        if (p.Length == 2 && p[0].Trim() == "gtk-enable-animations") return p[1].Trim() is "0" or "false";
                    }
                }

                return false;
#else
                return false;
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Why] passage: the system's wish for motion could not be read: " + e.Message);
                return false;
            }
        }

#if UNITY_STANDALONE_WIN
        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(uint action, uint param, ref int value, uint ini);
#endif

        // ------------------------------------------------------------------ made once

        public override void Prepare(GraphContext ctx)
        {
        }

        public override void Upload(GraphContext ctx)
        {
            now = null;
            kind = Kind.None;
            came = false;
            if (NextStage.Transform == null || NextState.Group == null) return;
            labels = ctx.Labels;
            material = new Material(Shader.Find("Why/Passage")) { name = "Passage", renderQueue = 2100 };
            holder = new GameObject("Passage").transform;
            holder.SetParent(NextStage.Transform.parent, false);
            holder.localPosition = NextStage.Transform.localPosition;
            mesh = AddMesh("Flying plates", new Mesh { name = "Passage plates", indexFormat = IndexFormat.UInt32 }, material);
            mesh.transform.SetParent(holder, false);
            mesh.enabled = false;
            now = this;
            last = FrontierMode.Now;
            picture = NextState.Picture;

            for (int i = 0; i < flying.Length; i++)
                specs.Add(flying[i] = new LabelSpec
                {
                    Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = NameSize, Align = TextAlignmentOptions.Center, Candidates = false,
                    Priority = 600 - i, Color = GraphStyle.Text
                });
            labels.Replace(this, specs);

            // every pair of the table names something that is there
            if (ChainState.Net != null && NextState.Book != null)
            {
                foreach ((string node, string strand) in Pairs)
                {
                    if (ChainState.Net.Of(node) == null) Debug.LogError($"[Why] passage: the table names a crown nobody knows, '{node}'");
                    if (NextState.Book.Of(strand) == null) Debug.LogError($"[Why] passage: the table names a strand nobody knows, '{strand}'");
                }
            }

            FrontierMode.Changed += Turned;
            FrontierShots.Setting("motion", v => forced = v == "0");
        }

        // ------------------------------------------------------------------ what starts one

        /// <summary>Whether plates can fly at all: not in a headset, not with motion switched off, not while one thing is asked about or told.</summary>
        static bool May => now != null && !Still && GraphRoot.Instance != null && GraphRoot.Instance.Rig.XrOrigin == null && FrontierRoot.Here &&
                           NextState.Picked == null && NextState.Example == null && NextState.Stop == null;

        void Turned(Mode mode)
        {
            Mode was = last;
            last = mode;
            if (this != now) return;
            End();
            bool went = came;
            came = came && mode == Mode.Next;
            // a list of pictures sets the way of seeing at once: there is no passage in that
            bool cut = FrontierMode.Shown(mode) > 0.99f;
            if (was == mode || cut) return;
            if (Still)
            {
                if (was == Mode.Next || mode == Mode.Next) Cut(mode);
                return;
            }

            ChainNet net = ChainState.Net;
            if (mode == Mode.Next && was == Mode.Why && May && net != null && ChainForm.Now != null && FrontierState.Picked == null && stoodSelf == null && !Why.Laws.MonthsLayer.Unseen)
            {
                NextBook.Group work = NextState.Book.Groups.Find(g => g.id == Work);
                if (work == null) return;
                FrontierState.Year = FrontierState.Today;
                NextState.There(work);
                picture = NextPicture.River;
                FrontierMode.Forget(Mode.Next);
                NextStage.NoSwing();
                person = null;
                words.Clear();
                Begin(Kind.FromTree, 2.7f, 2.15f);
                came = true;
                rested = 0;
            }
            else if (mode == Mode.Next && was == Mode.Why && May && stoodSelf != null) FromPerson();
            else if (mode == Mode.Why && was == Mode.Next && May && went && person != null && walked.Count > 0 && FrontierState.Picked == null && !NextState.Away && NextState.Group?.id == Work)
            {
                Begin(Kind.ToPerson, 2.6f, 2.2f);
                // their stage opens in the next frame, where it stood
                FrontierState.Picked = person;
                person = null;
            }
            else if (mode == Mode.Why && was == Mode.Next && May && net != null && ChainForm.Now != null && !NextState.Away && NextState.Group?.id == Work)
            {
                Begin(Kind.ToTree, 2.9f, 2.4f);
            }
        }

        /// <summary>Everything is at once where it would arrive.</summary>
        static void Cut(Mode mode)
        {
            GraphRoot root = GraphRoot.Instance;
            FrontierMode.Snap();
            if (root == null || !FrontierRoot.Here) return;
            NextStage.NoSwing();
            if (mode == Mode.Next && NextState.Group != null) NextState.There(null);
            now.landNext = Settles;
        }

        /// <summary>Frames after a cut in which whatever asks for a flight or an easing is brought to its end at once.</summary>
        const int Settles = 4;

        int landNext;

        /// <summary>A cut has just been made: nothing eases.</summary>
        internal static bool Jumps => now != null && now.landNext > 0;

        /// <summary>Called by NextLayer before it does its own frame: a tab that was changed is seen at once.</summary>
        internal static void Watch()
        {
            if (now == null) return;
            NextPicture was = now.picture;
            bool year = NextState.Yearly;
            if (NextState.Picture == was) return;
            now.picture = NextState.Picture;
            // on the way from the tree, or from somebody, another picture was asked for: the plates have no river to lie down in
            if (NextState.Away && (now.kind == Kind.FromTree || now.kind == Kind.FromPerson))
            {
                now.End();
                now.came = false;
                GraphRoot.Instance.Rig.FlyTo(NextPictures.Now.Pose(), 1.9f);
                return;
            }

            // plates fly only between the river and the next year: the other pictures come and go by themselves
            if (was != NextPicture.River && was != NextPicture.Year || NextState.Away && !year)
            {
                now.End();
                now.came = false;
                // those pictures are seen straight on: the river goes back to its own first view
                if (!NextState.Away && FrontierMode.Now == Mode.Next && FrontierRoot.Here) GraphRoot.Instance.Rig.FlyTo(NextStage.Opening(), Still ? 0 : 1.2f);
                return;
            }

            if (FrontierMode.Now != Mode.Next) return;
            if (NextStage.Shown < 0.9f)
            {
                // chosen while the camera was still on its way to the next year: it is sent on, or the river would be seen from there
                if (!NextState.Away && FrontierRoot.Here) NextStage.Look(GraphRoot.Instance.Rig, NextStage.Opening());
                return;
            }

            now.End();
            now.came = false;
            if (Still)
            {
                NextYear.Settle();
                if (!year) NextState.There(null);
                if (!year && FrontierRoot.Here) GraphRoot.Instance.Rig.FlyTo(NextStage.Opening(), 0);
                now.landNext = Settles;
                return;
            }

            if (!May)
            {
                // no plates fly to something asked about, as to a forecast found by name: the river has its own first view still
                if (!year && FrontierRoot.Here) GraphRoot.Instance.Rig.FlyTo(NextStage.Opening(), 1.2f);
                return;
            }

            if (year)
            {
                now.Begin(Kind.ToYear, 1.15f, 1.12f);
            }
            else
            {
                NextState.There(null);
                GraphRoot.Instance.Rig.FlyTo(NextStage.Opening(), 1.2f);
                now.Begin(Kind.FromYear, 1.3f, 0.9f);
            }
        }

        /// <summary>
        /// Asked by <see cref="NextState"/> while another river waits to come: with a passage the old one is not run out, its known
        /// plates regroup at the edge. False: it goes as it always did.
        /// </summary>
        internal static bool Regroups()
        {
            if (now == null) return false;
            if (now.kind == Kind.Regroup) return true;
            if (FrontierMode.Now != Mode.Next || NextStage.Shown < 0.9f || NextState.Gone > 0) return false;
            if (Still)
            {
                NextState.Turnover();
                return true;
            }

            if (!May || Active) return false;
            now.came = false;
            now.regroupFrom = NextState.Group;
            now.Begin(Kind.Regroup, 0.85f, 0.56f);
            return true;
        }

        bool warm;

        /// <summary>The code that lays out plates is run once before anybody asks for it: its first run would be seen as a halt.</summary>
        void Warm()
        {
            warm = true;
            NextBook.Group g = NextState.Group;
            List<Strip> river = River(g, NextStage.Curtain(g, NextState.Turned));
            ChainNet.Node n = ChainState.Net.Of(Pairs[0].node);
            if (n == null || river.Count == 0) return;
            List<Plate> shards = Shards(n, ChainForm.Now.Of(n), river[0].Plates.Count);
            pieces.Clear();
            Join(river, new List<Strip> { new Strip { Y = 0 } }, (k, along) => default);
            for (int i = 0; i < shards.Count; i++) pieces.Add(new Piece { A = shards[i], B = river[0].Plates[i] });
            Make();
            pieces.Clear();
            shaped = false;
        }

        void Begin(Kind k, float over, float at)
        {
            kind = k;
            t = 0;
            ends = over;
            lands = at;
            turned = shaped = false;
            pieces.Clear();
            taken.Clear();
            tags.Clear();
            switch (kind)
            {
                case Kind.FromTree:
                case Kind.ToTree:
                    Crowns();
                    break;
                case Kind.FromYear:
                    FromYear(false);
                    break;
                case Kind.ToPerson:
                    ToPerson();
                    break;
            }

            if (pieces.Count > 0) Make();
        }

        void End()
        {
            if (kind == Kind.None) return;
            Kind was = kind;
            kind = Kind.None;
            mesh.enabled = false;
            foreach (LabelSpec l in flying) l.Hidden = true;
            labels.MarkDirty();
            if (was == Kind.FromYear || was == Kind.ToYear)
            {
                NextYear.Hold(false);
                NextYear.Head(was == Kind.ToYear ? 0 : 1);
            }
            Curtain(Vector3.zero, Vector3.one);
            NextLayer.Relay();
        }

        // ------------------------------------------------------------------ a frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (this != now) return;
            if (landNext > 0)
            {
                landNext--;
                if (rig.Flying) rig.SetPose(rig.Goal);
            }
            // the river one came to by the passage keeps the crowns' names until another one is chosen
            if (came && kind == Kind.None && (NextState.Away || NextState.Chosen?.id != Work))
            {
                came = false;
                NextLayer.Relay();
            }

            if (came && kind == Kind.None && rested < Rest)
            {
                rested += Mathf.Min(GraphTime.Delta, 0.05f);
                if (rested >= Rest) NextLayer.Relay();
            }

            // who stood there is remembered: their view has let go of them by the time one hears that the way of seeing changed
            if (FrontierMode.Now == Mode.Why) stoodSelf = PersonState.Self;

            if (!warm && kind == Kind.None && ChainState.Net != null && ChainForm.Now != null && NextStage.Ready) Warm();
            if (kind == Kind.None) return;
            float dt = Mathf.Min(GraphTime.Delta, 0.05f);
            // the camera is there before the plates are, or they would lie down on something far off
            if (kind == Kind.FromTree && t == 0) rig.FlyTo(NextStage.Opening(), 1.9f);
            // the river asked before this frame: where it still waited, the plates stand for it once more, or a frame would be empty
            bool stood = HidesRiver;
            t += dt;
            if (kind == Kind.Regroup && !turned && t >= 0.18f) Swap();
            // the river of work has been laid out by now: the road of their work can be read from it
            if (kind == Kind.FromPerson && !turned && t >= 0.1f)
            {
                turned = true;
                Walk();
                if (pieces.Count > 0) Make();
            }

            if (kind == Kind.ToYear && !turned && t >= 0.2f)
            {
                turned = true;
                FromYear(true);
                if (pieces.Count > 0) Make();
            }

            if (t >= ends)
            {
                End();
                return;
            }

            material.SetFloat(TimeId, t);
            material.SetFloat(LookId, rig.Pose.Distance);
            // the roads of a kind of work open where the plates of a person's road have come to lie: those stay until they have
            mesh.enabled = shaped && (t < lands || stood || kind == Kind.FromPerson) && !(Back && t < Draws);
            if (kind == Kind.FromYear || kind == Kind.ToYear)
            {
                NextYear.Hold(t < lands);
                // the head of "Why" comes and goes by the side it looks in from
                NextYear.Head(kind == Kind.FromYear ? Smooth(0, 0.5f, t) : 1 - Smooth(0.6f, 1.15f, t));
                Glide(rig);
            }
            // the curtain grows out of the river's middle, or draws back into it
            // late, so that it does not stand before the plates while they lie down
            else if (kind == Kind.FromTree || kind == Kind.FromPerson) Grow(Smooth(lands - 0.6f, lands + 0.3f, t));
            else if (Back) Grow(1 - Smooth(0.15f, 0.9f, t));

            Words(rig);
        }

        static readonly int TimeId = Shader.PropertyToID("_PsT");

        static readonly int LookId = Shader.PropertyToID("_PsLook");

        float ComeNow()
        {
            // where the river has come in up to the curtain: its known half stands, nothing of what may come
            float At()
            {
                NextBook.Group g = NextState.Group;
                float edge = Mathf.Max(NextStage.West, -1.6f * NextStage.HalfWidth), east = NextStage.East;
                return Mathf.Clamp01((NextStage.Curtain(g, NextState.Turned) + 0.95f - edge) / (east + 1.5f - edge));
            }

            switch (kind)
            {
                case Kind.FromPerson:
                case Kind.FromTree:
                case Kind.FromYear: return Mathf.Lerp(At(), 1, Smooth(lands, ends - 0.02f, t));
                case Kind.Regroup: return turned ? Mathf.Lerp(At(), 1, Smooth(lands, ends - 0.02f, t)) : Mathf.Lerp(1, At(), Smooth(0, 0.18f, t));
                case Kind.ToYear: return Mathf.Lerp(1, At(), Smooth(0, 0.2f, t));
                case Kind.ToPerson:
                case Kind.ToTree: return Mathf.Lerp(1, At(), Smooth(0, Draws, t));
                default: return -1;
            }
        }

        /// <summary>The old roads have run back into the edge: the other river takes its place, and its known plates fly to where they lie.</summary>
        void Swap()
        {
            turned = true;
            NextBook.Group from = regroupFrom;
            float x = NextStage.Curtain(from, NextState.Turned);
            List<Strip> old = River(from, x);
            NextState.Turnover();
            NextBook.Group to = NextState.Group;
            float y = NextStage.Curtain(to, NextState.Turned);
            List<Strip> fresh = River(to, y);
            pieces.Clear();
            Join(old, fresh, (k, along) => (0.08f * (1 - along), 0.30f, new Vector3(0, 0, -0.25f * Mathf.Sin(2.4f * k)), 0));
            if (pieces.Count > 0) Make();
        }

        static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

        // ------------------------------------------------------------------ plates

        /// <summary>A plate as it is drawn at one end of its way: the two ends of it, each at its foot, its ridge and its head.</summary>
        internal struct Plate
        {
            public Vector3 P00, P01, P02, P10, P11, P12;
            public Vector3 Bands;
            public float Bright, Edges, Ends, Own, Phase;
            /// <summary>1: toned as the plates of the next year are, a little paler than the river's.</summary>
            public float Pale;

            public Vector3 Middle => 0.25f * (P00 + P02 + P10 + P12);
        }

        /// <summary>The plates of one strand, or of one crown, from west to east; Y says where it stands among the others.</summary>
        internal sealed class Strip
        {
            public NextBook.Strand Of;
            public float Y;
            public readonly List<Plate> Plates = new List<Plate>();
        }

        struct Piece
        {
            public Plate A, B;
            public float Delay, Flies, Roll;
            public Vector3 Bow;
        }

        readonly List<Piece> pieces = new List<Piece>();

        /// <summary>Every strand of the one picture goes into strands of the other, plate by plate in order: none is left behind, none appears from nothing.</summary>
        void Join(List<Strip> from, List<Strip> to, Func<int, float, (float delay, float flies, Vector3 bow, float roll)> how)
        {
            if (from.Count == 0 || to.Count == 0) return;
            int n = Mathf.Max(from.Count, to.Count);
            for (int k = 0; k < n; k++)
            {
                Strip a = from[k * from.Count / n], b = to[k * to.Count / n];
                if (a.Plates.Count == 0 || b.Plates.Count == 0) continue;
                int m = Mathf.Max(a.Plates.Count, b.Plates.Count);
                for (int j = 0; j < m; j++)
                {
                    (float delay, float flies, Vector3 bow, float roll) = how(k, j / (float)m);
                    pieces.Add(new Piece { A = a.Plates[j * a.Plates.Count / m], B = b.Plates[j * b.Plates.Count / m], Delay = delay, Flies = flies, Bow = bow, Roll = roll });
                }
            }
        }

        // ---- the river

        const int West = 30;   // loose plates west of the first measured year (NX_WEST)

        static float Hash(float x, float y)
        {
            Vector3 q = new Vector3(Frac(x * 0.1031f), Frac(y * 0.1031f), Frac(x * 0.1031f));
            float d = q.x * (q.y + 33.33f) + q.y * (q.z + 33.33f) + q.z * (q.x + 33.33f);
            q += new Vector3(d, d, d);
            return Frac((q.x + q.y) * q.z);
        }

        static float Frac(float v) => v - Mathf.Floor(v);

        static float Smoothstep(float a, float b, float x)
        {
            float u = Mathf.Clamp01((x - a) / (b - a));
            return u * u * (3 - 2 * u);
        }

        /// <summary>
        /// The known plates of the river as NxPlate.shader lays them (River there; keep the two alike) when the curtain stands at
        /// <paramref name="cut"/>: from where they can be seen to the curtain, a strip for every strand, the lowest first.
        /// </summary>
        static List<Strip> River(NextBook.Group g, float cut)
        {
            List<Strip> strips = new List<Strip>();
            Vector4 behind = NextStage.Behind(g);
            float first = g.First, known = g.Last - g.First + 1, len = NextGpu.Counts(SystemInfo.deviceType == DeviceType.Handheld).z;
            float Place(float year)
            {
                float d = year - behind.y;
                return behind.x + behind.z * (d >= 0 ? d : -behind.w * Mathf.Log(1 - d / behind.w));
            }

            float Year(float x)
            {
                float d = (x - behind.x) / behind.z;
                return behind.y + (d >= 0 ? d : -behind.w * (Mathf.Exp(Mathf.Min(60, -d / behind.w)) - 1));
            }

            (float year, float radius, float early) At(float x)
            {
                float year = Year(x), early = Mathf.Max(0, Place(first) - x), c = Mathf.Clamp(year - first, 0, known - 1);
                int i = (int)c, j = Mathf.Min(i + 1, (int)known - 1);
                float thick = Mathf.Lerp(g.Thick[i], g.Thick[j], c - i);
                return (year, Mathf.Max(0.10f, NextStage.Radius * thick) * (1 - 0.6f * Smoothstep(0, 5, early)), early);
            }

            Vector2 Angles(NextBook.Strand k, float year)
            {
                float c = Mathf.Clamp(year - first, 0, known - 1);
                int i = (int)c, j = Mathf.Min(i + 1, (int)known - 1);
                return new Vector2(Mathf.Lerp(k.From[i], k.From[j], c - i), Mathf.Lerp(k.To[i], k.To[j], c - i));
            }

            float coarse = Mathf.Max(first, Mathf.Floor((first + known - 46) / 10) * 10), tens = Mathf.Ceil((coarse - first) / 10 - 0.001f);
            float seen = Mathf.Max(NextStage.West, -1.45f * NextStage.HalfWidth), river = NextStage.River;
            foreach (NextBook.Strand k in g.Strands)
            {
                int s = k.Index;
                Strip strip = new Strip();
                Vector3 bands = NextGpu.Upto(k.Works);
                for (int i = 0; i < West + 84; i++)
                {
                    float x0, x1;
                    bool flat = false;
                    if (i < West)
                    {
                        x1 = Place(first) - (West - 1 - i) * len;
                        x0 = x1 - len;
                    }
                    else
                    {
                        float j = i - West, y0, y1;
                        if (j < tens)
                        {
                            y1 = coarse - 10 * (tens - 1 - j);
                            y0 = Mathf.Max(first, y1 - 10);
                            flat = true;
                        }
                        else
                        {
                            y0 = coarse + (j - tens);
                            y1 = y0 + 1;
                        }

                        if (y0 >= first + known - 1) break;
                        x0 = Place(y0);
                        x1 = Place(y1);
                    }

                    if (x0 >= cut - 0.02f || x1 < seen) continue;
                    x1 = Mathf.Min(x1, cut);
                    float mx = 0.5f * (x0 + x1), wide = x1 - x0;
                    var m = At(mx);
                    Vector2 am = Angles(k, m.year);
                    if (0.5f * m.radius * (Mathf.Sin(am.y) - Mathf.Sin(am.x)) < 0.0015f) continue;
                    float unknown = Mathf.Clamp01(m.early / 2.5f);
                    Vector3 Corner(int end, int side)
                    {
                        float joint = end > 0 ? x1 : x0, mid = 1 - Mathf.Abs(side);
                        var r = flat ? m : At(joint);
                        Vector2 a = flat ? am : Angles(k, r.year);
                        float half = 0.5f * r.radius * (Mathf.Sin(a.y) - Mathf.Sin(a.x));
                        float x = end > 0 && flat ? x1 - Mathf.Min(0.007f, 0.2f * wide) : joint;
                        x = Mathf.Min(x + mid * Mathf.Min(0.35f * half, Mathf.Min(0.3f * wide, 0.03f)), cut);
                        float gap = 0.93f - 0.55f * unknown;
                        x = Mathf.Lerp(mx, x, 1 - 0.6f * unknown);
                        gap += i < West ? 0 : 0.03f;
                        float turn = 0.5f * (a.x + a.y) + 0.5f * (a.y - a.x) * side * gap;
                        float outward = r.radius + mid * Mathf.Min(0.3f * half, 0.03f);
                        return new Vector3(x, river + NextStage.Bed(x).x + outward * Mathf.Sin(turn), NextStage.Bed(x).y - outward * Mathf.Cos(turn));
                    }

                    strip.Plates.Add(new Plate
                    {
                        P00 = Corner(0, -1), P01 = Corner(0, 0), P02 = Corner(0, 1), P10 = Corner(1, -1), P11 = Corner(1, 0), P12 = Corner(1, 1),
                        Bands = bands, Own = 0.38f + 0.24f * Hash(s + 0.5f, i), Phase = i * 0.085f + Hash(s, 9.1f),
                        Bright = Mathf.Exp(-1.5f * m.early) * Mathf.Lerp(0.62f, 1, Smoothstep(cut - 6, cut, mx)),
                        Edges = 0.22f + 0.78f * Mathf.Max(Smoothstep(1.25f, 1.5f, am.y), Smoothstep(1.25f, 1.5f, -am.x)),
                        Ends = flat ? 0.6f : 0.15f
                    });
                }

                if (strip.Plates.Count == 0) continue;
                Plate end = strip.Plates[strip.Plates.Count - 1];
                strip.Y = 0.5f * (end.P10.y + end.P12.y);
                strip.Of = k;
                strips.Add(strip);
            }

            strips.Sort((a, b) => a.Y.CompareTo(b.Y));
            return strips;
        }

        // ---- the crowns

        /// <summary>A crown that has a strand: where it is on the Tree, what it is called there, and where its name stood.</summary>
        struct Tag
        {
            public ChainNet.Node Node;
            public NextBook.Strand Strand;
            public Vector3 Crown, Name, Lies, Spot;
            public Vector2 Off;
            public bool Stands;
            public float Delay, Flies;
        }

        readonly List<Tag> tags = new List<Tag>();
        readonly Dictionary<string, Vector3> stood = new Dictionary<string, Vector3>();
        readonly List<(LabelSpec spec, Rect letters, float em)> shown = new List<(LabelSpec, Rect, float)>();

        /// <summary>Tree to work, or back: the crowns' shards are the strands' plates.</summary>
        void Crowns()
        {
            bool down = kind == Kind.FromTree;
            NextBook.Group g = NextState.Group;
            Camera cam = GraphRoot.Instance.Rig.Cam;
            float cut = NextStage.Curtain(g, NextState.Turned);
            List<Strip> river = River(g, cut);
            Matrix4x4 stage = Matrix4x4.Translate(NextStage.Transform.localPosition);

            List<(ChainNet.Node node, Strip strip, ChainForm.Body body, float x)> crowns = new List<(ChainNet.Node, Strip, ChainForm.Body, float)>();
            foreach ((string id, string strand) in Pairs)
            {
                ChainNet.Node n = ChainState.Net.Of(id);
                Strip strip = river.Find(r => r.Of.id == strand);
                if (n == null || !n.Here || strip == null) continue;
                ChainForm.Body b = ChainForm.Now.Of(n);
                if (b.Broad <= 0) continue;
                // the same place on both stages
                b.At = NextStage.Transform.InverseTransformPoint(ChainRoot.Still(b.At));
                crowns.Add((n, strip, b, b.At.x));
                river.Remove(strip);
            }

            crowns.Sort((a, b) => a.x.CompareTo(b.x));
            shown.Clear();
            if (down) labels.Shown(shown);
            for (int c = 0; c < crowns.Count; c++)
            {
                (ChainNet.Node n, Strip strip, ChainForm.Body b, float _) = crowns[c];
                taken.Add(n.Index);
                float rank = c / Mathf.Max(1f, crowns.Count - 1), delay = down ? 0.08f + 0.40f * rank : Draws + 0.05f + 0.30f * rank;
                List<Plate> shards = Shards(n, b, strip.Plates.Count);
                for (int j = 0; j < strip.Plates.Count; j++)
                {
                    float along = j / (float)strip.Plates.Count, chance = Hash(n.Index + 0.3f, j);
                    // lie down from the west to the edge; going back the edge's end leaves first
                    float wait = delay + (down ? 0.45f * along : 0.45f * (1 - along)) + 0.06f * chance;
                    Vector3 bow = new Vector3(-0.5f - 0.9f * rank, 0.7f + 0.5f * chance, -1.0f - 0.6f * rank);
                    pieces.Add(new Piece
                    {
                        A = down ? shards[j] : strip.Plates[j], B = down ? strip.Plates[j] : shards[j],
                        Delay = wait, Flies = 1.12f, Bow = bow, Roll = (chance - 0.5f) * 3.6f
                    });
                }

                string word = Short(n.name);
                Vector3 name = b.At + new Vector3(0, b.Tall + 0.22f, 0);
                if (down)
                {
                    foreach ((LabelSpec spec, Rect r, float em) in shown)
                    {
                        string said = spec.Text;
                        int stop = said.IndexOf('\n');
                        if (stop >= 0) said = said.Substring(0, stop);
                        if (said.Length < 4 && said != word || !n.name.StartsWith(said, StringComparison.Ordinal)) continue;
                        Ray ray = cam.ScreenPointToRay(r.center);
                        Plane flat = new Plane(NextStage.Transform.forward, NextStage.Transform.TransformPoint(b.At));
                        if (flat.Raycast(ray, out float far)) name = NextStage.Transform.InverseTransformPoint(ray.GetPoint(far));
                        word = said;
                        break;
                    }

                    stood[n.id] = name - b.At;
                    words[strip.Of.id] = word;
                }
                else
                {
                    if (stood.TryGetValue(n.id, out Vector3 off)) name = b.At + off;
                    if (words.TryGetValue(strip.Of.id, out string known)) word = known;
                    else words[strip.Of.id] = word;
                }

                Tag tag = new Tag { Node = n, Strand = strip.Of, Crown = b.At, Name = name, Lies = new Vector3(cut - (c % 2 == 0 ? 1.5f : 2.7f), strip.Y, -0.2f), Delay = delay, Flies = 1.45f };
                // going back, the name leaves from where it stands at the end of its road
                if (!down && NextLayer.Spot(strip.Of, out Vector3 spot, out Vector2 beside))
                {
                    tag.Spot = spot;
                    tag.Off = beside;
                    tag.Stands = true;
                }

                tags.Add(tag);
            }

            // names lie in the order of their strands and keep apart, about the river's middle
            tags.Sort((a, b) => a.Lies.y.CompareTo(b.Lies.y));
            for (int i = 0; i < tags.Count; i++)
            {
                Tag tag = tags[i];
                tag.Lies.y = NextStage.River + (i - 0.5f * (tags.Count - 1)) * 0.19f;
                tags[i] = tag;
            }

            // the strands no crown stands for come in from the west beside them, and leave that way
            foreach (Strip strip in river)
            {
                for (int j = 0; j < strip.Plates.Count; j++)
                {
                    float along = j / (float)strip.Plates.Count;
                    Plate away = Move(strip.Plates[j], new Vector3(-11, 0, 0));
                    pieces.Add(new Piece
                    {
                        A = down ? away : strip.Plates[j], B = down ? strip.Plates[j] : away,
                        Delay = down ? 0.85f + 0.3f * along : Draws + 0.05f + 0.3f * along, Flies = 0.95f
                    });
                }
            }
        }

        static Plate Move(Plate p, Vector3 by)
        {
            p.P00 += by; p.P01 += by; p.P02 += by; p.P10 += by; p.P11 += by; p.P12 += by;
            return p;
        }

        /// <summary>The first words of a name, as the Tree writes it.</summary>
        static string Short(string name)
        {
            foreach (string at in new[] { " and ", " of ", " (", "," })
            {
                int i = name.IndexOf(at, StringComparison.Ordinal);
                if (i > 0) name = name.Substring(0, i);
            }

            return name;
        }

        /// <summary>
        /// A crown as cut plates, as many as its strand has: they fill its round, matter below, life over it, mind on top, in the
        /// shares of its work. From west to east, so that the western ones lie down in the west.
        /// </summary>
        static List<Plate> Shards(ChainNet.Node n, ChainForm.Body b, int count)
        {
            float matter = n.works[0], life = n.works[1], mind = n.works[2], sum = Mathf.Max(1e-3f, matter + life + mind);
            List<(Vector3 at, float height)> places = new List<(Vector3, float)>();
            for (int i = 0; i < count; i++)
            {
                float u = 2 * Hash(n.Index, i + 0.5f) - 1, w = 2 * Hash(i + 0.5f, n.Index + 7) - 1, v = Hash(n.Index + 3, i + 2.5f);
                // the round of a crown seen from the side: flat below, domed above
                float high = Mathf.Sqrt(Mathf.Max(0, 1 - u * u)) * (v * 1.35f - 0.35f);
                places.Add((b.At + new Vector3(u * b.Broad * 0.95f, high * b.Tall, 0.45f * w * b.Broad * Mathf.Sqrt(Mathf.Max(0, 1 - u * u))), high));
            }

            List<float> heights = places.ConvertAll(p => p.height);
            heights.Sort();
            places.Sort((p, q) => p.at.x.CompareTo(q.at.x));
            float below = heights[Mathf.Clamp(Mathf.RoundToInt(count * matter / sum), 0, count - 1)],
                above = heights[Mathf.Clamp(Mathf.RoundToInt(count * (matter + life) / sum), 0, count - 1)];
            List<Plate> shards = new List<Plate>();
            float length = Mathf.Clamp(0.34f * b.Broad, 0.075f, 0.24f), wide = 0.24f * length;
            for (int i = 0; i < count; i++)
            {
                (Vector3 at, float height) = places[i];
                float tilt = (Hash(i, n.Index + 11) - 0.5f) * 0.9f;
                Vector3 along = new Vector3(Mathf.Cos(tilt), Mathf.Sin(tilt), 0), across = new Vector3(-along.y, along.x, 0);
                Vector3 Corner(int end, int side) => at + along * ((end - 0.5f) * length + (side == 0 ? 0.45f * wide : 0)) + across * (side * wide);
                // up to where matter, life and mind reach: one colour for one shard
                Vector3 bands = height < below ? new Vector3(2, 2, 2) : height < above ? new Vector3(-1, 2, 2) : new Vector3(-1, -1, 2);
                shards.Add(new Plate
                {
                    P00 = Corner(0, -1), P01 = Corner(0, 0), P02 = Corner(0, 1), P10 = Corner(1, -1), P11 = Corner(1, 0), P12 = Corner(1, 1),
                    Bands = bands, Own = Hash(i + 1.5f, n.Index), Phase = Hash(i, n.Index), Bright = 0.95f, Edges = 0.8f, Ends = 0.8f
                });
            }

            return shards;
        }

        // ---- the person

        /// <summary>Whoever was looked at when one went to "What next", their broad road, and the plates that flew from it: the way back is the same way.</summary>
        Pick person;

        NextBook.Strand theirs;
        readonly List<Plate> road = new List<Plate>();
        readonly List<Piece> walked = new List<Piece>();
        Tag walker;

        PersonSelf stoodSelf;

        /// <summary>Plates of the broad road of a person that fly.</summary>
        const int Steps = 32;

        /// <summary>A person's broad road turns into the road of their kind of work.</summary>
        void FromPerson()
        {
            NextBook.Group work = NextState.Book.Groups.Find(g => g.id == Work);
            PersonSelf self = stoodSelf;
            Transform stands = PersonRoot.Stage;
            PersonFieldLayer field = PersonFieldLayer.Now;
            if (work == null || self == null || stands == null || !stands.gameObject.activeSelf || field == null) return;
            (string node, string strand) = Array.Find(Pairs, p => p.node == self.Work.at);
            NextBook.Strand of = strand == null ? null : NextState.Book.Of(strand);
            // a kind of work with no strand of its own: the passage says nothing about it
            if (of == null) return;

            // across is x on their stage, ahead is z
            Vector3 On(Vector3 s) => NextStage.Transform.InverseTransformPoint(stands.TransformPoint(s));
            Vector3 bands = NextGpu.Upto(new Vector4(self.Work.tiers[0], self.Work.tiers[1], self.Work.tiers[2], 0));
            road.Clear();
            for (int k = 0; k < Steps; k++)
            {
                if (!field.Road(PersonRoads.Main, PersonRoads.Far * k / Steps, out Vector3 near, out float half) ||
                    !field.Road(PersonRoads.Main, PersonRoads.Far * (k + 0.85f) / Steps, out Vector3 far, out float wide)) return;
                Vector3 up = new Vector3(0, PersonRoads.Thick, 0), ahead = new Vector3(0, 0, 0.3f * (far.z - near.z));
                road.Add(new Plate
                {
                    P00 = On(near + new Vector3(-half, 0, 0)), P01 = On(near + up + ahead), P02 = On(near + new Vector3(half, 0, 0)),
                    P10 = On(far + new Vector3(-wide, 0, 0)), P11 = On(far + up + ahead), P12 = On(far + new Vector3(wide, 0, 0)),
                    Bands = bands, Bright = 0.8f, Edges = 0.9f, Ends = 0.6f, Pale = 1, Own = 0.38f + 0.24f * Hash(k, 3.5f), Phase = k * 0.085f
                });
            }

            person = new Pick { Kind = PersonState.Kind, Name = self.Work.Title, Data = self };
            stoodSelf = null;
            theirs = of;
            FrontierState.Year = FrontierState.Today;
            NextState.There(work);
            picture = NextPicture.River;
            FrontierMode.Forget(Mode.Next);
            NextStage.NoSwing();
            words.Clear();
            words[of.id] = string.IsNullOrEmpty(self.Work.Short) ? self.Work.Title : self.Work.Short;
            walked.Clear();
            walker = new Tag { Strand = of, Name = road[2].P01 + new Vector3(0, 0.12f, 0), Flies = 1.5f };
            Begin(Kind.FromPerson, 2.35f, 1.75f);
            came = true;
            rested = 0;
        }

        /// <summary>Their road is laid along the way their kind of work is expected to go, from the edge on; the river's strands come in beside it.</summary>
        void Walk()
        {
            NextBook.Group g = NextState.Group;
            NextGpu gpu = NextLayer.Gpu;
            if (g == null || gpu == null || theirs.Group != g) return;
            float cut = NextStage.Curtain(g, NextState.Turned), span = 0.8f * NextState.Span;
            List<Strip> river = River(g, cut);
            Strip own = river.Find(r => r.Of == theirs);
            float half = 0.05f;
            if (own != null)
            {
                Plate end = own.Plates[own.Plates.Count - 1];
                half = Mathf.Clamp(0.5f * (end.P12 - end.P10).magnitude, 0.045f, 0.12f);
            }

            Vector3 bands = NextGpu.Upto(theirs.Works), up = new Vector3(0, half, 0), front = new Vector3(0, 0, -0.03f);
            pieces.Clear();
            for (int k = 0; k < road.Count; k++)
            {
                float u = k / (float)road.Count;
                Vector3 near = gpu.Middle(theirs.Index, span * u), far = gpu.Middle(theirs.Index, span * (k + 0.82f) / road.Count), ahead = new Vector3(0.25f * (far.x - near.x), 0, 0) + front;
                Plate lies = new Plate
                {
                    P00 = near - up, P01 = near + ahead, P02 = near + up, P10 = far - up, P11 = far + ahead, P12 = far + up,
                    Bands = bands, Bright = 0.95f, Edges = 0.8f, Ends = 0.6f, Own = road[k].Own, Phase = road[k].Phase
                };
                pieces.Add(new Piece { A = road[k], B = lies, Delay = 0.1f + 0.35f * u, Flies = 1.2f, Bow = new Vector3(-0.4f, 0.6f, -0.9f) });
            }

            foreach (Strip strip in river)
            {
                for (int j = 0; j < strip.Plates.Count; j++)
                {
                    float along = j / (float)strip.Plates.Count;
                    pieces.Add(new Piece { A = Move(strip.Plates[j], new Vector3(-11, 0, 0)), B = strip.Plates[j], Delay = 0.95f + 0.25f * along, Flies = 0.7f });
                }
            }

            GraphRoot.Instance.Rig.FlyTo(NextStage.Opening(), 1.5f);
            walked.AddRange(pieces);
            walker.Lies = new Vector3(cut - 1.5f, own != null ? own.Y : NextStage.River, -0.2f);
            tags.Add(walker);
        }

        /// <summary>The same plates, the other way, the last that arrived first.</summary>
        void ToPerson()
        {
            float over = 0;
            foreach (Piece q in walked) over = Mathf.Max(over, q.Delay + q.Flies);
            for (int i = 0; i < walked.Count; i++)
            {
                Piece q = walked[i], back = q;
                (back.A, back.B) = (q.B, q.A);
                back.Delay = Draws + over - q.Delay - q.Flies;
                // their road goes home in step with the camera, which flies to their stage at once: later it would be out of the picture
                if (i < road.Count) (back.Delay, back.Flies) = (0.1f + 0.2f * i / road.Count, 1.35f);
                pieces.Add(back);
            }

            walker.Stands = NextLayer.Spot(theirs, out walker.Spot, out walker.Off);
            walker.Delay = Draws;
            words[theirs.id] = words.TryGetValue(theirs.id, out string word) ? word : theirs.Word;
            tags.Add(walker);
        }

        // ---- the next year

        readonly List<Strip> lanes = new List<Strip>(), guessed = new List<Strip>();
        Vector3 bladeFoot, bladeTop;
        float screenFrom = float.NaN;

        /// <summary>The roads of the next year and the river: the known plates gather and spread; what is guessed goes into the edge, or comes out of it.</summary>
        void FromYear(bool toYear)
        {
            NextBook.Group g = NextState.Group;
            float cut = NextStage.Curtain(g, NextState.Turned);
            lanes.Clear();
            guessed.Clear();
            if (!NextYear.Give(NextStage.Transform, lanes, guessed, out bladeFoot, out bladeTop)) return;
            List<Strip> river = River(g, cut);
            // in the middle of the way they are one river: every plate comes close to its height before it spreads
            Join(toYear ? river : lanes, toYear ? lanes : river, (k, along) => (toYear ? 0.18f + 0.14f * (1 - along) : 0.15f * along, toYear ? 0.70f : 0.75f, new Vector3(0, 0, -0.35f * Mathf.Sin(1.7f * k)), 0));
            foreach (Strip strip in guessed)
            {
                foreach (Plate p in strip.Plates)
                {
                    // into the edge at its own height: nothing of it stays beyond
                    Plate gone = p;
                    float y = p.Middle.y;
                    Vector3 to = new Vector3(bladeFoot.x + 0.02f, y, bladeFoot.z);
                    gone.P00 = gone.P01 = gone.P02 = gone.P10 = gone.P11 = gone.P12 = to;
                    float far = Mathf.Clamp01((p.Middle.x - bladeFoot.x) / 3f);
                    pieces.Add(new Piece { A = toYear ? gone : p, B = toYear ? p : gone, Delay = toYear ? 0.55f + 0.17f * far : 0.02f + 0.1f * (1 - far), Flies = toYear ? 0.4f : 0.38f });
                }
            }

            screenFrom = float.NaN;
        }

        /// <summary>
        /// The next year as plates, from what NextYear has laid out (places in pixels of its first view, <paramref name="on"/> puts
        /// them on the stage): the known roads, lane by lane, and what is guessed right of the blade, loose plates and the gates.
        /// </summary>
        internal static void Year(NextYear year, Func<float, float, Vector3> on, List<Strip> lanes, List<Strip> guessed)
        {
            for (int i = 0; i < year.Lanes; i++)
            {
                if (!year.Lane(i, out float[] y, out float[] there, out float lane, out float gate, out float gateWide, out float frame, out float thick, out float slot, out float start,
                        out float blade, out int tier)) continue;
                Vector3 bands = tier == 0 ? new Vector3(2, 2, 2) : tier == 1 ? new Vector3(-1, 2, 2) : new Vector3(-1, -1, 2);
                Plate Cut(float x, float y0, float y1, float half, float high, float bright)
                {
                    float point = Mathf.Min(1.2f * high, 0.6f * half);
                    return new Plate
                    {
                        P00 = on(x - half, y0 - high), P01 = on(x - half + point, y0), P02 = on(x - half, y0 + high),
                        P10 = on(x + half - point, y1 - high), P11 = on(x + half, y1), P12 = on(x + half - point, y1 + high),
                        Bands = bands, Bright = bright, Pale = 1, Edges = 0.7f, Ends = 0.5f, Own = 0.38f + 0.24f * Hash(i, x), Phase = Hash(i + 0.5f, x)
                    };
                }

                Strip known = new Strip { Y = lane };
                for (int k = 0; k < y.Length; k++)
                {
                    if (there[k] < 0.5f) continue;
                    float y0 = k > 0 && there[k - 1] > 0.5f ? 0.5f * (y[k] + y[k - 1]) : y[k], y1 = k < y.Length - 1 && there[k + 1] > 0.5f ? 0.5f * (y[k] + y[k + 1]) : y[k];
                    known.Plates.Add(Cut(start + (k + 0.5f) * slot, y0, y1, 0.47f * slot, thick, 1.05f * (0.76f + 0.36f * Mathf.Pow(k / (y.Length - 1f), 2))));
                }

                if (known.Plates.Count > 0) lanes.Add(known);
                Strip open = new Strip { Y = lane };
                float end = y[y.Length - 1];
                for (int k = 0; k < 4; k++)
                {
                    float x = blade + (k + 0.6f) * (gate - blade) / 4.4f;
                    open.Plates.Add(Cut(x, end, end, 0.22f * slot, 0.55f * thick, 0.75f));
                }

                // the gate: its two sills and its two posts
                float low = lane - 0.5f * frame, high = lane + 0.5f * frame, rim = 0.45f * thick;
                open.Plates.Add(Cut(gate + 0.5f * gateWide, low, low, 0.5f * gateWide, rim, 1.1f));
                open.Plates.Add(Cut(gate + 0.5f * gateWide, high, high, 0.5f * gateWide, rim, 1.1f));
                open.Plates.Add(Cut(gate + rim, lane, lane, rim, 0.5f * frame, 1.1f));
                open.Plates.Add(Cut(gate + gateWide - rim, lane, lane, rim, 0.5f * frame, 1.1f));
                guessed.Add(open);
            }

            lanes.Sort((a, b) => a.Y.CompareTo(b.Y));
        }

        // ------------------------------------------------------------------ the mesh

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 From, Up;
            public Vector4 Pale, A, B, C, D, E, F, G, H;
        }

        static readonly VertexAttributeDescriptor[] Parts =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord4, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord5, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord6, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord7, VertexAttributeFormat.Float32, 4)
        };

        Vertex[] vertices = new Vertex[0];
        int[] index = new int[0];

        /// <summary>Four triangles a plate, two on either side of its ridge, each with corners of its own so that it has one tone.</summary>
        static readonly (int end, int side, float turnA, float turnB, float turnC)[] Corners =
            Fill();

        static (int, int, float, float, float)[] Fill()
        {
            List<(int, int, float, float, float)> all = new List<(int, int, float, float, float)>();
            for (int side = -1; side <= 1; side += 2)
            {
                // a the ridge's start, b its end, c the far long side's end, d its start: as NxPlate.shader's Quad has them
                (int, int) a = (0, 0), b = (1, 0), c = (1, side), d = (0, side);
                foreach ((int e, int s) in new[] { a, b, c }) all.Add((e, s, 0.5f, 0, 0));
                foreach ((int e, int s) in new[] { a, c, d }) all.Add((e, s, 1, 0.5f, 0));
            }

            return all.ToArray();
        }

        void Make()
        {
            int per = Corners.Length, n = pieces.Count * per;
            if (vertices.Length < n)
            {
                vertices = new Vertex[n];
                index = new int[n];
                for (int i = 0; i < n; i++) index[i] = i;
            }

            for (int p = 0; p < pieces.Count; p++)
            {
                Piece q = pieces[p];
                Vector3 m0 = q.A.Middle, m1 = q.B.Middle;
                for (int k = 0; k < per; k++)
                {
                    (int end, int side, float ta, float tb, float tc) = Corners[k];
                    Vector3 bary = k % 3 == 0 ? new Vector3(1, 0, 0) : k % 3 == 1 ? new Vector3(0, 1, 0) : new Vector3(0, 0, 1);
                    Vector3 from = Of(q.A, end, side) - m0, to = Of(q.B, end, side) - m1;
                    vertices[p * per + k] = new Vertex
                    {
                        From = m0, Up = new Vector3(0.5f + 0.5f * side, q.A.Ends, q.B.Ends), Pale = new Vector4(q.A.Pale, q.B.Pale, 0, 0),
                        A = new Vector4(from.x, from.y, from.z, q.Delay), B = new Vector4(m1.x, m1.y, m1.z, q.Flies), C = new Vector4(to.x, to.y, to.z, q.Roll),
                        D = new Vector4(bary.x, bary.y, bary.z, q.B.Phase), E = new Vector4(ta, tb, tc, 0.5f * (q.A.Own + q.B.Own)),
                        F = new Vector4(q.A.Bands.x, q.A.Bands.y, q.A.Bands.z, q.A.Bright), G = new Vector4(q.B.Bands.x, q.B.Bands.y, q.B.Bands.z, q.B.Bright),
                        H = new Vector4(q.Bow.x, q.Bow.y, q.Bow.z, q.B.Edges)
                    };
                }
            }

            Mesh m = mesh.GetComponent<MeshFilter>().sharedMesh;
            m.Clear();
            const MeshUpdateFlags asItIs = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            m.SetVertexBufferParams(n, Parts);
            m.SetVertexBufferData(vertices, 0, 0, n, 0, asItIs);
            m.SetIndexBufferParams(n, IndexFormat.UInt32);
            m.SetIndexBufferData(index, 0, 0, n, asItIs);
            m.SetSubMesh(0, new SubMeshDescriptor(0, n), asItIs);
            m.bounds = NextGpu.Stage;
            shaped = true;
        }

        static Vector3 Of(in Plate p, int end, int side) => end == 0 ? side < 0 ? p.P00 : side > 0 ? p.P02 : p.P01 : side < 0 ? p.P10 : side > 0 ? p.P12 : p.P11;

        // ------------------------------------------------------------------ the edge

        static void Grow(float s) => Curtain(new Vector3(0, 0.5f * NextStage.Height, -0.1f) * (1 - s), new Vector3(1, s, s));

        static void Curtain(Vector3 position, Vector3 scale)
        {
            Transform c = NextLayer.Edge;
            if (c == null) return;
            c.localPosition = position;
            c.localScale = scale;
        }

        static Vector3 Screen(CameraPose pose, Camera cam, Vector3 world)
        {
            Quaternion turn = Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            Matrix4x4 view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(pose.Target - turn * Vector3.forward * pose.Distance, turn, Vector3.one).inverse;
            Vector4 p = cam.projectionMatrix * view * new Vector4(world.x, world.y, world.z, 1);
            return new Vector3((p.x / p.w + 1) * 0.5f * cam.pixelWidth, (p.y / p.w + 1) * 0.5f * cam.pixelHeight, p.w);
        }

        /// <summary>
        /// The blade of the next year and the curtain of the river are one edge: the curtain stands where the blade stands and goes,
        /// steadily on the screen whatever the camera does meanwhile, to its own place, or comes from there.
        /// </summary>
        void Glide(CameraRig rig)
        {
            if (rig.Cam == null || NextLayer.Edge == null) return;
            bool toYear = kind == Kind.ToYear;
            NextBook.Group g = NextState.Group;
            float cut = NextStage.Curtain(g, NextState.Turned), height = NextStage.Height;
            Vector3 river = new Vector3(cut, NextStage.River, NextStage.Bed(cut).y), year = 0.5f * (bladeFoot + bladeTop);
            if (bladeTop.y <= bladeFoot.y) return;
            Transform stage = NextStage.Transform;
            Vector3 Seen(CameraPose pose, Vector3 at) => Screen(pose, rig.Cam, stage.TransformPoint(at));
            if (float.IsNaN(screenFrom))
            {
                screenFrom = toYear ? Seen(rig.Pose, river).x : Seen(rig.Pose, year).x;
                screenTo = toYear ? Seen(NextYear.Pose(), year).x : Seen(NextStage.Opening(), river).x;
            }

            float e = Smooth(0, toYear ? 1.1f : 1.15f, t), want = Mathf.Lerp(screenFrom, screenTo, e), r = toYear ? e : 1 - e;
            Vector3 at = Vector3.Lerp(river, year, r);
            // the place across the stage that is seen there
            for (int i = 0; i < 3; i++)
            {
                float here = Seen(rig.Pose, at).x, beside = Seen(rig.Pose, at + Vector3.right).x;
                if (Mathf.Abs(beside - here) > 1e-3f) at.x += (want - here) / (beside - here);
            }

            // the curtain reaches from a tenth to nine tenths of the stage; the blade from the foot of its lanes to their top
            float scale = Mathf.Lerp(1, (bladeTop.y - bladeFoot.y) / (0.8f * height), r), foot = Mathf.Lerp(0.1f * height, bladeFoot.y, r);
            Curtain(new Vector3(at.x - cut, foot - 0.1f * height * scale, at.z - river.z), new Vector3(1, scale, 1));
        }

        float screenTo;

        // ------------------------------------------------------------------ names that fly

        /// <summary>Seconds a name rides from its strand to the end of the road that opens.</summary>
        const float Ride = 0.6f;

        const float NameSize = 15;

        readonly LabelSpec[] flying = new LabelSpec[20];
        readonly List<LabelSpec> specs = new List<LabelSpec>();

        void Words(CameraRig rig)
        {
            bool down = kind == Kind.FromTree || kind == Kind.FromPerson;
            if (!down && !Back)
            {
                return;
            }

            Camera cam = rig.Cam;
            Transform stage = NextStage.Transform;
            float unit = LabelSystem.UiScale;
            for (int i = 0; i < flying.Length; i++)
            {
                LabelSpec l = flying[i];
                if (i >= tags.Count || cam == null)
                {
                    l.Hidden = true;
                    continue;
                }

                Tag tag = tags[i];
                float u = Mathf.Clamp01((t - tag.Delay) / tag.Flies), e = u * u * u * (u * (u * 6 - 15) + 10), fly = Mathf.Sin(Mathf.PI * e);
                Vector3 from = down ? tag.Name : tag.Lies, to = down ? tag.Lies : tag.Name;
                Vector3 at = Vector3.Lerp(from, to, e) + new Vector3(-0.35f, 0.45f, -0.6f) * fly;
                // set from the left, as the river's own names are, so that it comes to lie exactly under its own; in flight it is centred
                l.Align = TextAlignmentOptions.Left;
                if (words.TryGetValue(tag.Strand.id, out string word)) labels.SetText(l, word);
                // on to the end of the road, where the river's own names stand, or back from there
                Vector3 spot = tag.Spot;
                Vector2 off = tag.Off;
                float ride = down ? (t > lands - 0.1f && NextLayer.Spot(tag.Strand, out spot, out off) ? Smooth(lands - 0.1f, lands + Ride - 0.05f, t) : 0)
                    : tag.Stands ? 1 - Smooth(0, Draws + 0.2f, t) : 0;
                l.PixelOffset = new Vector2(-0.5f * l.Width * (1 - ride), 0);
                if (ride > 0)
                {
                    Vector2 here = cam.WorldToScreenPoint(stage.TransformPoint(at)), stands = (Vector2)cam.WorldToScreenPoint(spot) + off * unit;
                    l.PixelOffset += (stands - here) * (ride / unit);
                }

                l.Data = stage.TransformPoint(at);
                l.Color = GraphStyle.Text;
                l.Hidden = !down && t > lands;
            }

            labels.MarkDirty();
        }

        void OnDestroy()
        {
            if (now == this) now = null;
            FrontierMode.Changed -= Turned;
        }
    }

    // What the passage takes from the tab of the next year: its roads as plates, its blade; and it holds its picture back while
    // plates stand in for it.
    public sealed partial class NextYear
    {
        internal static bool Give(Transform stage, System.Collections.Generic.List<Passage.Strip> lanes, System.Collections.Generic.List<Passage.Strip> guessed, out Vector3 foot, out Vector3 top)
        {
            foot = top = default;
            NextYear y = now;
            if (y == null || !y.built || y.picture == null || y.road15[0] == null) return false;
            Vector3 On(float x, float up) => stage.InverseTransformPoint(y.World(x, up));
            foot = On(y.room.Blade, y.room.Foot);
            top = On(y.room.Blade, y.room.Top);
            Passage.Year(y, On, lanes, guessed);
            return lanes.Count > 0;
        }

        internal int Lanes => lines.Length;

        /// <summary>A lane's known heights and which of them were measured, the picture's measures, in pixels of its first view.</summary>
        internal bool Lane(int i, out float[] y, out float[] there, out float lane, out float gate, out float gateWide, out float frame, out float thick, out float slot, out float start, out float blade, out int tier)
        {
            Line l = lines[i];
            Road r = road15[l.Index];
            y = r.Y;
            there = r.There;
            lane = RoadY(l);
            gate = room.Gate;
            gateWide = room.GateWide;
            frame = room.Frame;
            thick = room.Plate;
            slot = room.Slot;
            start = room.Start;
            blade = room.Blade;
            tier = l.Tier;
            return Shows(l);
        }

        internal static void Settle()
        {
            if (now != null) now.appear = 1;
        }

        /// <summary>Its picture and its words wait, and come back whole.</summary>
        internal static void Hold(bool held)
        {
            if (now == null || !now.built) return;
            now.roadsR.forceRenderingOff = now.rayR.forceRenderingOff = held;
            now.appear = held ? 0 : 1;
        }

        /// <summary>The head has left the picture to the left, 0 not at all to 1 wholly.</summary>
        internal static void Head(float away)
        {
            if (now == null || !now.built || now.head == null) return;
            bool gone = away >= 1;
            now.head.Off = gone;
            if (!now.head.Shown && !gone && away > 0) now.head.Shown = true;
            if (!gone)
            {
                now.Stand(now.room.Head - away * (now.room.Head + 0.9f * now.room.HeadHigh), 0);
                // as bright as at rest while it goes, though the words of the picture are held back
                now.head.Alpha = NextStage.Shown * NextStage.Shown;
                now.head.Tick();
                now.shown = -1;
            }
            else if (!NextState.Away) now.head.Shown = false;
        }
    }
}
