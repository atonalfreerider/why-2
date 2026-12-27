using System;
using System.Collections.Generic;
using UnityEngine;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The tree as it is seen at rest, wherever the camera is just now, to find where the stone of each law is seen best. It takes down
    /// what it needs of the tree at once; the search (<see cref="Stands"/>) takes a tenth of a second and belongs on a worker thread.
    /// Should the tree be laid anew meanwhile, what it finds is worth nothing.
    /// </summary>
    sealed class LawSight
    {
        const int Turns = 16, Rounds = 5;
        const float First = 0.24f, Around = 1.9f, Halo = 0.28f, Enough = 0.55f;

        readonly ChainGpu tree = ChainGpu.Now;
        readonly CameraPose view = ChainRoot.Opening();
        readonly bool upright = ChainRoot.Upright;
        readonly Rect open = ChainRoot.Free;
        readonly float side = 0.5f * ScreenLayout.Aspect, ring = ChainForm.Now.RingRadius, pixel;
        readonly Vector3 crown = ChainForm.Now.Crown;
        readonly Quaternion eye;

        /// <summary>How the chain lies in the world: its middle and its three directions.</summary>
        readonly Vector3 middle, right, up, back;

        /// <summary>The things that stand there, how much each weighs, how long its name is, and how thick the boughs are (0: there is none).</summary>
        readonly bool[] here;

        readonly float[] weight, thick;
        readonly int[] letters;
        readonly int[][] of;
        readonly Vector2[] seen;

        /// <summary>The boughs, place by place, and how thick they are; those of them, and those things, that pass by the thing in question.</summary>
        readonly List<Vector3> boughs = new List<Vector3>(), near = new List<Vector3>();

        readonly List<int> beside = new List<int>();
        readonly List<Rect> names = new List<Rect>();

        /// <param name="of">For each law the things in which it is seen, the best first.</param>
        public LawSight(int[][] of)
        {
            this.of = of;
            pixel = LabelSystem.UiScale * view.Distance / ChainRoot.PixelsAtOne;
            eye = Quaternion.Inverse(Quaternion.Euler(view.Pitch, view.Yaw, 0));
            middle = ChainRoot.Still(Vector3.zero);
            right = ChainRoot.Still(Vector3.right) - middle;
            up = ChainRoot.Still(Vector3.up) - middle;
            back = ChainRoot.Still(Vector3.forward) - middle;
            ChainNet net = ChainState.Net;
            int n = tree.At.Length;
            (here, weight, letters, seen) = (new bool[n], new float[n], new int[n], new Vector2[n]);
            foreach (ChainNet.Node node in net.Nodes)
            {
                int i = node.Index;
                if (!(here[i] = node.Here)) continue;
                weight[i] = ChainForm.Now.Weight(node);
                letters[i] = node.Brief.Length;
            }

            thick = new float[net.Links.Count];
            foreach (ChainNet.Link l in net.Links) thick[l.Index] = l.Moment == net.Now ? ChainForm.Now.Thick(l) : 0;
        }

        /// <summary>For each law, at each of the things in which it is seen, the place in the space of the chain where its seed hangs; w: how much dark lies round it.</summary>
        public Vector4[][] Stands()
        {
            for (int i = 0; i < seen.Length; i++) seen[i] = Seen(tree.At[i]);
            for (int l = 0; l < thick.Length; l++)
            {
                for (int s = 0; thick[l] > 0 && s < ChainGpu.WaySteps; s += 2)
                {
                    Vector2 on = Seen(tree.Way(l, s));
                    boughs.Add(new Vector3(on.x, on.y, thick[l]));
                }
            }

            Names();
            Vector4[][] stands = new Vector4[of.Length][];
            for (int l = 0; l < of.Length; l++)
            {
                stands[l] = new Vector4[of[l].Length];
                for (int k = 0; k < of[l].Length; k++) stands[l][k] = Place(of[l][k]);
            }

            return stands;
        }

        /// <summary>
        /// Where a place is seen at rest, in units of the chain from the middle of the screen: boughs and crowns stand before and
        /// behind each other, so what lies side by side in space may cover each other to the eye.
        /// </summary>
        Vector2 Seen(Vector3 chain)
        {
            Vector3 q = eye * (middle + chain.x * right + chain.y * up + chain.z * back - view.Target);
            return view.Distance / Mathf.Max(0.05f, q.z + view.Distance) * (Vector2)q;
        }

        /// <summary>Where the names stand that one reads at rest: over the things that weigh most.</summary>
        void Names()
        {
            int[] order = new int[weight.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) => weight[b].CompareTo(weight[a]));
            for (int k = 0; k < (upright ? 6 : 9) && k < order.Length && weight[order[k]] > 0; k++)
            {
                int i = order[k];
                Vector2 half = pixel * new Vector2(4 * letters[i], 9), at = seen[i] + new Vector2(0, tree.Reach[i] + 14 * pixel);
                names.Add(new Rect(at - half, 2 * half));
            }
        }

        /// <summary>How far a place lies from a box; 0 inside.</summary>
        static float Off(Rect box, Vector2 p) => new Vector2(Mathf.Max(0, Mathf.Abs(p.x - box.center.x) - 0.5f * box.width), Mathf.Max(0, Mathf.Abs(p.y - box.center.y) - 0.5f * box.height)).magnitude;

        /// <summary>Whether a place is on the screen at rest, and clear of the words that stand there.</summary>
        bool InSight(Vector2 on)
        {
            on /= 2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f) * view.Distance;
            bool words = !upright && on.x < 0.44f - side && on.y > 0.28f;
            return Mathf.Abs(on.x) < side - 0.03f && on.y > open.yMin - (upright ? 0.52f : 0.5f) && on.y < open.yMax - 0.5f && !words;
        }

        /// <summary>At this thing where it is darkest, over it rather than under it: something so fine is seen only alone.</summary>
        Vector4 Place(int i)
        {
            Vector2 over = Seen(crown);
            Vector4 best = new Vector4(tree.At[i].x, tree.At[i].y, tree.At[i].z, -9);
            if (!here[i]) return best;
            near.Clear();
            beside.Clear();
            foreach (Vector3 b in boughs)
            {
                if (Mathf.Abs(b.x - seen[i].x) < tree.Reach[i] + Around && Mathf.Abs(b.y - seen[i].y) < tree.Tall[i] + Around) near.Add(b);
            }

            for (int j = 0; j < seen.Length; j++)
            {
                if (here[j] && Mathf.Abs(seen[j].x - seen[i].x) < tree.Reach[i] + tree.Reach[j] + Around && Mathf.Abs(seen[j].y - seen[i].y) < tree.Tall[i] + tree.Tall[j] + Around) beside.Add(j);
            }

            for (int turn = 0; turn < Rounds * Turns; turn++)
            {
                int round = turn / Turns;
                float a = 2 * Mathf.PI * turn / Turns, x = Mathf.Cos(a), y = Mathf.Sin(a), free = Enough, off = First * (1 + 0.7f * round);
                Vector3 stand = tree.At[i] + new Vector3(x * (tree.Reach[i] + off), y * (tree.Tall[i] + off), -0.3f);
                Vector2 p = Seen(stand);
                if (!InSight(p)) continue;
                foreach (Vector3 b in near) free = Mathf.Min(free, new Vector2(b.x - p.x, b.y - p.y).magnitude - b.z);
                foreach (Rect name in names) free = Mathf.Min(free, Off(name, p));
                free = Mathf.Min(free, ring * Mathf.Max(0, new Vector2((p.x - over.x) / ring, (p.y - over.y) / (0.3f * ring)).magnitude - 1));
                foreach (int j in beside)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(p.x - seen[j].x) - tree.Reach[j]), dy = Mathf.Max(0, Mathf.Abs(p.y - seen[j].y) - tree.Tall[j]);
                    // it may touch what it belongs to
                    if (j == i) (dx, dy) = (1.5f * dx, 1.5f * dy);
                    free = Mathf.Min(free, Mathf.Sqrt(dx * dx + dy * dy));
                }

                // its breath is to touch nothing; right over a crown stands its name, and nothing that sails hangs under one
                free -= 1.5f * Mathf.Max(0, Halo - free) + 0.22f * Mathf.Clamp01(1 - 2 * Mathf.Abs(x)) + 0.18f * Mathf.Clamp01(-y + 0.2f) + 0.03f * round;
                if (free > best.w) best = new Vector4(stand.x, stand.y, stand.z, free);
            }

            return best;
        }
    }
}
