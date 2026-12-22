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

        const int Lights = 256, Payers = 10, Working = 23;
        internal const int Waiting = 6;

        /// <summary>One of the two who can stand there.</summary>
        public sealed class One
        {
            public PersonSelf Self;
            public PersonFigure Up, Down;

            /// <summary>Where they stand on the ground of both: the middle of their river, metres to the right, and toward the viewer.</summary>
            public Vector3 Shift;

            /// <summary>Whoever owns stands dry on a bank: the left one (-1), or the right one when they stand beside somebody.</summary>
            public float Bank = -1;

            /// <summary>How far they have lain down, 0 to 1; how far a hand is lifted to send something off; how much of them is there.</summary>
            public float Asleep, Sends, There;

            /// <summary>Steps of rarity and what is kept, as they are drawn now.</summary>
            public float Rare, Log;

            public double Keeps => System.Math.Pow(10, Log);
            public bool Fresh = true;

            /// <summary>Whom something else holds on to: the one standing, or lying.</summary>
            public PersonFigure Body => Asleep > 0.5f ? Down : Up;
        }

        public readonly One[] Two = { new One(), new One() };

        /// <summary>One's own hands, which take the place of the first one's body from close by.</summary>
        public PersonHands Mine { get; private set; }

        /// <summary>The cups of scales at the wrists: what keeps others from this place.</summary>
        public PersonMoat Moat { get; private set; }

        /// <summary>What somebody owns stands in the river in their place: for each of the two.</summary>
        readonly PersonWheel[] wheels = new PersonWheel[2];

        PersonFigure child;

        /// <summary>Those the river rises from; those who could stand in this place as well and wait for it; those who work for an owner.</summary>
        readonly PersonFigure[] payers = new PersonFigure[Payers], waiting = new PersonFigure[Waiting], working = new PersonFigure[Working];

        /// <summary>Where those who work stand in their owner's river: across (a part of its breadth) and along, metres; the strands run round them.</summary>
        public readonly Vector4[] Rocks = new Vector4[32];

        readonly float[] acrossWork = new float[Working], alongWork = new float[Working], yawWork = new float[Working];

        readonly Vector4[] at = new Vector4[Lights], hue = new Vector4[Lights], more = new Vector4[Lights];
        int lights;
        Material light;
        static readonly int AtId = Shader.PropertyToID("_PnAt"), HueId = Shader.PropertyToID("_PnHue"), MoreId = Shader.PropertyToID("_PnMore");

        public override void Prepare(GraphContext ctx) { }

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
            child.Speck = 0.0068f;
            child.Wet = false;
            child.From = new Vector3(-0.5f, 0.5f, -0.3f);
            for (int i = 0; i < Payers; i++)
            {
                payers[i] = Someone("Payer", 70 + i, i % 4 == 1 ? PersonPose.Own : PersonPose.Stand);
                payers[i].Left = i % 3 == 0;
            }

            for (int i = 0; i < Waiting; i++) waiting[i] = Someone("Waiting", 40 + i, PersonPose.Stand);
            int most = PersonRoot.Phone ? 14 : Working, n = 0;
            for (int row = 0; row < 4 && n < most; row++)
            {
                int many = row == 0 ? 5 : 6;
                for (int k = 0; k < many && n < most; k++, n++)
                {
                    working[n] = Someone("Working", 60 + n, PersonPose.Work0 + n % 4);
                    working[n].Wet = true;
                    acrossWork[n] = ((k + 0.5f + 0.30f * (row % 2) - 0.15f) / many - 0.5f) * 0.94f;
                    alongWork[n] = (row == 0 ? 1.6f : row == 1 ? 3.3f : row == 2 ? 5.3f : 7.6f) + 0.26f * PersonLaw.Bell(PersonLaw.Chance(n, 71));
                    yawWork[n] = 28 * PersonLaw.Chance(n, 72) - 14;
                }
            }

            PersonNet net = PersonState.Net;
            names = net.Outputs.Count;
            hues = new Color[names];
            for (int i = 0; i < names; i++) hues[i] = Color.Lerp(PersonFieldLayer.Hue(net.Outputs[i]), Color.white, 0.12f);
            lifted = new float[names];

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
            light = new Material(Shader.Find("Why/PnLight"));
            GameObject go = new GameObject("Lights");
            go.transform.SetParent(stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = light;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Now = this;
        }

        PersonFigure Someone(string name, int seed, PersonPose pose)
        {
            PersonFigure f = PersonBodies.Now.Add(name, PersonBodies.Coarse, PersonRoot.Stage);
            f.Stand(pose);
            f.Seed = seed;
            f.Speck = 0.0125f;
            f.Wet = false;
            f.Dusk = true;
            f.Inner = 0;
            return f;
        }

        /// <summary>How many outputs there are, the colour of each, and how far its light has come up.</summary>
        int names;

        Color[] hues;
        float[] lifted;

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
            float breath = 0.003f * Mathf.Sin(FlowClock.Wrapped * Mathf.PI * 0.5f);
            for (int i = 0; i < 2; i++)
            {
                Two[i].Up.Write(breath);
                Two[i].Down.Write(breath);
            }

            child.Write(0.002f * Mathf.Sin(FlowClock.Wrapped * Mathf.PI * 0.6f));
            Air();
            Halos();
            PersonSeen.Now?.Draw(this);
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
            up.Place = o.Shift + (s.Owns ? new Vector3(o.Bank * (broad / 2 + 0.50f), -PersonLaw.Belt, 0.30f) : new Vector3(0, -PersonLaw.Belt, 0));
            up.Yaw = s.Owns ? -26 * o.Bank : 0;
            up.Wet = !s.Owns;
            Vector2 r = PersonLaw.Heart(o.Keeps, PersonState.Net.GoldFrom);
            up.Pool = down.Pool = r.x;
            up.Inner = down.Inner = PersonRoot.Came(2.5f, 3.2f);
            float fall = Mathf.SmoothStep(0, 1, o.Asleep);
            float mine = which == 0 && !s.Owns ? 1 - PersonRoot.Hands * 1.02f : 1;
            up.Here = Mathf.Min(Mathf.Min(there, 1 - fall * 1.3f), mine);
            down.Here = Mathf.Min(Mathf.Min(there, fall * 1.4f - 0.4f), mine);
            up.Light = down.Light = 1.12f * PersonRoot.Ground;
            up.Shown = up.Here > 0;
            down.Shown = down.Here > 0;
            // they lie on the bank, head toward the water and one arm at its edge, further up where the handles are; between two rivers there is room only along it
            bool tall = PersonRoot.Upright && !s.Owns;
            float between = s.Owns ? 0 : which == 0 ? Mathf.SmoothStep(0, 1, PersonRoot.Two) : tall ? 1 : 0, side = s.Owns ? o.Bank : 1;
            down.Yaw = Mathf.Lerp(side < 0 ? -10 : tall ? 22 : 8, 78, between);
            down.Place = o.Shift + Lies(new Vector3(side * (broad / 2 + Mathf.Lerp(tall ? 0.66f : 0.80f, 0.39f, between)), -0.02f, 0.40f + 0.75f * PersonRoot.Door(Lens.Power)), down.Yaw);
            down.Wet = false;
        }

        /// <summary>The place of the sleeping pose so that its middle lies here: it was made with the hip off its own origin.</summary>
        static Vector3 Lies(Vector3 middle, float yaw)
        {
            float a = yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return middle + new Vector3(0.090f * c + 0.282f * s, 0, -0.090f * s + 0.282f * c);
        }

        /// <summary>Metres by which the light in a chest is drawn nearer to the eye than it is: it shines through an arm that is before it, too.</summary>
        const float Through = 0.34f;

        /// <summary>What stays: the light in the chest, and the same light in the hollow of each hand, for half of it. Round the belt the water lifts a ring.</summary>
        void Kept(One o)
        {
            Vector2 r = PersonLaw.Heart(o.Keeps, PersonState.Net.GoldFrom);
            float on = o.There * PersonRoot.Came(2.6f, 3.4f) * PersonRoot.Ground, breath = 1 + 0.03f * Mathf.Sin(FlowClock.Wrapped * Mathf.PI * 0.5f);
            float up = 1 - Mathf.SmoothStep(0, 1, o.Asleep * 2), down = Mathf.SmoothStep(0, 1, o.Asleep * 2 - 1), mine = o == Two[0] ? Mine.On : 0;
            if (mine > 0.01f)
            {
                float lies = PersonLaw.Pool(System.Math.Min(o.Keeps, PersonLaw.BodyHolds) / 2) * 0.36f;
                for (int h = 0; h < 2; h++)
                {
                    Vector3 n = Mine.Up(h);
                    Light(PersonGlow.Palm, Mine.Palm(h) + n * 0.016f, lies, new Color(n.x, n.y, n.z), on * up * mine, 0.05f, 0, 7 + h);
                }

                // where a strand meets a finger there is a drop of light
                PersonRiver river = PersonRiverLayer.Now?.Own;
                for (int i = 0; river != null && i < PersonLaw.Strands; i++)
                {
                    float k = river.Stays(i, out Vector3 tip);
                    if (k > 0.02f) Light(PersonGlow.Shine, tip + new Vector3(0, PersonRiver.Over, 0), 0.011f, kept, 0.40f * k * on * up * mine, 0.02f, 0, i);
                }

                on *= 1 - mine;
            }

            if (up > 0.01f) Light(PersonGlow.Pool, o.Up.At(PersonJoint.Heart), r.x * breath, default, on * up, Through, r.y / Mathf.Max(1e-4f, r.x), 5);
            if (down > 0.01f) Light(PersonGlow.Pool, o.Down.At(PersonJoint.Heart), r.x * breath, default, on * down, 0.17f, r.y / Mathf.Max(1e-4f, r.x), 5);
            if (o.Self.Owns || up <= 0.01f) return;
            float half = PersonLaw.Pool(System.Math.Min(o.Keeps, PersonLaw.BodyHolds) / 2) * 0.36f, body = 1 - mine;
            for (int h = 0; h < 2; h++)
            {
                Vector3 palm = o.Up.At(h == 0 ? PersonJoint.LeftPalm : PersonJoint.RightPalm), n = o.Up.Way(h == 0 ? PersonJoint.LeftNormal : PersonJoint.RightNormal);
                Light(PersonGlow.Palm, palm + n * 0.012f, half, new Color(n.x, n.y, n.z), on * up * 0.9f, 0.03f, 0, 7 + h);
            }

            // rings run out from where the body stands in the water
            Color wet = GraphStyle.Life * 0.45f + GraphStyle.Humans * 0.55f;
            for (int k = 0; k < 2; k++)
            {
                float t = Mathf.Repeat(FlowClock.Wrapped / 4.8f + 0.5f * k, 1), d = Mathf.Lerp(0.020f, 0.105f, t);
                Light(PersonGlow.Wave, o.Shift + new Vector3(0, 0.004f, 0), (0.172f + d) / 0.93f, wet, 0.42f * o.There * up * body * Mathf.Sin(Mathf.PI * t), 0, 0, (0.125f + d) / (0.172f + d));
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
                if (o.Self == null || o.There <= 0.01f || !o.Self.Owns || o.Self.Work.id == "giant-founder") wheels[w].Stand(default, 0, 0);
                if (o.Self == null || o.There <= 0.01f) continue;
                PersonSelf s = o.Self;
                float broad = PersonLaw.Breadth(s.Flows), there = o.There;
                if (w == 0 && power > 0.01f && s.Work.Person) Pay(o, broad, power * there);

                // the easier to replace, the more stand in line
                float want = Mathf.Max(w == 0 ? power : 0, PersonRoot.Two * room) * there;
                if (w == line && want > 0.01f && s.Work.Person && !s.Owns) Wait(o, broad, want, dt);
                if (s.Work.id == "giant-founder") Work(o, broad, there);
                else if (s.Owns) Catches(o, wheels[w], there);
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
                    Light(PersonGlow.Pool, f.At(PersonJoint.Heart), f.Pool, default, 0.5f * f.Light * Mine.On, Through, 0, i);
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
                f.Size = Mathf.Lerp(0.84f, 0.67f + 0.16f * PersonLaw.Chance(i, 81), many) / PersonLaw.Tall;
                f.Place = o.Shift + new Vector3(x, -0.02f, far + many * (0.24f * (i % 2) + 0.16f * PersonLaw.Chance(i, 82)));
                f.Yaw = 180 + 80 * PersonLaw.Chance(i, 83) - 40;
                f.Light = 0.62f * on;
                f.Here = here;
                Vector3 breast = f.Place + new Vector3(0, 0.52f * f.Size * PersonLaw.Tall / 0.84f, -0.05f);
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
            // on a tall screen the sentence stands over the picture: there they stand closer together, not under it
            float apart = PersonRoot.Upright ? Mathf.Min(0.95f, 2.2f / Mathf.Max(1, many - 1)) : 0.95f;
            Line = o == Two[0] ? 0 : 1;
            for (int i = 0; i < Waiting; i++)
            {
                waits[i] = Mathf.MoveTowards(waits[i], i < Mathf.RoundToInt(many) ? 1 : 0, dt / 0.6f);
                float here = waits[i] * on;
                if (here <= 0.01f) continue;
                PersonFigure f = waiting[i];
                f.Shown = true;
                f.Size = 1 + 0.05f * Mathf.Sin(i * 2.3f + 1);
                f.Place = o.Shift + new Vector3(-(broad / 2 + 0.39f) - 0.05f * Mathf.Sin(i * 1.7f), -PersonLaw.Belt, 1.35f + apart * i);
                f.Yaw = 78 + 14 * Mathf.Sin(i * 3.1f);
                f.Light = 0.40f * Mathf.Pow(0.88f, i) * Mathf.Lerp(1, 0.4f, o.Asleep);
                f.Edge = 1.3f;
                f.Here = here;
                if (waits[i] > 0.5f) Last = f.Place + new Vector3(0, PersonLaw.Tall * f.Size + 0.06f, 0);
            }
        }

        /// <summary>Those who work in an owner's river: from every pair of hands a thin way of gold runs to one heart.</summary>
        void Work(One o, float broad, float on)
        {
            Vector3 heart = o.Body.At(PersonJoint.Heart);
            PersonThreads ways = PersonThreads.Now;
            float come = PersonRoot.Came(2.6f, 4.2f) * 1.05f, ahead = PersonRoot.Door(Lens.Future), power = PersonRoot.Door(Lens.Power);
            for (int i = 0; i < Working; i++)
            {
                PersonFigure f = working[i];
                if (f == null) continue;
                // where the river rises from the one who pays, nobody stands behind that place
                float z = alongWork[i], light = Mathf.Lerp(0.62f, 0.16f, ahead) * Mathf.Pow(0.90f, z - 1.6f), stays = 1 - power * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.1f, 2.8f, z));
                Rocks[i] = new Vector4(acrossWork[i] * broad, z, Mathf.Max(0.002f, 0.24f * stays), 0);
                f.Shown = stays > 0.01f;
                if (!f.Shown) continue;
                f.Size = 1 + 0.04f * Mathf.Sin(i * 1.9f);
                f.Place = o.Shift + new Vector3(acrossWork[i] * broad, -PersonLaw.Belt, z);
                f.Yaw = yawWork[i];
                f.Light = light;
                f.Here = on * stays;
                f.Pool = PersonLaw.Pool(42000);
                f.Inner = 0.5f;
                Light(PersonGlow.Pool, f.At(PersonJoint.Heart), PersonLaw.Pool(42000), default, 0.75f * light * on * stays, Through, 0, i);
                Vector3 h = 0.5f * (f.At(PersonJoint.LeftPalm) + f.At(PersonJoint.RightPalm));
                ways?.Way(h, h + new Vector3(0, 0.42f, 0.05f), new Vector3(Mathf.Lerp(h.x, heart.x, 0.66f), 0.55f + 0.03f * z, 0.7f + 0.28f * z), heart, FrontierLaw.Capital, 0.55f * on * stays * (1 - 0.5f * ahead), 0.0017f, PersonLaw.Chance(i, 85), come);
            }

            Rocks[31].w = Working;
            Rocks[31].x = o == Two[0] ? 0 : 1;
        }

        /// <summary>Something they own stands in the water in their place and catches by itself, by day and by night.</summary>
        void Catches(One o, PersonWheel wheel, float on)
        {
            Vector3 at = o.Shift + PersonRiver.Catch, heart = o.Body.At(PersonJoint.Heart);
            wheel.Stand(at, on, Mathf.Clamp01(0.35f + 0.1f * PersonLaw.Stay(o.Self.Share)));
            Light(PersonGlow.Shine, at, 0.30f, GraphStyle.Humans, 0.10f * on, 0.1f);
            float thick = 0.0026f * Mathf.Clamp(Mathf.Sqrt(PersonLaw.Stay(o.Self.Share) / 7f), 0.8f, 2.2f);
            PersonThreads.Now?.Way(at, at + new Vector3(-0.16f, 0.46f, 0.12f), heart + new Vector3(-0.34f * o.Bank, 0.20f, 0.16f), heart, GraphStyle.Humans * 0.9f + new Color(0.08f, 0.08f, 0.08f), 1.0f * on, thick, 0.4f, PersonRoot.Came(2.4f, 3.4f) * 1.05f);
        }

        /// <summary>The fourteen things a person can put out, as small lights over the water: those in use shine, the others are rings one could fill.</summary>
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
                // on a tall screen the sentence stands over the highest of them
                if (PersonRoot.Upright && all < 0.5f && PersonRoot.Seen(at).y < 300) continue;
                Light(PersonGlow.Point, at, 0.075f, hues[i], 0.95f * seen * (lit ? 1 : all) * lifted[i] * beat * touched * (works ? 1 : 0.25f), 0, 0, i);
                Light(PersonGlow.Ring, at, 0.021f, hues[i], 0.46f * seen * all * (1 - lifted[i]), 0, 0, i);
            }
        }

        static readonly (PersonJoint at, float up, float radius, float light, int tier)[] halo =
        {
            (PersonJoint.Head, 0.02f, 0.30f, 0.17f, 2), (PersonJoint.Heart, 0.02f, 0.42f, 0.13f, 1), (PersonJoint.Hip, 0.10f, 0.36f, 0.09f, 1), (PersonJoint.LeftElbow, 0, 0.19f, 0.09f, 2), (PersonJoint.RightElbow, 0, 0.19f, 0.09f, 2),
            (PersonJoint.LeftPalm, 0, 0.17f, 0.12f, 2), (PersonJoint.RightPalm, 0, 0.17f, 0.12f, 2)
        };

        static readonly Color kept = GraphStyle.Humans * 0.62f + new Color(0.34f, 0.34f, 0.34f), haze = new Color(0.30f, 0.42f, 1.0f);

        /// <summary>The air over the water: a river of light is seen in it, softly, and nowhere is it quite black.</summary>
        void Air()
        {
            for (int w = 0; w < 2; w++)
            {
                One o = Two[w];
                if (o.Self == null || o.There <= 0.02f) continue;
                float[] t = o.Self.Work.tiers;
                Color c = GraphStyle.Matter * t[0] + GraphStyle.Life * t[1] + GraphStyle.Humans * t[2];
                float broad = PersonLaw.Breadth(o.Self.Flows), on = o.There * PersonRoot.Came(1.6f, 3.0f) * PersonRoot.At(1, 0.55f, 0.8f, 0.35f, 1);
                for (int k = 0; k < 5; k++) Light(PersonGlow.Shine, o.Shift + new Vector3(0, 0.02f, -0.9f + 1.15f * k), 0.35f + 0.62f * broad, c, 0.034f * on * (k == 0 ? 0.6f : 1), -0.2f, 0, k);
            }

            if (Two[0].Self != null) Light(PersonGlow.Shine, Two[0].Shift + new Vector3(0.8f, 0.6f, 5), 9, haze, 0.0065f * PersonRoot.Came(1.2f, 3.0f) * PersonRoot.At(1, 1, 1, 0.5f, 1), 0, 0, 1);
        }

        /// <summary>The soft light round whoever is there: it lies behind them, so that it is seen only beside their edge.</summary>
        void Halos()
        {
            for (int i = 0; i < 2; i++)
            {
                Halo(Two[i].Up, halo.Length, 1);
                Halo(Two[i].Down, 3, 1);
            }

            Halo(child, 3, 0.9f);
            foreach (PersonFigure f in payers) Halo(f, 2, 1.0f);
            foreach (PersonFigure f in waiting) Halo(f, 3, 1.1f);
            foreach (PersonFigure f in working)
            {
                if (f != null) Halo(f, 2, 1.0f);
            }
        }

        void Halo(PersonFigure f, int parts, float on)
        {
            if (!f.Shown || f.Here <= 0.02f || f.Light <= 0.02f) return;
            on *= f.Light * f.Here * f.Here;
            for (int k = 0; k < parts; k++)
            {
                (PersonJoint joint, float up, float radius, float light, int tier) = halo[k];
                float size = f.Net == PersonBodies.Child ? 0.72f : f.Size;
                Light(PersonGlow.Shine, f.At(joint) + new Vector3(0, up * size, 0), radius * size, tier == 0 ? GraphStyle.Matter : tier == 1 ? GraphStyle.Life : GraphStyle.Humans, light * on * (f.Wet && joint == PersonJoint.Hip ? 0.6f : 1));
            }

            if (f.Wet || parts < 2) return;
            // whoever stands on dry ground has light round the legs too
            Vector3 foot = 0.5f * (f.At(PersonJoint.LeftFoot) + f.At(PersonJoint.RightFoot)), hip = f.At(PersonJoint.Hip);
            float legs = f.Net == PersonBodies.Child ? 0.72f : f.Size;
            if (f.Net != PersonBodies.Middle || f.Pose[0] != (int)PersonPose.Asleep) Light(PersonGlow.Shine, Vector3.Lerp(foot, hip, 0.38f), 0.34f * legs, GraphStyle.Matter, 0.10f * on);
        }

        void Children(float dt)
        {
            PersonSelf s = PersonState.Self ?? Two[0].Self;
            PersonNet.Output o = PersonState.Net?.Out("kin-care");
            bool has = s != null && o != null && s.Does[o.Index] && PersonState.Beside == null;
            float broad = s != null ? PersonLaw.Breadth(s.Flows) : 1.66f;
            kid = Mathf.MoveTowards(kid, has ? 1 : 0, dt / 0.9f);
            child.Light = PersonRoot.At(1.15f, 0.7f, 0.35f, 0.6f, 0.8f) * (PersonState.Choosing ? 0.4f : 1);
            child.Edge = 0.8f;
            Vector3 to = PersonRoot.Upright ? new Vector3(broad / 2 + 0.28f, -PersonLaw.Belt, 2.2f) : new Vector3(broad / 2 + 0.72f + 0.12f * Mathf.Max(0, broad - 2), -PersonLaw.Belt, 2.3f);
            // whoever owns stands on the left bank and has them there
            bool dry = s != null && s.Owns && !PersonRoot.Upright;
            if (dry) to = new Vector3(-(broad / 2 + 1.62f), -PersonLaw.Belt, 0.45f);
            // at night they sleep too; where one looks into the hands or at the sky nobody else stands; and never is half of one at the edge of the picture
            bool room = s != null && !s.Asleep && FrontierState.Lens != Lens.Money && FrontierState.Lens != Lens.Attention && (!PersonRoot.Upright || !s.Owns && PersonRoot.Aside < 0.5f && PersonRoot.Seen(to + new Vector3(0.24f, 0.5f, 0)).x < PersonRoot.Width - 6);
            stands = Mathf.MoveTowards(stands, room ? 1 : 0, dt / 0.8f);
            Child = Mathf.SmoothStep(0, 1, kid) * Mathf.SmoothStep(0, 1, stands);
            child.Shown = Child > 0;
            child.Here = Mathf.Min(PersonRoot.Came(2.4f, 3.4f), Child);
            child.Place = Child <= 0.01f || child.Place.y != to.y ? to : Vector3.Lerp(child.Place, to, 1 - Mathf.Exp(-5 * dt));
            child.Yaw = PersonRoot.Upright ? 222 : dry ? 118 : 212;
        }

        float kid, stands = 1;

        /// <summary>How much of the child stands there, 0 to 1.</summary>
        public float Child { get; private set; }

        /// <summary>The head of the one who is next in that line, and the place over the head of the one furthest back.</summary>
        public Vector3 Next => waiting[0].At(PersonJoint.Head);

        public Vector3 Last { get; private set; }

        /// <summary>Somebody waits for their place; and for whose of two.</summary>
        public bool Queue => waits[0] > 0.01f;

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
