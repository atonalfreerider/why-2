using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>What a single light of the stage is (PnLight.shader).</summary>
    public enum PersonGlow
    {
        /// <summary>What stays: a round light whose area is the money, facing the eye; lying in a hand; then a soft shine, a small light, a ring; a wave on the water; a machine; a flat ring for what no body holds.</summary>
        Pool, Palm, Shine, Point, Ring, Wave, Machine, Loop
    }

    /// <summary>
    /// Who stands there: the one it is about, whoever stands beside them, a child, those who pay, those who could stand there as well. Decides
    /// where they stand and in what pose, and lights what stays with them. The bodies themselves are <see cref="PersonBodies"/>.
    /// </summary>
    public sealed class PersonCast : GraphLayer
    {
        public override int Order => 84;

        public static PersonCast Now { get; private set; }

        const int Lights = 256, Payers = 10, Working = 5;
        internal const int Waiting = 6;

        /// <summary>One of the two who can stand there.</summary>
        public sealed class One
        {
            public PersonSelf Self;
            public PersonFigure Up, Down;

            /// <summary>Where they stand on the ground of both: the middle of their river, metres to the right, and toward the viewer.</summary>
            public Vector3 Shift;

            /// <summary>Which side whoever owns lies down to: the left one (-1), or the right one when they stand beside somebody.</summary>
            public float Bank = -1;

            /// <summary>The middle of their head, on the stage, standing or lying: their river runs through it.</summary>
            public Vector3 Head => Vector3.Lerp(Up.At(PersonJoint.Head), Down.At(PersonJoint.Head), Mathf.SmoothStep(0, 1, Asleep));

            /// <summary>The middle of what they own, if they own something: the ring of blades round their river, or the round of a hundred beside them; and its radius.</summary>
            public Vector3 Ring => Sliced ? Disc : PersonRiver.Ring(Head, PersonLaw.Breadth(Self.Flows));

            public float RingRadius => Sliced ? DiscRadius : PersonRiver.RingRadius(PersonLaw.Breadth(Self.Flows));

            /// <summary>It is said of how many parts in a hundred of their firm they own: a round with their slice says it (<see cref="PersonWheel.Cake"/>).</summary>
            public bool Sliced => Self != null && Self.Work.Parts > 0;

            /// <summary>The middle and the radius of that round as it stands now, metres of the stage.</summary>
            public Vector3 Disc;

            public float DiscRadius = 0.4f;

            /// <summary>How far they have lain down, 0 to 1; how far a hand is lifted to send something off; how much of them is there.</summary>
            public float Asleep, Sends, There;

            /// <summary>Steps of rarity and what is kept, as they are drawn now.</summary>
            public float Rare, Log;

            public double Keeps => System.Math.Pow(10, Log);
            public bool Fresh = true;

            /// <summary>The middle of their brow and the way they look, standing or lying, on the stage: from there the next piece of a road leaves.</summary>
            public Vector3 Brow => Body.Brow;

            public Vector3 Looks => Body.Forward;

            /// <summary>Whom something else holds on to: the one standing, or lying.</summary>
            public PersonFigure Body => Asleep > 0.5f ? Down : Up;
        }

        public readonly One[] Two = { new One(), new One() };

        /// <summary>One's own hands, which take the place of the first one's body from close by.</summary>
        public PersonHands Mine { get; private set; }

        /// <summary>The cups of scales at the wrists: what keeps others from this place.</summary>
        public PersonMoat Moat { get; private set; }

        /// <summary>What somebody owns stands round their river, a ring of blades: for each of the two.</summary>
        readonly PersonWheel[] wheels = new PersonWheel[2];

        PersonFigure child;

        /// <summary>Those the river rises from; those who could stand in this place as well and wait for it; those who work for an owner.</summary>
        readonly PersonFigure[] payers = new PersonFigure[Payers], waiting = new PersonFigure[Waiting], working = new PersonFigure[Working];

        /// <summary>Where those who work stand in their owner's river: across and along, metres, how much of them is there, how high their head is; the river runs through it.</summary>
        public readonly Vector4[] Rocks = new Vector4[32];


        readonly Vector4[] at = new Vector4[Lights], hue = new Vector4[Lights], more = new Vector4[Lights];
        int lights;
        Material light;
        static readonly int AtId = Shader.PropertyToID("_PnAt"), HueId = Shader.PropertyToID("_PnHue"), MoreId = Shader.PropertyToID("_PnMore");

        LifeRates rates;

        /// <summary>What one did differently, seen.</summary>
        PersonMade made;

        public override void Prepare(GraphContext ctx)
        {
            string text = ctx.Text(LifeRates.Path);
            if (text != null) rates = LifeRates.Load(text);
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (PersonRoot.Stage == null || PersonBodies.Now == null) return;
            Transform stage = PersonRoot.Stage;
            for (int i = 0; i < 2; i++)
            {
                Two[i].Up = PersonBodies.Now.Add(i == 0 ? "One" : "Beside", PersonBodies.Fine, stage);
                Two[i].Down = PersonBodies.Now.Add(i == 0 ? "OneAsleep" : "BesideAsleep", PersonBodies.Middle, stage);
                Two[i].Down.Stand(PersonPose.Asleep);
                Two[i].Down.Seed = 3;
            }

            Mine = new PersonHands(stage);
            Moat = new PersonMoat(stage);
            Mesh wheel = PersonWheel.Build();
            for (int i = 0; i < 2; i++) wheels[i] = new PersonWheel(stage, wheel);
            child = PersonBodies.Now.Add("Child", PersonBodies.Child, stage);
            for (int i = 0; i < Payers; i++)
            {
                payers[i] = Someone("Payer", 70 + i, i % 4 == 1 ? PersonPose.Own : PersonPose.Stand);
                payers[i].Left = i % 3 == 0;
            }

            for (int i = 0; i < Waiting; i++)
            {
                // somebody who only could stand there: the facets a little apart
                waiting[i] = Someone("Waiting", 40 + i, PersonPose.Stand);
                waiting[i].Apart = 0.05f;
            }

            for (int n = 0; n < Working; n++) working[n] = Someone("Working", 60 + n, Stances[n]);

            PersonNet net = PersonState.Net;
            names = net.Outputs.Count;
            hues = new Color[names];
            for (int i = 0; i < names; i++) hues[i] = Color.Lerp(PersonFieldLayer.Hue(net.Outputs[i]), Color.white, 0.12f);
            lifted = new float[names];
            written = new float[names];

            Mesh m = new Mesh { name = "PersonLights" };
            Vector3[] v = new Vector3[Lights * 4];
            int[] t = new int[Lights * 6];
            for (int i = 0; i < Lights; i++)
            {
                for (int c = 0; c < 4; c++) v[4 * i + c] = new Vector3(i, (c & 1) * 2 - 1, (c >> 1) * 2 - 1);
                int[] q = { 0, 2, 1, 1, 2, 3 };
                for (int c = 0; c < 6; c++) t[6 * i + c] = 4 * i + q[c];
            }

            m.SetVertices(v);
            m.SetTriangles(t, 0, false);
            m.bounds = new Bounds(Vector3.zero, new Vector3(60, 30, 60));
            m.UploadMeshData(true);
            // over the veil of the chart of all work (PersonChooser), whose lights are among these
            light = new Material(Shader.Find("Why/PnLight")) { renderQueue = PersonChooser.Veiled + 1 };
            GameObject go = new GameObject("Lights");
            go.transform.SetParent(stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = light;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            made = new PersonMade(stage, rates);
            Now = this;
        }

        PersonFigure Someone(string name, int seed, PersonPose pose)
        {
            PersonFigure f = PersonBodies.Now.Add(name, PersonBodies.Coarse, PersonRoot.Stage);
            f.Stand(pose);
            f.Seed = seed;
            f.Dusk = true;
            f.Inner = 0;
            return f;
        }

        /// <summary>How many outputs there are, the colour of each, and how far its light has come up.</summary>
        int names;

        Color[] hues;
        float[] lifted;

        /// <summary>How far each light's name is written.</summary>
        float[] written;

        /// <summary>One more light for this frame. gold: the radius of the gold in its middle, a part of its own.</summary>
        public void Light(PersonGlow what, Vector3 place, float radius, Color colour, float on, float nearer = 0, float gold = 0, float chance = 0)
        {
            if (lights >= Lights || on <= 0.002f || radius <= 0) return;
            at[lights] = new Vector4(place.x, place.y, place.z, radius);
            hue[lights] = new Vector4(colour.r, colour.g, colour.b, (float)what);
            more[lights++] = new Vector4(on, gold, nearer, chance);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null || !PersonRoot.Stage.gameObject.activeSelf) return;
            lights = 0;
            float dt = GraphTime.Delta;
            Take(Two[0], PersonState.Self);
            Take(Two[1], PersonState.Beside);
            float two = Mathf.SmoothStep(0, 1, PersonRoot.Two);
            float a = Two[0].Self != null ? PersonLaw.Breadth(Two[0].Self.Flows) : 0, b = Two[1].Self != null ? PersonLaw.Breadth(Two[1].Self.Flows) : 0, all = a + 0.45f + b;
            Ease(ref Two[0].Shift, new Vector3(-all / 2 + a / 2, 0, -0.7f) * two, dt);
            Ease(ref Two[1].Shift, new Vector3(all / 2 - b / 2, 0, -0.7f * two), dt);
            for (int i = 0; i < 2; i++) Body(Two[i], i, dt);
            if (Two[0].Self != null) Mine.Tick(Two[0], a, PersonRoot.Hands * (Two[0].Self.Owns ? 0 : 1), dt);
            Moat.Tick(this, dt);
            for (int i = 0; i < 2; i++) if (Two[i].Self != null) Kept(Two[i]);
            Children(dt);
            Others(dt);
            Outputs(dt);
            made.Tick(this, dt);
            float breath = 0.003f * Mathf.Sin(FlowClock.Wrapped * Mathf.PI * 0.5f);
            for (int i = 0; i < 2; i++)
            {
                Two[i].Up.Write(breath);
                Two[i].Down.Write(breath);
            }

            child.Write(0.002f * Mathf.Sin(FlowClock.Wrapped * Mathf.PI * 0.6f));
            Air();
            PersonSeen.Now?.Draw(this);
            // before the chart of all work nothing of the stage is left
            if (PersonChooser.Shown > 0.98f) lights = 0;
            PersonChooser.Now?.Draw(this);
            for (int i = lights; i < Lights; i++) at[i] = Vector4.zero;
            light.SetVectorArray(AtId, at);
            light.SetVectorArray(HueId, hue);
            light.SetVectorArray(MoreId, more);
        }

        static void Ease(ref Vector3 v, Vector3 to, float dt) => v = (to - v).sqrMagnitude < 1e-8f ? to : Vector3.Lerp(v, to, 1 - Mathf.Exp(-5 * dt));

        void Take(One o, PersonSelf self)
        {
            if (o.Self != self && self != null)
            {
                bool came = o.Self == null;
                o.Self = self;
                if (came)
                {
                    o.Fresh = true;
                    o.Asleep = self.Asleep ? 1 : 0;
                }
            }
        }

        void Body(One o, int which, float dt)
        {
            bool gone = which == 0 ? PersonState.Self == null : PersonState.Beside == null;
            float there = which == 0 ? PersonRoot.Came(0.9f, 1.8f) : Mathf.SmoothStep(0, 1, PersonRoot.Two * 1.4f - 0.4f);
            if (o.Self == null)
            {
                o.Up.Shown = o.Down.Shown = false;
                return;
            }

            if (gone && there <= 0.001f)
            {
                o.Self = null;
                o.Up.Shown = o.Down.Shown = false;
                return;
            }

            PersonSelf s = o.Self;
            float near = o.Fresh ? 1 : 1 - Mathf.Exp(-6 * dt);
            o.Rare = Mathf.Lerp(o.Rare, s.Rare, near);
            o.Log = Mathf.Lerp(o.Log, (float)System.Math.Log10(System.Math.Max(1, s.Keeps)), near);
            o.Asleep = Mathf.MoveTowards(o.Asleep, s.Asleep ? 1 : 0, dt / 2.2f);
            float sent = GraphTime.Now - PersonState.PostedAt;
            o.Sends = Mathf.MoveTowards(o.Sends, which == 0 && !s.Asleep && !s.Owns && FrontierState.Lens == Lens.Attention && sent > -0.1f && sent < 2.4f ? 1 : 0, dt / 0.7f);
            o.There = there;
            o.Fresh = false;
            float broad = PersonLaw.Breadth(s.Flows), hands = PersonRoot.Came(2.2f, 3.0f);
            PersonFigure up = o.Up, down = o.Down;

            // the water stands at the belt; the rarer the work, the further they reach and the closer the fingers; in a brook the hands come together
            float reach = 0.385f + 0.055f * o.Rare, brook = reach * Mathf.Min(1, Mathf.Max(0.13f, 0.40f * broad) / reach), narrow = Mathf.Clamp01((reach - brook) / Mathf.Max(0.05f, reach - 0.16f)), shut = o.Rare / 4;
            up.Pose[0] = (int)PersonPose.Open;
            up.Pose[1] = (int)PersonPose.Shut;
            up.Pose[2] = (int)PersonPose.Brook;
            float wade = s.Owns ? 0 : hands * (1 - Mathf.SmoothStep(0, 1, o.Sends));
            up.Pose[3] = (int)(s.Owns ? PersonPose.Own : o.Sends > 0 ? PersonPose.Send : PersonPose.Stand);
            up.Mix = new Vector4((1 - shut) * (1 - narrow) * wade, shut * (1 - narrow) * wade, narrow * wade, 1 - wade);
            o.Bank = which == 1 ? 1 : -1;
            up.Place = o.Shift + new Vector3(0, -PersonLaw.Belt, 0);
            up.Yaw = 0;
            Vector2 r = PersonLaw.Heart(o.Keeps, PersonState.Net.GoldFrom);
            // round the head of whoever owns a slice the light of billions is a target: at the first glance it stays inside the stone
            float inside = o.Sliced ? Mathf.Min(1, PersonMind.Radius * 1.1f / Mathf.Max(1e-4f, r.x)) : 1;
            r *= Mathf.Lerp(inside, 1, PersonRoot.At(0, 1, 1, 1, 1));
            up.Pool = down.Pool = r.x;
            up.Gold = down.Gold = r.y;
            up.Inner = down.Inner = PersonRoot.Came(2.5f, 3.2f);
            float fall = Mathf.SmoothStep(0, 1, o.Asleep);
            float mine = which == 0 && !s.Owns ? 1 - PersonRoot.Hands * 1.02f : 1;
            up.Here = Mathf.Min(Mathf.Min(there, 1 - fall * 1.3f), mine);
            down.Here = Mathf.Min(Mathf.Min(there, fall * 1.4f - 0.4f), mine);
            up.Light = down.Light = 1.12f * PersonRoot.Ground;
            up.Shown = up.Here > 0;
            down.Shown = down.Here > 0;
            // they lie down where they stood, the head in the middle of the river, across it; beside somebody along it, the head ahead
            down.Yaw = Mathf.Lerp(o.Bank < 0 ? -12 : 12, 84, Mathf.SmoothStep(0, 1, PersonRoot.Two));
            down.Place = o.Shift + new Vector3(0, -PersonLaw.Belt, 0);
            Vector3 head = down.Own(PersonJoint.Head);
            down.Place -= Quaternion.Euler(0, down.Yaw, 0) * new Vector3(head.x, 0, head.z);
        }

        /// <summary>What stays: it shines in the mind (PersonMind), and the same light lies in the hollow of each hand, for half of it.</summary>
        void Kept(One o)
        {
            float on = o.There * PersonRoot.Came(2.6f, 3.4f) * PersonRoot.Ground;
            float up = 1 - Mathf.SmoothStep(0, 1, o.Asleep * 2), down = Mathf.SmoothStep(0, 1, o.Asleep * 2 - 1), mine = o == Two[0] ? Mine.On : 0;
            if (mine > 0.01f)
            {
                float lies = PersonLaw.Pool(System.Math.Min(o.Keeps, PersonLaw.BodyHolds) / 2) * 0.36f;
                for (int h = 0; h < 2; h++)
                {
                    Vector3 n = Mine.Up(h);
                    Light(PersonGlow.Palm, Mine.Palm(h) + n * 0.016f, lies, new Color(n.x, n.y, n.z), on * up * mine, 0.05f, 0, 7 + h);
                }

                // where a strand goes out at a finger there is a drop of light
                PersonRiver river = PersonRiverLayer.Now?.Own;
                for (int i = 0; river != null && i < PersonLaw.Strands; i++)
                {
                    float k = river.Stays(i, out Vector3 tip);
                    if (k > 0.02f) Light(PersonGlow.Shine, tip, 0.011f, kept, 0.40f * k * on * up * mine, 0.02f, 0, i);
                }

                on *= 1 - mine;
            }

            if (up <= 0.01f) return;
            float half = PersonLaw.Pool(System.Math.Min(o.Keeps, PersonLaw.BodyHolds) / 2) * 0.36f;
            for (int h = 0; h < 2; h++)
            {
                Vector3 palm = o.Up.At(h == 0 ? PersonJoint.LeftPalm : PersonJoint.RightPalm), n = o.Up.Way(h == 0 ? PersonJoint.LeftNormal : PersonJoint.RightNormal);
                Light(PersonGlow.Palm, palm + n * 0.012f, half, new Color(n.x, n.y, n.z), on * up * 0.9f, 0.03f, 0, 7 + h);
            }
        }

        // ---------------------------------------------------------------- others

        /// <summary>Whom this place is not enough to keep out, who pays, who works for whom: they stand there only where one asks about it.</summary>
        void Others(float dt)
        {
            // behind the panel of the viewer's own numbers a tall screen has no room for them
            float room = PersonRoot.Upright ? 1 - PersonRoot.Aside : 1, power = PersonRoot.Door(Lens.Power) * (PersonState.Beside == null ? room : 0);
            for (int i = 0; i < Payers; i++) payers[i].Shown = false;
            for (int i = 0; i < Waiting; i++) waiting[i].Shown = false;
            for (int i = 0; i < Working; i++) if (working[i] != null) working[i].Shown = false;
            Rocks[31].w = 0;
            int line = Two[1].Self != null && Two[0].Self != null && Two[1].Self.Rare < Two[0].Self.Rare ? 1 : 0;
            for (int w = 0; w < 2; w++)
            {
                One o = Two[w];
                if (o.Self == null || o.There <= 0.01f || !o.Self.Owns && !o.Sliced) wheels[w].Stand(default, 0, 0, null, null);
                if (o.Self == null || o.There <= 0.01f) continue;
                PersonSelf s = o.Self;
                float broad = PersonLaw.Breadth(s.Flows), there = o.There;
                if (w == 0 && power > 0.01f && s.Work.Person) Pay(o, broad, power * there);

                // the easier to replace, the more stand in line
                float want = Mathf.Max(w == 0 ? power : 0, PersonRoot.Two * room) * there;
                if (w == line && want > 0.01f && s.Work.Person && !s.Owns) Wait(o, broad, want, dt);
                if (s.Work.id == "giant-founder") Work(o, there);
                if (o.Sliced) Cuts(o, wheels[w], there, dt);
                else if (s.Owns) Catches(o, wheels[w], w == 0 ? PersonRiverLayer.Now?.Own : PersonRiverLayer.Now?.Other, there);
            }

            if (Mine.On > 0.01f && Two[0].Self != null && Two[0].Self.Work.id != "giant-founder" && !PersonRoot.Upright)
            {
                // from inside one sees that one is not alone in it; a brook has room for one
                for (int i = 0; i < (PersonLaw.Breadth(Two[0].Self.Flows) < 1 ? 1 : 2); i++)
                {
                    PersonFigure f = working[i];
                    f.Shown = true;
                    f.Size = 1 - 0.03f * i;
                    f.Place = Two[0].Shift + new Vector3((i == 0 ? -0.62f : -0.30f) * Mathf.Min(1, PersonLaw.Breadth(Two[0].Self.Flows) / 1.66f), -PersonLaw.Belt, i == 0 ? 4.3f : 6.3f);
                    f.Yaw = i == 0 ? 8 : -6;
                    f.Light = 0.42f - 0.10f * i;
                    f.Here = Mine.On;
                    f.Pool = PersonLaw.Pool(Two[0].Keeps);
                    f.Inner = 0.5f;
                }
            }

            for (int i = 0; i < Payers; i++) payers[i].Write(0);
            for (int i = 0; i < Waiting; i++) waiting[i].Write(0);
            for (int i = 0; i < Working; i++) working[i]?.Write(0);
        }

        /// <summary>One who pays, or ten: the river rises from them. From three times the usual river on a machine passes on what the hands do.</summary>
        void Pay(One o, float broad, float on)
        {
            PersonThreads ways = PersonThreads.Now;
            float river = o.Self.River, many = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 0.6f, river)), machine = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.36f, 0.62f, river));
            const float far = PersonRiver.Source;
            Vector3 hand = o.Up.At(PersonJoint.RightPalm) + new Vector3(0, 0.03f, 0), k = o.Shift + new Vector3(Mathf.Max(0.60f, 0.30f * broad), 0.66f, 1.70f);
            Color care = Made(o.Self.Work);
            for (int i = 0; i < Payers; i++)
            {
                float x = PersonRiver.Pays((i + 0.5f) / Payers - 0.5f, broad), here = i == 5 ? 1 : many;
                if (here <= 0.01f) continue;
                x = i == 5 ? Mathf.Lerp(0, x, many) : x;
                PersonFigure f = payers[i];
                f.Shown = true;
                f.Size = PersonRiver.PayerSize(i, many);
                f.Place = o.Shift + new Vector3(x, -PersonLaw.Belt, far + many * (0.10f * (i % 2) + 0.08f * PersonLaw.Chance(i, 82)));
                f.Yaw = 180 + 80 * PersonLaw.Chance(i, 83) - 40;
                f.Light = 0.62f * on;
                f.Here = here;
                Vector3 breast = f.At(PersonJoint.Head) + new Vector3(0, 0, -0.05f);
                if (ways == null || o.Self.Asleep) continue;
                if (i == 5) ways.Way(hand, hand + new Vector3(0.10f, 0.36f, 0.60f), new Vector3(breast.x + 0.18f, breast.y + 0.42f, far - 1.1f), breast, care, 0.85f * on * (1 - machine), 0.0021f, 0.3f);
                ways.Way(k, k + new Vector3((x - 0.60f) * 0.35f, 0.16f, 0.55f), new Vector3(breast.x, breast.y + 0.12f, far - 0.7f), breast, care, 0.75f * on * machine, 0.0018f, PersonLaw.Chance(i, 84));
            }

            if (machine <= 0.01f) return;
            Light(PersonGlow.Machine, k, 0.085f, default, on * machine, 0, 0, 3);
            if (!o.Self.Asleep) ways?.Way(hand, hand + new Vector3(0.10f, 0.28f, 0.35f), k - new Vector3(0.02f, 0.05f, 0.45f), k, care, 1.0f * on * machine, 0.0026f, 0.1f);
        }

        /// <summary>The colour of what somebody's work is mostly made of.</summary>
        static Color Made(PersonNet.Work w)
        {
            float[] t = w.tiers;
            Color most = t[0] >= t[1] && t[0] >= t[2] ? GraphStyle.Matter : t[1] >= t[2] ? GraphStyle.Life : GraphStyle.Humans;
            return most * 0.92f + new Color(0.05f, 0.05f, 0.05f);
        }

        /// <summary>How far each of those who wait has stepped in.</summary>
        readonly float[] waits = new float[Waiting];

        /// <summary>Those who could stand in this place as well: six where anyone could, none where only a few thousand can.</summary>
        void Wait(One o, float broad, float on, float dt)
        {
            float many = Mathf.Lerp(6, 4, Mathf.InverseLerp(0.3f, 0.7f, o.Rare));
            many = o.Rare > 0.7f ? Mathf.Lerp(4, 2, Mathf.InverseLerp(1.3f, 1.7f, o.Rare)) : many;
            many = o.Rare > 1.8f ? Mathf.Lerp(2, 0, Mathf.InverseLerp(2.3f, 2.7f, o.Rare)) : many;
            // side by side, half a body between one and the next, each a little further on than the one before, so that each is one body;
            // on a tall screen there is less room to the side: there they stand closer
            float apart = PersonRoot.Upright ? Mathf.Min(0.50f, 1.6f / Mathf.Max(1, many - 1)) : 0.68f, on_ = PersonRoot.Upright ? 0.55f : 0.30f;
            Line = o == Two[0] ? 0 : 1;
            for (int i = 0; i < Waiting; i++)
            {
                waits[i] = Mathf.MoveTowards(waits[i], i < Mathf.RoundToInt(many) ? 1 : 0, dt / 0.6f);
                float here = waits[i] * on;
                if (here <= 0.01f) continue;
                PersonFigure f = waiting[i];
                f.Shown = true;
                f.Size = 1 + 0.05f * Mathf.Sin(i * 2.3f + 1);
                f.Place = o.Shift + new Vector3(-(broad / 2 + 0.45f) - apart * i, -PersonLaw.Belt, (PersonRoot.Upright ? 1.35f : 2.3f) + on_ * i + 0.05f * Mathf.Sin(i * 1.7f));
                f.Yaw = 22 + 10 * Mathf.Sin(i * 3.1f);
                f.Light = 0.40f * Mathf.Pow(0.88f, i) * Mathf.Lerp(1, 0.4f, o.Asleep);
                f.Edge = 1.3f;
                f.Here = here;
                if (waits[i] > 0.5f) Last = f.Place + new Vector3(0, PersonLaw.Tall * f.Size + 0.06f, 0);
            }
        }

        /// <summary>Where each of those who work stands, in their one row: metres to the right and ahead.</summary>
        static readonly Vector2[] Row = { new Vector2(1.6f, 1.9f), new Vector2(2.0f, 3.4f), new Vector2(2.45f, 5.2f), new Vector2(3.0f, 7.5f), new Vector2(3.6f, 10.6f) };

        /// <summary>Each of them in another stance, so that they are five people and not one five times.</summary>
        static readonly PersonPose[] Stances = { PersonPose.Work0, PersonPose.Work1, PersonPose.Work2, PersonPose.Send, PersonPose.Work3 };

        /// <summary>
        /// Those who work in an owner's river: in one row on its near bank that runs back to the Tree, each a little further off and quieter
        /// than the one before, none standing through another.
        /// </summary>
        void Work(One o, float on)
        {
            // where one looks into the mind or at the roads ahead, the others step out of the picture
            float ahead = PersonRoot.Door(Lens.Future), power = PersonRoot.Door(Lens.Power), gone = Mathf.Max(ahead, PersonRoot.Door(Lens.Money));
            int many = PersonRoot.Upright ? 4 : Working;
            for (int i = 0; i < many; i++)
            {
                PersonFigure f = working[i];
                // where the river rises from the one who pays, nobody stands behind that place
                float z = Row[i].y, stays = (1 - power * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.7f, 3.4f, z))) * (1 - Mathf.SmoothStep(0, 1, gone * 1.3f));
                f.Shown = stays > 0.01f;
                if (!f.Shown) continue;
                f.Size = 1 - 0.01f * i + 0.03f * Mathf.Sin(i * 1.9f);
                // on a tall screen there is no room at the side: they stand closer to the river
                float x = PersonRoot.Upright ? 0.55f + 0.14f * z : Row[i].x;
                f.Place = o.Shift + new Vector3(x, -PersonLaw.Belt, z);
                f.Yaw = -18 + 9 * Mathf.Sin(i * 2.7f);
                // half the light of the one they work for, as the eye sees it, a little less with every step toward the Tree
                f.Light = 0.36f * Mathf.Pow(0.90f, i) * PersonRoot.Ground;
                f.Here = on * stays;
                f.Pool = PersonLaw.Pool(42000);
                f.Inner = 0.8f;
            }
        }

        /// <summary>
        /// The round of a hundred beside the head of whoever owns so many of them: toward those who work, a fifth of the picture high wherever
        /// the camera has gone, their slice pointing back at them.
        /// </summary>
        void Cuts(One o, PersonWheel wheel, float on, float dt)
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Transform stage = PersonRoot.Stage;
            bool tall = PersonRoot.Upright;
            float ahead = PersonRoot.Door(Lens.Future), two = PersonRoot.Two, metre = Mathf.Max(1e-5f, stage.lossyScale.x);
            Vector3 head = o.Head, seen = cam.WorldToScreenPoint(stage.TransformPoint(head));
            if (seen.z <= 0) return;
            // beside the head and a little over it, in parts of the picture's height
            Vector2 by = tall ? new Vector2(0.125f, 0.140f) : new Vector2(0.27f, 0.095f);
            by *= Mathf.Lerp(1, 0.6f, two);
            // where one looks ahead the roads are the one thing, and where one asks who sees them, the crowd: it is drawn in and gone
            on *= 1 - Mathf.SmoothStep(0, 1, 1.6f * Mathf.Max(ahead, PersonRoot.Door(Lens.Attention)));
            float depth = seen.z + 0.65f * metre;
            o.Disc = stage.InverseTransformPoint(cam.ScreenToWorldPoint(new Vector3(seen.x + by.x * cam.pixelHeight, seen.y + by.y * cam.pixelHeight, depth)));
            float high = 2 * depth * Mathf.Tan(0.5f * cam.fieldOfView * Mathf.Deg2Rad) / metre;
            o.DiscRadius = high * (tall ? 0.064f : 0.104f) * Mathf.Lerp(1, 0.65f, two);
            wheel.Cake(o.Disc, o.DiscRadius, on * PersonRoot.Came(1.8f, 2.8f), o.Self.Work.tiers, o.Self.Work.Parts, head);
        }

        /// <summary>What they own stands round their river and catches by itself, by day and by night.</summary>
        void Catches(One o, PersonWheel wheel, PersonRiver river, float on)
        {
            Vector3 at = o.Ring;
            float radius = o.RingRadius, there = on * PersonRoot.Came(1.8f, 2.8f);
            // where the roads ahead are looked at, the ring is drawn in and up, out of their way
            float over = PersonRoot.Door(Lens.Future);
            at.y += (PersonRoot.Upright ? 1.25f : 0.55f) * radius * over;
            radius *= Mathf.Lerp(1, 0.55f, over);
            wheel.Stand(at, radius, there, o.Self.Work.tiers, river);
            Light(PersonGlow.Shine, at, 1.5f * radius, GraphStyle.Humans, 0.05f * there, 0.1f);
        }

        /// <summary>
        /// The fourteen things a person can put out, as small lights over the water, each only where its name is written: those in use shine,
        /// and where one asks what may come the few chances that would change most are rings one could fill. A light without a name says nothing.
        /// </summary>
        void Outputs(float dt)
        {
            PersonSelf s = PersonState.Self;
            float seen = PersonRoot.At(0.85f, 0, 0, 0, 1) * (1 - PersonRoot.Two) * PersonRoot.Came(4.4f, 5.6f) * (1 - Mathf.SmoothStep(0, 1, PersonRoot.Near * 1.6f)), all = PersonRoot.Door(Lens.Future);
            if (s == null || seen <= 0.01f || PersonState.Choosing) return;
            for (int i = 0; i < names; i++)
            {
                bool child = PersonState.Net.Outputs[i].id == "kin-care", does = s.Does[i];
                lifted[i] = Mathf.MoveTowards(lifted[i], does ? 1 : 0, dt / 0.5f);
                if (child && lifted[i] > 0.5f) continue;
                bool works = !s.Asleep || PersonState.Net.Outputs[i].asleep, lit = PersonWords.Lit(PersonState.Net.Outputs[i].id, s);
                float beat = 1 + 0.12f * Mathf.Sin(FlowClock.Wrapped * Mathf.PI * 0.5f + i * 1.7f), touched = PersonState.Touched == i ? 1.5f : 1;
                Vector3 at = PersonWords.Light(i);
                bool named = PersonWords.Now != null && PersonWords.Now.Written(i);
                written[i] = Mathf.MoveTowards(written[i], named ? 1 : 0, dt / 0.4f);
                if (written[i] <= 0) continue;
                // on a tall screen the sentence stands over the highest of them
                if (PersonRoot.Upright && all < 0.5f && PersonRoot.Seen(at).y < 300) continue;
                Light(PersonGlow.Point, at, 0.075f, hues[i], 0.95f * written[i] * seen * (lit ? 1 : all) * lifted[i] * beat * touched * (works ? 1 : 0.25f), 0, 0, i);
                Light(PersonGlow.Ring, at, 0.024f, hues[i], 0.70f * written[i] * seen * all * (1 - lifted[i]), 0, 0, i);
            }
        }

        static readonly Color kept = GraphStyle.Humans * 0.62f + new Color(0.34f, 0.34f, 0.34f), haze = new Color(0.30f, 0.42f, 1.0f);

        /// <summary>The air round the river: a river of light is seen in it, softly, and nowhere is it quite black.</summary>
        void Air()
        {
            for (int w = 0; w < 2; w++)
            {
                One o = Two[w];
                if (o.Self == null || o.There <= 0.02f) continue;
                float[] t = o.Self.Work.tiers;
                Color c = GraphStyle.Matter * t[0] + GraphStyle.Life * t[1] + GraphStyle.Humans * t[2];
                float broad = PersonLaw.Breadth(o.Self.Flows), on = o.There * PersonRoot.Came(1.6f, 3.0f) * PersonRoot.At(1, 0.55f, 0.8f, 0.35f, 1);
                for (int k = 0; k < 5; k++) Light(PersonGlow.Shine, o.Head + new Vector3(0, -0.02f, -0.9f + 1.15f * k), 0.35f + 0.62f * broad, c, (k == 1 ? 0.016f : 0.030f) * on * (k == 0 ? 0.5f : 1), -0.2f, 0, k);
            }

            if (Two[0].Self != null) Light(PersonGlow.Shine, Two[0].Shift + new Vector3(0.8f, 0.6f, 5), 9, haze, 0.0065f * PersonRoot.Came(1.2f, 3.0f) * PersonRoot.At(1, 1, 1, 0.5f, 1), 0, 0, 1);
        }

        void Children(float dt)
        {
            PersonSelf s = PersonState.Self ?? Two[0].Self;
            PersonNet.Output o = PersonState.Net?.Out("kin-care");
            // beside the round of somebody's slice nobody else stands: that picture says one thing
            bool has = s != null && o != null && s.Does[o.Index] && PersonState.Beside == null && s.Work.Parts == 0;
            float broad = s != null ? PersonLaw.Breadth(s.Flows) : 1.66f;
            kid = Mathf.MoveTowards(kid, has ? 1 : 0, dt / 0.9f);
            float bright = PersonRoot.At(1.15f, 0.7f, 0.35f, 0.6f, 0.8f) * (PersonState.Choosing ? 0.4f : 1);
            child.Edge = 0.8f;
            // a child stands near enough to be reached by a hand (a tall screen has no room for that: there it stays on the far side of the river);
            // where one looks ahead it would only be half seen behind them
            Vector3 to = PersonRoot.Upright ? new Vector3(broad / 2 + 0.28f, -PersonLaw.Belt, 2.2f) : new Vector3(-1.02f, -PersonLaw.Belt, -0.12f);
            // whoever owns stands on the left bank and has them there
            bool dry = s != null && s.Owns && !PersonRoot.Upright;
            if (dry) to = new Vector3(-(broad / 2 + 1.62f), -PersonLaw.Belt, 0.45f);
            // at night they sleep too; where one looks into the hands or at the sky nobody else stands; and never is half of one at the edge of the picture
            bool room = s != null && !s.Asleep && FrontierState.Lens != Lens.Money && FrontierState.Lens != Lens.Attention && FrontierState.Lens != Lens.Future && (!PersonRoot.Upright || !s.Owns && PersonRoot.Aside < 0.5f && PersonRoot.Seen(to + new Vector3(0.24f, 0.5f, 0)).x < PersonRoot.Width - 6);
            stands = Mathf.MoveTowards(stands, room ? 1 : 0, dt / 0.8f);
            Child = Mathf.SmoothStep(0, 1, kid) * Mathf.SmoothStep(0, 1, stands);
            // it comes and goes by its light and never breaks apart; only when it is as good as black are its facets taken away
            float lit = Mathf.Min(PersonRoot.Came(2.4f, 3.4f), Child);
            child.Shown = lit > 0;
            child.Light = bright * lit * lit;
            child.Here = Mathf.Clamp01(lit / 0.12f);
            child.Place = Child <= 0.01f || child.Place.y != to.y ? to : Vector3.Lerp(child.Place, to, 1 - Mathf.Exp(-5 * dt));
            // turned to the person, the face half toward the viewer
            child.Yaw = PersonRoot.Upright ? 222 : dry ? 118 : 112;
        }

        float kid, stands = 1;

        /// <summary>How much of the child stands there, 0 to 1.</summary>
        public float Child { get; private set; }

        /// <summary>The head of the one who is next in that line, and the place over the head of the one furthest back.</summary>
        public Vector3 Next => waiting[0].At(PersonJoint.Head);

        public Vector3 Last { get; private set; }

        /// <summary>Somebody waits for their place; and for whose of two.</summary>
        public bool Queue => waits[0] > 0.01f;

        /// <summary>For words that must not lie on them: everyone else who stands by, where and how large; false if the i-th is not here just now.</summary>
        internal const int Bystanders = Payers + Waiting + Working;

        internal bool By(int i, out Vector3 at, out float size)
        {
            PersonFigure f = i < Payers ? payers[i] : i < Payers + Waiting ? waiting[i - Payers] : working[i - Payers - Waiting];
            (at, size) = f == null ? (default, 0f) : (f.Place, f.Size);
            return f != null && f.Shown;
        }

        public int Line { get; private set; }

        /// <summary>The head of each who waits; false for one who does not stand there.</summary>
        public bool Waits(int i, out Vector3 head)
        {
            bool there = waits[i] > 0.3f && waiting[i].Shown;
            head = there ? waiting[i].At(PersonJoint.Top) : default;
            return there;
        }

        /// <summary>The head of the child.</summary>
        public Vector3 Small => child.At(PersonJoint.Head);

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
