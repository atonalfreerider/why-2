using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Where the boughs of each year's tree stand, on a wide screen and on one held upright: the best of some hundred tries, found
    /// once and kept beside the data (menu Why/Find the best trees). The law starts from there, so the tree stands at once and is
    /// the same on every machine. What the list does not know yet finds a place among the others by itself; a year of which it
    /// knows too little is tried out anew, as if there were no list.
    /// </summary>
    public sealed class ChainPlaces
    {
        /// <summary>The list, one line for each tree: "wide 1955", then of every bough its name and where its wood meets.</summary>
        public const string Path = "Data/frontier/chain-places";

        const string Today = "today";

        readonly Dictionary<string, Dictionary<string, Vector2>> trees = new Dictionary<string, Dictionary<string, Vector2>>();

        static string Name(ChainNet net, int moment, bool upright) =>
            (upright ? "tall " : "wide ") + (moment == net.Moments.Count - 1 ? Today : net.Moments[moment].year.ToString(CultureInfo.InvariantCulture));

        /// <param name="text">Null: there is no list.</param>
        public ChainPlaces(string text)
        {
            foreach (string row in (text ?? "").Split('\n'))
            {
                string[] words = row.Split(new[] { ' ', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length < 5 || words[0][0] == '#') continue;
                Dictionary<string, Vector2> tree = trees[words[0] + " " + words[1]] = new Dictionary<string, Vector2>();
                for (int k = 2; k + 2 < words.Length; k += 3)
                    tree[words[k]] = new Vector2(float.Parse(words[k + 1], CultureInfo.InvariantCulture), float.Parse(words[k + 2], CultureInfo.InvariantCulture));
            }
        }

        /// <summary>By <see cref="ChainNet.Node.Index"/>, NaN where nothing is known; null: nothing is known of this tree.</summary>
        public Vector2[] Of(ChainNet net, int moment, bool upright)
        {
            if (!trees.TryGetValue(Name(net, moment, upright), out Dictionary<string, Vector2> tree)) return null;
            Vector2[] places = new Vector2[net.Nodes.Count];
            for (int i = 0; i < places.Length; i++) places[i] = tree.TryGetValue(net.Nodes[i].id, out Vector2 at) ? at : new Vector2(float.NaN, float.NaN);
            return places;
        }

        /// <summary>A new list: the best tree of every year among so many tries, from today back. It takes minutes; any thread.</summary>
        public static string Find(ChainNet net, int tries)
        {
            StringBuilder list = new StringBuilder("# Where the boughs of the trees stand. Written by Why/Find the best trees; do it again when the data has changed much.\n");
            foreach (bool upright in new[] { false, true })
            {
                ChainTreeLaw later = null;
                for (int m = net.Moments.Count - 1; m >= 0; m--)
                {
                    ChainTreeLaw after = later;
                    int moment = m;
                    ChainTreeLaw Best(int count, Vector2[] near)
                    {
                        ChainTreeLaw[] found = new ChainTreeLaw[count];
                        Parallel.For(0, count, t => found[t] = new ChainTreeLaw(net, moment, upright, after, near, near == null ? t : t + 1));
                        ChainTreeLaw best = found[0];
                        foreach (ChainTreeLaw law in found) best = law.Wrong < best.Wrong ? law : best;
                        return best;
                    }

                    // anywhere first, then round the best of them
                    ChainTreeLaw first = Best(tries, null), second = Best(tries / 8 + 1, Stand(first));
                    later = second.Wrong < first.Wrong ? second : first;
                    Write(list, net, later);
                }
            }

            return list.ToString();
        }

        static Vector2[] Stand(ChainTreeLaw tree)
        {
            Vector2[] places = new Vector2[tree.Grows.Length];
            Array.Fill(places, new Vector2(float.NaN, float.NaN));
            foreach ((int node, Vector2 at) in tree.Boughs()) places[node] = at;
            return places;
        }

        /// <summary>One line of the list.</summary>
        public static void Write(StringBuilder list, ChainNet net, ChainTreeLaw tree)
        {
            list.Append(Name(net, tree.Moment, tree.Upright));
            foreach ((int node, Vector2 at) in tree.Boughs())
                list.Append(' ').Append(net.Nodes[node].id).Append(' ').Append(at.x.ToString("0.###", CultureInfo.InvariantCulture)).Append(' ').Append(at.y.ToString("0.###", CultureInfo.InvariantCulture));
            list.Append('\n');
        }
    }
}
