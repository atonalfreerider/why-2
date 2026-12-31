using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Laws
{
    /// <summary>
    /// E8 as one sees it: 240 points and 6,720 thin lines, drawn into a picture that lies exactly on the pixels of the screen, twice as fine as they
    /// are (LwRootStar.shader). It is drawn anew only when it moved, grew or turned; while the eye rests it costs one square.
    /// </summary>
    internal sealed class RootsStar
    {
        /// <summary>The light of one line for each pixel of radius, and at most: so E8 is as bright at every size.</summary>
        const float Light = 0.0006f, Most = 0.35f;

        /// <summary>A side of the picture beyond which it is only as fine as the screen.</summary>
        const int Fine = 2800;

        static readonly int StarId = Shader.PropertyToID("_LwStar"), PartId = Shader.PropertyToID("_LwPart");

        readonly Mesh lace, square;
        readonly Material material;
        readonly MeshRenderer shown;
        readonly int pass;
        readonly CommandBuffer draw = new CommandBuffer { name = "E8" };
        RenderTexture picture;
        (Vector2 At, float Radius, float Turn, int Wide, int High) drawn;
        Vector4 star, part;

        public RootsStar(RootsData data, Shader shader, Transform parent)
        {
            lace = Lace(data);
            square = new Mesh { name = "E8Square" };
            square.SetVertices(new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) });
            square.SetTriangles(new[] { 0, 1, 2, 2, 1, 3 }, 0);
            material = new Material(shader);
            pass = material.FindPass("LwRootLace");
            GameObject go = new GameObject("E8");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = square;
            shown = go.AddComponent<MeshRenderer>();
            shown.sharedMaterial = material;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
            shown.lightProbeUsage = LightProbeUsage.Off;
            shown.reflectionProbeUsage = ReflectionProbeUsage.Off;
            shown.enabled = false;
        }

        public void Drop()
        {
            draw.Release();
            if (picture != null) picture.Release();
            Object.Destroy(picture);
            Object.Destroy(material);
            Object.Destroy(lace);
            Object.Destroy(square);
        }

        /// <summary>Its lines and points in a circle of radius one.</summary>
        static Mesh Lace(RootsData data)
        {
            RootQuads q = new RootQuads();
            for (int e = 0; e < data.Edges.Length; e += 2)
            {
                int a = data.Edges[e], b = data.Edges[e + 1];
                Vector2 p = data.Points[a], r = data.Points[b], way = (r - p).normalized;
                // three greys by ring, the outer ones the whitest
                int rings = (a / RootsData.Around + b / RootsData.Around) / 5;
                Vector4 what = new Vector4(rings == 0 ? 0.55f : rings == 1 ? 0.78f : 1, 0, 0, 0);
                int v = q.Count;
                for (int side = -1; side <= 1; side += 2) q.Point(p, new Vector4(-way.y, way.x, side, 0), what);
                for (int side = -1; side <= 1; side += 2) q.Point(r, new Vector4(-way.y, way.x, side, 0), what);
                q.Close(v);
            }

            foreach (Vector2 p in data.Points)
            {
                int v = q.Count;
                for (int c = 0; c < 4; c++) q.Point(p, new Vector4(c % 2 == 0 ? -1 : 1, c < 2 ? -1 : 1, 0, 1), new Vector4(1, 1 / 120f, 0, 0));
                q.Close(v);
            }

            return q.ToMesh("E8");
        }

        /// <param name="at">Its middle, as its parent counts, which faces the eye.</param>
        /// <param name="pixels">Pixels to a unit there.</param>
        /// <param name="turn">How far it has turned, in degrees.</param>
        public void Tick(Camera cam, Vector3 at, float radius, float pixels, float turn, float alpha, float lift)
        {
            float r = radius * pixels, reach = r * 1.01f + 3;
            // the part of it that is on the screen, in whole pixels (in a headset the two eyes see it from two places: all of it)
            Vector2 screen = new Vector2(cam.pixelWidth, cam.pixelHeight), middle = new Vector2(reach, reach), lo = Vector2.zero, hi = 2 * middle;
            if (!Xr.XrSession.Active)
            {
                Vector3 seen = cam.WorldToViewportPoint(shown.transform.parent.TransformPoint(at));
                middle = new Vector2(seen.x * screen.x, seen.y * screen.y);
                lo = new Vector2(Mathf.Floor(Mathf.Max(middle.x - reach, -1)), Mathf.Floor(Mathf.Max(middle.y - reach, -1)));
                hi = new Vector2(Mathf.Ceil(Mathf.Min(middle.x + reach, screen.x + 1)), Mathf.Ceil(Mathf.Min(middle.y + reach, screen.y + 1)));
            }

            int wide = (int)(hi.x - lo.x), high = (int)(hi.y - lo.y);
            bool on = alpha > 0.004f && r > 1 && wide > 0 && high > 0;
            if (shown.enabled != on) shown.enabled = on;
            if (!on) return;
            Transform t = shown.transform;
            Vector2 off = ((lo + hi) * 0.5f - middle) / pixels;
            t.localPosition = at + (Vector3)off;
            t.localScale = new Vector3(wide / pixels, high / pixels, 1);

            // Clamp offscreen RenderTexture size (prevents 250k+ pixel requests when zooming close to E8 in VR)
            const int MaxTex = 2048;
            float fit = Mathf.Min(1f, (float)MaxTex / Mathf.Max(1, Mathf.Max(wide, high)));
            int texW = Mathf.Max(1, Mathf.RoundToInt(wide * fit));
            int texH = Mathf.Max(1, Mathf.RoundToInt(high * fit));
            int fine = Mathf.Max(texW, texH) * 2 <= Fine && Mathf.Max(texW, texH) * 2 <= MaxTex ? 2 : 1;
            float drawScale = fit * fine;
            Vector4 light = new Vector4(Mathf.Min(Most, Light * (r * fit) / Mathf.Max(0.5f, ScreenLayout.UiScale)), fine, alpha, lift);
            if (light != star) material.SetVector(StarId, star = light);
            (Vector2, float, float, int, int) now = ((middle - lo) * fit, r * fit, turn, texW, texH);
            bool same = picture != null && picture.IsCreated() && (drawn.At - now.Item1).sqrMagnitude < 1e-5f && Mathf.Abs(drawn.Radius - now.Item2) < 0.01f && drawn.Turn == turn
                && drawn.Wide == texW && drawn.High == texH;
            if (same) return;
            drawn = now;
            if (picture == null || picture.width < texW * fine || picture.height < texH * fine)
            {
                int w = Mathf.Min(MaxTex, Mathf.Max(picture != null ? picture.width : 0, (texW * fine + 63) / 64 * 64));
                int h = Mathf.Min(MaxTex, Mathf.Max(picture != null ? picture.height : 0, (texH * fine + 63) / 64 * 64));
                if (picture != null) picture.Release();
                Object.Destroy(picture);
                picture = new RenderTexture(w, h, 0, RenderTextureFormat.RHalf, RenderTextureReadWrite.Linear) { name = "E8", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                material.mainTexture = picture;
            }

            Vector4 used = new Vector4((float)texW * fine / picture.width, (float)texH * fine / picture.height, 0, 0);
            if (used != part) material.SetVector(PartId, part = used);
            draw.Clear();
            draw.SetRenderTarget(picture);
            draw.ClearRenderTarget(false, true, Color.clear);
            draw.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0, picture.width, 0, picture.height, -1, 1));
            draw.DrawMesh(lace, Matrix4x4.TRS((middle - lo) * drawScale, Quaternion.Euler(0, 0, turn), Vector3.one * (r * drawScale)), material, 0, pass);
            Graphics.ExecuteCommandBuffer(draw);
        }
    }
}
