using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Why.Frontier;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// "Where it stays narrow": the one head in the middle of the inlet of an engine. What everybody can make floods in from all sides; where few
    /// can pass, it runs fast. Each narrow place of <c>ahead.json</c> is a throat between two blades, as wide as it stands open in the year the
    /// line of time shows; through each within reach a jet runs to the mind and a root goes out from the neck, as thick as one is close to those
    /// who lead there. It builds nothing before it is first opened and draws nothing while it is closed.
    /// </summary>
    [GraphScenes(GraphScene.Personal)]
    public sealed class NarrowLayer : GraphLayer, ILifeView, ILifeCard, ILifeChecked
    {
        /// <summary>Seconds it rests at the first year, runs to the last, rests there and comes back.</summary>
        const float Rest = 2, Run = 5, Back = 1;

        static readonly int PlaceId = Shader.PropertyToID("_NwPlace"), NowId = Shader.PropertyToID("_NwNow"), RingId = Shader.PropertyToID("_NwRing"),
            ThereId = Shader.PropertyToID("_NwThere"), FootId = Shader.PropertyToID("_NwFoot");

        AheadBook book;
        AheadBook.Place[] places;
        NarrowShape shape;
        NarrowMesh.Blades blades;
        NarrowWords words;
        Transform built;
        string[] dates;
        readonly Vector4[] told = new Vector4[16], now = new Vector4[16];
        readonly float[] open = new float[16], moved = new float[16], phase = new float[16], light = new float[16], lift = new float[16];
        readonly int[] arrived = new int[16];
        bool isOpen, running, leaned, arriving;
        float at, goal, clock, calm = 1, aspect = 1.78f, there;
        int picked = -1, hovered = -1, layout = -1;
        Vector2 pressedAt;
        bool pressed;

        public override int Order => 44;

        // ------------------------------------------------------------------ what the frame asks

        public bool Ready => LifeDesk.Ahead != null && LifeDesk.Ahead.narrow.Length > 0;

        public string Heading => "Where it stays narrow";

        public string Sentence => Ready ? "What everybody can make floods in from all sides. Where few can pass, it runs fast and pays." : "";

        public string Small => Ready ? "A thick root: you are close to those who lead there." : "";

        public string[] Dates => dates;

        public float At => at;

        public float Aim => running ? at : goal;

        public void Hold(float to)
        {
            if (dates == null) return;
            running = false;
            goal = Mathf.Clamp(to, 0, dates.Length - 1);
        }

        /// <summary>It stays where it was put.</summary>
        public void Let()
        {
        }

        public CameraPose Pose(float screen)
        {
            aspect = screen;
            float half = Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad);
            if (screen >= 1.25f) return new CameraPose { Target = new Vector3(0, -13.5f, 0), Yaw = 0, Pitch = 40, Distance = 75 * Mathf.Max(1, 1.62f / screen) };
            // upright and narrow: the ring fills the width, looked down on more so that it also stands high
            return new CameraPose { Target = new Vector3(0, -17, 0), Yaw = 0, Pitch = 55, Distance = Mathf.Max(75, 26f / (half * screen)) };
        }

        public void Open()
        {
            isOpen = true;
            Look();
            if (!Ready) return;
            if (built == null) Build();
            built.gameObject.SetActive(true);
            words.Shown = true;
            arriving = true;
            Restart();
            Tell();
        }

        public void Close()
        {
            isOpen = false;
            picked = hovered = -1;
            leaned = false;
            arriving = false;
            // the card goes with the words; the inlet sinks away while the camera turns to the next picture (Tick)
            if (built != null) words.Show(-1);
        }

        public bool CloseCard()
        {
            if (picked < 0) return false;
            Pick(-1);
            return true;
        }

        public void OpenCard()
        {
            if (picked >= 0) return;
            Step(-1);
        }

        /// <summary>To the next place within reach: down to the right, up to the left.</summary>
        public void Step(int up)
        {
            if (built == null) return;
            var near = new System.Collections.Generic.List<int>();
            for (int i = 0; i < shape.Count; i++)
            {
                if (shape.Reach[i]) near.Add(i);
            }

            if (near.Count == 0) return;
            int k = near.IndexOf(picked);
            k = k < 0 ? up > 0 ? near.Count - 1 : 0 : Mathf.Clamp(k - up, 0, near.Count - 1);
            Pick(near[k]);
        }

        public System.Collections.Generic.IEnumerable<string> Problems()
        {
            if (Ready && (built == null || !built.gameObject.activeSelf)) yield return "the narrow places are not drawn";
        }

        // ------------------------------------------------------------------ building

        public override void Prepare(GraphContext ctx)
        {
        }

        public override void Upload(GraphContext ctx)
        {
            LifeDesk.Stand(LifePicture.Narrow, this);
            Look();
            FrontierShots.Setting("year", v => Snap(float.Parse(v, CultureInfo.InvariantCulture)));
            FrontierShots.Setting("place", v => Pick(v == "none" ? -1 : int.Parse(v, CultureInfo.InvariantCulture)));
            FrontierShots.Setting("unfold", v => words?.Unfold(v != "0"));
            FrontierShots.Setting("rerun", v => Restart());
            FrontierShots.Setting("throat", v => Near(int.Parse(v, CultureInfo.InvariantCulture)));
        }

        /// <summary>Whose narrow places these are: with another life those of the last one go, and its own are built when they are next seen.</summary>
        void Look()
        {
            if (book == LifeDesk.Ahead) return;
            Drop();
            book = LifeDesk.Ahead;
            places = Ready ? book.narrow : null;
            dates = null;
            if (places == null) return;
            int years = 0;
            foreach (AheadBook.Place p in places) years = Mathf.Max(years, p.open.Length);
            dates = new string[Mathf.Max(1, years)];
            for (int i = 0; i < dates.Length; i++) dates[i] = (book.start + i).ToString(CultureInfo.InvariantCulture);
        }

        void Drop()
        {
            if (built == null) return;
            foreach (MeshRenderer r in built.GetComponentsInChildren<MeshRenderer>(true))
            {
                Destroy(r.GetComponent<MeshFilter>().sharedMesh);
                Destroy(r.sharedMaterial);
            }

            Destroy(built.gameObject);
            words.Drop();
            built = null;
            words = null;
            shape = null;
            picked = hovered = -1;
            leaned = arriving = running = pressed = false;
            at = goal = clock = there = 0;
            calm = 1;
            System.Array.Clear(phase, 0, phase.Length);
            System.Array.Clear(lift, 0, lift.Length);
            System.Array.Clear(arrived, 0, arrived.Length);
            if (LifeDesk.Head != null) LifeDesk.Head.Bright = LifeDesk.Head.MindBright = 1;
        }

        void OnDestroy() => Drop();

        void Build()
        {
            shape = new NarrowShape(places);
            Head head = LifeDesk.Head;
            built = new GameObject("Inlet").transform;
            built.SetParent(transform, false);
            for (int i = 0; i < shape.Count; i++)
            {
                open[i] = moved[i] = Opened(i, 0);
                light[i] = 1;
            }

            bool phone = SystemInfo.deviceType == DeviceType.Handheld;
            blades = new NarrowMesh.Blades(shape, open);
            Stand("Blades", blades.Mesh, "Why/LfNarrowBlade");
            Stand("Flood", NarrowMesh.Flood(phone ? 900 : 1800), "Why/LfNarrowFlood");
            Stand("Jets", NarrowMesh.Jets(shape.Count, phone ? 12 : 18), "Why/LfNarrowJet");
            Vector3 neck = head != null && head.Shape != null ? head.World(head.Shape.Neck) : new Vector3(0, -9, 0);
            Stand("Roots", NarrowMesh.Roots(shape, places, neck), "Why/LfNarrowRoot");
            words = new NarrowWords(transform, shape, places, book.start, Pick, neck);
        }

        void Stand(string name, Mesh mesh, string shader)
        {
            Shader s = Shader.Find(shader);
            if (s == null)
            {
                Debug.LogError("[Why] narrow places: no shader " + shader);
                return;
            }

            MeshRenderer r = AddMesh(name, mesh, new Material(s) { name = name });
            r.transform.SetParent(built, false);
        }

        /// <summary>How wide a place stands open at a date of the line of time.</summary>
        float Opened(int place, float date)
        {
            float[] o = places[place].open;
            if (o.Length == 0) return 1;
            int a = Mathf.Clamp((int)date, 0, o.Length - 1), b = Mathf.Min(a + 1, o.Length - 1);
            return Mathf.Lerp(o[a], o[b], date - a);
        }

        // ------------------------------------------------------------------ what a viewer does

        void Restart()
        {
            running = true;
            clock = 0;
            at = goal = 0;
        }

        void Snap(float to)
        {
            Hold(to);
            at = goal;
        }

        /// <summary>Opens the card of a place, or closes it: the camera leans toward it and everything else steps back.</summary>
        void Pick(int place)
        {
            if (places == null || built == null) return;
            if (place >= shape.Count) place = -1;
            if (place == picked) return;
            picked = place;
            words.Show(place);
            CameraRig rig = GraphRoot.Instance.Rig;
            if (place < 0)
            {
                if (leaned) rig.FlyTo(Pose(aspect), 0.9f);
                leaned = false;
                return;
            }

            rig.FlyTo(Leaning(place), 0.9f);
            leaned = true;
            LifeDesk.Head?.Glance(shape.ThroatAt(place), 4);
        }

        /// <summary>Where the camera stands while the card of a place is open.</summary>
        CameraPose Leaning(int place)
        {
            CameraPose pose = Pose(aspect);
            float a = shape.At[place];
            // a little round toward it, never behind the head
            pose.Yaw = -Mathf.DeltaAngle(0, a * Mathf.Rad2Deg) * (shape.Reach[place] ? 0.22f : 0.08f);
            pose.Target += NarrowShape.Polar(5.5f, a, 0);
            Vector3 right = Quaternion.Euler(0, pose.Yaw, 0) * Vector3.right;
            // the picture makes room for the card: to the right of it, or above it on an upright screen
            if (aspect >= 1.25f) pose.Target -= right * (pose.Distance * 0.13f);
            else pose.Target += Vector3.down * (pose.Distance * 0.13f);
            pose.Distance *= aspect >= 1.25f ? 0.96f : 1.08f;
            return pose;
        }

        /// <summary>A window drawn narrower or wider: the view goes with it, unless somebody has turned it by hand.</summary>
        void FollowWindow(CameraRig rig)
        {
            layout = ScreenLayout.Version;
            float now = (float)ScreenLayout.Width / Mathf.Max(1, ScreenLayout.Height);
            if (Mathf.Abs(now - aspect) < 0.005f) return;
            bool home = LifeBits.Bound(rig, leaned && picked >= 0 ? Leaning(picked) : Pose(aspect));
            aspect = now;
            if (home) rig.FlyTo(leaned && picked >= 0 ? Leaning(picked) : Pose(aspect), 0.9f);
        }

        /// <summary>For a list of pictures: the camera close before one throat.</summary>
        void Near(int place)
        {
            if (shape == null || place < 0 || place >= shape.Count) return;
            CameraPose pose = Pose(aspect);
            pose.Target = NarrowShape.Polar(NarrowShape.Inner + 1.5f, shape.At[place], -8);
            pose.Yaw = -shape.At[place] * Mathf.Rad2Deg * 0.75f;
            GraphRoot.Instance.Rig.SetPose(pose);
        }

        void Hands(CameraRig rig)
        {
            // the keys are the frame's (LifeFrame): the same in every picture
            if (!PointerInput.Available)
            {
                hovered = -1;
                return;
            }

            Vector2 pointer = PointerInput.Position;
            bool overUi = HudKit.PointerOverUi();
            int over = overUi ? -1 : words.Under(rig.Cam, pointer);
            if (PointerInput.PressedThisFrame)
            {
                pressed = !overUi;
                pressedAt = pointer;
            }

            if (PointerInput.ReleasedThisFrame && pressed)
            {
                pressed = false;
                // a drag turns the view, it picks nothing
                // the chosen one again closes its card, as everywhere
                if ((pointer - pressedAt).magnitude < 8 * Mathf.Max(1, Screen.height / 1080f)) Pick(over == picked ? -1 : over);
            }

            hovered = PointerInput.Pressed ? -1 : over;
        }

        // ------------------------------------------------------------------ every frame while it is open

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            Look();
            if (isOpen && built == null && Ready) Open();
            if (built == null || !built.gameObject.activeSelf) return;
            float dt = GraphTime.Delta;
            there = Mathf.MoveTowards(there, isOpen ? 1 : 0, dt / (isOpen ? 1.6f : 0.8f));
            Shader.SetGlobalFloat(ThereId, there);
            if (!isOpen)
            {
                Leave(dt, rig);
                return;
            }

            if (running)
            {
                // it shows once which close to nothing, and comes back
                clock += dt;
                int last = dates.Length - 1;
                if (clock < Rest) goal = 0;
                else if (clock < Rest + Run) goal = last * (clock - Rest) / Run;
                else if (clock < Rest + Run + Rest) goal = last;
                else if (clock < Rest + Run + Rest + Back) goal = last * (1 - Mathf.SmoothStep(0, 1, (clock - Rest - Run - Rest) / Back));
                else
                {
                    goal = 0;
                    running = false;
                }

                at = goal;
            }
            else at = Mathf.MoveTowards(at, goal, dt * Mathf.Max(1.6f, Mathf.Abs(goal - at) * 4));

            if (layout != ScreenLayout.Version) FollowWindow(rig);
            Hands(rig);

            bool turned = false;
            float step = 1 - Mathf.Exp(-8 * dt);
            for (int i = 0; i < shape.Count; i++)
            {
                open[i] = Opened(i, at);
                turned |= Mathf.Abs(open[i] - moved[i]) > 0.0008f;
                light[i] = Mathf.Lerp(light[i], picked < 0 || picked == i ? 1 : 0.32f, step);
                lift[i] = Mathf.Lerp(lift[i], hovered == i || picked == i ? 1 : 0, step);
            }

            calm = Mathf.Lerp(calm, picked < 0 ? 1 : 0.34f, step);
            if (turned)
            {
                blades.Move(shape, open);
                System.Array.Copy(open, moved, open.Length);
            }

            Streams(dt);
            Tell();
            Head head = LifeDesk.Head;
            if (head != null)
            {
                float there = Mathf.InverseLerp(0.34f, 1, calm);
                head.Bright = Mathf.Lerp(0.6f, 1.35f, there);
                head.MindBright = Mathf.Lerp(0.5f, 0.9f, there);
            }

            if (arriving && !rig.Flying) arriving = false;
            words.Tick(dt, rig, at, open, picked, hovered);
            words.See(dt, !arriving && words.Settled);
        }

        /// <summary>Another picture was opened: blades, flood, jets and roots sink away, the words fade, then nothing is worked on.</summary>
        void Leave(float dt, CameraRig rig)
        {
            words.Linger(dt);
            Head head = LifeDesk.Head;
            if (head != null)
            {
                head.Bright = Mathf.MoveTowards(head.Bright, 1, dt);
                head.MindBright = Mathf.MoveTowards(head.MindBright, 1, dt);
            }

            if (there > 0 || words.Seen > 0 || head != null && (head.Bright != 1 || head.MindBright != 1)) return;
            built.gameObject.SetActive(false);
            words.Shown = false;
        }

        /// <summary>What the shaders know of every place.</summary>
        void Tell()
        {
            for (int i = 0; i < shape.Count; i++)
            {
                told[i] = new Vector4(shape.At[i], shape.Throat(open[i]), open[i], shape.Reach[i] ? 1 : 0);
                now[i] = new Vector4(light[i], 1 - open[i], lift[i], phase[i]);
            }

            Shader.SetGlobalVectorArray(PlaceId, told);
            Shader.SetGlobalVectorArray(NowId, now);
            Shader.SetGlobalVector(RingId, new Vector4(shape.Half, shape.Count, NarrowShape.Outer, NarrowShape.Inner));
            // the frame's foot, the line of time and the four words, reaches across the whole screen
            float foot = 0;
            foreach (Rect r in LifeFrame.Taken)
            {
                if (r.xMin <= 0 && r.yMin <= 0) foot = Mathf.Max(foot, r.yMax);
            }

            float high = Mathf.Max(1, UiFactory.CanvasSize.y);
            Shader.SetGlobalVector(FootId, foot > 0 ? new Vector4((foot + 4) / high, (foot + 72) / high, 0, 0) : Vector4.zero);
        }

        /// <summary>The streams run on, and where a plate arrives a shard of the mind lights up.</summary>
        void Streams(float dt)
        {
            Head head = LifeDesk.Head;
            int each = SystemInfo.deviceType == DeviceType.Handheld ? 12 : 18;
            for (int i = 0; i < shape.Count; i++)
            {
                float narrow = 1 - open[i];
                // the narrower the hole, the faster; turns of the whole way a second
                phase[i] = Mathf.Repeat(phase[i] + dt * (0.045f + 0.36f * narrow * narrow) * (shape.Reach[i] ? 1 : 0.55f), 1);
                if (!shape.Reach[i] || narrow < 0.12f || head == null || head.Shape == null) continue;
                int plate = (int)(phase[i] * each);
                if (plate == arrived[i]) continue;
                arrived[i] = plate;
                // from the side the stream comes in
                Vector3 from = NarrowShape.Polar(1, shape.At[i] + 0.9f * Mathf.Sin(plate * 2.4f + i), 0.55f * Mathf.Sin(plate * 1.7f));
                head.Light(from, NarrowWords.Pale, (0.15f + 0.4f * narrow) * light[i]);
            }
        }
    }
}
