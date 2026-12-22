using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>A name that has found its place: beside what it names, on its left (-1), its right (1) or on it (0).</summary>
    public struct MoneySign
    {
        public bool Shows;

        /// <summary>u, v (2025 size) and steps.</summary>
        public Vector3 At;

        public int Side;

        /// <summary>How far beside it the text begins, and how far above it stands, in pixels.</summary>
        public float Off, Up;

        /// <summary>It stands where the land's rivers begin to climb.</summary>
        public bool Stem;

        /// <summary>How much shines behind it, 0 to 1.</summary>
        public float Behind;

        /// <summary>Whether both stand at one place, on the same side of it.</summary>
        public bool Same(in MoneySign other) =>
            Shows == other.Shows && Side == other.Side && Off == other.Off && Up == other.Up && Stem == other.Stem && (At - other.At).sqrMagnitude < 1e-9f;
    }

    /// <summary>Tells when the camera has come to rest where names have not been looked for yet, or has gone far since they were.</summary>
    public sealed class MoneyRest
    {
        /// <summary>It rests once it has moved, for so many seconds, less than this part of its distance a second.</summary>
        const float Seconds = 0.25f, Slow = 0.03f;

        /// <summary>Another view: at rest, and on the move; and how long a first look waits for rest.</summary>
        const float Other = 0.03f, Gone = 0.6f, Patience = 0.6f;

        Vector3 at, from, seenAt, seenFrom;
        float still, unseen;
        bool seen;

        /// <summary>One frame: what the camera looks at, and where it is.</summary>
        public void Tick(Vector3 lookedAt, Vector3 camera)
        {
            float moved = Apart(lookedAt, camera, at, from);
            still = moved > Slow * GraphTime.Delta ? 0 : still + GraphTime.Delta;
            unseen += GraphTime.Delta;
            at = lookedAt;
            from = camera;
        }

        /// <summary>Whether it is time to look.</summary>
        public bool Asks => seen ? Apart(at, from, seenAt, seenFrom) > (still >= Seconds ? Other : Gone) : still >= Seconds || unseen > Patience;

        /// <summary>Names are being looked for from here. Returns how much the view is still the last one looked at: 1 the same, 0 another.</summary>
        public float Look()
        {
            float alike = 1 - Mathf.Clamp01(Apart(at, from, seenAt, seenFrom) / Gone);
            seen = true;
            seenAt = at;
            seenFrom = from;
            return alike;
        }

        /// <summary>What was found no longer holds.</summary>
        public void Forget()
        {
            if (seen) unseen = 0;
            seen = false;
        }

        static float Apart(Vector3 at, Vector3 from, Vector3 at2, Vector3 from2) => ((at - at2).magnitude + (from - from2).magnitude) / Mathf.Max(1e-6f, (from - at).magnitude);
    }

    /// <summary>
    /// Room for names in one view of the lands: how full each part of the screen is. What shines is marked first; then each name
    /// takes the emptiest of the places it is offered and fills it for the next.
    /// </summary>
    public sealed class MoneyRoom
    {
        /// <summary>How bright the ground is for a name on it, by its height in steps: the gold of the heights most.</summary>
        public static float Ground(float steps) => Mathf.Lerp(0.2f, 0.8f, Mathf.InverseLerp(2.5f, 3, steps));

        const float Wide = 1920, High = 1080, Tangent = 0.41421f;   // half the camera's 45 degrees
        const int Cell = 10, Columns = 192, Rows = 108;

        /// <summary>A name's lines in pixels: how high its first is, how high both are, and how wide a letter of each.</summary>
        const float Line = 22, Both = 38, Letter = 8.6f, Small = 6.7f;

        readonly float[] full = new float[Columns * Rows];
        Vector3 from, right, up, ahead;

        /// <summary>Looks from one place at another, both in world units, and sees nothing yet but the panels at the screen's edges.</summary>
        public void Look(Vector3 eye, Vector3 at)
        {
            from = eye;
            ahead = (at - eye).normalized;
            right = Vector3.Cross(Vector3.up, ahead).normalized;
            up = Vector3.Cross(ahead, right);
            Array.Clear(full, 0, full.Length);
            Fill(new Rect(0, 0, 640, 130), 1);
            Fill(new Rect(0, 940, Wide, 140), 1);
            Fill(new Rect(1540, 0, 380, High), 0.4f);
            Fill(new Rect(0, 0, 170, High), 0.4f);
        }

        /// <summary>Where a place is on the screen, from its top left, and how far it is from the eye. False behind the eye.</summary>
        public bool See(Vector3 place, out Vector2 px, out float away)
        {
            Vector3 d = place - from;
            away = Vector3.Dot(d, ahead);
            float scale = 0.5f * High / (Tangent * Mathf.Max(1e-5f, away));
            px = new Vector2(0.5f * Wide + Vector3.Dot(d, right) * scale, 0.5f * High - Vector3.Dot(d, up) * scale);
            return away > 1e-4f;
        }

        /// <summary>How many pixels so many world units take so far away.</summary>
        public static float Pixels(float world, float away) => world * 0.5f * High / (Tangent * away);

        /// <summary>From the eye through a place of the screen, one unit deep.</summary>
        public Vector3 Through(Vector2 px) => ahead + (px.x - 0.5f * Wide) * (2 * Tangent / High) * right + (0.5f * High - px.y) * (2 * Tangent / High) * up;

        /// <summary>Something that shines, so many world units to each side of a place.</summary>
        public void Mark(Vector3 place, float half, float light)
        {
            if (!See(place, out Vector2 px, out float away)) return;
            float r = Mathf.Min(90, Pixels(half, away));
            Fill(new Rect(px.x - r, px.y - r, 2 * r, 2 * r), light);
        }

        void Fill(Rect r, float light)
        {
            int x0 = Mathf.Max(0, (int)(r.xMin / Cell)), x1 = Mathf.Min(Columns - 1, (int)(r.xMax / Cell)), y0 = Mathf.Max(0, (int)(r.yMin / Cell)), y1 = Mathf.Min(Rows - 1, (int)(r.yMax / Cell));
            if (r.xMax < 0 || r.yMax < 0) return;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) full[y * Columns + x] = Mathf.Max(full[y * Columns + x], light);
        }

        /// <summary>The room a name takes at a place.</summary>
        /// <param name="letters">How long the name is, and the number under it (0: none).</param>
        public static Rect Beside(Vector2 px, int side, float off, float up, int letters, int numbers)
        {
            float w = Mathf.Max(letters * Letter, numbers * Small), h = numbers > 0 ? Both : Line;
            return new Rect(side > 0 ? px.x + off : side < 0 ? px.x - off - w : px.x - 0.5f * w, px.y - up - 0.5f * h, w, h);
        }

        /// <summary>How full a part of the screen is, from 0 to 1; beyond its edges all is full.</summary>
        public float Full(Rect r)
        {
            int x0 = Mathf.FloorToInt(r.xMin / Cell), x1 = Mathf.FloorToInt(r.xMax / Cell), y0 = Mathf.FloorToInt(r.yMin / Cell), y1 = Mathf.FloorToInt(r.yMax / Cell);
            float sum = 0;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) sum += x < 0 || y < 0 || x >= Columns || y >= Rows ? 1 : full[y * Columns + x];
            return sum / ((x1 - x0 + 1) * (y1 - y0 + 1));
        }

        /// <summary>How badly a name is read where so much shines behind it: a line through one letter spoils it nearly as much as one through all.</summary>
        public static float Spoilt(float full) => Mathf.Sqrt(full);

        /// <summary>No other name goes there.</summary>
        public void Take(Rect r) => Fill(new Rect(r.x - 20, r.y - 14, r.width + 40, r.height + 28), 1.5f);
    }
}
