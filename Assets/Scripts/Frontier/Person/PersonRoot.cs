using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The stage somebody stands on: a space in metres of their own, over the crown of their work on the Tree. It opens when a kind of work is
    /// picked (<see cref="PersonState.Kind"/>): the camera falls to the crown, the Tree draws back behind them, and out of its limb, longer
    /// every moment, runs the river. It moves the camera while it is open: the doors, one way in, a slow look round. Main thread.
    /// </summary>
    public sealed class PersonRoot : GraphLayer
    {
        public override int Order => 82;

        public override IEnumerable<string> RequiredTexts => new[] { PersonNet.Path, PersonNet.WordsPath };

        /// <summary>The stage: metres, x to the person's right, y up from the water, z upstream, where they look.</summary>
        public static Transform Stage { get; private set; }

        /// <summary>How much of somebody is there, 0 (the Tree alone) to 1: whatever else writes on the Tree steps back for it.</summary>
        public static float Open { get; private set; }

        /// <summary>Seconds since they were opened, or since they began to leave (<see cref="Leaving"/>).</summary>
        public static float Since { get; private set; }

        public static bool Leaving { get; private set; }

        /// <summary>What the shaders read as _PnShow: light, the first and the last metre of the river's table, 1 on a phone.</summary>
        public static Vector4 Show { get; private set; }

        /// <summary>How far each door is open, by the number of its <see cref="Lens"/>; they add up to 1.</summary>
        static readonly float[] doors = { 1, 0, 0, 0, 0 };

        /// <summary>How near one is: 0 the first glance, 1 over the shoulder, 2 the hollow of one's own hand.</summary>
        public static float Near { get; private set; }

        /// <summary>How far the panel of the viewer's own numbers has pushed them aside, 0 to 1.</summary>
        public static float Aside => aside;

        /// <summary>How far somebody else has come to stand beside them, 0 to 1.</summary>
        public static float Two { get; private set; }

        /// <summary>The camera as it stands, in metres of the stage.</summary>
        public static Vector3 Eye { get; private set; }

        /// <summary>Pixels a metre covers at a place of the stage.</summary>
        public static float PixelsPerMetre(Vector3 metres)
        {
            GraphRoot root = GraphRoot.Instance;
            return root == null || Stage == null ? 100 : root.Rig.PixelsPerUnit(Stage.TransformPoint(metres)) * Stage.lossyScale.x;
        }

        public static bool Upright => ChainRoot.Upright;
        public static bool Phone => SystemInfo.deviceType == DeviceType.Handheld;

        /// <summary>
        /// A value that is another one at each door, as they are open now. The first two are the ends of one zoom, from the first glance to
        /// their shoulder: between them it is how near one has come that counts, by the wheel as by the door.
        /// </summary>
        public static float At(float people, float money, float power, float seen, float ahead) =>
            Mathf.Lerp(people, money, Near) * (doors[0] + doors[1]) + power * doors[2] + seen * doors[3] + ahead * doors[4];

        public static float Door(Lens lens) => doors[(int)lens];

        /// <summary>0 before a moment of the way in, 1 after another, soft between; on the way out everything goes at once.</summary>
        public static float Came(float from, float to) => (Leaving ? 1 - Mathf.SmoothStep(0, 1, Since / 0.9f) : 1) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, Leaving ? leftAt : Since));

        /// <summary>The last metre of the river that is drawn, and the way it takes there.</summary>
        public static float Length => 15.5f;

        const float FirstMetre = -4.2f;

        /// <summary>How many steps of ten one has climbed into the sky of those who are seen: 0 the ground, 1 a thousand followers, 5 ten million.</summary>
        public static float Climb => Mathf.Floor(climb) + Mathf.SmoothStep(0, 1, climb - Mathf.Floor(climb));

        /// <summary>How much of its light the ground keeps while one is up there: on a tall screen it lies under the row of doors then.</summary>
        public static float Ground => Upright ? Mathf.Lerp(1, 0.22f, Mathf.Clamp01(Climb)) : 1;

        public const int Steps = 5;

        static float leftAt, drawn, turn, tilt, idle, flight = 1, seconds = 1.6f, moved, climb, climbBy;
        static int climbTo;
        static Lens door;
        static CameraPose from, now;
        static bool open;
        static float nearTo, nudge, aside, middle;

        PersonNet net;
        Transform graph;

        public override void Prepare(GraphContext ctx)
        {
            string web = ctx.Text(PersonNet.Path), words = ctx.Text(PersonNet.WordsPath);
            if (web != null && words != null) net = PersonNet.Load(web, words);
        }

        public override void Upload(GraphContext ctx)
        {
            PersonState.Reset();
            Open = Since = leftAt = drawn = turn = tilt = Near = nearTo = Two = climb = climbBy = aside = middle = swung = 0;
            bright = 1;
            climbTo = 0;
            Leaving = open = false;
            again = instead = from_ = beforeMe = null;
            mine = null;
            told = -1;
            flight = 1;
            for (int i = 0; i < 5; i++) doors[i] = i == 0 ? 1 : 0;
            if (net == null || !ChainRoot.Ready) return;
            graph = ChainRoot.Transform.parent;
            GameObject go = new GameObject("Person");
            go.transform.SetParent(graph, false);
            go.SetActive(false);
            Stage = go.transform;
            PersonState.Net = net;
            net.Join(ChainField.Now);
            PersonState.Opened += Began;
            ChainState.BodyLight.Add(Bright);
            ChainState.StreamLight.Add(Bright);
            FrontierState.PickedChanged += Picked;
            FrontierState.LensChanged += Asked;
            FrontierMode.Changed += Asks;
            FrontierShots.Setting("person", v => Shot(v, false));
            FrontierShots.Setting("two", v => Shot(v, true));
            FrontierShots.Setting("bank", v => PersonState.Pull(PersonState.Self, Number(v)));
            FrontierShots.Setting("rare", v => PersonState.Close(PersonState.Self, Number(v)));
            FrontierShots.Setting("asleep", v => PersonState.Sleep(PersonState.Self, v != "0"));
            FrontierShots.Setting("post", v => PersonState.Post());
            FrontierShots.Setting("choose", v => PersonState.Choose(v != "0", v == "beside"));
            FrontierShots.Setting("hands", v => nearTo = Number(v));
            FrontierShots.Setting("turned", v => turn = Number(v));
            FrontierShots.Setting("climb", v => ClimbTo((int)Number(v)));
            FrontierShots.Setting("output", v =>
            {
                string[] p = v.Split(':');
                if (net.Out(p[0]) is PersonNet.Output o) PersonState.Output(o.Index, p.Length < 2 || p[1] != "0");
            });
            FrontierShots.Setting("door", v =>
            {
                if (Enum.TryParse(v, true, out Lens lens)) FrontierState.Lens = lens;
            });
        }

        static float Number(string v) => float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : 0;

        static void Shot(string id, bool beside)
        {
            PersonNet.Work w = PersonState.Net?.Find(id);
            if (beside) PersonState.Stand(w);
            else if (w != null) FrontierState.Picked = PickOf(w);
            else FrontierState.Picked = null;
        }

        // ---------------------------------------------------------------- who is meant

        /// <summary>What opens somebody who does this work.</summary>
        public static Pick PickOf(PersonNet.Work w) => new Pick { Kind = PersonState.Kind, Name = w.Title, Data = w };

        /// <summary>What opens one of the map, or the viewer, in the river of the work they do.</summary>
        static Pick PickOf(PersonSelf s) => s.Own == null ? PickOf(s.Work) : new Pick { Kind = PersonState.Kind, Name = PersonWords.NameOf(s), Data = s };

        /// <summary>Whoever stands there now, doing another work: for that nobody knows their pay, so it is what this work brings.</summary>
        public static Pick Does(PersonNet.Work w)
        {
            PersonSelf s = PersonState.Self;
            if (s?.Own == null) return PickOf(w);
            if (s.You) chose = w;
            FrontierPerson f = s.You ? Viewer() ?? s.Own : new FrontierPerson { Zone = s.Own.Zone, Age = s.Own.Age, Woman = s.Own.Woman, Wealth = s.Own.Wealth, Followers = s.Own.Followers, Work = s.Own.Work };
            return PickOf(new PersonSelf(PersonState.Net, w, f, s.You));
        }

        /// <summary>One of the map in the river of the kind of work nearest to theirs. Whoever has none lives from what they own, if that is something; else null.</summary>
        static PersonSelf SelfOf(FrontierPerson f, bool you)
        {
            PersonNet net = PersonState.Net;
            FrontierLand land = FrontierRoot.Land;
            if (net == null || land == null || f == null) return null;
            string stands = f.Work == Work.Farming ? "farming" : f.Work == Work.Making ? "making" : f.Work == Work.Serving ? "serving" : f.Work == Work.Knowing ? "knowing" : null, zone = land.Zones[f.Zone].id;
            // whoever is old, or owns so much that it brings far more than their work, lives from that
            bool rests = !f.Child && f.Wealth > 1000 && (stands == null || you && net.Of("share-saver").share * f.Wealth > 2 * f.Income);
            PersonNet.Work w = you && chose != null ? chose : rests ? net.Of("share-saver") : stands != null || you ? net.Nearest(you ? null : stands, zone, f.Income) : null;
            return w == null ? null : new PersonSelf(net, w, f, you);
        }

        /// <summary>The viewer as they said they are, or null while they have not placed themselves. Pay they did not name follows from what they own, until they choose a work.</summary>
        static FrontierPerson Viewer()
        {
            FrontierLand land = FrontierRoot.Land;
            if (FrontierYou.Zone < 0 || land == null) return null;
            int age = Mathf.RoundToInt(FrontierYou.Age);
            return new FrontierPerson
            {
                Zone = FrontierYou.Zone, Age = age, Wealth = FrontierYou.Wealth, Followers = FrontierYou.Followers, Income = FrontierYou.Income ?? (chose != null ? 0 : FrontierYou.IncomeOr(land)),
                Work = age >= 66 ? Work.Retired : age < 18 ? Work.School : Work.Knowing
            };
        }

        /// <summary>The work the viewer chose for themselves, or null: the one nearest to their pay.</summary>
        static PersonNet.Work chose;

        /// <summary>The viewer stands in their own river.</summary>
        public static bool Mine => PersonState.Self != null && PersonState.Self.You;

        /// <summary>To the viewer's own river.</summary>
        public static void ToMine()
        {
            PersonSelf s = SelfOf(Viewer(), true);
            if (s != null) FrontierState.Picked = PickOf(s);
        }

        void Picked(Pick pick)
        {
            if (pick != null && pick.Kind == PersonState.Kind)
            {
                // looked up on the map: they have no place there
                if (FrontierMode.Now != Mode.Why) FrontierMode.Now = Mode.Why;
                if (pick.Data is PersonSelf s) PersonState.Open(s);
                else if (pick.Data is PersonNet.Work w && (PersonState.Self?.Work != w || PersonState.Self.Own != null)) PersonState.Open(w);
            }
            else if (pick == null && open && PersonState.Self != null && Stays())
            {
                PersonState.Choose(false);
                (again, instead) = (PickOf(PersonState.Self), null);
            }
            else if (pick == null && open && crown != null && Escape) (again, instead) = (CrownPick, null);
            else if (FrontierMode.Now == Mode.Why && pick?.Data is FrontierPerson f && SelfOf(f, pick.Kind == "you") is PersonSelf own) (again, instead) = (PickOf(own), pick);
            else PersonState.Close();
        }

        /// <summary>
        /// Nothing is picked any more, and yet they stay: a click on nothing leaves everything as it is, and Escape closes first what was
        /// opened last, the field one chooses from, the panel of the viewer's own numbers, the one beside them. From them alone it leads
        /// back to the crown they work in.
        /// </summary>
        static bool Stays()
        {
            if (PersonState.Choosing || Mine && FrontierState.Placing) return true;
            if (Escape && PersonState.Beside != null)
            {
                PersonState.Stand(null);
                return true;
            }

            Mouse mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasReleasedThisFrame && !HudKit.PointerOverUi();
        }

        static bool Escape => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        /// <summary>What is to be picked in the next frame, and in place of what.</summary>
        static Pick again, instead;

        /// <summary>Whoever was picked on the map stands in the river when one asks why. Asked where, they are picked there again.</summary>
        void Asks(Mode mode)
        {
            Pick p = FrontierState.Picked;
            if (mode == Mode.Why)
            {
                if (!(p?.Data is FrontierPerson f) || !(SelfOf(p.Kind == "you" ? Viewer() ?? f : f, p.Kind == "you") is PersonSelf own)) return;
                FrontierState.Picked = PickOf(own);
                from_ = p;
            }
            else if (p != null && p.Kind == PersonState.Kind)
            {
                // back to the one of the map who stood here; a kind of work has nobody there
                bool me = Mine;
                FrontierState.Picked = mode != Mode.Where ? null : me ? FrontierState.You : PersonState.Self?.Own != null ? from_ : null;
                // who placed themselves in the river first is put on the map now
                if (me && mode == Mode.Where && FrontierState.You == null) FrontierState.Placing = true;
            }
        }

        /// <summary>The one of the map who was looked at when one asked why; whoever stood there before the viewer did.</summary>
        static Pick from_, beforeMe;

        /// <summary>The numbers of the viewer that were heard last, and what was made of them.</summary>
        static int told = -1;

        static FrontierPerson mine;

        /// <summary>The viewer places themselves, or turns a dial: their own river follows. Whoever looked in and touched nothing is gone again.</summary>
        static void Hear()
        {
            if (told == FrontierYou.Version) return;
            told = FrontierYou.Version;
            mine = Viewer();
            if (mine == null)
            {
                chose = null;
                if (Mine) FrontierState.Picked = beforeMe;
                return;
            }

            if (!Mine)
            {
                // only while they are at it: the numbers may have been set on the map long ago
                if (!FrontierState.Placing) return;
                beforeMe = PersonState.Self != null ? FrontierState.Picked : null;
                ToMine();
                return;
            }

            // while a dial is turned they keep their work until another one is clearly nearer to their pay, or they begin to live from what they own
            PersonSelf to = SelfOf(mine, true);
            string zone = FrontierRoot.Land.Zones[mine.Zone].id;
            if (to == null || to.Work == PersonState.Self.Work || to.Saver == PersonState.Self.Saver && PersonNet.Off(to.Work, zone, mine.Income) > PersonNet.Off(PersonState.Self.Work, zone, mine.Income) - 0.15) PersonState.Renew(mine);
            else FrontierState.Picked = PickOf(to);
        }

        static void Asked(Lens lens)
        {
            if (!open) return;
            Go(lens, 1.6f);
        }

        /// <summary>Goes to a door: its own view, as it was drawn.</summary>
        static void Go(Lens lens, float s)
        {
            door = lens;
            turn = tilt = nudge = climbBy = 0;
            climbTo = 0;
            nearTo = lens == Lens.Money ? 1 : 0;
            Fly(s);
        }

        static void Fly(float s)
        {
            from = now;
            flight = 0;
            seconds = s;
        }

        void Began()
        {
            bool there = PersonState.Self != null;
            if (there && !open)
            {
                // somebody comes: whatever else was told on the Tree is over
                open = true;
                ChainScene.Begin(Scene.None);
                bool again = Leaving && Open > 0.02f;
                Leaving = false;
                // coming from the lands the Tree itself is there first
                Since = again ? leftAt : FrontierMode.Shown(Mode.Why) < 0.6f ? -2.2f : 0;
                door = FrontierState.Lens = Lens.People;
                turn = tilt = nudge = Near = nearTo = climb = climbBy = 0;
                climbTo = 0;
                for (int i = 0; i < 5; i++) doors[i] = i == 0 ? 1 : 0;
                Crowns();
                if (FrontierState.Year != FrontierState.Today) FrontierState.Year = FrontierState.Today;
                CameraRig rig = GraphRoot.Instance.Rig;
                if (!again) before = FrontierMode.Shown(Mode.Why) > 0.9f && !rig.Flying && rig.Pose.Distance > 0.5f * ChainRoot.Opening().Distance ? rig.Pose : ChainRoot.Opening();
                Stage.localPosition = Home();
                Stage.localRotation = Quaternion.identity;
                Stage.localScale = Vector3.one * (Upright ? 0.42f : 0.30f) / PersonLaw.Tall;
                now = rig.Pose;
                Fly(1.45f);
            }
            else if (there)
            {
                // the same place, another kind of work: the river comes out of another crown
                Crowns();
            }
            else if (open)
            {
                open = false;
                Leaving = true;
                leftAt = Since;
                Since = 0;
                if (FrontierMode.Now == Mode.Why) GraphRoot.Instance.Rig.FlyTo(before, 1.6f);
                // the place the camera had is on their stage: the Tree itself is seen from where it always is
                else FrontierMode.Forget(Mode.Why);
            }
        }

        /// <summary>Where the camera stood before they came: one goes back there.</summary>
        static CameraPose before;

        /// <summary>The crown of their work on the Tree, or null: their river comes out of the dark. Whoever stands beside them has another.</summary>
        static ChainNet.Node crown, other;

        /// <summary>The crown the river of the one comes from (0), or of the one beside them (1).</summary>
        public static ChainNet.Node Crown(int which = 0) => which == 0 ? crown : other;

        /// <summary>What leads to the crown they work in, or null.</summary>
        public static Pick CrownPick => crown == null ? null : ChainLayer.PickOf(crown);

        static void Crowns()
        {
            crown = ChainState.Net.Of(PersonState.Self.Work.at);
            if (PersonState.Beside != null) other = ChainState.Net.Of(PersonState.Beside.Work.at);
        }

        /// <summary>Where the stage lies in the space of the graph: over the crown of their work.</summary>
        static Vector3 Home()
        {
            Transform graph = ChainRoot.Transform.parent;
            return graph.InverseTransformPoint(ChainRoot.Still(Hung()));
        }

        /// <summary>The nearer one comes the more this is 1: the body gives way to one's own hands. Whoever stands dry has none in the water.</summary>
        public static float Hands => PersonState.Self != null && PersonState.Self.Owns ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.30f, 0.85f, Near)) * (1 - Two);

        /// <summary>The middle of the sky of those who are seen, metres to the right, and half of the breadth that is seen of it from the ground.</summary>
        public static float SkyAt { get; private set; }

        public static float SkyWide => (Upright ? tall : wide)[4].Distance * (Upright ? Mathf.Max(1, 0.5625f / GraphRoot.Instance.Rig.Cam.aspect) : 1) * Mathf.Tan(22.5f * Mathf.Deg2Rad) * GraphRoot.Instance.Rig.Cam.aspect;

        /// <summary>To a step of the sky, by the wheel, a drag or a word of its scale. Beyond the last one lies the cloud of fame, which hangs over the lands.</summary>
        public static void ClimbTo(int step)
        {
            if (step > Steps && climbTo == Steps)
            {
                FrontierMode.Now = Mode.Where;
                return;
            }

            climbTo = Mathf.Clamp(step, 0, Steps);
            climbBy = 0;
            idle = 0;
        }

        // ---------------------------------------------------------------- the camera

        struct Look
        {
            public Vector3 At;
            public float Distance, Pitch, Yaw;

            public Look(float x, float y, float z, float distance, float pitch, float yaw)
            {
                At = new Vector3(x, y, z);
                Distance = distance;
                Pitch = pitch;
                Yaw = yaw;
            }

            public static Look Mix(Look a, Look b, float t) => new Look
            {
                At = Vector3.Lerp(a.At, b.At, t), Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t), Yaw = Mathf.Lerp(a.Yaw, b.Yaw, t), Distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(a.Distance), Mathf.Log(b.Distance), t))
            };
        }

        static readonly Look[] wide =
        {
            new Look(0.54f, 0.64f, 0.83f, 3.84f, 10.6f, -23), new Look(0.13f, 0.17f, 0.85f, 1.26f, 14.5f, 0), new Look(0.32f, 0.03f, 0.505f, 0.41f, 52.7f, 13.2f),
            new Look(0, 0, 1.72f, 4.8f, 35, 0), new Look(3.45f, 3.32f, -0.37f, 9.13f, -7, -1.1f), new Look(0.40f, 0.55f, 1.22f, 3.40f, 19, -41), new Look(0.45f, 0.67f, 0, 5.63f, 12, 0)
        };

        static readonly Look[] tall =
        {
            new Look(0.18f, 0.26f, 0.86f, 5.56f, 22, -13.6f), new Look(0.13f, 0.22f, 0.85f, 1.9f, 20, 0), new Look(0.32f, 0.03f, 0.54f, 0.55f, 52.7f, 13.2f),
            new Look(0, -0.33f, 1.49f, 6.9f, 35, 0), new Look(1.0f, 2.55f, -0.37f, 13.2f, -5, -1.1f), new Look(0.24f, 0.30f, 1.14f, 6.2f, 12, -46), new Look(0.0f, 0.6f, 0, 7.5f, 14, 0)
        };

        /// <summary>How far they have lain down beside the river, 0 to 1; whoever owns sleeps where they stand.</summary>
        static float Sleeps => PersonCast.Now == null || PersonState.Self == null || PersonState.Self.Owns ? 0 : Mathf.SmoothStep(0, 1, PersonCast.Now.Two[0].Asleep);

        /// <summary>A screen longer than those these views were made for shows more above and below, not less at the sides.</summary>
        static float Longer => Upright ? Mathf.Max(1, 0.5625f / GraphRoot.Instance.Rig.Cam.aspect) : 1;

        /// <summary>How high a screen held upright is, in units of the interface.</summary>
        internal static float High => 720 / GraphRoot.Instance.Rig.Cam.aspect;

        /// <summary>At Power two lines for the thumb lie over the foot of a tall screen: how high one looks from so far off when feet stand right over them.</summary>
        static float Feet(float from, float z, float pitch)
        {
            float t = 0.4142f * (1 - 954 / High), s = Mathf.Sin(pitch * Mathf.Deg2Rad), c = Mathf.Cos(pitch * Mathf.Deg2Rad);
            return (t * (from - z * c) - z * s) / (c - t * s) - PersonLaw.Belt;
        }

        /// <summary>Of two: how far each stands from the middle of the ground they share, and where the dry strip between their rivers is, metres.</summary>
        static void Apart(out float first, out float second, out float between)
        {
            PersonSelf one = PersonState.Self, two = PersonState.Beside;
            float a = PersonLaw.Breadth(one.Flows), b = PersonLaw.Breadth(two.Flows), all = a + b + 0.45f;
            first = one.Owns ? 0.5f * all + 0.5f : 0.5f * (all - a);
            second = two.Owns ? 0.5f * all + 0.5f : 0.5f * (all - b);
            between = 0.5f * (a - b);
        }

        /// <summary>The dry strip between the rivers of two, metres to the right.</summary>
        internal static float Between
        {
            get
            {
                if (PersonState.Self == null || PersonState.Beside == null) return 0;
                Apart(out _, out _, out float x);
                return x;
            }
        }

        /// <summary>The view asked for: the door, how near, and what a hand has turned.</summary>
        static Look Wanted()
        {
            Look[] of = Upright ? tall : wide;
            Look l;
            if (PersonState.Beside != null)
            {
                // whatever one asks, both stay in the picture; the handles are on whoever was touched
                Apart(out float a, out float b, out _);
                float apart = a + b;
                if (door == Lens.Future)
                {
                    // from the side, the more the further apart they stand: the years of each lie open at their right
                    float large = Mathf.InverseLerp(2.3f, 5.9f, apart), mid = 0.5f * (b - a) + 0.42f;
                    l = Upright ? new Look(mid, 0.45f, 0.25f, Mathf.Max(6.22f + 1.42f * apart, 1.42f + 2.76f * apart), 14, Mathf.Lerp(-28, -25, large)) : new Look(mid, 0.52f, 0.25f, Mathf.Max(6, Mathf.Lerp(1.32f, 1.42f, large) * apart), 12, Mathf.Lerp(-30, -38, large));
                }
                else
                {
                    l = of[6];
                    l.At.x = 0.5f * (b - a);
                    l.Distance = Upright ? Mathf.Max(door == Lens.Power ? 8.7f : l.Distance, 2.32f * apart + 2.4f) : Mathf.Max(l.Distance, 1.14f * apart);
                    if (Upright && door == Lens.Power) l.At.y = Mathf.Min(l.At.y, Feet(l.Distance * Longer, l.At.z + 0.7f, l.Pitch));
                }
            }
            else
            {
                PersonSelf s = PersonState.Self;
                float broad = PersonLaw.Breadth(s?.Flows ?? 1e6), dry = s != null && s.Owns ? -(broad / 2 + 0.5f) : 0, large = Mathf.InverseLerp(1.2f, 4.1f, broad);
                switch (door)
                {
                    case Lens.Power:
                        l = of[3];
                        l.Distance += 0.55f * Mathf.Max(0, broad - 2.4f);
                        if (Upright && s != null && s.Owns)
                        {
                            // on a tall screen the river alone fills the breadth: from further off and to the side whoever owns stands in the picture with it, and whoever pays;
                            // they, and the ring over them, have the room between the words at the head and the lines for the thumb
                            float off = Mathf.InverseLerp(0.98f, 2.57f, -dry), z = Mathf.Lerp(1.45f, 1.3f, off), body = PersonLaw.Points(s.Keeps) >= 60 ? 3.2f : 1.72f;
                            float far = Mathf.Max(Longer * Mathf.Lerp(8.8f, 10.8f, off), body / (0.8284f * Mathf.Max(0.2f, 1 - 970 / High)) + 1.1f);
                            l = new Look(dry + 0.2723f * GraphRoot.Instance.Rig.Cam.aspect * (far - 1.25f), Feet(far, z, 30), z, far / Longer, 30, 0);
                        }
                        else if (Upright) l.At.x += (0.85f + Mathf.Max(0, broad / 2 - 0.83f)) * Sleeps;
                        // the owner of a giant has a ring over them as broad as a room: all of it is in the picture
                        else if (s != null && s.Owns) l.At.x -= 0.55f * large;
                        break;
                    case Lens.Attention:
                        l = of[4];
                        float c = Climb, up = Mathf.Clamp01(c);
                        if (c > 0) l = Look.Mix(l, new Look(Upright ? 0.9f : 1.75f, PersonLaw.Height(100 * Mathf.Pow(10, c)) + 0.12f, 0, Upright ? 7.4f : 4.6f, -3, -1.1f), up);
                        l.At.x += 0.8f * dry + (Upright ? 0 : 1.1f * Sleeps);
                        SkyAt = of[4].At.x + 0.8f * dry + (Upright ? 0 : 1.1f * Sleeps);
                        break;
                    case Lens.Future:
                        l = of[5];
                        // whoever sleeps lies nearer to the eye than they stand: from further off nothing of them is under the doors
                        if (!Upright) l = Look.Mix(l, new Look(0.50f, 0.42f, 1.15f, 4.6f, 9, -58), Sleeps);
                        l.At.x += 0.8f * dry;
                        l.Distance += 0.35f * Mathf.Max(0, broad - 2);
                        break;
                    default:
                        Look first = of[0], over = of[1];
                        first.Distance += Upright ? 1.2f * Mathf.Max(0, broad - 1.75f) : 0.30f * Mathf.Max(0, broad - 2);
                        if (s != null && s.Owns)
                        {
                            // whoever stands dry beside it stands at the left of the picture, and what they own is before them; on a tall screen it is just as broad as the two
                            float edge = dry - Mathf.Lerp(0.45f, 0.86f, large);
                            first = Upright ? new Look(0.5f * (edge + 0.40f), Mathf.Lerp(-0.02f, 0.53f, large), 0.83f, Mathf.Max(6.2f, 2.35f * (0.40f - edge)), 20, -13.6f)
                                : new Look(dry + Mathf.Lerp(0.80f, 1.62f, large), Mathf.Lerp(0.64f, 0.82f, large), Mathf.Lerp(0.83f, 1.3f, large), Mathf.Lerp(3.9f, 5.7f, large), 10.6f, -23);
                            over = Upright ? new Look(dry + 0.5f * Mathf.Min(-dry, 1.7f) - Mathf.Lerp(0.06f, 0.13f, Mathf.InverseLerp(1, 1.7f, -dry)), Mathf.Lerp(0.15f, 0.36f, large), 0.5f, first.Distance * Mathf.Lerp(0.67f, 0.92f, large), 17, -14)
                                : new Look(dry + Mathf.Lerp(0.55f, 1.12f, large), 0.28f, Mathf.Lerp(0.55f, 1.4f, large), Mathf.Lerp(2.1f, 4.4f, large), 14, -14);
                        }

                        // on a tall screen whoever sleeps beside the river must be moved into the picture
                        else if (Upright) first.At.x += (0.76f + Mathf.Max(0, broad / 2 - 0.83f)) * Sleeps;

                        l = Near <= 1 ? Look.Mix(first, over, Near) : Look.Mix(over, of[2], Near - 1);
                        break;
                }
            }

            l.Distance *= Longer * Mathf.Exp(nudge);
            float drift = Mathf.SmoothStep(0, 1, (idle - 6) / 8) * 2 * Mathf.Sin((idle - 6) * Mathf.PI * 2 / 40);
            l.Yaw += turn + drift;
            l.Pitch = Mathf.Clamp(l.Pitch + tilt, door == Lens.Attention ? -12 : 4, Near > 1.2f ? 60 : 44);
            if (aside > 0)
            {
                // while the viewer places themselves the panel takes the right edge, on a screen held upright the lower half: they stand in the middle of the rest
                float part = Mathf.SmoothStep(0, 1, aside) * 2 * Mathf.Tan(0.5f * 45 * Mathf.Deg2Rad) * l.Distance;
                l.At += Quaternion.Euler(l.Pitch, l.Yaw, 0) * (Upright ? new Vector3(-0.032f * part, -0.205f * part, 0) : new Vector3(190 * LabelSystem.UiScale / Screen.height * part, 0, 0));
            }

            return l;
        }

        static CameraPose PoseOf(Look l) => new CameraPose { Target = Stage.TransformPoint(l.At), Distance = l.Distance * Stage.lossyScale.x, Pitch = l.Pitch, Yaw = l.Yaw };

        /// <summary>The place at this height, in the plane of the one who stands there, that is seen at this part of the picture's breadth.</summary>
        public static Vector3 Across(float part, float y)
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Quaternion q = Quaternion.Euler(now.Pitch, now.Yaw, 0);
            Vector3 r = q * Vector3.right, f = q * Vector3.forward, e = Eye;
            float n = (2 * part - 1) * Mathf.Tan(0.5f * cam.fieldOfView * Mathf.Deg2Rad) * cam.aspect, up = y - e.y;
            return new Vector3(e.x + (n * (up * f.y - e.z * f.z) - up * r.y + e.z * r.z) / Mathf.Max(0.05f, r.x - n * f.x), y, 0);
        }

        /// <summary>A place before the stage that is seen at this point of the picture, in units of the interface from the left and from the top (below 0: from the right, from the foot).</summary>
        public static Vector3 Spot(float x, float y)
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            float unit = LabelSystem.UiScale;
            return Stage.InverseTransformPoint(cam.ScreenToWorldPoint(new Vector3(x < 0 ? cam.pixelWidth + x * unit : x * unit, y < 0 ? -y * unit : cam.pixelHeight - y * unit, 0.6f * now.Distance)));
        }

        /// <summary>
        /// Has something drawn by itself. What shares a shader is drawn in one go otherwise, and then the tables of the second are those of the
        /// first: the river of a nurse ran through the hands of whoever stood beside them.
        /// </summary>
        internal static void Alone(Renderer r)
        {
            if (alone == null)
            {
                alone = new MaterialPropertyBlock();
                alone.SetFloat("_PnAlone", 1);
            }

            r.SetPropertyBlock(alone);
        }

        static MaterialPropertyBlock alone;

        /// <summary>How much larger the words of the stage are on a screen held upright: it is small, and it lies in a hand.</summary>
        public static float Larger => Upright ? 1.28f : 1;

        /// <summary>Gives labels the size they have on this screen: one of these for each, times <see cref="Larger"/>.</summary>
        internal static void Size(LabelSystem labels, List<LabelSpec> all, List<float> sizes)
        {
            for (int i = 0; i < all.Count; i++)
            {
                string text = all[i].Text;
                all[i].SizePx = sizes[i] * Larger;
                labels.SetText(all[i], "");
                labels.SetText(all[i], text);
            }
        }

        /// <summary>Where a place of the stage is seen, in units of the interface from the left and from the top; and how many of them the picture is wide.</summary>
        public static Vector2 Seen(Vector3 metres)
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Vector3 p = cam.WorldToScreenPoint(Stage.TransformPoint(metres));
            return p.z <= 0 ? new Vector2(-1e4f, -1e4f) : new Vector2(p.x, cam.pixelHeight - p.y) / LabelSystem.UiScale;
        }

        public static float Width => GraphRoot.Instance.Rig.Cam.pixelWidth / LabelSystem.UiScale;

        /// <summary>The place of words that are so wide, moved aside until all of them are in the picture. part: where in them the place lies, 0 where they begin, 1 where they end.</summary>
        public static Vector3 Within(Vector3 metres, float wide, float part = 0)
        {
            Vector2 p = Seen(metres);
            float x = Mathf.Clamp(p.x, part * wide + 24, Mathf.Max(part * wide + 24, Width - (1 - part) * wide - 24));
            return x == p.x ? metres : Spot(x, p.y);
        }

        /// <summary>A hand on the picture turned it, in degrees.</summary>
        public static void Turn(float yaw, float pitch)
        {
            idle = 0;
            if (door == Lens.Attention && PersonState.Beside == null)
            {
                // a drag up climbs into the sky, step by step
                turn = Mathf.Clamp(turn + yaw, -12, 12);
                climbBy -= pitch * 0.09f;
                if (Mathf.Abs(climbBy) >= 1) ClimbTo(climbTo + (int)Mathf.Sign(climbBy));
                return;
            }

            turn = Mathf.Clamp(turn + yaw, -35, 35);
            tilt = Mathf.Clamp(tilt + pitch, -30, 34);
        }

        /// <summary>How near one can come: to their side (1), or into the hands (2).</summary>
        static float Nearest => PersonState.Self != null && PersonState.Self.Owns || PersonState.Beside != null ? 1 : 2;

        /// <summary>One comes nearer (above 0) or goes back, in steps of the wheel. Out beyond the first view one leaves.</summary>
        public static void Step(float notches)
        {
            idle = 0;
            if (door == Lens.People || door == Lens.Money)
            {
                if (nearTo <= 0 && notches < 0 || nudge > 0)
                {
                    nudge = Mathf.Max(0, nudge - notches * 0.12f);
                    if (nudge > Mathf.Log(1.4f)) Leave();
                    return;
                }

                nearTo = Mathf.Clamp(nearTo + notches * 0.16f, 0, Nearest);
                return;
            }

            if (door == Lens.Attention && PersonState.Beside == null)
            {
                // step by step of ten up into the sky; from the ground back to where they stand
                climbBy += notches * 0.6f;
                if (Mathf.Abs(climbBy) < 1) return;
                int to = climbTo + (int)Mathf.Sign(climbBy);
                if (to < 0) FrontierState.Lens = Lens.People;
                else ClimbTo(to);
                climbBy = 0;
                return;
            }

            nudge = Mathf.Clamp(nudge - notches * 0.12f, -0.9f, 0.45f);
            if (nudge >= 0.45f) FrontierState.Lens = Lens.People;
        }

        /// <summary>Back to the Tree: what is picked then is the crown of their work.</summary>
        public static void Leave()
        {
            if (!open) return;
            FrontierState.Picked = CrownPick;
        }

        /// <summary>Nothing was touched for a while: the slow look round may begin. Called when something is.</summary>
        public static void Rest() => idle = 0;

        // ---------------------------------------------------------------- the Tree behind

        /// <summary>Metres one unit of the Tree measures behind them, where the foot of its trunk stands, and where it stands from above.</summary>
        static float Behind => Upright ? 0.36f : 0.56f;

        static Vector3 Foot => Upright ? new Vector3(-0.2f, At(-3.45f, -3.9f, -3.2f, -1.9f, -1.1f), 13.5f) : new Vector3(1.95f, -2.25f, 14.2f);

        /// <summary>Which way the crown of their work looks from the trunk, degrees: toward them and a little to the side, so the river crosses nothing else.</summary>
        const float Side = 205;

        /// <summary>How far the Tree is turned, so that the crown of their work stands on this side of it; for two, so that each crown stands on the side of its own river.</summary>
        static float Facing()
        {
            if (!Way(crown, out float a)) return facing;
            if (PersonState.Beside == null) return Side - a;
            if (!Way(other, out float b)) return 180 - a;
            float apart = Mathf.DeltaAngle(a, b);
            return (apart < 0 ? 180 : 0) - a - 0.5f * apart;
        }

        /// <summary>Which way a crown looks from the trunk, degrees; false for one that stands over it.</summary>
        static bool Way(ChainNet.Node n, out float way)
        {
            way = 0;
            if (n == null || ChainGpu.Now == null) return false;
            Vector3 at = ChainGpu.Now.At[n.Index];
            if (at.x * at.x + at.z * at.z < 0.04f) return false;
            way = Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg;
            return true;
        }

        // where the Tree looks; how far round it went along with the eye; how bright it is
        static float facing, swung, lowered, bright = 1;

        /// <summary>
        /// The Tree while somebody stands before it. One has come down into the crown of their work, and that crown is what falls back from
        /// under their feet: everything grows small round it, as what one leaves behind does, and the river runs out of it, longer every
        /// moment. On the way down its light sinks, so that a body can be seen among the leaves. The way back is the same.
        /// </summary>
        void Draw(float dt)
        {
            // it keeps its place in the picture when one turns, or goes to another door, round the place where the river leaves the ground
            float much = Mathf.Max(drawn, 1e-4f);
            facing = drawn <= 0 ? Facing() : Mathf.LerpAngle(facing, Facing(), 1 - Mathf.Exp(-3 * dt));
            swung = Leaving ? swung * Mathf.Exp(-5 * dt) : 0.8f * Mathf.DeltaAngle((Upright ? tall : wide)[0].Yaw, now.Yaw);
            Quaternion round = Quaternion.Euler(0, swung, 0), looks = round * Quaternion.Euler(0, facing, 0);
            // at Power a tall screen has the words at the head right where its top would be: it stands lower there
            float low = !Upright || door != Lens.Power || PersonState.Self == null ? 0 : PersonState.Beside != null ? 0.9f * Mathf.InverseLerp(1400, 1280, High) : PersonState.Self.Owns ? 0.8f : 0;
            lowered = drawn <= 0 ? low : Mathf.Lerp(lowered, low, 1 - Mathf.Exp(-3 * dt));
            // behind two it stands in the middle, over both
            if (PersonState.Self != null && PersonState.Beside != null)
            {
                Apart(out float a, out float b, out _);
                middle = 0.5f * (b - a);
            }

            Vector3 foot = Vector3.Lerp(round * Foot, Quaternion.Euler(0, swung + 0.8f * (Upright ? tall : wide)[0].Yaw, 0) * new Vector3(middle, -1.05f, 14.2f), Mathf.SmoothStep(0, 1, Two));
            foot.y -= lowered;
            float k = Stage.localScale.x, size = Behind * k;
            float quiet = At(0.95f, 0.45f, 0.30f, 0, Upright ? 0.55f : 0.72f) * (1 - PersonChooser.Shown);
            bright = Mathf.Lerp(bright, !open || Since < 0.8f ? 1 : Since < 1.7f ? 0.30f : quiet, 1 - Mathf.Exp(-5 * dt));
            Vector3 stands = Stage.localPosition + foot * k;
            ChainRoot.Behind(stands, size, looks, much, bright);
            if (much >= 1) return;
            Transform tree = ChainRoot.Transform;
            Vector3 hung = Hung(), goes = Vector3.Lerp(Stage.localPosition, stands + looks * (size * hung), (1 - tree.localScale.x) / (1 - size));
            Vector3 place = goes - tree.localRotation * (tree.localScale.x * hung), still = tree.parent.InverseTransformPoint(ChainRoot.Still(Vector3.zero));
            ChainRoot.Behind(still + (place - still) / much, size, looks, much, bright);
        }

        /// <summary>The middle of the crown of their work in the space of the Tree; whose work hangs on none comes out of its middle.</summary>
        static Vector3 Hung() => crown != null && ChainGpu.Now != null ? ChainGpu.Now.At[crown.Index] : new Vector3(0, 0.5f * ChainRoot.Height, 0);

        /// <summary>While somebody stands there the crown of their work is bright, and the rest of the Tree is quiet.</summary>
        static float? Bright(ChainNet.Node n) => Open <= 0.01f ? null : n == crown || Two > 0 && n == other ? 1f : 0.72f;

        static float? Bright(ChainNet.Link l) => Open <= 0.01f ? null : crown != null && (l.From == crown || l.To == crown) ? 0.9f : 0.62f;

        /// <summary>A place of the Tree as it stands now, in metres of the stage.</summary>
        public static Vector3 OnStage(Vector3 chain) => Stage.InverseTransformPoint(ChainRoot.ToWorld(chain));

        /// <summary>Metres of the stage in one unit of the Tree as it stands now.</summary>
        public static float Scale => ChainRoot.Transform.lossyScale.x / Mathf.Max(1e-6f, Stage.lossyScale.x);

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Stage == null) return;
            float dt = GraphTime.Delta;
            bool here = FrontierRoot.Here && FrontierMode.Now == Mode.Why;
            if (open && !here)
            {
                PersonState.Close();
            }

            if (again != null)
            {
                Pick next = again;
                again = null;
                if (here && FrontierState.Picked == instead) FrontierState.Picked = next;
            }

            if (here) Hear();
            aside = Mathf.MoveTowards(aside, open && FrontierState.Placing ? 1 : 0, dt / 0.8f);

            Since += dt;
            idle += dt;
            bool alive = open || Leaving && Since < 1.7f;
            if (Leaving && !alive) Leaving = false;
            if (Stage.gameObject.activeSelf != alive) Stage.gameObject.SetActive(alive);
            float to = open ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.35f, 2.5f, Since)) : 0;
            drawn = open ? to : Mathf.MoveTowards(drawn, 0, dt / 1.5f);
            Open = open ? Mathf.SmoothStep(0, 1, Since / 1.2f) : Mathf.MoveTowards(Open, 0, dt / 1.2f);
            if (!alive)
            {
                if (drawn > 0 || ChainRoot.Transform.localScale.x != 1) ChainRoot.Behind(Vector3.zero, 1, Quaternion.identity, 0, 1);
                drawn = 0;
                return;
            }

            float near = 1 - Mathf.Exp(-5 * dt);
            // where two stand nobody who pays is shown: at Power their stage is the one of the first glance
            Lens shows = PersonState.Beside != null && door == Lens.Power ? Lens.People : door;
            for (int i = 0; i < 5; i++) doors[i] = Mathf.MoveTowards(doors[i], i == (int)shows ? 1 : 0, dt / 0.9f);
            float sum = doors[0] + doors[1] + doors[2] + doors[3] + doors[4];
            for (int i = 0; i < 5; i++) doors[i] /= sum;
            // whoever stands dry has no hands in the water to look into
            nearTo = Mathf.Min(nearTo, Nearest);
            Near = Mathf.Abs(nearTo - Near) < 0.001f ? nearTo : Mathf.Lerp(Near, nearTo, near);
            Two = Mathf.MoveTowards(Two, PersonState.Beside != null ? 1 : 0, dt / 1.2f);
            climb = Mathf.MoveTowards(climb, door == Lens.Attention ? climbTo : 0, dt / 0.9f);
            Show = new Vector4((Leaving ? 1 - Mathf.SmoothStep(0, 1, Since / 1.1f) : 1) * Mathf.Lerp(1, 0.02f, Mathf.SmoothStep(0, 1, PersonChooser.Shown)), FirstMetre, Length, Phone ? 1 : 0);
            Shader.SetGlobalVector(ShowId, Show);

            if (open && Since < 0)
            {
                now = rig.Pose;
                Fly(1.45f);
            }
            else if (open)
            {
                Look look = Wanted();
                if (Since < 1.45f && crown != null)
                {
                    // first down to the crown they work in; from there everything else falls back
                    look = new Look(0.1f, 0.35f, 0.4f, 0.8f / Stage.localScale.x, 8, 0);
                }
                else if (moved < 1.45f && Since >= 1.45f) Fly(1.7f);

                CameraPose want = PoseOf(look);
                if (flight < 1)
                {
                    flight = Mathf.Min(1, flight + dt / seconds);
                    float e = flight * flight * flight * (flight * (flight * 6 - 15) + 10);
                    float d = Mathf.Exp(Mathf.Lerp(Mathf.Log(from.Distance), Mathf.Log(want.Distance), e));
                    now = new CameraPose
                    {
                        // what one goes to moves evenly in the picture, not in space: else it would be out of the picture halfway down
                        Target = want.Distance < from.Distance ? want.Target + (from.Target - want.Target) * ((1 - e) * d / from.Distance) : from.Target + (want.Target - from.Target) * (e * d / want.Distance),
                        Yaw = Mathf.LerpAngle(from.Yaw, want.Yaw, e), Pitch = Mathf.Lerp(from.Pitch, want.Pitch, e), Distance = d
                    };
                }
                else now = want;

                rig.SetPose(now);
            }

            moved = Since;
            Eye = Stage.InverseTransformPoint(now.Target - Quaternion.Euler(now.Pitch, now.Yaw, 0) * Vector3.forward * now.Distance);
            Draw(dt);
        }

        static readonly int ShowId = Shader.PropertyToID("_PnShow");

        void OnDestroy()
        {
            FrontierState.PickedChanged -= Picked;
            FrontierState.LensChanged -= Asked;
            FrontierMode.Changed -= Asks;
            Stage = null;
            Open = 0;
            open = false;
        }
    }
}
