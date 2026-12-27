using System;
using UnityEngine;

namespace Why.Personal
{
    /// <summary>
    /// Where things stand in "Ways ahead". Time runs to the right from in front of the brow, one step for each date of the book; up is the money
    /// kept, on a scale that has room for debt and for a million (asinh of money in twenty thousands, the same for all); breadth is the share of
    /// lives that pays its own way; other ways lie in depth behind the chosen one. A road farther back is drawn so that it stands on the screen,
    /// as seen from the first view, where the chosen one would: its heights can be read against the same lines. On a phone held upright the
    /// roads lie below the head and reach across the whole width.
    /// </summary>
    public sealed class WayMap
    {
        /// <summary>The money at which the scale of height turns from straight to logarithmic: a measure of the drawing, not of the world.</summary>
        public const double HeightUnit = 20000;

        /// <summary>How far apart the ways stand in depth, and how much of the depth's perspective is taken back.</summary>
        public const float Apart = 4, Flat = 0.8f;

        public readonly bool Upright;
        public readonly float X0, X1, Y0, Scale, Narrow, Broad, Aspect;
        public readonly CameraPose Home;
        readonly float top;
        readonly int last;
        readonly Vector3 eye, ahead;

        public WayMap(AheadBook book, float aspect, Vector3 brow, float canvasHigh)
        {
            Aspect = aspect;
            Upright = aspect < 1;
            last = book.dates.Length - 1;
            double today = 0;
            foreach (AheadBook.Way w in book.ways) today += w.money[0][2];
            today /= book.ways.Length;
            if (Upright)
            {
                (X0, X1, Scale, Narrow, Broad) = (5, 36.5f, 4.2f, 1.0f, 4.2f);
                // today's money well under the chin, so that even a million lies beside the neck and not over the head
                Y0 = -30.5f - Scale * Asinh(today / HeightUnit);
                Home = new CameraPose { Target = new Vector3(13, -29, 0), Yaw = 0, Pitch = 6, Distance = canvasHigh / (10 * 0.8284f) };
            }
            else
            {
                (X0, X1, Scale, Narrow, Broad) = (6, 51, 5.0f, 1.2f, 6);
                // today's money lies at the brow
                Y0 = brow.y - Scale * Asinh(today / HeightUnit);
                Home = new CameraPose { Target = new Vector3(22.5f, 6, 0), Yaw = -8, Pitch = 9, Distance = 52.5f * Mathf.Max(1, 1.7778f / aspect) };
            }

            top = Y0 + Scale * Asinh(1.2e6 / HeightUnit);
            Quaternion look = Quaternion.Euler(Home.Pitch, Home.Yaw, 0);
            ahead = look * Vector3.forward;
            eye = Home.Target - ahead * Home.Distance;
        }

        static float Asinh(double v) => (float)Math.Log(v + Math.Sqrt(v * v + 1));

        /// <summary>How far to the right a date stands; between two dates while something is on its way.</summary>
        public float X(float date) => Mathf.LerpUnclamped(X0, X1, date / last);

        /// <summary>How high this much money stands.</summary>
        public float Y(double money)
        {
            float y = Y0 + Scale * Asinh(money / HeightUnit);
            // what lies far above a million is pressed down, so that it stays in the picture
            return y > top ? top + (y - top) * 0.12f : y;
        }

        /// <summary>Half the breadth of a road on which this share pays its own way.</summary>
        public float Half(float share) => 0.5f * (Narrow + Broad * share);

        /// <summary>How much of its own depth a way has at a date: all begin at one point in front of the brow.</summary>
        public float Fan(float date) => LifeBits.Smooth(date / 2.2f);

        /// <summary>A place of the chosen road's plane, moved back by so much.</summary>
        public Vector3 Back(Vector3 front, float depth, float flat = Flat)
        {
            var deep = new Vector3(front.x, front.y, front.z + depth);
            float near = Vector3.Dot(front - eye, ahead), far = Vector3.Dot(deep - eye, ahead);
            return Vector3.LerpUnclamped(deep, eye + (front - eye) * (far / Mathf.Max(1, near)), flat);
        }
    }
}
