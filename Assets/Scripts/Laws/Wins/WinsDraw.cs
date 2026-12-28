using System;
using TMPro;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>What the pictures of "What holds" are cut from: solid pieces seen a little from the left and from above, hairlines, words.</summary>
    public sealed partial class WinsLayer
    {
        /// <summary>The light of a plate by how well it is tested, from the well tested to the fallen; and how white the letters of its name are.</summary>
        static readonly float[] Light = { 6.5f, 0.92f, 0.36f, 0.34f };

        static readonly Color[] Inks = { Grey(1), Grey(0.80f), Grey(0.66f), Grey(0.60f) };

        static Color Grey(float light) => new Color(light, light, Mathf.Min(1, 1.03f * light));

        static ClockMesh.Style White(float bright, int id = -1)
        {
            ClockMesh.Style s = ClockMesh.Style.Of(ClockMesh.White, bright);
            s.Id = id;
            return s;
        }

        /// <summary>The vignette as <see cref="GraphRoot"/> sets it: how strong, how soft.</summary>
        const float RimStrong = 0.32f, RimSoft = 0.45f;

        /// <summary>How much of its light the darker rim of the frame leaves at a place on the screen, 0 to 1.</summary>
        static float Rim(Vector2 at)
        {
            if (GraphRoot.Instance.Rig.XrOrigin != null) return 1;
            Vector2 canvas = UiFactory.CanvasSize, off = 3 * RimStrong * new Vector2(at.x / canvas.x - 0.5f, at.y / canvas.y - 0.5f);
            return Mathf.Pow(Mathf.Clamp01(1 - off.sqrMagnitude), 5 * RimSoft);
        }

        static ClockMesh.Style Steel(float bright)
        {
            ClockMesh.Style s = ClockMesh.Style.Of(ClockMesh.Steel, bright);
            s.Move = ClockMesh.Move.Glint;
            return s;
        }

        readonly Vector2[] face = new Vector2[4];

        /// <summary>
        /// A solid piece: its front, four corners from the upper left on with the clock, and behind it its depth, by which its back lies
        /// aside and up in the picture and so far from the eye. One sees the front and whichever sides turn toward the left and up.
        /// </summary>
        void Solid(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 deep, float far, float near, ClockMesh.Style s, float front = 1)
        {
            (face[0], face[1], face[2], face[3]) = (a, b, c, d);
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = face[i], q = face[(i + 1) & 3], way = q - p;
                if (way.y * deep.x - way.x * deep.y <= 0.01f) continue;
                mesh.Quad(p, near, q, near, q + deep, near - far, p + deep, near - far, true, true, true, true, s);
            }

            s.Bright *= front;
            mesh.Quad(a, near, b, near, c, near, d, near, true, true, true, true, s);
        }

        /// <summary>
        /// A thin plate that stands on its foot, upright or leaning (degrees, to the right): the side that takes the light, with its far upper
        /// corner cut away, the narrow top and the narrow front, which is in the shade.
        /// </summary>
        void Stand(Vector2 foot, float high, float thick, float lean, Vector2 deep, float far, float near, ClockMesh.Style s)
        {
            float r = lean * Mathf.Deg2Rad;
            Vector2 up = new Vector2(Mathf.Sin(r), -Mathf.Cos(r)), side = 0.5f * thick * new Vector2(Mathf.Cos(r), Mathf.Sin(r));
            Vector2 a = foot - side + up * high, b = foot + side + up * (high - 0.9f * thick), c = foot + side, d = foot - side;
            Vector2 cut = d + deep + up * (high - 1.1f * Mathf.Abs(deep.x)), back = a + 0.62f * deep;
            mesh.Quad(a, near, d, near, d + deep, near - far, cut, near - far, true, true, true, true, s);
            mesh.Tri(a, near, cut, near - far, back, near - far, Vector3.one, s);
            mesh.Quad(a, near, back, near - far, back + b - a, near - far, b, near, true, true, true, true, s);
            s.Bright *= 0.62f;
            mesh.Quad(a, near, b, near, c, near, d, near, true, true, true, true, s);
        }

        /// <summary>
        /// A piece of a broken plate, from its left end so long, turned by an angle (degrees, up at its right end): one sees its broad side from
        /// above and how thick it is. Where it is torn, at the left or at the right, the tear runs slantwise over the broad side.
        /// </summary>
        void Lie(Vector2 at, float length, float thick, float turned, float left, float right, Vector2 deep, float far, float near, ClockMesh.Style s)
        {
            float r = turned * Mathf.Deg2Rad;
            Vector2 along = new Vector2(Mathf.Cos(r), -Mathf.Sin(r)), up = new Vector2(-Mathf.Sin(r), -Mathf.Cos(r)) * thick, end = at + along * length;
            Vector2 a = at + up, b = end + up, behind = a + deep + along * left, beyond = b + deep + along * right;
            // the broad side in two facets, for it broke unevenly
            mesh.Tri(a, near, behind, near - far, beyond, near - far - 3, new Vector3(1, 0.15f, 1), s);
            mesh.Tri(a, near, beyond, near - far - 3, b, near, new Vector3(1, 1, 0.15f), s);
            s.Bright *= 0.62f;
            mesh.Quad(a, near, b, near, end, near, at, near, true, true, true, true, s);
        }

        /// <summary>A hairline.</summary>
        void Hair(Vector2 a, Vector2 b, float bright, int id = -1, float at = 0.9f, float near = -4)
        {
            Vector2 way = b - a;
            if (way.sqrMagnitude < 1) return;
            Vector2 up = new Vector2(way.y, -way.x).normalized * (0.55f * (ScreenLayout.IsPortrait ? 0.55f : 1));
            ClockMesh.Style s = White(bright, id);
            s.Near = near;
            s.Move = ClockMesh.Move.Appear;
            s.At = at;
            mesh.Quad(a + up, 0, b + up, 0, b - up, 0, a - up, 0, true, false, true, false, s);
        }

        static readonly Vector2 FromLeft = new Vector2(0, 0.5f), FromRight = new Vector2(1, 0.5f), Centred = new Vector2(0.5f, 0.5f), Standing = new Vector2(0.5f, 0), Hanging = new Vector2(0, 1);

        /// <summary>A word of the picture (<see cref="MonthsLayer.Say"/>).</summary>
        void Word(string text, float size, Color tone, Vector2 at, Vector2 pivot, int id = -1, int when = 0, Action act = null, float wrap = 0) =>
            says.Add(Saying(text, size, tone, at, pivot, id, when, act, wrap));

        static MonthsLayer.Say Saying(string text, float size, Color tone, Vector2 at, Vector2 pivot, int id = -1, int when = 0, Action act = null, float wrap = 0) => new MonthsLayer.Say
        {
            Text = text, Size = size, Tone = tone, At = at, Pivot = pivot, Id = id, When = when, Act = act, Wrap = wrap,
            Align = pivot.x > 0.9f ? TextAlignmentOptions.TopRight : pivot.x > 0.1f ? TextAlignmentOptions.Top : TextAlignmentOptions.TopLeft
        };

        /// <summary>How wide so many letters are, about.</summary>
        static float Wide(string text, float size) => 0.45f * size * text.Length;

        static string Quietly(string text) => "<color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">" + text + "</color>";

        /// <summary>A chance that belongs to one thing, 0 to 1, always the same.</summary>
        static float Own(int index, float by) => Mathf.Repeat(index * by + 0.37f, 1);
    }
}
