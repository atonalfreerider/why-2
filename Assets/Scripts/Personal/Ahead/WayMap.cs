using System;
using UnityEngine;

namespace Why.Personal
{
    /// <summary>
    /// Where things stand in "Ways ahead". Time runs to the right from in front of the brow, one step for each date of the book; up is the money
    /// kept, on a scale that has room for debt and for a million (asinh of money in twenty thousands, the same for all); breadth is the share of
    /// lives that stands on its own feet; other ways lie in depth behind the chosen one. A road farther back is drawn so that it stands on the screen,
    /// as seen from the first view, where the chosen one would: its heights can be read against the same lines. Every plate is turned to meet
    /// the eye at one angle and is broadened by as much as distance would thin it, so that breadth on the screen is the share and nothing else.
    /// On a phone held upright the head stands at the lower left and the roads leave its brow to the right.
    /// </summary>
    public sealed class WayMap
    {
        /// <summary>The money at which the scale of height turns from straight to logarithmic: a measure of the drawing, not of the world.</summary>
        public const double HeightUnit = 20000;

        /// <summary>How far apart the ways stand in depth, and how much of the depth's perspective is taken back.</summary>
        public const float Apart = 4, Flat = 0.8f;

        /// <summary>The angle between a plate and the line from the eye to it, the same for every plate.</summary>
        const float Seen = 25;

        public readonly bool Upright;
        public readonly float X0, X1, Y0, Scale, Narrow, Broad, Aspect;
        public readonly CameraPose Home;
        readonly float top, far;
        readonly int last;
        readonly Vector3 eye, ahead;

        /// <summary>The least that lies between today's money and a million on an upright screen (in steps of the scale): who has nearly as much
        /// today still sees less and more.</summary>
        const float Between = 1.5f;

        /// <param name="room">What the words at the far ends need to the right of the roads, canvas units.</param>
        public WayMap(AheadBook book, float aspect, Vector3 brow, float canvasHigh, float room = 0)
        {
            Aspect = aspect;
            Upright = ScreenLayout.IsPortrait;
            last = book.dates.Length - 1;
            double today = 0;
            foreach (AheadBook.Way w in book.ways) today += w.money[0][2];
            today /= book.ways.Length;
            if (Upright)
            {
                (X0, X1, Narrow, Broad) = (6, 35, 0.4f, 5.5f);
                Home = new CameraPose { Target = new Vector3(14, brow.y + 3, 0), Yaw = 0, Pitch = 6, Distance = canvasHigh / (10 * 0.8284f) };
                // a million stands a little under the sentence, whatever the screen
                Scale = (3 + 0.030f * canvasHigh) / Mathf.Max(Between, Asinh(1e6 / HeightUnit) - Asinh(today / HeightUnit));
            }
            else
            {
                (X0, X1, Scale, Narrow, Broad) = (6, 51, 5.0f, 0.3f, 6);
                Home = new CameraPose { Target = new Vector3(22.5f, 6, 0), Yaw = -8, Pitch = 9, Distance = 52.5f * Mathf.Max(1, 1.7778f / aspect) };
            }

            // today's money lies at the brow
            Y0 = brow.y - Scale * Asinh(today / HeightUnit);
            top = Y0 + Scale * Mathf.Max(Asinh(1.2e6 / HeightUnit), Asinh(today / HeightUnit) + 0.2f);
            far = Home.Distance;
            Quaternion look = Quaternion.Euler(Home.Pitch, Home.Yaw, 0);
            ahead = look * Vector3.forward;
            eye = Home.Target - ahead * Home.Distance;
            if (Upright || room <= 0) return;
            // the roads end where their names still find room beside them
            Vector3 right = look * Vector3.right;
            float focal = canvasHigh * 0.5f / Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad), wide = canvasHigh * aspect;
            while (X1 > 30)
            {
                Vector3 to = new Vector3(X1, Home.Target.y, 0) - eye;
                if (wide * 0.5f + focal * Vector3.Dot(to, right) / Vector3.Dot(to, ahead) <= wide - room) break;
                X1 -= 0.25f;
            }
        }

        static float Asinh(double v) => (float)Math.Log(v + Math.Sqrt(v * v + 1));

        /// <summary>How far to the right a date stands; between two dates while something is on its way.</summary>
        public float X(float date) => Mathf.LerpUnclamped(X0, X1, date / last);

        /// <summary>How high this much money stands.</summary>
        public float Y(double money)
        {
            float y = Y0 + Scale * Asinh(money / HeightUnit);
            // what lies far above a million, or above today's money where that is more, is pressed down, so that it stays in the picture
            return y > top ? top + 1.2f * (1 - Mathf.Exp((top - y) / 8)) : y;
        }

        /// <summary>Half the breadth of a road on which this share stands on its own feet, at the distance of the middle of the picture.</summary>
        public float Half(float share) => 0.5f * (Narrow + Broad * share);

        /// <summary>How much of its own depth a way has at a date: all begin at one point in front of the brow.</summary>
        public float Fan(float date) => LifeBits.Smooth(date / 2.2f);

        /// <summary>By how much a thing at this place must be broader to look as broad as in the middle of the picture.</summary>
        public float Grown(Vector3 at) => Vector3.Dot(at - eye, ahead) / far;

        /// <summary>
        /// How a plate lies whose road runs <paramref name="along"/> through <paramref name="at"/>: the direction of its breadth and the one out
        /// of its face, both across the road.
        /// </summary>
        public void Lie(Vector3 at, Vector3 along, out Vector3 side, out Vector3 up)
        {
            along.Normalize();
            Vector3 toEye = (eye - at).normalized;
            toEye = (toEye - along * Vector3.Dot(toEye, along)).normalized;
            Vector3 over = Vector3.Cross(along, toEye).normalized;
            if (over.y < 0) over = -over;
            float sin = Mathf.Sin(Seen * Mathf.Deg2Rad), cos = Mathf.Cos(Seen * Mathf.Deg2Rad);
            side = over * sin - toEye * cos;
            up = over * cos + toEye * sin;
        }

        /// <summary>A place of the chosen road's plane, moved back by so much.</summary>
        public Vector3 Back(Vector3 front, float depth, float flat = Flat)
        {
            var deep = new Vector3(front.x, front.y, front.z + depth);
            float near = Vector3.Dot(front - eye, ahead), off = Vector3.Dot(deep - eye, ahead);
            return Vector3.LerpUnclamped(deep, eye + (front - eye) * (off / Mathf.Max(1, near)), flat);
        }
    }
}
