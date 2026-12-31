using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The rivers of whoever stands there: a hundred strands as strips that turn to the eye, one mesh for all rivers; the shader finds every
    /// place (PnRiver.shader). Each runs through the head of the one it is about; ahead of them it bends to the limb of the crown it comes from.
    /// </summary>
    public sealed class PersonRiverLayer : GraphLayer
    {
        public override int Order => 85;

        public static PersonRiverLayer Now { get; private set; }

        /// <summary>The river of the one, and of the one beside them.</summary>
        public PersonRiver Own { get; private set; }

        public PersonRiver Other { get; private set; }

        /// <summary>
        /// Places along a strand behind the head and close before it, from the first to the last metre: before it a third of a straight piece apart;
        /// behind it, where it is a curve that passes close by the eye, much closer together.
        /// </summary>
        const float Behind = -1.68f, Near = 2.6f, Step = 0.12f, Fine = 0.04f;

        Vector3[] strips;
        Vector4[] stripsMore;
        int[] stripsTri;

        public override void Prepare(GraphContext ctx)
        {
            List<float> along = new List<float>();
            int fine = Mathf.RoundToInt(-Behind / Fine), places = Mathf.CeilToInt(Near / Step);
            for (int i = 0; i < fine; i++) along.Add(Behind + Fine * i);
            for (int i = 0; i < places; i++) along.Add(Step * i);
            int near = along.Count;
            // the first metre of the far way is where they part to those who pay
            for (int i = 0; i < 13; i++) along.Add(Mathf.Lerp(0, 0.09f, i / 13f));
            for (int i = 0; i < 29; i++) along.Add(Mathf.Lerp(0.09f, 1, i / 29f));
            along.Add(1);
            int one = along.Count, n2 = PersonLaw.Strands * one * 2;
            strips = new Vector3[n2];
            stripsMore = new Vector4[n2];
            List<int> tri = new List<int>(PersonLaw.Strands * one * 6);
            int v = 0;
            for (int s = 0; s < PersonLaw.Strands; s++)
            {
                for (int k = 0; k < one; k++)
                {
                    float p = k < near ? along[k] : 100 + along[k];
                    float step = k < near ? 0.04f : 0.3f;
                    for (int side = -1; side <= 1; side += 2, v++)
                    {
                        strips[v] = new Vector3(s, p, side);
                        stripsMore[v] = new Vector4(step, 0, 0, 0);
                    }

                    if (k == one - 1) continue;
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
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (PersonRoot.Stage == null) return;
            Mesh strands = Build("PersonStrands", strips, stripsMore, stripsTri);
            Own = new PersonRiver("River", PersonRoot.Stage, strands);
            Other = new PersonRiver("RiverBeside", PersonRoot.Stage, strands);
            strips = null;
            stripsMore = null;
            stripsTri = null;
            Now = this;
        }

        static Mesh Build(string name, Vector3[] v, Vector4[] more, int[] tri)
        {
            Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetUVs(0, more);
            m.SetTriangles(tri, 0, false);
            m.bounds = new Bounds(new Vector3(0, 0, 6), new Vector3(60, 30, 60));
            m.UploadMeshData(true);
            return m;
        }

        // ---------------------------------------------------------------- the way of a river

        static Vector3 p0, p1, p2, p3;

        /// <summary>
        /// A place of the way (<see cref="Way"/>: across, up, upstream) on the stage. The river comes from behind whoever it runs through, so
        /// upstream is -z; far off it no longer follows where they stand.
        /// </summary>
        public static Vector3 OnStage(Vector3 way, float u, float headZ)
        {
            way.z += headZ * (1 - Mathf.Clamp01((u - 2.6f) / 8));
            way.z = 2 * headZ - way.z;
            return way;
        }
        static float endWide, level, rise;
        static bool dark;

        /// <summary>Where a river that no crown gives comes from, metres of the stage: out of the dark beside the Tree.</summary>
        public static Vector3 Dark => PersonRoot.Upright ? new Vector3(-6.0f, 0.2f, -10) : new Vector3(-4.5f, 0.6f, -11);

        /// <summary>The far part of the way for this frame: from where the river leaves the straight, up into the limb of its crown as that stands now.</summary>
        public static void Aim(float breadth, int which, float head, float over, float headZ)
        {
            ChainNet.Node crown = PersonRoot.Crown(which);
            dark = crown == null || ChainGpu.Now == null;
            level = head;
            rise = over;
            p0 = new Vector3(0, head + over, 2.6f);
            float s = PersonRoot.Scale;
            if (dark)
            {
                p3 = Dark;
                p3.z = 2 * headZ - p3.z;
                endWide = 0.22f;
            }
            else
            {
                Vector3 foot = PersonRoot.OnStage(ChainGpu.Now.Foot[crown.Index]);
                foot.z = 2 * headZ - foot.z;
                p3 = foot;
                endWide = Mathf.Clamp(2.2f * ChainGpu.Now.Knot[crown.Index] * s / Mathf.Max(0.1f, breadth), 0.05f, 0.24f);
            }

            float far = Mathf.Max(0.5f, Vector3.Distance(p0, p3));
            p1 = p0 + new Vector3(0, 0, 0.42f * far);
            // into the crown from below, as its wood runs
            Vector3 down = new Vector3(0.10f * (p3.x > 0 ? -1 : 1), -0.9f, -0.62f);
            p2 = p3 + down.normalized * 0.38f * far;
            p2.y = Mathf.Max(p2.y, Mathf.Min(head + over - 0.05f, p3.y));
        }

        // past somebody who owns a share of the firm: the middle of the crown it runs behind, and how broad it is there
        static bool by;
        static Vector3 behind;
        static float narrow, looks;

        /// <summary>Metres over which it goes off behind the crown, the way it goes there (away from the eye, to the left and up), and is gone.</summary>
        const float Off = 1.2f;

        /// <summary>Drawn together behind the crown its strands lie on one another and would add up to white: there each gives so much light.</summary>
        const float Squeezed = 0.4f;

        static readonly Vector3 Away = new Vector3(-0.55f, 0.16f, 0.82f).normalized;

        /// <summary>The river does not run into this head: it comes from the Tree, runs behind the crown at this place and goes off behind it.</summary>
        public static void By(bool on, Vector3 disc, float radius, float breadth)
        {
            by = on;
            if (!on) return;
            looks = PersonRoot.Door(Lens.Future);
            behind = disc + (disc - PersonRoot.Eye).normalized * 0.55f;
            // as the way is laid: upstream of the head
            behind.z = -behind.z;
            narrow = Mathf.Clamp(1.5f * radius / Mathf.Max(0.1f, breadth), 0.05f, 1);
        }

        static Vector3 Bezier(float t)
        {
            float s = 1 - t;
            return s * s * s * p0 + 3 * s * s * t * p1 + 3 * s * t * t * p2 + t * t * t * p3;
        }

        /// <summary>The middle of the river so many metres upstream of the person, what is to the right there, how broad it still is, and how bright.</summary>
        public static void Way(float u, float x, float bend, out Vector3 at, out Vector3 right, out float wide, out float light)
        {
            if (by && u <= 2.6f)
            {
                right = Vector3.right;
                float near = Mathf.Min(behind.z, 2.2f);
                if (u >= near)
                {
                    float s = Mathf.SmoothStep(0, 1, (u - near) / (2.6f - near));
                    at = new Vector3(Mathf.Lerp(behind.x, x, s), Mathf.Lerp(behind.y, level + rise, s), u);
                    wide = Mathf.Lerp(narrow, 1, s);
                    light = Mathf.Lerp(Squeezed, 1, s);
                }
                else
                {
                    float gone = near - u;
                    at = new Vector3(behind.x, behind.y, near) + Away * gone;
                    wide = narrow * (1 - 0.25f * Mathf.Clamp01(gone / Off));
                    light = Squeezed * (1 - Mathf.SmoothStep(0, 1, gone / Off));
                }

                // where one looks ahead the crown is put away, and the river ends well before where it stood
                light *= 1 - looks;
                return;
            }

            if (u <= 2.6f)
            {
                float d = -u - 0.45f, side = d > 0 ? -0.16f * Mathf.Pow(d, 1.8f) * bend : 0;
                right = Vector3.right;
                if (d > 0)
                {
                    float slope = 0.16f * 1.8f * Mathf.Pow(d, 0.8f) * bend;
                    right = new Vector3(1, 0, -slope).normalized;
                }

                // an owner who sleeps: it comes at the height of the heads of those who work, and sinks behind the ring
                at = new Vector3(x + side, level + rise * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(PersonRiver.RingAhead + 0.1f, 2.5f, u)), u);
                wide = light = 1;
                return;
            }

            float t = Mathf.Clamp01((u - 2.6f) / (PersonRoot.Show.z - 2.6f));
            right = Vector3.Cross(Vector3.up, Bezier(Mathf.Min(1, t + 0.01f)) - Bezier(Mathf.Max(0, t - 0.01f)));
            right = right.sqrMagnitude < 1e-8f ? Vector3.right : right.normalized;
            wide = Mathf.Lerp(1, endWide, Mathf.SmoothStep(0, 1, Mathf.Pow(t, 0.72f)));
            at = Bezier(t) + right * (x * wide);
            light = dark ? 1 - Mathf.SmoothStep(0, 1, (t - 0.06f) / 0.70f) : 1 - Mathf.SmoothStep(0, 1, (t - 0.97f) / 0.03f);
            if (by) light *= Mathf.Lerp(1, Mathf.SmoothStep(0, 1, (u - 2.6f) / 5), looks);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null || PersonCast.Now == null || !PersonRoot.Stage.gameObject.activeSelf) return;
            float dt = GraphTime.Delta;
            for (int i = 0; i < 2; i++)
            {
                PersonRiver r = i == 0 ? Own : Other;
                PersonCast.One o = PersonCast.Now.Two[i];
                bool on = !PersonDrivesLayer.CleanMode && o.Self != null && o.There > 0.001f;
                r.Shown = on;
                if (!on)
                {
                    r.Of(null);
                    continue;
                }

                bool first = r.Self == null;
                r.Of(o.Self);
                r.Shift = o.Head;
                r.Mind = o.Body.Head;
                r.Asleep = o.Self.Asleep && !o.Self.Owns;
                r.Rest = Mathf.Lerp(PersonRoot.At(0.72f, 0.50f, 0.56f, 0.40f, 0.50f), i == 0 ? 0.62f : 0.54f, PersonRoot.Two) * Mathf.Lerp(1, 0.72f, o.Self.Owns ? 0 : o.Asleep) * PersonRoot.Ground;
                bool tall = PersonRoot.Upright;
                r.Broad = PersonRoot.At(1.35f, 1.35f, 2.0f, 1.35f, 1.35f);
                r.Arrived = PersonRoot.Came(1.45f, 2.3f);
                r.Kept = PersonRoot.Came(2.3f, 2.9f) * PersonRoot.Ground;
                r.Spring = i == 0 && PersonState.Beside == null && o.Self.Work.Person ? PersonRoot.Door(Lens.Power) : 0;
                r.Rocks = o.Self.Work.id == "giant-founder" ? PersonCast.Now.Rocks : null;
                r.Rise = 0;
                // beside the gold band it is half as bright, and never white
                if (o.Sliced) r.Rest *= 0.5f;
                By(o.Sliced, o.Disc, o.DiscRadius, r.Breadth);
                r.Tick(dt, first);
                Aim(r.Breadth, i, r.Shift.y, r.Rise, r.Shift.z);
                r.Lay(tall ? 0.3f : 1);
                by = false;
            }
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
