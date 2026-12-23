using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What somebody owns, as it stands in their river: a ring of blades cut from facets, round the stream like the wheel of a turbine
    /// (PnRing.shader). The river runs through it and the blades catch their share; it turns by day and by night. Where it is said of how
    /// many parts in a hundred they own, the ring is the answer: a hundred blades, so many of them gold, side by side.
    /// </summary>
    public sealed class PersonWheel
    {
        const int Blades = 18, Catches = 16;

        /// <summary>Turns in a second; the ring of a hundred turns once in a minute and a half, so that one can count its slice.</summary>
        const float Turns = 0.035f, Slowly = 1f / 90;

        /// <summary>The ring of a hundred: its radius, and that of the stream that runs through its middle, metres.</summary>
        public const float Dial = 0.45f, Through = 0.20f;

        /// <summary>Where the middle of a slice of so many parts stands just now, from the middle of the ring, metres: there their strand leaves it.</summary>
        public static Vector2 Slice(int parts)
        {
            // the shader turns the ring by the same clock, rounded the same way (PnRun)
            double turned = FlowClock.Wrapped * (double)(Mathf.Floor(Slowly * 4096 + 0.5f) / 4096);
            float a = 2 * Mathf.PI * (0.005f * parts + (float)(turned - System.Math.Floor(turned)));
            return 0.80f * Dial * new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        readonly GameObject go;
        readonly Material material;
        readonly MeshFilter filter;
        readonly Mesh blades;
        Mesh dial;
        int dialOf = -1;
        readonly Vector4[] caught = new Vector4[Catches];
        Vector4 at, look, tiers;
        static readonly int AtId = Shader.PropertyToID("_At"), LookId = Shader.PropertyToID("_Look"), TiersId = Shader.PropertyToID("_Tiers"), CatchId = Shader.PropertyToID("_PnCatch");

        public PersonWheel(Transform stage, Mesh mesh)
        {
            go = new GameObject("Ring");
            go.transform.SetParent(stage, false);
            filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = blades = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            material = new Material(Shader.Find("Why/PnRing")) { name = "Ring" };
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            PersonRoot.Alone(r);
            go.SetActive(false);
        }

        /// <summary>
        /// Stands with its middle at this place of the stage, so large. here: how much of it is there, 0 to 1; of: what the work it is a slice
        /// of is made of; river: the one that runs through it, whose caught strands light their blades; parts: of a hundred of it, how many are
        /// theirs (0: not said).
        /// </summary>
        public void Stand(Vector3 middle, float radius, float here, float[] of, PersonRiver river, int parts = 0)
        {
            bool on = here > 0.01f;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on) return;
            if (parts > 0 && dialOf != parts)
            {
                if (dial != null) Object.Destroy(dial);
                dial = Hundred(dialOf = parts);
            }

            Mesh wears = parts > 0 ? dial : blades;
            if (filter.sharedMesh != wears) filter.sharedMesh = wears;
            if (parts > 0) river = null;
            Vector4 a = new Vector4(middle.x, middle.y, middle.z, radius), l = new Vector4(here, parts > 0 ? Slowly : Turns, 0, 0), t = new Vector4(of[0], of[0] + of[1], 0, 0);
            if (a != at) material.SetVector(AtId, at = a);
            if (l != look) material.SetVector(LookId, look = l);
            if (t != tiers) material.SetVector(TiersId, tiers = t);
            int n = 0;
            for (int i = 0; river != null && i < PersonLaw.Strands && n < Catches; i++)
            {
                float k = river.Caught(i, out Vector2 from);
                if (k > 0.02f) caught[n++] = new Vector4(from.x / radius, from.y / radius, k, 0);
            }

            for (int i = n; i < Catches; i++) caught[i] = default;
            material.SetVectorArray(CatchId, caught);
        }

        // ---------------------------------------------------------------- the net

        static readonly List<Vector3> v = new List<Vector3>();
        static readonly List<Vector4> corner = new List<Vector4>(), turns = new List<Vector4>();
        static readonly List<int> t = new List<int>();
        static int facets;

        /// <summary>
        /// The ring as one net of flat facets, of radius 1 round the z axis: eighteen blades that sweep outward, each four facets with a crease
        /// across its middle, a thin rim outside and a thinner one inside. No corner is shared: each facet knows which of its sides turn.
        /// </summary>
        public static Mesh Build()
        {
            v.Clear();
            corner.Clear();
            turns.Clear();
            t.Clear();
            facets = 0;
            for (int k = 0; k < Blades; k++)
            {
                float a = 2 * Mathf.PI * k / Blades;
                Vector3 On(float r, float by, float z) => new Vector3(r * Mathf.Sin(a + by), r * Mathf.Cos(a + by), z);
                Vector3 rootIn = On(0.58f, 0, -0.08f), rootOut = On(0.58f, 0.24f, 0.08f), midIn = On(0.80f, 0.14f, -0.135f), midOut = On(0.80f, 0.45f, 0.06f), tipIn = On(1.0f, 0.34f, -0.09f), tipOut = On(1.0f, 0.62f, 0.05f);
                // the sides that turn, each opposite its corner: the outline and the crease across the middle, never the two that only divide
                Facet(rootIn, rootOut, midIn, new Vector3(0, 1, 1), k);
                Facet(rootOut, midOut, midIn, new Vector3(1, 0, 1), k);
                Facet(midIn, midOut, tipIn, new Vector3(0, 1, 1), k);
                Facet(midOut, tipOut, tipIn, new Vector3(1, 0, 1), k);
            }

            Rim(1.00f, 1.13f, 0.10f);
            Mesh m = new Mesh { name = "PersonRing" };
            m.SetVertices(v);
            m.SetUVs(0, corner);
            m.SetUVs(1, turns);
            m.SetTriangles(t, 0, false);
            m.bounds = new Bounds(Vector3.zero, new Vector3(20, 20, 20));
            m.UploadMeshData(true);
            return m;
        }

        /// <summary>
        /// The ring of a hundred: blades like the teeth of a dial, a dark gap between any two, each a little roof of four facets. The first so
        /// many are gold, longer than the rest and nearer to whoever looks, so that they are one slice from across the room.
        /// </summary>
        static Mesh Hundred(int gold)
        {
            v.Clear();
            corner.Clear();
            turns.Clear();
            t.Clear();
            facets = 0;
            for (int k = 0; k < 100; k++)
            {
                bool theirs = k < gold;
                float a = 2 * Mathf.PI * (k + 0.5f) / 100, half = Mathf.PI / 100 * (theirs ? 0.74f : 0.66f), inner = theirs ? 0.60f : 0.66f, outer = theirs ? 1.16f : 1.0f, z = theirs ? -0.07f : 0;
                Vector3 On(float r, float by, float up) => new Vector3(r * Mathf.Sin(a + by), r * Mathf.Cos(a + by), z + up);
                Vector3 il = On(inner, -half, 0), ir = On(inner, half, 0), ol = On(outer, -half, 0), or = On(outer, half, 0), near = On(inner + 0.04f, 0, -0.06f), far = On(outer - 0.05f, 0, -0.06f);
                float mark = theirs ? 3 : 2;
                Facet(il, near, ol, new Vector3(1, 1, 1), mark);
                Facet(near, far, ol, new Vector3(1, 0, 1), mark);
                Facet(ir, or, near, new Vector3(1, 1, 1), mark);
                Facet(near, or, far, new Vector3(1, 1, 0), mark);
            }

            Mesh m = new Mesh { name = "PersonDial" };
            m.SetVertices(v);
            m.SetUVs(0, corner);
            m.SetUVs(1, turns);
            m.SetTriangles(t, 0, false);
            m.bounds = new Bounds(Vector3.zero, new Vector3(20, 20, 20));
            m.UploadMeshData(true);
            return m;
        }

        /// <summary>A thin band of the shape of a roof, so many straight pieces round.</summary>
        static void Rim(float inner, float outer, float deep)
        {
            for (int k = 0; k < Blades; k++)
            {
                float a = 2 * Mathf.PI * (k + 0.34f) / Blades, b = 2 * Mathf.PI * (k + 1.34f) / Blades;
                Vector3 On(float r, float at, float z) => new Vector3(r * Mathf.Sin(at), r * Mathf.Cos(at), z);
                Vector3 i0 = On(inner, a, 0), i1 = On(inner, b, 0), o0 = On(outer, a, 0), o1 = On(outer, b, 0), r0 = On(0.5f * (inner + outer), a, -deep), r1 = On(0.5f * (inner + outer), b, -deep);
                Facet(i0, i1, r0, new Vector3(1, 0, 1), -1);
                Facet(i1, r1, r0, new Vector3(1, 0, 0), -1);
                Facet(r0, r1, o0, new Vector3(0, 0, 1), -1);
                Facet(r1, o1, o0, new Vector3(1, 0, 0), -1);
            }
        }

        static void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 turned, int blade) => Facet(a, b, c, turned, blade < 0 ? -1 : (blade + 0.5f) / Blades, blade >= 0 ? facets : facets * 7);

        /// <summary>A facet of the ring of a hundred: mark 2, or 3 where the blade is theirs.</summary>
        static void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 turned, float mark) => Facet(a, b, c, turned, mark, facets);

        static void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 turned, float where, int order)
        {
            // where the facet stands in the order of all colours: evenly spread, so that each tier gets its true share of facets
            float share = Mathf.Repeat(order * 0.618034f, 1);
            for (int k = 0; k < 3; k++)
            {
                t.Add(v.Count);
                v.Add(k == 0 ? a : k == 1 ? b : c);
                corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, share));
                turns.Add(new Vector4(turned.x, turned.y, turned.z, where));
            }

            facets++;
        }
    }
}
