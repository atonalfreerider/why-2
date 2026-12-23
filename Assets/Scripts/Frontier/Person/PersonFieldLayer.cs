using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// What may come, as roads (<see cref="PersonRoads"/>, PnRoad.shader): they begin in the open palms, with small plates that grow into the first
    /// plate, and part at places to choose. Their ways are the lives of <see cref="PersonLives"/>, run again by a worker whenever a handle is
    /// pulled or something else is put out; the old roads glide into the new ones within a second. Of two who stand beside each other each has
    /// their own, once one asks what may come. A small figure of the same person walks one road after the other, as often as it is likely: it
    /// stops where the road parts, looks, and goes one way. Now and then a shard leaves the brow and lies down as a plate ahead of it.
    /// </summary>
    public sealed class PersonFieldLayer : GraphLayer
    {
        public override int Order => 86;

        public override IEnumerable<string> RequiredTexts => new[] { LifeRates.Path };

        /// <summary>The cut bodies: the one that walks the roads is among them.</summary>
        const string Bodies = "Data/frontier/person-bodies";

        public override IEnumerable<string> RequiredBytes => new[] { Bodies };

        byte[] bodies;

        public static PersonFieldLayer Now { get; private set; }

        /// <summary>The lives of one of those who stand here: the ones that are drawn, the ones a worker is running, their roads and what draws them.</summary>
        sealed class Field
        {
            public PersonLives Lives, Next;
            public PersonSelf Of, Asks;
            public Texture2D Now, Was;
            public Material Solid, Glow;
            public GameObject Go;
            public readonly PersonRoads Roads = new PersonRoads();
            public Task Run;
            public int Asked = -1, Version;
            public float Blend = 1, Night;

            // how far the roads have unfolded from the hands, 0 a hint and no more, 1 as one asks what may come; where the mind looks on them;
            // which road at the side the pointer is on, and how much it is woken by it
            public float Unfold, Point;
            public int Pointed = PersonRoads.Up;
            public Vector3 Left, Right;

            // the walk: how many have been walked, seconds of the one now, the life, how far it leads, what it comes to, where the walker is
            public int Walks = 1, Life = -1, Comes = -1, Road = -1;
            public float Clock, Far, Trail, Going, Head, Yaw;
            public Vector3 Origin;

            // the shard that flies from the brow: to which plate, how far it has come, how bright the plate where it landed, seconds since it left
            public int Target = -1;
            public float Fly, Landed, Since;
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

        /// <summary>Seconds a walk of all twenty years takes, without the stops to choose; each stop; the rest at its end; the pause before the next.</summary>
        const float Walk = 4.2f, Pause = 0.55f, Stays = 1.1f, Gap = 0.5f;

        /// <summary>Seconds from one shard to the next, its flight, and the walker's height.</summary>
        const float Shards = 1.5f, Flight = 0.75f, Figure = 0.32f;

        /// <summary>Metres the walker goes in one stride of both legs.</summary>
        const float Stride = 0.25f;

        /// <summary>The words at the far ends of the roads: more, about as much, less, and what the steep one is.</summary>
        LabelSpec[] words;

        readonly List<LabelSpec> specs = new List<LabelSpec>();
        readonly List<float> sizes = new List<float>();
        LabelSystem labels;
        float larger = 1;
        static readonly Color Bright = new Color(0.95f, 0.96f, 1f), Faint = new Color(0.70f, 0.74f, 0.84f, 0.85f);

        static readonly int OriginId = Shader.PropertyToID("_Origin"), ShownId = Shader.PropertyToID("_Shown"), TouchId = Shader.PropertyToID("_Touch"),
            WalkerId = Shader.PropertyToID("_Walker"), StepId = Shader.PropertyToID("_Step"), TrailId = Shader.PropertyToID("_Trail"), RightId = Shader.PropertyToID("_HandR"),
            LeftId = Shader.PropertyToID("_HandL"), BrowId = Shader.PropertyToID("_Brow"), FlyId = Shader.PropertyToID("_Fly"), HoldId = Shader.PropertyToID("_Hold"),
            OnId = Shader.PropertyToID("_PnOn"), BarsId = Shader.PropertyToID("_PnBars"), GoId = Shader.PropertyToID("_Step2"), RoadId = Shader.PropertyToID("_PnRoad"),
            UnfoldId = Shader.PropertyToID("_Unfold"), PointId = Shader.PropertyToID("_Point"), FallId = Shader.PropertyToID("_Fall"),
            WasId = Shader.PropertyToID("_PnRoadWas"), OverId = Shader.PropertyToID("_PnRoadOver");

        /// <summary>For pictures: every walk takes this road (PersonRoads.Up, Steep, Sinks, Main), or -1: the one the life takes.</summary>
        int forced = -1;

        /// <summary>For pictures: the pointer is on this road at the side, or -1.</summary>
        int points = -1;

        public override void Prepare(GraphContext ctx)
        {
            string text = ctx.Text(LifeRates.Path);
            if (text != null) rates = LifeRates.Load(text);
            bodies = ctx.Bytes(Bodies);
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            words = null;
            specs.Clear();
            sizes.Clear();
            larger = 1;
            Shader.SetGlobalFloat(OverId, 0);
            if (PersonRoot.Stage == null || rates == null) return;
            scales = new PersonLives(rates);
            solid = PersonRoads.Solid(PersonRoot.Phone, bodies);
            bodies = null;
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
                    m.SetVectorArray(OnId, f.Roads.Walked);
                    m.SetVectorArray(BarsId, f.Roads.Bars);
                }

                f.Go = new GameObject(i == 0 ? "Roads" : "Roads beside");
                f.Go.transform.SetParent(PersonRoot.Stage, false);
                Drawn(f.Go, "Plates", solid, f.Solid);
                Drawn(f.Go, "Light", light, f.Glow);
                f.Go.SetActive(false);
            }

            labels = ctx.Labels;
            words = new LabelSpec[4];
            for (int i = 0; i < 4; i++)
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
            forced = -1;
            FrontierShots.Setting("takes", v => forced = v == "up" ? PersonRoads.Up : v == "steep" ? PersonRoads.Steep : v == "down" ? PersonRoads.Sinks : v == "on" ? PersonRoads.Main : -1);
            points = -1;
            FrontierShots.Setting("points", v => points = v == "up" ? PersonRoads.Up : v == "steep" ? PersonRoads.Steep : -1);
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
        /// <summary>For words that must not lie on a road: a place on one of the roads of what may come, so far ahead, and half its breadth; false where that road is not there.</summary>
        internal bool Road(int w, float ahead, out Vector3 at, out float half)
        {
            Field f = fields[0];
            at = default;
            half = 0;
            if (f.Version == 0 || hidden || f.Roads.Table[w * PersonRoads.Per] == Vector4.zero) return false;
            f.Roads.At(w, ahead, out at, out half);
            at += f.Origin;
            return true;
        }

        public Vector3 YearEnd(int which, int i)
        {
            Field f = fields[which];
            Vector4 bar = f.Roads.Bars[i];
            bool there = bar.y > bar.x;
            float ahead = there ? bar.z : PersonLaw.Ahead(i == 0 ? 5 : i == 1 ? 10 : 20) - PersonLaw.Ahead(0);
            return f.Origin + new Vector3(there ? bar.y : 0.4f, there ? bar.w : -0.03f, ahead);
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
            new Texture2D(PersonRoads.Columns, PersonRoads.Rows, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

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
                    f.Unfold = 0;
                    if (cast != null) Looks(cast.Two[i], null, 0);
                    continue;
                }

                Run(f, i == 0 ? s : PersonState.Beside);
                // until the first lives have come there is no road, and no start of one
                // whoever's slice of a firm is being shown has no road in the picture until one asks what may come
                bool away = i == 0 && s != null && s.Work.Parts > 0 && PersonRoot.Door(Lens.Future) < 0.02f;
                if (f.Go.activeSelf != (f.Version > 0 && !hidden && !away)) f.Go.SetActive(f.Version > 0 && !hidden && !away);
                if (f.Version > 0) Show(f, cast, i, dt);
            }

            Words(on && Calm, dt);
            // over the roads the river gives only a third of its light (PnRiver.shader): nothing competes with them
            Shader.SetGlobalFloat(OverId, on && fields[0].Version > 0 && !hidden ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 0.8f, PersonRoot.Door(Lens.Future))) : 0);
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
            // anywhere but where one asks what may come they are a hint: three slabs in each hand, dark. They unfold from there, plate after
            // plate, when one asks: that is the passage from the one view to the other
            f.Unfold = Mathf.MoveTowards(f.Unfold, PersonRoot.Door(Lens.Future) > 0.35f ? 1 : 0, dt / 1.9f);
            // of two each has them only where one asks what may come: anywhere else it would be a crowd
            float two = Mathf.SmoothStep(0, 1, PersonRoot.Two), ahead = PersonRoot.Door(Lens.Future), soft = PersonState.Choosing ? 0.1f : 1, there = which == 0 ? 1 : o.There;
            float much = Mathf.Lerp(PersonRoot.At(0.55f, 0.22f, 0.24f, 0.06f, 1.0f), ahead, two) * there * soft, open = PersonRoot.Came(3.1f, 5.2f) * 1.16f;
            // of whoever owns the firm there are none before one asks: there is enough to look at
            if (o.Self.Work.id == "giant-founder") much *= f.Unfold;
            float lean = 0;
            if (which == 0)
            {
                Lean(o.Up.At(PersonJoint.Front), 1 - two);
                for (int k = 0; k < 3; k++) lean += pulls[k].x * pulls[k].w;
            }

            float touched = litOf >= 0 && litOf < PersonLives.Outputs ? f.Lives.Share[litOf] * Mathf.SmoothStep(0, 1, lit) : 0;
            // the walk goes on while the roads are to be seen
            bool walks = much > 0.3f && open >= 1.05f && f.Blend >= 1 && f.Night < 0.5f && f.Unfold >= 1;
            Vector3 at = default;
            float gone = 0, size = 0;
            if (!walks)
            {
                f.Life = -1;
                f.Trail = Mathf.MoveTowards(f.Trail, 0, dt / 0.4f);
                if (f.Trail <= 0) Array.Clear(f.Roads.Walked, 0, f.Roads.Walked.Length);
                f.Comes = f.Road = -1;
                f.Clock = f.Going = f.Head = f.Landed = f.Fly = 0;
                f.Target = -1;
            }
            else
            {
                if (f.Life < 0)
                {
                    // one of the 800, each as likely: every next one the golden part of the way further along
                    f.Life = (int)(f.Walks * 0.6180339887498949 % 1.0 * PersonLives.Lives);
                    f.Far = f.Roads.Follow(f.Life, forced);
                    f.Road = f.Roads.Ends;
                    f.Comes = PersonRoads.Word(f.Road);
                    f.Clock = f.Since = 0;
                    f.Head = 0;
                }

                f.Clock += dt;
                float whole = Where(f, f.Clock, out gone, out int stop, out float phase);
                if (f.Clock > whole + Stays + Gap)
                {
                    f.Walks++;
                    f.Life = -1;
                }

                Vector3 next = f.Roads.On(Mathf.Min(PersonRoads.Far, gone + 0.06f), lean, out _), back = f.Roads.On(Mathf.Max(0, gone - 0.06f), lean, out _), way = next - back;
                float turn = Mathf.Atan2(way.x, Mathf.Max(1e-4f, way.z)), look = 0;
                if (stop >= 0)
                {
                    // it looks where the other road goes, then where this one does, then the way it will go
                    float side = f.Roads.Sides[stop], chosen = f.Roads.Goes[stop];
                    look = 0.95f * (phase < 0.45f ? side : phase < 0.70f ? (chosen == 0 ? 0 : -0.4f * side) : chosen);
                }

                bool moves = stop < 0 && f.Clock > 0.35f && gone < f.Far - 0.005f;
                f.Going = Mathf.MoveTowards(f.Going, moves ? 1 : 0, dt / 0.18f);
                f.Head = Mathf.MoveTowards(f.Head, look, dt * 6.5f);
                f.Yaw = f.Clock <= dt * 1.5f ? turn : Mathf.LerpAngle(f.Yaw * Mathf.Rad2Deg, turn * Mathf.Rad2Deg, 1 - Mathf.Exp(-8 * dt)) * Mathf.Deg2Rad;
                float fade = Mathf.Clamp01(f.Clock / 0.3f) * (1 - Mathf.Clamp01((f.Clock - whole - Stays) / 0.35f));
                f.Trail = fade;
                size = Figure * Mathf.SmoothStep(0, 1, fade);
                at = f.Roads.On(gone, lean, out _) + f.Origin;

                // the road comes from the mind: every second and a half a shard flies ahead and lies down as a plate
                f.Since += dt;
                f.Landed = Mathf.MoveTowards(f.Landed, 0, dt / 0.6f);
                if (f.Target >= 0 && f.Fly < 1)
                {
                    f.Fly += dt / Flight;
                    if (f.Fly >= 1) f.Landed = 1;
                }

                if (f.Since >= Shards && f.Clock < whole)
                {
                    f.Since = 0;
                    f.Target = f.Roads.PlateAt(Mathf.Min(f.Far, gone + 0.42f));
                    f.Fly = 0.001f;
                    f.Landed = 0;
                }
                else if (f.Clock < 0.1f && f.Target < 0)
                {
                    f.Target = f.Roads.PlateAt(Mathf.Min(f.Far, gone + 0.32f));
                    f.Fly = 0.001f;
                }
            }

            Vector3 brow = o.Body.Brow;
            // the mind looks along the road that is walked, and its light falls on the first slabs of it
            f.Roads.Looks(f.Road >= 0 ? f.Road : PersonRoads.Main, lean, out Vector3 to_, out Vector3 and_);
            float turns = 1 - Mathf.Exp(-5 * dt);
            (f.Left, f.Right) = f.Left == f.Right ? (to_ + f.Origin, and_ + f.Origin) : (Vector3.Lerp(f.Left, to_ + f.Origin, turns), Vector3.Lerp(f.Right, and_ + f.Origin, turns));
            float falls = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 1, f.Unfold)) * ahead * (1 - f.Night) * there * (soft < 1 ? 0 : 1);
            Looks(o, f, falls);

            // a road up is quiet until the walker goes there or the pointer is on it
            int on_ = points >= 0 ? points : ahead > 0.6f && which == 0 ? Under(f, lean) : -1;
            if (on_ >= 0) f.Pointed = on_;
            f.Point = Mathf.MoveTowards(f.Point, on_ >= 0 ? 1 : 0, dt / 0.25f);

            // only where one asks what may come are they the main thing
            float standback = 1 - ahead;
            foreach (Material m in Mats(f))
            {
                m.SetVector(OriginId, new Vector4(f.Origin.x, f.Origin.y, f.Origin.z, f.Blend));
                m.SetVector(ShownId, new Vector4(much, open, f.Night, standback));
                m.SetVector(TouchId, new Vector4(touched, 0, 0, 0));
                m.SetVector(WalkerId, new Vector4(at.x, at.y, at.z, f.Yaw));
                m.SetVector(StepId, new Vector4(gone / Stride * Mathf.PI * 2, size, gone, lean));
                m.SetVector(GoId, new Vector4(f.Going, f.Head, 0, 0));
                m.SetVector(TrailId, new Vector4(f.Trail, 0, 0, 0));
                m.SetVector(RightId, right);
                m.SetVector(LeftId, left);
                m.SetVector(HoldId, f.Roads.Hold);
                m.SetVector(BrowId, brow);
                m.SetVector(FlyId, new Vector4(f.Target, f.Fly, f.Landed, 0));
                m.SetVector(UnfoldId, new Vector4(f.Unfold * 1.2f - 0.02f, f.Unfold, 0, 0));
                m.SetVector(PointId, new Vector4(f.Pointed, f.Point, 0, 0));
                Vector3 fall = 0.5f * (f.Left + f.Right);
                m.SetVector(FallId, new Vector4(fall.x, fall.y, fall.z, falls));
                m.SetVectorArray(OnId, f.Roads.Walked);
                m.SetVectorArray(BarsId, f.Roads.Bars);
            }
        }

        /// <summary>Light falls ahead of the brow of whoever stands or lies there, on these roads; with none, none does.</summary>
        static void Looks(PersonCast.One o, Field f, float much)
        {
            Look(o.Up?.Mind, f, o.Body == o.Up ? much : 0);
            Look(o.Down?.Mind, f, o.Body == o.Down ? much : 0);
        }

        static void Look(PersonMind m, Field f, float much)
        {
            if (m == null) return;
            m.Looks = much;
            if (f != null) (m.FallLeft, m.FallRight) = (f.Left, f.Right);
        }

        /// <summary>The road at the side the pointer is on, or -1.</summary>
        static int Under(Field f, float lean)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || HudKit.PointerOverUi()) return -1;
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Vector2 p = mouse.position.ReadValue();
            for (int w = PersonRoads.Up; w <= PersonRoads.Steep; w++)
            {
                if (!f.Roads.There(w)) continue;
                Vector2 before = default;
                for (int i = 0; i <= 10; i++)
                {
                    float z = Mathf.Lerp(PersonRoads.Leaves(w) + 0.12f, PersonRoads.Far, i / 10f);
                    f.Roads.At(w, z, out Vector3 at, out float half);
                    at.x += PersonRoads.Leans(lean, z, at.y);
                    at += f.Origin;
                    Vector3 s = cam.WorldToScreenPoint(PersonRoot.Stage.TransformPoint(at));
                    if (i > 0 && s.z > 0)
                    {
                        Vector2 run = (Vector2)s - before;
                        float t = Mathf.Clamp01(Vector2.Dot(p - before, run) / Mathf.Max(1, run.sqrMagnitude));
                        if ((p - before - run * t).magnitude < Mathf.Max(14, half * PersonRoot.PixelsPerMetre(at))) return w;
                    }

                    before = s;
                }
            }

            return -1;
        }

        /// <summary>
        /// Where the walker is so many seconds into a walk: how far ahead, at which place to choose it stands (-1: it walks) and how long of that
        /// stop is over (0 to 1). Gives the seconds the whole walk takes.
        /// </summary>
        static float Where(Field f, float clock, out float gone, out int stop, out float phase)
        {
            const float begin = 0.02f;
            float speed = PersonRoads.Far / Walk, t = Mathf.Max(0, clock - 0.35f), from = begin, whole = 0.35f;
            gone = begin;
            stop = -1;
            phase = 0;
            bool found = false;
            for (int i = 0; i <= f.Roads.StopCount; i++)
            {
                float to = i < f.Roads.StopCount ? f.Roads.Stops[i] : Mathf.Max(begin, f.Far), takes = Mathf.Max(0, to - from) / speed;
                whole += takes + (i < f.Roads.StopCount ? Pause : 0);
                if (!found)
                {
                    if (t < takes)
                    {
                        float x = t / takes;
                        gone = Mathf.Lerp(from, to, x - 0.25f * Mathf.Sin(2 * Mathf.PI * x) / (2 * Mathf.PI));
                        found = true;
                    }
                    else
                    {
                        t -= takes;
                        gone = to;
                        if (i < f.Roads.StopCount && t < Pause)
                        {
                            stop = i;
                            phase = t / Pause;
                            found = true;
                        }
                        else t -= Pause;
                    }
                }

                from = to;
            }

            return whole;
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
                said[3] = "five times and more";
                // where the screen stands upright they are parted in two lines, to stand above or under their road
                for (int i = 0; i < 4; i++) narrow[i] = said[i]?.Replace(": ", ":\n").Replace("five times and", "five times\nand").Replace("twice as much and", "twice as much\nand");
            }

            bool dirty = false;
            float lean = 0;
            for (int k = 0; k < 3; k++) lean += pulls[k].x * pulls[k].w;
            for (int i = 0; i < 4; i++)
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
                bool tall = PersonRoot.Upright;
                TextAlignmentOptions align = tall ? TextAlignmentOptions.Center : TextAlignmentOptions.Left;
                if (s.Align != align)
                {
                    s.Align = align;
                    labels.SetText(s, " ");
                }

                string text = tall ? narrow[i] : said[i];
                if (s.Text != text) labels.SetText(s, text);
                // each time the walker reaches an end, the words there brighten
                bool walked = f.Trail > 0.5f && (i == 3 ? f.Road == PersonRoads.Steep : f.Comes == i) || f.Point > 0.5f && (i == 3 && f.Pointed == PersonRoads.Steep || i == 0 && f.Pointed == PersonRoads.Up);
                s.Color = walked ? Bright : Faint;
                Vector3 stands = f.Origin + at;
                if (tall) stands = PersonRoot.Within(stands, 165, 0.5f);
                Vector3 world = PersonRoot.Stage.TransformPoint(stands);
                // at the far end of their road, beside the last plate
                // (over the broad road they clear the walker who stands at its end)
                Vector2 off = tall ? new Vector2(0, i == 0 ? 30 : i == 1 ? 88 : i == 2 ? -34 : 24) : i == 0 ? new Vector2(14, 4) : i == 1 ? new Vector2(34, 8) : i == 2 ? new Vector2(16, -6) : new Vector2(14, 4);
                if ((s.Data - world).sqrMagnitude > 1e-12f || s.PixelOffset != off)
                {
                    s.Data = world;
                    s.PixelOffset = off;
                    dirty = true;
                }
            }

            if (dirty) labels.MarkDirty();
        }

        readonly string[] said = new string[4], narrow = new string[4];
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
