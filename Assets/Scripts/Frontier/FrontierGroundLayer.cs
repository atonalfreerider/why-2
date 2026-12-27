using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The land and the sea of the frontier: one mesh over every land for the world's distance and a finer square round the
    /// camera's focus close up, both raised in the vertex shader from the stored ranks and the zone's wealth curve for the
    /// year shown (WhyFrontier.hlsl), so a change of year is two small uploads. First of the frontier's layers: it creates
    /// the root and hands the shaders the frame's view.
    /// </summary>
    public sealed class FrontierGroundLayer : GraphLayer
    {
        public override int Order => 40;
        public override string[] Needs => Nothing;

        public override IEnumerable<string> RequiredTexts => new[] { FrontierLand.LandPath, FrontierLand.WorldPath, PowerShares.Path, FrontierTiers.Path };
        public override IEnumerable<string> RequiredBytes => new[] { FrontierLand.FieldPath };

        const int CurveTexels = FrontierLand.CurveTexels;

        /// <summary>World units between the vertices of the far mesh.</summary>
        const float FarCell = 0.0115f;

        /// <summary>The close square: cells a side, half its side against the camera's distance, and from which distance it helps.</summary>
        const int NearCells = 420;

        const float NearReach = 3.0f, NearFrom = 4.5f, NearEven = 0.26f;

        /// <summary>The same among people, where the eye is low and sees far along the ground.</summary>
        const float LowReach = 6.6f, LowEven = 0.13f;

        /// <summary>Rings of ground round the close square, each this much wider than the one inside: hills behind a crowd stay hills.</summary>
        const int Rings = 2, RingCells = 360;

        const float RingWider = 5f, RingEven = 0.2f, RingFrom = 0.16f, RingEnd = 2.2f;

        static readonly int LandId = Shader.PropertyToID("_FrLand"), CurveId = Shader.PropertyToID("_FrCurve"),
            TileId = Shader.PropertyToID("_FrTile"), ZoneId = Shader.PropertyToID("_FrZone"), LawId = Shader.PropertyToID("_FrLaw"),
            ViewId = Shader.PropertyToID("_FrView"), LookId = Shader.PropertyToID("_FrLook"), ShowId = Shader.PropertyToID("_FrShow"),
            SeaId = Shader.PropertyToID("_FrSea"), NearId = Shader.PropertyToID("_Near"), FocusId = Shader.PropertyToID("_Focus"), OtherId = Shader.PropertyToID("_Other"), PatchId = Shader.PropertyToID("_Patch"),
            HoleId = Shader.PropertyToID("_Hole"), CrestId = Shader.PropertyToID("_FrCrest"), CrowdId = Shader.PropertyToID("_FrCrowd"), CloseId = Shader.PropertyToID("_FrClose"),
            WorkId = Shader.PropertyToID("_FrWork"), WorkWasId = Shader.PropertyToID("_FrWorkWas"), FairId = Shader.PropertyToID("_FrFair");

        /// <summary>
        /// How far the lands' colours are brought up: at rest, under a lens that asks about something else, for the land that is picked or
        /// pointed at, and among people, who are people whatever is asked.
        /// </summary>
        const float ColourRest = 0.6f, ColourAside = 0f, ColourChosen = 1f, ColourNear = 0.8f;

        /// <summary>The same where one asks who holds power: how large the lands are is the answer, so their bodies must be seen.</summary>
        const float ColourSize = 0.3f;

        /// <summary>Seconds a change of work is seen as a flare.</summary>
        const float TurnSeconds = 1.4f;

        FrontierLand land;
        Vector3[] farVertices;
        int[] farIndices;
        Texture2DArray field, crest;
        Texture2D curve;
        Material far, near, across, sea;
        MeshRenderer farRenderer, nearRenderer, acrossRenderer, seaRenderer;
        readonly Material[] ring = new Material[Rings];
        readonly MeshRenderer[] ringRenderers = new MeshRenderer[Rings];
        readonly Vector4[] tiles = new Vector4[32], zones = new Vector4[32], work = new Vector4[32], workWas = new Vector4[32], fair = new Vector4[32];
        readonly float[] colour = new float[32];
        FrontierTiers tiers;

        /// <summary>The year whose work the lights have just left: it follows the year shown.</summary>
        float workYear;
        float curveYear = float.NaN;
        bool here;

        /// <summary>How bright each zone is: what everyone who dims it asked for (<see cref="Dim"/>), one times the other.</summary>
        public static readonly float[] ZoneLight = new float[32];

        static readonly Dictionary<object, float[]> wishes = new Dictionary<object, float[]>();

        /// <summary>One view's wish for a zone's light, 1 as it is. It holds until the same view asks for another.</summary>
        public static void Dim(object who, int zone, float light)
        {
            if (zone < 0 || zone >= ZoneLight.Length) return;
            if (!wishes.TryGetValue(who, out float[] mine))
            {
                if (light == 1) return;
                wishes[who] = mine = new float[ZoneLight.Length];
                System.Array.Fill(mine, 1);
            }

            if (mine[zone] == light) return;
            mine[zone] = light;
            float all = 1;
            foreach (KeyValuePair<object, float[]> w in wishes) all *= w.Value[zone];
            ZoneLight[zone] = all;
        }

        /// <summary>The same light for every zone.</summary>
        public static void Dim(object who, float light)
        {
            for (int z = 0; z < ZoneLight.Length; z++) Dim(who, z, light);
        }

        /// <summary>How loose the ground is, 0 solid to 1 a haze of grains: written by the future's layer for years that have not happened.</summary>
        public static float Loose { get; set; }

        public override void Prepare(GraphContext ctx)
        {
            land = FrontierLand.Load(ctx.Text(FrontierLand.LandPath), ctx.Text(FrontierLand.WorldPath), ctx.Text(PowerShares.Path), ctx.Bytes(FrontierLand.FieldPath));
            tiers = FrontierTiers.Load(ctx.Text(FrontierTiers.Path), land);
            ctx.Share(FrontierLand.SharedKey, land);        // last: who needs the land begins now, and reads the tiers too
            BuildFar();
        }

        void BuildFar()
        {
            List<Vector3> v = new List<Vector3>(260_000);
            List<int> ix = new List<int>(1_500_000);
            int n = land.Size;
            foreach (FrontierLand.Tile t in land.Tiles)
            {
                int cells = Mathf.Clamp(Mathf.RoundToInt(2 * t.half / FarCell), 60, n);
                int[] at = new int[(cells + 1) * (cells + 1)];
                bool[] keep = new bool[at.Length];
                for (int j = 0; j <= cells; j++)
                {
                    for (int i = 0; i <= cells; i++)
                    {
                        int x = Mathf.Min(n - 1, i * n / cells), y = Mathf.Min(n - 1, j * n / cells);
                        keep[j * (cells + 1) + i] = land.Field[t.Index * n * n + y * n + x].y > -0.055f;
                        at[j * (cells + 1) + i] = -1;
                    }
                }

                int Vertex(int i, int j)
                {
                    int k = j * (cells + 1) + i;
                    if (at[k] >= 0) return at[k];
                    at[k] = v.Count;
                    v.Add(new Vector3(2f * i / cells - 1, 2f * j / cells - 1, t.Index));
                    return at[k];
                }

                for (int j = 0; j < cells; j++)
                {
                    for (int i = 0; i < cells; i++)
                    {
                        int k = j * (cells + 1) + i;
                        if (!keep[k] && !keep[k + 1] && !keep[k + cells + 1] && !keep[k + cells + 2]) continue;
                        int a = Vertex(i, j), b = Vertex(i + 1, j), c = Vertex(i, j + 1), d = Vertex(i + 1, j + 1);
                        // the diagonal alternates, so ridges do not comb one way
                        if ((i + j & 1) == 0)
                        {
                            ix.Add(a); ix.Add(c); ix.Add(d);
                            ix.Add(a); ix.Add(d); ix.Add(b);
                        }
                        else
                        {
                            ix.Add(a); ix.Add(c); ix.Add(b);
                            ix.Add(b); ix.Add(c); ix.Add(d);
                        }
                    }
                }
            }

            farVertices = v.ToArray();
            farIndices = ix.ToArray();
        }

        public override void Upload(GraphContext ctx)
        {
            if (land == null) return;
            FrontierState.Reset();
            FrontierLabels.Reset();
            FrontierPicks.Reset();
            FrontierCards.Reset();
            FrontierRoot.Create(ctx.Root, land);
            transform.SetParent(FrontierRoot.Transform, false);
            wishes.Clear();
            System.Array.Fill(ZoneLight, 1);
            Loose = 0;

            int n = land.Size;
            bool full = SystemInfo.SupportsTextureFormat(TextureFormat.RGFloat);
            field = new Texture2DArray(n, n, land.Tiles.Count, full ? TextureFormat.RGFloat : TextureFormat.RGHalf, false, true)
            {
                name = "FrontierField", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            for (int t = 0; t < land.Tiles.Count; t++)
            {
                if (full) field.SetPixelData(land.Field, 0, t, t * n * n);
                else
                {
                    ushort[] half = new ushort[2 * n * n];
                    for (int k = 0; k < n * n; k++)
                    {
                        half[2 * k] = Mathf.FloatToHalf(land.Field[t * n * n + k].x);
                        half[2 * k + 1] = Mathf.FloatToHalf(land.Field[t * n * n + k].y);
                    }

                    field.SetPixelData(half, 0, t);
                }
            }

            field.Apply(false, true);
            crest = new Texture2DArray(n, n, land.Tiles.Count, TextureFormat.RG16, false, true)
            {
                name = "FrontierCrests", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            for (int t = 0; t < land.Tiles.Count; t++) crest.SetPixelData(land.Crest, 0, t, 2 * t * n * n);
            crest.Apply(false, true);
            curve = new Texture2D(CurveTexels, FrontierLand.CurveRows, TextureFormat.RFloat, false, true)
            {
                name = "FrontierCurves", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };

            Shader ground = Shader.Find("Why/FrGround");
            far = new Material(ground) { name = "FrontierGroundFar" };
            near = new Material(ground) { name = "FrontierGroundNear" };
            near.SetFloat(NearId, 1);
            across = new Material(near) { name = "FrontierGroundAcross" };
            sea = new Material(Shader.Find("Why/FrSea")) { name = "FrontierSea" };

            Bounds everywhere = new Bounds(new Vector3(0.4f, 0.6f, 0.1f), new Vector3(16, 6, 9));
            Mesh m = new Mesh { name = "FrontierLand", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(farVertices);
            m.SetIndices(farIndices, MeshTopology.Triangles, 0, false);
            m.bounds = everywhere;
            farRenderer = AddMesh("Land", m, far);
            Mesh square = Square(NearCells, NearCells);
            square.bounds = everywhere;
            nearRenderer = AddMesh("LandClose", square, near);
            nearRenderer.enabled = false;
            acrossRenderer = AddMesh("LandAcross", square, across);
            acrossRenderer.enabled = false;
            int ringCells = SystemInfo.deviceType == DeviceType.Handheld ? RingCells / 2 : RingCells;
            Mesh wide = Square(ringCells, ringCells);
            wide.bounds = everywhere;
            for (int k = 0; k < Rings; k++)
            {
                ring[k] = new Material(near) { name = "FrontierGroundRing" + k };
                ringRenderers[k] = AddMesh("LandRing" + k, wide, ring[k]);
                ringRenderers[k].enabled = false;
            }

            Mesh plane = new Mesh { name = "FrontierSea" };
            const float w = 9.5f, d = 4.3f;
            Vector3 c = new Vector3(0.4f, 0, 0.1f);
            plane.SetVertices(new[] { c + new Vector3(-w, 0, -d), c + new Vector3(w, 0, -d), c + new Vector3(-w, 0, d), c + new Vector3(w, 0, d) });
            plane.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
            plane.SetIndices(new[] { 0, 2, 1, 1, 2, 3 }, MeshTopology.Triangles, 0);
            seaRenderer = AddMesh("Sea", plane, sea);
            Debug.Log($"[Why] FrontierGroundLayer: {land.Tiles.Count} tiles of {land.Zones.Count} zones, {farVertices.Length} ground points, one patch {land.PersonSide * 1e6f:0.0} millionths wide");
            farVertices = null;
            farIndices = null;
        }

        static Mesh Square(int cells, int count)
        {
            Vector3[] v = new Vector3[(cells + 1) * (cells + 1)];
            int[] ix = new int[cells * cells * 6];
            for (int j = 0, k = 0; j <= cells; j++)
            {
                for (int i = 0; i <= cells; i++, k++) v[k] = new Vector3(2f * i / cells - 1, 2f * j / cells - 1, 0);
            }

            for (int j = 0, k = 0; j < cells; j++)
            {
                for (int i = 0; i < cells; i++)
                {
                    int a = j * (cells + 1) + i, b = a + 1, c = a + cells + 1, d = c + 1;
                    bool even = (i + j & 1) == 0;
                    ix[k++] = a; ix[k++] = c; ix[k++] = even ? d : b;
                    ix[k++] = even ? a : b; ix[k++] = even ? d : c; ix[k++] = even ? b : d;
                }
            }

            Mesh m = new Mesh { name = "FrontierClose", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetIndices(ix, MeshTopology.Triangles, 0, false);
            return m;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (far == null) return;
            FrontierRoot.Tick(rig);
            float show = Mathf.SmoothStep(0, 1, FrontierRoot.Presence);
            bool on = show > 0.002f;
            FrontierLabels.Tick(ctx.Labels, FrontierRoot.Presence > 0.6f);
            if (FrontierRoot.Here != here)
            {
                here = FrontierRoot.Here;
                ctx.Labels.DataLabelsHidden = here; // the clock's names, which would stand over the lands
            }

            if (FrontierRoot.Transform.gameObject.activeSelf != on) FrontierRoot.Transform.gameObject.SetActive(on);
            if (!on) return;

            bool first = float.IsNaN(curveYear);
            if (curveYear != land.Year) UploadCurves();
            Works(rig, first);
            for (int i = 0; i < land.Tiles.Count; i++)
            {
                FrontierLand.Tile t = land.Tiles[i];
                Vector2 c = land.Centre(i);
                tiles[i] = new Vector4(c.x, c.y, t.half, land.Grow(i));
                zones[i] = new Vector4(t.Zone, ZoneLight[t.Zone], land.Wide(i), land.Side(i));
            }

            float d = FrontierRoot.Distance;
            Vector3 focus = FrontierRoot.Focus;
            Shader.SetGlobalTexture(LandId, field);
            Shader.SetGlobalTexture(CurveId, curve);
            Shader.SetGlobalTexture(CrestId, crest);
            Shader.SetGlobalVectorArray(TileId, tiles);
            Shader.SetGlobalVectorArray(ZoneId, zones);
            Shader.SetGlobalVector(LawId, new Vector4(FrontierLaw.StepHeight, land.Size, CurveTexels, FrontierLand.RankEnd));
            Shader.SetGlobalVector(ViewId, new Vector4(focus.x, focus.z, d, FrontierRoot.PixelsAtOne));
            // from afar the whole world is clear; among people the other lands stand back in the haze
            float far01 = Mathf.SmoothStep(0, 1, d / 2.2f);
            Shader.SetGlobalVector(LookId, new Vector4(land.Lift, FrontierLaw.DebtDepth, Mathf.Max(Mathf.Lerp(0.5f, 14f, far01), 3f * d), Mathf.Max(Mathf.Lerp(6f, 34f, far01), 9f * d)));
            Shader.SetGlobalVector(ShowId, new Vector4(show, 1, Mathf.Clamp01(Loose), FlowClock.Wrapped));
            Shader.SetGlobalVector(SeaId, new Vector4(FrontierRoot.Sea, Mathf.SmoothStep(0, 1, FrontierRoot.Sea / 0.35f), FrontierRoot.True, FrontierRoot.Goal));

            // the finer square round the focus, on the land the camera looks at
            bool close = d < NearFrom;
            nearRenderer.enabled = close;
            int tile = close ? FrontierRoot.FocusTile : -1;
            // and on the land across the water, when its coast comes into the square
            int other = close ? land.NeighbourTile(new Vector2(focus.x, focus.z), tile, 0.8f * LowReach * d) : -1;
            acrossRenderer.enabled = other >= 0;
            far.SetFloat(FocusId, tile);
            far.SetFloat(OtherId, other);
            near.SetFloat(FocusId, tile);
            across.SetFloat(FocusId, other);
            float high = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.4f, 2f, d));
            float half = Mathf.Lerp(LowReach, NearReach, high) * d;
            Vector4 patch = new Vector4(half, Mathf.Lerp(LowEven, NearEven, high), NearCells, 0);
            near.SetVector(PatchId, patch);
            across.SetVector(PatchId, patch);
            Shader.SetGlobalVector(CloseId, new Vector4(close ? half : 0, patch.y, NearCells, FrontierLaw.GroundEnd));
            float covered = close ? half : 0;
            for (int k = 0; k < Rings; k++)
            {
                float reach = covered * RingWider;
                bool use = close && d < RingFrom && reach < RingEnd;
                ringRenderers[k].enabled = use;
                if (!use) continue;
                ring[k].SetFloat(FocusId, tile);
                ring[k].SetVector(PatchId, new Vector4(reach, RingEven, RingCells, 0));
                ring[k].SetVector(HoleId, new Vector4(covered, 0, 0, 0));
                covered = reach;
            }

            far.SetVector(HoleId, new Vector4(covered, close ? half : 0, 0, 0));
            // people beyond the reach of the close lights are painted on the ground, on the other lands from their coasts on
            float lights = 0.62f * Mathf.Max(rig.Cam.pixelWidth, rig.Cam.pixelHeight) * d / FrontierRoot.PixelsAtOne;
            Shader.SetGlobalVector(CrowdId, new Vector4(FrontierRoot.CrowdSide, lights, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.2f, 3.5f, d)), FrontierRoot.FocusTile));
        }

        /// <summary>What parts the people of each land by their work, for the year and the distance; and how far each land's colours are up.</summary>
        void Works(CameraRig rig, bool first)
        {
            float pixel = FrontierRoot.Distance / FrontierRoot.PixelsAtOne * Mathf.Max(1, Mathf.Min(rig.Cam.pixelWidth, rig.Cam.pixelHeight) / 1080f);
            float follow = 1 - Mathf.Exp(-GraphTime.Delta / (0.4f * TurnSeconds)), ease = 1 - Mathf.Exp(-GraphTime.Delta / 0.25f);
            Pick picked = FrontierState.Picked, over = FrontierPicks.Hovered;
            float rest = FrontierState.Lens == Lens.People ? ColourRest : FrontierState.Lens == Lens.Power ? ColourSize : ColourAside;
            workYear = first ? land.Year : Mathf.Lerp(workYear, land.Year, follow);
            if (Mathf.Abs(workYear - land.Year) < 0.02f) workYear = land.Year;
            float d = FrontierRoot.Distance, afar = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 6, d)), hills = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.012f, 0.12f, d));
            rest = Mathf.Lerp(ColourNear, rest, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.02f, 0.3f, d)));
            for (int z = 0; z < land.Zones.Count; z++)
            {
                bool chosen = picked != null && picked.Zone == z && picked.Kind == "zone" || over != null && over.Zone == z && over.Kind == "zone";
                Vector3 light = tiers.Fair(z, land.Year, afar);
                colour[z] = first ? rest : Mathf.Lerp(colour[z], chosen ? ColourChosen : rest, ease);
                int main = land.Zones[z].Tiles[0];
                float one = pixel / (land.Grow(main) * land.Wide(main));
                Vector3 now = tiers.Cuts(z, land.Year, one), was = workYear == land.Year ? now : tiers.Cuts(z, workYear, one);
                foreach (int i in land.Zones[z].Tiles)
                {
                    work[i] = new Vector4(now.x, now.y, now.z, colour[z]);
                    workWas[i] = was;
                    // among people none stands in a shade (FrLight), so there is nothing to make up for
                    fair[i] = Vector3.Lerp(Vector3.one, light, hills);
                }
            }

            Shader.SetGlobalVectorArray(WorkId, work);
            Shader.SetGlobalVectorArray(WorkWasId, workWas);
            Shader.SetGlobalVectorArray(FairId, fair);
        }

        void UploadCurves()
        {
            curveYear = land.Year;
            curve.SetPixelData(land.Curves, 0);
            curve.Apply(false, false);
        }
    }
}
