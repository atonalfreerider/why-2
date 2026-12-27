using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// How large the lands may be in a year that has not come. Their middle is what they are now (no rule tested on 1980 to 2025 did better);
    /// how far they may stray from it is what such shares of the world's power really did. So a coast is no line there but a field: the
    /// ground is whole where even a bad time would leave it, loosens toward the coast, and beyond it grains lie on the water as thick as the
    /// chance that there will be land, out to where one future in twenty brings it. Each grain stands for one future for a while, then for
    /// another.
    /// </summary>
    public sealed class FrontierFieldLayer : GraphLayer
    {
        /// <summary>After the future's lens has said how loose the ground is.</summary>
        public override int Order => 63;
        public override string[] Needs => FrontierLand.Alone;

        /// <summary>Distances from the coast the chances are kept for, from so far inside to so far outside (at the 2025 size).</summary>
        const int Steps = 128;

        const float Reach = 1.1f;

        /// <summary>Of the looseness of all that has not happened this much stays on the ground that is sure.</summary>
        const float Calm = 0.3f;

        static readonly int ChanceId = Shader.PropertyToID("_FrChance"), MaybeId = Shader.PropertyToID("_FrMaybe"), ReachId = Shader.PropertyToID("_FrReach"), ShowId = Shader.PropertyToID("_FrShow");

        FrontierLand land;
        float[] times, chance;                                // by tile and distance: the land's size against now if its coast ran there, and the chance of that
        readonly float[] reach = new float[32];
        Texture2D chances;
        MeshRenderer view;
        Material material;
        float year = float.NaN, lens;
        Measure measure;

        /// <summary>How much of a coast is a field now, 0 to 1: none until today, none while one whole possible world is shown.</summary>
        public static float Open { get; private set; }

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            if (land == null) return;
            times = new float[32 * Steps];
            chance = new float[times.Length];
            System.Threading.Tasks.Parallel.For(0, land.Tiles.Count, Measure);
        }

        /// <summary>How large a land would be with its coast so far inside or outside the one it has: counted on its stored field.</summary>
        void Measure(int tile)
        {
            FrontierLand.Tile t = land.Tiles[tile];
            int n = land.Size;
            float half = t.half, cell = Mathf.Max(2 * half / n, 0.012f);
            double[] count = new double[Steps];
            for (float y = -half - Reach + 0.5f * cell; y < half + Reach; y += cell)
            {
                for (float x = -half - Reach + 0.5f * cell; x < half + Reach; x += cell)
                {
                    float inside = Coast(tile, x, y, n, half);
                    int k = Mathf.CeilToInt((Reach - inside) / (2 * Reach) * (Steps - 1));
                    if (k < Steps) count[Mathf.Max(0, k)]++;
                }
            }

            // from the innermost distance outward: all the ground that lies at least so deep inside
            double sum = 0, now = 0;
            for (int k = 0; k < Steps; k++)
            {
                sum += count[k];
                count[k] = sum;
                if (Distance(k) >= 0) now = sum;
            }

            for (int k = 0; k < Steps; k++) times[tile * Steps + k] = (float)(count[k] / System.Math.Max(1, now));
        }

        static float Distance(int k) => Reach - 2 * Reach * k / (Steps - 1);

        /// <summary>The distance to a tile's coast, inside positive; past the edge of what is stored, that of the edge and the way there (FrCoast in FrPower.hlsl).</summary>
        float Coast(int tile, float x, float y, int n, float half)
        {
            float cx = Mathf.Clamp(x, -half, half), cy = Mathf.Clamp(y, -half, half);
            int i = Mathf.Clamp((int)((cx / half * 0.5f + 0.5f) * n), 0, n - 1), j = Mathf.Clamp((int)((cy / half * 0.5f + 0.5f) * n), 0, n - 1);
            return land.Field[(tile * n + j) * n + i].y - new Vector2(x - cx, y - cy).magnitude;
        }

        public override void Upload(GraphContext ctx)
        {
            Shader.SetGlobalVector(ReachId, Vector4.zero);
            Open = 0;
            if (times == null || !FrontierRoot.Ready) return;
            chances = new Texture2D(Steps, 32, TextureFormat.RFloat, false, true) { name = "FrontierChances", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            material = new Material(Shader.Find("Why/FrField")) { name = "FrontierField" };
            Mesh plane = new Mesh { name = "FrontierField" };
            const float w = 9f, d = 4.6f;
            Vector3 c = new Vector3(0.4f, 0, 0.1f);
            plane.SetVertices(new[] { c + new Vector3(-w, 0, -d), c + new Vector3(w, 0, -d), c + new Vector3(-w, 0, d), c + new Vector3(w, 0, d) });
            plane.SetIndices(new[] { 0, 2, 1, 1, 2, 3 }, MeshTopology.Triangles, 0);
            plane.bounds = new Bounds(c, new Vector3(2 * w, 2, 2 * d));
            view = AddMesh("Field", plane, material);
            view.transform.SetParent(FrontierRoot.Transform, false);
            view.enabled = false;
            Shader.SetGlobalTexture(ChanceId, chances);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (view == null || FrontierRoot.Away) return;
            float now = Mathf.Clamp(FrontierRoot.Year, FrontierState.Today, land.LastYear), late = now - FrontierState.Today;
            FrontierState.Ease(ref lens, FrontierState.Lens == Lens.Future);
            bool on = late > 0.01f && FrontierRoot.Measure != Why.Frontier.Measure.People;
            // while the lands go over to another measure their coasts are on the way
            float open = on ? Mathf.Clamp01(late) * Mathf.Pow(FrontierRoot.Shown(FrontierRoot.Measure), 3) * FrontierFutureLayer.Unpacked : 0;
            view.enabled = open > 0.002f;
            Open = open;
            if (!view.enabled)
            {
                Shader.SetGlobalVector(ReachId, Vector4.zero);
                return;
            }

            if (now != year || FrontierRoot.Measure != measure)
            {
                year = now;
                measure = FrontierRoot.Measure;
                // as the ranges are said: 2050 is 25 years after the last numbers
                float after = late * (land.LastYear - FrontierLand.BaseYear) / (land.LastYear - FrontierState.Today);
                for (int t = 0; t < land.Tiles.Count; t++)
                {
                    land.Shares.Chances(land.Tiles[t].Zone, measure, after, times, chance, t * Steps, Steps);
                    int k = Steps - 1;
                    while (k > 0 && chance[t * Steps + k] <= 0) k--;
                    reach[t] = Mathf.Max(0, -Distance(Mathf.Min(k + 1, Steps - 1)));
                }

                chances.SetPixelData(chance, 0);
                chances.Apply(false, false);
                material.SetFloatArray(MaybeId, reach);
            }

            Shader.SetGlobalVector(ReachId, new Vector4(open, Reach, Steps, land.Tiles.Count));
            Vector4 show = Shader.GetGlobalVector(ShowId);
            show.z *= Mathf.Lerp(1, Mathf.Lerp(Calm, 1, lens), open);
            Shader.SetGlobalVector(ShowId, show);
        }
    }
}
