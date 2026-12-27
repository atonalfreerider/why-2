using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Economy.Land;
using Why.Economy.Model;

namespace Why.Economy.Layers
{
    /// <summary>
    /// The atomistic mind, drawn in 3D so it reads from any side (a headset can walk around it): five desire drives on
    /// the rose side and five fear drives on the ice side of a ring, each a small sphere of rings sized by its share of the
    /// motive (drive weight x the pole's share: desire 1 - fear share, fear the fear share). Every drive feeds a thread
    /// into the deliberation gate at the center, whose aperture is reason; out of the gate the choice splits into spend
    /// (colored by the motive), save (gold) and borrow (rose), and the choice feeds the memory below (the balance
    /// sheet: gold ring net worth, rose ring debt), which closes the loop back into the drives (a thin buffer raises the
    /// fears of ruin and exposure next year). The drives and their weights are the lives model's; the drawing is a
    /// conceptual decision program, not neuroanatomy. Every mark is drawn at intensity 1: the bloom starts above it and is
    /// kept for what the pointer holds, and a brighter drive would bloom its rose or ice to white; shares are sizes and widths.
    /// </summary>
    public static class MindDiagram
    {
        public static readonly Color Gold = new Color(1, .70f, .20f), Steel = new Color(.40f, .50f, .60f), White = new Color(1, .96f, .9f);
        /// <summary>Drive ids in the lives model's order.</summary>
        public static string[] DesireIds => LivesInputs.DesireIds;
        public static string[] FearIds => LivesInputs.FearIds;

        /// <summary>The rose spectrum of desire and the ice spectrum of fear (deep to pale across the five drives).</summary>
        public static Color DesireColor(int k) => Color.Lerp(new Color(1, .20f, .46f), new Color(1, .58f, .80f), k / 4f);
        public static Color FearColor(int k) => Color.Lerp(new Color(.30f, .62f, 1), new Color(.62f, .92f, 1), k / 4f);

        /// <summary>A drive's display name (psyche.json), else its id capitalized.</summary>
        public static string Name(bool fear, int k)
        {
            string id = (fear ? FearIds : DesireIds)[k];
            var list = fear ? LandService.Model?.Data?.Psyche?.Fears : LandService.Model?.Data?.Psyche?.Desires;
            if (list != null) foreach (var d in list) if (d != null && d.Id == id && !string.IsNullOrEmpty(d.Name)) return d.Name;
            return char.ToUpperInvariant(id[0]) + id.Substring(1);
        }

        /// <summary>A drive node relative to the mind's center (scale 1): desires around -x, fears around +x.</summary>
        public static Vector3 Node(bool fear, int k, float scale)
        {
            float a = (fear ? 0 : Mathf.PI) + (k - 2) * .44f * (fear ? 1 : -1);
            return new Vector3(Mathf.Cos(a) * 3.3f, .9f + .25f * Mathf.Cos((k - 2) * 1.1f), Mathf.Sin(a) * 3.3f) * scale;
        }

        /// <summary>A drive's share of the whole motive (weight x its pole).</summary>
        public static float Share(MindState m, bool fear, int k) => fear ? m.Fear[k] * m.FearShare : m.Desire[k] * (1 - m.FearShare);

        public static Vector3 Gate(float s) => new Vector3(0, 1.0f, 0) * s;
        public static Vector3 Memory(float s) => new Vector3(0, -2.3f, 0) * s;

        /// <summary>Three orthogonal rings: a sphere that reads from every side.</summary>
        public static void Sphere(LineMeshBuilder b, Vector3 c, float r, Color color, float width, float intensity)
        {
            Ring(b, c, r, color, width, intensity, false); Ring(b, c, r, color, width * .8f, intensity * .8f, true);
            var pts = new Vector3[33]; for (int i = 0; i <= 32; i++) { float a = i * Mathf.PI / 16; pts[i] = c + new Vector3(0, Mathf.Sin(a) * r, Mathf.Cos(a) * r); }
            b.AddPolyline(pts, WithAlpha(color, color.a * .8f), width * .8f, 0, 0, intensity * .8f);
        }

        static readonly Color Within = new Color(.30f, .55f, 1f);

        /// <summary>
        /// A person in lines: the head from the side (no bodies: Docs/handoff/orders/S21-heads.md), its neck's cut at
        /// <paramref name="foot"/>, <paramref name="high"/> units to the crown, facing <paramref name="ahead"/> (+x if none), with the
        /// mind in it, blue in everyone.
        /// </summary>
        public static void Head(LineMeshBuilder b, Vector3 foot, float high, Color color, float width, float id, float intensity, Vector3 faces = default)
        {
            if (faces == default) faces = Vector3.right;
            HeadShape head = HeadShapes.Get("man");
            const int rows = 24;
            var outline = new Vector3[2 * rows + 3];
            for (int i = 0; i <= rows; i++)
            {
                head.Reaches(i / (float)rows, out float back, out float ahead);
                outline[i] = foot + (faces * ahead + Vector3.up * (i / (float)rows)) * high;
                outline[2 * rows + 1 - i] = foot + (faces * back + Vector3.up * (i / (float)rows)) * high;
            }

            outline[outline.Length - 1] = outline[0];
            b.AddPolyline(outline, color, width, 0, id, intensity);
            head.MindSide(out Vector2 at, out Vector2 half);
            var mind = new Vector3[29];
            for (int i = 0; i < mind.Length; i++)
            {
                float a = i * Mathf.PI / 14;
                mind[i] = foot + (faces * (at.x + half.x * Mathf.Cos(a)) + Vector3.up * (at.y + half.y * Mathf.Sin(a))) * high;
            }

            b.AddPolyline(mind, Within, width, 0, id, intensity);
        }

        public static void Ring(LineMeshBuilder b, Vector3 c, float r, Color color, float width, float intensity, bool vertical)
        {
            var pts = new Vector3[41];
            for (int i = 0; i <= 40; i++) { float a = i * Mathf.PI / 20; pts[i] = c + (vertical ? new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0) : new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); }
            b.AddPolyline(pts, color, width, 0, 0, intensity);
        }

        /// <summary>A flowing thread from a to z, bowed upward by <paramref name="lift"/> (negative bows down), with a world width so it keeps a body up close.</summary>
        public static void Thread(LineMeshBuilder b, Vector3 a, Vector3 z, Color color, float width, float intensity, float lift)
        {
            var pts = new LinePoint[17];
            for (int i = 0; i < pts.Length; i++) { float t = i / 16f; pts[i] = new LinePoint(Vector3.Lerp(a, z, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * lift, color, width, .012f * width, intensity); }
            b.AddFlowPath(pts, 0, 1.5f);
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }
}
