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
    /// run errands and deal with each other; they are not people. They come loose one after the other and each then goes round a loop of its own:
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

        /// <summary>Whether agents can do a good part of the work of this output (judged).</summary>
        public static bool Carries(string output) => Now != null && Array.IndexOf(Now.data.carries, output) >= 0;

        public static string Carried => Now?.data.carried;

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

        const int Facets = 640, Lights = 900;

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
        bool posting, asleep;
        float dot = 1, bend = 1, least = 46, above;

        /// <summary>The height of the picture in units of the interface.</summary>
        float high = 1080;
        readonly float[] outward = new float[2];
        bool upright;
        int pays;

        float there, clock, much;
        int many = Most;
        PersonSelf whose;

        // ---- the words

        LabelSpec say, card, life, seen;
        readonly List<LabelSpec> all = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        LabelSystem labels;
        float larger = 1;
        bool dirty, shown;
        int word, pinned = -1, carded;
        float wordFor = -1, waited;
        static readonly Color Bright = new Color(0.94f, 0.96f, 1f), Quiet = new Color(0.72f, 0.77f, 0.88f);

        /// <summary>How long a sentence stands, seconds, and how long one waits for the splinter it is about.</summary>
        const float Stands = 5.2f, Waits = 9f;

        /// <summary>Other places for the card, about what was pressed.</summary>
        readonly Vector2[] aside = new Vector2[4];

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
            waited = 0;
            shown = false;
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
            // where something else already stands, a little aside: a sentence that is due is not left unsaid
            say.Fallbacks = new[] { new Vector2(0, -52), new Vector2(0, 52), new Vector2(-170, 0), new Vector2(170, 0) };
            card = Add(14, 9.5f, TextAlignmentOptions.Center, Quiet, () => carded = 0);
            card.Fallbacks = aside;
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
                clock = waited = 0;
                word = carded = 0;
                wordFor = -1;
            }
            there = Mathf.MoveTowards(there, on ? 1 : 0, dt / 0.8f);
            // at Power the hands are for the handles
            much = there * (stage ? PersonRoot.Came(2.8f, 3.6f) * (1 - PersonRoot.Door(Lens.Power)) * (1 - PersonRoot.Two) * PersonRoot.Show.x : 0);
            if (!stage || much <= 0.005f)
            {
                if (!on && there <= 0) clock = 0;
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
            for (int k = 0; k < many; k++) Errand(k, cast);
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
            meet[0] = meet[1] = Inside(m, 190);
            far[0] = meet[0] - right * 1.35f + up * 0.04f + Vector3.forward * 0.7f;
            far[1] = meet[1] - right * 1.15f - up * 0.62f + Vector3.forward * 0.4f;

            posts = 0;
            posting = false;
            PersonNet net = PersonState.Net;
            for (int i = 0; i < s.Does.Length && posts < post.Length; i++)
            {
                if (!s.Does[i] || net.Outputs[i].id == "kin-care") continue;
                posting |= net.Outputs[i].id == "content";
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

        float Period(int kind) => kind == Make && posting ? PostPeriod : period[kind];

        /// <summary>When a splinter comes loose: one after the other, the second of each kind half a round behind the first, so that no two are ever alike.</summary>
        float Loose(int k) => k < Kinds ? 0.6f * k : 0.6f * (k - Kinds) + 0.5f * Period(k % Kinds);

        /// <summary>Where one is in its round, 0 to 1, and in which round; false while it is still in the stone.</summary>
        bool At(int k, out float f, out int round)
        {
            float t = (clock - Loose(k)) / Period(k % Kinds);
            f = t - Mathf.Floor(t);
            round = Mathf.FloorToInt(t);
            return t >= 0 && k < many;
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

        /// <summary>Where a finder is so far into its round.</summary>
        Vector3 Finding(int k, float f)
        {
            Vector3 home = Home(k), start = River(1.1f, 0.20f);
            if (f < 0.08f) return Arc(home, start, up * 0.08f, Ease(f / 0.08f));
            if (f < 0.38f)
            {
                float t = Ease(Part(f, 0.08f, 0.38f)), u = Mathf.Lerp(1.1f, PersonRoot.Length, t);
                return Vector3.Lerp(River(u, 0.20f + 0.25f * Mathf.Sin(Mathf.PI * t)), leaf[0], Ease(Part(t, 0.6f, 1)));
            }

            if (f < 0.64f)
            {
                // four leaves, one after the other: over to it, and a moment at it
                float t = Part(f, 0.38f, 0.64f) * 4;
                int j = Mathf.Min(3, (int)t);
                if (j == 0) return leaf[0] + up * (0.02f * Mathf.Sin(t * 9));
                float go_ = Ease(Part(t - j, 0, 0.6f));
                return Arc(leaf[j - 1], leaf[j], up * 0.35f * leafWide[j], go_);
            }

            return Return(home, Ease(Part(f, 0.64f, 0.92f)));
        }

        /// <summary>The way back from the last leaf, high over the river.</summary>
        Vector3 Return(Vector3 home, float t) => Cubic(leaf[3], River(7.5f, 0.50f), River(1.6f, 0.42f) + Vector3.forward * 0.5f, home, t);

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

        /// <summary>Where one that makes is.</summary>
        Vector3 Making(int k, float f, int round)
        {
            int which = k / Kinds, h = 1 - which;
            Vector3 from = palm[h] + Vector3.up * 0.09f + toEye * 0.06f, to = Post(k, round, h);
            if (f < 0.18f) return Arc(Home(k), from, right * (h == 0 ? -0.14f : 0.14f), Ease(f / 0.18f));
            if (f < 0.62f) return Arc(from, to, up * 0.10f, Part(f, 0.18f, 0.62f));
            if (!posting) return Arc(to, Home(k), up * 0.20f, Ease(Part(f, 0.62f, 0.94f)));
            // up to where the seen are; most come back dark, straight down
            Vector3 high = High(which, to);
            if (f < 0.78f) return Arc(to, high, right * -0.18f, Ease(Part(f, 0.62f, 0.78f)));
            float t = Part(f, 0.78f, 1);
            return Vector3.Lerp(high, Home(k), t * t) + right * (0.05f * Mathf.Sin(9 * t + k) * (1 - t));
        }

        /// <summary>Where what is laid in this round leads: a short way from the hand toward the light of one of the things put out, on the side of
        /// that hand, so that nothing is laid across the face.</summary>
        Vector3 Post(int k, int round, int h)
        {
            Vector3 from = palm[h], way = right * (0.9f * outward[h]) + up * 0.22f;
            for (int i = 0; i < posts; i++)
            {
                Vector3 p = post[((round + i + k / Kinds * 2) % posts + posts) % posts] - from;
                if (Vector3.Dot(p.normalized, right) * outward[h] < 0.15f) continue;   // across the body: not from this hand
                way = way.normalized * 0.65f + p.normalized * 0.35f;
                break;
            }

            return from + way.normalized * 0.46f;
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
            if (!At(k, out float f, out int round))
            {
                // it is about to come loose: its shard shines
                float soon = clock - Loose(k);
                if (soon > -0.5f && k < many) cast.Two[0].Body.Mind.Light(Shard(k), Mind, much);
                return;
            }

            Vector3 at = Where(k, f, round), ahead = Where(k, Mathf.Min(1, f + 0.012f), round) - Where(k, Mathf.Max(0, f - 0.012f), round);
            float light = 1, white = 0;
            // out of the stone the first time
            float born = (clock - Loose(k)) / 0.7f;
            if (born < 1)
            {
                at = Vector3.Lerp(cast.Two[0].Body.Mind.Shard(Shard(k)), at, Ease(born));
                light = 0.4f + 0.6f * born;
                cast.Two[0].Body.Mind.Light(Shard(k), Mind, much * (1 - born));
            }

            // as it sets out the stone tells it what is wanted: a thread to it, the stronger while that is what is said
            float tells = born >= 1 ? 1 - Ease(Part(f * Period(kind), 0.25f, 0.9f)) : 1 - Ease(Part(born, 0.7f, 1));
            float knows = word == 3 && wordFor >= 0 ? Ease(wordFor / 0.6f) * (1 - Ease(Part(wordFor, Stands - 0.8f, Stands))) : 0;
            tells = Mathf.Max(0.65f * tells, 0.55f * knows) * (1 - Ease(Part((at - mind).magnitude, 0.80f, 1.25f)));
            if (tells > 0.01f)
            {
                Strip(mind, at, 1.1f, Color.Lerp(Mind, White, 0.25f), much * tells, 0.45f * much * tells);
                if (knows > 0) cast.Two[0].Body.Mind.Light(Shard(k), White, much * knows);
            }

            float size = 1;
            // one on its way to be seen behind the door to attention: large enough to be found among the points, white edged, a trail behind it
            float rises = kind == Make && posting ? above * Ease(Part(f, 0.62f, 0.70f)) * (1 - Ease(Part(f, 0.95f, 1))) : 0;
            if (rises > 0.01f)
            {
                size = 1 + 1.3f * rises;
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

            if (kind == Find)
            {
                Thread(k, f, round, 0.64f, 0.92f);
                // the leaf it touches lights for a moment
                for (int j = 0; j < 4; j++)
                {
                    float since = (f - 0.38f - 0.065f * j - (j == 0 ? 0 : 0.035f)) * Period(Find);
                    if (since < 0 || since > 1.1f) continue;
                    float lit = Mathf.Min(1, since / 0.12f) * (1 - Ease(Part(since, 0.45f, 1.1f)));
                    Leaf(leaf[j], lit * much, k + 7 * j);
                }

                // the thread runs into the stone
                if (f > 0.90f)
                {
                    float t = Part(f, 0.90f, 1);
                    Vector3 stone = mind, from = Home(k);
                    Strip(Vector3.Lerp(from, stone, t), stone, 1.6f, White, much * (1 - 0.5f * t), much * (1 - 0.5f * t));
                    cast.Two[0].Body.Mind.Light(Shard(k), Mind, much * Mathf.Sin(Mathf.PI * t));
                }
            }
            else if (kind == Bargain) light *= Dealing(k, f, round, at, cast);
            else
            {
                Laid(k, f, round);
                // the round before fades where it was laid
                if (f < 0.22f && round > 0) Laid(k, 1 + f, round - 1);
                if (posting && f > 0.62f)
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
                    float a = 0.55f * (1 - (i - 1) / 5f), b = 0.55f * (1 - i / 5f);
                    Strip(was, p, 2.4f * (1 - i / 6f), Mind, a * much * light, b * much * light);
                    was = p;
                }
            }

            Vector3 way = ahead.sqrMagnitude > 1e-8f ? ahead.normalized : (up + right * 0.4f).normalized;
            // at rest it looks up and out, and turns slowly
            way = Vector3.Slerp((up + right * (homes[k].x < 0 ? -0.6f : 0.6f) + toEye * 0.2f).normalized, way, Ease(speed / 0.35f));
            Splinter(at, way, 0.9f * clock + 2.1f * k, size, Color.Lerp(Mind, White, 0.6f * white), much * light, white);
        }

        /// <summary>The shard of the stone a splinter belongs to.</summary>
        static int Shard(int k) => (13 * k + 5) % PersonMind.Shards;

        /// <summary>The thread along the way it came back: from where it began to where it is, and once it is home, going after it.</summary>
        void Thread(int k, float f, int round, float from, float to)
        {
            if (f <= from) return;
            float head_ = Mathf.Min(f, to), tail = f > to ? Mathf.Lerp(from, to, Ease(Part(f, to, 1))) : from;
            if (head_ - tail < 1e-3f) return;
            const int pieces = 26;
            Vector3 was = Where(k, tail, round);
            for (int i = 1; i <= pieces; i++)
            {
                float t = i / (float)pieces;
                Vector3 p = Where(k, Mathf.Lerp(tail, head_, t), round);
                Strip(was, p, 1.4f, Color.Lerp(Mind, White, 0.30f), much * (0.25f + 0.65f * (t - 1f / pieces)), much * (0.25f + 0.65f * t));
                was = p;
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
            if (shows > 0.01f)
            {
                Vector3 way = ahead.sqrMagnitude > 1e-8f && (f < 0.24f || f > 0.70f) ? ahead.normalized : (ours - other).normalized;
                Splinter(other, way, -0.8f * clock + k, 0.92f, Theirs, much * shows * theirs, 0);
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

        /// <summary>The facets one that makes lays from the hand toward what is put out.</summary>
        void Laid(int k, float f, int round)
        {
            int which = k / Kinds, h = 1 - which;
            Vector3 from = palm[h] + Vector3.up * 0.09f + toEye * 0.06f, to = Post(k, round, h), along = (to - from).normalized, across = Vector3.Cross(along, toEye).normalized;
            const int tiles = 7;
            for (int j = 0; j < tiles; j++)
            {
                float part = (j + 1f) / (tiles + 0.4f), laid = 0.18f + 0.44f * part;
                float come = Ease(Part(f, laid, laid + 0.05f)), gone = Ease(Part(f, 0.96f + 0.03f * j, 1.04f + 0.03f * j));
                if (come <= 0 || gone >= 1) continue;
                Vector3 p = Arc(from, to, up * 0.06f, part) - up * 0.012f;
                float wide = Metres(p, 0.24f * least, 0.026f) * come * (1 - gone), tilt = (PersonLaw.Chance(j + 11 * k, 91) - 0.5f) * 0.2f;
                Vector3 x = (across * Mathf.Cos(tilt) + along * Mathf.Sin(tilt)) * wide, y = (along * Mathf.Cos(tilt) - across * Mathf.Sin(tilt)) * wide * 0.8f, n = toEye * wide * 0.35f;
                float fresh = 1 - Ease(Part(f, laid + 0.02f, laid + 0.14f)), light = much * (1 - gone) * (0.55f + 0.9f * fresh);
                // a low roof of two facets, lit along the side that leads on
                Facet(p - x, p - y * 0.6f + n, p + y, Mind, light, new Vector3(fresh, 0, 0), 0.2f + 0.6f * PersonLaw.Chance(j + 7 * k, 92));
                Facet(p + x, p + y, p - y * 0.6f + n, Mind, light, new Vector3(0, 0, 0), 0.2f + 0.6f * PersonLaw.Chance(j + 7 * k, 93));
            }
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
        void Facet(Vector3 a, Vector3 b, Vector3 c, Color tier, float light, Vector3 turns, float chance)
        {
            if (facets >= Facets) return;
            int v = facets++ * 3;
            place[v] = a;
            place[v + 1] = b;
            place[v + 2] = c;
            for (int i = 0; i < 3; i++)
            {
                first[v + i] = new Vector4(i == 0 ? 1 : 0, i == 1 ? 1 : 0, i == 2 ? 1 : 0, 0);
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

        /// <summary>Whether the splinter a sentence is about has just come to what the sentence tells.</summary>
        bool Acts(int w)
        {
            for (int k = 0; k < many; k++)
            {
                if (!At(k, out float f, out _)) continue;
                int kind = k % Kinds;
                if (w == 0 && kind == Find && f > 0.34f && f < 0.44f) return true;
                if (w == 1 && kind == Bargain && f > 0.22f && f < 0.32f) return true;
                if (w == 2 && kind == Bargain && f > 0.74f && f < 0.80f) return true;
                if (w == 3 && clock > 4 && (f < 0.04f || f > 0.93f)) return true;
            }

            return false;
        }

        /// <summary>Which of two that bargain is at it, or waits at the hand.</summary>
        int Dealer(float middle)
        {
            int best = 0;
            float least = 9;
            for (int k = Bargain; k < many; k += Kinds)
            {
                if (!At(k, out float f, out _)) continue;
                float off = Mathf.Abs(f - middle);
                if (off >= least) continue;
                least = off;
                best = k / Kinds;
            }

            return best;
        }

        int dealer;
        Vector3 wordAt;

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

            // one sentence at a time, each when a splinter comes to what it tells
            if (pinned >= 0)
            {
                if (word != pinned || wordFor < 0)
                {
                    word = pinned % count;
                    wordFor = 0;
                    dealer = Dealer(word == 2 ? 0.84f : 0.43f);
                }
            }
            else if (words)
            {
                if (wordFor < 0)
                {
                    waited += dt;
                    if (Acts(word) || waited > Waits)
                    {
                        wordFor = 0;
                        dealer = Dealer(word == 2 ? 0.82f : 0.30f);
                    }
                }
                else if (carded != 1)
                {
                    wordFor += dt;
                    if (wordFor > Stands)
                    {
                        wordFor = -1;
                        waited = 0;
                        word = (word + 1) % count;
                    }
                }
            }

            bool speaks = words && wordFor >= 0 && door != Lens.Attention;
            Vector3 at = default;
            string said = data.words[word].says;
            if (speaks)
            {
                if (word == 0)
                {
                    // over the way the finder comes back
                    Vector2 p = PersonRoot.Seen(Return(Home(0), 0.5f));
                    float wide = 300 * larger;
                    at = PersonRoot.Spot(Mathf.Clamp(p.x, wide / 2 + 20, PersonRoot.Width - wide / 2 - 20), Mathf.Max(p.y - 46, tall ? 330 : 200));
                }
                else if (word == 1) at = Inside(meet[dealer] + up * 0.24f, 210 * larger);
                else if (word == 2)
                {
                    // under the hand it waits at, out to the side, where the body is not behind it
                    Vector2 p = PersonRoot.Seen(palm[pays]);
                    float wide = 370 * larger;
                    at = PersonRoot.Spot(Mathf.Clamp(p.x + outward[pays] * 130, wide / 2 + 20, PersonRoot.Width - wide / 2 - 20), Mathf.Min(p.y + (tall ? 250 : 135), high - 170));
                }
                else at = Inside(head + new Vector3(-0.30f, 0.96f, 0), 160 * larger);

                wordAt = at;
            }

            Put(say, speaks, said, at, Vector2.zero);

            // under the roads' head: what has been counted of people with such a tool
            PersonWords pw = PersonWords.Now;
            Vector3 may = default;
            float half = 0;
            bool lives = words && door == Lens.Future && PersonRoot.Door(Lens.Future) > 0.6f && pw != null && pw.May(out may, out half);
            string lifeSays = data.life.says;
            Put(life, lives, lifeSays, lives ? PersonRoot.Stage.InverseTransformPoint(may) : default, new Vector2(0, -(half + 30 * larger)));
            if (lives && life.Align != pw.MayAlign)
            {
                life.Align = pw.MayAlign;
                labels.SetText(life, " ");
                labels.SetText(life, lifeSays);
            }

            bool famous = words && door == Lens.Attention && posting && PersonRoot.Door(Lens.Attention) > 0.9f;
            Vector3 sky = famous ? PersonRoot.Spot(PersonRoot.Width * (tall ? 0.5f : 0.27f), tall ? 430 : 215) : default;
            Put(seen, famous, data.seen.says, sky, Vector2.zero);

            // where it comes from, under what was pressed
            Said of = carded == 1 ? data.words[word] : carded == 2 ? data.life : data.seen;
            LabelSpec under = carded == 1 ? say : carded == 2 ? life : seen;
            bool opened = carded > 0 && !under.Hidden;
            if (opened)
            {
                Vector2 p = PersonRoot.Seen(PersonRoot.Stage.InverseTransformPoint(under.Data)) - new Vector2(0, under.PixelOffset.y);
                int lines = 1;
                foreach (char c in of.card) if (c == '\n') lines++;
                float deep = lines * 17 * larger, gap = deep / 2 + 30 * larger;
                // the card of the bargain goes over its sentence, for the two are under it
                // the card of the bargain goes over its sentence, or beside it there, for the two are under it
                bool below = !(carded == 1 && word == 1) && p.y + gap + deep / 2 < high - (tall ? 260 : 180);
                float step = below ? -gap : gap;
                aside[0] = under.PixelOffset + new Vector2(230 * larger, step);
                aside[1] = under.PixelOffset + new Vector2(360 * larger, 0);
                aside[2] = under.PixelOffset + new Vector2(0, -step);
                aside[3] = under.PixelOffset + new Vector2(-260 * larger, step);
                Put(card, true, of.card, PersonRoot.Stage.InverseTransformPoint(under.Data), under.PixelOffset + new Vector2(0, step));
            }
            else Put(card, false, null, default, Vector2.zero);

            if (dirty) labels.MarkDirty();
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
