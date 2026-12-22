using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The checking tool's "test=1": is the ground of every land as large as its share of the world's power, has each of its people one
    /// patch, and do code and shader find the same ground? Told in the log; as an error where not.
    /// </summary>
    static class FrontierLandCheck
    {
        static readonly float[] Years = { 1980f, 1990f, 1995f, 2010f, 2025f };

        /// <summary>A side of the picture the shader fills: so many places squared.</summary>
        const int Places = 64;

        public static void Run()
        {
            FrontierLand land = FrontierRoot.Land;
            float[] byPower = new float[PowerShares.Count + 1];
            byPower[(int)Measure.Power] = 1;
            double[] ground = new double[land.Tiles.Count];
            int cells = land.Size * land.Size;
            foreach (FrontierLand.Tile t in land.Tiles)
            {
                double cell = 2.0 * t.half / land.Size;
                for (int k = 0; k < cells; k++) ground[t.Index] += land.Field[t.Index * cells + k].y > 0 ? cell * cell : 0;
            }

            double areas = 0, patches = 0;
            string worst = "", least = "";
            foreach (float year in Years)
            {
                double[] of = new double[land.Zones.Count];
                double all = 0;
                foreach (FrontierLand.Tile t in land.Tiles)
                {
                    land.Will(t.Index, year, byPower, out float size, out float side);
                    double a = ground[t.Index] * size * size, off = System.Math.Abs(a / side / side / (1000 * land.People(t.Index, year)) - 1);
                    of[year < land.Until && System.Array.IndexOf(land.Shares.union.tiles, t.id) >= 0 ? land.ZoneOf(land.Shares.union.land) : land.ZoneOf(t.zone)] += a;
                    all += a;
                    if (off <= patches) continue;
                    patches = off;
                    least = t.id + " " + year;
                }

                for (int z = 0; z < of.Length; z++)
                {
                    double off = System.Math.Abs(of[z] / all / land.Shares.Share(z, Measure.Power, year) - 1);
                    if (off <= areas) continue;
                    areas = off;
                    worst = land.Zones[z].id + " " + year;
                }
            }

            Vector2 far = Ground(land);
            string said = $"land check: areas within {100 * areas:0.00}% of the shares of power ({worst}), patches within {100 * patches:0.00}% of the people ({least}), " +
                          $"code and shader differ by at most {far.x:0.00000} in rank and {far.y:0.0000000} in coast";
            if (areas < 0.01 && patches < 0.01 && far.x < 0.01f && far.y < 1e-3f) Debug.Log(said);
            else Debug.LogError(said);
        }

        /// <summary>The largest differences between <see cref="FrontierLand.Rank"/> and FrRank over places in all tiles.</summary>
        static Vector2 Ground(FrontierLand land)
        {
            int n = Places * Places;
            Vector4[] at = new Vector4[n];
            for (int k = 0; k < n; k++)
            {
                FrontierLand.Tile t = land.Tiles[k % land.Tiles.Count];
                Vector2 m = t.half * land.Grow(t.Index) * new Vector2(1.8f * FrontierLand.Hash(k, 1, 77u) - 0.9f, 1.8f * FrontierLand.Hash(k, 2, 77u) - 0.9f);
                at[k] = new Vector4(t.Index, m.x, m.y, k);
            }

            Texture2D places = new Texture2D(Places, Places, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point }, back = new Texture2D(Places, Places, TextureFormat.RGBAFloat, false, true);
            places.SetPixelData(at, 0);
            places.Apply(false);
            RenderTexture target = RenderTexture.GetTemporary(Places, Places, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear), was = RenderTexture.active;
            Material material = new Material(Shader.Find("Why/FrCheck"));
            Graphics.Blit(places, target, material);
            RenderTexture.active = target;
            back.ReadPixels(new Rect(0, 0, Places, Places), 0, 0, false);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(target);
            Vector2 far = Vector2.zero;
            int seen = 0;
            foreach (Vector4 g in back.GetPixelData<Vector4>(0))
            {
                Vector4 p = at[Mathf.Clamp(Mathf.RoundToInt(g.z), 0, n - 1)];
                Vector2 r = land.Rank((int)p.x, new Vector2(p.y, p.z));
                far = Vector2.Max(far, new Vector2(Mathf.Abs(r.x - g.x), Mathf.Abs(r.y - g.y)));
                seen += g.x > 0 ? 1 : 0;
            }

            Object.Destroy(places);
            Object.Destroy(back);
            Object.Destroy(material);
            return seen > n / 8 ? far : new Vector2(99, 99);          // an empty picture agrees with nothing
        }
    }
}
