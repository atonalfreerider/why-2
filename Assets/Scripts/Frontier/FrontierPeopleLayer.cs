using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// Everyone alive, as lights on the ground they own. The lands carry a lattice with one cell per person (as wide as the land has
    /// room for each, <see cref="FrontierLand.Side"/>); a light of level k holds 4^k people and stands where one of them stands, so zooming in never replaces a
    /// light: the people between it and its neighbours light up, down to one light a person.
    ///
    /// Levels 8 and up lie in one mesh over all lands; the finer ones are drawn as squares of cells round the camera's focus.
    /// </summary>
    public sealed class FrontierPeopleLayer : GraphLayer
    {
        public override int Order => 50;
        public override string[] Needs => FrontierLand.Alone;

        /// <summary>The level of the mesh over all lands: 4^8 = 65,536 people a light.</summary>
        const int FarLevel = 8;

        const int TopLevel = 12;

        /// <summary>Half the side of the close lattices, in cells: a finer level needs more cells to fill the screen.</summary>
        static readonly int[] NearHalves = { 32, 64, 128, 256 };

        static readonly int LevelId = Shader.PropertyToID("_Level"), OriginId = Shader.PropertyToID("_Origin"),
            FocusId = Shader.PropertyToID("_Focus"), NearId = Shader.PropertyToID("_Near");

        FrontierLand land;
        readonly List<Vector4> lights = new List<Vector4>(200_000);
        readonly Material[] near = new Material[FarLevel];
        readonly MeshRenderer[] nearRenderers = new MeshRenderer[FarLevel];
        readonly MeshFilter[] nearFilters = new MeshFilter[FarLevel];
        readonly Mesh[] squares = new Mesh[4];

        /// <summary>Of each close lattice where it lies now (its middle cell) and half its side, as the shader is told.</summary>
        readonly Vector4[] origins = new Vector4[FarLevel];

        static FrontierPeopleLayer instance;

        /// <summary>
        /// Whether the person of a cell has a light now. Each has one in one lattice only, the coarsest that holds them; a fine
        /// lattice lies round the focus alone, so far from it only one in four, in sixteen and so on are drawn.
        /// </summary>
        public static bool Shows(int x, int y)
        {
            if (instance == null) return true;
            int level = 0;
            for (; level < FarLevel; level++)
            {
                Child(x >> (level + 1), y >> (level + 1), level + 1, out int cx, out int cy);
                if (cx != x >> level || cy != y >> level) break;
            }

            if (level == FarLevel) return true;
            if (!instance.nearRenderers[level].enabled) return false;
            Vector4 o = instance.origins[level];
            // at the rim a lattice fades out (FrPeople.shader): what is all but gone there cannot be met
            return Mathf.Max(Mathf.Abs((x >> level) - o.x + 0.5f), Mathf.Abs((y >> level) - o.y + 0.5f)) < 0.96f * o.z;
        }

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            if (land == null) return;
            foreach (FrontierLand.Tile t in land.Tiles)
            {
                // as many cells as ever have people; the shader hides those off the coast in the year shown
                double most = 0;
                for (int y = land.FirstYear; y <= land.LastYear; y += 5) most = System.Math.Max(most, land.People(t.Index, y));
                float side = (1 << FarLevel) * (float)System.Math.Sqrt(t.area / (1000 * most));
                int reach = Mathf.CeilToInt(t.half / side);
                for (int j = -reach; j < reach; j++)
                {
                    for (int i = -reach; i < reach; i++)
                    {
                        float x = (i + 0.5f) * side, y = (j + 0.5f) * side;
                        int px = (int)((x / t.half * 0.5f + 0.5f) * land.Size), py = (int)((y / t.half * 0.5f + 0.5f) * land.Size);
                        if (px < 0 || py < 0 || px >= land.Size || py >= land.Size) continue;
                        if (land.Field[(t.Index * land.Size + py) * land.Size + px].y < -0.5f * side) continue;
                        lights.Add(new Vector4(i, j, t.Index, Holds(i, j)));
                    }
                }
            }
        }

        /// <summary>The highest level whose light stands at this cell's person.</summary>
        static int Holds(int x, int y)
        {
            int level = FarLevel;
            while (level < TopLevel)
            {
                int ux = x >> 1, uy = y >> 1;
                Child(ux, uy, level + 1, out int cx, out int cy);
                if (cx != x || cy != y) break;
                x = ux;
                y = uy;
                level++;
            }

            return level;
        }

        /// <summary>The child cell in which a cell's own person stands (FrChild in FrPeople.shader).</summary>
        public static void Child(int x, int y, int level, out int cx, out int cy)
        {
            uint h = FrontierLand.HashBits(x, y, (uint)level + 101u);
            cx = x * 2 + (int)(h & 1u);
            cy = y * 2 + (int)(h >> 1 & 1u);
        }

        public override void Upload(GraphContext ctx)
        {
            if (land == null || !FrontierRoot.Ready) return;
            instance = this;
            transform.SetParent(FrontierRoot.Transform, false);
            Shader shader = Shader.Find("Why/FrPeople");
            Bounds everywhere = new Bounds(new Vector3(0.4f, 0.6f, 0.1f), new Vector3(16, 6, 9));

            Material far = new Material(shader) { name = "FrontierPeople" };
            far.SetFloat(LevelId, FarLevel);
            AddMesh("People", Lights(lights, everywhere), far);

            for (int n = 0; n < squares.Length; n++)
            {
                int half = NearHalves[n];
                List<Vector4> cells = new List<Vector4>(4 * half * half);
                for (int j = -half; j < half; j++)
                {
                    for (int i = -half; i < half; i++) cells.Add(new Vector4(i, j, 0, 0));
                }

                squares[n] = Lights(cells, everywhere);
            }

            for (int k = 0; k < FarLevel; k++)
            {
                near[k] = new Material(shader) { name = "FrontierPeople" + k };
                near[k].SetFloat(NearId, 1);
                near[k].SetFloat(LevelId, k);
                nearRenderers[k] = AddMesh("People" + k, squares[0], near[k]);
                nearFilters[k] = nearRenderers[k].GetComponent<MeshFilter>();
                nearRenderers[k].enabled = false;
            }

            Debug.Log($"[Why] FrontierPeopleLayer: {lights.Count} lights of 65,536 people, {FarLevel} finer levels");
            lights.Clear();
        }

        /// <summary>One triangle a light, big enough to hold its square.</summary>
        static Mesh Lights(List<Vector4> at, Bounds bounds)
        {
            int n = at.Count;
            Vector4[] pos = new Vector4[3 * n];
            Vector2[] corner = new Vector2[3 * n];
            int[] ix = new int[3 * n];
            for (int i = 0; i < n; i++)
            {
                pos[3 * i] = pos[3 * i + 1] = pos[3 * i + 2] = at[i];
                corner[3 * i] = new Vector2(-1, -1);
                corner[3 * i + 1] = new Vector2(-1, 3);
                corner[3 * i + 2] = new Vector2(3, -1);
                ix[3 * i] = 3 * i;
                ix[3 * i + 1] = 3 * i + 1;
                ix[3 * i + 2] = 3 * i + 2;
            }

            Mesh m = new Mesh { name = "FrontierLights", indexFormat = IndexFormat.UInt32 };
            VertexAttributeDescriptor[] layout =
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1)
            };
            m.SetVertexBufferParams(3 * n, layout);
            m.SetVertexBufferData(pos, 0, 0, 3 * n);
            m.SetVertexBufferData(corner, 0, 0, 3 * n, 1);
            m.SetIndices(ix, MeshTopology.Triangles, 0, false);
            m.bounds = bounds;
            return m;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (!FrontierRoot.Ready || near[0] == null || FrontierRoot.Away) return;
            int tile = FrontierRoot.FocusTile;
            Vector2 focus = new Vector2(FrontierRoot.Focus.x, FrontierRoot.Focus.z) - land.Centre(tile);
            float patch = FrontierRoot.CrowdSide * FrontierRoot.PixelsAtOne / FrontierRoot.Distance, wide = land.Side(tile) / FrontierRoot.CrowdSide;
            for (int k = 0; k < FarLevel; k++)
            {
                float side = land.Side(tile) * (1 << k), apart = patch * (1 << k);
                // a level nobody could tell apart, or so coarse that hardly one of it is on the screen, stays off
                bool on = apart > 1.7f && apart < 900f;
                nearRenderers[k].enabled = on;
                if (!on) continue;
                int n = 0;
                float reach = 0.62f * Mathf.Max(rig.Cam.pixelWidth, rig.Cam.pixelHeight);
                while (n < squares.Length - 1 && NearHalves[n] * apart * wide < reach) n++;
                if (Application.isMobilePlatform) n = Mathf.Min(n, 1);
                if (nearFilters[k].sharedMesh != squares[n]) nearFilters[k].sharedMesh = squares[n];
                origins[k] = new Vector4(Mathf.Floor(focus.x / side), Mathf.Floor(focus.y / side), NearHalves[n], 0);
                near[k].SetVector(OriginId, origins[k]);
                near[k].SetFloat(FocusId, tile);
            }
        }
    }
}
