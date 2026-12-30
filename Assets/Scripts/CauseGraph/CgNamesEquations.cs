using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Laws;

namespace Why.CauseGraph
{
    /// <summary>
    /// The equations over the names: each a quad of a size on screen about its body's place (shader Why/LwFormula, the letters from the atlas of
    /// the book of laws, white on a soft dark ground). Where it stands <see cref="CgNames"/> says.
    /// </summary>
    sealed class CgNameEquations
    {
        static readonly int CutId = Shader.PropertyToID("_Cut"), GroundId = Shader.PropertyToID("_Ground"), RimId = Shader.PropertyToID("_Rim"),
            TexId = Shader.PropertyToID("_MainTex");

        static readonly int[] Triangles = { 0, 2, 1, 0, 3, 2 };

        public sealed class One
        {
            internal MeshRenderer view;
            internal Mesh mesh;
            internal Material material;
            internal LawFormula formula;
            internal bool used;
            readonly Vector3[] at = new Vector3[4];
            readonly Vector2[] uv = new Vector2[4], off = new Vector2[4];
            readonly Color[] colour = new Color[4];
            (Vector3, Rect) drawn;
            float light = -1;

            public bool Want;

            /// <param name="where">The formula's box, px from the body's place on the screen.</param>
            public void Place(Vector3 world, Rect where, float k)
            {
                if ((world, where) == drawn) return;
                drawn = (world, where);
                Rect cut = formula.Place;
                float rim = 7 * k, perX = cut.width / where.width, perY = cut.height / where.height;
                for (int i = 0; i < 4; i++)
                {
                    at[i] = world;
                    off[i] = new Vector2(i == 1 || i == 2 ? where.xMax + rim : where.xMin - rim, i >= 2 ? where.yMax + rim : where.yMin - rim);
                    uv[i] = new Vector2(cut.center.x + (off[i].x - where.center.x) * perX, cut.center.y + (off[i].y - where.center.y) * perY);
                }

                mesh.SetVertices(at);
                mesh.SetUVs(0, uv);
                mesh.SetUVs(1, off);
                mesh.SetColors(colour);
                if (mesh.GetIndexCount(0) == 0) mesh.SetTriangles(Triangles, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
                material.SetVector(CutId, new Vector4(cut.xMin, cut.yMin, cut.xMax, cut.yMax));
                material.SetVector(GroundId, new Vector4(where.xMin - 2, where.yMin - 2, where.xMax + 2, where.yMax + 2));
                material.SetFloat(RimId, rim);
            }

            public void Shine(float much)
            {
                bool on = Want && mesh.GetIndexCount(0) > 0;
                if (view.enabled != on) view.enabled = on;
                if (much == light) return;
                light = much;
                Color c = Color.white.linear;
                c.a = much;
                for (int i = 0; i < 4; i++) colour[i] = c;
                if (mesh.GetIndexCount(0) > 0) mesh.SetColors(colour);
            }

            internal void Reset()
            {
                (used, Want, drawn, light) = (false, false, default, -1);
                view.enabled = false;
                mesh.Clear();
            }
        }

        readonly List<One> pool = new List<One>(8);
        readonly Transform parent;
        readonly Shader shader;
        readonly HashSet<string> missing = new HashSet<string>();

        public CgNameEquations(Transform under)
        {
            parent = under;
            shader = Shader.Find("Why/LwFormula");
            if (shader == null) Debug.LogError("[Why] the graph of causes: the shader Why/LwFormula is missing, no equation can be shown");
        }

        /// <summary>An equation for a law, or null where it has none.</summary>
        public One Take(Law law)
        {
            if (shader == null || law?.formula == null || missing.Contains(law.id)) return null;
            Texture2D picture = LawDesk.Picture(law.formula);
            if (picture == null)
            {
                missing.Add(law.id);
                Debug.LogError($"[Why] the graph of causes: the picture of the formula of {law.id} is missing");
                return null;
            }

            One one = pool.Find(o => !o.used);
            if (one == null)
            {
                var go = new GameObject("Graph equation");
                go.transform.SetParent(parent, false);
                one = new One { mesh = new Mesh { name = "Graph equation" }, material = new Material(shader) };
                one.mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = one.mesh;
                one.view = go.AddComponent<MeshRenderer>();
                one.view.sharedMaterial = one.material;
                one.view.shadowCastingMode = ShadowCastingMode.Off;
                one.view.receiveShadows = false;
                one.view.lightProbeUsage = LightProbeUsage.Off;
                one.view.reflectionProbeUsage = ReflectionProbeUsage.Off;
                one.view.enabled = false;
                pool.Add(one);
            }

            (one.used, one.formula) = (true, law.formula);
            one.material.SetTexture(TexId, picture);
            return one;
        }

        public void HideAll()
        {
            foreach (One o in pool) o.Reset();
        }

        public void Drop()
        {
            foreach (One o in pool)
            {
                Object.Destroy(o.material);
                Object.Destroy(o.mesh);
                if (o.view != null) Object.Destroy(o.view.gameObject);
            }

            pool.Clear();
        }
    }
}
