using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What somebody owns, as it stands in their river: a ring of blades cut from facets, round the stream like the wheel of a turbine
    /// (PnRing.shader). The river runs through it and the blades catch their share; it turns by day and by night.
    /// </summary>
    public sealed class PersonWheel
    {
        const int Blades = 18, Catches = 16;

        /// <summary>Turns in a second.</summary>
        const float Turns = 0.035f;

        readonly GameObject go;
        readonly Material material;
        readonly Vector4[] caught = new Vector4[Catches];
        Vector4 at, look, tiers;
        static readonly int AtId = Shader.PropertyToID("_At"), LookId = Shader.PropertyToID("_Look"), TiersId = Shader.PropertyToID("_Tiers"), CatchId = Shader.PropertyToID("_PnCatch");

        public PersonWheel(Transform stage, Mesh mesh)
        {
            go = new GameObject("Ring");
            go.transform.SetParent(stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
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
        /// of is made of; river: the one that runs through it, whose caught strands light their blades.
        /// </summary>
        public void Stand(Vector3 middle, float radius, float here, float[] of, PersonRiver river)
        {
            bool on = here > 0.01f;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on) return;
            Vector4 a = new Vector4(middle.x, middle.y, middle.z, radius), l = new Vector4(here, Turns, 0, 0), t = new Vector4(of[0], of[0] + of[1], 0, 0);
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

        static void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 turned, int blade)
        {
            // where the facet stands in the order of all colours: evenly spread, so that each tier gets its true share of facets
            float share = Mathf.Repeat((blade >= 0 ? facets : facets * 7) * 0.618034f, 1);
            for (int k = 0; k < 3; k++)
            {
                t.Add(v.Count);
                v.Add(k == 0 ? a : k == 1 ? b : c);
                corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, share));
                turns.Add(new Vector4(turned.x, turned.y, turned.z, blade < 0 ? -1 : (blade + 0.5f) / Blades));
            }

            facets++;
        }
    }
}
