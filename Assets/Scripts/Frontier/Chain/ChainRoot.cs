using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The stage of the chain: a space of its own over the place where the lands lie, x to the right, y up from the ground,
    /// z away from the viewer. It is as wide and as high as the screen has room for (a phone held upright gets a tall, narrow
    /// one). Everything of the Why mode hangs under <see cref="Transform"/>. Main thread.
    /// </summary>
    public static class ChainRoot
    {
        public static Transform Transform { get; private set; }

        public static bool Ready => Transform != null && ChainState.Net != null;

        /// <summary>How much of the chain is there, 0 to 1: the map gives way to it and it gives way to the map.</summary>
        public static float Shown { get; private set; }

        /// <summary>
        /// Live assembly progress from geographic company HQs on the West-to-East map (0) up into the 3D Dependency Tree (1),
        /// while maintaining all root dependency links continuously. Negative (-1) disables the override (default).
        /// </summary>
        public static float Assemble { get; private set; } = -1f;

        /// <summary>True while the geographic-HQ-to-Tree live assembly animation is active.</summary>
        public static bool Assembling => Assemble >= 0f;

        static float assembleFrom, assembleTo, assembleT = 1f, assembleDur = 1f;
        static bool assembleFinishToWhy;

        public static void SetAssemble(float value)
        {
            if (value < 0f)
            {
                Assemble = -1f;
                assembleT = 1f;
                assembleFinishToWhy = false;
                return;
            }

            Assemble = assembleFrom = assembleTo = Mathf.Clamp01(value);
            assembleT = 1f;
            assembleFinishToWhy = false;
        }

        public static void FlyAssemble(float target, float seconds, bool finishToWhy = true)
        {
            float start = Assemble >= 0f ? Assemble : 0f;
            assembleFrom = start;
            assembleTo = Mathf.Clamp01(target);
            Assemble = start;
            assembleFinishToWhy = finishToWhy && assembleTo >= 0.999f;
            if (seconds <= 0.001f)
            {
                Assemble = assembleTo;
                assembleT = 1f;
            }
            else
            {
                assembleDur = seconds;
                assembleT = 0f;
            }

            GraphRoot root = GraphRoot.Instance;
            if (root != null && assembleTo > 0.5f)
            {
                root.Rig.FlyTo(Opening(), Mathf.Max(seconds, 0.01f));
            }
        }

        /// <summary>Half the width and the whole height of the stage, for the screen's shape.</summary>
        public static float HalfWidth => Upright ? 3.45f : 5.8f;

        public static float Height => Upright ? 10.4f : 7.4f;

        /// <summary>The screen is higher than wide: fewer things side by side, more above each other.</summary>
        public static bool Upright { get; private set; }

        /// <summary>The row of all years has the stage to itself (<see cref="ChainYearsLayer"/>): the Tree alone is not drawn.</summary>
        internal static bool Aside { get; set; }

        /// <summary>How much darker the Tree is while it gives the stage to the row, 0 to 1.</summary>
        internal static void Dim(float much) => Shader.SetGlobalFloat(AwayId, much);

        /// <summary>Raised when the stage changed its shape or shows another year: a form lays itself out again.</summary>
        public static int Version { get; private set; }

        internal static void LayAgain() => Version++;

        /// <summary>The camera's target in chain space and its distance; pixels a unit covers at distance 1.</summary>
        public static Vector3 Focus { get; private set; }

        public static float Distance { get; private set; } = 11;
        public static float PixelsAtOne { get; private set; } = 1300;

        /// <summary>The camera's distance in the first view: closer than that is a closer look.</summary>
        public static float Far { get; private set; } = 11.2f;

        // over the middle of the lands (FrontierRoot's Place and their centre)
        static readonly Vector3 Place = new Vector3(5.9f, 0f, -11.85f);

        /// <summary>Degrees the first view looks down.</summary>
        public const float Pitch = 5f;

        /// <summary>What the interface leaves free of the screen, from its lower left corner: the mode's words and the lens bar stay clear.</summary>
        public static Rect Free => Upright ? new Rect(0.03f, 0.27f, 0.94f, 0.53f) : new Rect(0.03f, 0.125f, 0.94f, 0.845f);

        public static Vector3 ToWorld(Vector3 chain) => Transform.TransformPoint(chain);
        public static Vector3 ToChain(Vector3 world) => Transform.InverseTransformPoint(world);

        /// <summary>Where a place of the chain is in the world when the stage does not turn: what a flight aims at.</summary>
        public static Vector3 Still(Vector3 chain) => Transform.parent.TransformPoint(Place + chain);

        /// <summary>Degrees the stage has turned about its upright axis: a slow look round while nobody touches it.</summary>
        public static float Turned
        {
            get => turned;
            set
            {
                if (value == turned || Transform == null) return;
                turned = value;
                if (Back <= 0) Transform.localRotation = Quaternion.Euler(0, value, 0);
            }
        }

        static float turned;

        /// <summary>How far the stage has drawn back behind something that stands before it, 0 to 1 (<see cref="Behind"/>).</summary>
        public static float Back { get; private set; }

        /// <summary>
        /// Draws the whole stage back behind something that is looked at from close by: where it stands then (in the space it hangs in), its
        /// size and turn there, how far it has gone, 0 to 1, and how bright it still is. It has to be said again every frame; 0 puts it back.
        /// </summary>
        public static void Behind(Vector3 place, float size, Quaternion turn, float much, float light = 1)
        {
            if (Transform == null) return;
            Back = much;
            Transform.localPosition = Vector3.Lerp(Place, place, much);
            Transform.localScale = Vector3.one * Mathf.Pow(Mathf.Max(1e-4f, size), much);
            Transform.localRotation = Quaternion.Slerp(Quaternion.Euler(0, turned, 0), turn, much);
            Shader.SetGlobalFloat(AwayId, much <= 0 ? 0 : 1 - light);
            Shader.SetGlobalFloat(SmallId, 1 - Mathf.Pow(Mathf.Clamp(size, 1e-4f, 1), much));
        }

        static readonly int AwayId = Shader.PropertyToID("_ChAway"), SmallId = Shader.PropertyToID("_ChSmall");

        internal static void Create(Transform graph)
        {
            GameObject go = new GameObject("Chain");
            go.transform.SetParent(graph, false);
            go.transform.localPosition = Place;
            go.SetActive(false);
            Transform = go.transform;
            Shown = turned = Back = 0;
            Assemble = -1f;
            assembleT = 1f;
            assembleFinishToWhy = false;
            Aside = false;
            Shader.SetGlobalFloat(AwayId, 0);
            Shader.SetGlobalFloat(SmallId, 0);
            FrontierMode.Opening[(int)Mode.Why] = Opening;
            Shape();
        }

        static bool Shape()
        {
            float aspect = ScreenLayout.Aspect;
            if (Mathf.Abs(aspect - shape) < 0.01f) return false;
            shape = aspect;
            bool upright = aspect < 0.95f;
            if (upright != Upright) Version++;
            Upright = upright;
            return true;
        }

        static float shape;
        static readonly List<Vector3> corners = new List<Vector3>();

        /// <summary>The first view: the whole stage, from the front, a little above.</summary>
        public static CameraPose Opening()
        {
            corners.Clear();
            ChainForm.Now?.Corners(Upright, corners);
            if (corners.Count == 0)
            {
                corners.Add(new Vector3(-HalfWidth, 0, 0));
                corners.Add(new Vector3(HalfWidth, 0, 0));
                corners.Add(new Vector3(0, Height, 0));
            }

            CameraPose pose = Frame(corners, Free, Pitch, 0);
            Far = pose.Distance;
            return pose;
        }

        /// <summary>
        /// The pose from which these places (chain space) just fill a part of the screen, given from its lower left corner:
        /// the camera backs off until they fit, and the middle of what is seen of them lies in the middle of the part.
        /// </summary>
        public static CameraPose Frame(List<Vector3> places, Rect part, float pitch, float yaw)
        {
            float half = Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f), aspect = Mathf.Max(0.3f, ScreenLayout.Aspect);
            Quaternion look = Quaternion.Euler(pitch, yaw, 0), back = Quaternion.Inverse(look);
            Vector3 target = Vector3.zero;
            foreach (Vector3 p in places) target += p / places.Count;
            float distance = 12;
            for (int round = 0; round < 24; round++)
            {
                Vector2 least = new Vector2(float.PositiveInfinity, float.PositiveInfinity), most = -least;
                foreach (Vector3 p in places)
                {
                    Vector3 q = back * (p - target);
                    float deep = Mathf.Max(0.05f, q.z + distance);
                    Vector2 on = new Vector2(0.5f + 0.5f * q.x / (deep * half * aspect), 0.5f + 0.5f * q.y / (deep * half));
                    least = Vector2.Min(least, on);
                    most = Vector2.Max(most, on);
                }

                Vector2 size = most - least, off = 0.5f * (most + least) - part.center;
                float grow = Mathf.Max(size.x / part.width, size.y / part.height);
                target += look * new Vector3(2 * off.x * distance * half * aspect, 2 * off.y * distance * half, 0);
                distance = Mathf.Clamp(distance * Mathf.Lerp(1, grow, 0.8f), 0.05f, 200);
                if (Mathf.Abs(grow - 1) < 0.002f && off.sqrMagnitude < 1e-6f) break;
            }

            return new CameraPose { Target = Still(target), Yaw = yaw, Pitch = pitch, Distance = distance };
        }

        /// <summary>Where the eye is in a pose, in chain space, when the stage does not turn.</summary>
        public static Vector3 EyeOf(CameraPose pose) => pose.Target - Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * Vector3.forward * pose.Distance - Still(Vector3.zero);

        /// <summary>Where a place on the stage lies on the screen from a pose, in heights of the screen from its middle.</summary>
        public static Vector2 OnScreen(Vector3 chain, CameraPose pose)
        {
            Vector3 q = Quaternion.Inverse(Quaternion.Euler(pose.Pitch, pose.Yaw, 0)) * (Still(chain) - pose.Target);
            return new Vector2(q.x, q.y) / (Mathf.Max(0.05f, q.z + pose.Distance) * 2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f));
        }

        /// <summary>Flies the camera to a place on the stage.</summary>
        public static void FlyTo(Vector3 chain, float distance, float seconds = 1.6f, float pitch = Pitch, float yaw = 0) =>
            FrontierState.FlyTo(Still(chain), distance, seconds, pitch, yaw);

        internal static void Tick(CameraRig rig)
        {
            if (Assembling && assembleT < 1f)
            {
                assembleT = Mathf.Min(1f, assembleT + GraphTime.Delta / Mathf.Max(assembleDur, 1e-4f));
                float e = assembleT * assembleT * assembleT * (assembleT * (6f * assembleT - 15f) + 10f);
                Assemble = Mathf.Lerp(assembleFrom, assembleTo, e);
                if (assembleT >= 1f && assembleFinishToWhy)
                {
                    assembleFinishToWhy = false;
                    Assemble = -1f;
                    FrontierMode.Set(Mode.Why, 0f);
                }
            }

            // during a passage the whole tree stands, and sinks into the ground or rises out of it (Passage)
            Shown = Assembling ? FrontierRoot.Open * Mathf.Lerp(0.95f, 1f, Assemble)
                : Passage.HoldsTree ? 1 : FrontierRoot.Open * Mathf.Min(FrontierMode.Shown(Mode.Why), Passage.TreeMost);
            if (Back <= 0) Transform.localPosition = Place + Vector3.down * (Passage.Sunk * (Height + 4));
            bool on = Shown > 0.002f && !Aside && !(PersonDrivesLayer.CleanMode && PersonRoot.Open > 0.01f);
            if (Transform.gameObject.activeSelf != on) Transform.gameObject.SetActive(on);
            if (Shape() && FrontierMode.Now == Mode.Why && FrontierRoot.Here && Back <= 0) rig.FlyTo(Opening(), 0.8f);
            Focus = ToChain(rig.Pose.Target);
            Distance = Mathf.Max(1e-4f, rig.Pose.Distance);
            PixelsAtOne = (rig.Cam != null ? rig.Cam.pixelHeight / (2 * Mathf.Tan(rig.Cam.fieldOfView * Mathf.Deg2Rad * 0.5f)) : 1300) * Transform.localScale.x;
        }

        internal static void Clear() => Transform = null;
    }

    /// <summary>
    /// The shape the chain is given: where each node stands, how far it reaches, and the ways between them. One form is in use;
    /// names, picks, cards, the ring, the shock and the way from the map to the chain are the same for all and ask it. Main thread.
    /// </summary>
    public abstract class ChainForm : GraphLayer
    {
        public override int Order => 60;

        /// <summary>The form in use.</summary>
        public static ChainForm Now { get; internal set; }

        /// <summary>
        /// A body on the stage: the middle of what it is, half its breadth and half its height; where its wood meets and how thick that
        /// is; how large one leaf and how broad one fibre of it is.
        /// </summary>
        public struct Body
        {
            public Vector3 At, Foot;
            public float Broad, Tall, Knot, Leaf, Fibre;

            public static Body Mix(in Body a, in Body b, float t) => new Body
            {
                At = Vector3.LerpUnclamped(a.At, b.At, t), Foot = Vector3.LerpUnclamped(a.Foot, b.Foot, t),
                Broad = Mathf.LerpUnclamped(a.Broad, b.Broad, t), Tall = Mathf.LerpUnclamped(a.Tall, b.Tall, t), Knot = Mathf.LerpUnclamped(a.Knot, b.Knot, t),
                Leaf = Mathf.LerpUnclamped(a.Leaf, b.Leaf, t), Fibre = Mathf.LerpUnclamped(a.Fibre, b.Fibre, t)
            };
        }

        /// <summary>
        /// Where a node stands, in chain space, in the year shown: asked only of nodes that are <see cref="ChainNet.Node.Here"/>, and again
        /// when <see cref="ChainRoot.Version"/> changes. <see cref="ChainLayer"/> glides them there from where they stood; those that are
        /// gone sink into the ground. Draw them where the shaders' table says they are (WhyChain.hlsl).
        /// </summary>
        public abstract Body Of(ChainNet.Node node);

        public Vector3 Stand(ChainNet.Node node) => Of(node).At;

        /// <summary>How far it reaches to the sides, in chain units: what a pointer hits and what a name stands clear of.</summary>
        public float Reach(ChainNet.Node node) => Of(node).Broad;

        /// <summary>A stream's way from who pays (first) to who is paid (last), <see cref="ChainGpu.WaySteps"/> places in chain space; null: it has none.</summary>
        public abstract Vector3[] WayOf(ChainNet.Link link);

        /// <summary>How thick what carries it is, half across; 0: nothing is drawn there.</summary>
        public virtual float Thick(ChainNet.Link link) => 0;

        /// <summary>What its wood is made of: matter, life, knowledge, adding up to 1.</summary>
        public virtual Vector4 Made(ChainNet.Link link) => new Vector4(link.From.works[0], link.From.works[1], link.From.works[2], 0);

        /// <summary>How many lights, or leaves, a node has, how many of them are gold, how bright they are, and 1 if it stands in the ground.</summary>
        public virtual Vector4 Leaves(ChainNet.Node node) => new Vector4((float)node.Size, (float)node.gold, 1, 0);

        /// <summary>How bright a node, and a stream, is at the first glance, when nothing is picked, 0 to 1.</summary>
        public virtual float Quiet(ChainNet.Node node) => 1;

        public virtual float Quiet(ChainNet.Link link) => 1;

        /// <summary>The one way from the peak to the ground that tells the story at the first glance: its links, the highest first, and the nodes on it from the peak down.</summary>
        public virtual IReadOnlyList<ChainNet.Link> Stair => Array.Empty<ChainNet.Link>();

        public virtual IReadOnlyList<int> Steps => Array.Empty<int>();

        /// <summary>The node that stands highest and is hardest to go round on the way down, or -1.</summary>
        public virtual int Peak => -1;

        /// <summary>It can be seen from there: nothing stands before it.</summary>
        public virtual bool Seen(ChainNet.Node node, Vector3 eye) => true;

        /// <summary>What is picked is laid out anew, with room for each: nothing of it hides anything else.</summary>
        public virtual bool Regrows => false;

        /// <summary>It is still working out where what is picked shall stand.</summary>
        public virtual bool Busy => false;

        /// <summary>It can be seen from the front, and, where it must have <paramref name="room"/>, it stands apart from the stair.</summary>
        public virtual bool Clear(ChainNet.Node node, bool room) => true;

        /// <summary>The middle of the ring of those who own it all, over everything, and its radius.</summary>
        public virtual Vector3 Crown => new Vector3(0, ChainRoot.Height, 0);

        public virtual float RingRadius => 2;

        /// <summary>The height of the ground.</summary>
        public virtual float Ground => 0;

        /// <summary>Places on the outside of the form: the first view holds them all.</summary>
        public virtual void Corners(bool upright, List<Vector3> into) { }

        /// <summary>How important a node's name is at the first glance: the shared names show the first dozen, and more on the way in.</summary>
        public virtual float Weight(ChainNet.Node node) => Mathf.Sqrt((float)Math.Max(0, node.Size)) * (1 + 2 * node.gate);

        /// <summary>What one light, or size, stands for: a line at the foot of the screen.</summary>
        public virtual string Light => "The larger, the more money a year";
    }
}
