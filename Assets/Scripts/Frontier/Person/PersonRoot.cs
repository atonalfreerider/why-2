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

        /// <summary>How near one is: 0 the first glance, 1 nearer the mind, 2 the face with the mind in it.</summary>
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
                if (FrontierMode.Now != Mode.Why)
                {
                    if (PersonDrivesLayer.CleanMode) FrontierMode.Set(Mode.Why, 1.35f);
                    else FrontierMode.Now = Mode.Why;
                }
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
                ChainRoot.SetAssemble(-1f);
                ChainScene.Begin(Scene.None);
                bool again = Leaving && Open > 0.02f;
                Leaving = false;
                // coming from the lands the Tree itself is there first (in CleanMode, dive directly onto the single actor)
                Since = PersonDrivesLayer.CleanMode ? 1.50f : again ? leftAt : Passage.Returns ? 1.1f : FrontierMode.Shown(Mode.Why) < 0.6f ? -2.2f : 0;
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
                // with nothing picked the whole Tree is seen from its own distance, not from where one stood while something was
                if (FrontierMode.Now == Mode.Why) GraphRoot.Instance.Rig.FlyTo(FrontierState.Picked == null ? ChainRoot.Opening() : before, 1.6f);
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

        // The camera stands ahead of them at their left side and a little above: the face in three quarters, looking to the right, the Tree small
        // behind them at the upper left, the years ahead to the right. In order: the first glance, nearer the mind, the face, the rings round the
        // neck, those who see them, the roads ahead, two side by side.
        static readonly Look[] wide =
        {
            new Look(0, 0.47f, 0.46f, 2.40f, 10, -122), new Look(0, 0.62f, 0.14f, 2.05f, 11, -116), new Look(0, 0.66f, 0.10f, 1.50f, 8, -132),
            new Look(0, 0.32f, -0.05f, 3.3f, 22, -122), new Look(3.45f, 3.32f, -0.37f, 9.13f, -7, -1.1f), new Look(0, 0.48f, 1.25f, 3.9f, 18, -106), new Look(0, 0.47f, 0.22f, 4.1f, 11, -122)
        };

        static readonly Look[] tall =
        {
            new Look(0, 0.36f, -0.06f, 3.40f, 11, -128), new Look(0, 0.60f, 0.10f, 2.75f, 12, -124), new Look(0, 0.66f, 0.08f, 2.05f, 9, -136),
            new Look(0, 0.25f, -0.05f, 4.6f, 24, -126), new Look(1.0f, 2.55f, -0.37f, 13.2f, -5, -1.1f), new Look(-0.2f, 0.40f, 1.45f, 7.4f, 26, -130), new Look(0, 0.55f, 0.15f, 7.0f, 14, -130)
        };

        /// <summary>A screen longer than those these views were made for shows more above and below, not less at the sides.</summary>
        static float Longer => Upright ? Mathf.Max(1, 0.5625f / GraphRoot.Instance.Rig.Cam.aspect) : 1;

        /// <summary>How high a screen held upright is, in units of the interface.</summary>
        internal static float High => 720 / GraphRoot.Instance.Rig.Cam.aspect;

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
            if (PersonDrivesLayer.CleanMode)
            {
                if (door == Lens.Future || PersonDrivesLayer.PathsAlpha > 0.05f)
                    return new Look(0.02f, 0.56f, 1.32f, (Upright ? 6.8f : 4.2f) * Longer, 20f, -108f + turn);
                return new Look(0f, 0.58f, PersonDrivesLayer.FocusZ, PersonDrivesLayer.FocusDist * (Upright ? 1f : 0.68f) * Longer, PersonDrivesLayer.FocusPitch + tilt, PersonDrivesLayer.FocusYaw + turn);
            }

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
                    // from the side, the more the further apart they stand: the years of each lie open at their right
                    float large = Mathf.InverseLerp(2.3f, 5.9f, apart), mid = 0.5f * (b - a) + 0.20f;
                    l = Upright ? new Look(mid, 0.45f, 0.45f, Mathf.Max(6.22f + 1.42f * apart, 1.42f + 2.76f * apart), 16, Mathf.Lerp(-126, -122, large)) : new Look(mid, 0.50f, 0.50f, Mathf.Max(5.2f, Mathf.Lerp(1.32f, 1.42f, large) * apart), 14, Mathf.Lerp(-120, -112, large));
                }
                else
                {
                    l = of[6];
                    l.At.x = 0.5f * (b - a);
                    l.Distance = Upright ? Mathf.Max(l.Distance, 2.32f * apart + 2.4f) : Mathf.Max(l.Distance, 1.14f * apart);
                    if (Upright && !PersonState.Self.Owns && !PersonState.Beside.Owns)
                    {
                        // the narrow picture looks at the middle between them, where they stand, and a little toward the nearer one, who is drawn
                        // larger: both rings are whole
                        l.At.z = -0.7f;
                        l.At += Quaternion.Euler(0, l.Yaw, 0) * new Vector3(-0.2f, 0, 0);
                    }
                }
            }
            else
            {
                PersonSelf s = PersonState.Self;
                float broad = PersonLaw.Breadth(s?.Flows ?? 1e6), large = Mathf.InverseLerp(1.2f, 4.1f, broad);
                switch (door)
                {
                    case Lens.Power:
                        l = of[3];
                        l.Distance += 0.30f * Mathf.Max(0, broad - 2.4f);
                        // those they could be replaced by stand behind them: of an owner of a giant more of that room is seen
                        if (s != null && s.Owns) l.Distance += (Upright ? 1.5f : 0.5f) * large;
                        break;
                    case Lens.Attention:
                        l = of[4];
                        float c = Climb, up = Mathf.Clamp01(c);
                        if (c > 0) l = Look.Mix(l, new Look(Upright ? 0.9f : 1.75f, PersonLaw.Height(100 * Mathf.Pow(10, c)) + 0.12f, 0, Upright ? 7.4f : 4.6f, -3, -1.1f), up);
                        SkyAt = of[4].At.x;
                        break;
                    case Lens.Future:
                        l = of[5];
                        l.Distance += 0.35f * Mathf.Max(0, broad - 2);
                        break;
                    default:
                        Look first = of[0], over = of[1];
                        first.Distance += Upright ? 1.0f * Mathf.Max(0, broad - 1.75f) : 0.25f * Mathf.Max(0, broad - 2);
                        // whoever owns has the ring of blades behind them: a little more of the room there
                        if (s != null && s.Owns) first.At.z -= (Upright ? 0.2f : 0.45f) * large;

                        // and what they own is whole in the closer look too
                        if (s != null && s.Owns)
                        {
                            over.At.y += Upright ? 0.20f : 0.10f;
                            over.At.z -= 0.20f;
                            over.Distance *= 1.30f;
                        }

                        // wide, the money stands a little higher: its rings end above the question at the foot
                        if (!Upright && door == Lens.Money) over.At.y -= 0.15f;
                        // upright on a short screen the key of the strands lies on the rings: a step back and a little higher
                        if (Upright && door == Lens.Money && s != null && !s.Owns)
                        {
                            float cramped = Mathf.InverseLerp(1440, 1280, High);
                            over.Distance *= 1 + 0.2f * cramped;
                            over.At.y -= 0.12f * cramped;
                        }
                        l = Near <= 1 ? Look.Mix(first, over, Near) : Look.Mix(over, of[2], Near - 1);
                        break;
                }
            }

            l.Distance *= Longer * Mathf.Exp(nudge);
            float drift = Mathf.SmoothStep(0, 1, (idle - 6) / 8) * 2 * Mathf.Sin((idle - 6) * Mathf.PI * 2 / 40);
            l.Yaw += turn + drift;
            l.Pitch = Mathf.Clamp(l.Pitch + tilt, door == Lens.Attention ? -12 : 4, 44);
            if (door == Lens.People && PersonState.Beside == null) l = Rooted(l);
            if (aside > 0)
            {
                // while the viewer places themselves the panel takes the right edge, on a screen held upright the lower half: they stand in the middle of the rest
                // upright they are to stand whole between the heading and the panel: a step back, the more the shorter the screen
                float roomy = Mathf.InverseLerp(1280, 1440, High);
                if (Upright) l.Distance *= Mathf.Lerp(1, Mathf.Lerp(1.26f, 1.07f, roomy), Mathf.SmoothStep(0, 1, aside));
                float part = Mathf.SmoothStep(0, 1, aside) * 2 * Mathf.Tan(0.5f * 45 * Mathf.Deg2Rad) * l.Distance;
                l.At += Quaternion.Euler(l.Pitch, l.Yaw, 0) * (Upright ? new Vector3(-0.078f * part, -Mathf.Lerp(0.115f, 0.095f, roomy) * part, 0) : new Vector3(190 * LabelSystem.UiScale / Screen.height * part, 0, 0));
            }

            return l;
        }

        /// <summary>
        /// While what made them is asked for, the picture goes back and aside: all five ends of the roots are seen, above the words at the
        /// foot, with room for a name at the left of each, and the head stays under the heading.
        /// </summary>
        static Look Rooted(Look l)
        {
            PersonThreads roots = PersonThreads.Now;
            PersonCast cast = PersonCast.Now;
            if (roots == null || roots.Asked <= 0 || cast?.Two[0].Self == null || !cast.Two[0].Self.Work.Person) return l;
            Camera cam = GraphRoot.Instance.Rig.Cam;
            float high = cam.pixelHeight / LabelSystem.UiScale, wide = Width, tan = Mathf.Tan(0.5f * cam.fieldOfView * Mathf.Deg2Rad);
            // where the top of the head may come, how low the roots may end, and where the leftmost of them; units from the top and the left
            float ceiling = Upright ? 500 : 240, floor = high + (Upright ? PersonWords.Foot - 10 : -150), left = Upright ? 134 : 150;
            Look to = l;
            // nearer and farther things move unequally: a few rounds settle it
            for (int round = 0; round < 3; round++)
            {
                Quaternion turned = Quaternion.Euler(to.Pitch, to.Yaw, 0), back = Quaternion.Inverse(turned);
                Vector3 eye = to.At - turned * Vector3.forward * to.Distance;
                Vector2 See(Vector3 p)
                {
                    Vector3 v = back * (p - eye);
                    float half = 0.5f * high / (Mathf.Max(0.1f, v.z) * tan);
                    return new Vector2(0.5f * wide + v.x * half, 0.5f * high - v.y * half);
                }

                float top = See(cast.Two[0].Body.Top).y, foot = top, edge = wide;
                for (int i = 0; i < PersonThreads.Causes; i++)
                {
                    Vector2 p = See(cast.Two[0].Head + roots.End[i]);
                    foot = Mathf.Max(foot, p.y);
                    edge = Mathf.Min(edge, p.x);
                }

                // on a tall screen the rings round them are not to be cut off at the right either
                float rim = edge;
                if (Upright && cast.Moat.Stands(0))
                {
                    float outer = cast.Moat.Outer(0, out Vector3 middle);
                    for (int i = 0; i < 16; i++) rim = Mathf.Max(rim, See(middle + outer * new Vector3(Mathf.Cos(Mathf.PI / 8 * i), 0, Mathf.Sin(Mathf.PI / 8 * i))).x);
                }

                // everything draws together about the middle of the picture, then moves as far as it still must
                float far = Mathf.Max(1, (foot - top) / (floor - ceiling), (rim - edge) / (wide - 12 - left));
                float shift = left - (0.5f * wide + (edge - 0.5f * wide) / far);
                float right = Upright ? Mathf.Min(shift, wide - 12 - (0.5f * wide + (rim - 0.5f * wide) / far)) : Mathf.Max(0, shift), up = 0.5f * high + (foot - 0.5f * high) / far - floor;
                to.Distance *= far;
                float metre = 2 * tan * to.Distance / high;
                to.At -= turned * new Vector3(right * metre, Mathf.Max(0, up) * metre, 0);
            }

            return Look.Mix(l, to, Mathf.SmoothStep(0, 1, roots.Asked));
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
        /// first: the river of a nurse ran through whoever stood beside them.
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

        /// <summary>Nothing of the stage casts or takes a shadow.</summary>
        internal static void Plain(MeshRenderer r)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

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

        /// <summary>How near one can come: to the mind (1), or to the face with the mind in it (2).</summary>
        static float Nearest => PersonState.Beside != null ? 1 : 2;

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
        static float Behind => Upright ? 0.36f : 0.52f;

        static Vector3 Foot => Upright ? new Vector3(-9.6f, At(-1.3f, -3.0f, -2.6f, -1.6f, -1.0f), -9.4f) : new Vector3(-7.6f, -2.0f, -12.4f);

        /// <summary>Which way the crown of their work looks from the trunk, degrees: toward them and a little to the side, so the river crosses nothing else.</summary>
        const float Side = 45;

        /// <summary>How far the Tree is turned, so that the crown of their work stands on this side of it; for two, so that each crown stands on the side of its own river.</summary>
        static float Facing()
        {
            if (!Way(crown, out float a)) return facing;
            if (PersonState.Beside == null) return Side - a;
            if (!Way(other, out float b)) return -a;
            float apart = Mathf.DeltaAngle(a, b);
            return (apart < 0 ? 0 : 180) - a - 0.5f * apart;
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
        /// under them: everything grows small round it, as what one leaves behind does, and the river runs out of it, longer every
        /// moment. On the way down its light sinks, so that a body can be seen among the leaves. The way back is the same.
        /// </summary>
        void Draw(float dt)
        {
            // it keeps its place in the picture when one turns, or goes to another door, round the place where the river leaves the ground
            float much = Mathf.Max(drawn, 1e-4f);
            facing = drawn <= 0 ? Facing() : Mathf.LerpAngle(facing, Facing(), 1 - Mathf.Exp(-3 * dt));
            swung = Leaving ? swung * Mathf.Exp(-5 * dt) : 0.8f * Mathf.DeltaAngle((Upright ? tall : wide)[0].Yaw, now.Yaw);
            Quaternion round = Quaternion.Euler(0, swung, 0), looks = round * Quaternion.Euler(0, facing, 0);
            // at Power a tall screen has the words at the head right where its top would be: it stands lower there. Where the heading is three
            // lines and the way to them stands under it, the golden ring begins under both
            float low = !Upright || PersonState.Self == null ? 0 : door == Lens.People && PersonState.Beside == null ? 0.8f : door == Lens.People ? 0.7f * Mathf.InverseLerp(1400, 1280, High) : door != Lens.Power ? PersonState.Beside != null ? 0.7f * Mathf.InverseLerp(1400, 1280, High) : 0 : PersonState.Beside != null ? 0.9f * Mathf.InverseLerp(1400, 1280, High) : PersonState.Self.Owns ? 0.8f : 0;
            lowered = drawn <= 0 ? low : Mathf.Lerp(lowered, low, 1 - Mathf.Exp(-3 * dt));
            // behind two it stands in the middle, over both
            if (PersonState.Self != null && PersonState.Beside != null)
            {
                Apart(out float a, out float b, out _);
                middle = 0.5f * (b - a);
            }

            Vector3 foot = Vector3.Lerp(round * Foot, Quaternion.Euler(0, swung + (Upright ? tall : wide)[6].Yaw, 0) * new Vector3(middle - 3.5f, -1.05f, 14.2f), Mathf.SmoothStep(0, 1, Two));
            foot.y -= lowered;
            float k = Stage.localScale.x, size = Behind * k;
            float quiet = PersonDrivesLayer.CleanMode ? 0f : At(0.50f, 0.36f, 0.26f, 0, Upright ? 0.50f : 0.62f) * (1 - PersonChooser.Shown);
            bright = PersonDrivesLayer.CleanMode ? 0f : Mathf.Lerp(bright, !open || Since < 0.8f ? 1 : Since < 1.7f ? 0.30f : quiet, 1 - Mathf.Exp(-5 * dt));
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
            // no nearer than this person allows: of an owner there is no closer view
            nearTo = Mathf.Min(nearTo, Nearest);
            Near = Mathf.Abs(nearTo - Near) < 0.001f ? nearTo : Mathf.Lerp(Near, nearTo, near);
            Two = Mathf.MoveTowards(Two, PersonState.Beside != null ? 1 : 0, dt / 1.2f);
            climb = Mathf.MoveTowards(climb, door == Lens.Attention ? climbTo : 0, dt / 0.9f);
            Show = new Vector4((Leaving ? 1 - Mathf.SmoothStep(0, 1, Since / 1.1f) : 1) * Mathf.Lerp(1, 0.02f, Mathf.SmoothStep(0, 1, PersonChooser.Shown)) * PersonAgents.Dims, FirstMetre, Length, Phone ? 1 : 0);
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
                    look = new Look(0.1f, 0.35f, -0.4f, 0.8f / Stage.localScale.x, 8, (Upright ? tall : wide)[0].Yaw);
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
