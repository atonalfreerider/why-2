using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What somebody owns, as it lies in the river: a mill wheel that the water turns, by day and by night, and that catches by itself
    /// (PN_WHEEL in PnCup.shader). Its hub is knowledge, all else on it matter.
    /// </summary>
    public sealed class PersonWheel
    {
        /// <summary>Its radius and half its breadth, metres; its hub stands so high over the water.</summary>
        public const float Radius = 0.175f, Half = 0.075f, High = 0.095f;

        const int Blades = 12, Round = 44, Spokes = 6;

        /// <summary>Turns in a second: as fast as the water runs.</summary>
        const float Turns = 0.18f;

        readonly GameObject go;
        readonly Material material;
        Vector4 at, look;
        static readonly int AtId = Shader.PropertyToID("_At"), LookId = Shader.PropertyToID("_Look"), SizeId = Shader.PropertyToID("_Size");

        public PersonWheel(Transform stage, Mesh mesh)
        {
            go = new GameObject("Wheel");
            go.transform.SetParent(stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            material = new Material(Shader.Find("Why/PnCup")) { name = "Wheel" };
            material.EnableKeyword("PN_WHEEL");
            material.SetVector(SizeId, new Vector4(Radius, High, Turns, 0));
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.SetActive(false);
        }

        /// <summary>Stands with its hub at this place of the stage. here: how much of it is there, 0 to 1; held: how much of what runs past it holds.</summary>
        public void Stand(Vector3 hub, float here, float held)
        {
            bool on = here > 0.01f;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on) return;
            Vector4 a = new Vector4(hub.x, hub.y, hub.z, held), l = new Vector4(1.1f, 0, 0, here);
            if (a != at) material.SetVector(AtId, at = a);
            if (l != look) material.SetVector(LookId, look = l);
        }

        // ---------------------------------------------------------------- the net

        static readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(), more = new List<Vector3>();
        static readonly List<int> t = new List<int>();

        /// <summary>The wheel as one net: two rims, twelve boards, spokes, an axle, a hub. Where a corner is, the way it faces, and what it belongs to (0 rim, 1 board, 2 hub, 3 spoke) with a chance.</summary>
        public static Mesh Build()
        {
            v.Clear();
            n.Clear();
            more.Clear();
            t.Clear();
            const float rim = 0.158f, inside = Half - 0.008f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 On(int i) => new Vector3(side * inside, rim * Mathf.Cos(2 * Mathf.PI * i / Round), rim * Mathf.Sin(2 * Mathf.PI * i / Round));
                Tube(Round, i => On(i), i => On(i).normalized, 0.0095f, 6, 0, side);
                for (int k = 0; k < Spokes; k++)
                {
                    float a = 2 * Mathf.PI * (k + 0.5f) / Spokes;
                    Vector3 way = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)), from = new Vector3(side * inside * 0.55f, 0, 0) + way * 0.018f, to = new Vector3(side * inside, 0, 0) + way * rim;
                    Tube(1, i => i == 0 ? from : to, _ => Vector3.right, 0.0048f, 5, 3, k);
                }
            }

            Tube(1, i => new Vector3(i == 0 ? -Half - 0.03f : Half + 0.03f, 0, 0), _ => Vector3.up, 0.010f, 7, 3, 9);
            for (int k = 0; k < Blades; k++)
            {
                // a board stands a little into the stream
                float a = 2 * Mathf.PI * k / Blades;
                Vector3 way = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)), across = new Vector3(0, -way.z, way.y), lean = (across + 0.22f * way).normalized;
                Vector3 up = Vector3.Cross(Vector3.right, lean).normalized;
                if (Vector3.Dot(up, way) < 0) up = -up;
                Board(way * 0.139f, Vector3.right * Half, up * 0.040f, lean * 0.0042f, k);
            }

            Ball(0.034f);
            Mesh m = new Mesh { name = "PersonWheel" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, more);
            m.SetTriangles(t, 0, false);
            m.bounds = new Bounds(Vector3.zero, new Vector3(20, 20, 20));
            m.UploadMeshData(true);
            return m;
        }

        static void Corner(Vector3 p, Vector3 way, int part, float chance)
        {
            v.Add(p);
            n.Add(way);
            more.Add(new Vector3(part, chance, 0));
        }

        /// <summary>A round bar along so many pieces; as many as a full circle closes on itself.</summary>
        static void Tube(int pieces, System.Func<int, Vector3> at, System.Func<int, Vector3> up, float thick, int sides, int part, int chance)
        {
            int first = v.Count;
            for (int i = 0; i <= pieces; i++)
            {
                Vector3 along = (at(Mathf.Min(i + 1, Mathf.Max(pieces, 1))) - at(Mathf.Max(0, i - 1))).normalized;
                if (pieces > 2) along = (at(i + 1) - at(i - 1)).normalized;
                Vector3 y = up(i), x = Vector3.Cross(along, y).normalized;
                y = Vector3.Cross(x, along);
                for (int k = 0; k <= sides; k++)
                {
                    float a = 2 * Mathf.PI * k / sides;
                    Vector3 way = x * Mathf.Cos(a) + y * Mathf.Sin(a);
                    Corner(at(i) + way * thick, way, part, PersonLaw.Chance(chance * 7 + i / 4, 91));
                }
            }

            for (int i = 0; i < pieces; i++)
            {
                for (int k = 0; k < sides; k++)
                {
                    int a = first + i * (sides + 1) + k, b = a + sides + 1;
                    Four(a, a + 1, b, b + 1);
                }
            }
        }

        static void Four(int a, int b, int c, int d)
        {
            t.Add(a);
            t.Add(b);
            t.Add(c);
            t.Add(c);
            t.Add(b);
            t.Add(d);
        }

        static void Board(Vector3 middle, Vector3 x, Vector3 y, Vector3 z, int chance)
        {
            void Side(Vector3 a, Vector3 b, Vector3 way)
            {
                int at = v.Count;
                Vector3 w = way.normalized;
                for (int k = 0; k < 4; k++) Corner(middle + way + (k % 2 == 0 ? -a : a) + (k < 2 ? -b : b), w, 1, PersonLaw.Chance(chance, 92));
                Four(at, at + 1, at + 2, at + 3);
            }

            Side(x, y, z);
            Side(x, y, -z);
            Side(x, z, y);
            Side(x, z, -y);
            Side(y, z, x);
            Side(y, z, -x);
        }

        static void Ball(float radius)
        {
            const int across = 14, up = 8;
            int first = v.Count;
            for (int i = 0; i <= up; i++)
            {
                for (int k = 0; k <= across; k++)
                {
                    float a = Mathf.PI * i / up, b = 2 * Mathf.PI * k / across;
                    Vector3 way = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                    Corner(way * radius, way, 2, 0.5f);
                }
            }

            for (int i = 0; i < up; i++)
            {
                for (int k = 0; k < across; k++)
                {
                    int a = first + i * (across + 1) + k;
                    Four(a, a + 1, a + across + 1, a + across + 2);
                }
            }
        }
    }
}
