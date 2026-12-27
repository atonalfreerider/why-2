using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// "What may become of it?", asked of one thing. Its crown comes forward out of the tree and stands as it is today; out of it steps the field
    /// of what may be left of it in the year one looks at, on the same ground and to the same scale. The tree stays where it is behind a veil.
    /// Now and then one single future plays over the field (<see cref="ChainFatePlay"/>). A second thing one picks comes beside the first; so do a
    /// land and a nurse, who have no place in the tree (<see cref="ChainFateOthers"/>). <see cref="ChainScene"/> says when it is on.
    /// </summary>
    public sealed class ChainFateStage : GraphLayer
    {
        public override int Order => 91;

        /// <summary>How far the camera stands off, how far the veil is before all that stands on the tree, and how far from the tree the stage may be.</summary>
        const float Off = 2.4f, Veiled = 2.6f, Before = 10;

        /// <summary>How long a crown is on its way to its place, when the field steps out of it, and when the years begin to run.</summary>
        const float Comes = 1.5f, Steps = 1.25f, Runs = 2.7f;

        /// <summary>So soon after something was chosen a click is still the second half of the one that chose it.</summary>
        const float Twice = 0.45f;

        /// <summary>A crown whose money nobody has counted has so many leaves.</summary>
        const int Uncounted = 100;

        /// <summary>One crown on its stem: as it is today, or as it may be.</summary>
        internal sealed class Stand
        {
            public Transform Place;
            public MeshRenderer Crown, Wood, One;
            public Head Holds;   // who holds the crown up, where a person stands and not a thing
            public MoatRings Rings;

            /// <summary>Where it stands on the stage; where it comes from, and how large it is there.</summary>
            public Vector3 At, From;

            public float Small = 1, Came, Wait;

            /// <summary>It comes out of the tree, and its stem grows down to the ground when it has arrived; or it grows where it stands; or whole, out of the crown beside it.</summary>
            public bool Bare, Grows;
        }

        /// <summary>One thing on the stage.</summary>
        internal sealed class Thing
        {
            public ChainNet.Node Node;
            public ChainField.Fate Fate;
            public ChainField.Moat Moat;

            /// <summary>A land or a person; null for a thing of the tree.</summary>
            public ChainFateOther Other;

            public bool Person => Other != null && Other.Person;

            /// <summary>What stays with it, or comes in, $bn a year; what one leaf is, $bn; how many it has; which part of them is gold. Nobody has counted its money: 0.</summary>
            public double Usd, Each;

            public int Leaves;
            public float Gold, Radius;
            public Vector3 Works;

            /// <summary>How deep its moat is, of what, and where it is worn; the same in every year: how moats change nobody has counted.</summary>
            public MoatRings.Shape Moats;

            public readonly Stand Today = new Stand(), Then = new Stand();
            public ChainFateCrown Made;
            public Task Making;
            public Mesh Crown, Wood;
            public int Row;

            public bool Ready => Today.Place != null || Then.Place != null;

            /// <summary>How high the middle of its crown is on the stage.</summary>
            public float Middle;

            /// <summary>Of its leaves that are lost in ten years the part that had let go, a twentieth of a second apart: so each knows how long it has been falling.</summary>
            readonly float[] let = new float[31];

            int last;
            float since;

            /// <summary>The part of them that has let go now, half a second ago, one, and one and a half.</summary>
            public Vector4 Gone(float now, float dt)
            {
                for (since += dt; since >= 0.05f; since -= 0.05f) let[last = (last + 1) % let.Length] = now;
                float Ago(int steps) => let[(last - steps + let.Length) % let.Length];
                return new Vector4(now, Ago(10), Ago(20), Ago(30));
            }

            /// <summary>What is gone by now lies there already.</summary>
            public void Lies(float gone) => Array.Fill(let, gone);
        }

        static readonly int CrownId = Shader.PropertyToID("_FaCrown"), IsId = Shader.PropertyToID("_FaIs"), ShowId = Shader.PropertyToID("_FaShow"), FallId = Shader.PropertyToID("_FaFall"),
            GoneId = Shader.PropertyToID("_FaGone"), DustId = Shader.PropertyToID("_FaDust"), OneId = Shader.PropertyToID("_FaOne"), SureId = Shader.PropertyToID("_ChSure");

        /// <summary>What is on the stage: the first thing, and the one beside it.</summary>
        internal static Thing First { get; private set; }

        internal static Thing Second { get; private set; }

        /// <summary>The stage, and how much of it is there.</summary>
        internal static Transform Root { get; private set; }

        internal static float Shown { get; private set; }

        /// <summary>The single future that plays over a field.</summary>
        internal static readonly ChainFatePlay Play = new ChainFatePlay();

        static ChainFateStage now;

        ChainField field;
        Material crown, wood;
        MeshRenderer ground, veil;
        Texture2D table;
        readonly float[] rows = new float[4 * ChainFate.Row];
        /// <summary>The most rings round one crown here.</summary>
        const int MostRings = 40;

        MaterialPropertyBlock props;
        Thing goneFirst, goneSecond;
        ChainNet.Node asked;
        bool follows;
        float[] ranks;
        readonly ChainFateView view = new ChainFateView();
        float clock, wrote = -1, high, wide, put;
        int turn;
        bool upright, ends;

        public override IEnumerable<string> RequiredTexts => new[] { FrontierFutures.Path, LifeRates.Path };

        string worlds, life;

        public override void Prepare(GraphContext ctx) => (worlds, life) = (ctx.Text(FrontierFutures.Path), ctx.Text(LifeRates.Path));

        public override void Upload(GraphContext ctx)
        {
            now = this;
            First = Second = null;
            Play.Stop();
            ChainFateWords.Reset();
            ChainFateOthers.Reset(worlds, life);
            Shown = 0;
            field = ChainField.Now;
            if (field?.Chances == null || ChainRoot.Transform == null) return;
            props = new MaterialPropertyBlock();
            ranks = new float[ChainState.Net.Nodes.Count];
            Root = new GameObject("Fate stage").transform;
            Root.SetParent(ChainRoot.Transform, false);
            Root.gameObject.SetActive(false);
            crown = new Material(Shader.Find("Why/ChFateCrown")) { name = "Fate crown" };
            wood = new Material(Shader.Find("Why/ChFateWood")) { name = "Fate stem" };
            // the veil is drawn after all that shines on the tree
            Material soil = new Material(Shader.Find("Why/ChFateGround")) { name = "Fate ground" }, dark = new Material(soil) { name = "Fate veil", renderQueue = (int)RenderQueue.Transparent + 300 };
            dark.EnableKeyword("CH_VEIL");
            dark.SetFloat("_Src", (float)BlendMode.SrcAlpha);
            dark.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha);
            dark.SetFloat("_Write", 0);
            ground = Renderer("FateGround", Root, Soil(), soil);
            veil = Renderer("FateVeil", Root, Sheet(), dark);
            table = new Texture2D(ChainFate.Row, 4, TextureFormat.RFloat, false, true) { name = "Fate chances", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            ChainState.PickedChanged += Picked;
            FrontierState.LensChanged += lens =>
            {
                if (lens == Lens.Future) Picked();
                else End();
            };
            ChainScene.Changed += (was, scene) =>
            {
                if (scene == Scene.Fate) Enter();
                else if (was == Scene.Fate) Leave(scene);
            };
            FrontierShots.Setting("story", v =>
            {
                Play.Quiet = v == "none";
                Play.Only = int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int own) ? own : -1;
                if (Play.Only >= 0) Play.Soon();
            });
            FrontierShots.Setting("beside", v => Ask(Known(v)));
            FrontierShots.Setting("alone", v =>
            {
                End();
                FrontierState.Lens = Lens.Future;
                Ask(Known(v));
            });
        }

        static ChainNet.Node Known(string id)
        {
            ChainFateOthers.Wait();
            return ChainFateOthers.Of(id)?.Node ?? ChainState.Net.Of(id);
        }

        // ---------------------------------------------------------------- who is on it

        /// <summary>The future of a thing of the tree, of a land or of a person; null where nobody has counted it.</summary>
        ChainField.Fate FateOf(ChainNet.Node n) => n == null ? null : ChainFateOthers.Of(n)?.Fate ?? field.FateOf(n);

        /// <summary>Something was picked: under this lens it is asked what may become of it; while the scene is on it comes beside what is there.</summary>
        void Picked()
        {
            if (follows) return;
            ChainNet.Node n = ChainState.Picked ?? ChainFateOthers.Land(ChainState.Land)?.Node;
            if (n == null)
            {
                End();
                return;
            }

            if (ChainScene.Now != Scene.Fate)
            {
                if (FrontierState.Lens == Lens.Future && FrontierMode.Now == Mode.Why && FateOf(n) != null && ChainState.Net.Today && ChainState.Shock == null) ChainScene.Begin(Scene.Fate);
                return;
            }

            if (First != null && First.Node == n && Second == null) return;
            if (FateOf(n) == null) End();
            else if (Second != null && (Second.Node == n || First.Node == n)) Put(n, null);
            else Put(First.Node, n);
        }

        static readonly List<ChainNet.Node> offered = new List<ChainNet.Node>(8);

        /// <summary>
        /// The few that one word brings: beside what stands on the stage, or as the first. A firm with a deep moat and one without, a trade, a
        /// land and somebody at work; beside China America.
        /// </summary>
        internal static List<ChainNet.Node> Offered()
        {
            offered.Clear();
            if (now == null || !ChainFateOthers.Ready) return offered;
            bool on = ChainScene.Now == Scene.Fate && First != null;
            bool Here(ChainNet.Node n) => on && (First.Node == n || Second != null && Second.Node == n);
            ChainNet.Node china = ChainFateOthers.Of("china")?.Node;
            void Add(ChainNet.Node n)
            {
                if (n != null && !Here(n)) offered.Add(n);
            }

            Add(ChainState.Net.Of("nvidia"));
            Add(ChainState.Net.Of("openai"));
            Add(ChainState.Net.Of("shops"));
            Add(Here(china) ? ChainFateOthers.Of("america")?.Node : china);
            Add(ChainFateOthers.Nurse?.Node);
            // four at most: the trade can wait
            if (offered.Count > 4) offered.Remove(ChainState.Net.Of("shops"));
            return offered;
        }

        /// <summary>Somebody wants to look at this: beside what is on the stage, or first of all.</summary>
        internal static void Ask(ChainNet.Node n)
        {
            if (now == null || now.FateOf(n) == null) return;
            if (ChainScene.Now == Scene.Fate && First != null)
            {
                if (ChainFateOthers.Of(n) != null || ChainState.Picked == n) now.Put(First.Node, n);
                else FrontierState.Picked = ChainLayer.PickOf(n);
            }
            else if (!IsPicked(n) && PickOf(n) is Pick p) FrontierState.Picked = p;
            else
            {
                now.asked = n;
                ChainScene.Begin(Scene.Fate);
            }
        }

        /// <summary>A thing of the tree or a land as something to pick; null: somebody at work is none here.</summary>
        static Pick PickOf(ChainNet.Node n)
        {
            ChainFateOther other = ChainFateOthers.Of(n);
            return other == null ? ChainLayer.PickOf(n) : other.Person ? null : UI.FrontierPlaces.Land(other.Zone);
        }

        static bool IsPicked(ChainNet.Node n) => ChainState.Picked != null ? ChainState.Picked == n : ChainState.Land >= 0 && ChainFateOthers.Land(ChainState.Land)?.Node == n;

        /// <summary>One of two alone.</summary>
        internal static void Alone(ChainNet.Node n)
        {
            if (now == null || Second == null) return;
            if (ChainFateOthers.Of(n) != null || ChainState.Picked == n) now.Put(n, null);
            else FrontierState.Picked = ChainLayer.PickOf(n);
        }

        void Enter()
        {
            ChainNet.Node n = asked ?? ChainState.Picked ?? ChainFateOthers.Land(ChainState.Land)?.Node;
            asked = null;
            if (FateOf(n) == null) End();
            else Put(n, null);
        }

        /// <summary>Clears the stage and leaves picked what is.</summary>
        void End()
        {
            ends = true;
            ChainScene.End(Scene.Fate);
            ends = false;
        }

        void Put(ChainNet.Node a, ChainNet.Node b)
        {
            bool again = First != null && Shown > 0.2f;
            Clear(goneFirst);
            Clear(goneSecond);
            (goneFirst, goneSecond) = (First, Second);
            Play.Stop();
            touched = null;
            put = Time.unscaledTime;
            (First, Second) = (Of(a), b != null ? Of(b) : null);
            Follow();
            // side by side one leaf is worth the same on both, unless nothing of one would be left
            if (Second != null && First.Usd > 0 && Second.Usd > 0)
            {
                double each = Each(Math.Max(First.Usd, Second.Usd));
                if (Math.Min(First.Usd, Second.Usd) / each >= 12) First.Each = Second.Each = each;
            }

            upright = ChainRoot.Upright;
            clock = 0;
            wrote = -1;
            Lay(again);
            Root.gameObject.SetActive(true);
            // the tree is behind the veil: nobody picks in it what one does not see, and a click on nothing leads back to it
            FrontierPicks.Only = this;
            if (!again) ChainFate.Start(ChainFate.Want > 0 ? ChainFate.Want : ChainFate.Last, Runs);
        }

        /// <summary>What is picked is always one of those on the stage, so that the way back over them names it.</summary>
        void Follow()
        {
            if (IsPicked(First.Node) || Second != null && IsPicked(Second.Node)) return;
            Pick p = PickOf(First.Node) ?? (Second != null ? PickOf(Second.Node) : null);
            if (p == null && ChainState.Picked == null && ChainState.Land < 0) return;
            follows = true;
            FrontierState.Picked = p;
            follows = false;
        }

        Thing Of(ChainNet.Node n)
        {
            ChainFateOther other = ChainFateOthers.Of(n);
            ChainField.Fate f = FateOf(n);
            Vector4 leaves = other == null ? ChainForm.Now.Leaves(n) : Vector4.zero;
            bool sells = ChainFate.Sells(f);
            double usd = other != null ? other.Usd : sells ? n.usd : ChainTreeLaw.Leaves(n);
            Thing t = new Thing
            {
                Node = n, Fate = f, Other = other, Moat = other != null ? other.Moat : field.Of(n), Usd = usd, Each = Each(usd), Gold = sells || leaves.x <= 0 ? 0 : Mathf.Clamp01(leaves.y / leaves.x),
                Works = new Vector3(n.works[0], n.works[1], n.works[2])
            };
            t.Moats = new MoatRings.Shape
            {
                Years = ChainMoatWords.Rows(t.Moat), Kinds = ChainMoatWords.Code(t.Moat?.kinds), Worn = MoatRings.Bite(t.Moat), Side = -0.3f * Mathf.PI,
                Loose = t.Moat != null && t.Moat.trend < 0 ? 1 : 0, Seed = 1.3f, Count = -100
            };
            return t;
        }

        /// <summary>What one leaf is, so that a crown has some 60 to 600 of them: a tenth, one, ten billion dollars.</summary>
        static double Each(double usd)
        {
            double each = 1;
            if (usd <= 0) return each;
            while (usd / each >= 600) each *= 10;
            while (usd / each < 60) each /= 10;
            return each;
        }

        /// <summary>How much further out than today's edge the field goes, as far as one looks.</summary>
        static float Reach(Thing t) => Mathf.Sqrt(Mathf.Max(1.6f, ChainFate.Times(t.Fate, 92, ChainFate.Last)));

        /// <summary>Half of what lies between two places where crowns stand: so far out the rings of one may go.</summary>
        float Half(bool two) => (two ? upright ? 0.235f : 0.092f : upright ? 0.195f : 0.165f) * wide;

        /// <summary>The places on the stage, in units from its middle.</summary>
        void Lay(bool again)
        {
            bool two = Second != null;
            high = 2 * Off * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f);
            wide = high * Mathf.Min(ScreenLayout.Aspect, 1.9f);
            // the ground; the middle of a crown, and of one that somebody holds up; how broad a crown may be, and how far its field may go
            float floor, middle, held, most, room;
            if (upright)
            {
                // one thing alone has more words under it
                float up = two ? 0 : 0.017f;
                (floor, middle, held) = ((up - 0.063f) * high, (up + 0.098f) * high, (up + 0.116f) * high);
                (most, room) = two ? (0.140f * wide, 0.238f * wide) : (0.150f * wide, 0.285f * wide);
            }
            else
            {
                (floor, middle, held) = (-0.232f * high, 0.082f * high, 0.135f * high);
                (most, room) = two ? (0.118f * high, 0.230f * high) : (0.150f * high, 0.330f * high);
            }

            // the same scale for both: a leaf is as large here as there
            for (int k = 0; k < 2; k++)
            {
                Thing t = k == 0 ? First : Second;
                if (t == null) continue;
                t.Leaves = t.Usd > 0 ? Mathf.Clamp(Mathf.RoundToInt((float)(t.Usd / t.Each)), 3, 700) : Uncounted;
                // what it stands in has room for its rings as well
                t.Radius = Mathf.Min(most * (t.Person ? 0.74f : 1), room / Reach(t), Half(two) / (1.25f + 0.07f * MoatRings.Rings(t.Moats.Years)));
                t.Middle = t.Person ? held : middle;
            }

            if (two && First.Each == Second.Each && First.Usd > 0 && Second.Usd > 0)
            {
                float leaf = Mathf.Min(First.Radius / Mathf.Sqrt(First.Leaves), Second.Radius / Mathf.Sqrt(Second.Leaves));
                First.Radius = leaf * Mathf.Sqrt(First.Leaves);
                Second.Radius = leaf * Mathf.Sqrt(Second.Leaves);
            }

            float[] at = upright ? two ? new[] { 0, -0.245f, 0, 0.245f } : new[] { -0.290f, 0.185f, 0, 0 } : two ? new[] { -0.290f, -0.108f, 0.135f, 0.330f } : new[] { -0.180f, 0.155f, 0, 0 };
            for (int k = 0; k < 2; k++)
            {
                if ((k == 0 ? First : Second) is Thing t) (t.Today.At, t.Then.At) = (new Vector3(at[2 * k] * wide, t.Middle, 0), new Vector3(at[2 * k + 1] * wide, t.Middle, 0));
            }

            // from ring to ring is as far on every one that stands here; the last stays within the room of its crown
            float step = (upright ? 0.0080f : 0.0105f) * high;
            for (int k = 0; k < 2; k++)
            {
                if ((k == 0 ? First : Second) is Thing t && t.Moats.Years > 0) step = Mathf.Min(step, Mathf.Max(0.0022f * high, (Half(two) - 1.25f * t.Radius) / MoatRings.Rings(t.Moats.Years)));
            }

            ground.transform.localPosition = new Vector3(0, floor, 0);
            Place();
            for (int k = 0; k < 2; k++)
            {
                Thing t = k == 0 ? First : Second;
                if (t == null) continue;
                t.Row = 2 * k;
                Rise(t, k, again);
                // round the crown, in the plane of its rim, which is tipped toward who looks (ChainPad)
                float broad = 1.16f * t.Radius, tall = 0.86f * t.Radius;
                t.Moats.Middle = new Vector3(0, (ChainPad.Middle + ChainPad.Hollow) * tall, 0);
                (t.Moats.Inner, t.Moats.Step, t.Moats.Broad, t.Moats.Thick) = (1.05f * broad + 0.5f * step, step, 0.66f * step, 0.3f * step);
                t.Moats.Rise = ChainPad.Tip / ChainPad.Deep * tall / broad;
                Make(t, t.Middle - floor);
            }

            view.Fly(GraphRoot.Instance.Rig, to, again ? 0.6f : 1.5f);
        }

        /// <summary>Where its crowns come from: out of the tree, or from where they stood until now; who has no place there grows on the stage.</summary>
        void Rise(Thing t, int k, bool again)
        {
            Thing was = goneFirst?.Node == t.Node ? goneFirst : goneSecond?.Node == t.Node ? goneSecond : null;
            if (again && was != null && was.Ready)
            {
                (Vector3 at, float size) Of(Stand s) => s.Place != null ? (s.Place.localPosition, s.Place.localScale.x * was.Radius / t.Radius) : (was.Then.Place.localPosition, was.Then.Place.localScale.x * was.Radius / t.Radius);
                (t.Today.From, t.Today.Small) = Of(was.Today);
                (t.Then.From, t.Then.Small) = Of(was.Then);
                t.Lies(Lost(t));
                return;
            }

            Stand first = upright && Second != null ? t.Then : t.Today;
            if (t.Other != null)
            {
                first.From = first.At;
                first.Grows = true;
            }
            else
            {
                ChainGpu gpu = ChainGpu.Now;
                int i = t.Node.Index;
                first.From = Root.InverseTransformPoint(ChainRoot.ToWorld(gpu.At[i]));
                first.Small = Mathf.Max(0.05f, gpu.Reach[i] / (1.16f * t.Radius));
                first.Bare = true;
            }

            first.Wait = again ? 0.1f : t.Other != null ? 0.7f : 0;
            if (first == t.Then) return;
            t.Then.From = t.Today.At;
            t.Then.Wait = first.Wait + Steps;
        }

        static void Make(Thing t, float under)
        {
            ChainFateCrown made = t.Made = new ChainFateCrown(t.Node.Index, t.Leaves, t.Radius, under, t.Person);
            ChainField.Fate fate = t.Fate;
            ChainNet.Node node = t.Node;
            float gold = t.Gold;
            int fewer = ChainLeavesLayer.Few;
            t.Making = Task.Run(() =>
            {
                made.Grow((s, its) =>
                {
                    float most = 0;
                    foreach (int y in ChainFate.Stops)
                    {
                        float kept = ChainFate.Kept(node, y), left = 1 - gold + gold * kept;
                        most = Mathf.Max(most, ChainFate.Chance(fate, s * (its ? left / kept : left), y));
                    }

                    return most;
                }, gold, fate.gone[fate.gone.Length - 1], fewer);
                made.Stand(fewer);
            });
        }

        /// <summary>
        /// The stage lies right before the camera of the first view, so that the tree stays where it is; on a screen held upright that is too far
        /// off, since only near the tree the present has the screen (FrontierRoot.HasScreen).
        /// </summary>
        CameraPose to;

        void Place()
        {
            CameraPose open = ChainRoot.Opening();
            Quaternion look = Quaternion.Euler(open.Pitch, open.Yaw, 0);
            to = new CameraPose { Target = open.Target - look * Vector3.forward * Mathf.Min(open.Distance - Off, Before), Distance = Off, Pitch = open.Pitch, Yaw = open.Yaw };
            Stay();
            ChainGpu gpu = ChainGpu.Now;
            float front = 0;
            for (int i = 0; i < gpu.At.Length; i++)
            {
                if (gpu.Reach[i] > 0) front = Mathf.Min(front, gpu.At[i].z - gpu.Reach[i]);
            }

            veil.transform.localPosition = new Vector3(0, 0, Mathf.Max(0.8f, Root.InverseTransformPoint(ChainRoot.Still(new Vector3(0, 0, front - Veiled))).z));
        }

        /// <summary>
        /// The stage hangs in the tree, and the tree is still small and far off when one comes from somebody it had drawn back behind: while it
        /// returns the stage keeps its own place and size.
        /// </summary>
        void Stay()
        {
            Transform tree = ChainRoot.Transform;
            away = ChainRoot.Back > 0;
            Root.localScale = Vector3.one * (tree.parent.lossyScale.x / tree.lossyScale.x);
            Root.SetPositionAndRotation(to.Target, Quaternion.Euler(0, to.Yaw, 0));
        }

        /// <summary>The tree had not come back yet when the stage was put where it is.</summary>
        bool away;

        // ---------------------------------------------------------------- the hand, and the way out

        /// <summary>Before anything is written by the crowns: the camera is where the stage wants it, whoever else sent it somewhere in this frame.</summary>
        internal static void Steady()
        {
            if (now != null && First != null && ChainScene.Now == Scene.Fate) now.view.Hold(GraphRoot.Instance.Rig);
        }

        /// <summary>A hand turns the crowns round their stems, lets go of them, and comes nearer with the wheel or with two fingers.</summary>
        internal static void Pull(float points) => now?.view.Pull(points);

        internal static void LetGo() => now?.view.LetGo();

        internal static void Zoom(float times, Vector2 at) => now?.view.Zoom(times, at);

        /// <summary>The crowns are turned: their outline is not that of the front.</summary>
        internal static bool Turning => now != null && now.view.Moves;

        /// <summary>The thing one of whose crowns is at this place of the screen, or null.</summary>
        internal static Thing At(Vector2 screen)
        {
            if (Root == null || Shown < 0.75f) return null;
            Camera cam = GraphRoot.Instance.Rig.Cam;
            for (int k = 0; k < 4; k++)
            {
                Thing t = k < 2 ? First : Second;
                Stand s = t == null ? null : k % 2 == 0 ? t.Then : t.Today;
                if (s?.Place == null || t.Made == null) continue;
                Vector2 middle = cam.WorldToScreenPoint(s.Place.position), edge = cam.WorldToScreenPoint(s.Place.position + cam.transform.right * t.Made.Broad);
                float wide = (edge.x - middle.x) * (s == t.Then ? Mathf.Sqrt(Mathf.Max(1, ChainFate.Times(t.Fate, 80, ChainFate.Years))) : 1), tall = wide * t.Made.Tall / t.Made.Broad;
                Vector2 off = screen - middle;
                if (wide > 0 && off.x * off.x / (wide * wide) + off.y * off.y / (tall * tall) < 1.1f) return t;
            }

            return null;
        }

        /// <summary>A click: on a crown one of its futures plays at once; beside it one is out of here, back at the whole tree.</summary>
        internal static void Click(Vector2 screen)
        {
            if (now == null || Time.unscaledTime - now.put < Twice) return;
            Thing t = At(screen);
            if (t == null) ChainScene.Leave();
            else now.touched = t;
        }

        /// <summary>Whose future was asked for by hand.</summary>
        Thing touched;

        void Leave(Scene next)
        {
            touched = null;
            view.LetGo();
            if (ReferenceEquals(FrontierPicks.Only, this)) FrontierPicks.Only = null;
            Silence(false);
            Play.Stop();
            if (next != Scene.None && next != Scene.Stop || FrontierMode.Now != Mode.Why || !FrontierRoot.Here) return;
            // who goes out of it while the question stands comes back to where it is asked of all
            if (next == Scene.None && !ends && FrontierState.Lens == Lens.Future && ChainState.Net.Today && FrontierState.Picked != null)
            {
                follows = true;
                FrontierState.Picked = null;
                follows = false;
            }

            GraphRoot.Instance.Rig.FlyTo(ChainState.Main != null || ChainState.Land >= 0 ? ChainView.Lit() : ChainRoot.Opening(), 1.5f);
        }

        static readonly List<(int, string)> nobody = new List<(int, string)>();

        /// <summary>
        /// While the stage is on the names of the tree are lent to it, and it lets none of them speak, whoever asks for one meanwhile. After it
        /// everybody has again what they had, and what is picked the place that was asked for it.
        /// </summary>
        void Silence(bool on)
        {
            if (on)
            {
                if (!ChainLentNames.Has(this))
                {
                    Array.Clear(ranks, 0, ranks.Length);
                    ChainLentNames.Take(this, nobody);
                }

                for (int i = 0; i < ranks.Length; i++)
                {
                    if (ChainNames.Ranks[i] == 0) continue;
                    ranks[i] = ChainNames.Ranks[i];
                    ChainNames.Rank(i, 0);
                }

                return;
            }

            if (!ChainLentNames.Has(this)) return;
            ChainLentNames.GiveBack(this);
            if (ChainState.Picked is ChainNet.Node n && ranks[n.Index] > 0) ChainNames.Rank(n.Index, ranks[n.Index]);
        }

        // ---------------------------------------------------------------- every frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Root == null) return;
            // a land may have been picked before it was worked out what may become of it
            if (ChainFate.Asked && ChainFateOthers.Tick() && ChainScene.Now == Scene.None && ChainState.Land >= 0) Picked();
            if (First == null) return;
            if (away) Stay();
            float dt = GraphTime.Delta;
            bool on = ChainScene.Now == Scene.Fate;
            // the tree stays until there is something to look at in its place
            if (!on || Shown > 0 || First.Ready) Shown = Mathf.MoveTowards(Shown, on ? 1 : 0, (on ? 1.1f : 2.4f) * dt);
            if (Shown <= 0 && !on)
            {
                Clear(First);
                Clear(Second);
                Clear(goneFirst);
                Clear(goneSecond);
                First = Second = goneFirst = goneSecond = null;
                ChainFateWords.Reset();
                Root.gameObject.SetActive(false);
                return;
            }

            if (on)
            {
                if (upright != ChainRoot.Upright) Put(First.Node, Second?.Node);
                Silence(true);
                view.Tick(rig, First.Making != null && goneFirst == null, dt);
            }

            clock += dt;
            if (First.Making != null || Second?.Making != null)
            {
                // what stood here stays until what comes is made
                if ((First.Making?.IsCompleted ?? true) && (Second?.Making?.IsCompleted ?? true))
                {
                    Clear(goneFirst);
                    Clear(goneSecond);
                    goneFirst = goneSecond = null;
                    Build(First);
                    if (Second != null) Build(Second);
                    clock = 0;
                }
            }

            Tell(dt);
            ChainFateWords.Tick();
            Write();
            float light = Ease(Shown);
            props.Clear();
            props.SetVector(ShowId, new Vector4(light, 1, 0, 0));
            ground.SetPropertyBlock(props);
            props.SetVector(ShowId, new Vector4(light, 1, 0, 0));
            veil.SetPropertyBlock(props);
            for (int k = 0; k < 2; k++)
            {
                Thing t = k == 0 ? First : Second;
                if (t == null || !t.Ready) continue;
                Draw(t, t.Today, false, dt);
                Draw(t, t.Then, true, dt);
            }
        }

        static float Ease(float t) => t * t * (3 - 2 * t);

        void Build(Thing t)
        {
            if (t.Making == null) return;
            if (t.Making.IsFaulted) Debug.LogException(t.Making.Exception);
            t.Making = null;
            if (t.Made.Crown == null) return;
            t.Crown = ChainFateCrown.MeshOf("Fate crown", t.Made.Crown, null);
            t.Wood = ChainFateCrown.MeshOf("Fate stem", t.Made.Wood, t.Made.WoodIndex);
            for (int k = 0; k < 2; k++)
            {
                Stand s = k == 0 ? t.Today : t.Then;
                if (k == 0 && upright && Second != null) continue;
                s.Place = new GameObject(t.Node.id + (k == 0 ? " today" : " then")).transform;
                s.Place.SetParent(Root, false);
                s.Crown = Renderer("FateCrown", s.Place, t.Crown, crown);
                if (k == 1)
                {
                    s.One = Renderer("FateOne", s.Place, t.Crown, crown);
                    s.One.enabled = false;
                }

                s.Wood = Renderer("FateStem", s.Place, t.Wood, wood);
                if (t.Moats.Years > 0) s.Rings = new MoatRings(s.Place, "FateRings", 22, MostRings, (int)RenderQueue.AlphaTest + 19);

                if (t.Made.Held) s.Holds = HeadOfPerson(s.Place, t);
            }

            t.Made.Crown = t.Made.Wood = null;
        }

        /// <summary>
        /// Who holds the crown up: a head with the mind in it (Heads/Head.cs; no bodies), from the ground to the cup, which rests
        /// over its vault.
        /// </summary>
        static Head HeadOfPerson(Transform place, Thing t)
        {
            Head head = new Head(place, t.Node.Index % 2 == 0 ? "woman" : "man", PeoplesData.Blue, 2470, "FateHead");
            float size = 1.07f * (t.Made.Foot - t.Made.Ground) / (head.Shape.Crown.y - head.Shape.Neck.y);
            head.Place(new Vector3(0, t.Made.Ground - head.Shape.Neck.y * size, 0), Quaternion.identity, size);
            return head;
        }

        /// <summary>The head is turned to where the years run, to the right, and a little to the viewer, and lives.</summary>
        static void Hold(Head head, float light)
        {
            Transform eye = GraphRoot.Instance.Rig.Cam.transform;
            head.Root.rotation = PeoplesView.Profile(head.Root.position, eye.position, Vector3.up, 24);
            head.Alpha = light;
            head.Tick();
        }

        void Draw(Thing t, Stand s, bool then, float dt)
        {
            if (s.Place == null) return;
            if (clock > s.Wait) s.Came = Mathf.MoveTowards(s.Came, 1, dt / Comes);
            float way = Ease(s.Came), size = Mathf.Lerp(s.Small, 1, way), ahead = then ? ChainFate.Years / ChainFate.Last : 0;
            // out of the tree it comes in a bow, over what stands before it
            s.Place.localPosition = Vector3.Lerp(s.From, s.At, way) + new Vector3(0, s.Bare ? 0.5f * way * (1 - way) : 0, 0);
            s.Place.localScale = new Vector3(size, size, size);
            float light = Ease(s.Bare ? Mathf.Clamp01(3 * Shown) : Shown) * (clock > s.Wait || !then ? 1 : 0), grown = s.Bare ? Ease(Mathf.Clamp01((s.Came - 0.55f) / 0.45f)) : s.Grows ? Ease(Mathf.Clamp01(s.Came / 0.65f)) : 1;
            float full = s.Grows ? Ease(Mathf.Clamp01((s.Came - 0.45f) / 0.55f)) : 1;
            bool there = light > 0;
            if (s.Crown.enabled != there) s.Crown.enabled = s.Wood.enabled = there;
            if (s.Rings != null) s.Rings.Shown = there && (grown > 0 || s.Bare);
            if (s.Holds != null) s.Holds.Shown = there && grown > 0;
            if (!there) return;
            if (s.Holds != null) Hold(s.Holds, light * grown);
            ChainFateCrown made = t.Made;
            float turned = view.Turned * Mathf.Deg2Rad;
            s.Place.localRotation = Quaternion.Euler(0, view.Turned, 0);
            bool played = then && Play.Of == t;
            Vector4 stands = new Vector4(t.Works.x, t.Works.y, t.Gold, t.Row + (then ? 1 : 0)), fall = new Vector4(made.Ground, 1.45f * made.Broad, Mathf.Cos(turned), Mathf.Sin(turned));
            // today's edge stands over what may come, so that more and less can be told apart; it is the outline from the front, and goes when the crown turns
            float edge = then ? Mathf.Clamp01(3 * ahead) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4, 12, Mathf.Abs(view.Turned)))) : 0;
            props.Clear();
            props.SetTexture(SureId, table);
            props.SetVector(CrownId, new Vector4(made.Broad, made.Tall, made.Leaf, made.Leaves));
            props.SetVector(IsId, stands);
            props.SetVector(FallId, fall);
            if (s.One != null)
            {
                if (s.One.enabled != played) s.One.enabled = played;
                if (played)
                {
                    props.SetVector(ShowId, new Vector4(full, light, 0, 1));
                    props.SetVector(OneId, new Vector4(Play.Size, ChainFate.Kept(t.Node, Play.Year), Play.Ended, Play.Seen));
                    s.One.SetPropertyBlock(props);
                }
            }

            props.SetVector(OneId, Vector4.zero);
            props.SetVector(ShowId, new Vector4(full, played ? light * Play.Light : light, edge, ahead));
            props.SetVector(DustId, new Vector4(made.PerLeaf, made.PerNew, played ? Play.Field : 1, 0));
            props.SetVector(GoneId, then ? t.Gone(Lost(t), dt) : Vector4.zero);
            s.Crown.SetPropertyBlock(props);
            props.Clear();
            props.SetVector(ShowId, new Vector4(grown, light, s.Bare ? 1 : 0, 0));
            props.SetVector(IsId, stands);
            s.Wood.SetPropertyBlock(props);
            if (s.Rings == null) return;
            // what grows here spreads from the middle; and once it stands a light runs out over its rings and counts them, now and then again
            MoatRings.Shape ring = t.Moats;
            ring.Light = 2.1f * light;
            ring.Open = s.Bare ? 1 : grown;
            int rings = MoatRings.Rings(ring.Years);
            float each = Mathf.Clamp(1.9f / rings, 0.11f, 0.45f), run = Mathf.Repeat(clock - s.Wait - Comes - 0.3f, rings * each + 15);
            ring.Count = s.Came < 1 ? -100 : run / each - 1;
            s.Rings.Clear();
            s.Rings.Add(ring);
            s.Rings.Draw();
        }

        /// <summary>Of the leaves that are lost in ten years, the part that is lost in the year one looks at.</summary>
        static float Lost(Thing t) => ChainFate.Gone(t.Fate, ChainFate.Years) / Mathf.Max(1e-4f, ChainFate.Gone(t.Fate, ChainFate.Last));

        /// <summary>The chances: a row for every crown, today's and then the one of the year one looks at.</summary>
        void Write()
        {
            if (wrote == ChainFate.Years) return;
            wrote = ChainFate.Years;
            for (int n = 0; n < 2; n++)
            {
                Thing t = n == 0 ? First : Second;
                if (t == null) continue;
                int at = t.Row * ChainFate.Row;
                ChainFate.Fill(rows, at);
                ChainFate.Fill(t.Fate, ChainFate.Kept(t.Node, wrote), wrote, rows, at + ChainFate.Row);
            }

            table.SetPixelData(rows, 0);
            table.Apply(false, false);
        }

        /// <summary>One future after another, now of one thing and now of the other; at once when a crown is touched.</summary>
        void Tell(float dt)
        {
            bool stands = ChainScene.Now == Scene.Fate && First.Ready && First.Then.Came >= 1 && (Second == null || Second.Ready && Second.Then.Came >= 1);
            if (touched != null && ChainFate.Want < ChainFate.Last) ChainFate.Look(ChainFate.Last);
            bool may = stands && ChainFate.Settled && ChainFate.Years >= ChainFate.Last - 0.01f;
            if (may && touched != null)
            {
                Play.Begin(touched);
                touched = null;
            }

            bool none = Play.Of == null;
            Play.Tick(may && (!view.Moves || Play.Of != null), Second != null && turn % 2 == 1 ? Second : First, dt);
            if (none && Play.Of != null) turn++;
        }

        // ---------------------------------------------------------------- meshes

        MeshRenderer Renderer(string called, Transform parent, Mesh mesh, Material material)
        {
            MeshRenderer r = AddMesh(called, mesh, material);
            r.transform.SetParent(parent, false);
            return r;
        }

        /// <summary>The ground, cut: a face of life to stand on, its edge, matter under it, and a few layers of slivers; gone toward both sides.</summary>
        static Mesh Soil()
        {
            bool few = ChainLeavesLayer.Few > 1;
            float wide = few ? 1.0f : 2.6f;
            System.Random chance = new System.Random(5);
            float Next() => (float)chance.NextDouble();
            float Off() => 2 * Next() - 1;
            List<Vector3> at = new List<Vector3>(), look = new List<Vector3>();
            List<Vector4> of = new List<Vector4>(), side = new List<Vector4>();

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 way, int tier, float bright, float crest)
            {
                way = (way + 0.55f * new Vector3(Off(), Off(), Off())).normalized;
                float own = Next(), x = (a.x + b.x + c.x) / (3 * wide), fades = Mathf.Max(0, 1 - x * x);
                Vector3[] p = { a, b, c };
                for (int k = 0; k < 3; k++)
                {
                    at.Add(p[k]);
                    look.Add(way);
                    of.Add(new Vector4(k, tier, own, bright * fades * Mathf.Sqrt(fades)));
                    side.Add(new Vector4(0, 0, crest));
                }
            }

            void Band(int across, float y0, float y1, float z0, float z1, float rough, Vector3 way, int tier, float bright, float crest)
            {
                float[] x = new float[across + 2], upY = new float[across + 2], downY = new float[across + 2];
                for (int i = 0; i <= across + 1; i++)
                {
                    x[i] = i == 0 ? -wide : i > across ? wide : wide * (-1 + 2f * (i + 0.7f * Off()) / (across + 1));
                    float wave = 0.004f * Mathf.Sin(5 * x[i] + 1) + 0.003f * Mathf.Sin(13 * x[i]);
                    upY[i] = wave + y0 + 0.35f * rough * Off();
                    downY[i] = wave + y1 + rough * Off();
                }

                for (int i = 0; i <= across; i++)
                {
                    Vector3 a = new Vector3(x[i], upY[i], z0), b = new Vector3(x[i + 1], upY[i + 1], z0), c = new Vector3(x[i], downY[i], z1), d = new Vector3(x[i + 1], downY[i + 1], z1);
                    Face(a, b, i % 2 == 0 ? c : d, way, tier, bright, crest);
                    Face(i % 2 == 0 ? b : a, d, c, way, tier, bright, 0);
                }
            }

            int n = few ? 26 : 64;
            Vector3 front = new Vector3(0, 0.25f, -1);
            Band(n, 0.004f, 0.002f, 0.12f, -0.09f, 0.002f, Vector3.up, 1, 0.85f, 0);
            Band(n, 0.002f, -0.011f, -0.09f, -0.10f, 0.003f, front, 1, 1, 1);
            Band(n, -0.014f, -0.034f, -0.10f, -0.11f, 0.007f, front, 0, 1.2f, 0.7f);
            float deep = 0.034f;
            for (int layer = 0; layer < 4; layer++)
            {
                deep += 0.026f + 0.014f * layer;
                for (int i = 0; i < n - 10 * layer; i++)
                {
                    float x = wide * Off(), half = 0.006f + 0.016f * Next(), y = -deep + 0.006f * Off();
                    Face(new Vector3(x - half, y, 0), new Vector3(x + half, y + 0.003f * Off(), 0), new Vector3(x + half * Off(), y - 0.009f * (0.5f + Next()), 0), front, 0, (0.8f - 0.16f * layer) * (0.4f + 0.6f * Next()), 0.6f);
                }
            }

            Mesh mesh = new Mesh { name = "Fate ground", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetNormals(look);
            mesh.SetUVs(0, of);
            mesh.SetUVs(1, side);
            int[] index = new int[at.Count];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40);
            return mesh;
        }

        static Mesh Sheet()
        {
            const float w = 60, h = 40;
            Mesh mesh = new Mesh { name = "Fate veil" };
            mesh.SetVertices(new[] { new Vector3(-w, -h, 0), new Vector3(w, -h, 0), new Vector3(-w, h, 0), new Vector3(w, h, 0) });
            mesh.SetUVs(0, new List<Vector4> { default, default, default, default });
            mesh.SetIndices(new[] { 0, 1, 2, 2, 1, 3 }, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 120);
            return mesh;
        }

        static void Clear(Thing t)
        {
            if (t == null) return;
            t.Today.Rings?.Dispose();
            t.Then.Rings?.Dispose();
            t.Today.Rings = t.Then.Rings = null;
            if (t.Today.Place != null) Destroy(t.Today.Place.gameObject);
            if (t.Then.Place != null) Destroy(t.Then.Place.gameObject);
            t.Today.Place = t.Then.Place = null;
            if (t.Crown != null) Destroy(t.Crown);
            if (t.Wood != null) Destroy(t.Wood);
        }

        void OnDestroy()
        {
            Clear(First);
            Clear(Second);
            Clear(goneFirst);
            Clear(goneSecond);
            First = Second = null;
            Play.Stop();
            if (now == this) now = null;
            if (table != null) Destroy(table);
        }
    }
}
