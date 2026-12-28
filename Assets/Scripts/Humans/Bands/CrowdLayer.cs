using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace Why.Humans.Bands
{
    /// <summary>
    /// The people inside the civilization streams, as points that drift toward the present: women on a stream's west side,
    /// men on its east side, the same blue, the women's a little brighter. The points are denser where more people lived, so
    /// the streams fill as humanity grows. One draw call; Why/Crowd moves every point on the flow clock.
    /// </summary>
    public sealed class CrowdLayer : GraphLayer
    {
        const int Columns = 384;
        const int Points = 30_000, PointsHandheld = 9_000;

        /// <summary>World units of the base path a point drifts in a second (the whole human branch is 8).</summary>
        const float Speed = 0.055f;

        /// <summary>Diameter of a point (px at 1080p).</summary>
        const float PointPx = 2f;

        /// <summary>How strongly the crowd thins into the past: density follows world population to this power.</summary>
        const double DensityExponent = 0.3;

        /// <summary>The calm line between women and men, and the stream's own margins (shares of the half width).</summary>
        const float SeamShare = 0.05f, EdgeShare = 0.93f;

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 Pos;
            public Vector4 P;
            public Vector2 Q;
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 2),
        };

        static readonly int ShareId = Shader.PropertyToID("_Share"), AlphaId = Shader.PropertyToID("_Alpha"),
            SizeId = Shader.PropertyToID("_SizePx");

        /// <summary>After the streams (<see cref="CivBandsLayer"/>), whose list it reads: layers of one decade run side by side.</summary>
        public override int Order => 40;

        Vertex[] vertices;
        Color[] paths;
        int rows;
        Material material;
        MeshRenderer crowd;
        float share = -1, alpha = -1;
        bool handheld;

        void Awake() => handheld = SystemInfo.deviceType == DeviceType.Handheld;

        public override void Prepare(GraphContext ctx)
        {
            HumanWorld world = ctx.Shared<HumanWorld>(HumanWorld.SharedKey);
            List<StreamInfo> streams = ctx.Shared<List<StreamInfo>>(CivBandsLayer.StreamsKey);
            if (world == null || streams == null) return;

            Stopwatch sw = Stopwatch.StartNew();
            rows = streams.Count;
            paths = new Color[Columns * 2 * rows];
            float[] length = new float[rows], peak = new float[rows];
            double popNow = world.WorldPopulation(world.NowYear);
            float total = 0;
            for (int r = 0; r < rows; r++)
            {
                (double start, double end) = world.Span(streams[r].Civ);
                float from = Sigma(world.NowYear - start), to = Sigma(world.NowYear - end);
                length[r] = Mathf.Max(to - from, 1e-3f);
                for (int k = 0; k < Columns; k++)
                {
                    double ya = YearsAgo(Mathf.Lerp(from, to, k / (Columns - 1f)));
                    if (!world.TryBand(streams[r].Civ, Math.Min(Math.Max(world.NowYear - ya, start), end), out float lo, out float hi)) continue;
                    float density = (hi - lo) * (float)Math.Pow(world.WorldPopulation(world.NowYear - ya) / popNow, DensityExponent);
                    paths[(2 * r) * Columns + k] = new Color(DeepTime.Arc(ya), (float)ya, 0.5f * (lo + hi), 0.5f * (hi - lo));
                    paths[(2 * r + 1) * Columns + k] = new Color(density, 0, 0, 0);
                    peak[r] = Mathf.Max(peak[r], density);
                }

                for (int k = 0; k < Columns; k++) paths[(2 * r + 1) * Columns + k].r /= Mathf.Max(peak[r], 1e-6f);
                total += peak[r] * length[r];
            }

            int points = handheld ? PointsHandheld : Points;
            List<Vertex> list = new List<Vertex>(points * 4 + 256);
            System.Random rng = new System.Random(1931);
            for (int r = 0; r < rows; r++)
            {
                int n = Mathf.RoundToInt(points * peak[r] * length[r] / Mathf.Max(total, 1e-6f));
                int id = GraphIds.Civ(streams[r].Civ.Index);
                for (int i = 0; i < n; i++)
                {
                    float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                    Vector3 pos = new Vector3(r, side * Mathf.Lerp(SeamShare, EdgeShare, (float)rng.NextDouble()), (float)rng.NextDouble());
                    float rate = Speed / length[r] * (0.75f + 0.5f * (float)rng.NextDouble());
                    // stratified thresholds, so a stream that fills up does so evenly
                    Vector2 q = new Vector2((i + (float)rng.NextDouble()) / n, 0.75f + 0.6f * (float)rng.NextDouble());
                    for (int c = 0; c < 4; c++)
                    {
                        list.Add(new Vertex { Pos = pos, P = new Vector4(c % 2 * 2 - 1, c / 2 * 2 - 1, id, rate), Q = q });
                    }
                }
            }

            vertices = list.ToArray();
            Debug.Log($"[Why] CrowdLayer.Prepare {sw.ElapsedMilliseconds} ms ({vertices.Length / 4} points in {rows} streams)");
        }

        /// <summary>Arc length along the base path (world units), the coordinate the points drift in.</summary>
        static float Sigma(double yearsAgo) => GraphWarp.BasePath.Sigma(DeepTime.Arc(yearsAgo), (float)yearsAgo);

        static double YearsAgo(float sigma)
        {
            float past = sigma - GraphWarp.BasePath.SigmaHandoff;
            return past >= 0
                ? Math.Max(0, Math.Exp(GraphWarp.BasePath.LnHandoffC - past / (double)GraphWarp.BasePath.SigmaPerLn) - GraphWarp.BasePath.BranchLogOffset)
                : DeepTime.YearsAgo(1 - sigma / (double)GraphWarp.BasePath.SigmaPerArc);
        }

        public override void Upload(GraphContext ctx)
        {
            if (vertices == null || vertices.Length == 0) return;
            Texture2D texture = new Texture2D(Columns, rows * 2, TextureFormat.RGBAFloat, false, true)
            {
                name = "StreamPaths", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels(paths);
            texture.Apply(false, true);

            int quads = vertices.Length / 4;
            int[] indices = new int[quads * 6];
            for (int i = 0; i < quads; i++)
            {
                int a = i * 4, b = i * 6;
                indices[b] = a;
                indices[b + 1] = indices[b + 4] = a + 1;
                indices[b + 2] = indices[b + 3] = a + 2;
                indices[b + 5] = a + 3;
            }

            Mesh mesh = new Mesh { name = "Crowd" };
            MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            mesh.SetVertexBufferParams(vertices.Length, Layout);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, flags);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, flags);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices.Length), flags);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            mesh.UploadMeshData(true);

            material = new Material(Shader.Find("Why/Crowd")) { renderQueue = GraphMaterials.QueueHumans + 1 };
            material.SetTexture("_Paths", texture);
            material.SetFloat("_Y", GraphStyle.HumansY);
            material.SetColor("_Women", StreamViews.Women);
            material.SetColor("_Men", StreamViews.Men);
            crowd = AddMesh("Crowd", mesh, material);
            vertices = null;
            paths = null;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (crowd == null || rig == null) return;
            string view = GraphRoot.Instance != null && GraphRoot.Instance.CurrentPreset != null ? GraphRoot.Instance.CurrentPreset.Id : "";
            float shown = StreamViews.Presence(view);

            // the crowd is as dense on the screen from afar as from near: points per pixel, not per year
            float unit = rig.PixelsPerUnit(rig.Pose.Target) * Mathf.Sqrt(GraphWarp.Current.RhoScale * Mathf.Max(GraphWarp.Current.Unroll > 0.5f ? 1.6f : 1f, 0.1f));
            float dense = Mathf.Clamp(unit * unit / (150f * 150f), 0.04f, 1f);
            float step = GraphTime.Delta * 1.5f;
            float toAlpha = Mathf.MoveTowards(Mathf.Max(alpha, 0), shown, step);
            float toShare = share < 0 ? dense : Mathf.MoveTowards(share, dense, step);
            material.SetFloat(SizeId, PointPx * LabelSystem.UiScale); // the window's size changes this and nothing else here
            if (Mathf.Abs(toAlpha - alpha) < 0.001f && Mathf.Abs(toShare - share) < 0.001f) return;
            alpha = toAlpha;
            share = toShare;
            material.SetFloat(AlphaId, alpha);
            material.SetFloat(ShareId, share);
            crowd.enabled = alpha > 0.002f;
        }
    }
}
