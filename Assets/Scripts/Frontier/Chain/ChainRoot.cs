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

        /// <summary>From the lowest step of work to the highest there ever is, on a wide screen.</summary>
        internal const float HighWide = 5.2f;

        /// <summary>The same for the screen there is: on one held upright as high as fills the free part of it when the width does.</summary>
        public static float High { get; private set; } = HighWide;

        /// <summary>Half the width and the whole height of the stage, for the screen's shape.</summary>
        public static float HalfWidth => Upright ? 3.3f : 6.9f;

        public static float Height => High + (Upright ? 2.6f : 2.4f);

        /// <summary>The screen is higher than wide: fewer things side by side, more above each other.</summary>
        public static bool Upright { get; private set; }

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
        public const float Pitch = 23f;

        /// <summary>What the interface leaves free of the screen, from its lower left corner: the mode's words and the lens bar stay clear.</summary>
        public static Rect Free => Upright ? new Rect(0.03f, 0.235f, 0.94f, 0.565f) : new Rect(0.03f, 0.125f, 0.94f, 0.845f);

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
                Transform.localRotation = Quaternion.Euler(0, value, 0);
            }
        }

        static float turned;

        internal static void Create(Transform graph)
        {
            GameObject go = new GameObject("Chain");
            go.transform.SetParent(graph, false);
            go.transform.localPosition = Place;
            go.SetActive(false);
            Transform = go.transform;
            Shown = turned = 0;
            FrontierMode.Opening[(int)Mode.Why] = Opening;
            Shape();
        }

        static bool Shape()
        {
            float aspect = ScreenLayout.Aspect;
            if (Mathf.Abs(aspect - shape) < 0.01f) return false;
            shape = aspect;
            bool upright = aspect < 0.95f, other = upright != Upright;
            Upright = upright;
            float free = Free.height / (Free.width * Mathf.Max(0.2f, aspect));
            float high = upright ? Mathf.Round(5 * Mathf.Clamp((7.2f * free - 4.4f) / 0.94f, HighWide, 7.6f)) / 5 : HighWide;
            other |= high != High;
            High = high;
            if (other) Version++;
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
            Shown = FrontierRoot.Open * FrontierMode.Shown(Mode.Why);
            bool on = Shown > 0.002f;
            if (Transform.gameObject.activeSelf != on) Transform.gameObject.SetActive(on);
            if (Shape() && FrontierMode.Now == Mode.Why && FrontierRoot.Here) rig.FlyTo(Opening(), 0.8f);
            Focus = ToChain(rig.Pose.Target);
            Distance = Mathf.Max(1e-4f, rig.Pose.Distance);
            PixelsAtOne = rig.Cam != null ? rig.Cam.pixelHeight / (2 * Mathf.Tan(rig.Cam.fieldOfView * Mathf.Deg2Rad * 0.5f)) : 1300;
        }

        internal static void Clear() => Transform = null;
    }

    /// <summary>
    /// The shape the chain is given: where each node stands, how far it reaches, and what it is made of. One form is in use;
    /// names, picks, cards, the shock and the way from the map to the chain are the same for all (<see cref="ChainLayer"/>).
    /// </summary>
    public abstract class ChainForm : GraphLayer
    {
        public override int Order => 60;

        /// <summary>The form in use.</summary>
        public static ChainForm Now { get; internal set; }

        /// <summary>
        /// Where the middle of a node stands, in chain space, in the year shown: asked only of nodes that are <see cref="ChainNet.Node.Here"/>,
        /// and again when <see cref="ChainRoot.Version"/> changes. <see cref="ChainLayer"/> glides them there from where they stood in the
        /// year before; those that are gone sink into the floor. Draw them where the shaders' table says they are (WhyChain.hlsl).
        /// </summary>
        public abstract Vector3 Stand(ChainNet.Node node);

        /// <summary>How far it reaches from there, in chain units: what a pointer hits and what a name stands clear of.</summary>
        public abstract float Reach(ChainNet.Node node);

        /// <summary>
        /// The way a stream takes from who pays (0) to who is paid (1), in chain space; null draws none. The default is a fall:
        /// out over the edge, then down.
        /// </summary>
        public virtual Vector3 Way(ChainNet.Link link, float t)
        {
            Vector3 a = Stand(link.To), b = Stand(link.From);
            float out01 = 1 - (1 - t) * (1 - t);
            return new Vector3(Mathf.Lerp(a.x, b.x, out01), Mathf.Lerp(a.y, b.y, t * t), Mathf.Lerp(a.z, b.z, out01));
        }

        /// <summary>All of a stream's way at once, <see cref="ChainGpu.WaySteps"/> places; null: asked place by place (<see cref="Way"/>).</summary>
        public virtual Vector3[] WayOf(ChainNet.Link link) => null;

        /// <summary>How bright a node, and a stream, is at the first glance, when nothing is picked, 0 to 1.</summary>
        public virtual float Quiet(ChainNet.Node node) => 1;

        public virtual float Quiet(ChainNet.Link link) => 1;

        /// <summary>The one way from the peak to the ground that is lit at the first glance, the highest link first.</summary>
        public virtual IReadOnlyList<ChainNet.Link> Stair => Array.Empty<ChainNet.Link>();

        /// <summary>It can be seen from the front, and, where it must have <paramref name="room"/>, it stands apart from the stair.</summary>
        public virtual bool Clear(ChainNet.Node node, bool room) => true;

        /// <summary>Places on the outside of the form: the first view holds them all.</summary>
        public virtual void Corners(bool upright, List<Vector3> into) { }

        /// <summary>How important a node's name is at the first glance: the shared names show the first dozen, and more on the way in.</summary>
        public virtual float Weight(ChainNet.Node node) => Mathf.Sqrt((float)Math.Max(0, node.Size)) * (1 + 2 * node.gate);

        /// <summary>What one grain, or size, stands for: a line at the foot of the screen.</summary>
        public virtual string Light => "The larger, the more money a year";
    }
}
