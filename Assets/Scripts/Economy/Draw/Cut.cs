using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Economy.Emphasis;

namespace Why.Economy.Draw
{
    /// <summary>
    /// Forms cut from facets (Why/MindCut): every facet has three corners of its own, one colour, and says which of its sides
    /// are an outline. Fill it, then <see cref="Into"/> a mesh; a builder that is filled again and again allocates nothing once
    /// it has grown. In the space of whoever draws it; "toward the viewer" is -z.
    /// </summary>
    public sealed class Cut
    {
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Color> colour = new List<Color>();
        readonly List<Vector4> corner = new List<Vector4>(), turns = new List<Vector4>(), flow = new List<Vector4>();
        readonly List<int> tri = new List<int>();
        int facets;

        /// <summary>The light of a facet's own face besides the lamp's, so that the small ones are not lost in the dark.</summary>
        public float Fill = .2f;

        /// <summary>The light on the sides that only divide, against 1 on an outline.</summary>
        public float Quiet = .1f;

        public void Clear()
        {
            at.Clear();
            colour.Clear();
            corner.Clear();
            turns.Clear();
            flow.Clear();
            tri.Clear();
            facets = 0;
        }

        public bool Empty => tri.Count == 0;

        /// <summary>
        /// One facet. <paramref name="sides"/>: 1 for each side, opposite to a, b, c, that is an outline.
        /// <paramref name="run"/>: where its corners lie along a road, in pulses of light; <paramref name="speed"/> pulses a
        /// second and <paramref name="light"/> how bright they are.
        /// </summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color tier, Vector3 sides, Vector3 run = default, float speed = 0, float light = 0)
        {
            float chance = Mathf.Repeat(facets++ * .6180339887f + .27f, 1);
            int first = at.Count;
            at.Add(a);
            at.Add(b);
            at.Add(c);
            for (int k = 0; k < 3; k++)
            {
                colour.Add(tier);
                corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, chance));
                turns.Add(new Vector4(sides.x, sides.y, sides.z, Fill));
                flow.Add(new Vector4(k == 0 ? run.x : k == 1 ? run.y : run.z, speed, light, Quiet));
                tri.Add(first + k);
            }
        }

        /// <summary>A flat plate a, b, c, d round its rim, lit along the rim.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tier, float rim = 1)
        {
            Tri(a, b, c, tier, new Vector3(rim, 0, rim));
            Tri(a, c, d, tier, new Vector3(rim, rim, 0));
        }

        /// <summary>
        /// A plate folded up in its middle toward the viewer by <paramref name="fold"/>, so that its four facets take four tones;
        /// a and b lie <paramref name="from"/> pulses along its road, c and d <paramref name="to"/>.
        /// </summary>
        public void Plate(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float fold, Color tier, float rim = .8f, float from = 0, float to = 0, float speed = 0, float light = 0)
        {
            Vector3 m = (a + b + c + d) * .25f + new Vector3(0, 0, -fold);
            float mid = .5f * (from + to);
            Vector3 side = new Vector3(0, 0, rim);
            Tri(a, b, m, tier, side, new Vector3(from, from, mid), speed, light);
            Tri(b, c, m, tier, side, new Vector3(from, to, mid), speed, light);
            Tri(c, d, m, tier, side, new Vector3(to, to, mid), speed, light);
            Tri(d, a, m, tier, side, new Vector3(to, from, mid), speed, light);
        }

        /// <summary>A bowl of radius 1 as one sees it from a little above: eight facets inside, eight outside, down to a point.</summary>
        public void Bowl(Color tier)
        {
            const int Round = 8;
            Vector3 Rim(int i)
            {
                float a = (i + .5f) * Mathf.PI * 2 / Round;
                return new Vector3(Mathf.Cos(a), .34f * Mathf.Sin(a), .7f * Mathf.Sin(a));
            }

            Vector3 floor = new Vector3(0, -.08f, .02f), foot = new Vector3(0, -.8f, 0);
            for (int i = 0; i < Round; i++)
            {
                Tri(Rim(i), Rim(i + 1), floor, tier, new Vector3(0, 0, 1));
                Tri(Rim(i), Rim(i + 1), foot, tier, new Vector3(0, 0, 1));
            }
        }

        /// <summary>A blade 1 long whose point is at the origin and looks along +x; its flat area is .16.</summary>
        public void Blade(Color tier)
        {
            Vector3 point = Vector3.zero, up = new Vector3(-1, .16f, 0), down = new Vector3(-1, -.16f, 0), spine = new Vector3(-.8f, 0, -.11f);
            Tri(point, up, spine, tier, new Vector3(0, 0, 1));
            Tri(point, spine, down, tier, new Vector3(0, 1, 0));
            Tri(up, down, spine, tier, new Vector3(0, 0, 1));
        }

        /// <summary>A splinter 1 long along x.</summary>
        public void Splinter(Color tier)
        {
            Vector3 head = new Vector3(.5f, 0, 0), tail = new Vector3(-.5f, 0, 0);
            Vector3[] round = { new Vector3(0, .17f, 0), new Vector3(0, -.04f, -.15f), new Vector3(0, -.15f, .02f), new Vector3(0, .02f, .14f) };
            for (int i = 0; i < 4; i++)
            {
                Tri(head, round[i], round[(i + 1) % 4], tier, new Vector3(0, 1, 1));
                Tri(tail, round[(i + 1) % 4], round[i], tier, new Vector3(0, 1, 1));
            }
        }

        /// <summary>A cut stone of radius 1 (eight facets).</summary>
        public void Stone(Vector3 middle, float r, Color tier)
        {
            Vector3 X = Vector3.right * r, Y = Vector3.up * r * 1.25f, Z = Vector3.forward * r;
            for (int i = 0; i < 8; i++)
            {
                Vector3 x = (i & 1) == 0 ? X : -X, y = (i & 2) == 0 ? Y : -Y, z = (i & 4) == 0 ? Z : -Z;
                Tri(middle + x, middle + y, middle + z, tier, Vector3.one);
            }
        }

        /// <summary>
        /// A slab lying flat: its front face from x0 to x1 and y up to y+high, its top and right side running back by
        /// (<paramref name="back"/>, <paramref name="rise"/>).
        /// </summary>
        public void Slab(float x0, float x1, float y, float high, float back, float rise, Color tier)
        {
            Vector3 a = new Vector3(x0, y, 0), b = new Vector3(x1, y, 0), c = new Vector3(x1, y + high, 0), d = new Vector3(x0, y + high, 0);
            Vector3 deep = new Vector3(back, rise, 2 * rise);
            float fill = Fill;
            Quad(a, b, c, d, tier);
            Fill = fill + .28f;
            Quad(d, c, c + deep, d + deep, tier);
            Fill = fill * .3f;
            Quad(b, b + deep, c + deep, c, tier);
            Fill = fill;
        }

        /// <summary>A flat ring of cut plates lying level round a middle, from one angle to another (radians), seen from above and before.</summary>
        public void Ring(Vector3 middle, float inner, float outer, int plates, float from, float to, float gap, float thick, Color tier)
        {
            Vector3 On(float a, float r, float y) => middle + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            for (int i = 0; i < plates; i++)
            {
                float a = Mathf.Lerp(from, to, (i + gap) / plates), b = Mathf.Lerp(from, to, (i + 1 - gap) / plates);
                Quad(On(a, inner, thick), On(a, outer, thick), On(b, outer, thick), On(b, inner, thick), tier);
                float fill = Fill;
                Fill = fill * .4f;
                Quad(On(a, outer, 0), On(b, outer, 0), On(b, outer, thick), On(a, outer, thick), tier, .5f);
                Fill = fill;
            }
        }

        /// <summary>A whole head as one more piece of this mesh, closed and solid, for many that stand still: all the heads cut
        /// into one mesh are drawn at once. <paramref name="underChin"/>: the point under the chin on the neck's axis;
        /// <paramref name="size"/>: units for a metre of head.</summary>
        public void Head(HeadShape shape, Vector3 underChin, Quaternion facing, float size, Color tier, float rim = .6f)
        {
            float fill = Fill;
            foreach (int[] f in shape.Facets)
            {
                Vector3 hard = Vector3.zero;
                for (int k = 0; k < 3; k++) hard[k] = shape.Hard.Contains(HeadShape.Between(f[(k + 1) % 3], f[(k + 2) % 3])) ? rim : 0;
                Tri(underChin + facing * (shape.Points[f[0]] * size), underChin + facing * (shape.Points[f[1]] * size),
                    underChin + facing * (shape.Points[f[2]] * size), tier, hard);
            }

            Fill = fill;
        }

        /// <summary>Fills a mesh with what was cut; the bounds are given once and large, so that it is never culled away.</summary>
        public Mesh Into(Mesh mesh, float reach)
        {
            mesh.Clear();
            mesh.indexFormat = at.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(at);
            mesh.SetColors(colour);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, turns);
            mesh.SetUVs(2, flow);
            mesh.SetTriangles(tri, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2 * reach));
            return mesh;
        }

        /// <summary>The highlight id of what is itself the picture of a view: a person chosen elsewhere never dims it (WhyHighlight).</summary>
        public const float Undimmed = -1000;

        static Material shared, under;

        /// <summary>The material of a solid ground: the same, drawn before everything that stands on it, so that it hides what lies behind it.</summary>
        public static Material Ground()
        {
            if (under == null && Material() != null) under = new Material(Material()) { name = "Ground", renderQueue = 2990 };
            return under;
        }

        /// <summary>The material of all cut forms: before the heads (3300), which write their depth over it where they stand in front.
        /// One for the whole run, as the shader's.</summary>
        public static Material Material()
        {
            if (shared != null) return shared;
            Shader shader = Shader.Find("Why/MindCut");
            if (shader == null)
            {
                Debug.LogError("[Why] Cut: no shader Why/MindCut");
                return null;
            }

            shared = new Material(shader) { name = "Cut", renderQueue = 3290 };
            return shared;
        }
    }

    /// <summary>
    /// One drawn thing of cut facets: a mesh and its renderer, with how much of it is there, its light and its highlight id.
    /// Told only what changes.
    /// </summary>
    public sealed class CutPiece
    {
        static readonly int CutId = Shader.PropertyToID("_Cut");

        public readonly Transform At;
        public readonly Mesh Mesh;
        readonly MeshRenderer drawn;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        Vector4 told = new Vector4(-1, 0, 0, 0);

        public CutPiece(Transform parent, string name, Mesh shared = null, Material of = null)
        {
            At = new GameObject(name).transform;
            At.SetParent(parent, false);
            Mesh = shared != null ? shared : new Mesh { name = name };
            At.gameObject.AddComponent<MeshFilter>().sharedMesh = Mesh;
            drawn = At.gameObject.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = of != null ? of : Cut.Material();
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            drawn.lightProbeUsage = LightProbeUsage.Off;
            drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Look(1, 1);
        }

        public void Look(float alpha, float bright, float id = 0)
        {
            Vector4 now = new Vector4(alpha, bright, id, 0);
            if (now == told) return;
            told = now;
            block.SetVector(CutId, now);
            drawn.SetPropertyBlock(block);
        }

        public bool Shown
        {
            set => drawn.enabled = value;
        }

        /// <summary>Shown as the emphasis table says: its value in the view is how bright the piece stands there; what is all but dark is not
        /// drawn at all, since a solid thing would still hide what is behind it.</summary>
        public void Follow(int key)
        {
            float light = EconomyEmphasis.Get(key);
            Shown = light > .07f && Mesh.vertexCount > 0;
            Look(1, light, Cut.Undimmed);
        }
    }
}
