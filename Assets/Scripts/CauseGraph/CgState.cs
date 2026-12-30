using System;
using UnityEngine;

namespace Why.CauseGraph
{
    /// <summary>
    /// What the graph of causes shows now. All parts read this and nothing else of each other: the layer (<see cref="CgLayer"/>) moves
    /// <see cref="Blend"/> and the camera, the frame (switch, groups, card) and the pointer call the methods here.
    /// It lies on top of the view "Everything": <see cref="Blend"/> 0 is the clock alone, 0.5 the stair (every law over its moment on the clock,
    /// as high as in the graph), 1 the graph alone.
    /// </summary>
    public static class CgState
    {
        public const float Clock = 0, Both = 0.5f, Graph = 1;

        /// <summary>Where it is going (one of the three stops, or wherever a hand holds the switch) and where it is.</summary>
        public static float Want { get; private set; }
        public static float Blend { get; internal set; }

        /// <summary>The graph has the screen, or is coming or going. Parts of the clock ask this before they answer the pointer.</summary>
        public static bool On => Want > 0 || Blend > 0;

        /// <summary>A hand holds the switch: the blend follows it at once and the camera with it.</summary>
        public static bool Held { get; private set; }

        /// <summary>The groups (indices of <see cref="CgBook.groups"/>): asked open, and how far they are open (0..1, moved by the layer).</summary>
        public static readonly bool[] Asked = new bool[8];
        public static readonly float[] Open = new float[8];

        /// <summary>The body under the pointer and the body that was chosen (indices into <see cref="CgBook.nodes"/>), or -1.</summary>
        public static int Hot { get; private set; } = -1;
        public static int Chosen { get; private set; } = -1;

        /// <summary>The chosen body is taken away: all that cannot do without it goes dark.</summary>
        public static bool Without { get; private set; }

        /// <summary>The list of proposals: null as the screen has it (wide it stands, upright it waits to be asked for), true brought, false put away.</summary>
        public static bool? List { get; private set; }

        /// <summary>The group whose opening brings the list back.</summary>
        public static int ListGroup { get; set; } = -1;

        /// <summary>The body of the row of the list that the pointer is on, or -1.</summary>
        public static int Listed { get; private set; } = -1;

        public static void ShowList(bool? show)
        {
            if (show == List) return;
            List = show;
            Tell();
        }

        /// <summary>The pointer is on a row of the list (-1: on none any more): its ring is pointed at.</summary>
        public static void PointRow(int node)
        {
            Listed = node;
            Point(node);
        }

        /// <summary>Which of the three moments the players by name stand at, 0 now, 1 2027, 2 2029; and how far the glide has come (moved by the layer).</summary>
        public static int When { get; private set; }
        public static float WhenShown { get; internal set; }

        /// <summary>Rises with every change of what is asked for (not with the motion toward it).</summary>
        public static int Version { get; private set; }

        /// <summary>After any change. Set back when the scene is built anew (<see cref="Reset"/>).</summary>
        public static event Action Changed;

        static void Tell()
        {
            Version++;
            Changed?.Invoke();
        }

        /// <summary>Go to one of the stops. The layer flies there.</summary>
        public static void Go(float stop)
        {
            stop = stop < 0.25f ? Clock : stop < 0.75f ? Both : Graph;
            Held = false;
            if (stop == Clock) (Hot, Chosen, Without) = (-1, -1, false);
            Want = stop;
            Tell();
        }

        /// <summary>The hand on the switch: 0..1. Let go with <see cref="Go"/>.</summary>
        public static void Hold(float at)
        {
            Held = true;
            Want = Mathf.Clamp(at, 0.001f, 1);
            Tell();
        }

        public static void Point(int node)
        {
            if (node == Hot) return;
            Hot = node;
            Tell();
        }

        /// <summary>
        /// Choose a body (-1: none). A body of a shut group opens its group; from the clock it goes to the graph, and from the stair too unless the body
        /// stands there (only laws and players do).
        /// </summary>
        public static void Choose(int node)
        {
            CgBook b = CgBook.Current;
            if (b == null || node >= b.nodes.Length) return;
            if (node == Chosen && !Without) return;
            (Chosen, Without) = (node, false);
            if (node >= 0)
            {
                int g = b.nodes[node].Group;
                if (g >= 0) Asked[g] = true;
                if (Want <= 0 || Want < Graph && !b.nodes[node].IsLaw && b.nodes[node].Kind != CgKind.Player) (Want, Held) = (Graph, false);
            }

            Tell();
        }

        public static void Choose(string id) => Choose(CgBook.Current?.Of(id)?.Index ?? -1);

        public static void TakeAway(bool away)
        {
            if (Chosen < 0 || away == Without) return;
            Without = away;
            Tell();
        }

        public static void Ask(int group, bool open)
        {
            if (group < 0 || group >= Asked.Length || Asked[group] == open) return;
            Asked[group] = open;
            if (group == ListGroup) List = null;
            CgBook b = CgBook.Current;
            if (!open && Chosen >= 0 && b != null && b.nodes[Chosen].Group == group) (Chosen, Without) = (-1, false);
            Tell();
        }

        public static void ShutAll()
        {
            for (int g = 0; g < Asked.Length; g++) Asked[g] = false;
            (Chosen, Without, Hot, List) = (-1, false, -1, null);
            Tell();
        }

        public static void At(int when)
        {
            when = Mathf.Clamp(when, 0, 2);
            if (when == When) return;
            When = when;
            Tell();
        }

        /// <summary>The scene is built anew.</summary>
        internal static void Reset()
        {
            (Want, Blend, Held, Hot, Chosen, Without, When, WhenShown) = (0, 0, false, -1, -1, false, 0, 0);
            (List, ListGroup, Listed) = (null, -1, -1);
            Array.Clear(Asked, 0, Asked.Length);
            Array.Clear(Open, 0, Open.Length);
            Changed = null;
            Version = 0;
        }

        /// <summary>For tests and pictures: there at once, without a flight.</summary>
        internal static void Snap(float stop)
        {
            (Want, Blend, Held) = (stop, stop, false);
            CgBook b = CgBook.Current;
            for (int g = 0; g < Open.Length; g++) Open[g] = Asked[g] ? 1 : 0;
            WhenShown = When;
            Tell();
        }
    }
}
