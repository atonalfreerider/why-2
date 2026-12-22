using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// Where the tree comes from: out of the past, from far behind at the left, three thin bands run in over the ground, matter, life
    /// and mind, and become its soil: matter sinks to the roots, life stays the green line on the ground, mind goes on to the trunk
    /// (Why/ChPast). Only with the whole tree: a picked thing has its own story.
    /// </summary>
    public sealed class ChainPastLayer : GraphLayer
    {
        public override int Order => 62;

        /// <summary>Grains in the three bands.</summary>
        static readonly int[] Bands = { 1500, 1100, 800 };

        /// <summary>How bright all of it is: the tree stands before it.</summary>
        const float Glance = 0.50f;

        /// <summary>Where they come from (x, z), on a wide screen and on one held upright; and half the breadth of the ground there at most.</summary>
        static readonly Vector3 From = new Vector3(-17, 7, 6.6f), FromUpright = new Vector3(-9, 6, 3.2f);

        static readonly int PastId = Shader.PropertyToID("_ChPast"), Past2Id = Shader.PropertyToID("_ChPast2");

        static bool Small => SystemInfo.deviceType == DeviceType.Handheld;

        MeshRenderer past;
        Material paint;
        Mesh mesh;
        float light, broad;
        int laid = -1;
        float goal;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            if (ChainState.Net == null) return;
            transform.SetParent(ChainRoot.Transform, false);
            System.Random chance = new System.Random(8);
            float Some() => (float)chance.NextDouble();
            float Bell() => 0.62f * Mathf.Sqrt(-2 * Mathf.Log(1 - 0.9999f * Some())) * Mathf.Cos(2 * Mathf.PI * Some());
            List<Vector3> at = new List<Vector3>();
            List<Vector2> grain = new List<Vector2>();
            for (int band = 0; band < Bands.Length; band++)
            {
                for (int i = 0; i < (Small ? Bands[band] / 3 : Bands[band]); i++)
                {
                    // some of the grains keep together: strands in the stream
                    Vector3 p = new Vector3(band, Some(), i % 4 == 0 ? 1.4f * Mathf.Sin(12.9f * band + 5.7f * (i / 4 % 4) + 1) : Bell());
                    float bright = 0.24f * (0.3f + 1.1f * Some());
                    for (int c = 0; c < 3; c++)
                    {
                        at.Add(p);
                        grain.Add(new Vector2(bright, c));
                    }
                }
            }

            mesh = new Mesh { name = "Chain past", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetUVs(0, grain);
            int[] index = new int[at.Count];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, 60 * Vector3.one);
            past = AddMesh("Past", mesh, paint = new Material(Shader.Find("Why/ChPast")) { name = "Chain past" });
            past.enabled = false;
        }

        /// <summary>Half the breadth of the ground of the year shown: a little more than its tree reaches.</summary>
        static float Reach(ChainForm form, float most)
        {
            float far = 0;
            foreach (ChainNet.Node n in ChainState.Net.Nodes)
            {
                if (!n.Here) continue;
                ChainForm.Body b = form.Of(n);
                far = Mathf.Max(far, Mathf.Abs(b.At.x) + b.Broad);
            }

            return Mathf.Clamp(1.4f * far, 2, most);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (past == null || ChainForm.Now == null) return;
            bool whole = ChainState.Main == null && ChainState.Land < 0 && ChainState.Shock == null;
            light = Mathf.MoveTowards(light, whole ? 1 : 0, 1.2f * GraphTime.Delta);
            // it comes when the tree stands
            float bright = Glance * light * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.6f, 1, ChainRoot.Shown));
            past.enabled = bright > 0.004f;
            if (!past.enabled) return;
            Vector3 from = ChainRoot.Upright ? FromUpright : From;
            if (laid != ChainRoot.Version && whole)
            {
                laid = ChainRoot.Version;
                goal = Reach(ChainForm.Now, from.z);
            }

            broad = broad <= 0 ? goal : Mathf.Lerp(broad, goal, 1 - Mathf.Exp(-2 * GraphTime.Delta));
            paint.SetVector(PastId, new Vector4(from.x, from.y, broad, 0));
            paint.SetVector(Past2Id, new Vector4(bright, 0, 0, 0));
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }
    }
}
