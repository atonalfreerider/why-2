using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Our own thread: the matter that became the Sun, the Earth and us, all along our own line, and nothing of it is spread into the blades. Cut from
    /// flat plates, white hot, wide and loose at the Big Bang, ever closer and redder toward the Earth, then on under life and people to the present.
    /// It flows, slowly, toward the present (Why/SpaceThread).
    /// </summary>
    public sealed class SpaceThread
    {
        /// <summary>World units of the path from one plate to the next, and how many lie side by side: one in the middle, the others only where the thread is loose.</summary>
        const float Spacing = 0.15f;
        const int Lanes = 4;

        /// <summary>Plates of a lane: enough for the whole clock and the human road, or the window of a lens (PLATES of Why/SpaceThread).</summary>
        const int Plates = 160;

        /// <summary>By so many plates their own shapes repeat (ROUND of Why/SpaceThread); and how many times the thread runs through them until the clock starts again.</summary>
        const int Round = 128, RoundsOfClock = 10;

        /// <summary>HOMES of Why/SpaceThread.</summary>
        const int Homes = 8;

        /// <summary>Half its breadth (world units): from the Earth on, how much more at the Big Bang, on the human road; and how fast it narrows (_Wide of Why/SpaceThread).</summary>
        static readonly Vector4 Wide = new Vector4(0.13f, 0.19f, 0.032f, 2.6f);

        static readonly int RunId = Shader.PropertyToID("_Run"), HomesId = Shader.PropertyToID("_Homes"), AlphaId = Shader.PropertyToID("_Alpha");

        readonly Vector4[] homes = new Vector4[Homes];
        Material material;
        Mesh mesh;

        /// <summary>Half the breadth of the thread at a time, out to the corners of its plates (world units): what stands beside our line keeps off that.</summary>
        public static float HalfBreadth(float u)
        {
            float t = GraphWarp.BasePath.Sigma(u, (float)DeepTime.YearsAgo(u)) / (float)SpaceLaw.EarthOnClock;
            return 1.05f * Mathf.Lerp(Wide.x + Wide.y * Mathf.Exp(-Wide.w * t), Wide.z, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, 1.9f, t)));
        }

        /// <summary>From which arc on our matter was in which body, for the light of a highlight: the universe, the galaxy, the cloud, the Sun, the Earth.</summary>
        public void Prepare(MatterLayout layout)
        {
            for (int i = 0; i < Homes; i++)
            {
                int p = Mathf.Min(i, layout.Path.Count - 1);
                homes[i] = new Vector4(i == 0 ? 2 : i < layout.Path.Count ? DeepTime.Arc(layout.Path[p].StartYa) : -1, layout.BandOf(layout.Path[p]).Id, 0, 0);
            }
        }

        public void Build(Func<string, Mesh, Material, MeshRenderer> add)
        {
            Shader shader = Shader.Find("Why/SpaceThread");
            if (shader == null)
            {
                Debug.LogError("[Why] shader Why/SpaceThread is missing: our own thread is not drawn");
                return;
            }

            // a plate: an octahedron, long, broad and flat; the shader stretches it. A vertex says its corner, which plate, which lane, which face and which corner of that
            Vector3[] tips = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            int[] faces = { 0, 4, 2, 4, 1, 2, 1, 5, 2, 5, 0, 2, 4, 0, 3, 1, 4, 3, 5, 1, 3, 0, 5, 3 };
            for (int f = 0; f < faces.Length; f += 3)
            {
                // the face looks outward
                Vector3 a = tips[faces[f]], b = tips[faces[f + 1]], c = tips[faces[f + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0) (faces[f + 1], faces[f + 2]) = (faces[f + 2], faces[f + 1]);
            }

            int count = Plates * Lanes * faces.Length;
            List<Vector3> positions = new List<Vector3>(count);
            List<Vector4> which = new List<Vector4>(count);
            int[] indices = new int[count];
            for (int plate = 0; plate < Plates; plate++)
            for (int lane = 0; lane < Lanes; lane++)
            for (int i = 0; i < faces.Length; i++)
            {
                indices[positions.Count] = positions.Count;
                positions.Add(tips[faces[i]]);
                which.Add(new Vector4(plate, lane, i / 3, i % 3));
            }

            mesh = new Mesh { name = "Our thread" };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, which);
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
            mesh.UploadMeshData(true);
            material = new Material(shader) { renderQueue = GraphMaterials.QueueMatter + 1 };
            material.SetVectorArray(HomesId, homes);
            material.SetFloat("_Spacing", Spacing);
            material.SetVector("_Wide", Wide);
            material.SetFloat("_Earth", (float)SpaceLaw.EarthOnClock);
            add("Our thread", mesh, material);
        }

        public void Destroy()
        {
            if (material != null) UnityEngine.Object.Destroy(material);
            if (mesh != null) UnityEngine.Object.Destroy(mesh);
        }

        public void Tick(float alpha)
        {
            if (material == null) return;
            // whole rounds in one turn of the clock, so nothing jumps when that starts again
            double run = FlowClock.Seconds / FlowClock.WrapSeconds * Round * RoundsOfClock % Round;
            material.SetVector(RunId, new Vector4((float)(run - Math.Floor(run)), (float)Math.Floor(run), 0, 0));
            material.SetFloat(AlphaId, alpha);
        }
    }
}
