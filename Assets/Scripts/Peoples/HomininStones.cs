using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why
{
    /// <summary>
    /// The first things our line made, cut from facets as they were cut from stone: a hand axe that turns slowly to and fro, and a
    /// hearth, a ring of stones with a flame of shards that flickers. Each stands on a line where the first one was found and faces
    /// the viewer.
    /// </summary>
    public sealed class HomininStones
    {
        const float TurnDegrees = 32, TurnSeconds = 9;

        sealed class Thing
        {
            public Vector3 Data;
            public float Size, Top, Phase;
            public bool Fire;
            public LabelSpec Name;
            public Transform Root;
            public Renderer Stone, Flame;
            public FacetMesh Stones, Flames;
        }

        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        readonly List<Thing> things = new List<Thing>();
        Material material;
        MaterialPropertyBlock block;
        bool shown;

        /// <summary>Worker thread: cuts a thing and makes its name, which the caller adds to its labels.</summary>
        /// <param name="data">Where it stands (graph data space).</param>
        /// <param name="size">World units its unit takes; it is about one unit tall.</param>
        public LabelSpec Add(PeoplesData.Mark source, Vector3 data, float size, Color tint, int id)
        {
            var t = new Thing { Data = data, Size = size, Phase = Mathf.Repeat(id * 0.381f, 1), Fire = source.id == "hearth" };
            t.Stones = new FacetMesh { Id = id };
            if (t.Fire)
            {
                t.Flames = new FacetMesh { Id = id };
                Hearth(t.Stones, t.Flames, tint);
                t.Top = 0.98f;
            }
            else
            {
                Axe(t.Stones, tint);
                t.Top = 1.02f;
            }

            t.Name = new LabelSpec
            {
                Text = source.name, Data = data, Fixed = true, PixelOffset = new Vector2(0, 12), Align = TextAlignmentOptions.Center, SizePx = 14.5f, Priority = PeoplesBackdrop.First + 7,
                Color = Color.Lerp(tint, Color.white, 0.72f), Ids = IdRange.Single(id), AnchorKey = "ability:" + source.id, Undimmed = true, OnTop = true, Hidden = true
            };
            things.Add(t);
            Anchors.Register(new Anchor
            {
                Key = "ability:" + source.id, Label = source.name, Blurb = string.IsNullOrEmpty(source.debated) ? source.blurb : source.blurb + " " + source.debated,
                Level = source.at > 3e5 ? GraphLevel.Life : GraphLevel.Humans, YearsAgo = source.at, EndYearsAgo = source.at, Y = data.y, Rho = data.z,
                Ids = IdRange.Single(id), Tier = 2
            });
            return t.Name;
        }

        /// <summary>A tear-shaped hand axe: both faces struck into flake scars, a sharp edge all round that catches the light.</summary>
        static void Axe(FacetMesh mesh, Color tint)
        {
            // half width and half thickness up its height: a heavy rounded butt, a point
            (float y, float wide, float thick)[] rows = { (0.07f, 0.19f, 0.09f), (0.24f, 0.30f, 0.14f), (0.45f, 0.29f, 0.14f), (0.66f, 0.21f, 0.11f), (0.85f, 0.11f, 0.065f) };
            const int around = 8;
            var points = new List<Vector3>();
            for (int i = 0; i < rows.Length; i++)
                for (int k = 0; k < around; k++)
                {
                    // the edge stays true, the faces are struck unevenly
                    float a = 2 * Mathf.PI * k / around, rough = k % (around / 2) == 0 ? 1 : 0.72f + 0.55f * FacetMesh.Chance(i * around + k, 5);
                    float lift = k % (around / 2) == 0 ? 0 : (FacetMesh.Chance(i * around + k, 11) - 0.5f) * 0.08f;
                    points.Add(new Vector3(Mathf.Cos(a) * rows[i].wide * (k % (around / 2) == 0 ? 1 : 0.9f + 0.15f * FacetMesh.Chance(k + i, 3)), rows[i].y + lift,
                        Mathf.Sin(a) * rows[i].thick * rough));
                }

            points.Add(new Vector3(0, -0.01f, 0));
            points.Add(new Vector3(0.015f, 1.02f, 0));
            var triangles = new List<int>();
            for (int k = 0; k < around; k++)
            {
                int k2 = (k + 1) % around, last = (rows.Length - 1) * around;
                for (int i = 0; i + 1 < rows.Length; i++)
                {
                    int a = i * around + k, b = i * around + k2, c = a + around, d = b + around;
                    triangles.AddRange((i + k) % 2 == 0 ? new[] { a, c, b, b, c, d } : new[] { a, d, b, a, c, d });
                }

                triangles.AddRange(new[] { rows.Length * around, k, k2, rows.Length * around + 1, last + k2, last + k });
            }

            Closed(mesh, points, triangles, tint, 1.15f, (a, b) => a % (around / 2) == 0 && b % (around / 2) == 0 && a % around == b % around ||
                                                                   (a >= rows.Length * around || b >= rows.Length * around) && Mathf.Min(a, b) % (around / 2) == 0 ? 0.9f : 0, 3);
        }

        /// <summary>Seven stones in a ring and, between them, a flame of four tongues with sparks that leave it.</summary>
        static void Hearth(FacetMesh stones, FacetMesh flames, Color tint)
        {
            for (int i = 0; i < 7; i++)
            {
                // a lump: two uneven rings of five between a foot and a crown
                float a = i * 2 * Mathf.PI / 7 + 0.3f, size = 0.11f + 0.04f * FacetMesh.Chance(i, 7);
                Vector3 at = new Vector3(Mathf.Cos(a) * 0.42f, 0, Mathf.Sin(a) * 0.30f);
                var points = new List<Vector3>();
                for (int ring = 0; ring < 2; ring++)
                    for (int k = 0; k < 5; k++)
                    {
                        float turn = 2 * Mathf.PI * (k + 0.5f * ring) / 5 + i, wide = size * (0.8f + 0.5f * FacetMesh.Chance(i * 11 + ring * 5 + k, 9)) * (ring == 0 ? 1 : 0.78f);
                        points.Add(at + new Vector3(Mathf.Cos(turn) * wide, size * (ring == 0 ? 0.30f : 0.95f), Mathf.Sin(turn) * wide));
                    }

                points.Add(at);
                points.Add(at + new Vector3(size * 0.2f, size * 1.25f, 0));
                var triangles = new List<int>();
                for (int k = 0; k < 5; k++)
                {
                    int k2 = (k + 1) % 5;
                    triangles.AddRange(new[] { k, 5 + k, k2, k2, 5 + k, 5 + k2, 10, k, k2, 11, 5 + k2, 5 + k });
                }

                Closed(stones, points, triangles, tint, 0.8f, (x, y) => 0, 31 + i);
            }

            Color hot = Color.Lerp(tint, Color.white, 0.16f);
            foreach ((float x, float tall, float wide, float lean, float z, float light) in new[]
                     {
                         (0.00f, 1.00f, 0.19f, 0.10f, 0.02f, 1.8f), (-0.16f, 0.62f, 0.12f, -0.15f, -0.06f, 1.35f), (0.17f, 0.70f, 0.12f, 0.14f, -0.02f, 1.5f),
                         (0.02f, 0.46f, 0.12f, -0.08f, -0.17f, 2.6f)
                     })
            {
                // a tongue of flame: it swells above its foot, then licks to one side and back to a thin tip
                Vector3 foot = new Vector3(x, 0.08f, z);
                var points = new List<Vector3> { foot };
                foreach ((float up, float out2, float thick) in new[] { (0.24f, 0.35f, 1f), (0.56f, -0.30f, 0.55f) })
                {
                    Vector3 middle = foot + new Vector3(lean * up + out2 * wide, tall * up, 0);
                    points.Add(middle + Vector3.right * wide * thick);
                    points.Add(middle + Vector3.forward * wide * thick * 0.7f);
                    points.Add(middle - Vector3.right * wide * thick);
                    points.Add(middle - Vector3.forward * wide * thick * 0.7f);
                }

                points.Add(foot + new Vector3(lean, tall, 0));
                var triangles = new List<int>();
                for (int k = 0; k < 4; k++)
                {
                    int k2 = (k + 1) % 4;
                    triangles.AddRange(new[] { 0, 1 + k, 1 + k2, 1 + k, 5 + k, 1 + k2, 1 + k2, 5 + k, 5 + k2, 9, 5 + k2, 5 + k });
                }

                Closed(flames, points, triangles, hot, light, (a, b) => 0, 17 + (int)(tall * 100));
            }

            for (int i = 0; i < 5; i++)
            {
                flames.Drift = new Vector4((FacetMesh.Chance(i, 21) - 0.5f) * 0.5f, 0.50f + 0.30f * FacetMesh.Chance(i, 22), 0, 0.28f + 0.2f * FacetMesh.Chance(i, 23));
                flames.Start = i / 5f;
                Vector3 at = new Vector3((FacetMesh.Chance(i, 24) - 0.5f) * 0.3f, 0.62f, -0.05f);
                flames.Shard(at + new Vector3(0.012f, 0.06f, 0), at + new Vector3(-0.022f, -0.02f, 0), at + new Vector3(0.022f, -0.02f, 0), FacetMesh.Face.Of(hot, FacetMesh.Chance(i, 25), 1.7f));
            }

            flames.Drift = default;
            flames.Start = 0;
        }

        /// <summary>A closed body whose triangles all turn one way, turned outward; <paramref name="ridge"/> lights the sides.</summary>
        static void Closed(FacetMesh mesh, List<Vector3> points, List<int> triangles, Color tint, float light, System.Func<int, int, float> ridge, int seed)
        {
            float volume = 0;
            for (int i = 0; i < triangles.Count; i += 3) volume += Vector3.Dot(points[triangles[i]], Vector3.Cross(points[triangles[i + 1]], points[triangles[i + 2]]));
            if (volume < 0)
                for (int i = 0; i < triangles.Count; i += 3) (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);

            mesh.Solid(points, triangles, k =>
            {
                FacetMesh.Face face = FacetMesh.Face.Of(tint, FacetMesh.Chance(k, seed), light);
                int a = triangles[3 * k], b = triangles[3 * k + 1], c = triangles[3 * k + 2];
                face.Ridge = new Vector3(ridge(b, c), ridge(c, a), ridge(a, b));
                face.Order = Mathf.Clamp01(points[a].y);
                return face;
            });
        }

        public void Upload(Transform parent, int queue)
        {
            material = FacetMesh.Material(queue);
            if (material == null) return;
            material.SetVector("_At", new Vector4(0, 0, 0, -1));
            material.SetVector("_Run", new Vector4(0.3f, 0.6f, 0, 0.7f));
            material.SetVector("_Edge", new Vector4(1.15f, 0.09f, 0.85f, 0.10f));   // struck faces differ
            block = new MaterialPropertyBlock();
            foreach (Thing t in things)
            {
                t.Root = new GameObject(t.Name.Text).transform;
                t.Root.SetParent(parent, false);
                t.Stone = Part(t, "stone", t.Stones);
                if (t.Flames != null) t.Flame = Part(t, "flame", t.Flames);
                t.Stones = t.Flames = null;
            }
        }

        Renderer Part(Thing t, string name, FacetMesh facets)
        {
            var go = new GameObject(name);
            go.transform.SetParent(t.Root, false);
            go.AddComponent<MeshFilter>().sharedMesh = facets.ToMesh(t.Name.Text + " " + name, new Bounds(new Vector3(0, 0.5f, 0), Vector3.one * 2.4f));
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            return r;
        }

        /// <summary>Once a frame; true when a name has to move.</summary>
        public bool Tick(CameraRig rig, float alpha, float undim)
        {
            if (material == null) return false;
            bool on = alpha > 0.003f;
            if (on != shown)
            {
                shown = on;
                foreach (Thing t in things)
                {
                    t.Stone.enabled = on;
                    if (t.Flame != null) t.Flame.enabled = on;
                }
            }

            if (!on) return false;
            GraphMaterials.SetAlpha(material, alpha);
            Undimming.Set(material, undim);
            Vector3 eye = rig.transform.position, up = Upright.For(rig);
            double now = FlowClock.Seconds;
            bool moved = false;
            foreach (Thing t in things)
            {
                Vector3 at = GraphWarp.ToWorld(t.Data), ray = at - eye;
                Quaternion facing = Quaternion.LookRotation(ray, up);
                t.Root.SetPositionAndRotation(at, facing);
                t.Root.localScale = Vector3.one * t.Size;
                if (t.Fire)
                {
                    float s = (float)(now % 100), lick = 0.06f * Mathf.Sin(s * 9.3f) + 0.04f * Mathf.Sin(s * 17.9f + 1);
                    t.Flame.transform.localScale = new Vector3(1 - 0.5f * lick, 1 + lick, 1);
                    block.SetFloat(AlphaId, alpha * (0.90f + 0.10f * Mathf.Sin(s * 13.1f) * Mathf.Sin(s * 5.3f)));
                    t.Flame.SetPropertyBlock(block);
                    // seen a little from above, so that the ring shows as a ring
                    t.Stone.transform.localRotation = Quaternion.Euler(-24, 0, 0);
                }
                else
                {
                    t.Stone.transform.localRotation = Quaternion.Euler(0, TurnDegrees * Mathf.Sin((float)((now / TurnSeconds + t.Phase) % 1) * 2 * Mathf.PI), 0);
                }

                Vector3 named = at + facing * new Vector3(0, t.Top * t.Size, 0);
                if ((t.Name.Data - named).sqrMagnitude < 1e-7f) continue;
                t.Name.Data = named;
                moved = true;
            }

            return moved;
        }
    }
}
