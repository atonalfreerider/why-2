using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The rivers of whoever stands there: a hundred strands as strips that turn to the eye and single drops on the water, one mesh each for
    /// all rivers; the shader finds every place (PnRiver.shader). Beyond the person the river bends to the limb of the crown it comes from.
    /// </summary>
    public sealed class PersonRiverLayer : GraphLayer
    {
        public override int Order => 85;

        const int DropsWide = 9000, DropsPhone = 3000;

        public static PersonRiverLayer Now { get; private set; }

        /// <summary>The river of the one, and of the one beside them.</summary>
        public PersonRiver Own { get; private set; }

        public PersonRiver Other { get; private set; }

        Vector3[] strips;
        Vector4[] stripsMore, grainsMore;
        Vector3[] grains;
        int[] stripsTri, grainsTri;

        public override void Prepare(GraphContext ctx)
        {
            // places along a strand: close together where it parts round the body and meets the hands
            List<float> along = new List<float>();
            void Run(float a, float b, int n)
            {
                for (int i = 0; i < n; i++) along.Add(Mathf.Lerp(a, b, i / (float)n));
            }

            Run(-4.2f, -0.6f, 16);
            Run(-0.6f, 1.0f, 52);
            Run(1.0f, 2.6f, 14);
            int near = along.Count;
            // the first metre of the far way is where they part to those who pay
            Run(0, 0.09f, 13);
            Run(0.09f, 1, 29);
            along.Add(1);
            const int arms = 48;
            int one = along.Count + arms, n2 = PersonLaw.Strands * one * 2;
            strips = new Vector3[n2];
            stripsMore = new Vector4[n2];
            List<int> tri = new List<int>(PersonLaw.Strands * one * 6);
            int v = 0;
            for (int s = 0; s < PersonLaw.Strands; s++)
            {
                for (int k = 0; k < one; k++)
                {
                    bool river = k < along.Count;
                    float p = !river ? -100 + Mathf.Lerp(-PersonRiver.Meets, 1, (k - along.Count) / (arms - 1f)) : k < near ? along[k] : 100 + along[k];
                    float step = !river ? 0 : k < near ? 0.03f : 0.3f;
                    for (int side = -1; side <= 1; side += 2, v++)
                    {
                        strips[v] = new Vector3(s, p, side);
                        stripsMore[v] = new Vector4(step, 0, 0, 0);
                    }

                    if (k == along.Count - 1 || k == one - 1) continue;
                    int a = v - 2;
                    tri.Add(a);
                    tri.Add(a + 1);
                    tri.Add(a + 2);
                    tri.Add(a + 2);
                    tri.Add(a + 1);
                    tri.Add(a + 3);
                }
            }

            stripsTri = tri.ToArray();
            grains = new Vector3[DropsWide * 3];
            grainsMore = new Vector4[DropsWide * 3];
            grainsTri = new int[DropsWide * 3];
            for (int i = 0; i < DropsWide; i++)
            {
                float across = PersonLaw.Bell(PersonLaw.Chance(i, 41)), up = PersonLaw.Bell(PersonLaw.Chance(i, 42)), light = 0.05f + 0.14f * Mathf.Min(5, Mathf.Pow(1 - PersonLaw.Chance(i, 43), -1 / 2.4f) - 1);
                for (int c = 0; c < 3; c++)
                {
                    grains[3 * i + c] = new Vector3(Mathf.FloorToInt(PersonLaw.Chance(i, 44) * 99.99f), PersonLaw.Chance(i, 45), c);
                    grainsMore[3 * i + c] = new Vector4(across, up, 1, light);
                    grainsTri[3 * i + c] = 3 * i + c;
                }
            }
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (PersonRoot.Stage == null) return;
            Mesh strands = Build("PersonStrands", strips, stripsMore, stripsTri, stripsTri.Length), drops = Build("PersonDrops", grains, grainsMore, grainsTri, 3 * (PersonRoot.Phone ? DropsPhone : DropsWide));
            Own = new PersonRiver("River", PersonRoot.Stage, strands, drops);
            Other = new PersonRiver("RiverBeside", PersonRoot.Stage, strands, drops);
            strips = grains = null;
            stripsMore = grainsMore = null;
            stripsTri = grainsTri = null;
            Now = this;
        }

        static Mesh Build(string name, Vector3[] v, Vector4[] more, int[] tri, int corners)
        {
            Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetUVs(0, more);
            m.SetTriangles(tri, 0, corners, 0, false);
            m.bounds = new Bounds(new Vector3(0, 0, 6), new Vector3(60, 30, 60));
            m.UploadMeshData(true);
            return m;
        }

        // ---------------------------------------------------------------- the way of a river

        static Vector3 p0, p1, p2, p3;
        static float endWide;
        static bool dark;

        /// <summary>Where a river that no crown gives comes from, metres: out of the dark beside the Tree.</summary>
        public static Vector3 Dark => PersonRoot.Upright ? new Vector3(-1.7f, -0.4f, 13) : new Vector3(-0.4f, 0.3f, 13);

        /// <summary>The far part of the way for this frame: from where the river leaves the straight, up into the limb of its crown as that stands now.</summary>
        public static void Aim(float breadth, int which)
        {
            ChainNet.Node crown = PersonRoot.Crown(which);
            dark = crown == null || ChainGpu.Now == null;
            p0 = new Vector3(0, 0, 2.6f);
            float s = PersonRoot.Scale;
            if (dark)
            {
                p3 = Dark;
                endWide = 0.22f;
            }
            else
            {
                Vector3 foot = PersonRoot.OnStage(ChainGpu.Now.Foot[crown.Index]);
                p3 = foot;
                endWide = Mathf.Clamp(2.2f * ChainGpu.Now.Knot[crown.Index] * s / Mathf.Max(0.1f, breadth), 0.05f, 0.24f);
            }

            float far = Mathf.Max(0.5f, Vector3.Distance(p0, p3));
            p1 = p0 + new Vector3(0, 0, 0.42f * far);
            // into the crown from below, as its wood runs
            Vector3 down = new Vector3(0.10f * (p3.x > 0 ? -1 : 1), -0.9f, -0.62f);
            p2 = p3 + down.normalized * 0.38f * far;
            p2.y = Mathf.Max(p2.y, Mathf.Min(-0.05f, p3.y));
        }

        static Vector3 Bezier(float t)
        {
            float s = 1 - t;
            return s * s * s * p0 + 3 * s * s * t * p1 + 3 * s * t * t * p2 + t * t * t * p3;
        }

        /// <summary>The middle of the river so many metres upstream of the person, what is to the right there, how broad it still is, and how bright.</summary>
        public static void Way(float u, float x, float bend, out Vector3 at, out Vector3 right, out float wide, out float light)
        {
            if (u <= 2.6f)
            {
                float d = -u - 0.45f, side = d > 0 ? -0.16f * Mathf.Pow(d, 1.8f) * bend : 0;
                right = Vector3.right;
                if (d > 0)
                {
                    float slope = 0.16f * 1.8f * Mathf.Pow(d, 0.8f) * bend;
                    right = new Vector3(1, 0, -slope).normalized;
                }

                at = new Vector3(x + side, 0, u);
                wide = light = 1;
                return;
            }

            float t = Mathf.Clamp01((u - 2.6f) / (PersonRoot.Show.z - 2.6f));
            right = Vector3.Cross(Vector3.up, Bezier(Mathf.Min(1, t + 0.01f)) - Bezier(Mathf.Max(0, t - 0.01f)));
            right = right.sqrMagnitude < 1e-8f ? Vector3.right : right.normalized;
            wide = Mathf.Lerp(1, endWide, Mathf.SmoothStep(0, 1, Mathf.Pow(t, 0.72f)));
            at = Bezier(t) + right * (x * wide);
            light = dark ? 1 - Mathf.SmoothStep(0, 1, (t - 0.06f) / 0.70f) : 1 - Mathf.SmoothStep(0, 1, (t - 0.97f) / 0.03f);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null || PersonCast.Now == null || !PersonRoot.Stage.gameObject.activeSelf) return;
            float dt = GraphTime.Delta;
            for (int i = 0; i < 2; i++)
            {
                PersonRiver r = i == 0 ? Own : Other;
                PersonCast.One o = PersonCast.Now.Two[i];
                bool on = o.Self != null && o.There > 0.001f;
                r.Shown = on;
                if (!on)
                {
                    r.Of(null);
                    continue;
                }

                bool first = r.Self == null;
                r.Of(o.Self);
                r.Shift = o.Shift;
                r.Asleep = o.Self.Asleep && !o.Self.Owns;
                r.Body = o.Self.Owns ? 0 : 1 - Mathf.SmoothStep(0, 1, o.Asleep);
                r.Rest = Mathf.Lerp(PersonRoot.At(0.72f, 0.46f, 0.54f, 0.40f, 0.50f), i == 0 ? 0.62f : 0.54f, PersonRoot.Two) * Mathf.Lerp(1, 0.72f, o.Self.Owns ? 0 : o.Asleep) * Mathf.Lerp(1, 0.75f, PersonRoot.Near - 1) * PersonRoot.Ground;
                bool tall = PersonRoot.Upright;
                // into their own hands on a tall screen: dark under the wrists, where the questions stand
                // whoever owns has nothing in their hands to look into: there it runs on past what they own
                float large = Mathf.InverseLerp(1.2f, 4.1f, r.Breadth), gone = o.Self.Owns ? Mathf.Lerp(-0.75f, -1.7f, large) : 0.34f, whole = o.Self.Owns ? Mathf.Lerp(0.25f, -0.1f, large) : 0.50f;
                r.Gone = PersonRoot.At(tall ? -1.18f : -2.7f, tall ? gone : -2.2f, tall ? -0.86f : -1.22f, -4.2f, -2.4f);
                r.Whole = PersonRoot.At(tall ? 0.15f : 0, tall ? whole : 0, tall ? 0.10f : -0.02f, -1.0f, 0);
                r.Broad = PersonRoot.At(1.35f, 1.35f, 2.4f, 1.35f, 1.35f);
                r.Arrived = PersonRoot.Came(1.45f, 2.3f);
                r.Up = PersonRoot.Came(2.4f, 3.3f) * (o.Self.Owns ? 0.10f : 1.05f) * PersonRoot.Ground;
                PersonHands mine = i == 0 ? PersonCast.Now.Mine : null;
                if (mine != null) r.Up = Mathf.Lerp(r.Up, Mathf.Min(r.Up, 0.54f), mine.On);
                r.Kept = PersonRoot.Came(2.3f, 2.9f) * PersonRoot.Ground;
                r.Spring = i == 0 && PersonState.Beside == null && o.Self.Work.Person ? PersonRoot.Door(Lens.Power) : 0;
                r.Rocks = o.Self.Work.id == "giant-founder" ? PersonCast.Now.Rocks : null;
                r.Tick(o.Up, mine, dt, first);
                Aim(r.Breadth, i);
                r.Lay(tall ? 0.3f : 1);
            }
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
