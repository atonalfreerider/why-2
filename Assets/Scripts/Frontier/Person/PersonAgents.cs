using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The agents of one person's mind (<see cref="PersonState.Agents"/>): small splinters of the stone in the head, cut from fourteen facets, that
    /// run errands and deal with each other; they are not people. They come loose one after the other and sit round the head like birds; one at a
    /// time flies, twice as large, while the rest of the picture goes down to a third, and when it is home the picture returns:
    /// one flies up the river to the leaves of the Tree this work deals with and comes back with a thread of light; one meets the paler splinter
    /// of somebody else half way, they circle in steps, flashes go to and fro, and then it waits at the palm until the hand's light answers (a
    /// payment stays with the person); one lays facets on the way from the hands to what is put out, and while posts are made it flies on to where
    /// the seen are and mostly falls back dark. What is said of them stands in Data/frontier/agents.json (Tools/frontier/build_agents.py), one
    /// sentence at a time, at the splinter that does it; a press on it says where it comes from. PnAgent.shader draws all of it from two meshes.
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
        }

        Words data;

        /// <summary>How much light the rest of the picture has just now: a third while one of them is on its errand (PersonRoot).</summary>
        internal static float Dims { get; private set; } = 1;

        /// <summary>Before the first sets out, and how long the picture stands as it was between two errands, seconds.</summary>
        const float Begins = 1.8f, Rests = 2.6f;

        /// <summary>The thing in the hand has so many facets at first; each errand of a maker lays one more.</summary>
        const int Laid = 10;

        /// <summary>Which one is out (-1: none yet), how far into its errand it is (above 1: home, and the picture has returned), and which time it is its turn.</summary>
        int out_ = -1, rounds, makes;

        float way_;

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

        /// <summary>The kinds of errand, and how long one round of each takes, seconds.</summary>
        const int Find = 0, Bargain = 1, Make = 2, Kinds = 3, Most = 6;

        static readonly float[] period = { 8.4f, 7.6f, 6.6f };

        /// <summary>A round with posts in it goes on to the sky of the seen.</summary>
        const float PostPeriod = 8.8f;

        /// <summary>Where each rests between errands, metres from the middle of the head: above and beside it, clear of the river.</summary>
        static readonly Vector3[] homes =
        {
            new Vector3(-0.46f, 0.34f, 0.0f), new Vector3(-0.22f, 0.52f, 0.05f), new Vector3(0.24f, 0.48f, -0.10f),
            new Vector3(-0.62f, 0.16f, 0.05f), new Vector3(0.40f, 0.30f, 0.0f), new Vector3(-0.14f, 0.70f, -0.05f)
        };

        /// <summary>On a screen held upright they rest higher and further out, over the dark, not in the river.</summary>
        static readonly Vector3[] tallHomes = { new Vector3(-0.52f, 0.50f, 0), new Vector3(-0.20f, 0.76f, 0), new Vector3(0.24f, 0.90f, 0) };

        // ---- the meshes: facets that write depth, and light (threads and soft shines) that is added

        const int Facets = 1100, Lights = 1400;

        Mesh mesh;
        GameObject go;
        readonly Vector3[] place = new Vector3[Facets * 3 + Lights * 4];
        readonly Vector4[] first = new Vector4[Facets * 3 + Lights * 4], second = new Vector4[Facets * 3 + Lights * 4];
        readonly Color[] colour = new Color[Facets * 3 + Lights * 4];
        int facets, lights, facetsWere, lightsWere;

        // ---- where things are in this frame, metres of the stage

        Vector3 head, mind, right, up, toEye;
        readonly Vector3[] palm = new Vector3[2], leaf = new Vector3[4], meet = new Vector3[2], far = new Vector3[2], post = new Vector3[16];
        readonly float[] leafWide = new float[4];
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

        LabelSpec say, card, life, seen;
        readonly Stand saidAt = new Stand(), cardAt = new Stand(), lifeAt = new Stand(), seenAt = new Stand();
        readonly List<LabelSpec> all = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        LabelSystem labels;
        float larger = 1;
        bool dirty, shown;
        int word, pinned = -1, carded;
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
            pinned = -1;
            wordFor = -1;
            shown = false;
            Dims = 1;
            out_ = -1;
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
            labels.Replace(this, all);
            Now = this;
            FrontierShots.Setting("agents", v => PersonState.SetAgents(v != "0"));
            FrontierShots.Setting("agentword", v => pinned = int.TryParse(v, out int n) ? n - 1 : -1);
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
        internal static bool Says(LabelSpec s) => Now != null && Now.shown && Now.all.Contains(s);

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
                    foreach (LabelSpec l in all) l.Hidden = true;
                    labels.MarkDirty();
                }

                return;
            }

            if (!go.activeSelf) go.SetActive(true);
            if (!PersonState.Choosing && PersonRoot.Since > 3.4f) clock += dt;
            many = PersonRoot.Phone || PersonRoot.Upright ? Kinds : Most;
            Around(cast, s, rig);

            facets = lights = 0;
            Turns();
            Lens door = FrontierState.Lens;
            // only at People: at the other doors the river and the roads are what is looked at
            bool flies = out_ >= 0 && way_ < (out_ % Kinds == Find ? 1.26f : 0.98f) && much > 0.6f && PersonRoot.Door(Lens.Money) < 0.5f && door != Lens.Attention && door != Lens.Power && PersonRoot.Door(Lens.Future) < 0.5f && !PersonState.Choosing;
            Dims = Mathf.MoveTowards(Dims, flies ? 0.34f : 1, dt * 1.5f);
            for (int k = 0; k < many; k++) Errand(k, cast);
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

            Leaves();

            // half way to whoever they deal with: up and to the left of the head, where the dark is; the other one comes from the far side of it
            Vector3 m = head + (PersonRoot.Upright ? new Vector3(-0.50f, 0.56f, 0) : new Vector3(-0.98f, 0.46f, 0));
            meet[0] = meet[1] = Inside(m, 330);
            // the other one comes out of another head at the edge of the picture: nobody's name, two minds and two helpers
            Vector2 seenMeet = PersonRoot.Seen(meet[0]);
            far[0] = far[1] = PersonRoot.Spot(upright ? 96 : 128, seenMeet.y - (upright ? 100 : 20));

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

        /// <summary>A place that is seen at least so many units of the interface inside the picture.</summary>
        static Vector3 Inside(Vector3 at, float keep)
        {
            Vector2 p = PersonRoot.Seen(at);
            float x = Mathf.Clamp(p.x, keep, Mathf.Max(keep, PersonRoot.Width - keep));
            return Mathf.Abs(x - p.x) < 0.5f ? at : PersonRoot.Spot(x, p.y);
        }

        /// <summary>The leaves that are touched: on the crown this work hangs on, and on the places it reaches, as far as those are seen.</summary>
        void Leaves()
        {
            int n = 0;
            PersonFieldLayer field = PersonFieldLayer.Now;
            ChainNet.Node own = PersonRoot.Crown();
            for (int k = -1; k < 3 && n < 4 && ChainGpu.Now != null; k++)
            {
                ChainNet.Node at = k < 0 ? own : field?.Place(k);
                if (at == null || k >= 0 && at == own) continue;
                Vector3 middle = PersonRoot.OnStage(ChainGpu.Now.At[at.Index]);
                Vector2 p = PersonRoot.Seen(middle);
                if (k >= 0 && (p.x < 30 || p.x > PersonRoot.Width - 30 || p.y < 60)) continue;
                leafWide[n] = Mathf.Max(0.05f, 0.8f * ChainGpu.Now.Reach[at.Index] * PersonRoot.Scale);
                leaf[n++] = middle;
            }

            if (n == 0)
            {
                leaf[0] = PersonRiverLayer.Dark;
                leafWide[0] = 0.4f;
                n = 1;
            }

            // fewer than four places: more leaves of the same crowns
            for (int k = n; k < 4; k++)
            {
                leaf[k] = leaf[k % n];
                leafWide[k] = leafWide[k % n];
            }

            for (int k = 0; k < 4; k++)
            {
                float a = 2.4f * k + 0.7f;
                leaf[k] += (right * Mathf.Cos(a) + up * (0.35f + 0.4f * Mathf.Sin(a))) * leafWide[k];
            }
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

        /// <summary>One errand at a time, in turn: who is out and how far, and how many times one has laid a facet on the thing.</summary>
        void Turns()
        {
            float t = clock - Begins, cycle = 0;
            for (int kind = 0; kind < Kinds; kind++) cycle += Period(kind) + Rests;
            out_ = -1;
            makes = 0;
            if (t < 0) return;
            int c = Mathf.FloorToInt(t / cycle);
            float r = t - c * cycle;
            for (int kind = 0; kind < Kinds; kind++)
            {
                float long_ = Period(kind) + Rests;
                if (r < long_ || kind == Kinds - 1)
                {
                    int turn = c * Kinds + kind;
                    out_ = turn % many;
                    rounds = turn / many;
                    way_ = r / Period(kind);
                    makes = c + (kind == Make && way_ > 0.5f ? 1 : 0);
                    return;
                }

                r -= long_;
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

        /// <summary>Where a finder is so far into its round.</summary>
        Vector3 Finding(int k, float f)
        {
            Vector3 home = Home(k);
            if (f < 0.07f) return Arc(home, River(1.2f, HandOver), up * 0.08f, Ease(f / 0.07f));
            if (f < 0.30f)
            {
                float t = Ease(Part(f, 0.07f, 0.30f));
                return Vector3.Lerp(River(Mathf.Lerp(1.2f, Upriver, t), HandOver + 0.22f * Mathf.Sin(Mathf.PI * t)), leaf[0], Ease(Part(t, 0.7f, 1)));
            }

            if (f < 0.56f)
            {
                // four leaves, one after the other: over to it, and a moment at it
                float t = Part(f, 0.30f, 0.56f) * 4;
                int j = Mathf.Min(3, (int)t);
                if (j == 0) return leaf[0] + up * (0.02f * Mathf.Sin(t * 9));
                float go_ = Ease(Part(t - j, 0, 0.6f));
                return Arc(leaf[j - 1], leaf[j], up * 0.35f * leafWide[j], go_);
            }

            // back down along the river of money, a hand's breadth over it all the way, and only at the end across to its place
            float back = Part(f, 0.56f, 0.93f);
            // near the head it lifts over it
            float u = Mathf.Lerp(Upriver, 0.3f, Mathf.Lerp(back, Ease(back), 0.5f));
            Vector3 on = River(u, HandOver + 0.12f * (1 - Ease(Part(u, 0.3f, 1.2f))));
            on = Vector3.Lerp(leaf[3], on, Ease(Part(back, 0, 0.24f)));
            return Vector3.Lerp(on, home, Ease(Part(back, 0.92f, 1)));
        }

        /// <summary>Where one that bargains is; theirs: the splinter of the other one, which comes from the far side.</summary>
        Vector3 Bargaining(int k, float f, bool theirs)
        {
            int which = k / Kinds;
            Vector3 m = meet[which];
            const float round = 0.15f;
            float turn = (theirs ? Mathf.PI : 0) + Mathf.PI * (which == 0 ? 0 : 0.5f);
            if (f >= 0.24f)
            {
                // they circle each other in steps of a sixth
                float t = Part(f, 0.24f, 0.62f) * 6;
                int step = Mathf.Min(5, (int)t);
                turn += Mathf.PI / 3 * (step + (t >= 6 ? 1 : Ease(Part(t - step, 0, 0.55f))));
            }

            Vector3 at = m + (right * Mathf.Cos(turn) + up * (0.75f * Mathf.Sin(turn))) * round;
            if (f < 0.24f)
            {
                Vector3 from = theirs ? far[which] : Home(k);
                return Arc(from, at, up * (theirs ? -0.10f : 0.16f), Ease(f / 0.24f));
            }

            if (f < 0.70f) return at;
            if (theirs) return Arc(at, far[which], up * 0.12f, Ease(Part(f, 0.70f, 0.90f)));
            Vector3 wait = Waiting(which);
            if (f < 0.78f) return Arc(at, wait, up * 0.20f, Ease(Part(f, 0.70f, 0.78f)));
            if (f < 0.94f) return wait + up * (0.008f * Mathf.Sin(clock * 3));
            return Arc(wait, Home(k), up * 0.14f, Ease(Part(f, 0.94f, 1)));
        }

        /// <summary>Where it waits for the hand: short of the palm, and not on it.</summary>
        Vector3 Waiting(int which) => palm[pays] + Vector3.up * (0.15f + 0.10f * which) + toEye * 0.10f + right * (0.20f * outward[pays]);

        // ---------------------------------------------------------------- the thing that is made

        /// <summary>
        /// The thing of their work: one closed cut stone of twenty four facets, a point below, a girdle of six, a smaller ring above it and a low
        /// cap. Listed from the point upward, which is the order they are laid in; its height is 1.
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

        /// <summary>How high the finished thing is, metres: seen as a thing, and never larger than a hand holds well.</summary>
        float Whole(Vector3 at) => Metres(at, 1.45f * least, 0.15f);

        /// <summary>Where the thing is begun: just over the hand.</summary>
        Vector3 Seat(int h) => palm[h] + Vector3.up * (0.04f + 0.55f * Whole(palm[h])) + toEye * 0.07f + right * (0.06f * outward[h]);

        /// <summary>The output whose thing is made in this round, or null where nothing is put out.</summary>
        PersonNet.Output Made(int k, int round)
        {
            if (posts == 0) return null;
            return PersonState.Net.Outputs[made[((round + k / Kinds) % posts + posts) % posts]];
        }

        /// <summary>The thing that stays in the hand: each errand of a maker adds one facet to it, and one sees which.</summary>
        void InHand()
        {
            if (out_ < 0 || posts == 0 && !posting) return;
            const int h = 1;
            bool laying = out_ % Kinds == Make && way_ < 0.95f;
            int closed = Laid + makes % (Cuts - Laid + 1);
            // the one being laid comes in from outside while its maker flies round
            float come = laying && way_ > 0.28f && way_ <= 0.5f ? Part(way_, 0.28f, 0.5f) : 0;
            // it comes by growing, not by getting light: a cut body without light would be a black hole in the hand
            float grown = Mathf.Min(much, Ease(way_ * 8 + makes)), whole = Whole(palm[h]), tall = whole * grown;
            if (grown < 0.02f) return;
            Vector3 middle = Seat(h);
            Quaternion turned = Quaternion.AngleAxis(-22, right) * Quaternion.AngleAxis(14 * clock, Vector3.up);
            float[] tiers = self.Work.tiers;
            float light = Mathf.Min(1, 1.5f * much);
            float fresh = laying && way_ > 0.5f ? 1 - Ease(Part(way_, 0.62f, 0.95f)) : 0;
            for (int j = 0; j < Cuts; j++)
            {
                Vector3 a = turned * stone[3 * j], b = turned * stone[3 * j + 1], c = turned * stone[3 * j + 2];
                float share = Mathf.Repeat(0.6180340f * (j + 1), 1);
                Color tier = share < tiers[0] ? GraphStyle.Matter : share < tiers[0] + tiers[1] ? GraphStyle.Life : Mind;
                if (j < closed)
                {
                    bool newest = j == closed - 1 && fresh > 0;
                    Facet(middle + a * tall, middle + b * tall, middle + c * tall, newest ? Color.Lerp(tier, White, fresh) : tier, light * (newest ? 0.9f + 1.4f * fresh : 0.9f), lit[j] * 0.7f, PersonLaw.Chance(j, 97), true);
                    continue;
                }

                // closed from the first: what is not yet laid is dim
                Facet(middle + a * tall, middle + b * tall, middle + c * tall, tier, 0.28f * light, Vector3.zero, 0.5f, true);
                if (j != closed || come <= 0) continue;
                Vector3 flies = (a + b + c).normalized * (1.6f * (1 - Ease(come)));
                Facet(middle + (a + flies) * tall, middle + (b + flies) * tall, middle + (c + flies) * tall, White, light * 1.6f, lit[j], 0.5f, true);
                Strip(Where(out_, way_, rounds), middle + (a + b + c) / 3 * tall + flies * tall, 1.6f, White, 0.6f * light, 0.9f * light);
            }

            if (fresh > 0) Glow(middle, 1.1f * tall * PersonRoot.PixelsPerMetre(middle) / dot, White, 0.35f * fresh * light);
        }

        /// <summary>Where one that makes is: round the thing while it lays it, under it while it rises.</summary>
        Vector3 Making(int k, float f, int round)
        {
            int which = k / Kinds, h = 1 - which;
            Vector3 seat = Seat(h), to = Post(k, round, h);
            float wide = 0.62f * Whole(palm[h]);
            Vector3 Circling(float t)
            {
                float a = 1.6f + Mathf.PI * 2.4f * t * outward[h];
                return seat + (right * (1.15f * Mathf.Cos(a)) + up * (0.45f + 0.55f * Mathf.Sin(a)) + toEye * 0.3f) * wide;
            }

            if (f < 0.16f) return Arc(Home(k), Circling(0), right * (h == 0 ? -0.14f : 0.14f), Ease(f / 0.16f));
            if (f < 0.62f) return Circling(Part(f, 0.16f, 0.62f));
            Vector3 from = Circling(1);
            if (!Sends)
            {
                Vector3 under = to - up * (1.1f * wide);
                return f < 0.86f ? Vector3.Lerp(from, under, Ease(Part(f, 0.62f, 0.86f))) : Arc(under, Home(k), up * 0.16f, Ease(Part(f, 0.86f, 0.99f)));
            }

            // up to where the seen are; most come back dark, straight down
            Vector3 high = High(which, to);
            if (f < 0.78f) return Arc(from, high, right * -0.18f, Ease(Part(f, 0.62f, 0.78f)));
            float t = Part(f, 0.78f, 1);
            return Vector3.Lerp(high, Home(k), t * t) + right * (0.05f * Mathf.Sin(9 * t + k) * (1 - t));
        }

        /// <summary>Where the finished thing rises to: up from the hand, a little out on the side of that hand and toward the light of what it
        /// is, so that nothing is carried across the face.</summary>
        Vector3 Post(int k, int round, int h)
        {
            Vector3 from = Seat(h), way = up * 0.9f + right * (0.45f * outward[h]);
            if (posts > 0)
            {
                Vector3 p = post[((round + k / Kinds) % posts + posts) % posts] - from;
                if (Vector3.Dot(p.normalized, right) * outward[h] >= 0.15f) way = way.normalized * 0.65f + p.normalized * 0.35f;
            }

            return from + way.normalized * 0.30f;
        }

        /// <summary>Where one that goes to be seen turns back: over the person, and behind the door to attention well up among the points.</summary>
        Vector3 High(int which, Vector3 to)
        {
            Vector3 near = to + new Vector3(-0.15f + 0.3f * which, 1.3f, 0.3f);
            if (above < 0.01f) return near;
            Vector2 p = PersonRoot.Seen(head);
            return Vector3.Lerp(near, PersonRoot.Spot(p.x + 70 + 190 * which, 560 + 70 * which), above);
        }

        Vector3 Where(int k, float f, int round)
        {
            int kind = k % Kinds;
            return kind == Find ? Finding(k, f) : kind == Bargain ? Bargaining(k, f, false) : Making(k, f, round);
        }

        static readonly Color Mind = new Color(0.22f, 0.45f, 1.0f), Theirs = new Color(0.56f, 0.66f, 0.95f), White = new Color(0.90f, 0.94f, 1f);

        /// <summary>One splinter of the mind on its errand: it, the thread it draws and what it leaves.</summary>
        void Errand(int k, PersonCast cast)
        {
            int kind = k % Kinds;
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
                return;
            }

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
            float knows = word == 3 && wordFor >= 0 ? Ease(wordFor / 0.6f) : 0;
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

            // the one that is out is twice as large as those that wait, and grows and shrinks as it leaves and comes home
            float size = 1 + Ease(f / 0.08f) * (1 - Ease(Part(f, 0.92f, 1)));
            // one on its way to be seen behind the door to attention: large enough to be found among the points, white edged, a trail behind it
            float rises = kind == Make && Sends ? above * Ease(Part(f, 0.62f, 0.70f)) * (1 - Ease(Part(f, 0.95f, 1))) : 0;
            if (rises > 0.01f)
            {
                size = Mathf.Max(size, 1 + 1.3f * rises);
                Vector3 was = Where(k, 0.62f, round);
                const int pieces = 16;
                for (int i = 1; i <= pieces; i++)
                {
                    Vector3 p = Where(k, Mathf.Lerp(0.62f, Mathf.Min(f, 0.78f), i / (float)pieces), round);
                    float fades = 1 - Ease(Part(f, 0.80f, 0.92f));
                    Strip(was, p, 1.6f, Color.Lerp(Mind, White, 0.4f), much * rises * fades * (i - 1) / pieces, much * rises * fades * i / pieces);
                    was = p;
                }
            }

            // the way it has flown from the person, or back to them, stays a moment in the air
            if (kind == Bargain) Wake(k, f, round, 0, 0.24f);
            if (kind == Find)
            {
                Wake(k, f, round, 0.07f, 0.30f);
                Wake(k, f, round, 0.56f, 0.93f);
                // the leaf it touches lights for a moment
                for (int j = 0; j < 4; j++)
                {
                    float since = (f - 0.30f - 0.065f * j - (j == 0 ? 0 : 0.035f)) * Period(Find);
                    if (since < 0 || since > 1.1f) continue;
                    float lit_ = Mathf.Min(1, since / 0.12f) * (1 - Ease(Part(since, 0.45f, 1.1f)));
                    Leaf(leaf[j], lit_ * much, k + 7 * j);
                }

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
            else
            {
                if (Sends && f > 0.62f)
                {
                    bool stays = (round + k) % 5 == 2;
                    float fallen = stays ? 0 : Ease(Part(f, 0.76f, 0.88f));
                    light *= 1 - 0.85f * fallen;
                    white = stays ? Ease(Part(f, 0.72f, 0.80f)) * (1 - Ease(Part(f, 0.93f, 1))) : 0.25f * (1 - fallen) * Ease(Part(f, 0.62f, 0.74f));
                    // it goes out on the way down and comes back into being at home
                    light *= 1 - Part(f, 0.97f, 1);
                }
            }

            // what flies leaves a short wake
            float speed = ahead.magnitude / Mathf.Max(1e-4f, 0.024f * Period(kind));
            if (speed > 0.12f && born >= 1)
            {
                Vector3 was = at;
                for (int i = 1; i <= 5; i++)
                {
                    Vector3 p = Where(k, Mathf.Max(0, f - 0.011f * i), round);
                    // never longer than a short tail, however fast it flies
                    p = at + Vector3.ClampMagnitude(p - at, Tail * i / 5f);
                    float a = 0.55f * (1 - (i - 1) / 5f), b = 0.55f * (1 - i / 5f);
                    Strip(was, p, 2.4f * (1 - i / 6f), Mind, a * much * light, b * much * light);
                    was = p;
                }
            }

            Vector3 way = ahead.sqrMagnitude > 1e-8f ? ahead.normalized : (up + right * 0.4f).normalized;
            // at rest it looks up and out, and turns slowly
            way = Vector3.Slerp((up + right * (homes[k].x < 0 ? -0.6f : 0.6f) + toEye * 0.2f).normalized, way, Ease(speed / 0.35f));
            Splinter(at, way, 0.9f * clock + 2.1f * k, size, Color.Lerp(Mind, White, 0.6f * white), much * light, white);
            if (born >= 1) Trail(cast, k, at, 1);
        }

        /// <summary>Whose it is, also in a still picture: a short trail of shards from it back toward the brow.</summary>
        void Trail(PersonCast cast, int k, Vector3 at, float born)
        {
            Vector3 back = cast.Two[0].Brow - at;
            float far = back.magnitude;
            if (far < 0.05f || born < 1) return;
            back /= far;
            Vector3 side = Vector3.Cross(back, toEye).normalized;
            for (int i = 0; i < 4; i++)
            {
                float step = Metres(at, 30 + 19 * i, 0);
                if (step > far - 0.04f) break;
                float size = Metres(at, 9 - 1.5f * i, 0), c = PersonLaw.Chance(4 * k + i, 61);
                Vector3 p = at + back * step + side * (Metres(at, 4, 0) * Mathf.Sin(2.2f * clock + 1.7f * i + k));
                Facet(p - back * (1.3f * size), p + side * (0.8f * size), p - side * (0.8f * size) + back * (0.5f * size), Color.Lerp(Mind, White, 0.2f), 0.62f * much * (1 - 0.18f * i), new Vector3(0, 0.6f, 0), c);
            }
        }

        /// <summary>What one brought home is seen: after a finder, the strand it flew along is brighter for a while.</summary>
        void Brought()
        {
            if (out_ < 0 || out_ % Kinds != Find || way_ < 0.9f) return;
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
            if (f <= from || f > to + Lasts / Period(k % Kinds)) return;
            float period_ = Period(k % Kinds);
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

        /// <summary>The other mind: somebody's head and shoulders cut from facets, dim, seen from the side as it looks toward whoever it deals with.</summary>
        void Other(Vector3 at, float on)
        {
            if (on <= 0.05f) return;
            // it too comes by growing
            float r = Metres(at, upright ? 34 : 44, 0) * Mathf.Lerp(0.3f, 1, on);
            on = Mathf.Min(1, 2.5f * on);
            Color dim = GraphStyle.Humans * 0.6f;
            Vector3 toward = right, side = Vector3.Cross(Vector3.up, toward).normalized;
            Vector3 On(float round, float high, float out__) => at + (toward * Mathf.Cos(round) + side * Mathf.Sin(round)) * (out__ * r) + Vector3.up * (high * r);
            int n = 0;
            void F(Vector3 a, Vector3 b, Vector3 c, float light, bool edged) => Facet(a, b, c, dim, on * light, edged ? new Vector3(1, 0, 0) : Vector3.zero, PersonLaw.Chance(n++, 62), true);
            Vector3 crown = at + Vector3.up * (1.2f * r), chin = at + toward * (0.62f * r) - Vector3.up * (0.95f * r), nape = at - Vector3.up * (0.7f * r) - toward * (0.45f * r), nose = at + toward * (1.32f * r) - Vector3.up * (0.08f * r);
            const int round_ = 8;
            for (int i = 0; i < round_; i++)
            {
                float a = 2 * Mathf.PI * i / round_, b = 2 * Mathf.PI * (i + 1) / round_;
                F(crown, On(b, 0.60f, 0.86f), On(a, 0.60f, 0.86f), 1, true);
                F(On(a, 0.60f, 0.86f), On(b, 0.60f, 0.86f), On(a, -0.20f, 0.90f), 0.95f, false);
                F(On(b, 0.60f, 0.86f), On(b, -0.20f, 0.90f), On(a, -0.20f, 0.90f), 0.95f, false);
                // below the cheeks it closes to the chin in front and to the nape behind
                F(On(a, -0.20f, 0.90f), On(b, -0.20f, 0.90f), i < 2 || i >= round_ - 2 ? chin : nape, 0.85f, true);
                // the neck
                F(On(a, -0.45f, 0.46f), On(b, -0.45f, 0.46f), On(a, -1.25f, 0.52f), 0.7f, false);
                F(On(b, -0.45f, 0.46f), On(b, -1.25f, 0.52f), On(a, -1.25f, 0.52f), 0.7f, false);
            }

            // the nose says which way it looks, the shoulders that it is somebody
            F(On(0, 0.34f, 0.86f), nose, On(0.6f, -0.10f, 0.86f), 1.2f, true);
            F(On(0, 0.34f, 0.86f), On(-0.6f, -0.10f, 0.86f), nose, 1.2f, true);
            F(nose, On(-0.6f, -0.10f, 0.86f), On(0.6f, -0.10f, 0.86f), 0.8f, false);
            Vector3 front = at + toward * (0.75f * r) - Vector3.up * (1.55f * r), back = at - toward * (0.7f * r) - Vector3.up * (1.45f * r);
            for (int k = 0; k < 2; k++)
            {
                float way = k == 0 ? 1 : -1;
                Vector3 shoulder = at + side * (way * 1.7f * r) - Vector3.up * (1.65f * r), foot = shoulder - Vector3.up * (1.0f * r) - side * (way * 0.3f * r);
                Vector3 neck = at + side * (way * 0.5f * r) - Vector3.up * (1.1f * r), under = at - Vector3.up * (2.7f * r);
                F(neck, front, shoulder, 0.9f, true);
                F(neck, shoulder, back, 0.9f, true);
                F(front, foot, shoulder, 0.6f, false);
                F(front, under, foot, 0.55f, true);
                F(back, shoulder, foot, 0.5f, false);
                F(back, foot, under, 0.5f, true);
            }
        }

        /// <summary>What goes on between two that bargain, and between one of them and the hand. Returns how brightly ours shines.</summary>
        float Dealing(int k, float f, int round, Vector3 ours, PersonCast cast)
        {
            int which = k / Kinds, h = pays;
            bool wins = (round + which) % 2 == 0;
            float after = Ease(Part(f, 0.62f, 0.68f));
            Vector3 other = Bargaining(k, f, true), ahead = Bargaining(k, Mathf.Min(1, f + 0.012f), true) - Bargaining(k, Mathf.Max(0, f - 0.012f), true);
            float shows = Ease(Part(f, 0.04f, 0.18f)) * (1 - Ease(Part(f, 0.72f, 0.86f)));
            float theirs = 0.85f * Mathf.Lerp(1, wins ? 0.65f : 1.25f, after), mine = Mathf.Lerp(1, wins ? 1.3f : 0.75f, after);
            float head_ = much * Ease(Part(f, 0.02f, 0.12f)) * (1 - Ease(Part(f, 0.90f, 0.99f)));
            Other(far[which], head_);
            if (shows > 0.01f)
            {
                Vector3 way = ahead.sqrMagnitude > 1e-8f && (f < 0.24f || f > 0.70f) ? ahead.normalized : (ours - other).normalized;
                Splinter(other, way, -0.8f * clock + k, 1.7f, Theirs, much * shows * theirs, 0);
            }

            // while they deal a faint line holds the two together
            if (f > 0.24f && f < 0.70f)
            {
                float tie = Ease(Part(f, 0.24f, 0.30f)) * (1 - Ease(Part(f, 0.64f, 0.70f)));
                Strip(ours, other, 1.3f, White, 0.28f * much * tie, 0.28f * much * tie);
                Glow(0.5f * (ours + other), 58, Mind, 0.16f * much * tie);
            }

            // short flashes to and fro
            for (int i = 0; i < 4; i++)
            {
                float t = Part(f, 0.28f + 0.085f * i, 0.28f + 0.085f * i + 0.05f);
                if (t <= 0 || t >= 1) continue;
                Vector3 a = i % 2 == 0 ? ours : other, b = i % 2 == 0 ? other : ours;
                Strip(Vector3.Lerp(a, b, Mathf.Max(0, t - 0.45f)), Vector3.Lerp(a, b, t), 3.4f, White, 0.15f * much, much);
                Glow(Vector3.Lerp(a, b, t), 12, White, 0.9f * much);
            }

            // a little more light stays with the brighter one
            if (f > 0.62f && f < 0.96f) Glow(wins ? ours : other, 30, Mind, 0.5f * much * after * (wins ? 1 : shows));

            // the thread waits at the palm until the hand's light answers; asleep it does not answer
            if (f > 0.74f && f < 0.99f)
            {
                Vector3 tip = palm[h] + Vector3.up * 0.015f;
                bool answers = !asleep;
                float reach = 0.66f * Ease(Part(f, 0.76f, 0.82f)) + (answers ? 0.34f * Ease(Part(f, 0.90f, 0.93f)) : 0);
                float gone = answers ? Ease(Part(f, 0.95f, 0.99f)) : Ease(Part(f, 0.95f, 0.99f));
                Vector3 end = Vector3.Lerp(ours, tip, reach);
                Strip(ours, end, 1.8f, White, much * (1 - gone), much * (1 - gone));
                Glow(end, 7 + 2 * Mathf.Sin(clock * 6), White, 0.9f * much * (1 - gone));
                if (answers && f > 0.88f)
                {
                    float lit = Ease(Part(f, 0.88f, 0.92f)) * (1 - Ease(Part(f, 0.94f, 0.99f)));
                    Glow(tip, 38, Mind, 1.1f * much * lit);
                    Glow(tip, 14, White, 0.8f * much * lit);
                }
            }

            return mine;
        }

        /// <summary>A leaf that lights: three shards and a soft shine.</summary>
        void Leaf(Vector3 at, float on, int chance)
        {
            if (on <= 0.01f) return;
            for (int i = 0; i < 3; i++)
            {
                float a = 2.1f * i + chance;
                Vector3 way = right * Mathf.Cos(a) + up * Mathf.Sin(a), side = Vector3.Cross(way, toEye).normalized;
                float l = Metres(at, 13, 0) * (0.6f + 0.4f * on);
                Facet(at + way * (0.25f * l), at + way * (0.65f * l) + side * (0.3f * l) + toEye * (0.1f * l), at + way * (1.15f * l), Color.Lerp(Mind, White, 0.6f), 1.7f * on, new Vector3(0, 1, 0), 0.7f);
            }

            Glow(at, 24, Mind, 0.75f * on);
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
            Glow(at, 0.62f * l * PersonRoot.PixelsPerMetre(at) / dot, tier, 0.24f * light);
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

        /// <summary>Which of two that bargain is at it.</summary>
        int Dealer() => out_ >= 0 && out_ % Kinds == Bargain ? out_ / Kinds : 0;

        int dealer;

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
            int count = data.words.Length;
            Settle(dt);

            // one sentence at a time, the one that tells of the errand that is flown
            if (pinned >= 0)
            {
                if (word != pinned || wordFor < 0)
                {
                    word = pinned % count;
                    wordFor = 0;
                    dealer = Dealer();
                }
            }
            else if (words)
            {
                int tells = out_ < 0 || way_ > 1 ? -1 : out_ % Kinds == Find ? 0 : out_ % Kinds == Make ? 3 : way_ < 0.70f ? 1 : 2;
                if (tells < 0 || tells >= count)
                {
                    if (carded != 1) wordFor = -1;
                }
                else if (wordFor < 0 || word != tells && carded != 1)
                {
                    word = tells;
                    wordFor = 0;
                    dealer = Dealer();
                }
                else wordFor += dt;
            }

            float high_ = high, width = PersonRoot.Width;
            Vector2 headSeen = PersonRoot.Seen(head);

            // under the roads' head: what has been counted of people with such a tool
            bool lives = words && door == Lens.Future && PersonRoot.Door(Lens.Future) > 0.6f;
            Say(life, lifeAt, lives, data.life.says, new Vector2(tall ? 0.5f * width : 0.40f * width, tall ? PersonWords.Head + 40 : 110), door);

            bool famous = words && door == Lens.Attention && posting && PersonRoot.Door(Lens.Attention) > 0.9f;
            Say(seen, seenAt, famous, data.seen.says, new Vector2(width * (tall ? 0.5f : 0.27f), tall ? 430 : 215), door);

            // the sentence stands near what it tells of, in the nearest place that is free
            bool speaks = words && wordFor >= 0 && door != Lens.Attention;
            Vector2 want = default;
            if (speaks && !saidAt.Held)
            {
                if (word == 0) want = PersonRoot.Seen(leaf[0]) + new Vector2(-330, -30);
                else if (word == 1) want = PersonRoot.Seen(meet[dealer]) + new Vector2(20, -100);
                else if (word == 2) want = PersonRoot.Seen(palm[pays]) + new Vector2(outward[pays] * 230, 90);
                else want = PersonRoot.Seen(palm[1]) + new Vector2(outward[1] * 260, -120);
            }

            Say(say, saidAt, speaks, data.words[word].says, want, door);

            // where it comes from, under what was pressed
            Said of = carded == 1 ? data.words[word] : carded == 2 ? data.life : data.seen;
            LabelSpec under = carded == 1 ? say : carded == 2 ? life : seen;
            Stand by = carded == 1 ? saidAt : carded == 2 ? lifeAt : seenAt;
            bool opened = carded > 0 && !under.Hidden;
            Say(card, cardAt, opened, opened ? of.card : null, opened ? by.At + new Vector2(0, by.Deep / 2 + 50 * larger) : default, door);

            if (dirty) labels.MarkDirty();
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
                float size = (s == card ? 14 : s == life ? 16 : 17) * larger;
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
            for (int i = 0; i < 2; i++) Limb(meet[i], meet[i], 0.20f, 3 * Soft);
            for (int k = 0; k < many; k++) Limb(Home(k), Home(k), 0.09f, Soft);
            for (int h = 0; h < 2; h++) Limb(Seat(h), Seat(h) + up * 0.28f, 0.6f * Whole(palm[h]), 1);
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
