using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why
{
    /// <summary>
    /// A walking body sculpted from a species' proportions and cut into flat facets: each limb a closed body of seven or eight sides,
    /// its outline lit by the shader, and (a mesh of its own) the brain as a cut stone at its true volume. In metres, seen from
    /// its side: x the way it walks, y up, z away from the viewer; the ground is y = 0. Built on a worker thread
    /// (<see cref="Sculpt"/>), then posed every frame from a gait of one step after the other (<see cref="Pose"/>), without
    /// allocating.
    /// </summary>
    public sealed class HomininBody
    {
        public const int BoneCount = 15;

        const int Pelvis = 0, Chest = 1, Head = 2, Arm = 3, Forearm = 4, Thigh = 7, Shank = 8, Foot = 9, Toes = 10;
        /// <summary>What callers may ask for; the outline is the shader's and keeps its width on the screen.</summary>
        const float OutlineWidth = 0.0095f;

        // one walking cycle from the heel's strike, at tenths: thigh against the vertical, knee bend, ankle, toe bend (degrees),
        // after the joint curves of human gait studies, simplified
        static readonly float[] HipCurve = { 24, 21, 13, 3, -7, -13, -9, 8, 22, 26 }, KneeCurve = { 4, 14, 15, 9, 6, 15, 40, 58, 42, 11 },
            AnkleCurve = { -2, -6, 2, 6, 10, 4, -18, -8, 0, 0 }, ToeCurve = { 4, 0, 0, 0, 4, 24, 22, 2, 2, 6 };

        const float Stride = 0.85f;

        /// <summary>Height of the hip over the ground: a longer leg takes slower steps.</summary>
        public float Hip { get; private set; }

        public float Height { get; private set; }

        /// <summary>The middle of the brain in the head bone's frame, and how far in front of it the skull ends.</summary>
        public Vector3 BrainAt { get; private set; }

        public float SkullHalf { get; private set; }

        /// <summary>The bone that carries the brain.</summary>
        public const int HeadBone = Head;

        readonly PeoplesData.Body shape;
        readonly Vector3[] joints = new Vector3[BoneCount];
        readonly float[] angles = new float[BoneCount];
        readonly Vector3[] places = new Vector3[BoneCount];

        // the meshes, until they are handed over
        FacetMesh skin, thought;
        int sides = 8;

        public int VertexCount { get; private set; }

        struct Ring
        {
            public float At, C0, C1, Front, Back, Half, Blend;
            public int A, B;
        }

        sealed class Loft
        {
            public bool Level;        // rings lie level (limbs, trunk, head), or stand across the foot
            public float Front, Back; // how brightly the ridge down its front and its back is lit
            public int Fewer = 2;     // sides fewer than the trunk's
            public float Tip = 0.25f; // how far the ends bulge
            public float Shade = 1;   // the limbs on the far side stand in shadow
            public readonly List<Ring> Rings = new List<Ring>(24);

            public void Add(float at, float c0, float c1, float front, float back, float half, int a, int b, float blend) =>
                Rings.Add(new Ring { At = at, C0 = c0, C1 = c1, Front = front, Back = back, Half = half, A = a, B = b, Blend = blend });
        }

        HomininBody(PeoplesData.Body body) => shape = body;

        /// <summary>Worker thread: sculpts a species.</summary>
        /// <param name="gap">How fine it is cut (metres): a body drawn small, or on a phone, gets fewer sides.</param>
        public static HomininBody Sculpt(PeoplesData.Species s, Color tint, float id, float gap, float outlineWidth = OutlineWidth)
        {
            var b = new HomininBody(s.body) { Height = s.height * 0.01f, sides = gap > 0.05f ? 6 : 8 };
            List<Loft> lofts = b.Lofts(s.brain, out Vector3 brain, out float brainRadius, out float headHalf);
            int seed = s.id.Length * 7919 + (int)s.brain;

            b.skin = new FacetMesh { Id = id };
            for (int i = 0; i < lofts.Count; i++) b.Cut(lofts[i], tint, seed + i);
            b.BrainAt = new Vector3(brain.x - b.joints[Head].x, brain.y - b.joints[Head].y, 0);
            b.SkullHalf = headHalf;
            b.thought = new FacetMesh { Id = id };
            b.Brain(brainRadius, tint, seed);
            return b;
        }

        /// <summary>Main thread: the skinned mesh and the brain's, and the working lists let go.</summary>
        public Mesh ToMesh(string name, out Mesh brain)
        {
            VertexCount = skin.VertexCount + thought.VertexCount;
            var bind = new Matrix4x4[BoneCount];
            for (int i = 0; i < BoneCount; i++) bind[i] = Matrix4x4.Translate(-joints[i]);
            Mesh mesh = skin.ToMesh(name, new Bounds(new Vector3(0, Height * 0.5f, 0), new Vector3(Height * 1.4f, Height * 1.3f, Height)), bind);
            brain = thought.ToMesh(name + " brain", new Bounds(Vector3.zero, Vector3.one * 0.3f));
            skin = thought = null;
            return mesh;
        }

        // ------------------------------------------------------------------ walking

        /// <summary>Where every bone is at a moment of the walk (cycles), as local positions and turns about z.</summary>
        public void Pose(float cycle, Transform[] bones)
        {
            float lean = shape.lean, crouch = shape.crouch, swing = Mathf.Lerp(20, 11, crouch / 15) * Stride;
            float sway = 0.8f * Mathf.Sin(4 * Mathf.PI * cycle);
            Set(Pelvis, -lean * 0.35f, joints[Pelvis]);
            Follow(Chest, Pelvis, -lean + sway);
            Follow(Head, Chest, -lean * 0.1f + sway);
            for (int side = 0; side < 2; side++)
            {
                float t = cycle + side * 0.5f, turn = 2 * Mathf.PI * t;
                int arm = Arm + 2 * side, thigh = Thigh + 4 * side;
                float upper = -swing * Mathf.Cos(turn - 0.15f) - 3 + 0.15f * crouch;
                Follow(arm, Chest, upper);
                Follow(arm + 1, arm, upper + 14 + 8 * Mathf.Sin(turn - 1.75f) + 0.4f * crouch);

                float hip = At(HipCurve, t) * Stride + crouch + 2;
                float shank = hip - At(KneeCurve, t) * (Stride * 0.35f + 0.65f) - 1.8f * crouch;
                float foot = shank + At(AnkleCurve, t) * Stride + 0.8f * crouch;
                Follow(thigh, Pelvis, hip);
                Follow(thigh + 1, thigh, shank);
                Follow(thigh + 2, thigh + 1, foot);
                Follow(thigh + 3, thigh + 2, foot + At(ToeCurve, t) * Stride);
            }

            // the lowest of heel, ball and toes stands on the ground
            float q = shape.foot * Height * 4, low = float.MaxValue;
            for (int side = 0; side < 2; side++)
            {
                int foot = Foot + 4 * side;
                low = Mathf.Min(low, Low(foot, -0.052f * q, 0.004f), Mathf.Min(Low(foot, 0.125f * q, 0.001f), Low(foot + 1, 0.180f * q, 0.002f)));
            }

            for (int i = 0; i < BoneCount; i++)
            {
                Vector3 p = places[i];
                p.y -= low;
                bones[i].SetLocalPositionAndRotation(p, Quaternion.Euler(0, 0, angles[i]));
            }
        }

        void Set(int bone, float angle, Vector3 place)
        {
            angles[bone] = angle;
            places[bone] = place;
        }

        void Follow(int bone, int parent, float angle)
        {
            Vector3 d = joints[bone] - joints[parent];
            Turn(ref d, angles[parent]);
            Set(bone, angle, new Vector3(places[parent].x + d.x, places[parent].y + d.y, joints[bone].z));
        }

        float Low(int bone, float x, float y)
        {
            Vector3 d = new Vector3(x - joints[bone].x, y - joints[bone].y, 0);
            Turn(ref d, angles[bone]);
            return places[bone].y + d.y;
        }

        static void Turn(ref Vector3 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            v = new Vector3(v.x * c - v.y * s, v.x * s + v.y * c, v.z);
        }

        /// <summary>A closed curve through ten values, at a phase in cycles.</summary>
        static float At(float[] curve, float t)
        {
            float x = Mathf.Repeat(t, 1) * curve.Length;
            int i = (int)x, n = curve.Length;
            float f = x - i, a = curve[(i + n - 1) % n], b = curve[i % n], c = curve[(i + 1) % n], d = curve[(i + 2) % n];
            return b + 0.5f * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)));
        }

        // ------------------------------------------------------------------ sculpting (metres; z here is toward the viewer)

        static readonly float[,] TorsoRings =
        {
            { -.24f, .045f, .060f, .085f }, { -.17f, .066f, .098f, .128f }, { -.10f, .078f, .119f, .150f }, { .03f, .086f, .112f, .163f }, { .17f, .088f, .084f, .157f },
            { .30f, .086f, .067f, .141f }, { .42f, .086f, .061f, .131f }, { .56f, .095f, .071f, .138f }, { .70f, .105f, .090f, .149f }, { .83f, .108f, .105f, .156f },
            { .93f, .097f, .109f, .156f }, { 1.02f, .072f, .097f, .132f }, { 1.10f, .046f, .078f, .086f }, { 1.16f, .036f, .062f, .061f }
        };

        static readonly float[,] UpperArmRings =
        {
            { -.10f, .022f, .022f, .022f }, { -.03f, .045f, .045f, .040f }, { .08f, .054f, .052f, .048f }, { .22f, .050f, .050f, .047f }, { .45f, .044f, .044f, .041f },
            { .70f, .040f, .040f, .038f }, { .88f, .037f, .038f, .036f }
        };

        static readonly float[,] ForearmRings =
        {
            { -.04f, .037f, .039f, .036f }, { .06f, .040f, .040f, .037f }, { .20f, .043f, .038f, .036f }, { .40f, .038f, .034f, .033f }, { .65f, .031f, .028f, .027f },
            { .88f, .027f, .024f, .022f }, { 1f, .027f, .024f, .020f }
        };

        static readonly float[,] HandRings =
        {
            { .10f, .032f, .028f, .017f }, { .25f, .040f, .036f, .016f }, { .42f, .043f, .038f, .015f }, { .55f, .041f, .036f, .014f }, { .72f, .036f, .031f, .012f },
            { .88f, .028f, .023f, .010f }, { .98f, .014f, .010f, .006f }
        };

        static readonly float[,] ThumbRings = { { 0, .012f, .010f, 0 }, { .35f, .012f, .010f, 0 }, { .75f, .010f, .009f, 0 }, { 1, .004f, .004f, 0 } };

        static readonly float[,] ThighRings =
        {
            { -.10f, .060f, .070f, .060f }, { .02f, .080f, .092f, .076f }, { .16f, .084f, .090f, .080f }, { .34f, .080f, .080f, .076f }, { .55f, .070f, .068f, .066f },
            { .75f, .060f, .057f, .056f }, { .90f, .056f, .051f, .052f }
        };

        static readonly float[,] ShankRings =
        {
            { 0, .057f, .049f, .051f }, { .08f, .053f, .050f, .050f }, { .20f, .047f, .062f, .052f }, { .32f, .044f, .066f, .052f }, { .48f, .041f, .058f, .046f },
            { .66f, .036f, .044f, .037f }, { .84f, .032f, .036f, .030f }, { 1f, .034f, .038f, .031f }
        };

        static readonly float[,] FootRings =
        {
            { -.066f, .024f, .010f, .012f }, { -.058f, .030f, .026f, .024f }, { -.040f, .036f, .034f, .030f }, { -.012f, .043f, .042f, .033f }, { .020f, .045f, .043f, .034f },
            { .050f, .036f, .034f, .036f }, { .082f, .027f, .026f, .040f }, { .112f, .021f, .020f, .044f }, { .130f, .018f, .0165f, .045f }
        };

        static readonly float[,] ToeRings = { { .150f, .0145f, .0135f, .043f }, { .168f, .012f, .011f, .037f }, { .180f, .010f, .0085f, .027f }, { .186f, .009f, .004f, .012f } };

        static readonly float[,] GripRings = { { .040f, .020f, .014f, .014f }, { .075f, .018f, .014f, .013f }, { .105f, .014f, .012f, .012f }, { .122f, .012f, .007f, .007f } };

        // which of the rings are cut: enough to keep each form, so few that every facet shows
        static readonly int[] TorsoCut = { 0, 2, 3, 5, 7, 8, 9, 11, 13 }, ArmCut = { 0, 2, 4, 6 }, ThumbCut = { 0, 2, 3 }, ThighCut = { 0, 1, 3, 5, 6 },
            ShankCut = { 0, 2, 3, 5, 7 }, FootCut = { 0, 2, 4, 6, 8 }, ToeCut = { 0, 1, 3 };

        List<Loft> Lofts(float brainVolume, out Vector3 brain, out float brainRadius, out float headHalf)
        {
            PeoplesData.Body p = shape;
            float[] h = p.head;
            float vertex = h[0], occiputX = h[1], occiputY = h[2], foreX = h[3], foreY = h[4], headW = h[17];
            float size = Height / 1.65f, g = p.girth, f = p.funnel;
            float ankle = 0.039f * Height * (p.crouch < 3 ? 1 : 1.02f);
            float hip = Hip = p.hip * Height, leg = hip - ankle, thigh = leg * 0.5f, shank = leg * 0.5f;
            float ear = Height - vertex;
            float shoulder = ear - 0.172f * (1 - 0.40f * p.neck) * (0.55f + 0.45f * size);
            float torso = shoulder - hip, earX = 0.012f + 0.085f * p.neck;
            float arm = p.arms * leg, ape = Mathf.Clamp01((p.arms - 0.70f) / 0.25f);
            float upper = arm * (0.56f - 0.05f * ape), fore = arm * (0.44f + 0.05f * ape), hand = p.hand * Height;
            var lofts = new List<Loft>(12);

            // trunk and neck
            var body = new Loft { Level = true, Back = 0.55f };
            float broad = size * 0.35f + 0.65f;
            foreach (int i in TorsoCut)
            {
                float s = TorsoRings[i, 0];
                float bell = p.belly * Gauss(s, 0.38f, 0.30f);
                float funnel = 1 + f * (0.16f * Gauss(s, 0.55f, 0.25f) - 0.16f * Smooth(0.72f, 1.02f, s));
                float front = (TorsoRings[i, 1] + 0.040f * bell) * g * funnel;
                float back = TorsoRings[i, 2] * g * (1 - 0.18f * f * Gauss(s, -0.05f, 0.14f)) + 0.010f * f * Gauss(s, 0.42f, 0.22f);
                float half = TorsoRings[i, 3] * g * funnel;
                bool high = s > 0.9f;
                body.Add(hip + s * torso, -0.004f - 0.006f * Smooth(0.8f, 1.1f, s), 0, front * broad, back * broad, half * broad,
                    high ? Chest : Pelvis, high ? Head : Chest, high ? Smooth(1.02f, 1.30f, s) : Smooth(0.18f, 0.52f, s));
            }

            float neckFrom = hip + 1.16f * torso, neckTo = ear - 0.01f, neck = (0.052f + 0.014f * ape) * (g * 0.6f + 0.4f) * (0.75f + 0.25f * size);
            foreach (float k in new[] { 0.45f, 1f })
                body.Add(Mathf.Lerp(neckFrom, neckTo, k), -0.010f + (earX - 0.008f) * k, 0, neck * (0.80f + 0.05f * k), neck * (1.12f + 0.10f * ape), neck * 1.02f,
                    Chest, Head, Smooth(1.02f, 1.30f, 1.16f + 0.22f * k));
            lofts.Add(body);

            // head: level slices between the profile of the face and the back of the skull
            var face = new List<Vector2> { new Vector2(h[16], h[15]), new Vector2(h[14], h[13]), new Vector2(h[12], h[11]), new Vector2(h[10], h[9]), new Vector2(h[8], h[7]),
                new Vector2(h[6], h[5]), new Vector2(foreY, foreX), new Vector2(vertex * 0.90f, foreX * 0.50f), new Vector2(vertex, 0.012f) };
            var nape = new List<Vector2> { new Vector2(h[16], 0.020f), new Vector2(h[14] * 0.8f, -0.020f), new Vector2(-0.040f, occiputX * 0.62f), new Vector2(occiputY, occiputX),
                new Vector2(vertex * 0.62f, occiputX * 0.90f), new Vector2(vertex * 0.90f, occiputX * 0.58f), new Vector2(vertex, -0.034f) };
            var wide = new List<Vector2> { new Vector2(h[16], 0.022f), new Vector2(h[14], headW * 0.58f), new Vector2(h[12], headW * 0.78f), new Vector2(0.012f, headW * 0.97f),
                new Vector2(vertex * 0.5f, headW), new Vector2(vertex * 0.85f, headW * 0.74f), new Vector2(vertex, headW * 0.28f) };
            foreach (List<Vector2> l in new[] { face, nape, wide }) l.Sort((a, b) => a.x.CompareTo(b.x));
            var head = new Loft { Level = true, Tip = 0.04f, Front = 0.5f };
            const int slices = 11;
            for (int i = 0; i < slices; i++)
            {
                float y = h[16] + (vertex - h[16]) * (0.5f - 0.5f * Mathf.Cos(Mathf.PI * (0.04f + 0.96f * i / (slices - 1))));
                float a = Through(face, y), c = Through(nape, y), m = 0.5f * (a + c);
                head.Add(ear + y, earX + m, 0, Mathf.Max(a - m, 0.002f), Mathf.Max(m - c, 0.002f), Mathf.Max(Through(wide, y), 0.003f), Head, Head, 0);
            }

            lofts.Add(head);

            // limbs: near the viewer (side 0), then far
            float armZ = (0.168f + 0.006f * f) * g * broad + 0.012f, legZ = 0.088f * (g * 0.7f + 0.3f) * broad;
            float limb = g * (0.86f + 0.14f * size), handScale = hand / 0.178f, footScale = p.foot * Height * 4;
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? 1 : -1, shade = side == 0 ? 1 : 0.45f;
                int u = Arm + 2 * side, l = u + 1, th = Thigh + 4 * side, sh = th + 1, fo = th + 2, to = th + 3;
                float elbow = shoulder - upper, wrist = elbow - fore;
                var a = new Loft { Level = true, Shade = shade };
                foreach (int i in ArmCut)
                    a.Add(shoulder - UpperArmRings[i, 0] * upper, -0.006f, z * armZ, UpperArmRings[i, 1] * limb, UpperArmRings[i, 2] * limb, UpperArmRings[i, 3] * limb, u, l, 0);
                foreach (int i in ArmCut)
                    a.Add(elbow - ForearmRings[i, 0] * fore, -0.006f, z * armZ, ForearmRings[i, 1] * limb, ForearmRings[i, 2] * limb, ForearmRings[i, 3] * limb, u, l, Smooth(-0.14f, 0.10f, ForearmRings[i, 0]));
                foreach (int i in ArmCut)
                    a.Add(wrist - HandRings[i, 0] * hand, -0.004f + 0.010f * HandRings[i, 0] * HandRings[i, 0], z * (armZ - 0.004f), HandRings[i, 1] * handScale, HandRings[i, 2] * handScale,
                        HandRings[i, 3] * handScale, l, l, 0);
                lofts.Add(a);

                var thumb = new Loft { Level = true, Shade = shade, Fewer = 4 };
                foreach (int i in ThumbCut)
                {
                    float k = ThumbRings[i, 0], r = ThumbRings[i, 1] * handScale;
                    thumb.Add(wrist - (0.14f + 0.42f * k) * hand, (0.030f + 0.020f * k) * handScale, z * (armZ - 0.010f), r, r, ThumbRings[i, 2] * handScale, l, l, 0);
                }

                lofts.Add(thumb);

                float knee = hip - thigh;
                var t = new Loft { Level = true, Shade = shade, Front = 0.5f };
                foreach (int i in ThighCut)
                {
                    float k = ThighRings[i, 0];
                    bool low = k > 0.05f;
                    t.Add(hip - k * thigh, -0.002f, z * legZ, ThighRings[i, 1] * limb, ThighRings[i, 2] * limb, ThighRings[i, 3] * limb, low ? th : Pelvis, low ? sh : th,
                        low ? 0 : 0.55f + 0.45f * Smooth(-0.1f, 0.05f, k));
                }

                foreach (int i in ShankCut)
                    t.Add(knee - ShankRings[i, 0] * shank, -0.004f, z * legZ, ShankRings[i, 1] * limb, ShankRings[i, 2] * limb, ShankRings[i, 3] * limb, th, sh, Smooth(-0.12f, 0.12f, ShankRings[i, 0]));
                lofts.Add(t);

                float flat = footScale < 0.9f ? 0.9f : 1;
                var foot = new Loft { Shade = shade, Fewer = 3 };
                foreach (int i in FootCut)
                    foot.Add(FootRings[i, 0] * footScale, FootRings[i, 1] * footScale * flat, z * legZ, FootRings[i, 2] * footScale, FootRings[i, 2] * footScale, FootRings[i, 3] * footScale, fo, to,
                        Smooth(0.09f, 0.135f, FootRings[i, 0]));
                foreach (int i in ToeCut)
                    foot.Add(ToeRings[i, 0] * footScale, ToeRings[i, 1] * footScale, z * legZ, ToeRings[i, 2] * footScale, ToeRings[i, 2] * footScale, ToeRings[i, 3] * footScale, to, to, 0);
                lofts.Add(foot);

                if (p.grip > 0)
                {
                    var grip = new Loft { Shade = shade, Fewer = 4 };
                    foreach (int i in ToeCut)
                        grip.Add(GripRings[i, 0] * footScale, GripRings[i, 1] * footScale, z * (legZ - 0.030f - 0.32f * (GripRings[i, 0] - 0.04f)), GripRings[i, 2] * footScale,
                            GripRings[i, 2] * footScale, GripRings[i, 3] * footScale, fo, fo, 0);
                    lofts.Add(grip);
                }

                joints[u] = new Vector3(-0.006f, shoulder, -z * armZ);
                joints[l] = new Vector3(-0.006f, elbow, -z * armZ);
                joints[th] = new Vector3(0, hip, -z * legZ);
                joints[sh] = new Vector3(-0.002f, knee, -z * legZ);
                joints[fo] = new Vector3(-0.002f, ankle, -z * legZ);
                joints[to] = new Vector3(0.125f * footScale, 0.012f, -z * legZ);
            }

            joints[Pelvis] = new Vector3(0, hip, 0);
            joints[Chest] = new Vector3(-0.004f, hip + 0.36f * torso, 0);
            joints[Head] = new Vector3(-0.012f + 0.4f * (earX - 0.012f), hip + 1.14f * torso, 0);
            brain = new Vector3(earX + 0.46f * (occiputX + foreX), ear + vertex * 0.46f, 0);
            brainRadius = Mathf.Pow(3 * brainVolume * 1e-6f / (4 * Mathf.PI), 1f / 3f);
            headHalf = headW;
            return lofts;
        }

        /// <summary>One loft as a closed body of flat facets: two triangles of one tone between neighbouring corners, a blunt point at
        /// each end, and the ridge of its front or back lit.</summary>
        void Cut(Loft l, Color tint, int seed)
        {
            // trunk, head and legs have all the sides, so that a corner lies on the ridge; smaller parts are cut coarser
            int n = l.Rings.Count, m = l.Front > 0 || l.Back > 0 ? sides : Mathf.Max(4, sides - l.Fewer);
            var points = new List<Vector3>(n * m + 2);
            var held = new List<Ring>(n * m + 2);
            foreach (Ring r in l.Rings)
                for (int k = 0; k < m; k++)
                {
                    Vector3 p = On(l, r, k, m);
                    points.Add(new Vector3(p.x, p.y, -p.z));       // sculpted toward the viewer, kept away from it
                    held.Add(r);
                }

            for (int e = 0; e < 2; e++)
            {
                Ring r = l.Rings[e == 0 ? 0 : n - 1];
                float d = r.At - l.Rings[e == 0 ? 1 : n - 2].At;
                float at = r.At + Mathf.Sign(d) * l.Tip * Mathf.Min(r.Front, r.Half);
                Vector3 end = l.Level ? new Vector3(r.C0, at, r.C1) : new Vector3(at, r.C0, r.C1);
                points.Add(new Vector3(end.x, end.y, -end.z));
                held.Add(r);
            }

            var triangles = new List<int>(n * m * 6);
            var groups = new List<int>(n * m * 2);
            void Add(int a, int b, int c, int group)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
                groups.Add(group);
            }

            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < m; k++)
                {
                    int k2 = (k + 1) % m, a = i * m + k, b = i * m + k2, c = a + m, d = b + m;
                    if ((i + k) % 2 == 0)
                    {
                        Add(a, b, c, i * 31 + k);
                        Add(b, d, c, i * 31 + k);
                    }
                    else
                    {
                        Add(a, b, d, i * 31 + k);
                        Add(a, d, c, i * 31 + k);
                    }
                }

            for (int k = 0; k < m; k++)
            {
                int k2 = (k + 1) % m;
                Add(n * m, k2, k, 977 + k);
                Add(n * m + 1, (n - 1) * m + k, (n - 1) * m + k2, 1409 + k);
            }

            // all turn one way; outward is the way that gives the body a positive volume
            float volume = 0;
            for (int t = 0; t < triangles.Count; t += 3)
                volume += Vector3.Dot(points[triangles[t]], Vector3.Cross(points[triangles[t + 1]], points[triangles[t + 2]]));
            if (volume < 0)
                for (int t = 0; t < triangles.Count; t += 3) (triangles[t + 1], triangles[t + 2]) = (triangles[t + 2], triangles[t + 1]);

            float Ridge(int a, int b)
            {
                if (a >= n * m || b >= n * m || a % m != b % m || a == b) return 0;
                return a % m == 0 ? l.Front : m % 2 == 0 && a % m == m / 2 ? l.Back : 0;
            }

            skin.Solid(points, triangles, t =>
            {
                FacetMesh.Face face = FacetMesh.Face.Of(tint, FacetMesh.Chance(groups[t], seed), l.Shade);
                int a = triangles[3 * t], b = triangles[3 * t + 1], c = triangles[3 * t + 2];
                face.Ridge = new Vector3(Ridge(b, c), Ridge(c, a), Ridge(a, b));
                face.Order = Mathf.Clamp01(points[a].y / Height);
                return face;
            }, null, i =>
            {
                Ring r = held[i];
                return new BoneWeight { boneIndex0 = r.A, boneIndex1 = r.B, weight0 = 1 - r.Blend, weight1 = r.Blend };
            });
        }

        static Vector3 On(Loft l, Ring r, int k, int around)
        {
            float a = 2 * Mathf.PI * k / around, c = Mathf.Cos(a), s = Mathf.Sin(a), e = c > 0 ? r.Front : r.Back;
            float x = r.C0 + e * c, z = r.C1 + r.Half * s;
            return l.Level ? new Vector3(x, r.At, z) : new Vector3(r.At, x, z);
        }

        /// <summary>The brain at its true volume, about its own middle, a cut stone of 48 facets, shallow so that it lies on the near
        /// side of the head: its owner holds it in front of the skull so that it shows.</summary>
        void Brain(float radius, Color tint, int seed)
        {
            const int around = 8;
            var points = new List<Vector3>();
            foreach (float latitude in new[] { -48f, 2f, 50f })
                for (int k = 0; k < around; k++)
                {
                    float a = 2 * Mathf.PI * (k + (latitude == 2f ? 0.5f : 0)) / around, up = latitude * Mathf.Deg2Rad;
                    points.Add(new Vector3(Mathf.Cos(up) * Mathf.Cos(a) * radius * 1.17f, Mathf.Sin(up) * radius * 0.93f, Mathf.Cos(up) * Mathf.Sin(a) * radius * 0.45f));
                }

            points.Add(new Vector3(0, -radius * 0.93f, 0));
            points.Add(new Vector3(0, radius * 0.93f, 0));
            var triangles = new List<int>();
            for (int k = 0; k < around; k++)
            {
                int k2 = (k + 1) % around, a = k, b = k2, c = around + k, d = around + k2, e = 2 * around + k, f = 2 * around + k2;
                triangles.AddRange(new[] { 3 * around, a, b, a, c, b, b, c, d, c, e, d, e, f, d, 3 * around + 1, f, e });
            }

            float volume = 0;
            for (int t = 0; t < triangles.Count; t += 3)
                volume += Vector3.Dot(points[triangles[t]], Vector3.Cross(points[triangles[t + 1]], points[triangles[t + 2]]));
            if (volume < 0)
                for (int t = 0; t < triangles.Count; t += 3) (triangles[t + 1], triangles[t + 2]) = (triangles[t + 2], triangles[t + 1]);

            Color pale = Color.Lerp(tint, Color.white, 0.14f);
            thought.Solid(points, triangles, t =>
            {
                FacetMesh.Face face = FacetMesh.Face.Of(pale, FacetMesh.Chance(t, seed), 2.4f);
                face.Ridge = Vector3.one * 0.6f;
                face.Order = 1;
                return face;
            });
        }

        static float Gauss(float x, float at, float wide) => Mathf.Exp(-(x - at) * (x - at) / (wide * wide));

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3 - 2 * t);
        }

        /// <summary>A curve through points sorted by x that never overshoots them.</summary>
        static float Through(List<Vector2> p, float x)
        {
            int n = p.Count, i = 0;
            x = Mathf.Clamp(x, p[0].x, p[n - 1].x);
            while (i < n - 2 && x > p[i + 1].x) i++;
            float h = p[i + 1].x - p[i].x, t = (x - p[i].x) / h, t2 = t * t, t3 = t2 * t;
            return p[i].y * (2 * t3 - 3 * t2 + 1) + Slope(i) * h * (t3 - 2 * t2 + t) + p[i + 1].y * (3 * t2 - 2 * t3) + Slope(i + 1) * h * (t3 - t2);

            float Rise(int k) => (p[k + 1].y - p[k].y) / (p[k + 1].x - p[k].x);

            float Slope(int k)
            {
                if (k == 0) return Rise(0);
                if (k == n - 1) return Rise(n - 2);
                float a = Rise(k - 1), b = Rise(k);
                return a * b <= 0 ? 0 : 2 * a * b / (a + b);
            }
        }
    }
}
