using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Humans;

namespace Why.Frontier
{
    /// <summary>
    /// Where the lands come from: the human branch ends at Now, and the present is its delta. Each living civilization's
    /// stream leaves the branch where its lane ends and comes ashore in the land its people live on, as grains that never
    /// stop. Seen from afar only; among the lands it is gone.
    /// </summary>
    public sealed class FrontierEstuaryLayer : GraphLayer
    {
        public override int Order => 61;

        /// <summary>Grains of light in all streams together.</summary>
        static int Grains => SystemInfo.deviceType == DeviceType.Handheld ? 2400 : 7600;

        /// <summary>World units a grain travels a second.</summary>
        const float Speed = 0.16f;

        /// <summary>Camera distances between which the streams come up.</summary>
        const float GoneAt = 4f, WholeAt = 8.5f;

        /// <summary>Where the branch ends, in frontier space: its lanes run from x = -3.5 on, one unit of rho to a unit.</summary>
        const float LaneZero = -3.5f, NowZ = 3.95f;

        /// <summary>A stream: the lane it leaves, its two bends on the way (frontier space), and its mouth in a tile (u, v).</summary>
        sealed class Stream
        {
            public string Civ, Tile;

            /// <summary>Its lane at Now, as rho; read from the branch where the civilization still lives.</summary>
            public float Lane, Half;

            public Vector2 First, Last, Mouth;

            /// <summary>How wide its delta is, and its part of the grains.</summary>
            public float Wide, Part;

            public int Index;
        }

        static readonly Stream[] Streams =
        {
            new Stream { Civ = "united_states", Lane = 0.69f, Half = 0.36f, First = new Vector2(-3.0f, 2.6f), Last = new Vector2(-3.35f, 1.7f), Tile = "USA", Mouth = new Vector2(0.60f, 0.30f), Wide = 0.30f, Part = 1.5f },
            // the Nile's peoples left the branch's chart long ago: their lane is the last one they held
            new Stream { Civ = null, Lane = 1.11f, Half = 0.05f, First = new Vector2(-2.6f, 2.6f), Last = new Vector2(-3.5f, 0.9f), Tile = "AFR", Mouth = new Vector2(-1.0f, 0.55f), Wide = 0.30f, Part = 1.5f },
            new Stream { Civ = "britain", Lane = 1.555f, Half = 0.05f, First = new Vector2(-2.0f, 3.3f), Last = new Vector2(-1.95f, 2.7f), Tile = "GBR", Mouth = new Vector2(-0.02f, 0.12f), Wide = 0.12f, Part = 0.5f },
            new Stream { Civ = "france", Lane = 2.2f, Half = 0.055f, First = new Vector2(-1.35f, 3.3f), Last = new Vector2(-1.45f, 2.9f), Tile = "EU27", Mouth = new Vector2(-0.22f, 0.30f), Wide = 0.16f, Part = 0.6f },
            new Stream { Civ = "holy_roman_empire", Lane = 3.155f, Half = 0.08f, First = new Vector2(-0.4f, 3.3f), Last = new Vector2(-0.75f, 3.0f), Tile = "EU27", Mouth = new Vector2(0.36f, 0.40f), Wide = 0.16f, Part = 0.6f },
            new Stream { Civ = "russia", Lane = 3.34f, Half = 0.09f, First = new Vector2(0.0f, 3.2f), Last = new Vector2(0.9f, 2.9f), Tile = "RUS", Mouth = new Vector2(-0.30f, 0.05f), Wide = 0.14f, Part = 0.6f },
            new Stream { Civ = "indians", Lane = 3.645f, Half = 0.2f, First = new Vector2(0.55f, 2.9f), Last = new Vector2(2.1f, 2.5f), Tile = "IND", Mouth = new Vector2(-0.45f, 0.95f), Wide = 0.16f, Part = 1.4f },
            new Stream { Civ = "chinese", Lane = 4.335f, Half = 0.45f, First = new Vector2(2.2f, 3.45f), Last = new Vector2(3.3f, 3.1f), Tile = "CHN", Mouth = new Vector2(-0.70f, 0.50f), Wide = 0.36f, Part = 1.7f },
            new Stream { Civ = "japan", Lane = 4.91f, Half = 0.09f, First = new Vector2(3.9f, 4.0f), Last = new Vector2(7.2f, 3.2f), Tile = "JPN", Mouth = new Vector2(0.36f, 0.45f), Wide = 0.14f, Part = 0.7f }
        };

        const int MostRoutes = 16;

        static readonly int FromId = Shader.PropertyToID("_FrFrom"), ToId = Shader.PropertyToID("_FrTo"), RouteId = Shader.PropertyToID("_FrRoute"),
            AlphaId = Shader.PropertyToID("_Alpha"), GrainId = Shader.PropertyToID("_Grain");

        FrontierLand land;
        HumanWorld humans;
        Material material;
        MeshRenderer view;
        readonly Vector4[] from = new Vector4[MostRoutes], to = new Vector4[MostRoutes], route = new Vector4[MostRoutes];
        int version = -1;
        float light = 1;

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            humans = ctx.Shared<HumanWorld>(HumanWorld.SharedKey);
        }

