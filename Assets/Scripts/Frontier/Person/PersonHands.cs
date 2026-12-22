using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// One's own two hands, as one sees them when one stands in the river oneself: palms up in the water, where the body's own were. They take
    /// the place of the body as one comes nearer (<see cref="PersonRoot.Hands"/>); the strands that stay run over their fingers into the hollow.
    /// </summary>
    public sealed class PersonHands
    {
        /// <summary>The fingers, in the order of the body's fingertips.</summary>
        public const int Fingers = 5;

        static readonly string[] finger = { "Thumb", "Index", "Middle", "Ring", "Little" };

        readonly PersonFigure[] hand = new PersonFigure[2];

        /// <summary>Places along each finger of each pose, in metres of the hand: tip, middle joint, knuckle.</summary>
        readonly Vector3[,,] way;

        readonly Vector3[] palm = new Vector3[2];
        readonly Quaternion[] turn = new Quaternion[2];
        float shut, limp;

        /// <summary>How much they are there, 0 to 1.</summary>
        public float On { get; private set; }

        public PersonHands(Transform stage)
        {
            PersonBodies bodies = PersonBodies.Now;
            for (int h = 0; h < 2; h++)
            {
                hand[h] = bodies.Add(h == 0 ? "HandLeft" : "HandRight", PersonRoot.Phone ? PersonBodies.HandCoarse : PersonBodies.Hand, stage);
                hand[h].Left = h == 0;
                hand[h].Speck = 0.0030f;
                hand[h].Seed = 20 + h;
                hand[h].Wet = false;
                hand[h].Pose[0] = 0;
                hand[h].Pose[1] = 1;
                hand[h].Pose[2] = 2;
            }

            Dictionary<string, Vector3>[] joints = bodies.HandJoints;
            way = new Vector3[joints.Length, Fingers, 3];
            for (int p = 0; p < joints.Length; p++)
            {
                for (int f = 0; f < Fingers; f++)
                {
                    Vector3 At(string joint) => joints[p].TryGetValue(finger[f] + joint, out Vector3 v) ? v : Vector3.zero;
                    way[p, f, 0] = At("Tip") + new Vector3(0, 0.0040f, 0);
                    way[p, f, 1] = (f == 0 ? At("Distal") : 0.5f * (At("Distal") + At("Intermediate"))) + new Vector3(0, 0.0074f, 0);
                    way[p, f, 2] = At("Proximal") + new Vector3(0, 0.0088f, 0);
                }
            }
        }

        /// <summary>A place on a hand, metres of the stage: along finger f, 0 the tip, 1 its middle, 2 the knuckle. h: 1 is the right one.</summary>
        public Vector3 Finger(int h, int f, int k)
        {
            Vector3 v = (1 - limp) * ((1 - shut) * way[0, f, k] + shut * way[1, f, k]) + limp * way[2, f, k];
            return Out(h, v);
        }

        /// <summary>A place in metres of a hand (right one: thumb to the right, fingers ahead, palm up), on the stage.</summary>
        public Vector3 Out(int h, Vector3 v)
        {
            if (h == 0) v.x = -v.x;
            return palm[h] + turn[h] * v;
        }

        public Vector3 Palm(int h) => palm[h] + turn[h] * new Vector3(0, 0.004f, 0);

        public Vector3 Up(int h) => turn[h] * Vector3.up;

        public void Tick(PersonCast.One o, float broad, float on, float dt)
        {
            On = on;
            for (int h = 0; h < 2; h++) hand[h].Shown = on > 0.01f;
            if (on <= 0.01f && !hand[0].Seen) return;
            // in a brook they come together; the rarer, the further apart and the more closed
            float side = Mathf.Clamp(0.195f * broad, 0.070f, 0.325f), wide = Mathf.InverseLerp(0.07f, 0.325f, side);
            shut = o.Rare / 4;
            limp = Mathf.SmoothStep(0, 1, o.Asleep);
            float breath = 0.0025f * Mathf.Sin(FlowClock.Wrapped * Mathf.PI * 0.5f);
            for (int h = 0; h < 2; h++)
            {
                float to = h == 1 ? 1 : -1;
                palm[h] = o.Shift + new Vector3(to * side * (h == 1 ? 1 : 0.84f), 0.022f + breath - 0.012f * limp, (h == 1 ? 0.50f : 0.60f - 0.08f * (1 - wide)));
                turn[h] = Quaternion.Euler(0, to * Mathf.Lerp(2, h == 1 ? 5 : 7, wide), 0) * Quaternion.Euler(-2, 0, 0) * Quaternion.Euler(0, 0, to * 7);
                PersonFigure f = hand[h];
                f.Place = palm[h];
                f.Turn = turn[h];
                f.Mix = new Vector4((1 - shut) * (1 - limp), shut * (1 - limp), limp, 0);
                f.Here = on * o.There;
                f.Light = 1.0f;
                f.Pool = 0.36f * PersonLaw.Pool(System.Math.Min(o.Keeps, PersonLaw.BodyHolds) / 2);
                f.Inner = 0.8f * (1 - limp);
                f.From = new Vector3(-0.10f * to, 0.95f, 0.45f);
                f.Write(0);
            }
        }
    }
}
