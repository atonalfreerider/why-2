using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Personal
{
    /// <summary>A picture with cards of its own: Escape closes the open one first, and the arrow keys go from one thing to the next.</summary>
    public interface ILifeCard
    {
        /// <summary>Closes it; false where none was open.</summary>
        bool CloseCard();

        /// <summary>Opens the card of what is chosen, for a picture list.</summary>
        void OpenCard();

        /// <summary>
        /// An arrow key: to the next thing of the picture (a way, a narrow place, a chapter). 1 is up: the way above, the place to the left,
        /// the later chapter; -1 is down.
        /// </summary>
        void Step(int up);
    }

    /// <summary>A picture that can say what is wrong with it, for the smoke test.</summary>
    public interface ILifeChecked
    {
        IEnumerable<string> Problems();
    }

    /// <summary>A picture whose own axis the line of time lies under: it says where on the screen (pixels) a date stands.</summary>
    public interface ILifeLine
    {
        float DateX(Camera cam, int date);
    }

    /// <summary>
    /// The cut plates of "Your life" as one mesh (LfWayPlate.shader): each a slab with its corners cut off, a ridge along its top so that its
    /// facets catch the light differently, and sides. A plate has always as many corners in the mesh, so that one can be laid anew where it
    /// lies without building anything. Main thread.
    /// </summary>
    public sealed class PlateMesh
    {
        /// <summary>Corners of one plate in the mesh: ten faces on top, two for each of its eight sides.</summary>
        public const int Per = 10 * 3 + 8 * 6;

        public readonly Mesh Mesh;
        readonly Vector3[] at;
        readonly Color[] tint;
        readonly Vector4[] about;
        readonly Vector3[] top = new Vector3[8], under = new Vector3[8];

        // the corners of the outline: how far along, how far across
        static readonly float[] across = { -0.45f, -1, -1, -0.45f, 0.45f, 1, 1, 0.45f };

        // the faces of the top: a corner of the outline 0 to 7, or one of the two points of the ridge, 8 and 9
        static readonly int[] faces = { 8, 7, 0, 8, 0, 1, 8, 1, 9, 9, 1, 2, 9, 2, 3, 9, 3, 4, 9, 4, 5, 9, 5, 8, 8, 5, 6, 8, 6, 7 };

        public PlateMesh(int plates, string name)
        {
            int n = plates * Per;
            at = new Vector3[n];
            tint = new Color[n];
            about = new Vector4[n];
            var corner = new Vector3[n];
            var turns = new Vector3[n];
            var order = new int[n];
            for (int i = 0; i < n; i++)
            {
                order[i] = i;
                corner[i] = i % 3 == 0 ? Vector3.right : i % 3 == 1 ? Vector3.up : Vector3.forward;
            }

            for (int p = 0; p < plates; p++)
            {
                int v = p * Per;
                for (int f = 0; f < 10; f++, v += 3)
                {
                    int b = faces[3 * f + 1], c = faces[3 * f + 2];
                    // only the side of the outline is one where the form turns; the others only divide the face
                    bool outline = b < 8 && c < 8;
                    turns[v] = turns[v + 1] = turns[v + 2] = new Vector3(outline ? 1 : 0, 0, 0);
                }

                for (int e = 0; e < 8; e++, v += 6)
                {
                    turns[v] = turns[v + 1] = turns[v + 2] = new Vector3(0.25f, 0, 0.85f);
                    turns[v + 3] = turns[v + 4] = turns[v + 5] = new Vector3(0.4f, 0.25f, 0);
                }
            }

            Mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            Mesh.MarkDynamic();
            Mesh.SetVertices(at);
            Mesh.SetColors(tint);
            Mesh.SetUVs(0, corner);
            Mesh.SetUVs(1, turns);
            Mesh.SetUVs(2, about);
            Mesh.SetIndices(order, MeshTopology.Triangles, 0, false);
            Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 600);
        }

        /// <summary>
        /// Lays one plate from a to b: half as broad as ha there and hb there, across the way its broad side lies, up out of its face.
        /// </summary>
        /// <param name="note">How far into the years it lies, its own chance, how far it drifts, how much light runs over it.</param>
        public void Lay(int plate, Vector3 a, Vector3 b, float ha, float hb, Vector3 sideways, Vector3 up, float thick, float ridge, Color color, Vector4 note)
        {
            float length = Mathf.Max(0.01f, (b - a).magnitude), cut = Mathf.Min(0.2f, 0.55f * Mathf.Max(ha, hb) / length);
            for (int i = 0; i < 8; i++)
            {
                float u = i == 0 || i == 7 ? 0 : i == 3 || i == 4 ? 1 : i == 1 || i == 6 ? cut : 1 - cut;
                top[i] = Vector3.LerpUnclamped(a, b, u) + sideways * (across[i] * Mathf.LerpUnclamped(ha, hb, u));
                under[i] = top[i] - up * thick;
            }

            Vector3 r1 = Vector3.Lerp(a, b, 0.34f) + up * ridge, r2 = Vector3.Lerp(a, b, 0.66f) + up * ridge;
            int v = plate * Per;
            for (int f = 0; f < 30; f++, v++)
            {
                int k = faces[f];
                at[v] = k == 8 ? r1 : k == 9 ? r2 : top[k];
            }

            for (int e = 0; e < 8; e++)
            {
                int f = (e + 1) % 8;
                at[v++] = top[e];
                at[v++] = top[f];
                at[v++] = under[f];
                at[v++] = top[e];
                at[v++] = under[f];
                at[v++] = under[e];
            }

            for (int i = plate * Per, end = i + Per; i < end; i++)
            {
                tint[i] = color;
                about[i] = note;
            }
        }

        /// <summary>The plate is not there.</summary>
        public void Hide(int plate)
        {
            for (int i = plate * Per, end = i + Per; i < end; i++) at[i] = Vector3.zero;
        }

        /// <summary>After plates were laid: the mesh learns of it.</summary>
        public void Apply()
        {
            Mesh.SetVertices(at);
            Mesh.SetColors(tint);
            Mesh.SetUVs(2, about);
        }
    }

    /// <summary>Small things the pictures of "Your life" share.</summary>
    public static class LifeBits
    {
        /// <summary>Grey that can still be read on black, a little blue as the frames are.</summary>
        public static readonly Color Steel = new Color(0.60f, 0.66f, 0.76f);

        /// <summary>
        /// What every small word of these pictures is set larger by on a screen under about 900 pixels high, where a letter of 14 would
        /// else be under 10 pixels tall: nothing at 1080 and above, and on an upright screen.
        /// </summary>
        public static float Extra => Mathf.Max(0, Mathf.Ceil(12 / Mathf.Max(0.01f, UiFactory.CanvasScale)) - 14);

        /// <summary>The camera stands where this pose puts it, or is on its way there.</summary>
        public static bool Bound(CameraRig rig, CameraPose there)
        {
            CameraPose p = rig.Goal;
            return Mathf.Abs(Mathf.DeltaAngle(p.Yaw, there.Yaw)) < 0.5f && Mathf.Abs(p.Pitch - there.Pitch) < 0.5f &&
                   Mathf.Abs(p.Distance - there.Distance) < 0.5f && (p.Target - there.Target).sqrMagnitude < 0.25f;
        }

        public static MeshRenderer Stand(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        /// <summary>Bare words over the scene, with their dark edge; anchored at the foot of the screen's left side.</summary>
        public static TextMeshProUGUI Words(Transform parent, string name, float size, Color color, TextAlignmentOptions align)
        {
            TextMeshProUGUI t = FrontierUi.Bare(HudKit.Line(parent, name, "", size, color, FontStyles.Normal, align));
            RectTransform r = t.rectTransform;
            r.anchorMin = r.anchorMax = Vector2.zero;
            return t;
        }

        /// <summary>Puts a text's point (its pivot) at a place of the canvas, counted from the foot at the left.</summary>
        public static void Put(TextMeshProUGUI t, Vector2 pivot, Vector2 place, Vector2 size)
        {
            RectTransform r = t.rectTransform;
            r.pivot = pivot;
            r.anchoredPosition = new Vector2(Mathf.Round(place.x), Mathf.Round(place.y));
            r.sizeDelta = size;
        }

        /// <summary>Where a place of the world lies on a canvas, in its units from the foot at the left.</summary>
        public static Vector2 OnCanvas(Camera cam, Canvas canvas, Vector3 world)
        {
            Vector3 s = cam.WorldToScreenPoint(world);
            return new Vector2(s.x, s.y) / Mathf.Max(1e-4f, canvas.scaleFactor);
        }

        /// <summary>A thin straight line of the interface between two places of its canvas.</summary>
        public static void Line(RectTransform line, Vector2 from, Vector2 to, float thick)
        {
            line.anchorMin = line.anchorMax = Vector2.zero;
            line.pivot = new Vector2(0, 0.5f);
            line.anchoredPosition = from;
            Vector2 way = to - from;
            line.sizeDelta = new Vector2(way.magnitude, thick);
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        }

        public static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3 - 2 * t);
        }

        /// <summary>A chance of its own for a number, 0 to 1, the same at every start.</summary>
        public static float Chance(int i, int salt)
        {
            float v = Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.547f;
            return v - Mathf.Floor(v);
        }
    }
}