        public override void Upload(GraphContext ctx)
        {
            if (land == null || !FrontierRoot.Ready) return;
            transform.SetParent(FrontierRoot.Transform, false);
            float parts = 0;
            foreach (Stream s in Streams)
            {
                parts += s.Part;
                for (int i = 0; i < land.Tiles.Count; i++)
                {
                    if (land.Tiles[i].id == s.Tile) s.Index = i;
                }

                if (s.Civ == null || humans == null || !humans.ById.TryGetValue(s.Civ, out Civ civ) || !humans.TryBand(civ, humans.NowYear, out float lo, out float hi)) continue;
                s.Lane = 0.5f * (lo + hi);
                s.Half = 0.5f * (hi - lo);
            }

            List<Vector4> grains = new List<Vector4>(Grains);
            for (int r = 0; r < Streams.Length; r++)
            {
                int n = Mathf.RoundToInt(Grains * Streams[r].Part / parts);
                for (int i = 0; i < n; i++)
                {
                    // dense in the middle, loose at the banks; some run in channels of their own
                    float lane = FrontierLand.Hash(i, r, 501u) + FrontierLand.Hash(i, r, 502u) + FrontierLand.Hash(i, r, 503u) - 1.5f;
                    if (FrontierLand.Hash(i, r, 506u) < 0.35f) lane = Mathf.Round(lane * 2.5f) / 2.5f + 0.12f * (FrontierLand.Hash(i, r, 507u) - 0.5f);
                    grains.Add(new Vector4(r, (i + FrontierLand.Hash(i, r, 504u)) / n, lane, FrontierLand.Hash(i, r, 505u)));
                }
            }

            material = new Material(Shader.Find("Why/FrRuler")) { name = "FrontierEstuary", renderQueue = 3010 };
            material.SetFloat("_Stream", 1);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
            view = AddMesh("Estuary", Mesh(grains), material);
        }

        /// <summary>One triangle a grain, big enough to hold its round light.</summary>
        static Mesh Mesh(List<Vector4> at)
        {
            int n = at.Count;
            List<Vector4> pos = new List<Vector4>(3 * n);
            List<Vector2> corner = new List<Vector2>(3 * n);
            int[] ix = new int[3 * n];
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 3; k++)
                {
                    pos.Add(at[i]);
                    corner.Add(k == 0 ? new Vector2(-1, -1) : k == 1 ? new Vector2(-1, 3) : new Vector2(3, -1));
                    ix[3 * i + k] = 3 * i + k;
                }
            }

            Mesh m = new Mesh { name = "FrontierEstuary", indexFormat = IndexFormat.UInt32 };
            VertexAttributeDescriptor[] layout =
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1)
            };
            m.SetVertexBufferParams(3 * n, layout);
            m.SetVertexBufferData(pos, 0, 0, 3 * n);
            m.SetVertexBufferData(corner, 0, 0, 3 * n, 1);
            m.SetIndices(ix, MeshTopology.Triangles, 0, false);
            m.bounds = new Bounds(new Vector3(0.4f, 0.6f, 0.6f), new Vector3(16, 6, 10));
            return m;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (view == null) return;
            FrontierState.Ease(ref light, FrontierState.Lens == Lens.People, 0.45f);
            float d = FrontierRoot.Distance, show = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(GoneAt, WholeAt, d)) * light;
            // a raised sea asks something else, and would lift the streams over the land they lead to
            show *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.3f, 2.6f, FrontierRoot.Sea)) * (1 - FrontierRoot.True);
            bool on = show > 0.01f && FrontierRoot.Presence > 0;
            if (view.enabled != on) view.enabled = on;
            if (!on) return;
            if (version != FrontierRoot.Version)
            {
                version = FrontierRoot.Version;
                Lay();
            }

            // the same light on fewer pixels from farther off
            material.SetFloat(AlphaId, 0.62f * show * Mathf.Min(1, 10.4f / d));
            material.SetFloat(GrainId, 0.95f * Mathf.Max(1, ScreenLayout.UiScale));
        }

        /// <summary>The streams' courses for the year shown: the lands move, and their mouths with them.</summary>
        void Lay()
        {
            for (int r = 0; r < Streams.Length; r++)
            {
                Stream s = Streams[r];
                Vector2 mouth = land.Centre(s.Index) + land.Scaled(s.Index, s.Mouth.x, s.Mouth.y), source = new Vector2(LaneZero + s.Lane, NowZ);
                float length = 0;
                Vector2 last = source;
                for (int i = 1; i <= 12; i++)
                {
                    float t = i / 12f, q = 1 - t;
                    Vector2 p = q * q * q * source + 3 * q * q * t * s.First + 3 * q * t * t * s.Last + t * t * t * mouth;
                    length += (p - last).magnitude;
                    last = p;
                }

                from[r] = new Vector4(source.x, source.y, s.First.x, s.First.y);
                to[r] = new Vector4(s.Last.x, s.Last.y, mouth.x, mouth.y);
                route[r] = new Vector4(s.Index, s.Half * 0.9f, s.Wide, FlowClock.SeamlessRate(Speed / Mathf.Max(length, 0.5f)));
            }

            Shader.SetGlobalVectorArray(FromId, from);
            Shader.SetGlobalVectorArray(ToId, to);
            Shader.SetGlobalVectorArray(RouteId, route);
        }
    }
}
