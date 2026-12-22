using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// What may come, as roads (<see cref="PersonRoads"/>, PnRoad.shader): they leave from a plate between the hands, which hold it with struts of
    /// light, and fork into the years ahead. Their ways are the lives of <see cref="PersonLives"/>, run again by a worker whenever a handle is
    /// pulled or something else is put out; the old roads glide into the new ones within a second. Of two who stand beside each other each has
    /// their own, once one asks what may come. One road at a time is walked by a small figure of the same person, as often as it is likely.
    /// </summary>
    public sealed class PersonFieldLayer : GraphLayer
    {
        public override int Order => 86;

        public override IEnumerable<string> RequiredTexts => new[] { LifeRates.Path };

        public static PersonFieldLayer Now { get; private set; }

        /// <summary>The lives of one of those who stand here: the ones that are drawn, the ones a worker is running, their roads and what draws them.</summary>
        sealed class Field
        {
            public PersonLives Lives, Next;
            public PersonSelf Of, Asks;
            public Texture2D Now, Was;
            public Material Solid, Glow;
            public Mesh Plates;
            public GameObject Go;
            public readonly PersonRoads Roads = new PersonRoads();
            public Task Run;
            public int Asked = -1, Version;
            public float Blend = 1, Night;

            // the walk: how many have been walked, seconds of the one now, the life, how far it leads, what it comes to, where the walker is
            public int Walks = 1, Life = -1, Comes = -1;
            public float Clock, Far, Trail;
            public Vector3 Origin;
        }

        readonly Field[] fields = { new Field(), new Field() };

        /// <summary>The lives of somebody who stands here, as they are drawn: what a line counts; null until the first have come.</summary>
        public PersonLives Of(PersonSelf s) => s == null ? null : fields[0].Of == s ? fields[0].Lives : fields[1].Of == s ? fields[1].Lives : null;

        /// <summary>Counts up whenever new lives are drawn.</summary>
        public int Version => fields[0].Version + fields[1].Version;

        /// <summary>One of the three things that would change most for this person.</summary>
        public bool Moves(int output) => moves[0] == output || moves[1] == output || moves[2] == output;

        LifeRates rates;
        PersonLives scales;
        Mesh solid, light;
        readonly Vector4[] pulls = new Vector4[3];
        Task weighing;
        int weighed = -1, stillFor = -1;
        float still;
        PersonAsk last;
        readonly int[] moves = { -1, -1, -1 };
        float lit;
        int litOf = -1;
        string[] ids;

        /// <summary>Seconds a walk of all twenty years takes, the rest at its end, and the pause before the next.</summary>
        const float Walk = 4.2f, Stays = 1.0f, Gap = 0.5f;

        /// <summary>The words at the roads' tenth year: more, about as much, less.</summary>
        LabelSpec[] words;

        readonly List<LabelSpec> specs = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        LabelSystem labels;
        float larger = 1;
        static readonly Color Bright = new Color(0.95f, 0.96f, 1f), Faint = new Color(0.70f, 0.74f, 0.84f, 0.85f);

        static readonly int OriginId = Shader.PropertyToID("_Origin"), ShownId = Shader.PropertyToID("_Shown"), TouchId = Shader.PropertyToID("_Touch"),
            WalkerId = Shader.PropertyToID("_Walker"), StepId = Shader.PropertyToID("_Step"), TrailId = Shader.PropertyToID("_Trail"), RightId = Shader.PropertyToID("_HandR"),
            LeftId = Shader.PropertyToID("_HandL"), MindId = Shader.PropertyToID("_Mind"), BeamId = Shader.PropertyToID("_Beam"), PathId = Shader.PropertyToID("_PnPath"),
            BarsId = Shader.PropertyToID("_PnBars"), StartId = Shader.PropertyToID("_Step2"), RoadId = Shader.PropertyToID("_PnRoad"), WasId = Shader.PropertyToID("_PnRoadWas");

        public override void Prepare(GraphContext ctx)
        {
            string text = ctx.Text(LifeRates.Path);
            if (text != null) rates = LifeRates.Load(text);
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            words = null;
            specs.Clear();
            sizes.Clear();
            larger = 1;
            if (PersonRoot.Stage == null || rates == null) return;
            scales = new PersonLives(rates);
            solid = PersonRoads.Solid(PersonRoot.Phone);
            light = PersonRoads.Light();
            PersonNet net = PersonState.Net;
            ids = new string[net.Outputs.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = net.Outputs[i].id;
            Shader shader = Shader.Find("Why/PnRoad");
            for (int i = 0; i < 2; i++)
            {
                Field f = fields[i];
                f.Lives = new PersonLives(rates);
                f.Next = new PersonLives(rates);
                f.Now = Table("PersonRoads");
                f.Was = Table("PersonRoadsBefore");
                f.Solid = new Material(shader) { name = "PersonRoads" };
                f.Glow = new Material(shader) { name = "PersonRoadsLight", renderQueue = (int)RenderQueue.Transparent + 10 };
                f.Glow.SetFloat("_SrcBlend", (float)BlendMode.One);
                f.Glow.SetFloat("_DstBlend", (float)BlendMode.One);
                f.Glow.SetFloat("_ZWrite", 0);
                foreach (Material m in new[] { f.Solid, f.Glow })
                {
                    m.SetTexture(RoadId, f.Now);
                    m.SetTexture(WasId, f.Was);
                    m.SetFloatArray(PathId, f.Roads.Path);
                    m.SetVectorArray(BarsId, f.Roads.Bars);
                }

                f.Plates = i == 0 ? solid : Instantiate(solid);
                f.Go = new GameObject(i == 0 ? "Roads" : "Roads beside");
                f.Go.transform.SetParent(PersonRoot.Stage, false);
                Drawn(f.Go, "Plates", f.Plates, f.Solid);
                Drawn(f.Go, "Light", light, f.Glow);
                f.Go.SetActive(false);
            }

            labels = ctx.Labels;
            words = new LabelSpec[3];
            for (int i = 0; i < 3; i++)
            {
                // they are what the roads say: before a year or a place, they keep their room
                words[i] = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, Candidates = false, SizePx = 14, Priority = 8, Align = TextAlignmentOptions.Left, Color = Faint };
                specs.Add(words[i]);
                sizes.Add(14);
            }

            labels.Replace(this, specs);
            hidden = false;
            // for pictures and for measuring what they cost: roads=0 leaves them out
            FrontierShots.Setting("roads", v => hidden = v == "0");
            Now = this;
        }

        bool hidden;

        static void Drawn(GameObject under, string name, Mesh mesh, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(under.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            PersonRoot.Alone(r);
        }

        /// <summary>Whether this is one of the words that stand on the roads: what lies behind them gives less light.</summary>
        internal static bool Says(LabelSpec s) => Now != null && Now.specs.Contains(s);

        /// <summary>The camera side end of the cut bar at 5, 10 or 20 years (0 to 2), where its year is written; of the one (0) or of the one beside them (1).</summary>
        public Vector3 YearEnd(int which, int i)
        {
            Field f = fields[which];
            Vector4 bar = f.Roads.Bars[i];
            float ahead = PersonLaw.Ahead(i == 0 ? 5 : i == 1 ? 10 : 20) - PersonLaw.Ahead(0);
            return f.Origin + new Vector3(bar.w > 0 ? bar.y : 0.4f, -0.026f, ahead);
        }

        readonly PersonNet.Centre[] draws = new PersonNet.Centre[3];
        readonly float[] draw = new float[3];
        readonly ChainNet.Node[] places = new ChainNet.Node[3];
        int found = -1;

        /// <summary>One of the three places that draw the field most, or null; the crown of the Tree it is.</summary>
        public PersonNet.Centre Draws(int i) => draws[i];

        public ChainNet.Node Place(int i) => places[i];

        /// <summary>
        /// Which places that grow are within reach of what they put out, and how many of their lives go there: more where it grows faster and where
        /// more of what they do leads. Their own work leads to its crown and to those beside it that are made of much the same; what is saved
        /// follows them only a little, and what is never paid not at all. One place is kept of each crown.
        /// </summary>
        void Find(PersonSelf s)
        {
            if (found == PersonState.Version) return;
            found = PersonState.Version;
            PersonNet net = PersonState.Net;
            Array.Clear(draws, 0, 3);
            Array.Clear(draw, 0, 3);
            Array.Clear(places, 0, 3);
            if (!s.Work.Person) return;
            ChainNet.Node work = ChainState.Net?.Of(s.Work.at);
            int first = net.Out(s.Work.First)?.Index ?? -1;
            // a field, a seat in a parliament or a place in a team cannot be taken elsewhere
            bool free = s.Work.Stands != null && s.Work.Stands != "farming";
            foreach (PersonNet.Centre c in net.Centres)
            {
                float grows = c.growth ?? c.nextShare ?? 0, much = 0;
                ChainNet.Node at = ChainState.Net?.Of(c.at);
                if (grows <= 0.02f || at == null || ChainGpu.Now == null) continue;
                bool beside = work != null && (at == work || at.step == work.step && at.chain == work.chain && Fits(c, s.Work));
                for (int i = 0; i < s.Does.Length; i++)
                {
                    if (!s.Does[i]) continue;
                    PersonNet.Output o = net.Outputs[i];
                    bool leads = Array.IndexOf(o.reaches, c.id) >= 0;
                    if (i == first) much += beside || free && leads && Fits(c, s.Work) ? 1 : 0;
                    else if (leads) much += o.id == "kin-care" ? 0 : o.id == "capital" ? 0.25f : 0.5f;
                }

                much *= c.Pull;
                if (much <= 0) continue;
                int k = 0;
                while (k < 3 && places[k] != at) k++;
                if (k < 3)
                {
                    // the same crown again: the one that draws more speaks for it
                    if (much <= draw[k]) continue;
                    for (; k < 2; k++) (draws[k], draw[k], places[k]) = (draws[k + 1], draw[k + 1], places[k + 1]);
                    (draws[2], draw[2], places[2]) = (null, 0, null);
                }

                for (k = 0; k < 3 && much <= draw[k]; k++) { }
                if (k == 3) continue;
                for (int j = 2; j > k; j--) (draws[j], draw[j], places[j]) = (draws[j - 1], draw[j - 1], places[j - 1]);
                (draws[k], draw[k], places[k]) = (c, much, at);
            }
        }

        /// <summary>A place is within reach of their own work when it is made of much the same: a nurse can care for old people, not wire a house.</summary>
        static bool Fits(PersonNet.Centre c, PersonNet.Work w)
        {
            int a = 0, b = 0;
            for (int i = 1; i < 3; i++)
            {
                if (c.tiers[i] > c.tiers[a]) a = i;
                if (w.tiers[i] > w.tiers[b]) b = i;
            }

            return a == b;
        }

        /// <summary>Which way those places lie from the chest, as the Tree stands now; beside someone nothing is said of them, and they draw nobody.</summary>
        void Lean(Vector3 front, float much)
        {
            float all = 0;
            for (int i = 0; i < 3; i++) all += draw[i];
            for (int i = 0; i < 3; i++)
            {
                pulls[i] = Vector4.zero;
                if (draws[i] == null) continue;
                Vector3 d = PersonRoot.OnStage(ChainGpu.Now.At[places[i].Index]) - front;
                if (d.z < 1) continue;
                pulls[i] = new Vector4(Mathf.Clamp(d.x / d.z, -0.6f, 0.6f), Mathf.Clamp(d.y / d.z, -0.1f, 0.5f), 0, much * Mathf.Min(0.24f, 0.40f * draw[i] / Mathf.Max(1, all)));
            }
        }

        static Texture2D Table(string name) =>
            new Texture2D(PersonRoads.Slots, PersonRoads.Rows, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        /// <summary>What their lives start from.</summary>
        public static PersonAsk Ask(PersonNet net, PersonSelf s)
        {
            double land = 1;
            if (s.Work.zone != null && net.Lands.TryGetValue(s.Work.zone, out double here) && net.Lands.TryGetValue("USA", out double usa)) land = here / usa;
            // what pay does where a kind of work grows or shrinks: a quarter of what its jobs do
            double grows = 0.25 * (s.Work.growth ?? 0) / 10;
            bool owns = s.Owns || s.Work.id == "giant-founder";
            return new PersonAsk
            {
                Age = s.Age, Keeps = s.Keeps, Flows = s.Flows, Saved = s.Saved, Followers = s.Followers, Scale = land, Drift = owns ? 0 : grows, Wears = PersonLaw.Wears(s.Work, s.Rarer),
                Swing = owns ? 0.166 : 0, Does = (bool[])s.Does.Clone(), First = net.Out(s.Work.First)?.Index ?? 0, Knows = s.Work.Stands == "knowing", GoldFrom = net.GoldFrom
            };
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null) return;
            PersonSelf s = PersonState.Self;
            PersonCast cast = PersonCast.Now;
            bool on = PersonRoot.Stage.gameObject.activeSelf && cast != null && cast.Two[0].Self != null && (s != null || PersonRoot.Leaving);
            float dt = GraphTime.Delta;
            if (on)
            {
                if (PersonState.Touched >= 0) litOf = PersonState.Touched;
                lit = Mathf.MoveTowards(lit, PersonState.Touched >= 0 && GraphTime.Now - PersonState.TouchedAt < 4.5f ? 1 : 0, dt / 0.5f);
                if (s != null) Find(s);
            }

            for (int i = 0; i < 2; i++)
            {
                Field f = fields[i];
                bool here = on && (i == 0 || cast.Two[1].Self != null && PersonRoot.Door(Lens.Future) > 0);
                if (!here)
                {
                    if (f.Go.activeSelf) f.Go.SetActive(false);
                    f.Asked = -1;
                    continue;
                }

                Run(f, i == 0 ? s : PersonState.Beside);
                // until the first lives have come there is no road, and no start of one
                if (f.Go.activeSelf != (f.Version > 0 && !hidden)) f.Go.SetActive(f.Version > 0 && !hidden);
                if (f.Version > 0) Show(f, cast, i, dt);
            }

            Words(on && Calm, dt);
            if (on) Weigh(s, dt);
        }

        /// <summary>One person alone, and nothing being chosen: the roads have their words.</summary>
        static bool Calm => !PersonState.Choosing && PersonState.Beside == null;

        /// <summary>The lives a worker has run are drawn; when something about them has changed since, it runs them again.</summary>
        void Run(Field f, PersonSelf s)
        {
            if (f.Run != null && f.Run.IsCompleted)
            {
                if (f.Run.IsFaulted) Debug.LogException(f.Run.Exception);
                else Take(f);
                f.Run = null;
            }

            if (s != null && f.Run == null && f.Asked != PersonState.Version)
            {
                f.Asked = PersonState.Version;
                f.Asks = s;
                PersonAsk ask = Ask(PersonState.Net, s);
                if (f == fields[0]) last = ask;
                PersonLives into = f.Next;
                f.Run = Task.Run(() => into.Run(ask, ids));
            }
        }

        /// <summary>One of the two sets of roads, where its person stands now, and the walk on it.</summary>
        void Show(Field f, PersonCast cast, int which, float dt)
        {
            PersonCast.One o = cast.Two[which];
            f.Blend = Mathf.MoveTowards(f.Blend, 1, dt / 1.0f);
            f.Night = Mathf.MoveTowards(f.Night, o.Self.Asleep ? 1 : 0, dt / 1.6f);
            Vector3 right = o.Up.At(PersonJoint.RightPalm), left = o.Up.At(PersonJoint.LeftPalm), head = o.Body.At(PersonJoint.Head);
            if (which == 0 && cast.Mine.On > 0)
            {
                // seen from close by it sets out from one's own hands
                right = Vector3.Lerp(right, cast.Mine.Palm(1), cast.Mine.On);
                left = Vector3.Lerp(left, cast.Mine.Palm(0), cast.Mine.On);
            }

            f.Origin = new Vector3(o.Up.Place.x, 0, o.Up.Place.z) + PersonRoads.Start;
            // of two each has them only where one asks what may come: anywhere else it would be a crowd
            float two = Mathf.SmoothStep(0, 1, PersonRoot.Two), ahead = PersonRoot.Door(Lens.Future), soft = PersonState.Choosing ? 0.1f : 1, there = which == 0 ? 1 : o.There;
            float much = Mathf.Lerp(PersonRoot.At(0.55f, 0.22f, 0.24f, 0.06f, 1.0f), ahead, two) * there * soft, open = PersonRoot.Came(3.1f, 5.2f) * 1.08f;
            float lean = 0;
            if (which == 0)
            {
                Lean(o.Up.At(PersonJoint.Front), 1 - two);
                for (int k = 0; k < 3; k++) lean += pulls[k].x * pulls[k].w;
            }

            float touched = litOf >= 0 && litOf < PersonLives.Outputs ? f.Lives.Share[litOf] * Mathf.SmoothStep(0, 1, lit) : 0;
            // the walk goes on while the roads are to be seen
            bool walks = much > 0.3f && open >= 1.05f && f.Blend >= 1 && f.Night < 0.5f;
            Vector3 at = default, beam = default;
            float broad = 0, yaw = 0, gone = 0, stride = 0, size = 0;
            if (!walks)
            {
                f.Life = -1;
                f.Trail = Mathf.MoveTowards(f.Trail, 0, dt / 0.4f);
                for (int k = 0; k < PersonRoads.Intervals; k++) f.Roads.Path[k] = -1;
                f.Comes = -1;
                f.Clock = 0;
            }
            else
            {
                if (f.Life < 0)
                {
                    // one of the 800, each as likely: every next one the golden part of the way further along
                    f.Life = (int)(f.Walks * 0.6180339887498949 % 1.0 * PersonLives.Lives);
                    f.Far = f.Roads.Follow(f.Life);
                    f.Comes = f.Far > 0 ? f.Roads.Class(f.Life) : -1;
                    f.Clock = 0;
                }

                f.Clock += dt;
                float whole = Walk * f.Far / PersonRoads.Far, t = f.Clock;
                if (f.Far <= 0 || t > whole + Stays + Gap)
                {
                    f.Walks++;
                    f.Life = -1;
                }
                else
                {
                    // it comes to rest on the last plate, not past it
                    gone = Mathf.Max(0, f.Far - 0.05f) * Mathf.Clamp01(t / Mathf.Max(0.01f, whole));
                    at = f.Roads.On(gone, lean, out broad);
                    Vector3 next = f.Roads.On(Mathf.Min(f.Far, gone + 0.05f), lean, out _), back = f.Roads.On(Mathf.Max(0, gone - 0.05f), lean, out _), way = next - back;
                    yaw = Mathf.Atan2(way.x, Mathf.Max(1e-4f, way.z));
                    stride = gone / 0.15f * Mathf.PI * 2;
                    float fade = Mathf.Clamp01(t / 0.25f) * (1 - Mathf.Clamp01((t - whole - Stays) / 0.35f));
                    f.Trail = fade;
                    size = 0.20f * Mathf.SmoothStep(0, 1, fade);
                    beam = f.Roads.On(Mathf.Min(f.Far, gone + 0.13f), lean, out _);
                    at += f.Origin;
                    beam += f.Origin;
                }
            }

            foreach (Material m in Mats(f))
            {
                m.SetVector(OriginId, new Vector4(f.Origin.x, f.Origin.y, f.Origin.z, f.Blend));
                m.SetVector(ShownId, new Vector4(much, open, f.Night, 0));
                m.SetVector(TouchId, new Vector4(touched, 0, 0, 0));
                m.SetVector(WalkerId, new Vector4(at.x, at.y, at.z, yaw));
                m.SetVector(StepId, new Vector4(stride, size, gone, lean));
                m.SetVector(TrailId, new Vector4(f.Trail, f.Trail * (size > 0 ? 1 : 0), 0, 0));
                m.SetVector(StartId, new Vector4(f.Lives.Count[2] > 0 ? f.Lives.Gilt[2] / (float)f.Lives.Count[2] : 0, 0, 0, 0));
                m.SetVector(RightId, right);
                m.SetVector(LeftId, left);
                m.SetVector(MindId, head);
                m.SetVector(BeamId, new Vector4(beam.x, beam.y, beam.z, Mathf.Clamp(0.5f * broad, 0.035f, 0.16f)));
                m.SetFloatArray(PathId, f.Roads.Path);
                m.SetVectorArray(BarsId, f.Roads.Bars);
            }
        }

        readonly Material[] mats = new Material[2];

        Material[] Mats(Field f)
        {
            mats[0] = f.Solid;
            mats[1] = f.Glow;
            return mats;
        }

        /// <summary>The words on the roads at their tenth year, the one that is walked bright.</summary>
        void Words(bool on, float dt)
        {
            if (words == null) return;
            if (larger != PersonRoot.Larger)
            {
                larger = PersonRoot.Larger;
                PersonRoot.Size(labels, specs, sizes);
            }

            Field f = fields[0];
            on &= f.Version > 0 && f.Of == PersonState.Self && FrontierState.Lens == Lens.Future && PersonRoot.Since > 4.6f && PersonRoot.Door(Lens.Future) > 0.6f;
            if (saidFor != f.Version && f.Version > 0)
            {
                saidFor = f.Version;
                PersonLives l = f.Lives;
                said[0] = l.More > 0 ? $"\u2248{l.More} of 100: twice as much and more" : null;
                said[1] = l.Same > 0 ? $"\u2248{l.Same} of 100: about as much" : null;
                said[2] = l.Less > 0 ? $"\u2248{l.Less} of 100: less" : null;
                if (l.Gone > 0) said[2] = (said[2] == null ? "" : said[2] + "\n") + $"\u2248{l.Gone} of 100: no longer alive";
            }

            bool dirty = false;
            float lean = 0;
            for (int k = 0; k < 3; k++) lean += pulls[k].x * pulls[k].w;
            for (int i = 0; i < 3; i++)
            {
                LabelSpec s = words[i];
                Vector3 at = default;
                bool here = on && said[i] != null && f.Roads.Place(i, lean, out at);
                if (s.Hidden == here)
                {
                    s.Hidden = !here;
                    dirty = true;
                }

                if (!here) continue;
                if (s.Text != said[i]) labels.SetText(s, said[i]);
                bool walked = f.Trail > 0.5f && (f.Comes == i || f.Comes == 3 && i == 2);
                s.Color = walked ? Bright : Faint;
                Vector3 world = PersonRoot.Stage.TransformPoint(f.Origin + at);
                // more stands over its road, about as much beyond the end of the broad one, less under its own
                Vector2 off = i == 0 ? new Vector2(10, 26) : i == 1 ? new Vector2(72, 26) : new Vector2(12, -26);
                if ((s.Data - world).sqrMagnitude > 1e-12f || s.PixelOffset != off)
                {
                    s.Data = world;
                    s.PixelOffset = off;
                    dirty = true;
                }
            }

            if (dirty) labels.MarkDirty();
        }

        readonly string[] said = new string[3];
        int saidFor = -1;

        /// <summary>When nothing has been touched for a moment a worker looks which of the things they do not put out would change most for them.</summary>
        void Weigh(PersonSelf s, float dt)
        {
            if (weighing != null && weighing.IsCompleted)
            {
                if (weighing.IsFaulted) Debug.LogException(weighing.Exception);
                else Array.Copy(scales.Moves, moves, 3);
                weighing = null;
            }

            if (stillFor != PersonState.Version) (stillFor, still) = (PersonState.Version, 0);
            still += dt;
            if (s == null || weighing != null || fields[0].Run != null || weighed == PersonState.Version || still < 0.6f) return;
            weighed = PersonState.Version;
            PersonAsk ask = last;
            weighing = Task.Run(() => scales.Weigh(ask, ids));
        }

        /// <summary>The colour of what something is made of.</summary>
        public static Color Hue(PersonNet.Output o)
        {
            if (o.id == "content") return FrontierLaw.Attention;
            Color c = GraphStyle.Matter * o.tiers[0] + GraphStyle.Life * o.tiers[1] + GraphStyle.Humans * o.tiers[2];
            int most = o.tiers[0] >= o.tiers[1] && o.tiers[0] >= o.tiers[2] ? 0 : o.tiers[1] >= o.tiers[2] ? 1 : 2;
            Color main = most == 0 ? GraphStyle.Matter : most == 1 ? GraphStyle.Life : GraphStyle.Humans;
            return Color.Lerp(c, main, 0.6f);
        }

        /// <summary>New lives have come from the worker: their roads are laid, and what was drawn becomes what was.</summary>
        static void Take(Field f)
        {
            (f.Lives, f.Next) = (f.Next, f.Lives);
            f.Of = f.Asks;
            bool first = f.Version == 0;
            if (!first) Graphics.CopyTexture(f.Now, f.Was);
            f.Roads.Lay(f.Lives);
            f.Roads.Trim(f.Plates);
            f.Now.SetPixelData(f.Roads.Table, 0);
            f.Now.Apply(false, false);
            if (first) Graphics.CopyTexture(f.Now, f.Was);
            f.Blend = first ? 1 : 0;
            f.Life = -1;
            f.Version++;
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
