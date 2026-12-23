using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The agents of one person's mind (<see cref="PersonState.Agents"/>): small splinters of the stone in the head, cut from fourteen facets, that
    /// run errands and deal with each other; they are not people, and a name over them says so: helpers, programs that work for them. They come
    /// loose one after the other and sit round the head like birds; one at a time flies, four times as large, while the rest of the picture goes
    /// down to a third, and when it is home the picture returns: one flies up the river to the crown of the Tree this work hangs on, which lights,
    /// and brings home a small piece of the same shape and colours; one meets the splinter of somebody else half way, they circle in steps and
    /// flashes go to and fro; one stops before the open hand with what it has found, and only when light has run from the head down the arm into the
    /// hand does it go on (a payment stays with the person); one brings a slice for the ball they make together, and a whole ball leaves the hand.
    /// What is said of them stands in Data/frontier/agents.json (Tools/frontier/build_agents.py), one sentence at a time, beside the splinter that
    /// does it; a press on it says where it comes from. PnAgent.shader draws all of it from two meshes.
    /// </summary>
    public sealed class PersonAgents : GraphLayer
    {
        public const string Path = "Data/frontier/agents";

        public override int Order => 89;

        public override IEnumerable<string> RequiredTexts => new[] { Path };

        public static PersonAgents Now { get; private set; }

        sealed class Said
        {
            public string id, says, card, source;
        }

        sealed class Words
        {
            public string[] carries;
            public string carried;
            public Said[] words;
            public Said life, seen;

            /// <summary>Names: of the splinters, of whoever they deal with, of the ball they make, and of the thing made once and its copies.</summary>
            public string helpers, helpersAre, other, together, madeOne, madeMany;
        }

        Words data;

        /// <summary>How much light the rest of the picture has just now: a third while one of them is on its errand (PersonRoot).</summary>
        internal static float Dims { get; private set; } = 1;

        /// <summary>Before the first sets out, long enough to read who they are, and how long the picture stands as it was between two errands, seconds.</summary>
        const float Begins = 3.6f, Rests = 2.6f;

        /// <summary>The ball they make together has so many slices, each of four facets.</summary>
        const int Slices = 6;

        /// <summary>Which splinter is out (-1: none yet), on which kind of errand, how far into it it is (above 1: home, and the picture has returned), and which time.</summary>
        int out_ = -1, kind_, rounds;

        float way_;

        /// <summary>Which errand this is, counted through; how many slices have been brought to the ball, and at which errand the last one was.</summary>
        int errand_ = -1, brought, broughtAt = -1;

        /// <summary>The errand a shot list asked for (-1: they take turns), and when on their own clock it began.</summary>
        int ordered = -1;

        float orderedAt = -1;

        /// <summary>Whether agents can do a good part of the work of this output (judged).</summary>
        public static bool Carries(string output) => Now != null && Array.IndexOf(Now.data.carries, output) >= 0;

        public static string Carried => Now?.data.carried;

        /// <summary>Whether helpers are at work in this view and speak: then "What may come" and the small names in the sky step back (PersonWords).</summary>
        internal static bool Speaks
        {
            get
            {
                PersonSelf s = PersonState.Self;
                Lens door = FrontierState.Lens;
                return Now != null && s != null && PersonState.Agents && s.Work.Person && PersonState.Beside == null && !PersonState.Choosing && door != Lens.Power && door != Lens.Attention;
            }
        }

        /// <summary>The kinds of errand, in the order of their sentences, and how long one round of each takes, seconds.</summary>
        const int Find = 0, Bargain = 1, Pay = 2, Make = 3, Kinds = 4, Most = 6;

        static readonly float[] period = { 8.4f, 7.6f, 8.8f, 7.4f };

        static readonly string[] errands = { "find", "bargain", "pay", "make" };

        /// <summary>A round with posts in it goes on to the sky of the seen.</summary>
        const float PostPeriod = 8.8f;

        /// <summary>Where each rests between errands, metres from the middle of the head: above and beside it, clear of the river.</summary>
        static readonly Vector3[] homes =
        {
            new Vector3(-0.46f, 0.34f, 0.0f), new Vector3(-0.22f, 0.52f, 0.05f), new Vector3(0.24f, 0.48f, -0.10f),
            new Vector3(-0.62f, 0.16f, 0.05f), new Vector3(0.40f, 0.30f, 0.0f), new Vector3(-0.14f, 0.70f, -0.05f)
        };

        /// <summary>On a screen held upright they rest higher and further out, over the dark, not in the river.</summary>
        static readonly Vector3[] tallHomes = { new Vector3(-0.52f, 0.50f, 0), new Vector3(-0.20f, 0.76f, 0), new Vector3(0.24f, 0.90f, 0), new Vector3(-0.62f, 0.22f, 0) };

        // ---- the meshes: facets that write depth, and light (threads and soft shines) that is added

        const int Facets = 1300, Lights = 1700;

        Mesh mesh;
        GameObject go;
        readonly Vector3[] place = new Vector3[Facets * 3 + Lights * 4];
        readonly Vector4[] first = new Vector4[Facets * 3 + Lights * 4], second = new Vector4[Facets * 3 + Lights * 4];
        readonly Color[] colour = new Color[Facets * 3 + Lights * 4];
        int facets, lights, facetsWere, lightsWere;

        // ---- where things are in this frame, metres of the stage

        Vector3 head, mind, right, up, toEye;
        readonly Vector3[] palm = new Vector3[2], post = new Vector3[16];

        /// <summary>Where they meet the other one's, the other head, and the crown of the Tree that a finder goes to.</summary>
        Vector3 meet, far, crown;

        float crownWide;

        /// <summary>The colours of that crown, as shares of matter, life and knowledge.</summary>
        float[] crownTiers = { 0, 0, 1 };

        /// <summary>The joints the light of a payment runs along: head, nape, shoulder, elbow, wrist, palm.</summary>
        readonly Vector3[] arm = new Vector3[6];

        /// <summary>Where each splinter was drawn in this frame, and how large, for a finger that points at one.</summary>
        readonly Vector3[] drawnAt = new Vector3[Most];

        readonly bool[] drawn_ = new bool[Most];
        int posts;
        readonly int[] made = new int[16];
        bool posting, asleep;
        float dot = 1, bend = 1, least = 46, above;

        /// <summary>The height of the picture in units of the interface.</summary>
        float high = 1080;
        readonly float[] outward = new float[2];
        bool upright;
        int pays;

        float there, clock, much;
        int many = Most;
        PersonSelf whose, self;

        // ---- the words

        LabelSpec say, card, life, seen, helpers, pointed, other, together, madeOne, madeMany;
        readonly Stand saidAt = new Stand(), cardAt = new Stand(), lifeAt = new Stand(), seenAt = new Stand(), helpersAt = new Stand();

        /// <summary>Where the sentence stands from what it follows, in units of the interface, and what it follows.</summary>
        Vector2 aside, followed;

        int asideOf = -1;

        /// <summary>The sentence stands beside its splinter, there being no room over it.</summary>
        bool beside;
        readonly List<LabelSpec> all = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        LabelSystem labels;
        float larger = 1;
        bool dirty, shown;
        int word, carded;
        float wordFor = -1;
        static readonly Color Bright = new Color(0.94f, 0.96f, 1f), Quiet = new Color(0.72f, 0.77f, 0.88f);

        public override void Prepare(GraphContext ctx)
        {
            string text = ctx.Text(Path);
            data = text != null ? JsonConvert.DeserializeObject<Words>(text) : null;
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            all.Clear();
            sizes.Clear();
            larger = 1;
            there = clock = much = 0;
            word = carded = 0;
            wordFor = -1;
            shown = false;
            Dims = 1;
            out_ = -1;
            errand_ = broughtAt = -1;
            brought = 0;
            ordered = -1;
            orderedAt = -1;
            asideOf = -1;
            facetsWere = lightsWere = 0;
            if (PersonRoot.Stage == null || data == null) return;

            mesh = new Mesh { name = "PersonAgents" };
            mesh.MarkDynamic();
            mesh.subMeshCount = 2;
            int[] solid = new int[Facets * 3], added = new int[Lights * 6];
            for (int i = 0; i < solid.Length; i++) solid[i] = i;
            for (int i = 0; i < Lights; i++)
            {
                int v = Facets * 3 + 4 * i, t = 6 * i;
                added[t] = v;
                added[t + 1] = v + 1;
                added[t + 2] = v + 2;
                added[t + 3] = v + 2;
                added[t + 4] = v + 1;
                added[t + 5] = v + 3;
            }

            mesh.SetVertices(place);
            mesh.SetUVs(0, first);
            mesh.SetUVs(1, second);
            mesh.SetColors(colour);
            mesh.SetTriangles(solid, 0, false);
            mesh.SetTriangles(added, 1, false);
            mesh.bounds = new Bounds(new Vector3(0, 0, 6), new Vector3(80, 40, 80));

            Shader shader = Shader.Find("Why/PnAgent");
            Material cut = new Material(shader) { name = "PersonAgents", renderQueue = (int)RenderQueue.Geometry + 17 };
            cut.SetFloat("_Src", (float)BlendMode.One);
            cut.SetFloat("_Dst", (float)BlendMode.Zero);
            cut.SetFloat("_Depth", 1);
            Material glow = new Material(shader) { name = "PersonAgentLight", renderQueue = (int)RenderQueue.Transparent + 22 };
            glow.SetFloat("_Src", (float)BlendMode.One);
            glow.SetFloat("_Dst", (float)BlendMode.One);
            glow.SetFloat("_Depth", 0);
            go = new GameObject("Agents");
            go.transform.SetParent(PersonRoot.Stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { cut, glow };
            PersonBodies.Plain(r);
            go.SetActive(false);

            labels = ctx.Labels;
            say = Add(17, 8.6f, TextAlignmentOptions.Center, Bright, () => carded = carded == 1 ? 0 : 1);
            card = Add(14, 9.5f, TextAlignmentOptions.Center, Quiet, () => carded = 0);
            life = Add(16, 7.5f, TextAlignmentOptions.Center, Bright, () => carded = carded == 2 ? 0 : 2);
            seen = Add(17, 7.5f, TextAlignmentOptions.Center, Bright, () => carded = carded == 3 ? 0 : 3);
            helpers = Add(17, 8.2f, TextAlignmentOptions.Center, Bright, null);
            pointed = Add(17, 8.8f, TextAlignmentOptions.Center, Bright, null);
            other = Add(15, 8.0f, TextAlignmentOptions.Center, Quiet, null);
            together = Add(15, 8.1f, TextAlignmentOptions.Center, Bright, null);
            madeOne = Add(16, 8.3f, TextAlignmentOptions.Center, Bright, null);
            madeMany = Add(15, 8.0f, TextAlignmentOptions.Center, Quiet, null);
            labels.Replace(this, all);
            Now = this;
            FrontierShots.Setting("agents", v => PersonState.SetAgents(v != "0"));
            FrontierShots.Setting("errand", Order_);
            FrontierShots.Setting("agentcard", v => carded = int.TryParse(v, out int n) ? n : 0);
        }

        LabelSpec Add(float size, float priority, TextAlignmentOptions align, Color colour_, Action click)
        {
            LabelSpec s = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, Candidates = false, SizePx = size, Priority = priority, Align = align, Color = colour_, OnClick = click };
            all.Add(s);
            sizes.Add(size);
            return s;
        }

        /// <summary>One of the words of the agents: what lies behind it gives less light.</summary>
        internal static bool Says(LabelSpec s) => Now != null && !s.Hidden && Now.all.Contains(s);

        /// <summary>Starts one errand at once, and only that one until another is ordered; anything else lets them take turns again.</summary>
        void Order_(string v)
        {
            ordered = Array.IndexOf(errands, v);
            orderedAt = -1;
            if (ordered >= 0) PersonState.SetAgents(true);
        }

        /// <summary>The names of what is not a helper stand where no helper is out: the thing made once, where it leaves the hand, and its copies.</summary>
        void NameMade(bool stage)
        {
            bool stands = stage && PersonMade.Stands && !PersonState.Choosing && PersonRoot.Since > 1;
            // among the roads it stands under its name's side, over the dark and not over their plates
            Beneath(madeOne, stands && PersonMade.Grown > 0.9f, data.madeOne, PersonMade.At, 0.13f, PersonRoot.Door(Lens.Future) > 0.5f && !PersonRoot.Upright ? 46 : 0);
            bool copies = stands && PersonMade.Copied;
            Put(madeMany, copies, data.madeMany, copies ? Above(PersonMade.CopyAt, 46) : default, Vector2.zero);
        }

        /// <summary>A name by what it names: beside it where the screen is wide, over it where it is upright, for under it lies the arm; so far from its middle, metres.</summary>
        void Beneath(LabelSpec s, bool on, string text, Vector3 of, float reach, float lower = 0)
        {
            if (!on)
            {
                Put(s, false, null, default, Vector2.zero);
                return;
            }

            float size = s.SizePx, wide = PersonWords.Broad(text, size), out_ = reach * PersonRoot.PixelsPerMetre(of) / LabelSystem.UiScale;
            Vector2 p = PersonRoot.Seen(of);
            Vector2 at = PersonRoot.Upright ? new Vector2(p.x - 0.22f * wide, p.y - out_ - 1.1f * size) : new Vector2(p.x + out_ + 0.5f * wide + 22, p.y + lower);
            at.x = Mathf.Clamp(at.x, 0.5f * wide + 16, Mathf.Max(0.5f * wide + 16, PersonRoot.Width - 0.5f * wide - 16));
            Put(s, true, text, PersonRoot.Spot(at.x, at.y), Vector2.zero);
        }

        /// <summary>A name that gets a free place when the picture is at rest, and keeps it.</summary>
        void Name(LabelSpec s, Stand at, bool on, string text, Vector2 want) => Say(s, at, on, text, want, FrontierState.Lens);

        // ---------------------------------------------------------------- every frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null || PersonRoot.Stage == null) return;
            float dt = GraphTime.Delta;
            PersonCast cast = PersonCast.Now;
            PersonSelf s = PersonState.Self;
            bool stage = PersonRoot.Stage.gameObject.activeSelf && !PersonRoot.Leaving && s != null && cast?.Two[0].Self != null;
            bool on = stage && PersonState.Agents && s.Work.Person && PersonState.Beside == null;
            // another mind: its own come loose from its own stone, one after the other
            if (stage && s != whose)
            {
                whose = s;
                clock = 0;
                word = carded = 0;
                wordFor = -1;
            }
            there = Mathf.MoveTowards(there, on ? 1 : 0, dt / 0.8f);
            // at Power the hands are for the handles
            much = there * (stage ? PersonRoot.Came(2.8f, 3.6f) * (1 - PersonRoot.Door(Lens.Power)) * (1 - PersonRoot.Two) * PersonRoot.Show.x / Mathf.Max(0.1f, Dims) : 0);
            if (!stage || much <= 0.005f)
            {
                if (!on && there <= 0) clock = 0;
                Dims = Mathf.MoveTowards(Dims, 1, dt * 1.5f);
                if (go.activeSelf) go.SetActive(false);
                if (shown)
                {
                    shown = false;
                    foreach (LabelSpec l in all)
                    {
                        if (l != madeOne && l != madeMany) l.Hidden = true;
                    }

                    labels.MarkDirty();
                }

                dirty = false;
                if (stage)
                {
                    many = PersonRoot.Phone || PersonRoot.Upright ? Kinds : Most;
                    out_ = -1;
                    Around(cast, s, rig);
                    Settle(dt);
                }

                NameMade(stage);
                if (dirty) labels.MarkDirty();
                return;
            }

            if (!go.activeSelf) go.SetActive(true);
            if (!PersonState.Choosing && PersonRoot.Since > 3.4f) clock += dt;
            many = PersonRoot.Phone || PersonRoot.Upright ? Kinds : Most;
            Turns();
            Around(cast, s, rig);

            facets = lights = 0;
            Array.Clear(drawn_, 0, drawn_.Length);
            Lens door = FrontierState.Lens;
            // only at People: at the other doors the river and the roads are what is looked at
            bool flies = out_ >= 0 && way_ < (kind_ == Find ? 1.26f : 0.98f) && much > 0.6f && PersonRoot.Door(Lens.Money) < 0.5f && door != Lens.Attention && door != Lens.Power && PersonRoot.Door(Lens.Future) < 0.5f && !PersonState.Choosing;
            Dims = Mathf.MoveTowards(Dims, flies ? 0.34f : 1, dt * 1.5f);
            for (int k = 0; k < many; k++) Errand(k, cast);
            Goal();
            InHand();
            Brought();
            if (on) Beside(s);
            Send();

            shown = true;
            Speak(dt);
        }

        /// <summary>Where the head, the hands, the leaves, the posts and the meeting places are now.</summary>
        void Around(PersonCast cast, PersonSelf s, CameraRig rig)
        {
            PersonCast.One o = cast.Two[0];
            Camera cam = rig.Cam;
            Transform stage = PersonRoot.Stage;
            dot = Mathf.Max(0.8f, Mathf.Min(cam.pixelWidth, cam.pixelHeight) / 1080f);
            bend = PersonRoot.Upright ? 0.3f : 1;
            right = stage.InverseTransformDirection(cam.transform.right).normalized;
            up = stage.InverseTransformDirection(cam.transform.up).normalized;
            toEye = -stage.InverseTransformDirection(cam.transform.forward).normalized;
            upright = PersonRoot.Upright;
            high = cam.pixelHeight / LabelSystem.UiScale;
            head = o.Body.At(PersonJoint.Head);
            mind = o.Body.Mind.Middle;
            asleep = s.Asleep;
            self = s;
            for (int h = 0; h < 2; h++)
            {
                Vector3 p = o.Body.At(h == 0 ? PersonJoint.LeftPalm : PersonJoint.RightPalm);
                if (cast.Mine.On > 0) p = Vector3.Lerp(p, cast.Mine.Palm(h), cast.Mine.On);
                palm[h] = p;
            }

            Vector2 seenHead = PersonRoot.Seen(head);
            for (int h = 0; h < 2; h++) outward[h] = PersonRoot.Seen(palm[h]).x < seenHead.x ? -1 : 1;
            // payments wait at the hand on the left of the picture, where it is dark under it; it changes hands only when the other is well left
            if (PersonRoot.Seen(palm[1 - pays]).x < PersonRoot.Seen(palm[pays]).x - 60) pays = 1 - pays;
            // a splinter is never so small that it is lost, and never large beside a person who stands far off
            float tallAs = PersonRoot.PixelsPerMetre(head) * 1.72f / dot;
            least = Mathf.Min(upright ? 74 : 46, 0.11f * tallAs);
            above = PersonRoot.Door(Lens.Attention);

            Crown();

            // half way to whoever they deal with: up and to the left of the head, where the dark is; the other one comes from the far side of it
            Vector3 m = head + (PersonRoot.Upright ? new Vector3(-0.50f, 0.56f, 0) : new Vector3(-0.86f, 0.46f, 0));
            meet = Inside(m, upright ? 210 : 360);
            // and under the heading, however near one has come
            Vector2 seenM = PersonRoot.Seen(meet);
            // on an upright screen the sentence has to fit between the heading and the two
            float lowest = upright ? PersonWords.Head + 210 : 250;
            if (seenM.y < lowest) meet = PersonRoot.Spot(seenM.x, lowest);
            // the other one comes out of another head at the edge of the picture: nobody's name, two minds and two helpers
            Vector2 seenMeet = PersonRoot.Seen(meet);
            far = PersonRoot.Spot(upright ? 75 : 140, seenMeet.y - (upright ? 45 : 20));
            int side = pays;
            PersonJoint[] joints = side == 0 ? leftArm : rightArm;
            for (int i = 0; i < arm.Length; i++) arm[i] = o.Body.At(joints[i]);
            arm[arm.Length - 1] = palm[side];

            posts = 0;
            posting = false;
            PersonNet net = PersonState.Net;
            for (int i = 0; i < s.Does.Length && posts < post.Length; i++)
            {
                if (!s.Does[i] || net.Outputs[i].id == "kin-care") continue;
                posting |= net.Outputs[i].id == "content";
                made[posts] = i;
                post[posts++] = PersonWords.Light(i);
            }
        }

        static readonly PersonJoint[] leftArm = { PersonJoint.Head, PersonJoint.Nape, PersonJoint.LeftShoulder, PersonJoint.LeftElbow, PersonJoint.LeftWrist, PersonJoint.LeftPalm };
        static readonly PersonJoint[] rightArm = { PersonJoint.Head, PersonJoint.Nape, PersonJoint.RightShoulder, PersonJoint.RightElbow, PersonJoint.RightWrist, PersonJoint.RightPalm };

        /// <summary>A place that is seen at least so many units of the interface inside the picture.</summary>
        static Vector3 Inside(Vector3 at, float keep)
        {
            Vector2 p = PersonRoot.Seen(at);
            float x = Mathf.Clamp(p.x, keep, Mathf.Max(keep, PersonRoot.Width - keep));
            return Mathf.Abs(x - p.x) < 0.5f ? at : PersonRoot.Spot(x, p.y);
        }

        /// <summary>The crown of the Tree this work hangs on: its middle, how wide it is and what it is made of.</summary>
        void Crown()
        {
            ChainNet.Node own = PersonRoot.Crown();
            if (own == null || ChainGpu.Now == null)
            {
                crown = PersonRiverLayer.Dark;
                crownWide = 0.4f;
                return;
            }

            crown = PersonRoot.OnStage(ChainGpu.Now.At[own.Index]);
            crownWide = Mathf.Max(0.08f, ChainGpu.Now.Reach[own.Index] * PersonRoot.Scale);
            crownTiers = own.works;
        }

        // ---------------------------------------------------------------- the errands

        /// <summary>A round with posts goes on to the sky of the seen, only where that sky is looked at.</summary>
        bool Sends => posting && above > 0.5f;

        float Period(int kind) => kind == Make && Sends ? PostPeriod : period[kind];

        /// <summary>When a splinter comes loose: one after the other, quickly, and then it sits and waits for its turn.</summary>
        static float Loose(int k) => 0.2f * k;

        /// <summary>Where the one that is out is in its errand, 0 to 1, and which time it is its turn; false for all that wait.</summary>
        bool At(int k, out float f, out int round)
        {
            f = way_;
            round = rounds;
            return k == out_ && way_ < 1;
        }

        /// <summary>One errand at a time, in turn, or the one that was ordered over and over: who is out, and how far.</summary>
        void Turns()
        {
            out_ = -1;
            int errand;
            if (ordered >= 0)
            {
                // at once: they do not wait for the first of their turns
                if (orderedAt < 0 || clock < orderedAt) orderedAt = clock = Mathf.Max(clock, Begins);
                float long_ = Period(ordered) + Rests, t = clock - orderedAt;
                int n = Mathf.FloorToInt(t / long_);
                kind_ = ordered;
                out_ = ordered;
                rounds = n;
                way_ = (t - n * long_) / Period(ordered);
                errand = 1000 * (ordered + 1) + n;
            }
            else
            {
                float t = clock - Begins, cycle = 0;
                for (int kind = 0; kind < Kinds; kind++) cycle += Period(kind) + Rests;
                if (t < 0) return;
                int c = Mathf.FloorToInt(t / cycle);
                float r = t - c * cycle;
                int kind_of = 0;
                while (kind_of < Kinds - 1 && r >= Period(kind_of) + Rests) r -= Period(kind_of++) + Rests;
                int turn = c * Kinds + kind_of;
                kind_ = kind_of;
                out_ = turn % many;
                rounds = turn / many;
                way_ = r / Period(kind_of);
                errand = turn;
            }

            if (errand != errand_) errand_ = errand;
            // the slice is in its place
            if (kind_ == Make && posts > 0 && way_ >= Set && broughtAt != errand)
            {
                broughtAt = errand;
                brought++;
            }
        }

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3 - 2 * t);
        }

        static float Part(float f, float from, float to) => Mathf.Clamp01((f - from) / (to - from));

        static Vector3 Arc(Vector3 a, Vector3 b, Vector3 bow, float t) => Vector3.Lerp(a, b, t) + bow * Mathf.Sin(Mathf.PI * t);

        static Vector3 Cubic(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1 - t;
            return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
        }

        Vector3 Home(int k) => head + (upright ? tallHomes[k % Kinds] : homes[k]) + Vector3.up * (0.012f * Mathf.Sin(clock * 1.7f + 2 * k));

        /// <summary>A place so many metres up the river, a little over it.</summary>
        Vector3 River(float u, float lift)
        {
            PersonRiverLayer.Way(u, head.x, bend, out Vector3 at, out _, out _, out _);
            at.z += head.z * (1 - Mathf.Clamp01((u - 2.6f) / 8));
            at.y += lift;
            return at;
        }

        /// <summary>A hand's breadth over the river of money, metres; and how far up it a finder's way bends off to the crown.</summary>
        const float HandOver = 0.08f, Upriver = 12;

        /// <summary>Over the crown and to one side of it, where a finder looks: the crown stays in sight under it.</summary>
        Vector3 Over => crown + up * (1.1f * crownWide + Metres(crown, 0.55f * least * Out, 0)) - right * Metres(crown, 0.4f * least * Out, 0);

        /// <summary>Where a finder is so far into its round.</summary>
        Vector3 Finding(int k, float f)
        {
            Vector3 home = Home(k);
            if (f < 0.07f) return Arc(home, River(1.2f, HandOver), up * 0.08f, Ease(f / 0.07f));
            if (f < 0.30f)
            {
                float t = Ease(Part(f, 0.07f, 0.30f));
                return Vector3.Lerp(River(Mathf.Lerp(1.2f, Upriver, t), HandOver + 0.22f * Mathf.Sin(Mathf.PI * t)), Over, Ease(Part(t, 0.7f, 1)));
            }

            if (f < 0.56f)
            {
                // it looks about the crown, from one side to the other, and takes what it wants
                float t = Part(f, 0.30f, 0.56f);
                return Over + (right * (0.7f * Mathf.Sin(t * Mathf.PI * 3)) + up * (0.18f * Mathf.Sin(t * Mathf.PI * 6))) * (crownWide * (1 - Ease(Part(t, 0.8f, 1))));
            }

            // back down along the river of money, a hand's breadth over it all the way, and only at the end across to its place
            float back = Part(f, 0.56f, 0.93f);
            // near the head it lifts over it
            float u = Mathf.Lerp(Upriver, 0.3f, Mathf.Lerp(back, Ease(back), 0.5f));
            Vector3 on = River(u, HandOver + 0.12f * (1 - Ease(Part(u, 0.3f, 1.2f))));
            on = Vector3.Lerp(Over, on, Ease(Part(back, 0, 0.24f)));
            return Vector3.Lerp(on, home, Ease(Part(back, 0.92f, 1)));
        }

        /// <summary>The two circle each other widely enough that both are seen; less on a narrow screen.</summary>
        float Round_ => Mathf.Max(0.16f, Metres(meet, (upright ? 0.65f : 0.9f) * least * Out, 0));

        /// <summary>Where one that bargains is; theirs: the splinter of the other one, which comes from the far side.</summary>
        Vector3 Bargaining(int k, float f, bool theirs)
        {
            float round = Round_;
            float turn = theirs ? Mathf.PI : 0;
            if (f >= 0.24f)
            {
                // they circle each other in steps of a sixth
                float t = Part(f, 0.24f, 0.66f) * 6;
                int step = Mathf.Min(5, (int)t);
                turn += Mathf.PI / 3 * (step + (t >= 6 ? 1 : Ease(Part(t - step, 0, 0.55f))));
            }

            Vector3 at = meet + (right * Mathf.Cos(turn) + up * (0.75f * Mathf.Sin(turn))) * round;
            if (f < 0.24f)
            {
                Vector3 from = theirs ? far : Home(k);
                return Arc(from, at, up * (theirs ? -0.10f : 0.16f), Ease(f / 0.24f));
            }

            if (f < 0.72f) return at;
            if (theirs) return Arc(at, far, up * 0.12f, Ease(Part(f, 0.72f, 0.90f)));
            return Arc(at, Home(k), up * 0.14f, Ease(Part(f, 0.72f, 0.95f)));
        }

        /// <summary>Where one that pays stops: before the open hand, short of it and not on it, clear of whoever stands beside.</summary>
        Vector3 Waiting => Inside(palm[pays] + up * Metres(palm[pays], 2.4f * least, 0.3f) + toEye * 0.14f + right * (outward[pays] * Metres(palm[pays], 1.6f * least, 0.15f)), upright ? 100 : 120);

        /// <summary>Where one that pays is: down from the head, waiting before the hand, and on its way again only when the light has arrived.</summary>
        Vector3 Paying(int k, float f)
        {
            Vector3 wait = Waiting;
            if (f < 0.20f) return Arc(Home(k), wait, right * (0.30f * outward[pays]) + up * 0.1f, Ease(f / 0.20f));
            // asleep the hand never answers, and it goes back as it came
            float goes = asleep ? 0.88f : 0.80f;
            if (f < goes) return wait + up * (0.008f * Mathf.Sin(clock * 3));
            return Arc(wait, Home(k), right * (0.30f * outward[pays]) + up * 0.2f, Ease(Part(f, goes, 1)));
        }

        // ---------------------------------------------------------------- the thing that is made

        /// <summary>
        /// The thing of their work: one closed cut stone of twenty four facets, a point below, a girdle of six, a smaller ring above it and a low
        /// cap; its height is 1. A slice is a sixth of it, from the point to the cap: what a helper brings. Pressed flat it is a crown of the
        /// Tree, and the piece a finder takes home from one.
        /// </summary>
        const int Cuts = 24;

        static readonly Vector3[] stone = new Vector3[Cuts * 3], lit = new Vector3[Cuts];

        static PersonAgents()
        {
            Vector3 foot = new Vector3(0, -0.52f, 0), cap = new Vector3(0, 0.48f, 0);
            Vector3 Girdle(int i) => Round(i * 60, 0.56f, i % 2 == 0 ? 0.04f : -0.04f);
            Vector3 Crown(int i) => Round(i * 60 + 30, 0.36f, 0.32f);
            int n = 0;
            void Cut(Vector3 a, Vector3 b, Vector3 c, Vector3 turns)
            {
                lit[n] = turns;
                stone[3 * n] = a;
                stone[3 * n + 1] = b;
                stone[3 * n + 2] = c;
                n++;
            }

            // light only where it turns: the girdle, and the rim of the cap
            for (int i = 0; i < 6; i++) Cut(foot, Girdle(i + 1), Girdle(i), new Vector3(1, 0, 0));
            for (int i = 0; i < 6; i++)
            {
                Cut(Girdle(i), Girdle(i + 1), Crown(i), new Vector3(0, 0, 1));
                Cut(Girdle(i + 1), Crown(i + 1), Crown(i), new Vector3(1, 0, 0));
            }

            for (int i = 0; i < 6; i++) Cut(Crown(i), Crown(i + 1), cap, new Vector3(0, 0, 1));
        }

        static Vector3 Round(float degrees, float out_, float high) => new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad) * out_, high, Mathf.Cos(degrees * Mathf.Deg2Rad) * out_);

        /// <summary>The facets of a slice: at the point, two round the girdle and one of the cap.</summary>
        static int Facet_(int slice, int i) => i == 0 ? slice : i == 1 ? 6 + 2 * slice : i == 2 ? 7 + 2 * slice : 18 + slice;

        /// <summary>When in a maker's round its slice is in place.</summary>
        const float Set = 0.55f;

        /// <summary>How high the finished thing is, metres: seen as a thing, and never larger than a hand holds well.</summary>
        float Whole(Vector3 at) => Metres(at, 1.6f * least, 0.17f);

        /// <summary>Where the thing is held: just over the hand.</summary>
        Vector3 Seat(int h) => palm[h] + Vector3.up * (0.04f + 0.55f * Whole(palm[h])) + toEye * 0.07f + right * (0.06f * outward[h]);

        /// <summary>The ball is made in the other hand than the one that pays.</summary>
        const int Holds = 1;

        /// <summary>How many slices the ball has that are in place before the errand under way brings one.</summary>
        static int Before(int brought) => brought % 2 == 0 ? Slices - 1 : Slices - 2;

        /// <summary>How the ball stands: the next gap toward the eye, rocking a little.</summary>
        Quaternion Turned(int gap)
        {
            float yaw = Mathf.Atan2(toEye.x, toEye.z) * Mathf.Rad2Deg - (gap * 60 + 30) + 16 + 7 * Mathf.Sin(0.8f * clock);
            return Quaternion.AngleAxis(-18, right) * Quaternion.AngleAxis(yaw, Vector3.up);
        }

        static Color Tier(int j, float[] tiers)
        {
            float share = Mathf.Repeat(0.6180340f * (j + 1), 1);
            return share < tiers[0] ? GraphStyle.Matter : share < tiers[0] + tiers[1] ? GraphStyle.Life : Mind;
        }

        /// <summary>One facet of a stone at a place, so high, turned so, pressed by so much.</summary>
        void Cut(int j, Vector3 middle, Quaternion turned, float tall, float flat, Color colour_, float light, float edge = 0.7f)
        {
            Vector3 On(Vector3 p) => middle + turned * new Vector3(p.x, p.y * flat, p.z) * tall;
            Vector3 a = On(stone[3 * j]), b = On(stone[3 * j + 1]), c = On(stone[3 * j + 2]);
            // one seen from inside, through a gap, lies in shadow: or a ball with a slice missing would look whole
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, (a + b + c) / 3 - middle) < 0) n = -n;
            if (Vector3.Dot(n, toEye) < 0)
            {
                light *= 0.22f;
                edge = 0;
            }

            Facet(a, b, c, colour_, light, lit[j] * edge, PersonLaw.Chance(j, 97), true);
        }

        /// <summary>A crown of the Tree as a cut hull, and the piece taken from one: the same shape, the same colours.</summary>
        void Hull(Vector3 middle, float tall, float light, float white)
        {
            Quaternion turned = Quaternion.AngleAxis(-26, right) * Quaternion.AngleAxis(20, Vector3.up);
            const float flat = 0.30f;
            for (int j = 0; j < Cuts; j++) Cut(j, middle, turned, tall, flat, Color.Lerp(Tier(j, crownTiers), White, white), light, 1);
            // its rim: six corners, so that the pad and the piece off it are seen to be one shape
            Vector3 Corner(int i) => middle + turned * Round(i * 60, 0.57f, (i % 2 == 0 ? 0.04f : -0.04f) * flat) * tall + toEye * (0.02f * tall);
            float thick = Mathf.Clamp(0.02f * tall * PersonRoot.PixelsPerMetre(middle) / dot, 1.2f, 2.6f);
            for (int i = 0; i < 6; i++) Strip(Corner(i), Corner(i + 1), thick, Color.Lerp(Mind, White, 0.7f), 0.8f * light, 0.8f * light);
        }

        /// <summary>
        /// The thing in the hand that they make together: some slices are in place and the rest are a gap; a maker brings the next. A ball that
        /// is whole leaves the hand, up and on to those who pay, and the next is begun.
        /// </summary>
        void InHand()
        {
            if (posts == 0) return;
            const int h = Holds;
            bool making = out_ >= 0 && kind_ == Make && way_ < 1;
            // while the maker of this errand is out, its slice is counted only when it is in place
            bool placed = making && broughtAt == errand_;
            int of_ = placed ? brought - 1 : brought, closed = Before(of_) + (placed ? 1 : 0);
            float leaves = placed && closed == Slices ? Part(way_, 0.64f, 0.97f) : out_ >= 0 && broughtAt == errand_ && kind_ == Make && closed == Slices ? 1 : 0;
            // a whole one that has left: the next is there, begun
            if (broughtAt >= 0 && !making && Before(brought - 1) + 1 == Slices) closed = Before(brought);
            float born = Ease((clock - 0.9f) / 0.9f), grown = Mathf.Min(much, born), whole = Whole(palm[h]);
            if (grown < 0.02f) return;
            Vector3 seat = Seat(h);
            float light = Mathf.Min(1, 1.5f * much);
            if (leaves >= 1)
            {
                closed = Before(brought);
                grown *= Ease(Part(way_, 0.97f, 1.25f));
                leaves = 0;
                if (grown < 0.02f) return;
            }

            Vector3 middle = seat;
            float tall = whole * grown;
            if (leaves > 0)
            {
                // away: up out of the hand and along the river to those who pay
                Vector3 to = River(3.2f, 0.35f), over = seat + up * 0.55f + right * (0.15f * outward[h]);
                middle = Vector3.Lerp(Vector3.Lerp(seat, over, Ease(leaves)), Vector3.Lerp(over, to, Ease(leaves)), Ease(leaves));
                tall *= Mathf.Lerp(1, 0.55f, leaves);
                light *= 1 - Ease(Part(leaves, 0.82f, 1));
                Vector3 On(float t) => Vector3.Lerp(Vector3.Lerp(seat, over, t), Vector3.Lerp(over, to, t), t);
                float gone = Ease(leaves), from = Mathf.Max(0, gone - 0.25f);
                Vector3 was = On(from);
                for (int i = 1; i <= 8; i++)
                {
                    Vector3 p = On(Mathf.Lerp(from, gone, i / 8f));
                    Strip(was, p, 3.4f, White, 0.6f * light * (i - 1) / 8, 0.6f * light * i / 8);
                    was = p;
                }
            }

            int gap = Mathf.Min(Slices - 1, closed);
            Quaternion turned = leaves > 0 ? Turned(Slices - 1) * Quaternion.AngleAxis(300 * leaves, Vector3.up) : Turned(gap);
            float[] tiers = self.Work.tiers;
            float fresh = placed && leaves <= 0 ? 1 - Ease(Part(way_, Set + 0.02f, Set + 0.25f)) : 0;
            for (int s = 0; s < closed; s++)
            {
                bool newest = s == closed - 1 && fresh > 0;
                for (int i = 0; i < 4; i++)
                {
                    int j = Facet_(s, i);
                    Color tier = Tier(j, tiers);
                    Cut(j, middle, turned, tall, 1, newest ? Color.Lerp(tier, White, fresh) : tier, light * (newest ? 0.95f + 1.3f * fresh : 0.95f), leaves > 0 ? 1 : 0.7f);
                }
            }

            // what is still to come: only its edges, so that the gap is seen
            for (int s = closed; s < Slices; s++)
            {
                for (int i = 0; i < 4; i++)
                {
                    int j = Facet_(s, i);
                    for (int e = 0; e < 3; e++)
                    {
                        Vector3 a = middle + turned * stone[3 * j + e] * tall, b = middle + turned * stone[3 * j + (e + 1) % 3] * tall;
                        Strip(a, b, 1.3f, Mind, 0.34f * light, 0.34f * light);
                    }
                }
            }

            float wide = tall * PersonRoot.PixelsPerMetre(middle) / dot;
            Glow(middle, 0.8f * wide, Mind, (making ? 0.3f : 0.12f) * light);
            if (fresh > 0) Glow(middle, 0.9f * wide, White, 0.32f * fresh * light);
        }

        /// <summary>Where one that makes is: from the head with a slice, round the ball, and home; while posts are made it goes on to the seen.</summary>
        Vector3 Making(int k, float f, int round)
        {
            const int h = Holds;
            Vector3 seat = Seat(h);
            float wide = 0.6f * Whole(palm[h]) + 0.5f * Metres(palm[h], least * Out, 0);
            Vector3 Circling(float t)
            {
                float a = 2.0f - Mathf.PI * 1.5f * t * outward[h];
                return seat + (right * (1.2f * Mathf.Cos(a)) + up * (0.45f + 0.65f * Mathf.Sin(a)) + toEye * 0.3f) * wide;
            }

            if (f < 0.28f) return Arc(Home(k), Circling(0), up * 0.22f, Ease(f / 0.28f));
            if (f < 0.66f) return Circling(Part(f, 0.28f, 0.66f));
            Vector3 from = Circling(1);
            if (!Sends) return Arc(from, Home(k), up * 0.20f, Ease(Part(f, 0.66f, 0.96f)));

            // up to where the seen are; most come back dark, straight down
            Vector3 high = High(Post(seat, round, h));
            if (f < 0.80f) return Arc(from, high, right * -0.18f, Ease(Part(f, 0.66f, 0.80f)));
            float t = Part(f, 0.80f, 1);
            return Vector3.Lerp(high, Home(k), t * t) + right * (0.05f * Mathf.Sin(9 * t + k) * (1 - t));
        }

        /// <summary>The slice on its way: with the one that brings it, the same facets in the same colours, then over into its gap.</summary>
        void Bringing(Vector3 at, float f, float light)
        {
            if (posts == 0 || f >= Set) return;
            const int h = Holds;
            int gap = Before(brought);
            Vector3 seat = Seat(h);
            float tall = Whole(palm[h]), slot = Ease(Part(f, 0.40f, Set));
            Quaternion turned = Turned(gap);
            // the middle of the slice, seen from the middle of the ball
            float middle_ = (gap * 60 + 30) * Mathf.Deg2Rad;
            Vector3 within = turned * new Vector3(Mathf.Sin(middle_), 0, Mathf.Cos(middle_)) * (0.34f * tall);
            // held under it, on the side of the ball
            Vector3 held = at + (seat - at).normalized * Mathf.Min((seat - at).magnitude, Metres(at, 0.55f * least * Out, 0)) - within;
            Vector3 middle = Vector3.Lerp(held, seat, slot);
            float born = Ease(Part(f, 0.01f, 0.10f));
            for (int i = 0; i < 4; i++)
            {
                int j = Facet_(gap, i);
                Cut(j, middle + within * (1 - born), turned, tall * born, 1, Color.Lerp(Tier(j, self.Work.tiers), White, 0.18f), 1.25f * light, 1);
            }

            Glow(middle + within, 0.45f * tall * PersonRoot.PixelsPerMetre(seat) / dot, White, 0.22f * light * born);
        }

        /// <summary>The goal of the errand under way, marked by light: the crown, the other one's splinter, the hand.</summary>
        void Goal()
        {
            if (out_ < 0 || way_ >= 1 || much <= 0.3f) return;
            float f = way_;
            if (kind_ == Find) Crowned(f);
            else if (kind_ == Bargain)
            {
                float on = Ease(Part(f, 0.10f, 0.24f)) * (1 - Ease(Part(f, 0.70f, 0.82f)));
                if (on > 0.01f) Glow(Bargaining(out_, f, true), 90, Theirs, 0.32f * much * on);
            }
            else if (kind_ == Pay)
            {
                float on = Ease(Part(f, 0.16f, 0.24f)) * (1 - Ease(Part(f, 0.50f, 0.60f)));
                if (on > 0.01f) Glow(palm[pays] + toEye * 0.12f, 34, Mind, (0.45f + 0.15f * Mathf.Sin(4 * clock)) * much * on);
            }
        }

        /// <summary>The crown this work hangs on lights up; a piece of the same shape comes off it and goes home with the finder, into the mind.</summary>
        void Crowned(float f)
        {
            float on = Ease(Part(f, 0.22f, 0.32f)) * (1 - Ease(Part(f, 0.60f, 0.74f)));
            float tall = 2.2f * crownWide;
            if (on > 0.01f)
            {
                Hull(crown + toEye * (0.4f * crownWide), tall * Mathf.Lerp(0.7f, 1, on), 1.35f * much * on, 0);
                Glow(crown, 1.7f * crownWide * PersonRoot.PixelsPerMetre(crown) / dot, Mind, 0.34f * much * on);
            }

            if (f < 0.38f) return;
            Vector3 at = Finding(out_, f);
            float taken = Ease(Part(f, 0.38f, 0.52f)), home = Ease(Part(f, 0.93f, 1));
            float small = Metres(at, 1.2f * least, 0);
            Vector3 held = at - up * Metres(at, 0.62f * least * Out, 0);
            Vector3 piece = Arc(crown, held, up * (0.4f * crownWide), taken);
            piece = Vector3.Lerp(piece, mind, home);
            float size = Mathf.Lerp(Mathf.Lerp(tall, small, taken), 0.3f * small, home);
            Hull(piece, size, 1.25f * much * (1 - 0.6f * home), 0.05f);
            Glow(piece, 0.6f * size * PersonRoot.PixelsPerMetre(piece) / dot, Color.Lerp(Mind, White, 0.5f), 0.3f * much * taken);
            if (f > 0.95f) PersonCast.Now.Two[0].Body.Mind.Light(Shard(out_), White, much * Part(f, 0.95f, 1));
        }

        /// <summary>Where a finished thing rises to: up from the hand, a little out on the side of that hand and toward the light of what it
        /// is, so that nothing is carried across the face.</summary>
        Vector3 Post(Vector3 from, int round, int h)
        {
            Vector3 way = up * 0.9f + right * (0.45f * outward[h]);
            if (posts > 0)
            {
                Vector3 p = post[(round % posts + posts) % posts] - from;
                if (Vector3.Dot(p.normalized, right) * outward[h] >= 0.15f) way = way.normalized * 0.65f + p.normalized * 0.35f;
            }

            return from + way.normalized * 0.30f;
        }

        /// <summary>Where one that goes to be seen turns back: over the person, and behind the door to attention well up among the points.</summary>
        Vector3 High(Vector3 to)
        {
            Vector3 near = to + new Vector3(-0.15f, 1.3f, 0.3f);
            if (above < 0.01f) return near;
            Vector2 p = PersonRoot.Seen(head);
            return Vector3.Lerp(near, PersonRoot.Spot(p.x + 70, 560), above);
        }

        Vector3 Where(int k, float f, int round) => kind_ == Find ? Finding(k, f) : kind_ == Bargain ? Bargaining(k, f, false) : kind_ == Pay ? Paying(k, f) : Making(k, f, round);

        /// <summary>How much larger the one that is out is than those that wait.</summary>
        /// <summary>How many times larger the one that is out is than one that sits; less on an upright screen, where it would cover the rest.</summary>
        float Out => upright ? 2.7f : 3.3f;

        static readonly Color Mind = new Color(0.22f, 0.45f, 1.0f), Theirs = new Color(0.56f, 0.66f, 0.95f), White = new Color(0.90f, 0.94f, 1f);

        /// <summary>One splinter of the mind on its errand: it, the thread it draws and what it leaves.</summary>
        void Errand(int k, PersonCast cast)
        {
            float born = (clock - Loose(k)) / 0.7f;
            if (born < 0)
            {
                // it is about to come loose: its shard shines
                if (born > -0.7f) cast.Two[0].Body.Mind.Light(Shard(k), Mind, much);
                return;
            }

            if (!At(k, out float f, out int round))
            {
                // waiting: it sits by the head like a bird, turns a little and looks about
                Vector3 sits = Home(k);
                if (born < 1) sits = Vector3.Lerp(cast.Two[0].Body.Mind.Shard(Shard(k)), sits, Ease(born));
                Vector3 looks = (up + right * (homes[k].x < 0 ? -0.6f : 0.6f) + toEye * 0.2f + right * (0.15f * Mathf.Sin(0.7f * clock + 2 * k))).normalized;
                Splinter(sits, looks, 0.9f * clock + 2.1f * k, 1, Mind, 0.8f * much * Mathf.Min(1, born), 0);
                drawnAt[k] = sits;
                drawn_[k] = true;
                return;
            }

            int kind = kind_;

            Vector3 at = Where(k, f, round), ahead = Where(k, Mathf.Min(1, f + 0.012f), round) - Where(k, Mathf.Max(0, f - 0.012f), round);
            float light = 1, white = 0;
            // out of the stone the first time
            if (born < 1)
            {
                at = Vector3.Lerp(cast.Two[0].Body.Mind.Shard(Shard(k)), at, Ease(born));
                light = 0.4f + 0.6f * born;
                cast.Two[0].Body.Mind.Light(Shard(k), Mind, much * (1 - born));
            }

            // as it sets out the stone tells it what is wanted: a thread to it, the stronger while that is what is said
            float tells = born >= 1 ? 1 - Ease(Part(f * Period(kind), 0.25f, 0.9f)) : 1 - Ease(Part(born, 0.7f, 1));
            float knows = kind == Make && wordFor >= 0 ? Ease(wordFor / 0.6f) : 0;
            // a finder's thread lets go of it early: its way is seen behind it, and no string
            float reaches = (at - mind).magnitude;
            if (kind == Find) tells *= 1 - Ease(Part(reaches, 0.30f, 0.55f));
            // nor is any thread long on the screen: close by, one far off would be a wire across the picture
            float onScreen = reaches * PersonRoot.PixelsPerMetre(mind) / dot;
            tells = Mathf.Max(0.65f * tells, 0.55f * knows) * (1 - Ease(Part(reaches, 0.72f, 1.0f))) * (1 - Ease(Part(onScreen, 300, 420)));
            if (tells > 0.01f)
            {
                Vector3 was_ = mind, over = up * (0.14f * (at - mind).magnitude);
                for (int i = 1; i <= 10; i++)
                {
                    Vector3 p = Arc(mind, at, over, i / 10f);
                    Strip(was_, p, 1.1f, Color.Lerp(Mind, White, 0.25f), much * tells * (1 - 0.055f * (i - 1)), much * tells * (1 - 0.055f * i));
                    was_ = p;
                }
                if (knows > 0) cast.Two[0].Body.Mind.Light(Shard(k), White, much * knows);
            }

            // the one that is out is far larger than those that wait, and grows and shrinks as it leaves and comes home
            float size = 1 + (Out - 1) * Ease(f / 0.08f) * (1 - Ease(Part(f, 0.92f, 1)));
            // one on its way to be seen behind the door to attention: large enough to be found among the points, white edged, a trail behind it
            float rises = kind == Make && Sends ? above * Ease(Part(f, 0.62f, 0.70f)) * (1 - Ease(Part(f, 0.95f, 1))) : 0;
            if (rises > 0.01f)
            {
                size = Mathf.Min(size, Mathf.Lerp(Out, 2.3f, rises));
                Vector3 was = Where(k, 0.66f, round);
                const int pieces = 16;
                for (int i = 1; i <= pieces; i++)
                {
                    Vector3 p = Where(k, Mathf.Lerp(0.66f, Mathf.Min(f, 0.80f), i / (float)pieces), round);
                    float fades = 1 - Ease(Part(f, 0.80f, 0.92f));
                    Strip(was, p, 1.6f, Color.Lerp(Mind, White, 0.4f), much * rises * fades * (i - 1) / pieces, much * rises * fades * i / pieces);
                    was = p;
                }
            }

            // the way it has flown from the person, or back to them, stays a moment in the air; not where it pays, there nothing comes apart
            if (kind == Bargain) Wake(k, f, round, 0, 0.24f);
            if (kind == Find)
            {
                Wake(k, f, round, 0.07f, 0.30f);
                Wake(k, f, round, 0.56f, 0.93f);
                // the thread runs into the stone
                if (f > 0.93f)
                {
                    float t = Part(f, 0.93f, 1);
                    Vector3 from = Home(k);
                    Strip(Vector3.Lerp(from, mind, t), mind, 1.6f, White, much * (1 - 0.5f * t), much * (1 - 0.5f * t));
                    cast.Two[0].Body.Mind.Light(Shard(k), Mind, much * Mathf.Sin(Mathf.PI * t));
                }
            }
            else if (kind == Bargain) light *= Dealing(k, f, round, at, cast);
            else if (kind == Pay) Payment(k, f, at, cast);
            else
            {
                Bringing(at, f, much * light);
                if (Sends && f > 0.66f)
                {
                    bool stays = (round + k) % 5 == 2;
                    float fallen = stays ? 0 : Ease(Part(f, 0.78f, 0.90f));
                    light *= 1 - 0.85f * fallen;
                    white = stays ? Ease(Part(f, 0.74f, 0.82f)) * (1 - Ease(Part(f, 0.93f, 1))) : 0.25f * (1 - fallen) * Ease(Part(f, 0.66f, 0.76f));
                    // it goes out on the way down and comes back into being at home
                    light *= 1 - Part(f, 0.97f, 1);
                }
            }

            // what flies leaves a short wake
            float speed = ahead.magnitude / Mathf.Max(1e-4f, 0.024f * Period(kind));
            if (speed > 0.12f && born >= 1 && kind != Pay)
            {
                Vector3 was = at;
                for (int i = 1; i <= 5; i++)
                {
                    Vector3 p = Where(k, Mathf.Max(0, f - 0.011f * i), round);
                    // never longer than a short tail, however fast it flies
                    p = at + Vector3.ClampMagnitude(p - at, Tail * size * i / 5f);
                    float a = 0.55f * (1 - (i - 1) / 5f), b = 0.55f * (1 - i / 5f);
                    Strip(was, p, 2.4f * (1 - i / 6f), Mind, a * much * light, b * much * light);
                    was = p;
                }
            }

            Vector3 way = ahead.sqrMagnitude > 1e-8f ? ahead.normalized : (up + right * 0.4f).normalized;
            // at rest it looks up and out, and turns slowly
            way = Vector3.Slerp((up + right * (homes[k].x < 0 ? -0.6f : 0.6f) + toEye * 0.2f).normalized, way, Ease(speed / 0.35f));
            Splinter(at, way, 0.9f * clock + 2.1f * k, size, Color.Lerp(Mind, White, 0.6f * white), much * light, white);
            drawnAt[k] = at;
            drawn_[k] = true;
            if (born >= 1) Trail(cast, k, at, size);
        }

        /// <summary>Whose it is, also in a still picture: a short trail of shards from it back toward the brow.</summary>
        void Trail(PersonCast cast, int k, Vector3 at, float size_)
        {
            Vector3 back = cast.Two[0].Brow - at;
            float far_ = back.magnitude;
            if (far_ < 0.05f) return;
            back /= far_;
            Vector3 side = Vector3.Cross(back, toEye).normalized;
            for (int i = 0; i < 4; i++)
            {
                // behind its tail, however large it is
                float step = Metres(at, 8 + 0.45f * least * size_ + 19 * i, 0);
                if (step > far_ - 0.04f) break;
                float size = Metres(at, 9 - 1.5f * i, 0), c = PersonLaw.Chance(4 * k + i, 61);
                Vector3 p = at + back * step + side * (Metres(at, 4, 0) * Mathf.Sin(2.2f * clock + 1.7f * i + k));
                Facet(p - back * (1.3f * size), p + side * (0.8f * size), p - side * (0.8f * size) + back * (0.5f * size), Color.Lerp(Mind, White, 0.2f), 0.62f * much * (1 - 0.18f * i), new Vector3(0, 0.6f, 0), c);
            }
        }

        /// <summary>What one brought home is seen: after a finder, the strand it flew along is brighter for a while.</summary>
        void Brought()
        {
            if (out_ < 0 || kind_ != Find || way_ < 0.9f) return;
            float since = (way_ - 0.9f) * Period(Find), on = Ease(since / 0.4f) * (1 - Ease(Part(since, 2.6f, Rests + 0.1f * Period(Find))));
            if (on <= 0.01f) return;
            Vector3 was = River(0.25f, 0.015f);
            for (int i = 1; i <= 28; i++)
            {
                Vector3 p = River(Mathf.Lerp(0.25f, Upriver, i / 28f * i / 28f), 0.015f);
                Strip(was, p, 3.6f, Color.Lerp(Mind, White, 0.6f), 1.0f * much * on, 1.0f * much * on);
                if (i % 7 == 3) Glow(p, 26, Mind, 0.35f * much * on);
                was = p;
            }
        }

        /// <summary>The shard of the stone a splinter belongs to.</summary>
        static int Shard(int k) => (13 * k + 5) % PersonMind.Shards;

        /// <summary>How long the way a helper has flown is still seen behind it, seconds; the step between two shards of it, in parts of a round; and the longest tail it draws, metres.</summary>
        const float Lasts = 1.8f, Shed = 0.0036f, Tail = 0.07f;

        /// <summary>The way it flew between two moments of its round, seen and no string: small shards that drift apart, sink and go out.</summary>
        void Wake(int k, float f, int round, float from, float to)
        {
            if (f <= from || f > to + Lasts / Period(kind_)) return;
            float period_ = Period(kind_);
            Vector3 head_ = Where(k, Mathf.Clamp(f, from, to), round);
            float since = Mathf.Max(from, f - Lasts / period_), until = Mathf.Min(f, to);
            for (int j = Mathf.CeilToInt(since / Shed); j * Shed <= until; j++)
            {
                float old = (f - j * Shed) * period_ / Lasts;
                if (old >= 1) continue;
                float c0 = PersonLaw.Chance(j + 7 * k, 93), c1 = PersonLaw.Chance(j + 7 * k, 94), c2 = PersonLaw.Chance(j + 7 * k, 98);
                // unevenly along the way, so that no row of dashes comes of it
                float when = j * Shed + (PersonLaw.Chance(j + 7 * k, 99) - 0.5f) * Shed;
                Vector3 at = Where(k, when, round), way = Where(k, when + 0.004f, round) - at;
                // where it flew slowly fewer are left behind, or they would heap up
                if (way.magnitude * (Shed / 0.004f) < 0.035f * PersonLaw.Chance(j + 7 * k, 97)) continue;
                way.Normalize();
                if (f <= to && (at - head_).sqrMagnitude < 0.0009f) continue;
                if (way.sqrMagnitude < 0.5f) way = right;
                Vector3 side = Vector3.Cross(way, toEye).normalized;
                // close behind they lie on its way; the older, the further apart and lower
                // spread by what the eye sees, or close by they would be rubble
                at += (side * (c0 - 0.5f) + up * (c1 - 0.5f)) * Metres(at, 14 + 40 * old * old, 0) + Vector3.down * Metres(at, 24 * old * old, 0);
                float size = Metres(at, 4 + 9 * c2 * c2, 0) * (1 - 0.55f * old), turn = 6.28f * c2 + (c0 - 0.5f) * 3 * clock;
                Vector3 x = way * Mathf.Cos(turn) + side * Mathf.Sin(turn), y = side * Mathf.Cos(turn) - way * Mathf.Sin(turn);
                float on = much * (1 - old * old) * Mathf.Min(1, 6 * Mathf.Max(0, f - j * Shed) * period_);
                Facet(at + x * (1.5f * size), at - x * size + y * (0.75f * size), at - x * (0.3f * size) - y * (0.75f * size) + toEye * (0.3f * size), Color.Lerp(Mind, White, 0.45f * (1 - old)), 1.25f * on, new Vector3(0, 0.6f, 0), c1);
            }
        }

        /// <summary>The other mind: somebody's head cut from facets, dim, seen from the side as it looks toward whoever it deals with.</summary>
        void Other(Vector3 at, float on)
        {
            if (on <= 0.05f) return;
            // it too comes by growing
            float r = Metres(at, upright ? 34 : 44, 0) * Mathf.Lerp(0.3f, 1, on);
            on = Mathf.Min(1, 2.5f * on);
            Color dim = GraphStyle.Humans * 0.6f;
            // the head in profile of "Next year", so that a mind looks the same wherever one meets it
            Vector3 toward = right, side = Vector3.Cross(Vector3.up, toward).normalized;
            if (Vector3.Dot(side, toEye) < 0) side = -side;
            float s = 2.5f * r;
            Vector3 On(Vector3 p) => at + toward * (p.z * s) + Vector3.up * (p.y * s) + side * (p.x * s);
            int n = 0;
            foreach ((Vector3 a, Vector3 b, Vector3 c, Vector3 lit) in NextYear.NearSide) Facet(On(a), On(b), On(c), dim, on, lit, PersonLaw.Chance(n++, 62), true);
        }

        /// <summary>What goes on between two that bargain. Returns how brightly ours shines.</summary>
        float Dealing(int k, float f, int round, Vector3 ours, PersonCast cast)
        {
            bool wins = round % 2 == 0;
            float after = Ease(Part(f, 0.66f, 0.72f));
            Vector3 theirsAt = Bargaining(k, f, true), ahead = Bargaining(k, Mathf.Min(1, f + 0.012f), true) - Bargaining(k, Mathf.Max(0, f - 0.012f), true);
            float shows = Ease(Part(f, 0.04f, 0.18f)) * (1 - Ease(Part(f, 0.76f, 0.88f)));
            float theirs = 0.85f * Mathf.Lerp(1, wins ? 0.65f : 1.25f, after), mine = Mathf.Lerp(1, wins ? 1.3f : 0.75f, after);
            float head_ = much * Ease(Part(f, 0.02f, 0.12f)) * (1 - Ease(Part(f, 0.90f, 0.99f)));
            Other(far, head_);
            if (shows > 0.01f)
            {
                Vector3 way = ahead.sqrMagnitude > 1e-8f && (f < 0.24f || f > 0.72f) ? ahead.normalized : (ours - theirsAt).normalized;
                Splinter(theirsAt, way, -0.8f * clock + k, 0.85f * Out, Theirs, much * shows * theirs, 0);
            }

            // while they deal a faint line holds the two together
            if (f > 0.24f && f < 0.74f)
            {
                float tie = Ease(Part(f, 0.24f, 0.30f)) * (1 - Ease(Part(f, 0.68f, 0.74f)));
                Strip(ours, theirsAt, 1.3f, White, 0.28f * much * tie, 0.28f * much * tie);
                Glow(0.5f * (ours + theirsAt), 58, Mind, 0.16f * much * tie);
            }

            // short flashes to and fro
            for (int i = 0; i < 4; i++)
            {
                float t = Part(f, 0.28f + 0.092f * i, 0.28f + 0.092f * i + 0.055f);
                if (t <= 0 || t >= 1) continue;
                Vector3 a = i % 2 == 0 ? ours : theirsAt, b = i % 2 == 0 ? theirsAt : ours;
                Strip(Vector3.Lerp(a, b, Mathf.Max(0, t - 0.45f)), Vector3.Lerp(a, b, t), 4.2f, White, 0.15f * much, much);
                Glow(Vector3.Lerp(a, b, t), 16, White, 0.9f * much);
            }

            // a little more light stays with the brighter one
            if (f > 0.66f && f < 0.96f) Glow(wins ? ours : theirsAt, 44, Mind, 0.5f * much * after * (wins ? 1 : shows));
            return mine;
        }

        /// <summary>Where the light of a payment is so far along the arm, 0 at the head, 1 in the palm; a little before the body.</summary>
        Vector3 Along(float t)
        {
            float whole = 0;
            for (int i = 1; i < arm.Length; i++) whole += (arm[i] - arm[i - 1]).magnitude;
            float left = Mathf.Clamp01(t) * whole;
            for (int i = 1; i < arm.Length; i++)
            {
                float piece = (arm[i] - arm[i - 1]).magnitude;
                if (left <= piece || i == arm.Length - 1) return Vector3.Lerp(arm[i - 1], arm[i], left / Mathf.Max(1e-4f, piece)) + toEye * 0.13f;
                left -= piece;
            }

            return arm[arm.Length - 1];
        }

        /// <summary>
        /// Paying. It waits before the hand with what it has found, and nothing happens, until light runs from the head down the arm into the
        /// hand; only then the hand gives it on, and it goes home with what is bought.
        /// </summary>
        void Payment(int k, float f, Vector3 at, PersonCast cast)
        {
            bool answers = !asleep;
            // what it has found: the piece of the crown, held before it
            float bought = answers ? Ease(Part(f, 0.74f, 0.80f)) : 0;
            float home = Ease(Part(f, 0.93f, 1));
            // held out toward the hand
            Vector3 held = at + (palm[pays] + toEye * 0.14f - at).normalized * Metres(at, 0.72f * least * Out, 0);
            float size = Metres(at, 1.2f * least, 0) * Ease(Part(f, 0.03f, 0.12f)) * (answers ? 1 : 1 - Ease(Part(f, 0.90f, 0.98f)));
            if (size > 0.001f)
            {
                Vector3 piece = Vector3.Lerp(held, mind, home);
                Hull(piece, size * (1 - 0.7f * home), much * (0.8f + 0.55f * bought), 0.3f * bought);
                if (bought > 0) Glow(piece, 0.7f * size * PersonRoot.PixelsPerMetre(piece) / dot, White, 0.35f * much * bought * (1 - home));
            }

            if (!answers) return;
            float run = Part(f, 0.48f, 0.68f), stays = 1 - Ease(Part(f, 0.80f, 0.90f));
            if (run > 0 && stays > 0)
            {
                // the whole way it has come stays lit until the hand has answered
                const int pieces = 24;
                Vector3 was = Along(0);
                for (int i = 1; i <= pieces; i++)
                {
                    float t = run * i / pieces;
                    Vector3 p = Along(t);
                    float near = 0.45f + 0.55f * Mathf.Clamp01(1 - (run - t) * 3);
                    Strip(was, p, 5.5f, Color.Lerp(Mind, White, 0.75f), much * stays * near, much * stays * near);
                    was = p;
                }

                if (run < 1) Glow(Along(run), 30, White, 1.2f * much);
            }

            float palmLit = Ease(Part(f, 0.66f, 0.70f)) * stays;
            if (palmLit > 0.01f)
            {
                Vector3 tip = palm[pays] + toEye * 0.13f;
                Glow(tip, 46, Mind, 1.0f * much * palmLit);
                Glow(tip, 18, White, 0.9f * much * palmLit);
                // and from the hand on to what waits
                float over = Ease(Part(f, 0.68f, 0.76f));
                Strip(tip, Vector3.Lerp(tip, held, over), 5.0f, White, much * palmLit, much * palmLit);
                Glow(Vector3.Lerp(tip, held, over), 22, White, much * palmLit);
            }
        }

        /// <summary>Beside the name of what agents can carry, a splinter.</summary>
        void Beside(PersonSelf s)
        {
            PersonWords words = PersonWords.Now;
            if (words == null) return;
            PersonNet net = PersonState.Net;
            for (int i = 0; i < s.Does.Length; i++)
            {
                if (!Carries(net.Outputs[i].id) || !words.Shows(i, out bool left)) continue;
                Vector3 light = PersonWords.Light(i);
                float px = Metres(light, 1, 0);
                Vector3 at = light + (right * (left ? 13 : -13) + up * 9) * px + up * (2 * px * Mathf.Sin(clock * 1.3f + i));
                Splinter(at, (up * 0.8f + right * (left ? 0.6f : -0.6f) + toEye * 0.2f).normalized, 0.7f * clock + i, 0.68f, Mind, much, 0);
            }
        }

        /// <summary>So many dots of a picture 1080 high, in metres at this place; at least so many metres.</summary>
        float Metres(Vector3 at, float dots, float least) => Mathf.Max(least, dots * dot / Mathf.Max(1, PersonRoot.PixelsPerMetre(at)));

        // ---------------------------------------------------------------- what is drawn

        /// <summary>Seven corners round the splinter's middle, unevenly: how far out, and how far along.</summary>
        static readonly float[] outBy = { 1.0f, 0.55f, 0.82f, 0.62f, 0.90f, 0.50f, 0.72f }, alongBy = { 0.06f, -0.04f, 0.10f, -0.10f, 0.02f, -0.02f, -0.08f };

        readonly Vector3[] ring = new Vector3[7];

        /// <summary>One splinter: five centimetres, and never so small that it is lost. Fourteen facets, one edge bright from tip to tail.</summary>
        void Splinter(Vector3 at, Vector3 way, float roll, float size, Color tier, float light, float white)
        {
            if (light <= 0.01f) return;
            float l = Metres(at, least, 0.05f) * size;
            Vector3 x = Vector3.Cross(way, toEye);
            x = x.sqrMagnitude < 1e-6f ? right : x.normalized;
            Vector3 y = Vector3.Cross(x, way).normalized, tip = at + way * (0.62f * l), tail = at - way * (0.40f * l);
            // the bright edge stays on the side toward the eye and only rocks
            float swing = 0.55f * Mathf.Sin(roll);
            for (int i = 0; i < 7; i++)
            {
                float a = swing + Mathf.PI * 2 * i / 7 + 1.25f;
                ring[i] = at + way * (alongBy[i] * l) + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * (0.27f * l * outBy[i]);
            }

            for (int i = 0; i < 7; i++)
            {
                int j = (i + 1) % 7;
                float tone = PersonLaw.Chance(i, 95);
                Facet(tip, ring[i], ring[j], tier, light, new Vector3(white, i == 6 ? 1 : white, i == 0 ? 1 : white), tone);
                Facet(tail, ring[j], ring[i], tier, light * 0.8f, new Vector3(white, i == 0 ? 1 : white, i == 6 ? 1 : white), 1 - tone);
            }

            // the one bright edge, from tip to tail: drawn as a line too, for the facets are only a few pixels broad
            Vector3 near = toEye * (0.03f * l);
            Color edge = Color.Lerp(tier, White, 0.75f);
            float broad = Mathf.Clamp(0.035f * l * PersonRoot.PixelsPerMetre(at) / dot, 0.8f, 1.8f);
            Strip(tip + near, ring[0] + near, broad, edge, 0.55f * light, 0.95f * light);
            Strip(ring[0] + near, tail + near, broad, edge, 0.95f * light, 0.45f * light);
            Glow(at, Mathf.Min(64, 0.62f * l * PersonRoot.PixelsPerMetre(at) / dot), tier, 0.24f * light);
        }

        /// <summary>One facet: turns says which sides are lit (the side opposite each corner).</summary>
        void Facet(Vector3 a, Vector3 b, Vector3 c, Color tier, float light, Vector3 turns, float chance, bool made_ = false)
        {
            if (facets >= Facets) return;
            int v = facets++ * 3;
            place[v] = a;
            place[v + 1] = b;
            place[v + 2] = c;
            for (int i = 0; i < 3; i++)
            {
                first[v + i] = new Vector4(i == 0 ? 1 : 0, i == 1 ? 1 : 0, i == 2 ? 1 : 0, made_ ? 0.25f : 0);
                second[v + i] = new Vector4(turns.x, turns.y, turns.z, chance);
                colour[v + i] = new Color(tier.r, tier.g, tier.b, light);
            }
        }

        /// <summary>A piece of a thread, so many dots thick, its light at both ends.</summary>
        void Strip(Vector3 a, Vector3 b, float thick, Color tint, float at, float to)
        {
            if (lights >= Lights || at <= 0.01f && to <= 0.01f) return;
            Vector3 way = b - a;
            if (way.sqrMagnitude < 1e-10f) return;
            int v = Facets * 3 + lights++ * 4;
            for (int i = 0; i < 4; i++)
            {
                place[v + i] = i < 2 ? a : b;
                first[v + i] = new Vector4(i % 2 == 0 ? -1 : 1, thick * dot, 0, 1);
                second[v + i] = way;
                colour[v + i] = new Color(tint.r, tint.g, tint.b, i < 2 ? at : to);
            }
        }

        /// <summary>A soft round shine, its radius in dots.</summary>
        void Glow(Vector3 at, float radius, Color tint, float on)
        {
            if (lights >= Lights || on <= 0.01f) return;
            int v = Facets * 3 + lights++ * 4;
            for (int i = 0; i < 4; i++)
            {
                place[v + i] = at;
                first[v + i] = new Vector4(i % 2 * 2 - 1, i / 2 * 2 - 1, radius * dot, 2);
                second[v + i] = Vector4.zero;
                colour[v + i] = new Color(tint.r, tint.g, tint.b, on);
            }
        }

        /// <summary>What is not used any more is folded to nothing, and the meshes go to the card.</summary>
        void Send()
        {
            for (int i = facets * 3; i < facetsWere * 3; i++) place[i] = Vector3.zero;
            for (int i = Facets * 3 + lights * 4; i < Facets * 3 + lightsWere * 4; i++)
            {
                place[i] = Vector3.zero;
                first[i] = colour[i] = default;
            }

            facetsWere = facets;
            lightsWere = lights;
            mesh.SetVertices(place, 0, place.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetUVs(0, first);
            mesh.SetUVs(1, second);
            mesh.SetColors(colour);
        }

        // ---------------------------------------------------------------- what is said

        void Speak(float dt)
        {
            if (larger != PersonRoot.Larger)
            {
                larger = PersonRoot.Larger;
                PersonRoot.Size(labels, all, sizes);
            }

            dirty = false;
            Lens door = FrontierState.Lens;
            bool words = much > 0.6f && clock > 1 && !PersonState.Choosing, tall = PersonRoot.Upright;
            Settle(dt);

            // one sentence, and it belongs to the errand that is flown; at Attention and Future what stands there is said of all of them
            bool flying = out_ >= 0 && way_ > 0.04f && way_ < 0.97f;
            if (words && flying && door != Lens.Attention && door != Lens.Future)
            {
                int tells = Mathf.Min(kind_, data.words.Length - 1);
                if (wordFor < 0 || word != tells && carded != 1)
                {
                    word = tells;
                    wordFor = 0;
                }
                else wordFor += dt;
            }
            else if (carded != 1 || door == Lens.Attention || door == Lens.Future) wordFor = -1;

            float width = PersonRoot.Width;

            // under the roads' head: what has been counted of people with such a tool
            bool lives = words && door == Lens.Future && PersonRoot.Door(Lens.Future) > 0.6f;
            Say(life, lifeAt, lives, data.life.says, new Vector2(tall ? 0.5f * width : 0.40f * width, tall ? PersonWords.Head + 40 : 110), door);

            bool famous = words && door == Lens.Attention && posting && PersonRoot.Door(Lens.Attention) > 0.9f;
            Say(seen, seenAt, famous, data.seen.says, new Vector2(width * (tall ? 0.5f : 0.27f), tall ? 430 : 215), door);

            bool speaks = words && wordFor >= 0;
            Follow(speaks, dt, door);

            // the names of what is in the picture, for as long as no errand speaks
            bool named = words && !speaks && there > 0.9f && clock > 1.2f && door != Lens.Attention && door != Lens.Future;
            if (!named) helpersAt.Held = false;
            Named(named);
            Point(words);
            bool theirs = words && out_ >= 0 && kind_ == Bargain && way_ > 0.14f && way_ < 0.86f && door != Lens.Attention && door != Lens.Future;
            Put(other, theirs, data.other, theirs ? Above(far, upright ? -66 : -98) : default, Vector2.zero);
            // while a maker circles the ball its name would be flown through
            bool ball = words && posts > 0 && clock > 1.9f && door != Lens.Attention && door != Lens.Future && !(out_ >= 0 && kind_ == Make && way_ > 0.3f && way_ < 0.7f);
            Beneath(together, ball, data.together, Seat(Holds), 0.7f * Whole(palm[Holds]));
            NameMade(true);

            // where it comes from, under what was pressed
            Said of = carded == 1 ? data.words[word] : carded == 2 ? data.life : data.seen;
            LabelSpec under = carded == 1 ? say : carded == 2 ? life : seen;
            Stand by = carded == 1 ? saidAt : carded == 2 ? lifeAt : seenAt;
            bool opened = carded > 0 && !under.Hidden;
            Say(card, cardAt, opened, opened ? of.card : null, opened ? by.At + new Vector2(0, by.Deep / 2 + 50 * larger) : default, door);

            if (dirty) labels.MarkDirty();
        }

        const string Small = "\n<size=84%><color=#B8C4E0>";

        /// <summary>The name of them all with what they are under it; put together once.</summary>
        string Them => them ??= data.helpers + Small + data.helpersAre + "</size>";

        string them;

        /// <summary>A place so many units of the interface over another on the picture.</summary>
        static Vector3 Above(Vector3 at, float units)
        {
            Vector2 p = PersonRoot.Seen(at);
            return PersonRoot.Spot(p.x, p.y - units);
        }

        /// <summary>A pointer on one of them says what it is, whatever else is being said.</summary>
        void Point(bool on)
        {
            Mouse mouse = Mouse.current;
            int which = -1;
            if (on && mouse != null)
            {
                Vector2 p = mouse.position.ReadValue() / LabelSystem.UiScale;
                p.y = high - p.y;
                float near = 46;
                for (int k = 0; k < many; k++)
                {
                    if (!drawn_[k]) continue;
                    float d = (PersonRoot.Seen(drawnAt[k]) - p).magnitude;
                    if (d >= near) continue;
                    near = d;
                    which = k;
                }
            }

            Put(pointed, which >= 0, Them, which >= 0 ? Above(drawnAt[which], 48) : default, Vector2.zero);
        }

        /// <summary>Half the length of the one that is out, where it is seen, in units of the interface.</summary>
        float Half_(Vector3 at) => 0.5f * Out * Metres(at, least, 0.05f) * PersonRoot.PixelsPerMetre(at) / LabelSystem.UiScale;

        /// <summary>
        /// The sentence goes with the splinter that is out: where its errand stands still, beside that place, else beside the splinter. It keeps
        /// to the side of it on which nothing of the errand passes: over one that flies or waits (beside it where the picture ends), under two that
        /// circle each other.
        /// </summary>
        void Follow(bool on, float dt, Lens door)
        {
            if (!on)
            {
                saidAt.Held = false;
                asideOf = -1;
                Put(say, false, null, default, Vector2.zero);
                return;
            }

            string text = data.words[word].says;
            float size = say.SizePx, width = PersonRoot.Width;
            int lines = 1;
            foreach (char c in text)
            {
                if (c == '\n') lines++;
            }

            float wide = 1.04f * PersonWords.Broad(text, size) + 8, deep = 1.25f * size * lines + 6;
            bool flies = out_ >= 0 && way_ < 1;
            Vector2 splinter = flies ? PersonRoot.Seen(drawnAt[out_]) : followed;
            Vector3 station = kind_ == Find ? Over : kind_ == Bargain ? meet : kind_ == Pay ? Waiting : Seat(Holds);
            Vector2 stands = PersonRoot.Seen(station);
            // near its station it speaks from there, and does not circle with the splinter
            float there_at = kind_ == Find ? 0 : 1 - Mathf.Clamp01(((splinter - stands).magnitude - 90) / 160);
            Vector2 anchor = Vector2.Lerp(splinter, stands, there_at);
            float top = upright ? PersonWords.Head + 8 : 70, half = Half_(station);
            bool anew = asideOf != errand_ || saidAt.Screen != width || saidAt.Door != door || saidAt.Text != text;
            if (anew)
            {
                asideOf = errand_;
                followed = anchor;
                beside = false;
                if (kind_ == Make)
                {
                    Look(say);
                    aside = Free(stands + (upright ? new Vector2(0, -150) : new Vector2(outward[Holds] * 190, -110)), wide, deep) - stands;
                    // never further from it than the eye joins
                    float from = new Vector2(Mathf.Max(0, Mathf.Abs(aside.x) - wide / 2), Mathf.Max(0, Mathf.Abs(aside.y) - deep / 2)).magnitude;
                    if (from > 150) aside *= 150 / from;
                }
            }

            followed = Vector2.Lerp(followed, anchor, 1 - Mathf.Exp(-dt / 0.16f));
            if (kind_ == Find || kind_ == Pay)
            {
                // over it; where the picture ends above, beside it: under a finder lies the crown it looks at
                float need = half + deep + 8;
                if (followed.y - need < top) beside = true;
                else if (followed.y - need > top + 50) beside = false;
                aside = beside ? new Vector2(-(half + 0.5f * wide + 6), 0) : new Vector2(0, -(half + 0.5f * deep + 8));
            }
            else if (kind_ == Bargain)
            {
                float round = 0.75f * Round_ * PersonRoot.PixelsPerMetre(meet) / LabelSystem.UiScale + 0.7f * half;
                aside = new Vector2(0, (upright ? -1 : 1) * (round + 0.5f * deep + 4));
            }

            Vector2 at = followed + aside;
            at.x = Mathf.Clamp(at.x, wide / 2 + 16, Mathf.Max(wide / 2 + 16, width - wide / 2 - 16));
            at.y = Mathf.Clamp(at.y, deep / 2 + top, high - deep / 2 - 150);
            saidAt.Held = true;
            saidAt.At = at;
            saidAt.Wide = wide;
            saidAt.Deep = deep;
            saidAt.Screen = width;
            saidAt.Door = door;
            saidAt.Text = text;
            Put(say, true, text, PersonRoot.Spot(at.x, at.y), Vector2.zero);
        }

        /// <summary>The name of them all, over those that sit round the head; where there is no room over them, beside them.</summary>
        void Named(bool on)
        {
            if (!on)
            {
                Put(helpers, false, null, default, Vector2.zero);
                return;
            }

            string text = Them;
            float size = helpers.SizePx, wide = PersonWords.Broad(text, size) + 8, deep = 2.4f * size;
            Vector2 low = new Vector2(1e5f, 1e5f), most = new Vector2(-1e5f, -1e5f);
            for (int k = 0; k < many; k++)
            {
                Vector2 p = PersonRoot.Seen(head + (upright ? tallHomes[k % Kinds] : homes[k]));
                low = Vector2.Min(low, p);
                most = Vector2.Max(most, p);
            }

            float width = PersonRoot.Width, room = 0.36f * Half_(head) + 6;
            Vector2 at = new Vector2(0.5f * (low.x + most.x), low.y - room - 0.5f * deep);
            // the heading takes the upper left corner
            float Top(float x) => upright ? PersonWords.Head + 8 : x - wide / 2 < 660 ? 190 : 70;
            if (at.y - 0.5f * deep < Top(at.x))
            {
                at = new Vector2(low.x - room - 0.5f * wide, 0.5f * (low.y + most.y));
                if (at.x - wide / 2 < 16 || at.y - 0.5f * deep < Top(at.x)) at = new Vector2(most.x + room + 0.5f * wide, 0.5f * (low.y + most.y));
            }

            at.x = Mathf.Clamp(at.x, wide / 2 + 16, Mathf.Max(wide / 2 + 16, width - wide / 2 - 16));
            at.y = Mathf.Max(at.y, Top(at.x) + 0.5f * deep);
            helpersAt.Held = true;
            helpersAt.At = at;
            helpersAt.Wide = wide;
            helpersAt.Deep = deep;
            Put(helpers, true, text, PersonRoot.Spot(at.x, at.y), Vector2.zero);
        }

        // ---------------------------------------------------------------- where words may stand

        /// <summary>Where one sentence was put, in units of the interface from the left and the top: it stays there as long as it lasts.</summary>
        sealed class Stand
        {
            public bool Held;
            public Vector2 At, Head;
            public float Wide, Deep, Screen;
            public Lens Door;
            public string Text;
        }

        Vector2 headWas;
        float still;

        /// <summary>A sentence gets its place only when the picture has come to rest: a flight would carry a body under it.</summary>
        void Settle(float dt)
        {
            Vector2 now = PersonRoot.Seen(head);
            still = (now - headWas).sqrMagnitude < Mathf.Max(1, 4000 * dt * dt) ? still + dt : 0;
            headWas = now;
        }

        void Say(LabelSpec s, Stand at, bool on, string text, Vector2 want, Lens door)
        {
            if (!on)
            {
                at.Held = false;
                Put(s, false, null, default, Vector2.zero);
                return;
            }

            // gone, or gone stale: another question, other words, or the picture has moved away under it
            if (at.Held && (at.Door != door || at.Text != text || at.Screen != PersonRoot.Width || (PersonRoot.Seen(head) - at.Head).sqrMagnitude > 45 * 45)) at.Held = false;
            if (!at.Held && still > 0.25f)
            {
                float size = s.SizePx;
                int lines = 1;
                foreach (char c in text)
                {
                    if (c == '\n') lines++;
                }

                at.Wide = 1.04f * PersonWords.Broad(text, size) + 8;
                at.Deep = 1.25f * size * lines + 6;
                Look(s);
                at.At = Free(want, at.Wide, at.Deep);
                at.Head = PersonRoot.Seen(head);
                at.Screen = PersonRoot.Width;
                at.Door = door;
                at.Text = text;
                at.Held = true;
            }

            Put(s, at.Held, text, at.Held ? PersonRoot.Spot(at.At.x, at.At.y) : default, Vector2.zero);
        }

        /// <summary>The picture in squares of so many units, and how much something stands in each: a body and words count in full, what lies far off less.</summary>
        const float Square = 10;

        /// <summary>The weight of what words had better not lie on: a body, a road and the river weigh 1.</summary>
        const float Soft = 0.03f;

        const int Most_ = 48000;
        readonly float[] there_ = new float[Most_], sum = new float[Most_];
        int cols, rows;
        readonly List<(LabelSpec spec, Rect letters, float em)> standing = new List<(LabelSpec, Rect, float)>();

        /// <summary>Marks all that a sentence must not lie on.</summary>
        void Look(LabelSpec own)
        {
            float width = PersonRoot.Width;
            cols = Mathf.Clamp(Mathf.CeilToInt(width / Square), 8, 400);
            rows = Mathf.Clamp(Mathf.CeilToInt(high / Square), 8, Most_ / cols);
            Array.Clear(there_, 0, cols * rows);
            bool tall = PersonRoot.Upright;

            // the edges of the screen belong to the interface
            Block(0, 0, width, tall ? PersonWords.Head + 8 : 64, 1);
            if (!tall) Block(0, 0, 640, 185, 1);
            Block(0, high + (tall ? PersonWords.Foot : -140), width, high, 1);

            PersonCast cast = PersonCast.Now;
            PersonCast.One o = cast.Two[0];
            PersonFigure b = o.Body;
            Limb(b.At(PersonJoint.Top), b.At(PersonJoint.Nape), 0.15f, 1);
            Limb(b.At(PersonJoint.Nape), b.At(PersonJoint.Hip), 0.24f, 1);
            Arm(b, PersonJoint.LeftShoulder, PersonJoint.LeftElbow, PersonJoint.LeftWrist, PersonJoint.LeftPalm);
            Arm(b, PersonJoint.RightShoulder, PersonJoint.RightElbow, PersonJoint.RightWrist, PersonJoint.RightPalm);
            Limb(b.At(PersonJoint.Hip), b.At(PersonJoint.LeftFoot), 0.17f, 1);
            Limb(b.At(PersonJoint.Hip), b.At(PersonJoint.RightFoot), 0.17f, 1);
            for (int h = 0; h < 2; h++) Limb(palm[h], palm[h], 0.14f, 1);
            if (self.Owns) Limb(o.Ring, o.Ring, o.RingRadius, 1);
            for (int i = 0; i < PersonCast.Bystanders; i++)
                if (cast.By(i, out Vector3 stands, out float grown)) Limb(stands + Vector3.up * 0.2f, stands + Vector3.up * (1.6f * grown), 0.28f * grown, 1);
            PersonSkyLayer sky = PersonSkyLayer.Now;
            for (int i = 0; sky != null && sky.GoldRadius > 0 && i < 12; i++)
            {
                float round = Mathf.PI / 6 * i, next = round + Mathf.PI / 6;
                Limb(sky.GoldAt + new Vector3(Mathf.Cos(round), 0, Mathf.Sin(round)) * sky.GoldRadius, sky.GoldAt + new Vector3(Mathf.Cos(next), 0, Mathf.Sin(next)) * sky.GoldRadius, 0.07f, 1);
            }

            if (cast.Child > 0.3f) Limb(cast.Small + Vector3.up * 0.1f, new Vector3(cast.Small.x, -PersonLaw.Belt, cast.Small.z), 0.28f, 1);
            for (int i = 0; i < PersonCast.Waiting; i++)
            {
                if (cast.Waits(i, out Vector3 top)) Limb(top, new Vector3(top.x, -PersonLaw.Belt, top.z), 0.3f, 1);
            }

            // the roads, with room over them for whoever walks there
            PersonFieldLayer field = PersonFieldLayer.Now;
            for (int w = 0; field != null && w < PersonRoads.Ways; w++)
            {
                for (float z = 0; z <= PersonRoads.Far; z += 0.12f)
                {
                    if (!field.Road(w, z, out Vector3 at, out float half)) break;
                    Limb(at, at, half, 1);
                    Limb(at + Vector3.up * 0.22f, at + Vector3.up * 0.22f, 0.10f, 1);
                }
            }

            // the river of money: before and in the head, and the two sheaves behind it
            PersonRiverLayer river = PersonRiverLayer.Now;
            float broad = river?.Own.Breadth ?? 1.6f;
            for (float u = 0; river != null && u < 14; u += u < 3 ? 0.14f : 0.35f)
            {
                PersonRiverLayer.Way(u, head.x, bend, out Vector3 at, out Vector3 across_, out float wide, out float shines);
                if (shines < 0.15f) continue;
                at.z += head.z * (1 - Mathf.Clamp01((u - 2.6f) / 8));
                Vector3 half = across_ * (0.5f * broad * wide);
                Limb(at - half, at + half, 0.06f, 1);
            }

            for (float back = 0.15f; river != null && back <= 1.7f; back += 0.1f)
            {
                float out_ = 0.27f + 0.66f * Mathf.Max(back - 0.22f, 0), spread = Mathf.Lerp(0.14f, 0.46f * broad, Ease(Part(back, 0.30f, 1.4f)));
                float y = head.y - 0.30f * Ease(Part(back, 0.70f, 1.5f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 from = new Vector3(head.x + side * out_, y, head.z - back);
                    Limb(from, from + Vector3.right * (side * 0.5f * spread), 0.05f, 1);
                }
            }

            // what made them, which comes in from the far side
            PersonThreads threads = PersonThreads.Now;
            for (int i = 0; threads != null && threads.Shows > 0.2f && i < 3; i++) Limb(threads.Middle[i], threads.Middle[i + 1], 0.20f - 0.05f * i, 1);

            // the splinters themselves, and the Tree, which is further off
            for (int k = 0; k < many; k++)
            {
                if (At(k, out float f, out int round)) Limb(Where(k, f, round), Where(k, f, round), 0.10f, Soft);
            }

            ChainGpu tree = ChainGpu.Now;
            for (int i = 0; tree != null && i < tree.At.Length; i++)
            {
                if (tree.Reach[i] <= 0.001f) continue;
                Vector3 at = PersonRoot.OnStage(tree.At[i]);
                Limb(at, at, tree.Reach[i] * PersonRoot.Scale, 6 * Soft);
            }

            // where the helpers meet and rest, what they make, and the small lights of what is put out
            // the whole room in which the two circle
            float circle = out_ >= 0 && kind_ == Bargain ? Round_ + Metres(meet, 0.4f * least * Out, 0) : 0.20f;
            Limb(meet, meet, circle, out_ >= 0 && kind_ == Bargain ? 1 : 3 * Soft);
            if (out_ >= 0 && kind_ == Bargain) Limb(far, far, Metres(far, 62, 0), 1);
            for (int k = 0; k < many; k++) Limb(Home(k), Home(k), 0.09f, 0.3f);
            if (posts > 0) Limb(Seat(Holds), Seat(Holds), 0.62f * Whole(palm[Holds]), 1);
            Lens now_ = FrontierState.Lens;
            for (int i = 0; i < self.Does.Length; i++)
            {
                if (now_ != Lens.Future && !(now_ == Lens.People && self.Does[i])) continue;
                Vector3 at = PersonWords.Light(i);
                Limb(at, at, 0.06f, 1);
            }

            // and every word that stands there already
            standing.Clear();
            labels.Shown(standing);
            float unit = LabelSystem.UiScale;
            foreach ((LabelSpec spec, Rect r, float _) in standing)
            {
                if (spec == own || r.width < 4) continue;
                Block(r.xMin / unit - 10, high - r.yMax / unit - 8, r.xMax / unit + 10, high - r.yMin / unit + 8, 1);
            }

            // those of its own that were placed in this very frame are not on the picture yet
            Block(saidAt, say, own);
            Block(lifeAt, life, own);
            Block(seenAt, seen, own);
            Block(cardAt, card, own);
            Block(helpersAt, helpers, own);

            // summed up once, so that any place is weighed at once
            for (int y = 0; y < rows; y++)
            {
                float line = 0;
                for (int x = 0; x < cols; x++)
                {
                    int i = y * cols + x;
                    line += there_[i];
                    sum[i] = line + (y > 0 ? sum[i - cols] : 0);
                }
            }
        }

        void Block(Stand at, LabelSpec of, LabelSpec own)
        {
            if (at.Held && of != own) Block(at.At.x - at.Wide / 2, at.At.y - at.Deep / 2, at.At.x + at.Wide / 2, at.At.y + at.Deep / 2, 1);
        }

        void Block(float x0, float y0, float x1, float y1, float weight)
        {
            int a = Mathf.Max(0, (int)(x0 / Square)), b = Mathf.Min(cols - 1, (int)(x1 / Square)), c = Mathf.Max(0, (int)(y0 / Square)), d = Mathf.Min(rows - 1, (int)(y1 / Square));
            for (int y = c; y <= d; y++)
            {
                for (int x = a; x <= b; x++) there_[y * cols + x] = Mathf.Max(there_[y * cols + x], weight);
            }
        }

        void Arm(PersonFigure b, PersonJoint shoulder, PersonJoint elbow, PersonJoint wrist, PersonJoint hand)
        {
            Limb(b.At(shoulder), b.At(elbow), 0.10f, 1);
            Limb(b.At(elbow), b.At(wrist), 0.09f, 1);
            Limb(b.At(wrist), b.At(hand), 0.11f, 1);
        }

        /// <summary>A thick piece of something of the stage, so many metres round its middle line, as it lies on the picture.</summary>
        void Limb(Vector3 from, Vector3 to, float round, float weight)
        {
            Vector2 a = PersonRoot.Seen(from), b = PersonRoot.Seen(to);
            if (a.x < -5000 || b.x < -5000) return;
            float unit = LabelSystem.UiScale, ra = round * PersonRoot.PixelsPerMetre(from) / unit, rb = round * PersonRoot.PixelsPerMetre(to) / unit;
            int steps = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / Mathf.Max(Square, 0.7f * Mathf.Min(ra, rb))), 1, 120);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, r = Mathf.Min(400, Mathf.Lerp(ra, rb, t));
                Vector2 p = Vector2.Lerp(a, b, t);
                if (p.x < -r || p.x > PersonRoot.Width + r || p.y < -r || p.y > high + r) continue;
                // round, in three slabs
                Block(p.x - r, p.y - 0.5f * r, p.x + r, p.y + 0.5f * r, weight);
                Block(p.x - 0.8f * r, p.y - 0.8f * r, p.x + 0.8f * r, p.y + 0.8f * r, weight);
                Block(p.x - 0.45f * r, p.y - r, p.x + 0.45f * r, p.y + r, weight);
            }
        }

        float Box(int a, int c, int b, int d)
        {
            float v = sum[d * cols + b];
            if (a > 0) v -= sum[d * cols + a - 1];
            if (c > 0) v -= sum[(c - 1) * cols + b];
            if (a > 0 && c > 0) v += sum[(c - 1) * cols + a - 1];
            return v;
        }

        /// <summary>The middle of the free place nearest to the wished one for words so large; where nothing is free, of the one with least behind it.</summary>
        Vector2 Free(Vector2 want, float wide, float deep)
        {
            float width = PersonRoot.Width;
            want.x = Mathf.Clamp(want.x, wide / 2 + 16, Mathf.Max(wide / 2 + 16, width - wide / 2 - 16));
            want.y = Mathf.Clamp(want.y, deep / 2 + 16, high - deep / 2 - 16);
            Vector2 best = want;
            float least_ = float.MaxValue;
            int w = Mathf.CeilToInt((wide + 16) / Square), h = Mathf.CeilToInt((deep + 12) / Square);
            for (int y = 0; y + h <= rows; y++)
            {
                for (int x = 1; x + w < cols; x++)
                {
                    Vector2 at = new Vector2((x + 0.5f * w) * Square, (y + 0.5f * h) * Square);
                    float far_ = (at - want).magnitude;
                    if (far_ >= least_) continue;
                    float score = far_ + 900 * Box(x, y, x + w - 1, y + h - 1);
                    if (score >= least_) continue;
                    least_ = score;
                    best = at;
                }
            }

            return best;
        }

        void Put(LabelSpec s, bool on, string text, Vector3 stage, Vector2 off)
        {
            if (s.Hidden == on)
            {
                s.Hidden = !on;
                dirty = true;
            }

            if (!on) return;
            Vector3 at = PersonRoot.Stage.TransformPoint(stage);
            if (s.Text != text) labels.SetText(s, text);
            if ((s.Data - at).sqrMagnitude < 1e-10f && (s.PixelOffset - off).sqrMagnitude < 0.25f) return;
            s.Data = at;
            s.PixelOffset = off;
            dirty = true;
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
