using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Humans.Social
{
    /// <summary>
    /// The most followed people at the present moment: one cloud per region (the United States, East Asia, South Asia, Europe, the
    /// rest of the world) above its streams where the human branch ends. Each person is a point of light, the larger the more
    /// people follow them, placed by the social graph's own force-directed layout, so those who follow each other stand near each
    /// other; faint ties join them, and a fine thread leads from the end of every living person's line up to their point.
    /// <para>Level of detail by distance from each cloud: far, only the lines that lead to it; nearer, its points; close, the ties
    /// and the names of the most followed. The clouds follow the warp (lens, unrolling) by re-placing their roots only when
    /// <see cref="GraphWarp.Version"/> changes.</para>
    /// <para>This layer also draws the popular people's lifelines (<see cref="PopularLines"/>), region by region, so a
    /// view can leave them out (<see cref="Strength"/>): they belong to the present moment, where a few words at a bundle's
    /// tip say what it is, and are quiet in the whole graph.</para>
    /// </summary>
    public sealed class PopularCloudsLayer : GraphLayer
    {
        public override int Order => 36;
        const float Lift = 1.35f;   // cloud height above the lifelines' top, in SMV heights

        /// <summary>The names an open cloud shows, and the radius of a point (px at 1080p), least and most followed.</summary>
        const int MostNames = 26;

        const float LeastRadius = 2.2f, MostRadius = 7.5f;

        static readonly Color Tie = new Color(0.20f, 0.42f, 1f);

        // the lifelines as the lifelines layer draws its figures: brighter in the views of people
        const float LineIntensity = 0.8f;
        const float ShowSpeed = 1.5f;
        const string PresentView = "present";

        /// <summary>The words at the tips of the bundles, in the present moment.</summary>
        const string Meaning = "the most followed", TitlePart = ": " + Meaning;

        /// <summary>What is added where the bundle belongs to no stream (the band outside them all).</summary>
        const string Elsewhere = "\n<size=94%>rest of the world</size>";

        /// <summary>
        /// The words at a tip stay this far under the top of the screen, and go no lower for it than this (px at 1080p): the label
        /// system reckons with one line and would cut the first of two. There they stand further right, clear of EAST beneath them.
        /// </summary>
        const float UnderTop = 24f, LowestForIt = 30f, ClearOfEast = 24f;

        static readonly Vector2 MeaningOffset = new Vector2(12, 0);
        static readonly int PxId = Shader.PropertyToID("_Px");

        sealed class RegionCloud
        {
            public int Region;
            public GameObject Root;
            public MeshRenderer Glow, Stars, Ties, Tethers;
            public Vector3 Data;            // cloud center, data space
            public float Radius = 1;        // world radius of the unit layout
            public int Threaded = -1;       // the warp its tethers were last drawn for
            public LabelSpec Title;
            public readonly List<(SocialPeople.Person p, LabelSpec label)> Names = new List<(SocialPeople.Person, LabelSpec)>();
        }

        SocialPeople people;
        PopularLines lines;

        /// <summary>What each region's bundle is, said at the tip of its brightest line.</summary>
        readonly List<(int region, LabelSpec label)> meanings = new List<(int, LabelSpec)>();

        readonly List<RegionCloud> clouds = new List<RegionCloud>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly LineMeshBuilder tethers = new LineMeshBuilder(); // one for all clouds: they are placed anew on every frame of a flight
        MeshRenderer[] regionLines = Array.Empty<MeshRenderer>();
        float[] shown = Array.Empty<float>();

        /// <summary>The regions whose cloud can be seen: its title says what it is, not the words at the bundle's tip.</summary>
        bool[] titled = Array.Empty<bool>();
        int warpVersion = -1;
        LabelSystem labelSystem;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            people = ctx.Shared<SocialPeople>(SocialPeople.SharedKey);
            lines = ctx.Shared<PopularLines>(PopularLines.PathsKey);
            labelSystem = ctx.Labels;
            if (people == null || lines == null) return;
            double now = DeepTime.NowYear;
            shown = new float[people.regions.Length];
            titled = new bool[people.regions.Length];
            regionLines = new MeshRenderer[people.regions.Length];
            for (int r = 0; r < people.regions.Length; r++)
            {
                shown[r] = 1;
                if (lines.ByRegion[r].VertexCount > 0)
                {
                    Mesh mesh = lines.ByRegion[r].ToMesh("Popular lifelines / " + people.regions[r].name); owned.Add(mesh);
                    // not additive: where they pile up they stay their own blue
                    Material mat = GraphMaterials.Line(Color.white, LineIntensity, GraphMaterials.QueueHumans + 2, false); owned.Add(mat);
                    regionLines[r] = AddMesh(mesh.name, mesh, mat);
                }
                AddMeaning(r, now, ctx);
                Vector3 band = lines.RegionNow[r];
                if (band == Vector3.zero) continue;
                var cloud = new RegionCloud { Region = r, Data = new Vector3(band.x, GraphStyle.HumansY + GraphStyle.SmvHeight * Lift, band.y) };
                Build(cloud, now, ctx);
                var t = new GameObject("Popular tethers / " + people.regions[r].name); t.transform.SetParent(transform, false);
                cloud.Tethers = MakeRenderer(t.transform, "Tethers", new LineMeshBuilder(), false);
                clouds.Add(cloud);
            }
            Debug.Log("[Why] PopularClouds: " + clouds.Count + " regional clouds of " + people.people.Length + " popular people");
        }

        void AddMeaning(int region, double now, GraphContext ctx)
        {
            SocialPeople.Person first = null;
            foreach (var p in people.ByRegion[region])
            {
                if (p.Alive(now) && lines.Ends.ContainsKey(p.Index) && (first == null || p.fol > first.fol)) first = p;
            }

            if (first == null) return;
            var label = new LabelSpec { Text = people.regions[region].civs.Length > 0 ? Meaning : Meaning + Elsewhere, Data = lines.Ends[first.Index], Priority = 60 + first.Fame, SizePx = 15, Color = Color.white,
                PixelOffset = MeaningOffset, Hidden = true, Fallbacks = new[] { new Vector2(12, 18), new Vector2(12, -18), new Vector2(12, 36) } };
            ctx.Labels?.Add(label); meanings.Add((region, label));
            if (people.regions[region].civs.Length > 0 && (loudest == null || label.Priority > loudest.Priority)) loudest = label;
        }

        /// <summary>The words at the tip of the stream with the most followed of all. Upright, where the streams' own names have no room at the right
        /// edge, only these stand and those outside the streams: the same words five times over tell nothing.</summary>
        LabelSpec loudest;

        void Build(RegionCloud cloud, double now, GraphContext ctx)
        {
            var region = people.regions[cloud.Region];
            cloud.Root = new GameObject("Social cloud / " + region.name); cloud.Root.transform.SetParent(transform, false);
            var ties = new LineMeshBuilder(); var glow = new SurfaceMeshBuilder();
            var points = new List<Vector3>(); var corners = new List<Vector4>(); var indices = new List<int>();
            var ranked = new List<SocialPeople.Person>(people.ByRegion[cloud.Region]); ranked.RemoveAll(p => !p.Alive(now)); ranked.Sort((a, b) => b.fol.CompareTo(a.fol));
            foreach (var p in ranked)
            {
                Star(points, corners, indices, Spread(p.Layout), Mathf.Lerp(LeastRadius, MostRadius, p.Fame), PopularLines.Id(p));
                if (cloud.Names.Count >= MostNames) continue;
                var label = new LabelSpec { Text = p.name, Fixed = true, Priority = 6 + 12 * p.Fame, Rank = 10 * p.Fame, SizePx = 14 + 2 * p.Fame, Color = GraphStyle.Text,
                    PixelOffset = new Vector2(8 + MostRadius * p.Fame, 0), Hidden = true, Ids = IdRange.Single(PopularLines.Id(p)) };
                ctx.Labels?.Add(label); cloud.Names.Add((p, label));
            }
            foreach (var e in people.edges)
            {
                var a = people.people[e[0]]; var b = people.people[e[1]];
                if (a.RegionIndex != cloud.Region || b.RegionIndex != cloud.Region || !a.Alive(now) || !b.Alive(now)) continue;
                Color c = Tie; c.a = e.Length > 2 && e[2] > 0 ? .20f : .09f;
                ties.AddSegment(Spread(a.Layout), Spread(b.Layout), c, .8f, 0, 0);
            }
            // a soft glow under the whole cloud
            Disc(glow, Vector3.zero, 1.1f, SocialPeople.White, .018f);
            cloud.Glow = MakeSurface(cloud.Root.transform, "Glow", glow);
            cloud.Ties = MakeRenderer(cloud.Root.transform, "Ties", ties, true);
            var mesh = new Mesh { name = "Stars" }; owned.Add(mesh);
            mesh.SetVertices(points); mesh.SetUVs(0, corners); mesh.SetTriangles(indices, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4);
            var mat = new Material(Shader.Find("Why/Stars")) { renderQueue = GraphMaterials.QueueHumans + 5 }; owned.Add(mat);
            cloud.Stars = AddMesh("Stars", mesh, mat); cloud.Stars.transform.SetParent(cloud.Root.transform, false);
            cloud.Title = new LabelSpec { Text = region.name + TitlePart, Fixed = true, Priority = 90, SizePx = 18, Color = Color.white, Hidden = true, Undimmed = true, Align = TMPro.TextAlignmentOptions.Center };
            ctx.Labels?.Add(cloud.Title);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (people == null || lines == null || rig == null) return;
            if (warpVersion != GraphWarp.Version) { warpVersion = GraphWarp.Version; Place(); }
            string view = GraphRoot.Instance != null && GraphRoot.Instance.CurrentPreset != null ? GraphRoot.Instance.CurrentPreset.Id : "";
            bool any = false;
            for (int r = 0; r < shown.Length; r++)
            {
                shown[r] = Mathf.MoveTowards(shown[r], Strength(view), GraphTime.Delta * ShowSpeed);
                if (regionLines[r] == null) continue;
                GraphMaterials.SetAlpha(regionLines[r].sharedMaterial, shown[r]);
                regionLines[r].enabled = shown[r] > .002f;
            }
            foreach (var (region, label) in meanings)
            {
                bool hide = view != PresentView || titled[region] || ScreenLayout.IsPortrait && label != loudest && people.regions[region].civs.Length > 0;
                if (label.Hidden != hide) { label.Hidden = hide; any = true; }
                if (hide) continue;
                float room = (Screen.height - rig.Cam.WorldToScreenPoint(GraphWarp.ToWorld(label.Data)).y) / LabelSystem.UiScale - UnderTop;
                Vector2 offset = room < 0 && room > -LowestForIt ? MeaningOffset + new Vector2(ClearOfEast, Mathf.Floor(room)) : MeaningOffset;
                if (label.PixelOffset != offset) { label.PixelOffset = offset; any = true; }
            }
            Vector3 cam = rig.Cam.transform.position;
            foreach (var c in clouds)
            {
                float s = shown[c.Region];
                if (c.Root.activeSelf != s > .002f) c.Root.SetActive(s > .002f);
                Vector3 center = c.Root.transform.position;
                float d = Vector3.Distance(cam, center) / Mathf.Max(1e-4f, c.Radius);
                // from afar the bundle says it all: its stars, and the threads to them, come as the camera comes closer
                float mid = Smooth(14, 5, d), near = Smooth(5, 2.2f, d);
                float own = s > .002f ? Mathf.Lerp(s, 1, near) : 0;
                float thread = .5f * mid * s;
                c.Tethers.enabled = thread > .002f;
                if (c.Tethers.enabled && c.Threaded != warpVersion) { c.Threaded = warpVersion; Thread(c); }
                GraphMaterials.SetAlpha(c.Tethers.sharedMaterial, thread);
                GraphMaterials.SetAlpha(c.Glow.sharedMaterial, .65f * mid * s);
                GraphMaterials.SetAlpha(c.Stars.sharedMaterial, mid * own);
                c.Stars.sharedMaterial.SetFloat(PxId, LabelSystem.UiScale);
                GraphMaterials.SetAlpha(c.Ties.sharedMaterial, near * own);
                bool seen = titled[c.Region] = mid > .3f && s > .1f, open = near > .3f && s > .1f;
                if (c.Title.Hidden == seen) { c.Title.Hidden = !seen; any = true; }
                foreach (var n in c.Names)
                {
                    if (n.label.Hidden == open) { n.label.Hidden = !open; any = true; }
                }
            }
            if (any) labelSystem?.MarkDirty();
        }

        /// <summary>
        /// How strongly a view shows the popular people: they are what the present moment is about, a quiet light where the
        /// whole graph ends, and absent where the streams, the two bands, the strata or the human family are the subject, and in the
        /// frontier, where the same people are stars over their lands.
        /// </summary>
        static float Strength(string view)
        {
            switch (view)
            {
                case "hominins":
                case "prehistory":
                case "civilizations":
                case "modern":
                case "smv":
                case "footprint":
                case "frontier":
                case Bands.StreamViews.Follow: return 0;
                case PresentView: return .5f;
                default: return .16f;
            }
        }

        /// <summary>Re-places every cloud and its labels for the current warp.</summary>
        void Place()
        {
            foreach (var c in clouds)
            {
                Vector3 band = lines.RegionNow[c.Region];
                Vector3 w0 = GraphWarp.ToWorld(c.Data), w1 = GraphWarp.ToWorld(c.Data + new Vector3(0, 0, Mathf.Max(.01f, band.z)));
                c.Radius = Mathf.Clamp(Vector3.Distance(w0, w1) * .9f, .02f, Vector3.Distance(w0, GraphWarp.ToWorld(c.Data + new Vector3(0, GraphStyle.SmvHeight, 0))) * .8f);
                c.Root.transform.position = w0; c.Root.transform.localScale = Vector3.one * c.Radius;
                foreach (var n in c.Names) n.label.Data = w0 + Spread(n.p.Layout) * c.Radius;
                c.Title.Data = w0 + Vector3.up * (1.15f * c.Radius);
            }
            labelSystem?.MarkDirty();
        }

        /// <summary>Draws a cloud's tethers anew, from each lifeline's end up to its star: a mesh of its own for every warp, so only while they can be seen.</summary>
        void Thread(RegionCloud c)
        {
            double now = DeepTime.NowYear;
            Vector3 w0 = c.Root.transform.position;
            tethers.Clear();
            foreach (var p in people.ByRegion[c.Region])
            {
                if (!p.Alive(now) || !lines.Ends.TryGetValue(p.Index, out Vector3 end)) continue;
                Color col = Tie; col.a = .10f + .30f * p.Fame;
                tethers.AddSegment(GraphWarp.ToWorld(end), w0 + Spread(p.Layout) * c.Radius, col, .6f, 0, 0, 1.2f);
            }
            Replace(c.Tethers, tethers);
        }

        /// <summary>The force-directed layout crowds its hubs at the center; a radial power spreads the core so stars stay apart.</summary>
        public static Vector3 Spread(Vector3 v)
        {
            float r = v.magnitude; return r < 1e-5f ? v : v * (Mathf.Pow(r, .55f) / r);
        }

        static void Star(List<Vector3> points, List<Vector4> corners, List<int> indices, Vector3 at, float radius, int id)
        {
            int first = points.Count;
            for (int c = 0; c < 4; c++)
            {
                points.Add(at);
                corners.Add(new Vector4(c % 2 * 2 - 1, c / 2 * 2 - 1, radius, id));
            }

            indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
            indices.Add(first + 2); indices.Add(first + 1); indices.Add(first + 3);
        }

        static void Disc(SurfaceMeshBuilder b, Vector3 c, float r, Color color, float alpha)
        {
            for (int axis = 0; axis < 3; axis++)
            {
                var inner = new Vector3[49]; var outer = new Vector3[49];
                for (int k = 0; k < 49; k++)
                {
                    float a = k * Mathf.PI * 2 / 48; Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Vector3 v = axis == 0 ? new Vector3(d.x, 0, d.y) : axis == 1 ? new Vector3(d.x, d.y, 0) : new Vector3(0, d.x, d.y);
                    inner[k] = c; outer[k] = c + v * r;
                }
                Color a0 = color; a0.a = alpha; Color a1 = color; a1.a = 0;
                b.AddBand(inner, outer, new[] { (Color32)a0 }, new[] { (Color32)a1 }, 0, 2f);
            }
        }

        MeshRenderer MakeRenderer(Transform parent, string name, LineMeshBuilder b, bool additive)
        {
            Mesh mesh = b.ToMesh(name); owned.Add(mesh);
            Material mat = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1, GraphMaterials.QueueHumans + 5, additive)); owned.Add(mat);
            var r = AddMesh(name, mesh, mat); r.transform.SetParent(parent, false); return r;
        }

        MeshRenderer MakeSurface(Transform parent, string name, SurfaceMeshBuilder b)
        {
            Mesh mesh = b.ToMesh(name); owned.Add(mesh);
            Material mat = GraphMaterials.Raw(GraphMaterials.Surface(Color.white, 1, GraphMaterials.QueueHumans + 4, true)); owned.Add(mat);
            var r = AddMesh(name, mesh, mat); r.transform.SetParent(parent, false); return r;
        }

        void Replace(MeshRenderer r, LineMeshBuilder b)
        {
            if (!r) return;
            var f = r.GetComponent<MeshFilter>(); if (f.sharedMesh) { owned.Remove(f.sharedMesh); Destroy(f.sharedMesh); }
            f.sharedMesh = b.ToMesh(r.name); owned.Add(f.sharedMesh);
        }

        static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

        void OnDestroy() { foreach (var o in owned) if (o) Destroy(o); }
    }
}
