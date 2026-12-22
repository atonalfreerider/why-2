using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why
{
    /// <summary>
    /// A walking body sculpted from a species' proportions: a dark solid that hides what is behind it, a thin outline, a cloud of
    /// points lit from the upper left, and (a mesh of its own) the brain as bright points at its true volume. In metres, seen from
    /// its side: x the way it walks, y up, z away from the viewer; the ground is y = 0. Built on a worker thread
    /// (<see cref="Sculpt"/>), then posed every frame from a gait of one step after the other (<see cref="Pose"/>), without
    /// allocating.
    /// </summary>
    public sealed class HomininBody
    {
        public const int BoneCount = 15;

        const int Pelvis = 0, Chest = 1, Head = 2, Arm = 3, Forearm = 4, Thigh = 7, Shank = 8, Foot = 9, Toes = 10;
        const int Around = 16;

        /// <summary>The outline is the far side of the body grown by this margin (metres): what shows of it past the body's edge.</summary>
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

        // the mesh, until it is handed over
        readonly List<Vector3> vertices = new List<Vector3>(8192);
        readonly List<Color32> colors = new List<Color32>(8192);
        readonly List<Vector4> marks = new List<Vector4>(8192);
        readonly List<BoneWeight> weights = new List<BoneWeight>(8192);
        readonly List<int> outline = new List<int>(16384), solid = new List<int>(16384), points = new List<int>(24576), thoughts = new List<int>(2048);
        int brainVertices;

        public int VertexCount { get; private set; }

        struct Ring
        {
            public float At, C0, C1, Front, Back, Half, Blend;
            public int A, B;
        }

        sealed class Loft
        {
            public bool Level;        // rings lie level (limbs, trunk, head), or stand across the foot
            public float Tip = 0.25f; // how far the ends bulge
            public float Shade = 1;   // the limbs on the far side stand in shadow
            public readonly List<Ring> Rings = new List<Ring>(24);

            public void Add(float at, float c0, float c1, float front, float back, float half, int a, int b, float blend) =>
                Rings.Add(new Ring { At = at, C0 = c0, C1 = c1, Front = front, Back = back, Half = half, A = a, B = b, Blend = blend });
        }

        HomininBody(PeoplesData.Body body) => shape = body;

        /// <summary>Worker thread: sculpts a species.</summary>
        /// <param name="gap">Metres between the surface's points (wider on a phone, and for a body drawn small).</param>
        /// <param name="outlineWidth">Metres the outline takes: a body drawn small needs a wider one.</param>
        public static HomininBody Sculpt(PeoplesData.Species s, Color tint, float id, float gap, float outlineWidth = OutlineWidth)
        {
            var b = new HomininBody(s.body) { Height = s.height * 0.01f };
            List<Loft> lofts = b.Lofts(s.brain, out Vector3 brain, out float brainRadius, out float headHalf);
            var rnd = new System.Random(s.id.Length * 7919 + (int)s.brain);

            Color line = Color.Lerp(tint, Color.white, 0.24f), dark = new Color(0.006f, 0.007f, 0.009f);
            b.Shell(lofts, outlineWidth, lit => line * (0.42f + 0.62f * lit), id, b.outline);
            b.Shell(lofts, 0, lit => tint * (0.012f + 0.095f * lit * lit) + dark, id, b.solid);
            b.Cloud(lofts, tint, id, gap, rnd);
            b.brainVertices = b.vertices.Count;
            b.BrainAt = new Vector3(brain.x - b.joints[Head].x, brain.y - b.joints[Head].y, 0);
            b.SkullHalf = headHalf;
            b.Brain(brainRadius, tint, id, gap * 0.62f, rnd);
            return b;
        }

        /// <summary>Main thread: the skinned mesh (outline, solid, points) and the brain's, and the working lists let go.</summary>
        public Mesh ToMesh(string name, out Mesh brain)
        {
            VertexCount = vertices.Count;
            int n = brainVertices, k = vertices.Count - n;
            brain = new Mesh { name = name + " brain" };
            brain.SetVertices(vertices, n, k);
            brain.SetColors(colors, n, k);
            brain.SetUVs(0, marks, n, k);
            brain.SetTriangles(thoughts, 0);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices, 0, n);
            mesh.SetColors(colors, 0, n);
            mesh.SetUVs(0, marks, 0, n);
            weights.RemoveRange(n, k);
            mesh.boneWeights = weights.ToArray();
            var bind = new Matrix4x4[BoneCount];
            for (int i = 0; i < BoneCount; i++) bind[i] = Matrix4x4.Translate(-joints[i]);
            mesh.bindposes = bind;
            mesh.subMeshCount = 3;
            mesh.SetTriangles(outline, 0, false);
            mesh.SetTriangles(solid, 1, false);
            mesh.SetTriangles(points, 2, false);
            mesh.bounds = new Bounds(new Vector3(0, Height * 0.5f, 0), new Vector3(Height * 1.4f, Height * 1.3f, Height));
            vertices.Clear();
            colors.Clear();
            marks.Clear();
            weights.Clear();
            outline.Clear();
            solid.Clear();
            points.Clear();
            thoughts.Clear();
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
            var body = new Loft { Level = true };
            float broad = size * 0.35f + 0.65f;
            for (int i = 0; i < TorsoRings.GetLength(0); i++)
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
            foreach (float k in new[] { 0.35f, 0.7f, 1f })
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
            var head = new Loft { Level = true, Tip = 0.04f };
            const int slices = 22;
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
                for (int i = 0; i < UpperArmRings.GetLength(0); i++)
                    a.Add(shoulder - UpperArmRings[i, 0] * upper, -0.006f, z * armZ, UpperArmRings[i, 1] * limb, UpperArmRings[i, 2] * limb, UpperArmRings[i, 3] * limb, u, l, 0);
                for (int i = 0; i < ForearmRings.GetLength(0); i++)
                    a.Add(elbow - ForearmRings[i, 0] * fore, -0.006f, z * armZ, ForearmRings[i, 1] * limb, ForearmRings[i, 2] * limb, ForearmRings[i, 3] * limb, u, l, Smooth(-0.14f, 0.10f, ForearmRings[i, 0]));
                for (int i = 0; i < HandRings.GetLength(0); i++)
                    a.Add(wrist - HandRings[i, 0] * hand, -0.004f + 0.010f * HandRings[i, 0] * HandRings[i, 0], z * (armZ - 0.004f), HandRings[i, 1] * handScale, HandRings[i, 2] * handScale,
                        HandRings[i, 3] * handScale, l, l, 0);
                lofts.Add(a);

                var thumb = new Loft { Level = true, Shade = shade };
                for (int i = 0; i < ThumbRings.GetLength(0); i++)
                {
                    float k = ThumbRings[i, 0], r = ThumbRings[i, 1] * handScale;
                    thumb.Add(wrist - (0.14f + 0.42f * k) * hand, (0.030f + 0.020f * k) * handScale, z * (armZ - 0.010f), r, r, ThumbRings[i, 2] * handScale, l, l, 0);
                }

                lofts.Add(thumb);

                float knee = hip - thigh;
                var t = new Loft { Level = true, Shade = shade };
                for (int i = 0; i < ThighRings.GetLength(0); i++)
                {
                    float k = ThighRings[i, 0];
                    bool low = k > 0.05f;
                    t.Add(hip - k * thigh, -0.002f, z * legZ, ThighRings[i, 1] * limb, ThighRings[i, 2] * limb, ThighRings[i, 3] * limb, low ? th : Pelvis, low ? sh : th,
                        low ? 0 : 0.55f + 0.45f * Smooth(-0.1f, 0.05f, k));
                }

                for (int i = 0; i < ShankRings.GetLength(0); i++)
                    t.Add(knee - ShankRings[i, 0] * shank, -0.004f, z * legZ, ShankRings[i, 1] * limb, ShankRings[i, 2] * limb, ShankRings[i, 3] * limb, th, sh, Smooth(-0.12f, 0.12f, ShankRings[i, 0]));
                lofts.Add(t);

                float flat = footScale < 0.9f ? 0.9f : 1;
                var foot = new Loft { Shade = shade };
                for (int i = 0; i < FootRings.GetLength(0); i++)
                    foot.Add(FootRings[i, 0] * footScale, FootRings[i, 1] * footScale * flat, z * legZ, FootRings[i, 2] * footScale, FootRings[i, 2] * footScale, FootRings[i, 3] * footScale, fo, to,
                        Smooth(0.09f, 0.135f, FootRings[i, 0]));
                for (int i = 0; i < ToeRings.GetLength(0); i++)
                    foot.Add(ToeRings[i, 0] * footScale, ToeRings[i, 1] * footScale, z * legZ, ToeRings[i, 2] * footScale, ToeRings[i, 2] * footScale, ToeRings[i, 3] * footScale, to, to, 0);
                lofts.Add(foot);

                if (p.grip > 0)
                {
                    var grip = new Loft { Shade = shade };
                    for (int i = 0; i < GripRings.GetLength(0); i++)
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

        /// <summary>The lofts' surface, coloured by its light; grown by a margin, only the side that faces away from the viewer.</summary>
        void Shell(List<Loft> lofts, float grow, Func<float, Color> color, float id, List<int> tris)
        {
            foreach (Loft l in lofts)
            {
                int first = vertices.Count, n = l.Rings.Count;
                foreach (Ring r in l.Rings)
                    for (int k = 0; k < Around; k++)
                    {
                        Vector3 p = On(l, r, k, grow, out Vector3 facing);
                        AddVertex(p, color(Lit(facing) * l.Shade), id, r);
                    }

                for (int i = 0; i < n - 1; i++)
                    for (int k = 0; k < Around; k++)
                    {
                        int k2 = (k + 1) % Around, a = first + i * Around;
                        if (grow > 0 && !Turned(l, l.Rings[i], l.Rings[i + 1], k, grow)) continue;
                        Quad(tris, a + k, a + k2, a + Around + k, a + Around + k2);
                    }

                for (int e = 0; e < 2; e++)
                {
                    Ring r = l.Rings[e == 0 ? 0 : n - 1];
                    float d = r.At - l.Rings[e == 0 ? 1 : n - 2].At;
                    float at = r.At + Mathf.Sign(d) * (grow + l.Tip * Mathf.Min(r.Front, r.Half));
                    int tip = vertices.Count, ring = first + (e == 0 ? 0 : (n - 1) * Around);
                    Vector3 end = l.Level ? new Vector3(r.C0, at, r.C1) : new Vector3(at, r.C0, r.C1);
                    Vector3 facing = l.Level ? new Vector3(0, Mathf.Sign(d), 0) : new Vector3(Mathf.Sign(d), 0, 0);
                    AddVertex(end, color(Lit(facing) * l.Shade), id, r);
                    for (int k = grow > 0 ? Around / 2 : 0; k < Around; k++)   // the second half of a ring is its far side
                    {
                        tris.Add(tip);
                        tris.Add(ring + k);
                        tris.Add(ring + (k + 1) % Around);
                    }
                }
            }
        }

        /// <summary>Whether a face of the surface turns away from the viewer, who sees the body exactly from its side.</summary>
        static bool Turned(Loft l, Ring r0, Ring r1, int k, float grow)
        {
            Vector3 a = On(l, r0, k, grow, out _), b = On(l, r0, k + 1, grow, out _), c = On(l, r1, k + 0.5f, grow, out Vector3 outward);
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(normal, outward) < 0) normal = -normal;
            return normal.z < 0.08f;
        }

        static Vector3 On(Loft l, Ring r, float k, float grow, out Vector3 normal)
        {
            float a = 2 * Mathf.PI * k / Around, c = Mathf.Cos(a), s = Mathf.Sin(a), e = c > 0 ? r.Front : r.Back;
            float x = r.C0 + (e + grow) * c, z = r.C1 + (r.Half + grow) * s, nx = c / Mathf.Max(e, 0.004f), nz = s / Mathf.Max(r.Half, 0.004f);
            normal = (l.Level ? new Vector3(nx, 0, nz) : new Vector3(0, nx, nz)).normalized;
            return l.Level ? new Vector3(x, r.At, z) : new Vector3(r.At, x, z);
        }

        static readonly Vector3 Light = new Vector3(-0.62f, 0.60f, 0.50f).normalized;

        /// <summary>Light from the upper left on a surface (0..1; the normal's z toward the viewer).</summary>
        static float Lit(Vector3 normal) => Mathf.Clamp01(Vector3.Dot(normal, Light) * 0.86f + 0.14f);

        /// <summary>Points over the side that faces the viewer, brighter and closer together where the light falls.</summary>
        void Cloud(List<Loft> lofts, Color tint, float id, float gap, System.Random rnd)
        {
            Color bright = Color.Lerp(tint, Color.white, 0.10f);
            var cells = new Dictionary<Vector3Int, List<Vector3>>();
            foreach (Loft l in lofts)
                for (int i = 0; i < l.Rings.Count - 1; i++)
                {
                    Ring r0 = l.Rings[i], r1 = l.Rings[i + 1];
                    float girth = Mathf.PI * (0.5f * (r0.Front + r0.Back) + r0.Half + 0.5f * (r1.Front + r1.Back) + r1.Half) * 0.5f;
                    int tries = Mathf.CeilToInt(girth * Mathf.Abs(r1.At - r0.At) / (gap * gap) * 22);
                    for (int n = 0; n < tries; n++)
                    {
                        // the near half of the ring only: the far side never shows
                        float k = (float)rnd.NextDouble() * (Around / 2f), v = (float)rnd.NextDouble();
                        Vector3 p = Vector3.Lerp(On(l, r0, k, 0, out Vector3 n0), On(l, r1, k, 0, out Vector3 n1), v);
                        Vector3 facing = Vector3.Lerp(n0, n1, v).normalized;
                        float lit = Lit(facing) * l.Shade;
                        if (facing.z < 0.10f || !Free(cells, p, gap * Mathf.Lerp(1.45f, 0.80f, lit))) continue;
                        Dot(points, p + facing * 0.004f, gap * (0.19f + 0.09f * lit), bright * (0.06f + 0.94f * Mathf.Pow(lit, 1.4f)), id, v < 0.5f ? r0 : r1);
                    }
                }
        }

        /// <summary>The brain at its true volume, about its own middle: its owner holds it in front of the skull so that it shows through.</summary>
        void Brain(float radius, Color tint, float id, float gap, System.Random rnd)
        {
            var bone = new Ring { A = Head, B = Head };
            Color c = Color.Lerp(tint, Color.white, 0.55f);
            var cells = new Dictionary<Vector3Int, List<Vector3>>();
            for (int i = 0; i < 5000; i++)
            {
                float x = (float)rnd.NextDouble() * 2 - 1, y = (float)rnd.NextDouble() * 2 - 1, r = x * x + y * y;
                if (r > 1) continue;
                var p = new Vector3(x * radius * 1.17f, y * radius * 0.93f, 0);
                if (!Free(cells, p, gap)) continue;
                Dot(thoughts, p, 0.0056f, c * (0.55f + 0.45f * Mathf.Sqrt(1 - r)), id, bone);
            }
        }

        /// <summary>Takes a point if none taken stands nearer than a gap.</summary>
        static bool Free(Dictionary<Vector3Int, List<Vector3>> cells, Vector3 p, float gap)
        {
            const float cell = 0.03f;
            var c = new Vector3Int(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell), Mathf.FloorToInt(p.z / cell));
            int reach = Mathf.CeilToInt(gap / cell);
            for (int x = -reach; x <= reach; x++)
                for (int y = -reach; y <= reach; y++)
                    for (int z = -reach; z <= reach; z++)
                        if (cells.TryGetValue(new Vector3Int(c.x + x, c.y + y, c.z + z), out List<Vector3> near))
                            foreach (Vector3 q in near)
                                if ((q - p).sqrMagnitude < gap * gap) return false;
            if (!cells.TryGetValue(c, out List<Vector3> own)) cells[c] = own = new List<Vector3>(2);
            own.Add(p);
            return true;
        }

        /// <summary>A soft round dot facing the viewer.</summary>
        void Dot(List<int> tris, Vector3 p, float radius, Color color, float id, Ring bones)
        {
            const int rim = 6;
            int first = tris == thoughts ? brainVertices : 0, centre = vertices.Count - first;
            color.a = 1;
            AddVertex(p, color, id, bones);
            color.a = 0;
            for (int k = 0; k < rim; k++)
            {
                float a = 2 * Mathf.PI * k / rim;
                AddVertex(p + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (radius * 1.5f), color, id, bones);
                tris.Add(centre);
                tris.Add(centre + 1 + k);
                tris.Add(centre + 1 + (k + 1) % rim);
            }
        }

        /// <summary>Takes a sculpted point (z toward the viewer) into the mesh (z away from it).</summary>
        void AddVertex(Vector3 p, Color color, float id, Ring bones)
        {
            vertices.Add(new Vector3(p.x, p.y, -p.z));
            colors.Add(color);
            marks.Add(new Vector4(id, 1, 0.5f, 0));
            weights.Add(new BoneWeight { boneIndex0 = bones.A, boneIndex1 = bones.B, weight0 = 1 - bones.Blend, weight1 = bones.Blend });
        }

        static void Quad(List<int> t, int a, int b, int c, int d)
        {
            t.Add(a);
            t.Add(b);
            t.Add(c);
            t.Add(b);
            t.Add(d);
            t.Add(c);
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
