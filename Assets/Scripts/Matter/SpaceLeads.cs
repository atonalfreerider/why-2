using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// The thin grey lines from the icons that float over the fan down to our own line, each to the moment our own matter was that thing, with a small
    /// white bead where it ends (Why/SpaceLead). Now and then a light runs down one of them, one after another.
    /// </summary>
    public sealed class SpaceLeads
    {
        /// <summary>LEADS of Why/SpaceLead.</summary>
        public const int Most = 16;

        static readonly int FromId = Shader.PropertyToID("_From"), ToId = Shader.PropertyToID("_To"), LitId = Shader.PropertyToID("_Lit"), CountId = Shader.PropertyToID("_Count");

        readonly Vector4[] from = new Vector4[Most], to = new Vector4[Most];
        readonly float[] lit = new float[Most];
        Material material;
        MeshRenderer renderer;
        Mesh mesh;
        int count;

        public void Build(System.Func<string, Mesh, Material, MeshRenderer> add)
        {
            Shader shader = Shader.Find("Why/SpaceLead");
            if (shader == null)
            {
                Debug.LogError("[Why] shader Why/SpaceLead is missing: no line leads from the icons to our own line");
                return;
            }

            // of each a line and a bead, a square each: which, along (or across) and to the side, 1 for the bead
            Vector3[] corners = new Vector3[Most * 8];
            Vector2[] kinds = new Vector2[corners.Length];
            int[] triangles = new int[Most * 12];
            for (int i = 0, v = 0, t = 0; i < Most * 2; i++)
            {
                int first = v;
                for (int k = 0; k < 4; k++, v++)
                {
                    corners[v] = new Vector3(i / 2, k & 1, (k >> 1) * 2 - 1);
                    kinds[v] = new Vector2(i & 1, 0);
                }

                foreach (int k in new[] { 0, 1, 2, 2, 1, 3 }) triangles[t++] = first + k;
            }

            mesh = new Mesh { name = "Leads", vertices = corners, uv = kinds, triangles = triangles, bounds = new Bounds(Vector3.zero, Vector3.one * 1000) };
            material = new Material(shader) { renderQueue = GraphMaterials.QueueHumans + 50 };
            renderer = add("Leads", mesh, material);
            renderer.enabled = false;
        }

        public void Destroy()
        {
            if (material != null) Object.Destroy(material);
            if (mesh != null) Object.Destroy(mesh);
        }

        public void Begin() => count = 0;

        /// <summary>One line: from the rim of an icon (its middle, its radius; of a flat one the place on its rim, and 0) to a place of our line; how much of it there is, and how much it is pointed at.</summary>
        public void Add(Vector3 icon, float radius, Vector3 end, float alpha, float pointed)
        {
            if (count >= Most || alpha <= 0.002f) return;
            from[count] = new Vector4(icon.x, icon.y, icon.z, radius);
            to[count] = new Vector4(end.x, end.y, end.z, alpha);
            lit[count++] = pointed;
        }

        public void Show()
        {
            if (renderer == null) return;
            if (renderer.enabled != count > 0) renderer.enabled = count > 0;
            if (count == 0) return;
            material.SetVectorArray(FromId, from);
            material.SetVectorArray(ToId, to);
            material.SetFloatArray(LitId, lit);
            material.SetFloat(CountId, count);
        }
    }
}
