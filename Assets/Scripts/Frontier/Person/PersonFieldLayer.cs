using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The field of what may come: a body of loose grain that begins at the hands and the chest and widens into the years ahead
    /// (PnField.shader). Its ways are the lives of <see cref="PersonLives"/>, run again by a worker whenever a handle is pulled or something
    /// else is put out; the old ones give way to the new ones within a second. Of two who stand beside each other each has their own, once
    /// one asks what may come.
    /// </summary>
    public sealed class PersonFieldLayer : GraphLayer
    {
        public override int Order => 86;

        public override IEnumerable<string> RequiredTexts => new[] { LifeRates.Path };

        public static PersonFieldLayer Now { get; private set; }

        /// <summary>The lives of one of those who stand here: the ones that are drawn, the ones a worker is running, and what draws them.</summary>
        sealed class Field
        {
            public PersonLives Lives, Next;
            public PersonSelf Of, Asks;
            public Texture2D Now, Was, Fates;
            public Material Look;
            public MeshRenderer Drawn;
            public Task Run;
            public int Asked = -1, Version;
            public float Blend = 1, Night;
            public readonly float[] Shares = new float[16], Before = new float[16];
        }

        readonly Field[] fields = { new Field(), new Field() };

        /// <summary>The lives of somebody who stands here, as they are drawn: what a line counts; null until the first have come.</summary>
        public PersonLives Of(PersonSelf s) => s == null ? null : fields[0].Of == s ? fields[0].Lives : fields[1].Of == s ? fields[1].Lives : null;

        /// <summary>Counts up whenever new lives are drawn.</summary>
        public int Version => fields[0].Version + fields[1].Version;

        /// <summary>One of the three things that would change most for this person.</summary>
        public bool Moves(int output) => moves[0] == output || moves[1] == output || moves[2] == output;

        const int GrainsWide = 40000, GrainsPhone = 13500, Soft = 900, Across = 48;

        LifeRates rates;
        PersonLives scales;
        Vector3[] grains;
        Vector4[] more;
        int[] triangles;
        readonly Vector4[] kinds = new Vector4[16], pulls = new Vector4[3];
        Task weighing;
        int weighed = -1, stillFor = -1;
        float still;
        PersonAsk last;
        readonly int[] moves = { -1, -1, -1 };
        float lit;
        int litOf = -1, posts;
        string[] ids;

        static readonly int FromId = Shader.PropertyToID("_From"), FieldId = Shader.PropertyToID("_Field"), LitId = Shader.PropertyToID("_Lit"), HueId = Shader.PropertyToID("_Hue"),
            RightId = Shader.PropertyToID("_HandR"), LeftId = Shader.PropertyToID("_HandL"), SharesId = Shader.PropertyToID("_PnShares"),
            SharesWasId = Shader.PropertyToID("_PnSharesWas"), KindsId = Shader.PropertyToID("_PnKinds"), PullsId = Shader.PropertyToID("_PnPulls"), NowId = Shader.PropertyToID("_PnLives"),
            WasId = Shader.PropertyToID("_PnLivesWas"), FatesId = Shader.PropertyToID("_PnFates"), MarksId = Shader.PropertyToID("_Marks"), SleepId = Shader.PropertyToID("_Sleep");

        public override void Prepare(GraphContext ctx)
        {
            string text = ctx.Text(LifeRates.Path);
            if (text == null) return;
            rates = LifeRates.Load(text);
            // first the few that are always there: the points across at 5, 10 and 20 years and the large soft grains that give the field its body
            const int first = 3 * Across + Soft, all = first + GrainsWide;
            grains = new Vector3[all * 3];
            more = new Vector4[all * 3];
            triangles = new int[all * 3];
            for (int i = 0; i < first; i++)
            {
                bool soft = i >= 3 * Across;
                Vector4 m = new Vector4(PersonLaw.Chance(i, 55), PersonLaw.Bell(PersonLaw.Chance(i, 51)), PersonLaw.Bell(PersonLaw.Chance(i, 52)), 0.5f + PersonLaw.Chance(i, 53));
                for (int c = 0; c < 3; c++)
                {
                    grains[3 * i + c] = soft ? new Vector3((i * 7) % PersonLives.Lives, PersonLaw.Chance(i, 54), 10 + c) : new Vector3(900 + i / Across, (i % Across + 0.5f) / Across, c);
                    more[3 * i + c] = m;
                    triangles[3 * i + c] = 3 * i + c;
                }
            }

            for (int i = first; i < all; i++)
            {
                int life = i % PersonLives.Lives;
                float a = PersonLaw.Bell(PersonLaw.Chance(i, 51)), b = PersonLaw.Bell(PersonLaw.Chance(i, 52)), light = 0.55f + 0.9f * PersonLaw.Chance(i, 53);
                for (int c = 0; c < 3; c++)
                {
                    grains[3 * i + c] = new Vector3(life, PersonLaw.Chance(i, 54), c);
                    more[3 * i + c] = new Vector4(PersonLaw.Chance(i, 55), a, b, light);
                    triangles[3 * i + c] = 3 * i + c;
                }
            }
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (PersonRoot.Stage == null || rates == null) return;
            scales = new PersonLives(rates);
            Mesh m = new Mesh { name = "PersonField", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(grains);
            m.SetUVs(0, more);
            m.SetTriangles(triangles, 0, 3 * (3 * Across + Soft + (PersonRoot.Phone ? GrainsPhone : GrainsWide)), 0, false);
            m.bounds = new Bounds(new Vector3(0, 0.5f, 1.5f), new Vector3(12, 12, 12));
            m.UploadMeshData(true);
            grains = null;
            more = null;
            triangles = null;
            PersonNet net = PersonState.Net;
            ids = new string[net.Outputs.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                PersonNet.Output o = net.Outputs[i];
                ids[i] = o.id;
                int from = o.id == "business" || o.id == "hours" ? 1 : o.id == "craft" ? 2 : 0;
                int fate = o.id == "business" ? 1 : o.id == "content" ? 2 : o.id == "made-once" ? 3 : o.id == "founder-share" ? 4 : 0;
                kinds[i] = new Vector4(from, o.asleep ? 1 : 0, fate, 0);
            }

            posts = Array.IndexOf(ids, "content");
            for (int i = 0; i < 2; i++)
            {
                Field f = fields[i];
                f.Lives = new PersonLives(rates);
                f.Next = new PersonLives(rates);
                f.Now = Table("PersonLives", PersonLives.Lives, PersonLives.Row);
                f.Was = Table("PersonLivesBefore", PersonLives.Lives, PersonLives.Row);
                f.Fates = Table("PersonFates", PersonLives.Lives, 1);
                f.Look = new Material(Shader.Find("Why/PnField"));
                f.Look.SetTexture(NowId, f.Now);
                f.Look.SetTexture(WasId, f.Was);
                f.Look.SetTexture(FatesId, f.Fates);
                f.Look.SetVectorArray(KindsId, kinds);
                f.Look.SetVectorArray(PullsId, pulls);
                GameObject go = new GameObject(i == 0 ? "Field" : "Field beside");
                go.transform.SetParent(PersonRoot.Stage, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                f.Drawn = go.AddComponent<MeshRenderer>();
                f.Drawn.sharedMaterial = f.Look;
                f.Drawn.shadowCastingMode = ShadowCastingMode.Off;
                f.Drawn.receiveShadows = false;
                PersonRoot.Alone(f.Drawn);
                go.SetActive(false);
            }

            Now = this;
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

        static Texture2D Table(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        /// <summary>What their lives start from.</summary>
        static PersonAsk Ask(PersonSelf s)
        {
            PersonNet net = PersonState.Net;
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
                if (f.Drawn.gameObject.activeSelf != here) f.Drawn.gameObject.SetActive(here);
                if (!here)
                {
                    f.Asked = -1;
                    continue;
                }

                Run(f, i == 0 ? s : PersonState.Beside);
                Show(f, cast, i, dt);
            }

            if (on) Weigh(s, dt);
        }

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
                PersonAsk ask = Ask(s);
                if (f == fields[0]) last = ask;
                PersonLives into = f.Next;
                f.Run = Task.Run(() => into.Run(ask, ids));
            }
        }

        /// <summary>Where the years are written, metres to the right: the near bank, or the dry ground beside whoever owns on the right of their river.</summary>
        internal static float Bank(PersonCast.One o) =>
            o.Self.Owns && o.Bank > 0 ? o.Up.At(PersonJoint.Front).x + 0.8f : o.Shift.x + PersonLaw.Breadth(o.Self.Flows) / 2 + PersonWords.Past;

        /// <summary>One of the two fields, where they stand now.</summary>
        void Show(Field f, PersonCast cast, int which, float dt)
        {
            PersonCast.One o = cast.Two[which];
            f.Blend = Mathf.MoveTowards(f.Blend, 1, dt / 1.1f);
            f.Night = Mathf.MoveTowards(f.Night, o.Self.Asleep ? 1 : 0, dt / 1.6f);
            Vector3 front = o.Up.At(PersonJoint.Front), right = o.Up.At(PersonJoint.RightPalm), left = o.Up.At(PersonJoint.LeftPalm);
            if (which == 0 && cast.Mine.On > 0)
            {
                // seen from close by it sets out from one's own hands
                right = Vector3.Lerp(right, cast.Mine.Palm(1), cast.Mine.On);
                left = Vector3.Lerp(left, cast.Mine.Palm(0), cast.Mine.On);
            }

            // of two each has it only where one asks what may come: anywhere else it would be a crowd
            float two = Mathf.SmoothStep(0, 1, PersonRoot.Two), ahead = PersonRoot.Door(Lens.Future), soft = PersonState.Choosing ? 0.1f : 1, there = which == 0 ? 1 : o.There;
            float light = Mathf.Lerp(PersonRoot.At(0.52f, 0.22f, 0.24f, 0.06f, 1.10f), ahead, two) * there;
            f.Look.SetVector(FromId, new Vector4(front.x, front.y, front.z, f.Blend));
            f.Look.SetVector(FieldId, new Vector4(light * soft, 0.0021f, PersonRoot.Came(3.1f, 5.2f) * 1.05f, f.Night));
            f.Look.SetVector(LitId, new Vector4(which == 0 ? litOf : -1, which == 0 ? Mathf.SmoothStep(0, 1, lit) : 0, 0.042f, posts));
            Color hue = litOf >= 0 ? Hue(PersonState.Net.Outputs[litOf]) : Color.white;
            f.Look.SetVector(HueId, new Vector4(hue.r, hue.g, hue.b, 0));
            f.Look.SetVector(RightId, new Vector4(right.x, right.y + 0.03f, right.z, 1.25f));
            f.Look.SetVector(LeftId, new Vector4(left.x, left.y + 0.03f, left.z, 1));
            // at night what works alone sets out from the one who sleeps
            Vector3 lies = o.Down.At(PersonJoint.Heart);
            f.Look.SetVector(SleepId, new Vector4(lies.x, lies.y + 0.06f, lies.z, o.Asleep));
            f.Look.SetVector(MarksId, new Vector4(ahead * 0.60f * soft * there, 0.020f, 0.050f, Bank(o) - front.x));
            if (which > 0) return;
            Lean(front, 1 - two);
            f.Look.SetVectorArray(PullsId, pulls);
        }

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

        /// <summary>New lives have come from the worker: what is drawn now becomes what was.</summary>
        static void Take(Field f)
        {
            (f.Lives, f.Next) = (f.Next, f.Lives);
            f.Of = f.Asks;
            bool first = f.Version == 0;
            if (!first)
            {
                Graphics.CopyTexture(f.Now, f.Was);
                Array.Copy(f.Shares, f.Before, 16);
            }

            f.Now.SetPixelData(f.Lives.Way, 0);
            f.Now.Apply(false, false);
            f.Fates.SetPixelData(f.Lives.Fate, 0);
            f.Fates.Apply(false, false);
            float sum = 0;
            for (int i = 0; i < 16; i++) f.Shares[i] = sum += i < PersonLives.Outputs ? f.Lives.Share[i] : 0;
            for (int i = PersonLives.Outputs - 1; i < 16; i++) f.Shares[i] = 1.01f;
            if (first)
            {
                Graphics.CopyTexture(f.Now, f.Was);
                Array.Copy(f.Shares, f.Before, 16);
            }

            f.Look.SetFloatArray(SharesId, f.Shares);
            f.Look.SetFloatArray(SharesWasId, f.Before);
            f.Blend = 0;
            f.Version++;
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
